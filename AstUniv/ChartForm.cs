using System.Drawing.Drawing2D;
using System.Drawing.Printing;
using System.Drawing.Text;

namespace AstUniv;

// Roue du theme natal (GDI+), trace inspire de la carte BCB5 (TNatal,
// giastro.cpp) :
//   - anneau du zodiaque entre CInt (0.30, ou 0.22 en sideral) et CExt (0.46) ;
//     glyphes a Cmi (0.38) en tropical/tibetain, constellations et glyphes des
//     signes dans la bande elargie pour Lahiri et Fagan-Bradley ;
//   - graduations tous les 5 degres (profondeur alternee 1/8 - 1/4) ;
//   - maisons et planetes A L'EXTERIEUR du zodiaque : lignes de cuspides
//     jusqu'a Cpour (0.70), numeros de maisons au-dela, planetes posees
//     juste hors de CExt (pas de degres affiches) ;
//   - aspects A L'INTERIEUR de CInt ; conjonctions en hachures jaunes
//     entre les deux planetes, juste a l'exterieur du zodiaque ;
//   - chevauchement de planetes : empilement radial vers l'exterieur
//     (comme en BCB5), chaque planete garde sa longitude exacte.
// Orientation : l'Ascendant est a l'horizontale, a gauche (position 9 h).
public class ChartForm : Form
{
    public Carte c;
    Theme th;
    Lieu lieu;
    Carte carteExterne;         // carte deja calculee (revolution solaire)
    Theme ThemeChoisi;          // theme choisi par ChoixSecondTheme (synastrie)
    Lieu LieuChoisi;            // lieu du theme choisi
    string entete;              // titre de la carte (si != theme natal)
    double rot;                 // longitude placee a gauche (9 h) = Ascendant
    Panel roue;
    ListBox liste;
    Font fGlyphe, fSigne;       // reconstruites depuis Prefs.TailleGlyphes (ReconstruitPolices)
    Font fRetro = new Font("Segoe UI", 7.5F, FontStyle.Bold);
    Font fPetit = new Font("Segoe UI", 7.5F);
    Font fRomain = new Font("Segoe UI", 10F, FontStyle.Bold);

    // positions actuelles (option Voir du BCB5) : date modifiable, cyan
    bool positionsAct = false;
    DateTimePicker dtpDate;
    bool enImpression = false;

    // Presentation des constellations reservee aux deux zodiaques sideraux.
    // Le tropical (0) et le tibetain (3) conservent le trace historique.
    bool ModeConstellations => Prefs.Zodiaque is 1 or 2;

    static readonly Color CouleurMaison = Color.FromArgb(0, 130, 70);   // vert
    static readonly Color CouleurPosAct = Color.FromArgb(160, 55, 30);  // rouge tirant sur le marron (positions actuelles)
    // bleu des noms d'etoiles fixes sur la roue (#1F4E79, contraste 8,66:1 sur blanc)
    static readonly Brush BleuEtoile = new SolidBrush(Color.FromArgb(31, 78, 121));

    // ---- correspondances (menu contextuel) : clic droit sur un signe
    //      ou un corps de la roue -> arbre des correspondances
    //      astrologiques (maitres, exaltation, chute, disposant, corps
    //      dans le signe, aspects) ----
    // maitres diurnes (logique Guy : cycle heliocentrique antihoraire) ; -1 = pas de maitre diurne
    static readonly int[] CorrMaitreTrad = { 9, -1, -1, -1, 0, 2, 3, 4, 5, 6, 7, 8 };
    // maitres nocturnes (logique Guy : cycle geocentrique horaire depuis la Lune en Cancer) ; -1 = aucun
    static readonly int[] CorrMaitreMod = { 4, 3, 2, 1, -1, -1, -1, 9, 8, 7, 6, 5 };
    static readonly int[] CorrExalte = { 0, 1, -1, 5, -1, 2, 6, -1, -1, 4, -1, 3 };
    static readonly int[] CorrChute = { 6, 7, -1, 2, -1, 5, 0, -1, -1, 1, -1, 4 };
    static readonly string[] CorrElements = { "Feu", "Terre", "Air", "Eau" };
    static readonly string[] CorrModes = { "Cardinal", "Fixe", "Mutable" };
    static readonly string[] CorrNomsAspects =
        { "conjonction", "sextile", "carr\u00e9", "trigone", "opposition",
          "semi-sextile", "semi-carr\u00e9", "quintile", "sesquicarr\u00e9",
          "biquintile", "quinconce" };

    // allumage (clic gauche dans la roue) : element selectionne
    int allSigne = -1, allPlanete = -1, allMaison = 0;
    Corps allCorps;
    bool allCorpsActif = false;

    public ChartForm(Theme theme, Lieu l) : this(theme, l, null, null) { }

    // vrai pour un theme natal ouvert depuis l'ecran principal (MainForm
    // s'en sert pour interdire deux themes au meme nom et ne fermer que
    // les fenetres secondaires a l'affichage d'un nouveau theme).
    public bool EstNatal => carteExterne == null;
    public string NomTheme => th.Nom;

