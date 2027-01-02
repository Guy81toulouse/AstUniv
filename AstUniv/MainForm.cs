using System.Diagnostics;

namespace AstUniv;

// Fenetre principale : gestion des themes et des lieux (equivalent des
// Panel1/Panel2/Panel3 de l'application BCB5), base SQLite AstUnivDB.db.
public class MainForm : Form
{
    const string UrlSite = "https://astuniv.org/";

    internal static ProcessStartInfo PreparerOuvertureSite(string chemin = "") =>
        new ProcessStartInfo(UrlSite + chemin) { UseShellExecute = true };

    internal static void OuvrirPageEnLigne(string chemin)
    {
        try
        {
            Process.Start(PreparerOuvertureSite(chemin));
        }
        catch (Exception ex)
        {
            MessageBox.Show(Textes.T("Impossible d’ouvrir la page en ligne :\n\n") + ex.Message,
                Textes.T("AstUniv — aide en ligne"), MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    MenuStrip menu;
    Panel panThemes;
    ListBox lbThemes;
    TextBox edNom, edMeridien, edLieu, edLatG, edLongG;
    Button bAfficher;
    RadioButton rbHomme, rbFemme;
    MaskedTextBox edDate;
    DateTimePicker dtpHeure;
    CheckBox cbEte;
    ToolStripStatusLabel lblStatut;

    bool chargement;
    string nomCharge = "";
    List<ChartForm> rouesOuvertes = new List<ChartForm>();

    public MainForm()
    {
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Prefs.Charge();
        Textes.Langue = Prefs.Langue;
        Text = "AstUniv";
        ClientSize = new Size(880, 620);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 9F);

        ConstruireMenu();
        ConstruirePanThemes();
        ConstruireStatut();

        // ordre d'ajout = ordre de dock : menu en haut, statut en bas, panneaux en remplissage
        Controls.Add(panThemes);
        Controls.Add(menu);
        Controls.Add(new StatusStrip());

        panThemes.Visible = false;   // fenêtre initiale : cliquer "Thèmes" pour ouvrir la table
    }

    void ConstruireMenu()
    {
        menu = new MenuStrip();
        // menu "Thèmes" : tout ce qui concerne la base est réuni ici
        // (table, sauvegarde, export, import) ; le bouton "Fermer" de
        // la table revient à la fenêtre initiale
        var mnuThemes = new ToolStripMenuItem(Textes.T("Thèmes"));

        var mniTable = new ToolStripMenuItem(Textes.T("Table des thèmes..."));
        mniTable.ShortcutKeys = Keys.Control | Keys.N;   // N comme nouveau theme
        mniTable.Click += (s, e) => panThemes.Visible = true;

        var mniSauv = new ToolStripMenuItem(Textes.T("Sauvegarder la base..."));
        mniSauv.ShortcutKeys = Keys.Control | Keys.S;
        mniSauv.Click += MSauvegardeClick;

        var mniExporter = new ToolStripMenuItem(Textes.T("Exporter les th\u00e8mes..."));
        mniExporter.Click += (s, e) => new ExportThemesForm().ShowDialog(this);

        var mniImporter = new ToolStripMenuItem(Textes.T("Importer des th\u00e8mes..."));
        mniImporter.ShortcutKeys = Keys.Control | Keys.O;   // O comme ouvrir
        mniImporter.Click += (s, e) =>
        {
            // apres un import reussi, recharger la liste des themes :
            // la base vient d'etre modifiee en dehors de la table affichee
            if (new ImportThemesForm().ShowDialog(this) == DialogResult.OK)
                RafraichitThemes();
        };

        mnuThemes.DropDownItems.Add(mniTable);
        mnuThemes.DropDownItems.Add(new ToolStripSeparator());
        var mniHeEte = new ToolStripMenuItem(Textes.T("Heures d'\u00e9t\u00e9..."));
        mniHeEte.Click += (s, e) => new HeureEteForm().Show(this);
        mnuThemes.DropDownItems.Add(mniHeEte);
        mnuThemes.DropDownItems.Add(new ToolStripSeparator());
        mnuThemes.DropDownItems.Add(mniSauv);
        mnuThemes.DropDownItems.Add(mniExporter);
        mnuThemes.DropDownItems.Add(mniImporter);

        var mniMonde = new ToolStripMenuItem(Textes.T("Thème mondial"));
        var mniMondeTable = new ToolStripMenuItem(Textes.T("Table du thème mondial..."));
        mniMondeTable.Click += (s, e) =>
        {
            var dlg = new SolaireForm(DateTime.Now.Year, "", false);
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            new MondialForm(dlg.Annee).Show(this);
        };
        mniMonde.DropDownItems.Add(mniMondeTable);

        var mniConcentration = new ToolStripMenuItem(Textes.T("Concentration plan\u00e9taire..."));
        mniConcentration.Click += (s, e) => new ConcentrationForm().Show(this);
        mniMonde.DropDownItems.Add(mniConcentration);

        var mniPrefs = new ToolStripMenuItem(Textes.T("Préférences..."));
        mniPrefs.Click += (s, e) =>
        {
            int zAvant = Prefs.Zodiaque;
            using (var f = new PrefsForm())
                if (f.ShowDialog(this) == DialogResult.OK)
                {
                    foreach (var r in Application.OpenForms.OfType<ChartForm>().ToArray()) r.Rafraichit();
                    // changement de zodiaque : les fenetres calculees dans
                    // l'ancien mode (revolutions, Neroman, lunaire...) sont
                    // fermees ; les themes nataux, eux, sont recalcules
                    if (Prefs.Zodiaque != zAvant)
                        foreach (var o in Application.OpenForms.Cast<Form>().ToArray())
                            if (o is ChartForm cf && !cf.EstNatal) o.Close();
                }
        };

        var mniApropos = new ToolStripMenuItem(Textes.T("À propos"));
        mniApropos.Click += (s, e) => MessageBox.Show(this,
            Textes.T("AstUniv — version C# / Windows Forms\n") +
            Textes.T("Concepteur et développeur : Guy Ilczyn\n") +
            Textes.T("Adapté et complété sur la base du code écrit avec Borland C++Builder v5.0.\n") +
            Textes.T("Notice et licences : Aide hors ligne > 20. Crédits et licences\n") +
            Textes.T("Code AstUniv : AGPLv3 ; composants tiers : licences propres\n") +
            Textes.T("Distribution subordonnée à la validation des licences\n") +
            Textes.T("SwissEphemeris — base AstUnivDB.db"),
            Textes.T("À propos"), MessageBoxButtons.OK, MessageBoxIcon.Information);

        var mniAideEnLigne = new ToolStripMenuItem(Textes.T("Aide en ligne..."));
        mniAideEnLigne.ShortcutKeys = Keys.F1;
        mniAideEnLigne.Click += (s, e) => OuvrirPageEnLigne(Textes.Langue == "en"
            ? "index.php?page=mode-emploi-en" : "index.php?page=mode-emploi");

        var mniAideHorsLigne = new ToolStripMenuItem(Textes.T("Aide hors ligne..."));
        mniAideHorsLigne.Click += (s, e) => new AideForm().Show(this);

        var mniManuelEnLigne = new ToolStripMenuItem(Textes.T("Manuel d'astrologie en ligne..."));
        mniManuelEnLigne.Click += (s, e) => OuvrirPageEnLigne("index.php?page=manuel");

        var mniArticlesEnLigne = new ToolStripMenuItem(Textes.T("Articles du blog..."));
        mniArticlesEnLigne.Click += (s, e) => OuvrirPageEnLigne("index.php?page=blog");

        menu.Items.Add(mnuThemes);
        menu.Items.Add(mniMonde);
        menu.Items.Add(mniPrefs);
        menu.Items.Add(mniAideEnLigne);
        menu.Items.Add(mniAideHorsLigne);
        menu.Items.Add(mniManuelEnLigne);
        menu.Items.Add(mniArticlesEnLigne);
        menu.Items.Add(mniApropos);
        MainMenuStrip = menu;
    }

    // ---------------- panneau thèmes ----------------

    void ConstruirePanThemes()
    {
        panThemes = new Panel { Dock = DockStyle.Fill,
                             Width = 880, Height = 620 };  // taille initiale = zone cliente : les ancres basses sont calculees sur la bonne hauteur

        lbThemes = new ListBox
        {
            Left = 12, Top = 15, Width = 230, Height = 500,
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left,
            IntegralHeight = false
        };
        lbThemes.SelectedIndexChanged += (s, e) =>
        { if (!chargement) ChargeThemeSelectionne(); };

        var lNom = new Label { Text = Textes.T("Nom"), Left = 270, Top = 22, AutoSize = true };
        edNom = new TextBox { Left = 440, Top = 19, Width = 220 };

        rbHomme = new RadioButton { Text = Textes.T("Homme"), Left = 440, Top = 52, AutoSize = true, Checked = true };
        rbFemme = new RadioButton { Text = Textes.T("Femme"), Left = 520, Top = 52, AutoSize = true };

        var lDate = new Label { Text = Textes.T("Date de naissance"), Left = 270, Top = 85, AutoSize = true };
        // saisie libre : le DateTimePicker natif refuse toute date avant
        // 1753 (retour a la date du jour) ; la saisie texte accepte les
        // annees anciennes des l'an 1 (themes historiques, ex. 1583).
        // Le repere de format est place APRES le champ : une etiquette
        // longue chevaucherait le champ qui commence a x = 440.
        edDate = new MaskedTextBox { Left = 440, Top = 82, Width = 220,
                                     Mask = "00/00/0000", TextMaskFormat = MaskFormat.IncludeLiterals,
                                     Text = DateTime.Today.ToString("dd/MM/yyyy") };
        var lDateFormat = new Label { Text = Textes.T("(JJ/MM/AAAA)"), Left = 668, Top = 86,
                                      AutoSize = true, ForeColor = Color.DimGray };

        var lHeure = new Label { Text = Textes.T("Heure légale"), Left = 270, Top = 118, AutoSize = true };
        dtpHeure = new DateTimePicker
        {
            Left = 440, Top = 115, Width = 220,
            Format = DateTimePickerFormat.Time, ShowUpDown = true
        };

        var lMer = new Label { Text = Textes.T("Méridien (heures, est +)"), Left = 270, Top = 151, AutoSize = true };
        edMeridien = new TextBox { Left = 440, Top = 148, Width = 220, Text = "0" };

        cbEte = new CheckBox { Text = Textes.T("Heure d'été"), Left = 440, Top = 178, AutoSize = true };

        var lLieu = new Label { Text = Textes.T("Lieu"), Left = 270, Top = 214, AutoSize = true };
        edLieu = new TextBox { Left = 440, Top = 211, Width = 220 };
        var bRechTheme = new Button { Text = Textes.T("Rechercher le lieu en ligne..."), Left = 440, Top = 240, Width = 220, Height = 28 };
        bRechTheme.Click += BRechercheThemeLieuClick;

        // theme autonome : coordonnees enregistrees avec le theme
        var lLatG = new Label { Text = "Lat / Long (+N / +E)", Left = 270, Top = 271, AutoSize = true };
        edLatG = new TextBox { Left = 440, Top = 268, Width = 105 };
        edLongG = new TextBox { Left = 555, Top = 268, Width = 105 };

        bAfficher = new Button { Text = Textes.T("Afficher le thème"), Left = 440, Top = 560, Width = 220, Height = 30,
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left };  // tout en bas de la fenetre
        bAfficher.Click += BAfficherClick;

        // le bouton ne devient actif que si le theme affiche possede
        // un lieu ET ses coordonnees (latitude + longitude)
        edLieu.TextChanged += (s, e) => MetAJourBoutonAfficher();
        edLatG.TextChanged += (s, e) => MetAJourBoutonAfficher();
        edLongG.TextChanged += (s, e) => MetAJourBoutonAfficher();
        MetAJourBoutonAfficher();

        var bNouveau = new Button { Text = Textes.T("Nouveau"), Left = 270, Top = 300, Width = 100, Height = 30 };
        bNouveau.Click += BNouveauClick;
        var bEnregistrer = new Button { Text = Textes.T("Enregistrer"), Left = 380, Top = 300, Width = 100, Height = 30 };
        bEnregistrer.Click += BEnregistrerClick;
        var bSupprimer = new Button { Text = Textes.T("Supprimer"), Left = 490, Top = 300, Width = 100, Height = 30 };
        bSupprimer.Click += BSupprimerClick;
        var bFermer = new Button { Text = Textes.T("Fermer"), Left = 770, Top = 560, Width = 90, Height = 30,
            Anchor = AnchorStyles.Bottom | AnchorStyles.Right };
        bFermer.Click += (s, e) => panThemes.Visible = false;

        panThemes.Controls.AddRange(new Control[]
        {
            lbThemes, lNom, edNom, rbHomme, rbFemme, lDate, edDate, lDateFormat, lHeure, dtpHeure,
            lMer, edMeridien, cbEte, lLieu, edLieu, bRechTheme, lLatG, edLatG, edLongG,
            bAfficher, bNouveau, bEnregistrer,
            bSupprimer, bFermer
        });
    }

    // bouton "Afficher le theme" : actif seulement si le theme
    // affiché possède un lieu ET ses coordonnées géographiques
    void MetAJourBoutonAfficher()
    {
        if (bAfficher == null) return;
        bAfficher.Enabled = edLieu.Text.Trim() != "" &&
                            edLatG.Text.Trim() != "" &&
                            edLongG.Text.Trim() != "";
    }

    void RafraichitThemes()
    {
        chargement = true;
        lbThemes.BeginUpdate();
        lbThemes.Items.Clear();
        foreach (string n in Db.ListeThemes()) lbThemes.Items.Add(n);
        lbThemes.EndUpdate();
        if (lbThemes.Items.Count > 0) lbThemes.SelectedIndex = 0;
        chargement = false;
        if (lbThemes.SelectedIndex >= 0) ChargeThemeSelectionne();
        else VideTheme();
    }

    void ChargeThemeSelectionne()
    {
        if (lbThemes.SelectedIndex < 0) return;
        string nom = lbThemes.SelectedItem.ToString();
        if (!Db.ChercheTheme(nom, out Theme th))
        {
            if (Db.Erreur != "") MessageBox.Show(this, Textes.T("Erreur : ") + Db.Erreur, Textes.T("Lecture du thème"));
            return;
        }
        chargement = true;
        edNom.Text = th.Nom;
        rbHomme.Checked = (th.Sexe == 0);
        rbFemme.Checked = (th.Sexe != 0);
        DateTime dt;
        if (DateTime.TryParseExact(th.Date, "yyyy-MM-dd", null,
                                   System.Globalization.DateTimeStyles.None, out dt))
            edDate.Text = dt.ToString("dd/MM/yyyy");
        dtpHeure.Value = DateTime.Today.AddMinutes(Math.Round(th.Heure * 1440.0));
        edMeridien.Text = th.Meridien.ToString("0.##");
        cbEte.Checked = (th.Ete != 0);
        edLieu.Text = th.Ville;
        if (th.LatG.HasValue && th.LongG.HasValue)
        {
            edLatG.Text = th.LatG.Value.ToString("0.####");
            edLongG.Text = th.LongG.Value.ToString("0.####");
        }
        else { edLatG.Text = ""; edLongG.Text = ""; }
        chargement = false;
        nomCharge = th.Nom;
        MetAJourBoutonAfficher();
    }

    void VideTheme()
    {
        chargement = true;
        nomCharge = "";
        edNom.Text = "";
        rbHomme.Checked = true;
        rbFemme.Checked = false;
        edDate.Text = DateTime.Today.ToString("dd/MM/yyyy");
        dtpHeure.Value = DateTime.Today.AddHours(12);
        edMeridien.Text = "0";
        cbEte.Checked = false;
        edLieu.Text = "";
        edLatG.Text = "";
        edLongG.Text = "";
        chargement = false;
        MetAJourBoutonAfficher();
    }

    void BNouveauClick(object sender, EventArgs e)
    {
        chargement = true;
        lbThemes.SelectedIndex = -1;
        chargement = false;
        VideTheme();
        edNom.Focus();
    }

    // date saisie JJ/MM/AAAA : accepte les annees anciennes (des l'an 1),
    // que le DateTimePicker natif refusait avant 1753
    static bool DateDeTexte(string s, out DateTime dt)
    {
        dt = DateTime.MinValue;
        var p = (s ?? "").Split('/');
        if (p.Length != 3 || p[2].Length != 4) return false;
        if (!int.TryParse(p[0], out int j) || !int.TryParse(p[1], out int m) ||
            !int.TryParse(p[2], out int a)) return false;
        if (a < 1 || a > 9999 || m < 1 || m > 12 ||
            j < 1 || j > DateTime.DaysInMonth(a, m)) return false;
        dt = new DateTime(a, m, j);
        return true;
    }

    Theme ThemeDepuisChamps()
    {
        if (!DateDeTexte(edDate.Text, out DateTime dtNaiss))
        {
            MessageBox.Show(this,
                Textes.T("Date invalide : saisissez la date au format JJ/MM/AAAA ") +
                Textes.T("(les annees anciennes sont acceptees, des l'an 1)."),
                Textes.T("Date de naissance"));
            edDate.Focus();
            return null;
        }
        var th = new Theme
        {
            Nom = edNom.Text.Trim(),
            Sexe = rbFemme.Checked ? 1 : 0,
            Date = dtNaiss.ToString("yyyy-MM-dd"),
            Heure = dtpHeure.Value.TimeOfDay.TotalDays,
            Ete = cbEte.Checked ? 1 : 0,
            Meridien = Db.Reel(edMeridien.Text),
            Ville = edLieu.Text.Trim(),
            LatG = edLatG.Text.Trim() == "" ? (double?)null : Db.Reel(edLatG.Text),
            LongG = edLongG.Text.Trim() == "" ? (double?)null : Db.Reel(edLongG.Text)
        };
        return th;
    }

    void BEnregistrerClick(object sender, EventArgs e)
    {
        var th = ThemeDepuisChamps();
        if (th == null) return;
        if (th.Nom == "")
        {
            MessageBox.Show(this, Textes.T("Le nom est obligatoire."), Textes.T("Enregistrement"));
            return;
        }
        // protection du méridien : ne pas écraser un méridien historique
        // (thèmes français pré-1940, meridien = 0) si la ville ne change pas
        double meridien = th.Meridien;
        // theme autonome : si des coordonnees sont enregistrees avec le
        // theme (recherche en ligne ou lieu du carnet), le meridien saisi
        // (eventuellement calcule automatiquement a la date de naissance)
        // fait foi. Sinon, protection de l'ancien comportement : ne pas
        // ecraser un meridien historique (France pre-1940 : meridien 0).
        if (!th.LatG.HasValue &&
            th.Nom == nomCharge && Db.ChercheTheme(th.Nom, out Theme ancien) && ancien.Ville == th.Ville)
            meridien = ancien.Meridien;
        th.Meridien = meridien;

        if (th.Nom != nomCharge && Db.ChercheTheme(th.Nom, out _))
        {
            AuPremierPlan();
            MessageBox.Show(this, Textes.T("Un thème \"") + th.Nom + Textes.T("\" existe déjà : choisissez un autre nom."),
                            Textes.T("Enregistrement"));
            return;
        }
        bool renommage = nomCharge != "" && th.Nom != nomCharge;
        string msg = (th.Nom == nomCharge)
            ? Textes.T("Enregistrer les modifications du thème \"") + th.Nom + Textes.T("\" ?")
            : renommage
                ? Textes.T("Renommer le thème \"") + nomCharge + Textes.T("\" en \"") + th.Nom + Textes.T("\" ?")
                : Textes.T("Enregistrer le nouveau thème \"") + th.Nom + Textes.T("\" ?");
        AuPremierPlan();
        if (MessageBox.Show(this, msg, Textes.T("Enregistrement"), MessageBoxButtons.YesNo,
                            MessageBoxIcon.Question) != DialogResult.Yes) return;
        if (!Db.EnregistreTheme(th))
        {
            MessageBox.Show(this, Textes.T("Erreur : ") + Db.Erreur, Textes.T("Enregistrement"));
            return;
        }
        if (renommage)
        {
            // vrai renommage : l'ancienne ligne est supprimée et les fenêtres
            // de l'ancien nom sont fermées (leurs fenêtres de travail suivent)
            Db.SupprimeTheme(nomCharge);
            FermerRoueTheme(nomCharge);
        }
        nomCharge = th.Nom;
        string selectionne = th.Nom;
        RafraichitThemes();
        int idx = lbThemes.Items.IndexOf(selectionne);
        if (idx >= 0) lbThemes.SelectedIndex = idx;
    }

    // ferme la roue natale d'un thème : ses fenêtres de travail (tibétain,
    // védique, transits...) lui sont possédées et se ferment avec elle
    void FermerRoueTheme(string nom)
    {
        foreach (var o in Application.OpenForms.Cast<Form>().ToArray())
            if (o is ChartForm cf && cf.EstNatal && cf.NomTheme == nom && !cf.IsDisposed)
                cf.Close();
    }

    // passe la fenetre principale au premier plan : une roue ouverte
    // independante peut sinon masquer les boites de dialogue possedees par elle
    void AuPremierPlan()
    {
        BringToFront();
        Activate();
    }

    void BSupprimerClick(object sender, EventArgs e)
    {
        if (lbThemes.SelectedIndex < 0) return;
        string nom = lbThemes.SelectedItem.ToString();
        AuPremierPlan();
        if (MessageBox.Show(this, Textes.T("Supprimer le thème \"") + nom + Textes.T("\" ?"), Textes.T("Confirmation"),
                            MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        if (Db.SupprimeTheme(nom))
            FermerRoueTheme(nom);
        else
            MessageBox.Show(this, Textes.T("Erreur : ") + Db.Erreur, Textes.T("Confirmation"));
        RafraichitThemes();
    }

    void BAfficherClick(object sender, EventArgs e)
    {
        var th = ThemeDepuisChamps();
        if (th == null) return;
        if (th.Nom == "")
        {
            MessageBox.Show(this, Textes.T("Sélectionnez ou saisissez d'abord un thème."), Textes.T("Affichage"));
            return;
        }
        var lieu = Db.LieuDuTheme(th);
        if (lieu == null)
        {
            MessageBox.Show(this, Textes.T("Aucune coordonn\u00e9e enregistr\u00e9e avec le th\u00e8me.\n") +
                                  Textes.T("Utilisez le bouton \u00ab Rechercher le lieu en ligne... \u00bb puis enregistrez."),
                            Textes.T("Affichage"));
            return;
        }

        // interdire deux themes ouverts au meme nom : activer l'existant
        foreach (var o in Application.OpenForms.Cast<Form>().ToArray())
            if (o is ChartForm co && co.EstNatal && co.NomTheme == th.Nom)
            {
                o.Activate();
                o.WindowState = FormWindowState.Normal;
                return;
            }

        // a l'affichage d'un nouveau theme, ne laisser ouverts que les
        // themes natal : fermer toutes les fenetres secondaires (themes
        // issus du menu Voir, tibetain, transits, directions, mondial).
        foreach (var o in Application.OpenForms.Cast<Form>().ToArray())
        {
            if (o is ChartForm c2 && !c2.EstNatal) o.Close();
            else if (o is TibetainForm || o is TransitsForm ||
                     o is DirectionsForm || o is MondialForm) o.Close();
        }

        var f = new ChartForm(th, lieu);
        if (!f.c.Ok)
        {
            MessageBox.Show(this, f.c.Erreur, Textes.T("Calcul du thème"));
            f.Dispose();
            return;
        }
        f.FormClosed += (s, e) => rouesOuvertes.Remove(f);
        f.Show();
        rouesOuvertes.Add(f);
    }


    async void BRechercheThemeLieuClick(object sender, EventArgs e)
    {
        using (var dlg = new RechercheLieu())
        {
            if (dlg.ShowDialog(this) != DialogResult.OK || !dlg.Choisi) return;
            edLieu.Text = dlg.Ville;
            edLatG.Text = dlg.Latitude.ToString("0.####");
            edLongG.Text = dlg.Longitude.ToString("0.####");

            // meridien civil et heure d'ete HISTORIQUES a la date de
            // naissance, d'apres le fuseau IANA (OpenStreetMap, sinon
            // Open-Meteo en secours) — Calcul.HeureLocale. Si le fuseau
            // reste introuvable, on previent au lieu de rester silencieux.
            string fuseau = dlg.Fuseau;
            if (fuseau == "")
                fuseau = await RechercheLieu.FuseauDeCoordonneesAsync(dlg.Latitude, dlg.Longitude);
            if (!DateDeTexte(edDate.Text, out DateTime dateNaiss))
            {
                MessageBox.Show(this,
                    Textes.T("Date invalide : saisissez la date au format JJ/MM/AAAA."),
                    Textes.T("Date de naissance"));
                return;
            }
            if (fuseau != "" &&
                Calcul.HeureLocale(dlg.Latitude, dlg.Longitude, fuseau, dateNaiss,
                                   out double hl, out int he))
            {
                edMeridien.Text = hl.ToString("0.####");
                cbEte.Checked = (he != 0);
            }
            else
            {
                MessageBox.Show(this,
                    Textes.T("Impossible de d\u00e9terminer le fuseau horaire de ce lieu : le m\u00e9ridien ") +
                    Textes.T("et l'heure d'\u00e9t\u00e9 n'ont pas \u00e9t\u00e9 modifi\u00e9s (saisissez-les manuellement)."),
                    Textes.T("Heure locale"));
            }
        }
    }



    // sauvegarde manuelle de la base : cree/renouvelle la copie
    // "AstUnivDB - Copie.db" a cote de la base (jamais l'inverse)
    void MSauvegardeClick(object sender, EventArgs e)
    {
        if (Db.Chemin == "") return;
        string copie = DataPaths.CopieBasePresDe(Db.Chemin);
        if (!Db.Sauvegarde(copie))
        {
            MessageBox.Show(this, Textes.T("Erreur : ") + Db.Erreur, Textes.T("Sauvegarde"));
            return;
        }
        MessageBox.Show(this, Textes.T("Base sauvegardée dans :\n") + copie, Textes.T("Sauvegarde"),
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    void ConstruireStatut()
    {
        lblStatut = new ToolStripStatusLabel(Textes.T("Prêt.")) { Spring = true };
        var lienSite = new ToolStripStatusLabel(Textes.T("Site en ligne : astuniv.org"))
        {
            IsLink = true
        };
        lienSite.Click += (s, e) => OuvrirPageEnLigne("");

        var statut = new StatusStrip();
        statut.Items.Add(lblStatut);
        statut.Items.Add(lienSite);
        Controls.Add(statut);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        FenetreAdaptative.AppliquerSiTropGrand(this);
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        FenetreAdaptative.AppliquerSiTropGrand(this);
        string ephe;
        try
        {
            ephe = EpheResources.Initialize(DataPaths.EpheRoot);
            SwissEph.SetEphePath(ephe);
            if (!SwissEph.Charge())
                throw new InvalidOperationException(SwissEph.Erreur);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this,
                Textes.T("Initialisation des éphémérides impossible :\n\n") + ex.Message +
                Textes.T("\n\nL'application va se fermer."),
                "Swiss Ephemeris", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Close();
            return;
        }

        try { Directory.CreateDirectory(DataPaths.Dossier); }
        catch (Exception ex)
        {
            MessageBox.Show(this, Textes.T("Impossible de créer le dossier de données :\n") +
                DataPaths.Dossier + "\n\n" + ex.Message,
                Textes.T("Base de données"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            Close();
            return;
        }

        bool nouvelle = false;
        if (!File.Exists(DataPaths.Base))
        {
            var rep = MessageBox.Show(this,
                Textes.T("Aucune base AstUnivDB.db n'a été trouvée\n") +
                "(" + DataPaths.Dossier + ").\n\n" +
                Textes.T("Oui – créer une nouvelle base vide dans ce dossier\n") +
                Textes.T("Non – quitter"),
                Textes.T("Base de données"), MessageBoxButtons.YesNo,
                MessageBoxIcon.Question, MessageBoxDefaultButton.Button1);
            if (rep != DialogResult.Yes) { Close(); return; }
            if (File.Exists(DataPaths.Base))
            {
                MessageBox.Show(this,
                    Textes.T("Une base est apparue pendant la demande. Elle est conservée sans être écrasée.\n") +
                    Textes.T("L'application va se fermer."),
                    Textes.T("Base de données"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                Close();
                return;
            }
            nouvelle = true;
        }
        if (!Db.Ouvre(DataPaths.Base, nouvelle))
        {
            MessageBox.Show(this, Textes.T("Erreur d'ouverture de la base :\n") + Db.Erreur, "AstUniv");
            Close();
            return;
        }
        lblStatut.Text = Textes.T("Base : ") + Db.Chemin;
        RafraichitThemes();

        // Sauvegarde de sécurité au démarrage, jamais une restauration.
        string sauve = DataPaths.CopieBasePresDe(DataPaths.Base);
        if (Db.Sauvegarde(sauve))
            lblStatut.Text += Textes.T("   (sauvegarde du jour effectuée)");
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        base.OnFormClosed(e);
        // fermeture de toutes les fenetres ouvertes (revolutions, transits,
        // theme tibetain, yi king, aide...) : fermer la fenetre principale
        // ferme toute l'application
        foreach (var o in Application.OpenForms.Cast<Form>().ToArray())
            if (o != this) o.Close();
        SwissEph.Close();
    }
}