    // signe affiche : permutation des opposes (Belier <-> Balance...)
    // si l'option hemisphere sud est active et la carte est nee au sud.
    // Les maisons ne sont PAS inversees : la rotation diurne est la meme
    // au nord et au sud, seuls les signes du zodiaque changent.
    // inversion hemisphere sud UNIQUEMENT en zodiaque tropical : en
    // zodiaque sideral, les constellations sont les memes pour les deux
    // hemispheres (rien a inverser)
    int Sa(int s) => (Prefs.InverseSud && c != null && c.Sud && c.Ayanamsa == 0)
        ? (s + 6) % 12 : s;

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        FenetreAdaptative.AppliquerSiTropGrand(this);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        FenetreAdaptative.AppliquerSiTropGrand(this);
    }

    // variante pour une carte deja calculee (revolution solaire...)
    public ChartForm(Theme theme, Lieu l, Carte carte, string titre)
    {
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        th = theme;
        lieu = l;
        carteExterne = carte;
        entete = titre;
        Text = titre ?? (th.Nom + " \u2014 " + Textes.T("Thème natal"));
        ClientSize = new Size(1100, 760);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.White;

        roue = new Panel { Dock = DockStyle.Fill };
        roue.Paint += Roue_Paint;
        roue.Resize += (s, e) => roue.Invalidate();
        roue.MouseClick += Roue_MouseClick;

        liste = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false,
                              HorizontalScrollbar = true,
                              Font = new Font("Consolas", 10F) };
        var lateral = new Panel { Dock = DockStyle.Right, Width = 360 };
        var bImprimer = new Button { Text = Textes.T("Imprimer..."), Dock = DockStyle.Top, Height = 32 };
        bImprimer.Click += (s, e) => Imprimer();
        lateral.Controls.Add(liste);
        lateral.Controls.Add(bImprimer);

        // poignee de redimensionnement : glisser pour elargir ou retrecir
        // la fiche (les lignes longues ne sont plus tronquees)
        var poignee = new Splitter { Dock = DockStyle.Right, Width = 5 };

        Controls.Add(roue);
        Controls.Add(poignee);
        Controls.Add(lateral);

        // menu Voir : positions planetaires actuelles (cyan, pourtour)
        var menu = new MenuStrip { GripStyle = ToolStripGripStyle.Hidden };
        var mOcc = new ToolStripMenuItem(Textes.T("Occidental"));
        var mTibM = new ToolStripMenuItem(Textes.T("Tib\u00e9tain"));
        var mVedM = new ToolStripMenuItem(Textes.T("V\u00e9dique"));
        var mChiM = new ToolStripMenuItem(Textes.T("Chinois"));
        var mOutils = new ToolStripMenuItem(Textes.T("Outils"));
        var miRts = new ToolStripMenuItem(Textes.T("R\u00e9volution solaire..."));
        miRts.Click += (s, e) =>
        {
            using (var dlg = new SolaireForm(DateTime.Now.Year, "", true, false, lieu))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                var lSoleil = lieu;
                if (dlg.Lat < 900 && dlg.Lon < 900)
                    lSoleil = new Lieu { Ville = dlg.Ville, Latitude = dlg.Lat, Longitude = dlg.Lon };
                var sr = Calcul.RevolutionSolaire(c, th, lSoleil, dlg.Annee);
                if (!sr.Ok)
                {
                    MessageBox.Show(this, sr.Erreur, Textes.T("R\u00e9volution solaire"));
                    return;
                }
                new ChartForm(th, lSoleil, sr,
                              th.Nom + " \u2014 " + Textes.T("Révolution solaire") + " " + dlg.Annee).Show(this);
            }
        };
        mOcc.DropDownItems.Add(miRts);
        var miRts2 = new ToolStripMenuItem(Textes.T("Révolution solaire Don Neroman..."));
        miRts2.Click += (s, e) =>
        {
            using (var dlg = new SolaireForm(DateTime.Now.Year, "", false))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                var rn = Calcul.RevolutionNeroman(c, th, lieu, dlg.Annee);
                if (!rn.Ok)
                {
                    MessageBox.Show(this, rn.Erreur, Textes.T("Révolution solaire Don Neroman"));
                    return;
                }
                new ChartForm(th, lieu, rn,
                              th.Nom + " — " + Textes.T("Révolution solaire Don Neroman") + " " + dlg.Annee).Show(this);
            }
        };
        mOcc.DropDownItems.Add(miRts2);
        var miRl = new ToolStripMenuItem(Textes.T("Révolution lunaire..."));
        miRl.Click += (s, e) =>
        {
            // lieu de domification : l'endroit ou se trouve la personne au
            // moment de la lunaison (pas forcement le lieu de naissance).
            // Le dernier lieu utilise est memorise dans les preferences :
            // au premier calcul on propose le lieu de naissance, ensuite
            // le dernier lieu choisi (pratique quand on voyage).
            var lDefaut = Prefs.LatLunaire < 900
                ? new Lieu { Ville = Prefs.VilleLunaire, Latitude = Prefs.LatLunaire, Longitude = Prefs.LonLunaire }
                : lieu;
            using (var dlg = new SolaireForm(DateTime.Now.Year, "", true, true, lDefaut))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                var lLune = lieu;
                if (dlg.Lat < 900 && dlg.Lon < 900)
                    lLune = new Lieu { Ville = dlg.Ville, Latitude = dlg.Lat, Longitude = dlg.Lon };
                Prefs.VilleLunaire = lLune.Ville;
                Prefs.LatLunaire = lLune.Latitude;
                Prefs.LonLunaire = lLune.Longitude;
                Prefs.Sauve();
                var rl = Calcul.RevolutionLunaire(c, lLune, dlg.Annee, dlg.Mois);
                if (!rl.Ok)
                {
                    MessageBox.Show(this, rl.Erreur, Textes.T("Révolution lunaire"));
                    return;
                }
                string[] nomsMois = { "janvier", "février", "mars", "avril", "mai", "juin",
                                      "juillet", "août", "septembre", "octobre", "novembre", "décembre" };
                new ChartForm(th, lLune, rl,
                              th.Nom + " — " + Textes.T("Révolution lunaire") + " " + Textes.T(nomsMois[dlg.Mois - 1])
                              + " " + dlg.Annee).Show(this);
            }
        };
        mOcc.DropDownItems.Add(miRl);
        var miTib = new ToolStripMenuItem(Textes.T("Th\u00e8me tib\u00e9tain..."));
        miTib.Click += (s, e) =>
        {
            if (!c.Ok)
            {
                MessageBox.Show(this, Textes.T("Th\u00e8me indisponible"), Textes.T("Th\u00e8me tib\u00e9tain"));
                return;
            }
            new TibetainForm(th, c).Show(this);
        };
        mTibM.DropDownItems.Add(miTib);
        var miVed = new ToolStripMenuItem(Textes.T("Th\u00e8me v\u00e9dique..."));
        miVed.Click += (s, e) =>
        {
            if (!c.Ok)
            {
                MessageBox.Show(this, Textes.T("Th\u00e8me indisponible"), Textes.T("Th\u00e8me v\u00e9dique"));
                return;
            }
            new VediqueForm(th, c).Show(this);
        };
        mVedM.DropDownItems.Add(miVed);
        // compatibilite de couple (bag rtsis) : bouton de la fenetre
        // du theme tibetain (c'est un calcul tibetain, plus dans Voir)
        // transits annuels : sous-menu avec toutes les planetes lentes
        // ou une seule, pour se concentrer sur l'interpretation d'un transit
        var miTr = new ToolStripMenuItem(Textes.T("Transits annuels"));
        Action<string, string> OuvreTransits = (nomFiltre, glypheFiltre) =>
        {
            using (var dlg = new SolaireForm(DateTime.Now.Year, "", false))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                var liste = Calcul.TransitsAnnuels(c, dlg.Annee);
                if (nomFiltre != null)
                    liste = liste.FindAll(t => t.NomTrans.StartsWith(nomFiltre));
                if (liste.Count == 0)
                {
                    MessageBox.Show(this, Textes.T("Aucun transit trouvé pour ") + dlg.Annee,
                                    Textes.T("Transits annuels"));
                    return;
                }
                string titreTr = th.Nom + " \u2014 " + Textes.T("Transits annuels") + " " + dlg.Annee;
                if (nomFiltre != null) titreTr += " \u2014 " + glypheFiltre + " " + Textes.T(nomFiltre);
                new TransitsForm(titreTr, liste, dlg.Annee).Show(this);
            }
        };
        var miTrTous = new ToolStripMenuItem(Textes.T("Toutes les plan\u00e8tes..."));
        miTrTous.Click += (s, e) => OuvreTransits(null, null);
        miTr.DropDownItems.Add(miTrTous);
        string[][] transPlan =
        {
            new[] { "Mars", "\u2642" }, new[] { "Jupiter", "\u2643" },
            new[] { "Saturne", "\u2644" }, new[] { "Uranus", "\u2645" },
            new[] { "Neptune", "\u2646" }, new[] { "Pluton", "\u2647" }
        };
        foreach (var tp in transPlan)
        {
            var mi = new ToolStripMenuItem(tp[1] + " " + Textes.T(tp[0]) + "...");
            string nomP = tp[0], glypheP = tp[1];
            mi.Click += (s, e) => OuvreTransits(nomP, glypheP);
            miTr.DropDownItems.Add(mi);
        }
        if (Prefs.Lilith > 0)
        {
            var miL = new ToolStripMenuItem("\u26b8 Lilith...");
            miL.Click += (s, e) => OuvreTransits("Lilith", "\u26b8");
            miTr.DropDownItems.Add(miL);
        }
        mOcc.DropDownItems.Add(miTr);
        var miPos = new ToolStripMenuItem(Textes.T("Positions actuelles"));
        miPos.Click += (s, e) =>
        {
            positionsAct = !positionsAct;
            miPos.Checked = positionsAct;
            dtpDate.Visible = positionsAct;
            roue.Invalidate();
        };
        mOcc.DropDownItems.Add(miPos);
        var miTab = new ToolStripMenuItem(Textes.T("Tableau des aspects..."));
        miTab.Click += (s, e) =>
        {
            if (c == null || !c.Ok) { MessageBox.Show(this, Textes.T("Th\u00e8me indisponible"), Textes.T("Tableau des aspects")); return; }
            new TableauAspectsForm(c, th).Show(this);
        };
        mOcc.DropDownItems.Add(miTab);
        var miAspD = new ToolStripMenuItem(Textes.T("Aspects dat\u00e9s du ciel..."));
        miAspD.Click += (s, e) => new AspectsDatesForm(th).Show(this);
        mOcc.DropDownItems.Add(miAspD);
        var miMid = new ToolStripMenuItem(Textes.T("Points médians (midpoints)..."));
        miMid.Click += (s, e) =>
        {
            if (c == null || !c.Ok) { MessageBox.Show(this, Textes.T("Thème indisponible"), Textes.T("Points médians")); return; }
            new DirectionsForm(Textes.T("Points médians") + " — " + th.Nom, Calcul.Midpoints(c)).Show(this);
        };
        mOcc.DropDownItems.Add(miMid);

        var miHarm = new ToolStripMenuItem(Textes.T("Harmoniques..."));
        miHarm.Click += (s, e) => new HarmoniqueForm(c, th).Show(this);
        mOcc.DropDownItems.Add(miHarm);
        var miDir = new ToolStripMenuItem(Textes.T("Directions symboliques..."));
        miDir.Click += (s, e) =>
        {
            int debS = th.Date != null && th.Date.Length >= 4 && int.TryParse(th.Date.Substring(0, 4), out int a0s)
                       ? a0s : DateTime.Now.Year;
            using (var dlg = new DirAskForm(debS, DateTime.Now.Year, true))
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                string[] cles = { "1 degr\u00e9 = 1 an", "pas moyen du Soleil", "pas du Soleil de naissance" };
                var f = new DirectionsForm(th.Nom + " \u2014 " + Textes.T("Directions symboliques") + " (" + dlg.Debut +
                                           Textes.T(" à ") + dlg.Fin + Textes.T(", clé : ") + Textes.T(cles[dlg.Cle]) + ")",
                                           Calcul.DirectionsSymboliques(c, th, dlg.Debut, dlg.Fin, dlg.Cle));
                f.Show(this);
            }
        };
        mOcc.DropDownItems.Add(miDir);
        var miDir2 = new ToolStripMenuItem(Textes.T("Directions secondaires (progressions)..."));
        miDir2.Click += (s, e) => AfficheDirections("secondaires (progressions)",
                               (a, f) => Calcul.DirectionsSecondaires(c, th, a, f));
        mOcc.DropDownItems.Add(miDir2);
        var miDir3 = new ToolStripMenuItem(Textes.T("Directions primaires..."));
        miDir3.Click += (s, e) => AfficheDirections("primaires",
                               (a, f) => Calcul.DirectionsPrimaires(c, th, a, f));
        mOcc.DropDownItems.Add(miDir3);
        var miComp = new ToolStripMenuItem(Textes.T("Th\u00e8me compos\u00e9..."));
        miComp.Click += (s, e) =>
        {
            // choix du second theme dans la base (hors theme courant)
            var noms = new List<string>();
            foreach (var n in Db.ListeThemes())
                if (n != th.Nom) noms.Add(n);
            if (noms.Count == 0)
            {
                MessageBox.Show(this, Textes.T("Aucun autre th\u00e8me dans la base."),
                                Textes.T("Th\u00e8me compos\u00e9"));
                return;
            }
            var dlg = new Form
            {
                Text = Textes.T("Second th\u00e8me"),
                ClientSize = new Size(380, 430),
                StartPosition = FormStartPosition.CenterParent,
                MaximizeBox = false,
                MinimizeBox = false,
                FormBorderStyle = FormBorderStyle.FixedDialog
            };
            var lb = new ListBox { Left = 10, Top = 10, Width = 360, Height = 360, IntegralHeight = false };
            foreach (var n in noms) lb.Items.Add(n);
            lb.SelectedIndex = 0;
            var bOk = new Button { Text = "OK", Left = 180, Top = 380, Width = 100, Height = 32, DialogResult = DialogResult.OK };
            var bAn = new Button { Text = Textes.T("Annuler"), Left = 290, Top = 380, Width = 80, Height = 32, DialogResult = DialogResult.Cancel };
            dlg.Controls.Add(lb);
            dlg.Controls.Add(bOk);
            dlg.Controls.Add(bAn);
            dlg.AcceptButton = bOk;
            dlg.CancelButton = bAn;
            if (dlg.ShowDialog(this) != DialogResult.OK || lb.SelectedItem == null) return;
            if (!Db.ChercheTheme((string)lb.SelectedItem, out Theme th2))
            {
                MessageBox.Show(this, Textes.T("Thème \"") + lb.SelectedItem + Textes.T("\" introuvable."),
                                Textes.T("Th\u00e8me compos\u00e9"));
                return;
            }
            var lieu2 = Db.LieuDuTheme(th2);
            if (lieu2 == null)
            {
                MessageBox.Show(this, Textes.T("Lieu introuvable pour \"") + lb.SelectedItem + "\".",
                                Textes.T("Th\u00e8me compos\u00e9"));
                return;
            }
            var c2 = Calcul.ThemeNatal(th2, lieu2);
            if (!c2.Ok)
            {
                MessageBox.Show(this, c2.Erreur, Textes.T("Th\u00e8me compos\u00e9"));
                return;
            }
            var cc = Calcul.ThemeCompose(c, c2);
            new ChartForm(th, lieu, cc,
                Textes.T("Thème composé") + " \u2014 " + th.Nom + " + " + th2.Nom).Show(this);
        };
        mOcc.DropDownItems.Add(miComp);
        var miPng = new ToolStripMenuItem(Textes.T("Exporter le th\u00e8me en image (PNG) ou PDF..."));
        miPng.ShortcutKeys = Keys.Control | Keys.G;   // G comme graphique
        miPng.Click += (s, e) =>
        {
            // nom de fichier propre a partir du nom du theme
            string defaut = "";
            foreach (char ch in th.Nom)
                defaut += Array.IndexOf(System.IO.Path.GetInvalidFileNameChars(), ch) < 0
                          ? ch : '_';
            using (var dlg = new SaveFileDialog
            {
                Filter = Textes.T("Image PNG (*.png)|*.png|Document PDF (*.pdf)|*.pdf"),
                FileName = defaut + ".png"
            })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                bool pdf = dlg.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase);
                try
                {
                    if (pdf) ExportePdf(dlg.FileName);
                    else ExportePng(dlg.FileName);
                    MessageBox.Show(this, Textes.T("Fichier enregistré :\n") + dlg.FileName,
                                    Textes.T("Export du th\u00e8me"));
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this,
                        Textes.T("Export impossible :\r\n") + ex.Message +
                        (pdf ? Textes.T("\r\n\r\nV\u00e9rifiez qu'une imprimante PDF (Microsoft Print to PDF) est install\u00e9e.") : ""),
                        Textes.T("Export du th\u00e8me"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        };
        var miSyn = new ToolStripMenuItem(Textes.T("Synastrie..."));
        miSyn.Click += (s, e) =>
        {
            if (!ChoixSecondTheme(Textes.T("Synastrie"))) return;
            var c2 = Calcul.ThemeNatal(ThemeChoisi, LieuChoisi);
            if (!c2.Ok)
            {
                MessageBox.Show(this, c2.Erreur, Textes.T("Synastrie"));
                return;
            }
            new DirectionsForm(Textes.T("Synastrie") + " \u2014 " + th.Nom + " + " + ThemeChoisi.Nom,
                               Calcul.Synastrie(c, c2)).Show(this);
        };
        mOcc.DropDownItems.Add(miSyn);
        mOutils.DropDownItems.Add(miPng);
        dtpDate = new DateTimePicker { Width = 110, Format = DateTimePickerFormat.Short, Value = DateTime.Now };

    // dialogue de choix d'un second theme de la base (hors theme courant) ;
    // charge le theme et son lieu ; renvoie false si abandon ou erreur
    bool ChoixSecondTheme(string titre)
    {
        var noms = new List<string>();
        foreach (var n in Db.ListeThemes())
            if (n != th.Nom) noms.Add(n);
        if (noms.Count == 0)
        {
            MessageBox.Show(this, Textes.T("Aucun autre th\u00e8me dans la base."), titre);
            return false;
        }
        var dlg = new Form
        {
            Text = Textes.T("Second th\u00e8me"),
            ClientSize = new Size(380, 430),
            StartPosition = FormStartPosition.CenterParent,
            MaximizeBox = false,
            MinimizeBox = false,
            FormBorderStyle = FormBorderStyle.FixedDialog
        };
        var lb = new ListBox { Left = 10, Top = 10, Width = 360, Height = 360, IntegralHeight = false };
        foreach (var n in noms) lb.Items.Add(n);
        lb.SelectedIndex = 0;
        var bOk = new Button { Text = "OK", Left = 180, Top = 380, Width = 100, Height = 32, DialogResult = DialogResult.OK };
        var bAn = new Button { Text = Textes.T("Annuler"), Left = 290, Top = 380, Width = 80, Height = 32, DialogResult = DialogResult.Cancel };
        dlg.Controls.Add(lb);
        dlg.Controls.Add(bOk);
        dlg.Controls.Add(bAn);
        dlg.AcceptButton = bOk;
        dlg.CancelButton = bAn;
        if (dlg.ShowDialog(this) != DialogResult.OK || lb.SelectedItem == null) return false;
        if (!Db.ChercheTheme((string)lb.SelectedItem, out Theme th2))
        {
            MessageBox.Show(this, Textes.T("Thème \"") + lb.SelectedItem + Textes.T("\" introuvable."), titre);
            return false;
        }
        var lieu2 = Db.LieuDuTheme(th2);
        if (lieu2 == null)
        {
            MessageBox.Show(this, Textes.T("Lieu introuvable pour ") + lb.SelectedItem + ".", titre);
            return false;
        }
        ThemeChoisi = th2;
        LieuChoisi = lieu2;
        return true;
    }

    // dialogue des annees puis fenetre de resultats (commun aux directions)
    void AfficheDirections(string type, Func<int, int, List<string>> calc)
    {
        int deb = th.Date != null && th.Date.Length >= 4 && int.TryParse(th.Date.Substring(0, 4), out int a0)
                  ? a0 : DateTime.Now.Year;
        int debSave = deb;
        using (var dlg = new DirAskForm(debSave, DateTime.Now.Year))
        {
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            var f = new DirectionsForm(th.Nom + " \u2014 Directions " + Textes.T(type) +
                                       " (" + dlg.Debut + Textes.T(" à ") + dlg.Fin + ")",
                                       calc(dlg.Debut, dlg.Fin));
            f.Show(this);
        }
    }
        dtpDate.ValueChanged += (s, e) => { if (positionsAct) roue.Invalidate(); };
        var hoteDate = new ToolStripControlHost(dtpDate) { Visible = false };
        menu.Items.Add(mOcc);
        menu.Items.Add(mTibM);
        menu.Items.Add(mVedM);
        menu.Items.Add(mChiM);
        var miChi = new ToolStripMenuItem(Textes.T("Th\u00e8me chinois (Ba Zi)..."));
        miChi.Click += (s, e) =>
        {
            if (!c.Ok)
            {
                MessageBox.Show(this, Textes.T("Th\u00e8me indisponible"), Textes.T("Th\u00e8me chinois"));
                return;
            }
            new ChinoisForm(th, c).Show(this);
        };
        mChiM.DropDownItems.Add(miChi);
        menu.Items.Add(mOutils);
        // les fenetres ouvertes depuis le menu Voir (revolutions, etc.)
        // n'ont pas de menu Voir propre.
        mOcc.Enabled = mTibM.Enabled = mVedM.Enabled
            = mChiM.Enabled
            = mOutils.Enabled
            = (carteExterne == null);
        menu.Items.Add(hoteDate);
        Controls.Add(menu);

        // menu contextuel au clic droit dans la fenetre du theme
        var menuCtx = new ContextMenuStrip();
        var miDom = new ToolStripMenuItem(Textes.T("Signature plan\u00e9taire..."));
        miDom.Click += (s2, e2) =>
        {
            var lignesDom = Calcul.SignaturePlanetaire(c);
            if (lignesDom.Count == 0)
            {
                MessageBox.Show(this, Textes.T("Th\u00e8me indisponible"), Textes.T("Signature plan\u00e9taire"));
                return;
            }
            new DirectionsForm(Textes.T("Signature planétaire") + " \u2014 " + th.Nom,
                               lignesDom).Show(this);
        };
        menuCtx.Items.Add(miDom);
        var miSym = new ToolStripMenuItem(Textes.T("Table des symboles..."));
        miSym.Click += (s2, e2) => new SymbolesForm().Show(this);
        menuCtx.Items.Add(miSym);
        var miNak = new ToolStripMenuItem(Textes.T("Nakchatras"));
        miNak.Click += (s2, e2) =>
        {
            if (c == null || !c.Ok)
            {
                MessageBox.Show(this, Textes.T("Thème indisponible"), Textes.T("Nakchatras"));
                return;
            }
            new DirectionsForm(Textes.T("Nakchatras") + " — " + th.Nom,
                               Nakshatras.FichePoints(c)).Show(this);
        };
        miNak.Visible = Prefs.Zodiaque is 1 or 2;
        menuCtx.Items.Add(miNak);
        ContextMenuStrip = menuCtx;
        // F1 : aide en ligne ; Ctrl+P : impression de la roue et de la
        // fiche, comme dans les autres fenetres
        KeyPreview = true;
        KeyDown += (s4, e4) =>
        {
            if (e4.KeyCode == Keys.F1)
            {
                e4.Handled = true;
                e4.SuppressKeyPress = true;
                MainForm.OuvrirPageEnLigne(Textes.Langue == "en"
                    ? "index.php?page=mode-emploi-en" : "index.php?page=mode-emploi");
            }
            else if (e4.Control && e4.KeyCode == Keys.P)
            {
                e4.Handled = true;
                Imprimer();
            }
        };
        // clic droit sur un signe ou un corps de la roue : arbre des
        // correspondances a la place du menu standard
        menuCtx.Opening += (s3, ev) =>
        {
            miNak.Visible = Prefs.Zodiaque is 1 or 2;
            if (c == null || !c.Ok) return;
            if (!roue.RectangleToScreen(roue.ClientRectangle).Contains(Cursor.Position))
                return;                          // clic hors de la roue
            var pt = roue.PointToClient(Cursor.Position);
            ElementSous(pt, out int sg, out int pl, out Corps exT, out bool surCorps, out int mai);
            if (sg >= 0) { ev.Cancel = true; MontreMenuSigne(sg, pt); }
            else if (pl >= 0) { ev.Cancel = true; MontreMenuPlanete(pl, pt); }
            else if (surCorps) { ev.Cancel = true; MontreMenuCorps(exT, pt); }
            else if (mai >= 1) { ev.Cancel = true; MontreMenuMaison(mai, pt); }
        };

        ReconstruitPolices();
        Calcule();
    }

    // glyphes (planetes et signes) : taille reglee dans les Preferences
    void ReconstruitPolices()
    {
        fGlyphe?.Dispose();
        fSigne?.Dispose();
        float t = Prefs.TailleGlyphes;
        fGlyphe = new Font("Segoe UI Symbol", t);
        fSigne = new Font("Segoe UI Symbol", Math.Max(8F, t - 1F));
    }

    void Calcule()
    {
        c = carteExterne ?? Calcul.ThemeNatal(th, lieu);
        rot = c.Asc;            // ASC a l'horizontale a gauche
        RemplitListe();
    }

    // recalcule et redessine (apres un changement de preferences)
    public void Rafraichit()
    {
        ReconstruitPolices();
        Calcule();
        roue.Invalidate();
    }

    void RemplitListe()
    {
        liste.BeginUpdate();
        liste.Items.Clear();
        string[] nomsAsp = { "conjonction", "sextile", "carré", "trigone", "opposition",
                             "semi-sextile", "semi-carré", "quintile", "sesquicarré", "biquintile", "quinconce" };
        if (carteExterne != null)
            liste.Items.Add(entete + " \u2014 " + (lieu != null ? lieu.Ville : "") +
                            "   " + Calcul.DateHeureUT(c.Tjd));
        else
            liste.Items.Add(th.Nom + "   " + th.Date + "   " + Db.FractionHeure(th.Heure));
        liste.Items.Add("Asc " + TxtDegre(c.Asc) + "   MC " + TxtDegre(c.Mc));
        if (c.Ayanamsa > 0.01)
            liste.Items.Add(Textes.T("Zodiaque sidéral (ayanamsa ") + c.Ayanamsa.ToString("0.00") + "°)");
        liste.Items.Add("");
        for (int i = 0; i <= 9; i++)
        {
            int sB = Calcul.SigneDe(c.Lon[i]);      // signe brut (non inverse)
            int s = Sa(sB);
            double d = Calcul.Norme360(c.Lon[i]) - sB * 30.0;
            int m = Calcul.MaisonDe(c, c.Lon[i]);
            liste.Items.Add(string.Format("{0,-9} {1:00}°{2:00}' {3,-11} " + Textes.AbbrMaison + "{4:00} {5}",
                Textes.T(Calcul.NomsPlanetes[i]), (int)d, (int)((d - (int)d) * 60.0),
                Textes.T(Calcul.NomsSignes[s]), m, c.Retro[i] ? "R" : ""));
        }
        foreach (var ex in c.Extra)
        {
            int sB = Calcul.SigneDe(ex.Lon);        // signe brut (non inverse)
            int s = Sa(sB);
            double d = Calcul.Norme360(ex.Lon) - sB * 30.0;
            int m = Calcul.MaisonDe(c, ex.Lon);
            liste.Items.Add(string.Format("{0,-9} {1:00}°{2:00}' {3,-11} " + Textes.AbbrMaison + "{4:00} {5}",
                Textes.T(ex.Nom), (int)d, (int)((d - (int)d) * 60.0),
                Textes.T(Calcul.NomsSignes[s]), m, ex.RetroAffiche ? "R" : ""));
        }
        liste.Items.Add("");
        foreach (string note in c.Notes)
            liste.Items.Add(note);
        if (c.Notes.Count > 0) liste.Items.Add("");
        liste.Items.Add(Textes.T("Aspects :"));
        foreach (var a in Calcul.Aspects(c))
            liste.Items.Add(string.Format(Textes.T("{0,-9} {1,-11} {2,-9} (orbe {3:0.0}°)"),
                Textes.T(Calcul.NomsPlanetes[a.I]), Textes.T(nomsAsp[a.Type]), Textes.T(Calcul.NomsPlanetes[a.J]), Math.Abs(a.Orb)));
        foreach (var a in Calcul.AspectsAngles(c))
            liste.Items.Add(string.Format(Textes.T("{0,-9} {1,-11} {2,-9} (orbe {3:0.0}°)"),
                Textes.T(a.Nom), Textes.T(nomsAsp[a.Type]),
                a.Angle == 0 ? "Ascendant" : Textes.T("Milieu ciel"), Math.Abs(a.Orb)));
        liste.EndUpdate();
    }

    string TxtDegre(double lon)
    {
        int sB = Calcul.SigneDe(lon);           // signe brut (non inverse)
        int s = Sa(sB);
        double d = Calcul.Norme360(lon) - sB * 30.0;
        return string.Format("{0:00}°{1:00}' {2}", (int)d, (int)((d - (int)d) * 60.0), Textes.T(Calcul.NomsSignes[s]));
    }

    static string Romain(int n)
    {
        string[] r = { "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X", "XI", "XII" };
        return r[n - 1];
    }

    // distance angulaire minimale entre deux longitudes (0..180)
    static double AngMin(double a, double b)
    {
        double d = Math.Abs(Calcul.Norme360(a) - Calcul.Norme360(b));
        return d > 180 ? 360 - d : d;
    }

    // point sur la roue pour une longitude zodiacale ; rot est place a
    // gauche (9 h), sens antihoraire
    PointF PtF(double cx, double cy, double r, double lon)
    {
        double a = (lon - rot) * Math.PI / 180.0;
        return new PointF((float)(cx - r * Math.Cos(a)), (float)(cy + r * Math.Sin(a)));
    }

    Point Pt(double cx, double cy, double r, double lon)
    {
        var f = PtF(cx, cy, r, lon);
        return new Point((int)f.X, (int)f.Y);
    }

    // couleurs des aspects : jaune = conjonction, bleu = harmonique,
    // rouge = tensif ; 5-10 = aspects mineurs (table du BCB5)
    static Color CouleurAspect(int t)
    {
        switch (t)
        {
            case 0: return Color.Gold;                       // conjonction
            case 1: return Color.FromArgb(30, 90, 200);      // sextile
            case 2: return Color.FromArgb(200, 30, 30);      // carre
            case 3: return Color.FromArgb(30, 90, 200);      // trigone
            case 5: return Color.FromArgb(30, 90, 200);      // semi-sextile
            case 6: return Color.FromArgb(200, 30, 30);      // semi-carre
            case 7: return Color.FromArgb(30, 90, 200);      // quintile
            case 8: return Color.FromArgb(200, 30, 30);      // sesquicarre
            case 9: return Color.FromArgb(30, 90, 200);      // biquintile
            case 10: return Color.FromArgb(30, 90, 200);     // quinconce
            default: return Color.FromArgb(200, 30, 30);     // opposition
        }
    }

    // couleur d'un glyphe de signe par element (feu, terre, air, eau)
    static Color CouleurElement(int s)
    {
        switch (s % 4)
        {
            case 0: return Color.FromArgb(200, 0, 0);        // feu
            case 1: return Color.FromArgb(0, 130, 0);        // terre
            case 2: return Color.FromArgb(190, 150, 0);      // air
            default: return Color.FromArgb(0, 60, 200);      // eau
        }
    }

    void Roue_Paint(object sender, PaintEventArgs e)
    {
        Dessine(e.Graphics, roue.ClientSize.Width, roue.ClientSize.Height);
    }

    // dessine la roue entiere dans un rectangle w x h (a l'ecran ou sur la page)
    void Dessine(Graphics g, int w, int ht)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAlias;

        // preference de zodiaque = tibetain : la roue circulaire s'affiche
        // elle aussi (le zodiaque rectangulaire a ete retire) ; les
        // longitudes restent sidérales Lahiri, fideles aux constellations

        int cx = w / 2, cy = ht / 2;
        double i = Math.Min(w, ht) / 2.0 - 8;
        if (i < 220)
        {
            g.DrawString(Textes.T("Fenêtre trop petite"), Font, Brushes.Gray, 10, 10);
            return;
        }

        // rayons du trace BCB5 ; seule la presentation siderale elargit la bande
        bool modeConstellations = ModeConstellations;
        double CInt = i * (modeConstellations ? 0.22 : 0.30); // aspects a l'interieur
        double CExt = i * 0.46;      // cercle exterieur du zodiaque
        double Cmi = i * 0.38;       // glyphes tropicaux/tibetains uniquement
        double Cpour = i * 0.70;     // bout des lignes de maisons

        // ---- etat de l'allumage (clic gauche) : signes et corps a eclairer
        //      (maitres du signe, planetes du signe, disposant, gouvernements)
        var secteurs = new List<int>();          // signes allumes (fonds)
        var lonAllumees = new List<double>();    // corps allumes
        if (!enImpression && allSigne >= 0)
        {
            secteurs.Add(allSigne);
            int mt = CorrMaitreTrad[allSigne], mm = CorrMaitreMod[allSigne];
            if (mt >= 0) lonAllumees.Add(c.Lon[mt]);
            if (mm != mt && mm >= 0) lonAllumees.Add(c.Lon[mm]);
            for (int p = 0; p <= 9; p++)
                if (Calcul.SigneDe(c.Lon[p]) == allSigne) lonAllumees.Add(c.Lon[p]);
            foreach (var ex in c.Extra)
                if (Calcul.SigneDe(ex.Lon) == allSigne) lonAllumees.Add(ex.Lon);
            // etendue : les signes gouvernes par les maitres du signe
            if (mt >= 0) Gouvernes(mt);
            if (mm != mt && mm >= 0) Gouvernes(mm);
        }
        else if (!enImpression && allPlanete >= 0)
        {
            int sSel = Calcul.SigneDe(c.Lon[allPlanete]);
            secteurs.Add(sSel);
            int mt = CorrMaitreTrad[sSel], mm = CorrMaitreMod[sSel];
            Gouvernes(allPlanete);             // signes gouvernes
            lonAllumees.Add(c.Lon[allPlanete]);
            // maitres du signe occupe (diurne ET nocturne)
            if (mt >= 0) lonAllumees.Add(c.Lon[mt]);
            if (mm != mt && mm >= 0) lonAllumees.Add(c.Lon[mm]);
        }
        else if (!enImpression && allCorpsActif)
        {
            int sX = Calcul.SigneDe(allCorps.Lon);
            int mtX = CorrMaitreTrad[sX], mmX = CorrMaitreMod[sX];
            secteurs.Add(sX);
            lonAllumees.Add(allCorps.Lon);
            // maitres du signe occupe (diurne ET nocturne), comme
            // pour un clic sur un signe ou une planete
            if (mtX >= 0) lonAllumees.Add(c.Lon[mtX]);
            if (mmX != mtX && mmX >= 0) lonAllumees.Add(c.Lon[mmX]);
        }
        else if (!enImpression && allMaison >= 1)
        {
            int sC = Calcul.SigneDe(c.Cusps[allMaison]);
            secteurs.Add(sC);
            // maitres du signe de la cuspide (diurne ET nocturne)
            int mtC = CorrMaitreTrad[sC], mmC = CorrMaitreMod[sC];
            if (mtC >= 0) lonAllumees.Add(c.Lon[mtC]);
            if (mmC != mtC && mmC >= 0) lonAllumees.Add(c.Lon[mmC]);
            for (int p = 0; p <= 9; p++)
                if (Calcul.MaisonDe(c, c.Lon[p]) == allMaison) lonAllumees.Add(c.Lon[p]);
            foreach (var ex in c.Extra)
                if (Calcul.MaisonDe(c, ex.Lon) == allMaison) lonAllumees.Add(ex.Lon);
            // corps proches de la cuspide (moins de 10 degres, de part et
            // d'autre), qu'ils soient dans le secteur ou non
            double cusp = Calcul.Norme360(c.Cusps[allMaison]);
            for (int p = 0; p <= 9; p++)
                if (Math.Abs(Calcul.Norme360(c.Lon[p] - cusp + 180.0) - 180.0) < 10.0)
                    lonAllumees.Add(c.Lon[p]);
            foreach (var ex in c.Extra)
                if (Math.Abs(Calcul.Norme360(ex.Lon - cusp + 180.0) - 180.0) < 10.0)
                    lonAllumees.Add(ex.Lon);
        }
        bool Allume(double lon) =>
            lonAllumees.Exists(l => Math.Abs(Calcul.Norme360(l) - Calcul.Norme360(lon)) < 0.01);

        // signes gouvernes par une planete (maitrise traditionnelle et
        // moderne, sans doublon) : ajoutes aux secteurs allumes
        void Gouvernes(int pl)
        {
            if (pl < 0) return;   // -1 = pas de maitre
            for (int s2 = 0; s2 < 12; s2++)
                if ((CorrMaitreTrad[s2] == pl ||
                     (CorrMaitreMod[s2] == pl && CorrMaitreTrad[s2] != pl)) &&
                    !secteurs.Contains(s2))
                    secteurs.Add(s2);
        }

        // --- 1. anneau du zodiaque : fonds colores selon les preferences ---
        var rectExt = new RectangleF((float)(cx - CExt), (float)(cy - CExt),
                                     (float)(2 * CExt), (float)(2 * CExt));
        for (int s = 0; s < 12; s++)
        {
            float debut = (float)(180 - (s * 30 + 30) + rot);
            using (var b = new SolidBrush(Prefs.CouleursSignes[Sa(s)]))
                g.FillPie(b, rectExt, debut, 30F);
        }
        // signes allumes : voile jaune sur le secteur
        foreach (int sAll in secteurs)
        {
            float debutA = (float)(180 - (sAll * 30 + 30) + rot);
            using (var bA = new SolidBrush(Color.FromArgb(110, Prefs.CouleurAllumage)))
                g.FillPie(bA, rectExt, debutA, 30F);
        }
        g.FillEllipse(Brushes.White, (float)(cx - CInt), (float)(cy - CInt),
                      (float)(2 * CInt), (float)(2 * CInt));

        // --- 2. cercles du zodiaque ---
        using (var penNoir = new Pen(Color.Black, 1.2F))
        {
            g.DrawEllipse(penNoir, (float)(cx - CExt), (float)(cy - CExt),
                          (float)(2 * CExt), (float)(2 * CExt));
            g.DrawEllipse(penNoir, (float)(cx - CInt), (float)(cy - CInt),
                          (float)(2 * CInt), (float)(2 * CInt));

            // --- 3. graduations tous les 5 degres (alternee 1/8 - 1/4) ---
            using (var penGris = new Pen(Color.FromArgb(110, 110, 110)))
            {
                for (int s = 0; s < 12; s++)
                {
                    // separation de signe : toute la bande
                    g.DrawLine(penNoir, Pt(cx, cy, CInt, s * 30), Pt(cx, cy, CExt, s * 30));
                    for (int d = 5; d < 30; d += 5)
                    {
                        double profondeur = (d % 10 == 0) ? (CExt - CInt) / 4.0 : (CExt - CInt) / 8.0;
                        g.DrawLine(penGris, Pt(cx, cy, CExt, s * 30 + d),
                                   Pt(cx, cy, CExt - profondeur, s * 30 + d));
                    }
                }
            }
        }

        // --- 4. constellations et glyphe central en sideral ; glyphes historiques sinon ---
        if (modeConstellations)
        {
            // Apres les separateurs, comme dans la maquette validee : les traits
            // peuvent depasser dans les secteurs voisins, sans clipping.
            DessineConstellations(g, cx, cy, CInt, CExt, i);
            DessineGlyphesSignesConstellations(g, cx, cy, CInt, CExt, i);
        }
        else
        {
            // Tropical et tibetain : ombre noire puis couleur d'element, inchanges.
            for (int s = 0; s < 12; s++)
            {
                var pt = PtF(cx, cy, Cmi, s * 30.0 + 15.0);
                SizeF ts = g.MeasureString(Calcul.GlyphesSignes[Sa(s)], fSigne);
                float x = pt.X - ts.Width / 2, y = pt.Y - ts.Height / 2;
                if (secteurs.Contains(Sa(s)))   // signe concerne : disque jaune
                    using (var bA = new SolidBrush(Color.FromArgb(160, Prefs.CouleurAllumage)))
                        g.FillEllipse(bA, x - 4, y - 3, ts.Width + 8, ts.Height + 6);
                g.DrawString(Calcul.GlyphesSignes[Sa(s)], fSigne, Brushes.Black, x + 1.5F, y + 1.5F);
                g.DrawString(Calcul.GlyphesSignes[Sa(s)], fSigne, new SolidBrush(CouleurElement(Sa(s))), x, y);
            }
        }

        // --- 5. lignes de maisons (vertes), du zodiaque vers l'exterieur ---
        for (int h = 1; h <= 12; h++)
        {
            bool angle = (h == 1 || h == 4 || h == 7 || h == 10);
            using (var penH = new Pen(CouleurMaison, angle ? 2F : 1F))
                g.DrawLine(penH, Pt(cx, cy, CExt, c.Cusps[h]), Pt(cx, cy, Cpour, c.Cusps[h]));
            // numero de maison au-dela de Cpour
            var pt = PtF(cx, cy, Cpour + 26, c.Cusps[h]);
            SizeF ts = g.MeasureString(Romain(h), fRomain);
            g.DrawString(Romain(h), fRomain, new SolidBrush(CouleurMaison),
                         pt.X - ts.Width / 2, pt.Y - ts.Height / 2);
        }

        // --- 6. fleches ASC / DSC (horizontales) ---
        Fleche(g, cx, cy, CExt, Cpour, rot, "ASC");
        Fleche(g, cx, cy, CExt, Cpour, rot + 180.0, "DSC");

        // --- 7. aspects : conjonction = hachures jaunes hors du zodiaque,
        //         autres = lignes a l'interieur de CInt ---
        foreach (var a in Calcul.Aspects(c))
        {
            Color coul = CouleurAspect(a.Type);
            if (a.Type == 0)
            {
                // hachure entre les deux planetes, de CExt+2 a CExt+15
                for (int o = 2; o <= 15; o++)
                {
                    var p1 = PtF(cx, cy, CExt + o, c.Lon[a.I]);
                    var p2 = PtF(cx, cy, CExt + o, c.Lon[a.J]);
                    using (var pen = new Pen(coul))
                        g.DrawLine(pen, p1, p2);
                }
            }
            else
            {
                // aspects mineurs : trait pointille, comme dans le BCB5
                bool mineur = a.Type >= 5;
                var p1 = PtF(cx, cy, CInt, c.Lon[a.I]);
                var p2 = PtF(cx, cy, CInt, c.Lon[a.J]);
                using (var pen = new Pen(coul, mineur ? 1F : 1.4F))
                {
                    if (mineur) pen.DashStyle = DashStyle.Dash;
                    g.DrawLine(pen, p1, p2);
                }
            }
        }

        // aspects aux angles (ASC/MC) : memes conventions de trace que les
        // aspects entre planetes ; liste vide si la preference est decochee
        foreach (var a in Calcul.AspectsAngles(c))
        {
            Color coul = CouleurAspect(a.Type);
            double lonAngle = a.Angle == 0 ? c.Asc : c.Mc;
            if (a.Type == 0)
            {
                // conjonction : hachures hors du zodiaque, de CExt+2 a CExt+15
                for (int o = 2; o <= 15; o++)
                {
                    var p1 = PtF(cx, cy, CExt + o, a.Lon);
                    var p2 = PtF(cx, cy, CExt + 17 - o, lonAngle);
                    using (var pen = new Pen(coul))
                        g.DrawLine(pen, p1, p2);
                }
            }
            else
            {
                // aspects mineurs : trait pointille, comme dans le BCB5
                bool mineur = a.Type >= 5;
                var p1 = PtF(cx, cy, CInt, a.Lon);
                var p2 = PtF(cx, cy, CInt, lonAngle);
                using (var pen = new Pen(coul, mineur ? 1F : 1.4F))
                {
                    if (mineur) pen.DashStyle = DashStyle.Dash;
                    g.DrawLine(pen, p1, p2);
                }
            }
        }

        // --- 8. planetes et corps supplementaires : A L'EXTERIEUR du zodiaque ---
        // nom non vide pour les etoiles fixes : affiche a cote du glyphe
        var corps = new List<(double lon, string gl, string nom, bool retro, Color coul)>();
        for (int p = 0; p <= 9; p++)
            corps.Add((Calcul.Norme360(c.Lon[p]), Calcul.GlyphesPlanetes[p], "", c.Retro[p], Color.Black));
        foreach (var ex in c.Extra)
        {
            Color coul = ex.Genre == 3 ? Color.DarkSlateGray : Color.Black;
            corps.Add((Calcul.Norme360(ex.Lon), ex.Glyphe,
                       ex.Genre == 3 ? ex.Nom : "", ex.RetroAffiche, coul));
        }

        // planetes/asteroides : empilement radial (comme en BCB5), +26 px
        // par collision < 8 degres avec les corps de la meme zone.
        // etoiles fixes : posees sur le rayon des numeros de maisons
        // (Cpour + 26), bien au-dela des planetes empilees ; le nom en
        // petit caractere est ecrit SOUS le glyphe (vers l'interieur).
        double[] ecart = new double[corps.Count];
        for (int p = 0; p < corps.Count; p++)
        {
            bool etoile = corps[p].nom != "";
            double dist = etoile ? Cpour + 26 : CExt + 42;
            for (int q = 0; q < p; q++)
                if ((corps[q].nom != "") == etoile && AngMin(corps[p].lon, corps[q].lon) < 8)
                    dist += 26;
            ecart[p] = dist;
        }

        for (int p = 0; p < corps.Count; p++)
        {
            var corpsI = corps[p];
            bool etoile = corpsI.nom != "";
            // trait fin du bord du zodiaque a la planete (plus long pour les etoiles)
            using (var penL = new Pen(Color.FromArgb(150, 150, 150)))
                g.DrawLine(penL, Pt(cx, cy, CExt, corpsI.lon),
                           Pt(cx, cy, etoile ? ecart[p] - 14 : CExt + 30, corpsI.lon));

            var pGlyph = PtF(cx, cy, ecart[p], corpsI.lon);
            SizeF ts = g.MeasureString(corpsI.gl, fGlyphe);
            if (Allume(corpsI.lon))
            {
                // corps allume : trait epais orange et disque jaune
                using (var penA = new Pen(Color.FromArgb(230, Prefs.CouleurAllumage), 2.4F))
                    g.DrawLine(penA, Pt(cx, cy, CExt, corpsI.lon),
                               Pt(cx, cy, etoile ? ecart[p] - 14 : ecart[p], corpsI.lon));
                using (var bA = new SolidBrush(Color.FromArgb(160, Prefs.CouleurAllumage)))
                    g.FillEllipse(bA, pGlyph.X - ts.Width / 2 - 3,
                                  pGlyph.Y - ts.Height / 2 - 3,
                                  ts.Width + 6, ts.Height + 7);
            }
            using (var b = new SolidBrush(corpsI.coul))
                g.DrawString(corpsI.gl, fGlyphe, b, pGlyph.X - ts.Width / 2, pGlyph.Y - ts.Height / 2);

            // retrograde : petit R a cote du glyphe
            if (corpsI.retro)
                g.DrawString("R", fRetro, Brushes.DimGray, pGlyph.X + ts.Width / 2 - 4, pGlyph.Y + 4);

            // etoile fixe : nom en petit caractere SOUS le glyphe (vers
            // l'interieur), sur la bande vide entre Cpour et le glyphe
            if (etoile)
            {
                var pNom = PtF(cx, cy, ecart[p] - 20, corpsI.lon);
                SizeF tn = g.MeasureString(corpsI.nom, fPetit);
                g.DrawString(corpsI.nom, fPetit, BleuEtoile,
                             pNom.X - tn.Width / 2, pNom.Y - tn.Height / 2);
            }
        }

        // --- 8bis. Part de Fortune : roue seulement (formule utilisateur) ---
        // Asc + distance dirigee Lune -> Soleil dans l'ordre des signes.
        // Trace inspire du BCB5 (giastro.cpp:581-588) : trait du zodiaque vers
        // l'exterieur et glyphe ⊗, sans l'ajouter a Carte.Extra.
        if (c.HasPartFortune)
        {
            double lonPF = Calcul.Norme360(c.PartFortune);
            double rPF = CExt + 30;
            using (var penPF = new Pen(Color.Black, 1.2F))
                g.DrawLine(penPF, Pt(cx, cy, CExt, lonPF), Pt(cx, cy, rPF, lonPF));
            var pPF = PtF(cx, cy, rPF, lonPF);
            const string glyphePF = "⊗";
            SizeF tsPF = g.MeasureString(glyphePF, fGlyphe);
            g.DrawString(glyphePF, fGlyphe, Brushes.Black,
                         pPF.X - tsPF.Width / 2, pPF.Y - tsPF.Height / 2);
        }

        // --- 8b. positions actuelles (menu Voir, comme planact du BCB5) :
        //         glyphes cyan sur l'extreme pourtour, sans asteroides ---
        if (positionsAct && !enImpression)
        {
            var trans = Calcul.PositionsActuelles(dtpDate.Value);
            double ecartT = Cpour + 56;   // au-dela des numeros de maisons
            foreach (var t in trans)
            {
                using (var penC = new Pen(CouleurPosAct))
                    g.DrawLine(penC, Pt(cx, cy, Cpour + 40, t.Lon),
                               Pt(cx, cy, ecartT - 12, t.Lon));
                var pt = PtF(cx, cy, ecartT, t.Lon);
                SizeF tt = g.MeasureString(t.Glyphe, fGlyphe);
                using (var bPos = new SolidBrush(CouleurPosAct))
                    g.DrawString(t.Glyphe, fGlyphe, bPos,
                                 pt.X - tt.Width / 2, pt.Y - tt.Height / 2);
                if (t.RetroAffiche)
                    g.DrawString("R", fRetro, Brushes.Gray,
                                 pt.X + tt.Width / 2 - 4, pt.Y + 4);
            }
        }

    }

    // Position dans la base locale d'un secteur : x suit la tangent (longitude
    // croissante), y suit la radiale (positif vers l'exterieur). C'est la meme
    // convention que la maquette A elargie et que PtF/Pt.
    PointF PointLocalConstellation(double cx, double cy, double rMid,
                                   double centre, double x, double y)
    {
        var origine = PtF(cx, cy, rMid, centre);
        double a = (centre - rot) * Math.PI / 180.0;
        double rx = -Math.Cos(a), ry = Math.Sin(a);
        double tx = Math.Sin(a), ty = Math.Cos(a);
        return new PointF((float)(origine.X + tx * x + rx * y),
                          (float)(origine.Y + ty * x + ry * y));
    }

    // Constellations schématiques normalisées dans la bande sidérale. Les
    // longitudes servent uniquement a former le dessin : elles ne modifient
    // ni la carte, ni les positions astrologiques, ni leur precession.
    void DessineConstellations(Graphics g, double cx, double cy,
                               double CInt, double CExt, double i)
    {
        double rMid = (CInt + CExt) / 2.0;
        double bande = CExt - CInt;
        double largeurSecteur = 2.0 * rMid * Math.Sin(Math.PI / 12.0);
        float trait = Math.Max(1F, (float)i / 300F);
        float echelleEtoiles = Math.Max(0.45F, (float)i / 850F * 0.9F);
        float rayonMin = Math.Max(1.25F, 2F * (float)i / 850F);

        (Color Couleur, float Rayon) StyleEtoile(int magnitude)
        {
            if (magnitude <= 2) return (Color.FromArgb(178, 34, 34), 5F);
            if (magnitude == 3) return (Color.FromArgb(184, 134, 11), 4F);
            if (magnitude == 4) return (Color.FromArgb(31, 78, 121), 3F);
            return (Color.FromArgb(80, 110, 140), 2F);
        }

        using var penLigne = new Pen(Color.FromArgb(31, 78, 121), trait);
        penLigne.LineJoin = LineJoin.Round;
        penLigne.StartCap = LineCap.Round;
        penLigne.EndCap = LineCap.Round;
        using var penContour = new Pen(Color.FromArgb(255, 253, 245),
                                       Math.Max(0.7F, trait * 0.45F));

        foreach (var constellation in ConstellationsZodiacales.Toutes)
        {
            // Deplier les longitudes autour du centre du signe evite la coupure
            // 359/0 degres, notamment pour les Poissons.
            var bruts = new Dictionary<int, (double X, double Y)>();
            double minX = double.MaxValue, maxX = double.MinValue;
            double minY = double.MaxValue, maxY = double.MinValue;
            foreach (var etoile in constellation.Etoiles)
            {
                double lon = constellation.Centre + Calcul.Norme360(
                    etoile.Longitude - constellation.Centre + 180.0) - 180.0;
                bruts.Add(etoile.Numero, (lon, etoile.Latitude));
                minX = Math.Min(minX, lon); maxX = Math.Max(maxX, lon);
                minY = Math.Min(minY, etoile.Latitude); maxY = Math.Max(maxY, etoile.Latitude);
            }

            double midX = (minX + maxX) / 2.0, midY = (minY + maxY) / 2.0;
            double largeur = Math.Max(maxX - minX, 0.1);
            double hauteur = Math.Max(maxY - minY, 0.1);
            double echelle = Math.Min(bande * 0.72 / hauteur,
                                      largeurSecteur * 1.45 / largeur);
            var points = new Dictionary<int, PointF>();
            foreach (var etoile in constellation.Etoiles)
            {
                var brut = bruts[etoile.Numero];
                double x = (brut.X - midX) * echelle;
                double y = (brut.Y - midY) * echelle;
                points.Add(etoile.Numero,
                           PointLocalConstellation(cx, cy, rMid, constellation.Centre, x, y));
            }

            foreach (var ligne in constellation.Lignes)
            {
                var pts = new PointF[ligne.Length];
                for (int k = 0; k < ligne.Length; k++) pts[k] = points[ligne[k]];
                if (pts.Length >= 2) g.DrawLines(penLigne, pts);
            }
            foreach (var etoile in constellation.Etoiles)
            {
                var style = StyleEtoile(etoile.Magnitude);
                float rayon = Math.Max(rayonMin, style.Rayon * echelleEtoiles);
                var p = points[etoile.Numero];
                float x = p.X - rayon, y = p.Y - rayon, d = 2F * rayon;
                using var b = new SolidBrush(style.Couleur);
                g.FillEllipse(b, x, y, d, d);
                g.DrawEllipse(penContour, x, y, d, d);
            }
        }
    }

    // Glyphe du signe en petit au centre du secteur (mi-longueur, mi-bande).
    // Le voile jaune d'allumage est deja peint dans le fond du secteur.
    void DessineGlyphesSignesConstellations(Graphics g, double cx, double cy,
                                            double CInt, double CExt, double i)
    {
        double rMid = (CInt + CExt) / 2.0;
        float taille = Math.Max(7F, Math.Min(19F, (float)i / 45F));
        float halo = Math.Max(1F, taille / 6F);
        using var police = new Font("Segoe UI Symbol", taille);
        using var bTexte = new SolidBrush(Color.FromArgb(122, 78, 0));

        for (int s = 0; s < 12; s++)
        {
            string glyphe = Calcul.GlyphesSignes[Sa(s)];
            double centre = ConstellationsZodiacales.Toutes[s].Centre;
            var pt = PtF(cx, cy, rMid, centre);
            SizeF ts = g.MeasureString(glyphe, police);
            float x = pt.X - ts.Width / 2, y = pt.Y - ts.Height / 2;
            using var bHalo = new SolidBrush(Prefs.CouleursSignes[Sa(s)]);
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                {
                    if (dx == 0 && dy == 0) continue;
                    g.DrawString(glyphe, police, bHalo, x + dx * halo, y + dy * halo);
                }
            g.DrawString(glyphe, police, bTexte, x, y);
        }
    }

    // fleche d'angle : ligne du zodiaque a Cpour, pointe a l'exterieur, etiquette
    void Fleche(Graphics g, double cx, double cy, double rDebut, double rFin, double lon, string texte)
    {
        var p1 = PtF(cx, cy, rDebut, lon);
        var p2 = PtF(cx, cy, rFin, lon);
        using (var pen = new Pen(CouleurMaison, 2F))
            g.DrawLine(pen, p1, p2);
        // pointe de fleche a l'exterieur
        double a = (lon - rot) * Math.PI / 180.0;
        double dx = -Math.Cos(a), dy = Math.Sin(a);      // direction sortante
        var pTip = new PointF((float)(p2.X + dx * 10), (float)(p2.Y + dy * 10));
        var pA1 = new PointF((float)(p2.X - dx * 2 - dy * 5), (float)(p2.Y - dy * 2 + dx * 5));
        var pA2 = new PointF((float)(p2.X - dx * 2 + dy * 5), (float)(p2.Y - dy * 2 - dx * 5));
        using (var pen = new Pen(CouleurMaison, 2F))
        {
            g.DrawLine(pen, pTip, pA1);
            g.DrawLine(pen, pTip, pA2);
        }
        var pt = PtF(cx, cy, rFin + 30, lon);
        SizeF ts = g.MeasureString(texte, fRomain);
        g.DrawString(texte, fRomain, new SolidBrush(CouleurMaison),
                     pt.X - ts.Width / 2, pt.Y - ts.Height / 2);
    }

    // clic gauche dans la roue : allume le signe ou le corps clique et ses
    // correspondances (maitres, planetes du signe, disposant, gouvernements) ;
    // re-clic sur le meme element ou clic dans le vide : tout eteint
    void Roue_MouseClick(object sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || Prefs.Zodiaque == 3) return;
        ElementSous(e.Location, out int sg, out int pl, out Corps exT, out bool surCorps, out int mai);
        if (sg >= 0)
        {
            bool pareil = (allSigne == sg && allPlanete < 0 && allMaison == 0 && !allCorpsActif);
            ToutEteint();
            if (!pareil) allSigne = sg;      // re-clic : eteint
        }
        else if (pl >= 0)
        {
            bool pareil = (allPlanete == pl && allSigne < 0 && allMaison == 0 && !allCorpsActif);
            ToutEteint();
            if (!pareil) allPlanete = pl;    // re-clic : eteint
        }
        else if (surCorps)
        {
            bool pareil = allCorpsActif && allCorps.Nom == exT.Nom &&
                          Math.Abs(allCorps.Lon - exT.Lon) < 0.01;
            ToutEteint();
            if (!pareil) { allCorpsActif = true; allCorps = exT; }
        }
        else if (mai >= 1)
        {
            bool pareil = (allMaison == mai && allSigne < 0 && allPlanete < 0 && !allCorpsActif);
            ToutEteint();
            if (!pareil) allMaison = mai;    // re-clic : eteint
        }
        // clic en dehors d'un element : aucun changement (l'extinction
        // se fait en re-cliquant sur le meme glyphe)
        roue.Invalidate();
    }

    void ToutEteint()
    {
        allSigne = -1; allPlanete = -1; allMaison = 0; allCorpsActif = false;
    }

    // item d'information du menu (non cliquable) ; titre en gras
    static ToolStripMenuItem InfoItem(string txt, bool titre = false)
    {
        var it = new ToolStripMenuItem(txt) { Enabled = false };
        if (titre) it.Font = new Font(it.Font, FontStyle.Bold);
        return it;
    }

    // item "Ouvrir l'arbre dans une fenetre..." : ouvre la fenetre des
    // correspondances (TreeView) avec l'arbre construit a la demande
    ToolStripMenuItem ItemFenetre(string titre, Func<TreeNode[]> arbre)
    {
        var it = new ToolStripMenuItem(Textes.T("Ouvrir l'arbre dans une fen\u00eatre..."));
        it.Font = new Font(it.Font, FontStyle.Bold);
        it.Click += (s, e) => new CorrespondancesForm(titre, arbre()).Show(this);
        return it;
    }

    // position "12\u00b034' Scorpion M05 R"
    string PosTxt(double lon, bool retro)
    {
        int sB = Calcul.SigneDe(lon);           // signe brut (non inverse)
        int s = Sa(sB);
        double d = Calcul.Norme360(lon) - sB * 30.0;
        int m = Calcul.MaisonDe(c, lon);
        string mai = m >= 1 ? " " + Textes.AbbrMaison + m.ToString("00") : "";
        return string.Format("{0:00}\u00b0{1:00}' {2}{3}{4}", (int)d,
                             (int)((d - (int)d) * 60.0), Textes.T(Calcul.NomsSignes[s]),
                             mai, retro ? " R" : "");
    }

    string MaisonTxt(double lon)
    {
        int m = Calcul.MaisonDe(c, lon);
        return m >= 1 ? Textes.T(" \u2014 Maison ") + Romain(m) : "";
    }

    // ce qui se trouve sous la souris dans la roue : le signe de l'anneau
    // du zodiaque, ou le corps le plus proche hors du zodiaque
    void ElementSous(Point pt, out int signe, out int planete,
                     out Corps corpsTrouve, out bool surCorps, out int maison)
    {
        signe = -1; planete = -1; surCorps = false; corpsTrouve = default;
        maison = 0;
        if (Prefs.Zodiaque == 3) return;        // carte carree : non gere
        int w = roue.ClientSize.Width, ht = roue.ClientSize.Height;
        int cx = w / 2, cy = ht / 2;
        double i = Math.Min(w, ht) / 2.0 - 8;
        if (i < 220) return;
        double CInt = i * (ModeConstellations ? 0.22 : 0.30),
               CExt = i * 0.46, Cpour = i * 0.70;
        double dx = pt.X - cx, dy = pt.Y - cy;
        double dist = Math.Sqrt(dx * dx + dy * dy);
        if (dist < CInt || dist > i) return;    // centre ou au-dela de la roue
        // angle -> longitude (meme convention que PtF : rot a gauche)
        double a = Math.Atan2(dy, -dx) * 180.0 / Math.PI;
        double lon = Calcul.Norme360(rot + a);
        if (dist <= CExt) { signe = Calcul.SigneDe(lon); return; }
        // numeros de maisons (poses au-dela de Cpour) : clic pres d'une cuspide
        if (dist > Cpour - 10)
        {
            for (int h = 1; h <= 12; h++)
                if (AngMin(lon, c.Cusps[h]) < 5) { maison = h; return; }
        }
        // hors du zodiaque : corps le plus proche en angle (tolerance 7 deg)
        double meilleur = 7;
        for (int p = 0; p <= 9; p++)
        {
            double d = AngMin(lon, c.Lon[p]);
            if (d < meilleur) { meilleur = d; planete = p; surCorps = true; }
        }
        foreach (var ex in c.Extra)
        {
            double d = AngMin(lon, ex.Lon);
            if (d < meilleur)
            { meilleur = d; planete = -1; corpsTrouve = ex; surCorps = true; }
        }
    }

    // arbre de correspondances d'un signe : element, maitres (avec leur
    // position dans le theme), exaltation, chute, corps poses dans le signe
    void MontreMenuSigne(int s0, Point pt)
    {
        int s = Sa(s0);         // signe affiche (inverse hemisphere sud tropical)
        var menu = new ContextMenuStrip();
        menu.Items.Add(ItemFenetre(Textes.T("Correspondances \u2014 ") + Textes.T(Calcul.NomsSignes[s]) +
                                   " \u2014 " + th.Nom, () => ArbreSigne(s)));
        menu.Items.Add(InfoItem(Calcul.GlyphesSignes[s] + " " + Textes.T(Calcul.NomsSignes[s]), true));
        menu.Items.Add(InfoItem(Textes.T("\u00c9l\u00e9ment ") + Textes.T(CorrElements[s % 4]) + " \u2014 " +
                                Textes.T(CorrModes[s % 3]) + " \u2014 " + (s % 2 == 0 ? "Yang" : "Yin")));
        int mt = CorrMaitreTrad[s], mm = CorrMaitreMod[s];
        if (mt >= 0)
            menu.Items.Add(InfoItem(Textes.T("Maître diurne : ") + Calcul.GlyphesPlanetes[mt] + " " +
                                Textes.T(Calcul.NomsPlanetes[mt]) + Textes.T(" \u2014 en ") +
                                PosTxt(c.Lon[mt], c.Retro[mt])));
        if (mm != mt && mm >= 0)
            menu.Items.Add(InfoItem(Textes.T("Maître nocturne : ") + Calcul.GlyphesPlanetes[mm] + " " +
                                    Textes.T(Calcul.NomsPlanetes[mm]) + Textes.T(" \u2014 en ") +
                                    PosTxt(c.Lon[mm], c.Retro[mm])));
        if (CorrExalte[s] >= 0)
        {
            int e = CorrExalte[s];
            menu.Items.Add(InfoItem(Textes.T("Exaltation : ") + Calcul.GlyphesPlanetes[e] + " " +
                                    Textes.T(Calcul.NomsPlanetes[e]) + Textes.T(" \u2014 en ") +
                                    PosTxt(c.Lon[e], c.Retro[e])));
        }
        if (CorrChute[s] >= 0)
        {
            int e = CorrChute[s];
            menu.Items.Add(InfoItem(Textes.T("Chute : ") + Calcul.GlyphesPlanetes[e] + " " +
                                    Textes.T(Calcul.NomsPlanetes[e]) + Textes.T(" \u2014 en ") +
                                    PosTxt(c.Lon[e], c.Retro[e])));
        }
        int op = (s + 6) % 12;
        menu.Items.Add(InfoItem(Textes.T("Signe oppos\u00e9 : ") + Calcul.GlyphesSignes[op] + " " +
                                Textes.T(Calcul.NomsSignes[op])));
        // corps du theme poses dans ce signe, tries par degre croissant
        var dans = new List<(double deg, string txt)>();
        for (int p = 0; p <= 9; p++)
            if (Sa(Calcul.SigneDe(c.Lon[p])) == s)
                dans.Add((Calcul.Norme360(c.Lon[p]) - Calcul.SigneDe(c.Lon[p]) * 30.0,
                          Calcul.GlyphesPlanetes[p] + " " + PosTxt(c.Lon[p], c.Retro[p])));
        foreach (var ex in c.Extra)
            if (Sa(Calcul.SigneDe(ex.Lon)) == s)
                dans.Add((Calcul.Norme360(ex.Lon) - Calcul.SigneDe(ex.Lon) * 30.0,
                          ex.Glyphe + " " + PosTxt(ex.Lon, ex.RetroAffiche)));
        dans.Sort((u, v) => u.deg.CompareTo(v.deg));
        menu.Items.Add(InfoItem(dans.Count > 0
            ? Textes.T("Dans ce signe : ") + string.Join("   ", dans.ConvertAll(x => x.txt))
            : Textes.T("Aucun corps du th\u00e8me dans ce signe")));
        menu.Show(roue, pt);
    }

    // arbre de correspondances d'une planete du theme : signe, maison,
    // disposant, signes gouvernes, exaltation, aspects
    void MontreMenuPlanete(int p, Point pt)
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add(ItemFenetre(Textes.T("Correspondances \u2014 ") + Calcul.GlyphesPlanetes[p] +
                                   " " + Textes.T(Calcul.NomsPlanetes[p]) + " \u2014 " + th.Nom,
                                   () => ArbrePlanete(p)));
        int s = Sa(Calcul.SigneDe(c.Lon[p]));
        menu.Items.Add(InfoItem(Calcul.GlyphesPlanetes[p] + " " + Textes.T(Calcul.NomsPlanetes[p]) +
                                (c.Retro[p] ? " R" : ""), true));
        menu.Items.Add(InfoItem(Calcul.GlyphesSignes[s] + Textes.T(" en ") + PosTxt(c.Lon[p], false) +
                                MaisonTxt(c.Lon[p])));
        int mt = CorrMaitreTrad[s], mm = CorrMaitreMod[s];
        if (p == mt || p == mm)
            menu.Items.Add(InfoItem(Textes.T("Ma\u00eetre du ") + Textes.T(Calcul.NomsSignes[s]) +
                                    Textes.T(" (en domicile)")));
        else
        {
            int md = mt >= 0 ? mt : mm;   // disposant : diurne, sinon nocturne
            string lblD = mt >= 0 ? Textes.T("Disposant diurne : ") : Textes.T("Disposant nocturne : ");
            menu.Items.Add(InfoItem(lblD + Calcul.GlyphesPlanetes[md] + " " +
                                    Textes.T(Calcul.NomsPlanetes[md]) + Textes.T(" (ma\u00eetre du ") +
                                    Textes.T(Calcul.NomsSignes[s]) + Textes.T(") \u2014 en ") +
                                    PosTxt(c.Lon[md], c.Retro[md])));
        }
        string maitr = "";
        for (int s2 = 0; s2 < 12; s2++)
        {
            if (CorrMaitreTrad[s2] == p || (CorrMaitreMod[s2] == p && CorrMaitreTrad[s2] != p))
                maitr += (maitr == "" ? "" : ", ") + Calcul.GlyphesSignes[s2] + " " + Textes.T(Calcul.NomsSignes[s2]);
        }
        if (maitr != "")
            menu.Items.Add(InfoItem(Textes.T("Ma\u00eetre de : ") + maitr));
        string exal = "";
        for (int s2 = 0; s2 < 12; s2++)
            if (CorrExalte[s2] == p)
                exal = Calcul.GlyphesSignes[s2] + " " + Textes.T(Calcul.NomsSignes[s2]);
        if (exal != "")
            menu.Items.Add(InfoItem(Textes.T("Exalt\u00e9 en : ") + exal));
        AjouteAspects(menu, c.Lon[p], p);
        menu.Show(roue, pt);
    }

    // arbre de correspondances d'un corps supplementaire (Lilith, noeud,
    // asteroide, etoile fixe) : signe, maison, disposant, aspects
    void MontreMenuCorps(Corps ex, Point pt)
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add(ItemFenetre(Textes.T("Correspondances \u2014 ") + ex.Glyphe + " " + Textes.T(ex.Nom) +
                                   " \u2014 " + th.Nom, () => ArbreCorps(ex)));
        int s = Sa(Calcul.SigneDe(ex.Lon));
        menu.Items.Add(InfoItem(ex.Glyphe + " " + Textes.T(ex.Nom) + (ex.RetroAffiche ? " R" : ""), true));
        menu.Items.Add(InfoItem(Calcul.GlyphesSignes[s] + Textes.T(" en ") + PosTxt(ex.Lon, false) +
                                MaisonTxt(ex.Lon)));
        int mt = CorrMaitreTrad[s];
        int md = mt >= 0 ? mt : CorrMaitreMod[s];   // diurne, sinon nocturne
        string lblD = mt >= 0 ? Textes.T("Disposant diurne : ") : Textes.T("Disposant nocturne : ");
        menu.Items.Add(InfoItem(lblD + Calcul.GlyphesPlanetes[md] + " " +
                                Textes.T(Calcul.NomsPlanetes[md]) + Textes.T(" (ma\u00eetre du ") +
                                Textes.T(Calcul.NomsSignes[s]) + Textes.T(") \u2014 en ") +
                                PosTxt(c.Lon[md], c.Retro[md])));
        AjouteAspects(menu, ex.Lon, -1);
        menu.Show(roue, pt);
    }

    // lignes des aspects d'un corps avec les 10 planetes du theme
    // (orbes du BCB5 ; mineurs seulement si la preference les active)
    List<string> LignesAspects(double lon, int p)
    {
        var res = new List<string>();
        int[] angle = { 0, 60, 90, 120, 180, 30, 45, 72, 135, 144, 150 };
        double[] orb = Prefs.Orbes;   // orbes reglables en Preferences
        int n = Prefs.AspectsMineurs ? 11 : 5;
        for (int i = 0; i <= 9; i++)
        {
            if (i == p) continue;
            double d = Math.Abs(Calcul.Norme360(lon - c.Lon[i]));
            if (d > 180) d = 360 - d;
            for (int k = 0; k < n; k++)
            {
                if (Math.Abs(d - angle[k]) <= orb[k])
                {
                    res.Add(string.Format(Textes.T("{0} {1} {2} {3}  (orbe {4:0.0}\u00b0)"),
                        Calcul.TransSym[k], Textes.T(CorrNomsAspects[k]),
                        Calcul.GlyphesPlanetes[i], Textes.T(Calcul.NomsPlanetes[i]), d - angle[k]));
                    break;      // le majeur a la priorite (teste en premier)
                }
            }
        }
        if (Prefs.AspectsAngles)
        {
            string[] nomsAngles = { "Ascendant", Textes.T("Milieu du ciel") };
            double[] angles = { c.Asc, c.Mc };
            for (int a = 0; a < 2; a++)
            {
                double d = Math.Abs(Calcul.Norme360(lon - angles[a]));
                if (d > 180) d = 360 - d;
                for (int k = 0; k < n; k++)
                {
                    if (Math.Abs(d - angle[k]) <= orb[k])
                    {
                        res.Add(string.Format(Textes.T("{0} {1} {2}  (orbe {3:0.0}\u00b0)"),
                            Calcul.TransSym[k], Textes.T(CorrNomsAspects[k]), nomsAngles[a], d - angle[k]));
                        break;
                    }
                }
            }
        }
        return res;
    }

    void AjouteAspects(ContextMenuStrip menu, double lon, int p)
    {
        var lignes = LignesAspects(lon, p);
        if (lignes.Count == 0)
            menu.Items.Add(InfoItem(Textes.T("Aucun aspect")));
        else
            foreach (string l in lignes)
                menu.Items.Add(InfoItem(l));
    }

    // arbre de correspondances d'une maison : cuspide (avec son maetre),
    // maison opposee, corps poses dans la maison
    void MontreMenuMaison(int h, Point pt)
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add(ItemFenetre(Textes.T("Correspondances \u2014 ") + Textes.T("Maison ") + Romain(h) +
                                   " \u2014 " + th.Nom, () => ArbreMaison(h)));
        menu.Items.Add(InfoItem(Textes.T("Maison ") + Romain(h), true));
        int s = Sa(Calcul.SigneDe(c.Cusps[h]));
        menu.Items.Add(InfoItem(Textes.T("Cuspide en ") + Calcul.GlyphesSignes[s] + " " +
                                PosTxt(c.Cusps[h], false)));
        int mt = CorrMaitreTrad[s], mm = CorrMaitreMod[s];
        if (mt >= 0)
            menu.Items.Add(InfoItem(Textes.T("Disposant diurne : ") + Calcul.GlyphesPlanetes[mt] + " " +
                                Textes.T(Calcul.NomsPlanetes[mt]) + Textes.T(" \u2014 en ") +
                                PosTxt(c.Lon[mt], c.Retro[mt])));
        if (mm != mt && mm >= 0)
            menu.Items.Add(InfoItem(Textes.T("Disposant nocturne : ") + Calcul.GlyphesPlanetes[mm] + " " +
                                    Textes.T(Calcul.NomsPlanetes[mm]) + Textes.T(" \u2014 en ") +
                                    PosTxt(c.Lon[mm], c.Retro[mm])));
        int hop = h <= 6 ? h + 6 : h - 6;
        int sop = Calcul.SigneDe(c.Cusps[hop]);
        menu.Items.Add(InfoItem(Textes.T("Maison oppos\u00e9e : ") + Romain(hop) + Textes.T(" \u2014 cuspide en ") +
                                Calcul.GlyphesSignes[sop] + " " + PosTxt(c.Cusps[hop], false)));
        var dans = new List<(double deg, string txt)>();
        for (int p = 0; p <= 9; p++)
            if (Calcul.MaisonDe(c, c.Lon[p]) == h)
                dans.Add((Calcul.Norme360(c.Lon[p]), Calcul.GlyphesPlanetes[p] + " " +
                          PosTxt(c.Lon[p], c.Retro[p])));
        foreach (var ex in c.Extra)
            if (Calcul.MaisonDe(c, ex.Lon) == h)
                dans.Add((Calcul.Norme360(ex.Lon), ex.Glyphe + " " + PosTxt(ex.Lon, ex.RetroAffiche)));
        dans.Sort((u, v) => u.deg.CompareTo(v.deg));
        menu.Items.Add(InfoItem(dans.Count > 0
            ? Textes.T("Dans cette maison : ") + string.Join("   ", dans.ConvertAll(x => x.txt))
            : Textes.T("Aucun corps dans cette maison")));
        menu.Show(roue, pt);
    }

    // ---- arbres de la fenetre des correspondances (TreeView) ----

    static TreeNode Noeud(string txt, params TreeNode[] enfants)
    {
        var n = new TreeNode(txt);
        if (enfants.Length > 0) n.Nodes.AddRange(enfants);
        return n;
    }

    // chaine d'une planete du theme : sa position, puis le maetre de son
    // signe, puis le maetre du signe du maetre, jusqu'au domicile
    List<string> ChaineDisposants(int planete)
    {
        var res = new List<string>();
        res.Add(Calcul.GlyphesPlanetes[planete] + " " + Textes.T(Calcul.NomsPlanetes[planete]) +
                Textes.T(" en ") + PosTxt(c.Lon[planete], c.Retro[planete]));
        var vu = new HashSet<int>();
        int cur = planete;
        while (true)
        {
            int s = Sa(Calcul.SigneDe(c.Lon[cur]));
            int mt = CorrMaitreTrad[s], mm = CorrMaitreMod[s];
            int md = mt >= 0 ? mt : mm;   // chaine : diurne, sinon nocturne
            if (cur == mt || cur == mm)
            { res.Add(Textes.T("en domicile dans le ") + Textes.T(Calcul.NomsSignes[s])); break; }
            if (md < 0) break;   // invariant : chaque signe a au moins un maitre
            if (!vu.Add(md)) { res.Add(Textes.T("(boucle de dispositifs)")); break; }
            res.Add(Calcul.GlyphesPlanetes[md] + " " + Textes.T(Calcul.NomsPlanetes[md]) +
                    Textes.T(" en ") + PosTxt(c.Lon[md], c.Retro[md]));
            cur = md;
        }
        return res;
    }

    // noeud complet d'une planete du theme : position, maison, disposant
    // (avec sa chaine), retrograde, aspects
    TreeNode NoeudPlanete(int p)
    {
        int s = Sa(Calcul.SigneDe(c.Lon[p]));
        var enfants = new List<TreeNode>
        {
            Noeud(Calcul.GlyphesSignes[s] + " " + PosTxt(c.Lon[p], false) + MaisonTxt(c.Lon[p]))
        };
        int mt = CorrMaitreTrad[s], mm = CorrMaitreMod[s];
        if (p == mt || p == mm)
            enfants.Add(Noeud(Textes.T("Ma\u00eetre du ") + Textes.T(Calcul.NomsSignes[s]) + Textes.T(" (en domicile)")));
        else
        {
            int md = mt >= 0 ? mt : mm;   // diurne, sinon nocturne
            string lblD = mt >= 0 ? Textes.T("Disposant diurne : ") : Textes.T("Disposant nocturne : ");
            var nD = Noeud(lblD + Calcul.GlyphesPlanetes[md] + " " +
                           Textes.T(Calcul.NomsPlanetes[md]) + Textes.T(" (ma\u00eetre du ") +
                           Textes.T(Calcul.NomsSignes[s]) + ")");
            foreach (string li in ChaineDisposants(p)) nD.Nodes.Add(li);
            enfants.Add(nD);
        }
        if (c.Retro[p]) enfants.Add(Noeud(Textes.T("R\u00e9trograde")));
        enfants.Add(NoeudAspects(c.Lon[p], p));
        return Noeud(Calcul.GlyphesPlanetes[p] + " " + Textes.T(Calcul.NomsPlanetes[p]) +
                     (c.Retro[p] ? " R" : ""), enfants.ToArray());
    }

    TreeNode NoeudAspects(double lon, int p)
    {
        var n = new TreeNode(Textes.T("Aspects"));
        foreach (string l in LignesAspects(lon, p)) n.Nodes.Add(l);
        return n;
    }

    // arbre complet des correspondances d'un signe
    public TreeNode[] ArbreSigne(int s0)
    {
        int s = Sa(s0);         // signe affiche (inverse hemisphere sud tropical)
        var racines = new List<TreeNode>
        {
            Noeud(Textes.T("\u00c9l\u00e9ment ") + Textes.T(CorrElements[s % 4]) + " \u2014 " + Textes.T(CorrModes[s % 3]) +
                  " \u2014 " + (s % 2 == 0 ? "Yang" : "Yin"))
        };
        int mt = CorrMaitreTrad[s], mm = CorrMaitreMod[s];
        if (mt >= 0)
        {
            var nMt = Noeud(Textes.T("Maître diurne : ") + Calcul.GlyphesPlanetes[mt] + " " + Textes.T(Calcul.NomsPlanetes[mt]));
            foreach (string li in ChaineDisposants(mt)) nMt.Nodes.Add(li);
            racines.Add(nMt);
        }
        if (mm != mt && mm >= 0)
        {
            var nMm = Noeud(Textes.T("Maître nocturne : ") + Calcul.GlyphesPlanetes[mm] + " " +
                            Textes.T(Calcul.NomsPlanetes[mm]));
            foreach (string li in ChaineDisposants(mm)) nMm.Nodes.Add(li);
            racines.Add(nMm);
        }
        if (CorrExalte[s] >= 0)
        {
            int e = CorrExalte[s];
            racines.Add(Noeud(Textes.T("Exaltation : ") + Calcul.GlyphesPlanetes[e] + " " +
                              Textes.T(Calcul.NomsPlanetes[e]),
                              Noeud(Textes.T("en ") + PosTxt(c.Lon[e], c.Retro[e]))));
        }
        if (CorrChute[s] >= 0)
        {
            int e = CorrChute[s];
            racines.Add(Noeud(Textes.T("Chute : ") + Calcul.GlyphesPlanetes[e] + " " +
                              Textes.T(Calcul.NomsPlanetes[e]),
                              Noeud(Textes.T("en ") + PosTxt(c.Lon[e], c.Retro[e]))));
        }
        int op = (s + 6) % 12;
        racines.Add(Noeud(Textes.T("Signe oppos\u00e9 : ") + Calcul.GlyphesSignes[op] + " " +
                          Textes.T(Calcul.NomsSignes[op])));
        // corps poses dans ce signe, tries par degre croissant
        var items = new List<(double deg, TreeNode n)>();
        for (int p = 0; p <= 9; p++)
            if (Sa(Calcul.SigneDe(c.Lon[p])) == s)
                items.Add((Calcul.Norme360(c.Lon[p]) - Calcul.SigneDe(c.Lon[p]) * 30.0, NoeudPlanete(p)));
        foreach (var ex in c.Extra)
            if (Sa(Calcul.SigneDe(ex.Lon)) == s)
                items.Add((Calcul.Norme360(ex.Lon) - Calcul.SigneDe(ex.Lon) * 30.0,
                           Noeud(ex.Glyphe + " " + Textes.T(ex.Nom) + (ex.RetroAffiche ? " R" : "") +
                                 " \u2014 " + PosTxt(ex.Lon, false) + MaisonTxt(ex.Lon),
                                 NoeudAspects(ex.Lon, -1))));
        items.Sort((u, v) => u.deg.CompareTo(v.deg));
        if (items.Count > 0)
        {
            var nDans = new TreeNode(Textes.T("Dans ce signe"));
            foreach (var it in items) nDans.Nodes.Add(it.n);
            racines.Add(nDans);
        }
        return racines.ToArray();
    }

    // arbre complet des correspondances d'une planete du theme
    public TreeNode[] ArbrePlanete(int p)
    {
        int s = Sa(Calcul.SigneDe(c.Lon[p]));
        var racines = new List<TreeNode>();
        racines.Add(Noeud(Calcul.GlyphesSignes[s] + " " + PosTxt(c.Lon[p], false) +
                          MaisonTxt(c.Lon[p])));
        int mt = CorrMaitreTrad[s], mm = CorrMaitreMod[s];
        if (p == mt || p == mm)
            racines.Add(Noeud(Textes.T("Ma\u00eetre du ") + Textes.T(Calcul.NomsSignes[s]) + Textes.T(" (en domicile)")));
        else
        {
            int md = mt >= 0 ? mt : mm;   // diurne, sinon nocturne
            string lblD = mt >= 0 ? Textes.T("Disposant diurne : ") : Textes.T("Disposant nocturne : ");
            var nD = Noeud(lblD + Calcul.GlyphesPlanetes[md] + " " +
                           Textes.T(Calcul.NomsPlanetes[md]) + Textes.T(" (ma\u00eetre du ") +
                           Textes.T(Calcul.NomsSignes[s]) + ")");
            foreach (string li in ChaineDisposants(p)) nD.Nodes.Add(li);
            racines.Add(nD);
        }
        var nG = new TreeNode(Textes.T("Ma\u00eetre de"));
        for (int s2 = 0; s2 < 12; s2++)
            if (CorrMaitreTrad[s2] == p || (CorrMaitreMod[s2] == p && CorrMaitreTrad[s2] != p))
                nG.Nodes.Add(Calcul.GlyphesSignes[s2] + " " + Textes.T(Calcul.NomsSignes[s2]));
        if (nG.Nodes.Count > 0) racines.Add(nG);
        for (int s2 = 0; s2 < 12; s2++)
            if (CorrExalte[s2] == p)
                racines.Add(Noeud(Textes.T("Exalt\u00e9 en : ") + Calcul.GlyphesSignes[s2] + " " +
                                  Textes.T(Calcul.NomsSignes[s2])));
        if (c.Retro[p]) racines.Add(Noeud(Textes.T("R\u00e9trograde")));
        racines.Add(NoeudAspects(c.Lon[p], p));
        return racines.ToArray();
    }

    // arbre complet des correspondances d'un corps supplementaire
    // (Lilith, noeud, asteroide, etoile fixe)
    public TreeNode[] ArbreCorps(Corps ex)
    {
        int s = Sa(Calcul.SigneDe(ex.Lon));
        var racines = new List<TreeNode>();
        racines.Add(Noeud(Calcul.GlyphesSignes[s] + " " + PosTxt(ex.Lon, false) +
                          MaisonTxt(ex.Lon)));
        int mt = CorrMaitreTrad[s];
        int md = mt >= 0 ? mt : CorrMaitreMod[s];   // diurne, sinon nocturne
        string lblD = mt >= 0 ? Textes.T("Disposant diurne : ") : Textes.T("Disposant nocturne : ");
        var nD = Noeud(lblD + Calcul.GlyphesPlanetes[md] + " " +
                       Textes.T(Calcul.NomsPlanetes[md]) + Textes.T(" (ma\u00eetre du ") +
                       Textes.T(Calcul.NomsSignes[s]) + ")");
        foreach (string li in ChaineDisposants(md)) nD.Nodes.Add(li);
        racines.Add(nD);
        racines.Add(NoeudAspects(ex.Lon, -1));
        return racines.ToArray();
    }

    // arbre complet des correspondances d'une maison
    public TreeNode[] ArbreMaison(int h)
    {
        var racines = new List<TreeNode>();
        int s = Sa(Calcul.SigneDe(c.Cusps[h]));
        var nC = Noeud(Textes.T("Cuspide en ") + Calcul.GlyphesSignes[s] + " " +
                       PosTxt(c.Cusps[h], false));
        foreach (string li in ChaineDisposants(mt0(s))) nC.Nodes.Add(li);
        racines.Add(nC);
        int hop = h <= 6 ? h + 6 : h - 6;
        int sop = Calcul.SigneDe(c.Cusps[hop]);
        var nO = Noeud(Textes.T("Maison oppos\u00e9e : ") + Romain(hop) + Textes.T(" \u2014 cuspide en ") +
                       Calcul.GlyphesSignes[sop] + " " + PosTxt(c.Cusps[hop], false));
        foreach (string li in ChaineDisposants(mt0(sop))) nO.Nodes.Add(li);
        racines.Add(nO);
        var items = new List<(double lon, TreeNode n)>();
        for (int p = 0; p <= 9; p++)
            if (Calcul.MaisonDe(c, c.Lon[p]) == h)
                items.Add((c.Lon[p], NoeudPlanete(p)));
        foreach (var ex in c.Extra)
            if (Calcul.MaisonDe(c, ex.Lon) == h)
                items.Add((ex.Lon, Noeud(ex.Glyphe + " " + Textes.T(ex.Nom) + (ex.RetroAffiche ? " R" : "") +
                                         " \u2014 " + PosTxt(ex.Lon, false),
                                         NoeudAspects(ex.Lon, -1))));
        items.Sort((u, v) => Calcul.Norme360(u.lon).CompareTo(Calcul.Norme360(v.lon)));
        if (items.Count > 0)
        {
            var nDans = new TreeNode(Textes.T("Dans cette maison"));
            foreach (var it in items) nDans.Nodes.Add(it.n);
            racines.Add(nDans);
        }
        return racines.ToArray();
    }

    // maitre d'un signe pour la chaine des disposants : diurne, sinon nocturne
    int mt0(int s) => CorrMaitreTrad[s] >= 0 ? CorrMaitreTrad[s] : CorrMaitreMod[s];

    // ---- export PNG / PDF : page complete avec l'identite en entete
    //      (nom, date et heure de naissance, lieu) et, en pied de page,
    //      les longitudes des planetes et des secteurs (cusps) ----

    // sous-titre d'identite (naissance ou revolution), comme pour l'impression
    string SousTitre()
    {
        string ville = !string.IsNullOrEmpty(th.Ville) ? th.Ville : (lieu != null ? lieu.Ville : "");
        if (carteExterne != null)
        {
            string st = Textes.T("R\u00e9volution \u00e9tablie le ") + Calcul.DateHeureUT(c.Tjd);
            if (!string.IsNullOrEmpty(ville)) st += " \u2014 " + ville;
            return st;
        }
        string stn = string.Format(th.Sexe == 1 ? Textes.T("née le {0} à {1}") : Textes.T("né le {0} à {1}"),
                                   th.Date, Db.FractionHeure(th.Heure));
        if (!string.IsNullOrEmpty(ville)) stn += " \u2014 " + ville;
        if (c != null && c.Sud)
            stn += Textes.T(" \u2014 latitude sud") +
                   (Prefs.InverseSud && c.Ayanamsa == 0 ? Textes.T(" (signes invers\u00e9s)") : "");
        return stn;
    }

    // ligne de cuspide "M01  05\u00b033' G\u00e9meaux" pour le pied de page d'export
    string LigneCusp(int i)
    {
        double lon = Calcul.Norme360(c.Cusps[i]);
        int sB = Calcul.SigneDe(lon);           // signe brut (non inverse)
        int s = Sa(sB);
        double d = lon - sB * 30.0;
        return string.Format(Textes.AbbrMaison + "{0:00}  {1:00}\u00b0{2:00}' {3}",
            i, (int)d, (int)((d - (int)d) * 60.0), Textes.T(Calcul.NomsSignes[s]));
    }

    // contenu et disposition du pied de page : col1 = planetes et corps
    // annexes, col2 = secteurs ; cote a cote si la page est assez large.
    // Renvoie la hauteur du bloc.
    int MesurePied(Graphics g, int w, out List<string> col1, out List<string> col2,
                   out float dy, out float x2, out bool cote)
    {
        using (var fTxt = new Font("Consolas", 7.5F))
        {
            col1 = LignesPositions();
            col2 = new List<string>();
            if (c != null && (c.Cusps[1] != 0 || c.Cusps[12] != 0))
            {
                col2.Add(Textes.T("Secteurs"));
                for (int i = 1; i <= 12; i++) col2.Add(LigneCusp(i));
            }
            dy = fTxt.GetHeight(g) + 2;
            float w1 = 0, w2 = 0;
            foreach (var l in col1) w1 = Math.Max(w1, g.MeasureString(l, fTxt).Width);
            foreach (var l in col2) w2 = Math.Max(w2, g.MeasureString(l, fTxt).Width);
            cote = 16 + w1 + 30 + w2 <= w - 16;
            x2 = 16 + w1 + 30;
            int nbL = cote ? Math.Max(col1.Count, col2.Count) : col1.Count + col2.Count;
            return (int)(nbL * dy) + 14;
        }
    }

    // page complete : entete identite en haut, roue au centre, longitudes
    // des planetes et des secteurs en bas
    void DessinePage(Graphics g, int w, int ht)
    {
        const int hEntete = 56, marge = 16;
        using (var fTitre = new Font("Segoe UI", 14F, FontStyle.Bold))
            g.DrawString(entete ?? th.Nom, fTitre, Brushes.Black, marge, 6);
        using (var fSous = new Font("Segoe UI", 10F))
            g.DrawString(SousTitre(), fSous, Brushes.Black, marge, 34);
        int hPied = MesurePied(g, w, out var col1, out var col2,
                               out float dy, out float x2, out bool cote);
        int taille = Math.Min(w - 2 * marge, ht - hEntete - hPied - 8);
        if (taille > 0)
        {
            g.TranslateTransform((w - taille) / 2, hEntete);
            Dessine(g, taille, taille);
            g.ResetTransform();
        }
        using (var fTxt = new Font("Consolas", 7.5F))
        {
            float y = ht - hPied + 7;
            foreach (var l in col1) { g.DrawString(l, fTxt, Brushes.Black, marge, y); y += dy; }
            if (cote)
            {
                y = ht - hPied + 7;
                foreach (var l in col2) { g.DrawString(l, fTxt, Brushes.Black, x2, y); y += dy; }
            }
            else
                foreach (var l in col2) { g.DrawString(l, fTxt, Brushes.Black, marge, y); y += dy; }
        }
    }

    void ExportePng(string chemin)
    {
        const int ech = 2;   // export en double resolution (lisse)
        int wR = roue.ClientSize.Width, hR = roue.ClientSize.Height;
        // passe 1 : hauteur du pied de page (planetes + secteurs)
        int hPied;
        using (var tmp = new Bitmap(16, 16))
        using (var gm = Graphics.FromImage(tmp))
            hPied = MesurePied(gm, wR, out _, out _, out _, out _, out _);
        int w = wR + 32, ht = 56 + hR + hPied + 8;
        using (var bmp = new Bitmap(w * ech, ht * ech))
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.White);
            g.ScaleTransform(ech, ech);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            bool avant = enImpression;
            enImpression = true;    // surlignages interactifs : ecran seulement
            DessinePage(g, w, ht);
            enImpression = avant;
            bmp.Save(chemin, System.Drawing.Imaging.ImageFormat.Png);
        }
    }

    void ExportePdf(string chemin)
    {
        // imprimante PDF de Windows (imprime dans un fichier, sans dialogue)
        string imprimante = null;
        foreach (string p in PrinterSettings.InstalledPrinters)
            if (p.IndexOf("PDF", StringComparison.OrdinalIgnoreCase) >= 0)
            { imprimante = p; break; }
        if (imprimante == null)
            throw new Exception(Textes.T("Aucune imprimante PDF trouv\u00e9e sur cet ordinateur."));
        using (var doc = new PrintDocument { DocumentName = "AstUniv - " + th.Nom })
        {
            doc.DefaultPageSettings.Margins = new Margins(40, 40, 40, 40);
            doc.PrintPage += (s, ev) =>
            {
                var g = ev.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAlias;
                var m = ev.MarginBounds;
                bool avant = enImpression;
                enImpression = true;
                DessinePage(g, m.Width, m.Height);
                enImpression = avant;
            };
            doc.PrinterSettings.PrinterName = imprimante;
            doc.PrinterSettings.PrintToFile = true;
            doc.PrinterSettings.PrintFileName = chemin;
            doc.Print();
        }
    }

    // ---- impression : choix de l'imprimante, apercu, page paysage avec
    //      la roue a gauche et le detail positions/aspects a droite ----
    void Imprimer()
    {
        using (var doc = new PrintDocument())
        {
            doc.DocumentName = "AstUniv - " + th.Nom;
            doc.DefaultPageSettings.Landscape = true;       // paysage
            doc.DefaultPageSettings.Margins = new Margins(40, 40, 40, 40);   // marges fines : roue plus grande
            doc.PrintPage += Doc_PrintPage;
            bool ok = false;
            using (var dlg = new PrintDialog { Document = doc, UseEXDialog = true })
                ok = dlg.ShowDialog(this) == DialogResult.OK;   // choix de l'imprimante
            if (!ok) return;
            using (var dlg = new PrintPreviewDialog { Document = doc, Width = 1000, Height = 760 })
                dlg.ShowDialog(this);
        }
    }

    void Doc_PrintPage(object sender, PrintPageEventArgs e)
    {
        enImpression = true;        // positions actuelles : ecran seulement
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAlias;

        var m = e.MarginBounds;

        // --- en-tete identite ---
        string ville = !string.IsNullOrEmpty(th.Ville) ? th.Ville : (lieu != null ? lieu.Ville : "");
        using (var fTitre = new Font("Segoe UI", 14F, FontStyle.Bold))
            g.DrawString(entete ?? th.Nom, fTitre, Brushes.Black, m.Left, m.Top);
        using (var fSous = new Font("Segoe UI", 10F))
        {
            string sous;
            if (carteExterne != null)
            {
                sous = Textes.T("R\u00e9volution \u00e9tablie le ") + Calcul.DateHeureUT(c.Tjd);
                if (!string.IsNullOrEmpty(ville)) sous += " \u2014 " + ville;
            }
            else
            {
                sous = string.Format(th.Sexe == 1 ? Textes.T("née le {0} à {1}") : Textes.T("né le {0} à {1}"),
                                          th.Date, Db.FractionHeure(th.Heure));
                if (!string.IsNullOrEmpty(ville)) sous += " \u2014 " + ville;
            }
            if (c != null && c.Sud)
                sous += Textes.T(" \u2014 latitude sud") +
                        (Prefs.InverseSud && c.Ayanamsa == 0 ? Textes.T(" (signes invers\u00e9s)") : "");
            g.DrawString(sous, fSous, Brushes.Black, m.Left, m.Top + 28);
        }
        int y = m.Top + 56;

        // --- roue a gauche (carree, hauteur de page) ---
        int taille = m.Bottom - y - 10;
        g.TranslateTransform(m.Left, y);
        Dessine(g, taille, taille);
        g.ResetTransform();

        // --- positions a droite (pas les aspects : ils se lisent au centre
        //     de la roue) ---
        int x = m.Left + taille + 30;
        int larg = m.Right - x;
        if (larg < 180) return;     // page trop etroite : roue seule
        using (var fTit2 = new Font("Segoe UI", 10.5F, FontStyle.Bold))
        using (var fTxt = new Font("Consolas", 8F))
        {
            float dy = fTxt.GetHeight(g) + 2;
            float ty = y;
            g.DrawString("Positions", fTit2, Brushes.Black, x, ty);
            ty += 24;
            foreach (string ligne in LignesPositions())
            {
                g.DrawString(ligne, fTxt, Brushes.Black, x, ty);
                ty += dy;
            }
        }
    }

    // lignes des positions (planets, n\u0153uds, lilith, asteroides, etoiles)
    List<string> LignesPositions()
    {
        var res = new List<string>();
        for (int i = 0; i <= 9; i++)
            res.Add(LignePosition(Textes.T(Calcul.NomsPlanetes[i]), c.Lon[i], c.Retro[i]));
        foreach (var ex in c.Extra)
            res.Add(LignePosition(Textes.T(ex.Nom), ex.Lon, ex.RetroAffiche));
        return res;
    }

    string LignePosition(string nom, double lon, bool retro)
    {
        int sB = Calcul.SigneDe(lon);           // signe brut (non inverse)
        int s = Sa(sB);
        double d = Calcul.Norme360(lon) - sB * 30.0;
        int maison = Calcul.MaisonDe(c, lon);
        return string.Format("{0,-9} {1:00}\u00b0{2:00}' {3,-11} " + Textes.AbbrMaison + "{4:00} {5}",
            nom, (int)d, (int)((d - (int)d) * 60.0), Textes.T(Calcul.NomsSignes[s]), maison, retro ? "R" : "");
    }



    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        // fermeture en cascade des fenetres filles ouvertes depuis ce
        // theme (revolutions, tibetain, transits...) : fermer le theme
        // ferme ses filles, qui ferment elles-memes leurs propres filles
        foreach (var o in Application.OpenForms.Cast<Form>().ToArray())
            if (o != this && o.Owner == this) o.Close();
        base.OnFormClosed(e);
        fGlyphe?.Dispose();
        fSigne?.Dispose();
        fRetro.Dispose();
        fPetit.Dispose();
        fRomain.Dispose();
    }
}
