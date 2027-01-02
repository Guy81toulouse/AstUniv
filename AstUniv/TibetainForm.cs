using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace AstUniv;

// Theme tibetain : portage du ThemeTibetain du BCB5 (giastro.cpp).
// Carte carree en 12 cases disposees en couronne (grille 4x4, tableau
// r[] du BCB5), corps places dans la case de leur signe sideral
// (longitude - ayanamsa), annee tibetaine (animal + element du Losar),
// nouvelle lune precedente et temps de naissance tibetain (+18 jours).
// Corps traces : Soleil a Saturne + noeuds + ASC, SANS les
// transsaturniennes (Uranus, Neptune, Pluton), comme le BCB5.
// Le dessin est aussi utilise par la fenetre du theme lorsque la
// preference de zodiaque vaut "Tibetain".
public class TibetainForm : Form
{
    readonly Theme th;
    readonly Carte c;
    readonly string titre;

    // fond parchemin de la fiche : applique au dessin ET a la fenetre
    // elle-meme, pour que le redimensionnement n'expose jamais de zone
    // blanche autour de la fiche
    internal static readonly Color FondIvoire = Color.FromArgb(253, 250, 243);

    // disposition des 12 cases (unites de case, relative au centre),
    // tableau r[] du ThemeTibetain du BCB5
    static readonly int[][] Cases =
    {
        // sens horaire, la Souris demarrant dans la case en bas a gauche
        // du centre (ancienne case du Serpent) : Bœuf, Tigre, Lapin,
        // Dragon remontent le bord gauche, Serpent, Cheval, Brebis
        // longent le haut, Singe, Coq, Chien descendent le bord droit
        // et Cochon revient par le bas
        new[] { -1, 1 },  new[] { -2, 1 },  new[] { -2, 0 },  new[] { -2, -1 },
        new[] { -2, -2 }, new[] { -1, -2 }, new[] { 0, -2 },  new[] { 1, -2 },
        new[] { 1, -1 },  new[] { 1, 0 },   new[] { 1, 1 },   new[] { 0, 1 }
    };

    // animaux du zodiaque tibetain dans l'ordre des signes 0..11
    // (Belier = Souris ... Poissons = Cochon), glyphes emoji
    // (paires de substitution UTF-16, police Segoe UI Emoji)
    internal static readonly string[] GlyphesAnimaux =
    {
        "\ud83d\udc00", "\ud83d\udc02", "\ud83d\udc05", "\ud83d\udc07",
        "\ud83d\udc09", "\ud83d\udc0d", "\ud83d\udc0e", "\ud83d\udc10",
        "\ud83d\udc12", "\ud83d\udc13", "\ud83d\udc15", "\ud83d\udc16"
    };

    // fond du sipa ho : nouveau dessin de reference de l'utilisateur
    // (tortue coloree, disque central transparent), PNG embarque 992x992
    // (dossier ImagesTibet) ; le flux MemoryStream reste ouvert pendant
    // toute la vie de l'image (exigence de Image.FromStream, comme pour
    // les animaux)
    static Image imgTortue;
    public static Image ImageTortue()
    {
        if (imgTortue != null) return imgTortue;
        using var st = typeof(TibetainForm).Assembly
            .GetManifestResourceStream("AstUniv.ImagesTibet.sipaho-fond.png");
        if (st == null) return null;
        var ms = new MemoryStream();
        st.CopyTo(ms);
        ms.Position = 0;
        imgTortue = Image.FromStream(ms);
        return imgTortue;
    }

    // parkha pose a l'est de la tortue : dans l'arrangement post-heaven
    // du sipa ho, chaque animal de naissance occupe un secteur de parkha
    // (Kham nord = Souris, Gin nord-est = Boeuf et Tigre, Zin est =
    // Lievre, Zon sud-est = Dragon et Serpent, Li sud = Cheval, Khon
    // sud-ouest = Mouton et Singe, Dva ouest = Oiseau, Khen nord-ouest =
    // Chien et Cochon). Le parkha natal de la regle Berzin (via
    // l'annee de la mere, saisie au debut du sipa ho sur la fiche)
    // remplace cette regle approchee quand l'annee est connue.
    static readonly int[] ParkhaParAnimal = { 4, 5, 5, 6, 7, 7, 0, 1, 1, 2, 3, 3 };

    // ---- geometrie du sipa ho (partagee par le dessin et les clics) ----
    // ratios mesures sur le nouveau dessin de reference 992x992 de
    // l'utilisateur (ImageTortue) : centre du disque central recale a
    // (0,4884 ; 0,5197) ; rayons des anneaux et cotes des medaillons
    // conserves (memes valeurs que la page tibetaine du site)
    internal const double SipaCx = 0.4884, SipaCy = 0.5197;
    internal const double SipaRAn = 0.19875, SipaRSep = 0.1631,
                          SipaRExt = 0.23125, SipaRPk = 0.129;
    internal const double SipaTAn = 0.065, SipaTPk = 0.044, SipaTMe = 0.045;

    // angles fixes des parkhas sur la boussole (degres, y ecran vers le
    // bas : 270 = en haut = sud (Li, feu), 180 = a gauche = est (Zin,
    // bois)), dans l'ordre de la table Calcul.Parkhas
    static readonly double[] AnglesParkhas = { 270, 315, 0, 45, 90, 135, 180, 225 };

    // grille des 9 mewas au centre du disque : spirale traditionnelle
    // lue 9 8 7 / 2 1 6 / 3 4 5, case centrale = mewa 1 (blanc)
    static readonly int[,] GrilleMewas = { { 9, 8, 7 }, { 2, 1, 6 }, { 3, 4, 5 } };

    public TibetainForm(Theme th, Carte c)
    {
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        this.th = th;
        this.c = c;
        titre = th.Nom + " \u2014 " + Textes.T("Th\u00e8me tib\u00e9tain");
        Text = titre;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9F);
        AutoScroll = true;
        BackColor = FondIvoire;

        int w = Math.Min(1400, Screen.FromControl(this).Bounds.Width - 80);
        int tT = TortueTaille(w);
        var im0 = ImageTortue();
        int hT = im0 == null ? tT : tT * im0.Height / im0.Width;
        int y0 = EnteteH(c) + 8;          // debut du sipa ho (haut de la tortue)
        int h = y0 + hT + 68;
        var bFn = new Button { Text = Textes.T("Fonctions tib\u00e9taines..."),
                               Left = w - 180, Top = 4, Width = 176 };
        var menuFn = new ContextMenuStrip();
        menuFn.Items.Add(Textes.T("Bag rtsis (couple)..."), null,
                         (s2, e2) => new BagRtsisForm(th).Show(this));
        menuFn.Items.Add(Textes.T("Interpr\u00e9tations..."), null,
                         (s2, e2) => InterpretationsReunies());
        menuFn.Items.Add(Textes.T("Mewa (interpr\u00e9tation)..."), null,
                         (s2, e2) => MewaInterpretation());
        menuFn.Items.Add(Textes.T("Demeures lunaires (nakshatras)..."), null,
                         (s2, e2) => new DirectionsForm(
                             Textes.T("Demeures lunaires (nakshatras)") + " \u2014 " + th.Nom,
                             Nakshatras.Fiche(c)).Show(this));
        menuFn.Items.Add(Textes.T("Parkhas ann\u00e9e par ann\u00e9e..."), null,
                         (s2, e2) => ParkhasAnneeParAnnee());
        menuFn.Items.Add(Textes.T("Pratiques du jour..."), null,
                         (s2, e2) => PratiquesJour());
        menuFn.Items.Add(Textes.T("Signe animal (interpr\u00e9tation)..."), null,
                         (s2, e2) => SigneAnimal());
        menuFn.Items.Add(Textes.T("Calendrier d'un mois..."), null,
                         (s2, e2) => CalendrierMois());
        menuFn.Items.Add(Textes.T("Les 4 piliers (jungtsi)..."), null,
                         (s2, e2) => PiliersJungtsi());
        bFn.Click += (s2, e2) => menuFn.Show(bFn, new Point(0, bFn.Height));
        Controls.Add(bFn);
        var p = new Panel { Width = w, Height = h, BackColor = FondIvoire };
        p.Paint += Dessine;
        p.MouseClick += ClicSipa;
        p.MouseMove += SurvolSipa;
        Controls.Add(p);
        // saisie de l'annee de naissance de la mere en haut a gauche du
        // sipa ho : elle fixe le parkha natal exact (regle Berzin)
        // affiche a l'est de la tortue et dans l'en-tete de la fiche
        var fSaisie = new Font("Segoe UI", 11F);
        var lbM = new Label { Text = Textes.T("Ann\u00e9e de naissance de la m\u00e8re :"),
                              Left = 8, Top = y0 + 12, AutoSize = true,
                              Font = fSaisie };
        int xTx = 8 + TextRenderer.MeasureText(lbM.Text, fSaisie).Width + 16;
        var txM = new TextBox { Left = xTx, Top = y0 + 8, Width = 84,
                                Font = fSaisie };
        if (th.AnneeMere.HasValue) txM.Text = th.AnneeMere.Value.ToString();
        var bM = new Button { Text = Textes.T("Actualiser"), Left = xTx + 92,
                              Top = y0 + 7, Width = 104, Height = 30, Font = fSaisie };
        bM.Click += (s2, e2) =>
        {
            if (AppliqueAnneeMere(txM.Text))
                p.Invalidate();   // actualise le sipa ho et la legende
        };
        p.Controls.Add(lbM); p.Controls.Add(txM); p.Controls.Add(bM);
        ClientSize = new Size(Math.Min(w + 22, Screen.FromControl(this).Bounds.Width - 60),
                              Math.Min(h + 8, Screen.FromControl(this).Bounds.Height - 80));
    }

    // hauteur de l'en-tete (titre + lignes dont la comparaison annuelle des
    // cinq forces, + 1 ligne si avertissement tropical)
    static int EnteteH(Carte c) => 560 + (c.Ayanamsa == 0 ? 36 : 0);

    // taille d'affichage de la tortue doree (carre inscrit sous l'en-tete)
    static int TortueTaille(int w) => Math.Min(w - 60, 620);

    // annee de naissance de la mere, saisie au debut du sipa ho sur
    // la fiche principale : memorisee avec la fiche, elle fixe le parkha
    // natal exact (regle Berzin) affiche a l'est du sipa ho, dans
    // l'en-tete et dans la fiche "Parkhas annee par annee"
    bool AppliqueAnneeMere(string texte)
    {
        if (!int.TryParse(texte.Trim(), out int anMere) || anMere < 1800 || anMere > 2100)
        {
            MessageBox.Show(this, Textes.T("Ann\u00e9e invalide (1800 \u00e0 2100)."),
                            Textes.T("Parkha natal"));
            return false;
        }
        Calcul.TempsTibetain(c, out double lo, out int anTib);
        int anTibMere = Calcul.AnneeTibetaine(new DateTime(anMere, 6, 15));
        int ageMere = anTib - anTibMere + 1;
        if (ageMere < 1)
        {
            MessageBox.Show(this, Textes.T("La m\u00e8re doit \u00eatre n\u00e9e avant l'enfant."),
                            Textes.T("Parkha natal"));
            return false;
        }
        // memorisation de l'annee de la mere avec la fiche : le dessin
        // du sipa ho place alors le vrai parkha natal a l'est (regle
        // Berzin) a chaque ouverture, sans nouvelle saisie
        th.AnneeMere = anMere;
        if (Db.Chemin != "" && !Db.EnregistreAnneeMere(th.Nom, anMere))
            MessageBox.Show(this, Textes.T("M\u00e9morisation impossible : ") + Db.Erreur,
                            Textes.T("Parkha natal"));
        return true;
    }

    // fiche "Parkhas annee par annee" : le mouvement annuel des parkhas
    // (regle Berzin : homme, horaire depuis Li ; femme, antihoraire
    // depuis Kham), un parkha par annee d'age tibetain, cycle de 8 ans ;
    // le parkha natal de Berzin (via la mere) est rappele a part, car
    // il est distinct du parkha de l'age 1
    void ParkhasAnneeParAnnee()
    {
        Calcul.TempsTibetain(c, out double lo, out int anTib);
        int anCour = Calcul.AnneeTibetaine(DateTime.Now);
        int ageTib = anCour - anTib + 1;
        bool homme = th.Sexe == 0;
        var lignes = new List<string>();
        lignes.Add(string.Format(Textes.T("LES PARKHAS ANNÉE PAR ANNÉE — {0}"), th.Nom));
        lignes.Add("");
        lignes.Add(Textes.T("Mouvement annuel (règle Berzin) : un parkha par année d'âge"));
        lignes.Add(Textes.T("tibétain, cycle de 8 ans — homme : horaire depuis Li (Feu, Sud) ;"));
        lignes.Add(Textes.T("femme : antihoraire depuis Kham (Eau, Nord)."));
        lignes.Add("");
        lignes.Add(Textes.T("Premier cycle (âges 1 à 8) :"));
        for (int age = 1; age <= 8; age++)
        {
            int pk = Calcul.ParkhaProgresse(age, homme);
            lignes.Add(string.Format(Textes.T("  Âge {0}{1} — année {2} : {3} — {4} — {5}"),
                       age, age == 1 ? Textes.T("  (naissance)") : "", anTib + age - 1,
                       Calcul.Parkhas[pk], Textes.T(Calcul.ParkhasElement[pk]),
                       Textes.T(Calcul.ParkhasDirection[pk])));
        }
        lignes.Add(Textes.T("  (puis le même cycle se répète tous les 8 ans)"));
        lignes.Add("");
        if (th.AnneeMere.HasValue)
        {
            int anTibMere = Calcul.AnneeTibetaine(
                new DateTime(th.AnneeMere.Value, 6, 15));
            int pkNat = Calcul.ParkhaNatal(anTibMere, anTib);
            lignes.Add(string.Format(Textes.T("Parkha natal (règle Berzin, mère née en {0}) : {1} — {2} — {3}"),
                       th.AnneeMere.Value, Calcul.Parkhas[pkNat],
                       Textes.T(Calcul.ParkhasElement[pkNat]),
                       Textes.T(Calcul.ParkhasDirection[pkNat])));
            lignes.Add("");
        }
        lignes.Add(string.Format(Textes.T("Année courante {0} (âge tibétain {1}) : {2}"),
                   anCour, ageTib, Calcul.Parkhas[Calcul.ParkhaProgresse(ageTib, homme)]));
        for (int k = 1; k <= 3; k++)
        {
            int pk = Calcul.ParkhaProgresse(ageTib + k, homme);
            lignes.Add(string.Format(Textes.T("  {0} (âge {1}) : {2} — {3} — {4}"),
                       anCour + k, ageTib + k, Calcul.Parkhas[pk],
                       Textes.T(Calcul.ParkhasElement[pk]),
                       Textes.T(Calcul.ParkhasDirection[pk])));
        }
        new DirectionsForm(Textes.T("Parkhas année par année") + " — " + th.Nom, lignes).Show(this);
    }

    // fiche jungtsi : les 4 piliers du systeme tibetain (elements par
    // engendrement, Dondrub Dorje / tibastro.be), distincts du cycle
    // sexagesimal classique chinois affiche dans la fenetre theme chinois
    void PiliersJungtsi()
    {
        var dtb = Calcul.DateTibetainePiliers(c);
        Calcul.TempsTibetain(c, out double lo, out int anTib);
        int brAn = (((anTib - 4) % 12) + 12) % 12;
        string elAn = Calcul.ElementsTib[Calcul.ElementAnneeTib(anTib)];
        string anAn = Calcul.AnimauxTib[brAn];
        var lignes = new List<string>();
        lignes.Add(Textes.T("LES 4 PILIERS (JUNGTSI) — SYSTÈME TIBÉTAIN"));
        lignes.Add("");
        lignes.Add(Textes.T("Le jungtsi lit les quatre piliers dans le système tibétain :"));
        lignes.Add(Textes.T("les éléments se suivent par engendrement (Bois, Feu, Terre,"));
        lignes.Add(Textes.T("Métal, Eau) ; la polarité Yang/Yin n'existe pas dans ce"));
        lignes.Add(Textes.T("système. Ce calcul est distinct du cycle sexagésimal classique"));
        lignes.Add(Textes.T("chinois, affiché dans la fenêtre Thème chinois."));
        lignes.Add("");
        lignes.Add(string.Format(Textes.T("── PILIER DE L'ANNÉE (année tibétaine {0}) ──"), anTib));
        lignes.Add("");
        lignes.Add("  " + Textes.T(elAn) + " — " + Textes.T(anAn));
        lignes.Add("");
        lignes.Add("  " + Chinois.TexteElement(elAn));
        lignes.Add("  " + Chinois.TexteAnimal(anAn));
        lignes.Add("");
        Pil(lignes, string.Format(Textes.T("PILIER DU MOIS (mois lunaire tibétain {0})"), dtb.Mois),
            Calcul.ElementsTib[dtb.MoisElem], Calcul.AnimauxTib[dtb.MoisAnimal]);
        Pil(lignes, string.Format(Textes.T("PILIER DU JOUR (jour lunaire {0}/30)"), dtb.Jour),
            Calcul.ElementsTib[dtb.JourElem], Calcul.AnimauxTib[dtb.JourAnimal]);
        Pil(lignes, string.Format(Textes.T("PILIER DE L'HEURE (doubles-heures : {0}h-{1}h)"),
            dtb.HeureDebut.ToString("00"), ((dtb.HeureDebut + 2) % 24).ToString("00")),
            Calcul.ElementsTib[dtb.HeureElem], Calcul.AnimauxTib[dtb.HeureAnimal]);
        new DirectionsForm(Textes.T("Les 4 piliers (jungtsi)") + " — " + th.Nom,
                           lignes, true).Show(this);
    }

    // bloc d'un pilier jungtsi : element + animal, puis les deux textes
    static void Pil(List<string> lignes, string titre, string elem, string anim)
    {
        lignes.Add("── " + titre + " ──");
        lignes.Add("");
        lignes.Add("  " + Textes.T(elem) + " — " + Textes.T(anim));
        lignes.Add("");
        lignes.Add("  " + Chinois.TexteElement(elem));
        lignes.Add("  " + Chinois.TexteAnimal(anim));
        lignes.Add("");
    }

    // interpretation complete du signe animal de l'annee tibetaine
    void SigneAnimal()
    {
        Calcul.TempsTibetain(c, out double lo, out int anTib);
        new DirectionsForm(Textes.T("Signe animal tib\u00e9tain") + " — " + th.Nom,
                           InterpTib.SigneInterpretation(anTib), true).Show(this);
    }

    void AnimalDuJour()
    {
        var dtb = Calcul.DateTibetainePiliers(c);
        new DirectionsForm(Textes.T("Animal du jour lunaire") + " — " + th.Nom,
                           InterpTib.AnimalDuJourInterpretation(dtb.JourAnimal)).Show(this);
    }

    // interpretations reunies dans une seule fenetre : gyoukar natal,
    // element et animal de naissance, animal du jour lunaire
    void InterpretationsReunies()
    {
        var dtb = Calcul.DateTibetainePiliers(c);
        Calcul.TempsTibetain(c, out double lo, out int anTib);
        var lignes = new List<string>();
        lignes.AddRange(InterpTib.GyoukarInterpretation(dtb.Gyoukar));
        lignes.Add("");
        lignes.AddRange(InterpTib.ElementInterpretation(anTib));
        lignes.Add("");
        // signe animal : interpretation complete (personnalite,
        // carriere, partenaires) du fichier AstTib.fr.txt de l'utilisateur
        lignes.AddRange(InterpTib.SigneInterpretation(anTib));
        lignes.Add("");
        lignes.AddRange(InterpTib.AnimalDuJourInterpretation(dtb.JourAnimal));
        // variante marquee : pas de coupe des lignes, les paragraphes
        // passent a la ligne tout seuls (WordWrap)
        new DirectionsForm(Textes.T("Interpr\u00e9tations") + " — " + th.Nom, lignes, true).Show(this);
    }

    // calendrier des pratiques bouddhistes : deite du jour lunaire
    void PratiquesJour()
    {
        var dtb = Calcul.DateTibetainePiliers(c);
        new DirectionsForm(Textes.T("Pratiques bouddhistes") + " — " + th.Nom,
                           InterpTib.PratiqueJourInterpretation(dtb.Jour, dtb.Annee)).Show(this);
    }

    // calendrier des pratiques d'un mois civil saisi (mois + annee)
    void CalendrierMois()
    {
        using (var dlg = new SolaireForm(DateTime.Now.Year, "", false, true))
        {
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            new DirectionsForm(Textes.T("Pratiques bouddhistes ") +
                dlg.Mois.ToString("00") + "/" + dlg.Annee + " — " + th.Nom,
                InterpTib.CalendrierPratiques(dlg.Annee, dlg.Mois)).Show(this);
        }
    }

    // interpretation du mewa natal (fiches tibastro.be "Mewa"
    // information", Tibetan Buddhist Encyclopedia - tradition du
    // Beryl Blanc)
    void MewaInterpretation()
    {
        Calcul.TempsTibetain(c, out double lo, out int anTib);
        int mw = Calcul.Mewa(anTib);
        new DirectionsForm(Textes.T("Mewa natal ") + mw + " — " + th.Nom,
                           MewasTexte.Interpretation(mw)).Show(this);
    }

    // medaillon(s) dessines juste apres une ligne de l'en-tete ; rien
    // si l'image est absente. Interligne 32 px : medaillons de 26 px,
    // centres, avec un liseré gris (les medaillons clairs — Métal,
    // mewas blancs — ressortent ainsi sur le fond ivoire).
    static void LigneMedaillons(Graphics g, string texte, Font f, int x,
                                int y, Image[] ims, float t = 26)
    {
        if (ims == null) return;
        var sz = g.MeasureString(texte, f);
        float xx = x + sz.Width + 4;
        foreach (var im in ims)
        {
            if (im == null) continue;
            g.DrawImage(im, xx, y + 3, t, t);
            g.DrawRectangle(Pens.Gray, xx, y + 3, t, t);
            xx += t + 4;
        }
    }

    // medaillon centre sur un point d'un cercle du sipa ho : image si
    // disponible, sinon texte de repli (glyphe emoji, nom du parkha,
    // numero du mewa) trace au centre du point
    static void DessineMedaillon(Graphics g, Image im, string repli, Font f,
                                 double x, double y, float t)
    {
        if (im != null)
        {
            var rct = new RectangleF((float)x - t / 2, (float)y - t / 2, t, t);
            g.DrawImage(im, rct);
            g.DrawRectangle(Pens.Gray, rct.X, rct.Y, rct.Width, rct.Height);
            return;
        }
        var sz = g.MeasureString(repli, f);
        g.DrawString(repli, f, Brushes.Black, (float)x - sz.Width / 2,
                     (float)y - sz.Height / 2);
    }

    // ---- style du sipa ho du site (tibetaine.php) ----

    // trigrammes unicode des parkhas, meme ordre que Calcul.Parkhas
    // (Li, Khon, Dva, Khen, Kham, Gin, Zin, Zon) ; memes glyphes que
    // le sipa ho du site
    static readonly string[] TrigrammesParkhas =
        { "\u2632", "\u2637", "\u2631", "\u2630", "\u2635", "\u2636", "\u2633", "\u2634" };

    // fond des medaillons de mewa (meme table que le site : blanc pour
    // les mewas 1, 6 et 8, sinon la couleur du mewa)
    static Color FondMewa(int m) => m switch
    {
        2 => Color.FromArgb(34, 34, 34),
        3 => Color.FromArgb(43, 95, 168),
        4 => Color.FromArgb(46, 125, 58),
        5 => Color.FromArgb(217, 181, 42),
        7 => Color.FromArgb(192, 52, 29),
        9 => Color.FromArgb(192, 52, 29),
        _ => Color.FromArgb(250, 250, 250),
    };

    // couleur du numero dans un medaillon de mewa (blanc sur fond
    // fonce, gris tres sombre sur fond clair)
    static Color TexteMewa(int m) =>
        (m == 2 || m == 3 || m == 4 || m == 7 || m == 9)
            ? Color.White : Color.FromArgb(34, 34, 34);

    // medaillon du sipa ho dans le style du site : pastille circulaire
    // a bord d'or, glyphe centre, et eventuellement un texte secondaire
    // sous le glyphe (nom du parkha sous son trigramme)
    internal static void DessineMedaillonSite(Graphics g, string glyphe, Font fGly,
                                     string sous, double x, double y, float t,
                                     Color fond, Color texte, float bord)
    {
        using var bF = new SolidBrush(fond);
        using var pO = new Pen(Color.FromArgb(146, 108, 30), bord);
        float r = t / 2F;
        g.FillEllipse(bF, (float)x - r, (float)y - r, t, t);
        g.DrawEllipse(pO, (float)x - r, (float)y - r, t, t);
        using var bT = new SolidBrush(texte);
        var sz = g.MeasureString(glyphe, fGly);
        g.DrawString(glyphe, fGly, bT, (float)x - sz.Width / 2F,
                     (float)y - sz.Height / 2F - (sous != null ? t * 0.07F : 0F));
        if (sous != null)
        {
            using var fNom = new Font("Segoe UI", Math.Max(6F, t * 0.25F),
                                      FontStyle.Regular, GraphicsUnit.Pixel);
            sz = g.MeasureString(sous, fNom);
            g.DrawString(sous, fNom, bT, (float)x - sz.Width / 2F,
                         (float)y - sz.Height / 2F + t * 0.3F);
        }
    }

    // variante pratique : un seul medaillon
    // variante pratique : un seul medaillon
    static Image[] Un(Image im) => im == null ? null : new[] { im };

    static string DateT(double tjd)
    {
        var dt = new DateTime(1970, 1, 1).AddDays(tjd - 2440587.5);
        return dt.ToString("dd/MM/yyyy");
    }

    // dessin complet, partage entre la fenetre dediee et la fenetre du
    // theme (preference de zodiaque = Tibetain)
    public static void DessineCarte(Graphics g, int w, int h, Theme th, Carte c)
    {
        g.Clear(FondIvoire);
        int x = Math.Min(w, h) / 8;           // carte reduite (cases plus petites)
        int cx = w / 2, cy = EnteteH(c) + 2 * x;   // centre de la couronne
        var fTitre = new Font("Segoe UI", 16F, FontStyle.Bold);
        var fTxt = new Font("Segoe UI", 14F);
        var fSigne = new Font("Segoe UI Symbol", Math.Max(12F, x / 4F));
        var fCorps = new Font("Segoe UI Symbol", Math.Max(11F, x / 5F));

        // temps tibetains (ThemeTibetain du BCB5)
        double losar, tib;
        int anTib;
        tib = Calcul.TempsTibetain(c, out losar, out anTib);
        double nouvLune = tib - 18.0;
        int anT = anTib - 4;
        string animal = Calcul.AnimauxTib[((anT % 12) + 12) % 12];
        string elem = Calcul.ElementsTib[(((anT % 10) + 10) % 10) / 2];

        int y = 6;
        g.DrawString(th.Nom + " \u2014 " + Textes.T("Th\u00e8me tib\u00e9tain"), fTitre, Brushes.Black, 8, y); y += 34;
        // bandeau des cinq elements sur la premiere ligne (a gauche du
        // bouton "Fonctions tibetaines"), medaillons embarques avec
        // liseres gris comme les autres lignes de l'en-tete
        var imgsEl = new Image[Calcul.ElementsTib.Length];
        for (int iE = 0; iE < imgsEl.Length; iE++)
            imgsEl[iE] = Chinois.ImageElement(Calcul.ElementsTib[iE]);
        int tEl = 28, eEl = 6;
        float xEl = w - 192 - imgsEl.Length * (tEl + eEl) + eEl;
        for (int iE = 0; iE < imgsEl.Length; iE++)
        {
            if (imgsEl[iE] == null) continue;
            g.DrawImage(imgsEl[iE], xEl, 9, tEl, tEl);
            g.DrawRectangle(Pens.Gray, xEl, 9, tEl, tEl);
            xEl += tEl + eEl;
        }
        g.DrawString(string.Format(Textes.T("Année tibétaine {0} : {1} {2}   (Losar : {3})"),
                     anTib, Textes.T(elem), Textes.T(animal), DateT(losar)), fTxt, Brushes.Black, 8, y); y += 32;
        g.DrawString(string.Format(Textes.T("Nouvelle lune : {0}   Temps tibétain (+18 j) : {1}"),
                     DateT(nouvLune), DateT(tib)), fTxt, Brushes.Black, 8, y); y += 32;
        // date tibetaine exacte du jour de naissance (calendrier Phugpa) :
        // jour lunaire 1-30, mois (eventuellement bissextile), jours omis
        // ou dedoubles du systeme des lunaisons
        var dtb = Calcul.DateTibetainePiliers(c);
        string sJour = string.Format(Textes.T("jour lunaire {0}/30"), dtb.Jour);
        if (dtb.JourDouble)
            sJour += dtb.Occurrence == 2 ? Textes.T(" (2e occurrence — jour dédoublé)")
                                         : Textes.T(" (1re occurrence — jour dédoublé)");
        if (dtb.JourPrecedentOmis)
            sJour += Textes.T(" — le jour lunaire précédent est omis");
        g.DrawString(string.Format(Textes.T("Date tibétaine (Phugpa) : {0}, mois {1}{2}, année {3}"),
                     sJour, dtb.Mois, dtb.MoisBissextile ? Textes.T(" (bissextile)") : "", dtb.Annee),
                     fTxt, Brushes.Black, 8, y); y += 32;
        // les 4 piliers : element + animal du mois, du jour et de l'heure
        // (le pilier de l'annee est la ligne "Annee tibetaine" ci-dessus)
        string pilMois = Textes.T(Calcul.ElementsTib[dtb.MoisElem]) + " " + Textes.T(Calcul.AnimauxTib[dtb.MoisAnimal]);
        string pilJour = Textes.T(Calcul.ElementsTib[dtb.JourElem]) + " " + Textes.T(Calcul.AnimauxTib[dtb.JourAnimal]);
        string pilHeure = Textes.T(Calcul.ElementsTib[dtb.HeureElem]) + " " + Textes.T(Calcul.AnimauxTib[dtb.HeureAnimal]);
        g.DrawString(string.Format(Textes.T("4 piliers — Mois : {0} ; Jour : {1} ; Heure ({2}h-{3}h) : {4}"),
                     pilMois, pilJour, dtb.HeureDebut.ToString("00"),
                     ((dtb.HeureDebut + 2) % 24).ToString("00"), pilHeure),
                     fTxt, Brushes.Black, 8, y); y += 32;
        // planete du jour et constellation lunaire (gyoukar)
        g.DrawString(string.Format(Textes.T("Planète du jour : {0} ({1}) — Gyoukar {2}/27 : {3} ({4}), maitre {5}"),
                     Calcul.PlanetesJourTib[dtb.JourSemaine],
                     Textes.T(Calcul.PlanetesJourFr[dtb.JourSemaine]),
                     dtb.Gyoukar + 1, Calcul.GyoukarTib[dtb.Gyoukar],
                     Calcul.GyoukarSkt[dtb.Gyoukar],
                     Textes.T(Calcul.GyoukarMaitre[dtb.Gyoukar])),
                     fTxt, Brushes.Black, 8, y); y += 32;
        // mewa de l'annee tibetaine (cycle de 9)
        int mw = Calcul.Mewa(anTib);
        string sMw = string.Format(Textes.T("Mewa natal {0} — {1} — {2} — {3}"), mw,
                     Textes.T(Calcul.MewasColor[mw - 1]), Textes.T(Calcul.MewasElement[mw - 1]),
                     Textes.T(Calcul.MewasDirection[mw - 1]));
        g.DrawString(sMw, fTxt, Brushes.Black, 8, y);
        LigneMedaillons(g, sMw, fTxt, 8, y, Un(Chinois.ImageMewa(mw)));
        y += 32;
        // mewas corps / vitalite / pouvoir / lungta (regles tibastro.be)
        int mv = Calcul.MewaVitalite(mw), mp = Calcul.MewaPouvoir(mw),
            ml = Calcul.MewaLungta(anTib);
        string sMs = string.Format(Textes.T("Mewas : Corps {0} ({1}) ; Vitalité (sok) {2} ({3}) ; Pouvoir (wangtang) {4} ({5}) ; Lungta {6} ({7})"),
                     mw, Textes.T(Calcul.MewasColor[mw - 1]), mv, Textes.T(Calcul.MewasColor[mv - 1]),
                     mp, Textes.T(Calcul.MewasColor[mp - 1]), ml, Textes.T(Calcul.MewasColor[ml - 1]));
        g.DrawString(sMs, fTxt, Brushes.Black, 8, y);
        LigneMedaillons(g, sMs, fTxt, 8, y,
                        new[] { Chinois.ImageMewa(mw), Chinois.ImageMewa(mv),
                                Chinois.ImageMewa(mp), Chinois.ImageMewa(ml) }, 22);
        y += 32;
        // mewa du jour lunaire (regle tibastro.be "Day mewa") ; il
        // change aussi les jours omis et reste le meme les jours
        // dedoubles (2e occurrence = meme valeur que la 1re)
        int mj = Calcul.MewaDuJour(dtb.Mois, dtb.Jour);
        string sMj = string.Format(Textes.T("Mewa du jour lunaire {0}/30 : {1} — {2}"),
                     dtb.Jour, mj, Textes.T(Calcul.MewasColor[mj - 1]));
        g.DrawString(sMj, fTxt, Brushes.Black, 8, y);
        LigneMedaillons(g, sMj, fTxt, 8, y, Un(Chinois.ImageMewa(mj)));
        y += 32;
        // parkha descendant (annee courante), regle d'Erlewine
        int anCour = Calcul.AnneeTibetaine(DateTime.Now);
        int pk = Calcul.ParkhaDescendant(th.Sexe, anTib, anCour);
        string sPk = string.Format(Textes.T("Parkha descendant {0} : {1} — {2} — {3}"),
                     anCour, Calcul.Parkhas[pk], Textes.T(Calcul.ParkhasElement[pk]),
                     Textes.T(Calcul.ParkhasDirection[pk]));
        g.DrawString(sPk, fTxt, Brushes.Black, 8, y);
        LigneMedaillons(g, sPk, fTxt, 8, y, Un(Chinois.ImageParkha(Calcul.Parkhas[pk])));
        y += 32;
        // mewa et parkha progresses pour l'annee courante (regles Berzin)
        int ageTib = anCour - anTib + 1;
        int mwP = Calcul.MewaProgresse(mw, ageTib, th.Sexe == 0);
        int pkP = Calcul.ParkhaProgresse(ageTib, th.Sexe == 0);
        string sPr = string.Format(Textes.T("Mewa progressé {0} (âge tibétain {1}) : {2} — {3} ; Parkha progressé : {4}"),
                     anCour, ageTib, mwP, Textes.T(Calcul.MewasColor[mwP - 1]), Calcul.Parkhas[pkP]);
        g.DrawString(sPr, fTxt, Brushes.Black, 8, y);
        LigneMedaillons(g, sPr, fTxt, 8, y,
                        new[] { Chinois.ImageMewa(mwP),
                                Chinois.ImageParkha(Calcul.Parkhas[pkP]) });
        y += 32;
        // papme (regle tibastro.be) : mewa negatif suivant l'age ; le
        // sens de la spirale depend du genre de l'annee courante
        // (paire = masculine, impaire = feminine), pas du sexe
        int ppm = Calcul.Papme(mw, ageTib, anCour % 2 == 0);
        string sPm = string.Format(Textes.T("Papme {0} (âge tibétain {1}) : {2} — {3}"),
                     anCour, ageTib, ppm, Textes.T(Calcul.MewasColor[ppm - 1]));
        g.DrawString(sPm, fTxt, Brushes.Black, 8, y);
        LigneMedaillons(g, sPm, fTxt, 8, y, Un(Chinois.ImageMewa(ppm)));
        y += 32;
        // les cinq forces de l'astrologie elementaire tibetaine ; les
        // cinq medaillons des agents sont poses juste apres le texte
        var f5 = Calcul.CinqForces(anTib);
        string sF5 = string.Format(Textes.T("Sok {0} — Lüs {1} — Wangtang {2} — Lungta {3} — La {4}"),
                     Textes.T(Calcul.ElementsTib[f5.sok]), Textes.T(Calcul.ElementsTib[f5.lus]),
                     Textes.T(Calcul.ElementsTib[f5.wang]), Textes.T(Calcul.ElementsTib[f5.lungta]),
                     Textes.T(Calcul.ElementsTib[f5.la]));
        g.DrawString(sF5, fTxt, Brushes.Black, 8, y);
        var imgs5 = new Image[Calcul.ElementsTib.Length];
        for (int i5 = 0; i5 < imgs5.Length; i5++)
            imgs5[i5] = Chinois.ImageElement(Calcul.ElementsTib[i5]);
        LigneMedaillons(g, sF5, fTxt, 8, y, imgs5, 26);
        y += 32;

        // comparaison des cinq forces de l'annee courante avec celles de
        // l'annee de naissance : mere = soutien, fils = depense, ami =
        // chance, ennemi = obstacle, meme element = neutre
        var f5c = Calcul.CinqForces(anCour);
        string anCourNom = Textes.T(Calcul.ElementsTib[f5c.wang]) + " " +
                           Textes.T(Calcul.AnimauxTib[(((anCour - 4) % 12) + 12) % 12]);
        g.DrawString(string.Format(Textes.T("Année courante {0} : {1} — cinq forces (naissance → année) :"),
                     anCour, anCourNom), fTxt, Brushes.Black, 8, y); y += 32;
        int rS = Calcul.RelationElements(f5.sok, f5c.sok);
        int rL = Calcul.RelationElements(f5.lus, f5c.lus);
        int rW = Calcul.RelationElements(f5.wang, f5c.wang);
        int rG = Calcul.RelationElements(f5.lungta, f5c.lungta);
        int rA = Calcul.RelationElements(f5.la, f5c.la);
        g.DrawString(string.Format(Textes.T("Sok {0}-{1} {2} — Lüs {3}-{4} {5} — Wangtang {6}-{7} {8} — Lungta {9}-{10} {11} — La {12}-{13} {14}"),
                     Textes.T(Calcul.ElementsTib[f5.sok]), Textes.T(Calcul.ElementsTib[f5c.sok]), Textes.T(Calcul.RelationsCinqForces[rS]),
                     Textes.T(Calcul.ElementsTib[f5.lus]), Textes.T(Calcul.ElementsTib[f5c.lus]), Textes.T(Calcul.RelationsCinqForces[rL]),
                     Textes.T(Calcul.ElementsTib[f5.wang]), Textes.T(Calcul.ElementsTib[f5c.wang]), Textes.T(Calcul.RelationsCinqForces[rW]),
                     Textes.T(Calcul.ElementsTib[f5.lungta]), Textes.T(Calcul.ElementsTib[f5c.lungta]), Textes.T(Calcul.RelationsCinqForces[rG]),
                     Textes.T(Calcul.ElementsTib[f5.la]), Textes.T(Calcul.ElementsTib[f5c.la]), Textes.T(Calcul.RelationsCinqForces[rA])),
                     fTxt, Brushes.Black, 8, y); y += 32;
        // Relations et calcul des obstacles conserves ; recommandations de
        // pratiques tierces retirees de la version open source.
        g.DrawString(Textes.T("Conseils pratiques non inclus dans la version open source."),
                     fTxt, Brushes.Gray, 8, y);
        y += 32;
        // annees d'obstacle (keg/skag rtsis) : chaque retour de l'animal
        // de naissance, tous les 12 ans (age tibetain 1 a la naissance)
        int anObst = anTib + (((anCour - anTib) / 12) + 1) * 12;
        g.DrawString(string.Format(Textes.T("Obstacles (skag) : prochaine année d'obstacle {0} (âge tibétain {1}) — retour de l'animal de naissance"),
                     anObst, anObst - anTib + 1), fTxt, Brushes.Black, 8, y); y += 32;
        if (c.Ayanamsa == 0)
            g.DrawString(Textes.T("(zodiaque tropical — le thème tibétain se trace en zodiaque sidéral : Préférences)"),
                         fTxt, Brushes.Gray, 8, y);

        // ---- sipa ho : le dessin de reference et ses anneaux ----
        // image du fond (tortue doree, disque central transparent) posee
        // sous l'en-tete ; dans le disque : les 12 animaux en couronne,
        // les 8 parkhas en images aux positions fixes de la boussole et
        // les 9 mewas en grille carree 3x3 au centre. L'animal de
        // naissance se cale a l'est (a gauche) ; le mewa et le parkha
        // nataux sont surlignes d'or (sud en haut, est a gauche).
        int tT = TortueTaille(w);
        int x0 = (w - tT) / 2, y0 = EnteteH(c) + 8;
        var imT = ImageTortue();
        int hT = tT;
        if (imT != null)
        {
            hT = tT * imT.Height / imT.Width;
            g.DrawImage(imT, x0, y0, tT, hT);
        }
        // centre REEL du disque dans l'image (ratios mesures sur le
        // dessin de reference 992x992), pas le centre geometrique
        double cxT = x0 + SipaCx * tT, cyT = y0 + SipaCy * hT;
        int animNat = (((anTib - 4) % 12) + 12) % 12;
        // parkha natal : regle Berzin (via l'annee tibetaine de la mere,
        // memorisee avec la fiche) si l'annee de la mere est connue ;
        // sinon regle approchee du secteur de l'animal de naissance. Il
        // est dessine a sa position fixe de la boussole, encadre d'or
        int pkNat;
        string reglePk;
        if (th.AnneeMere.HasValue)
        {
            int anTibMere = Calcul.AnneeTibetaine(
                new DateTime(th.AnneeMere.Value, 6, 15));
            pkNat = Calcul.ParkhaNatal(anTibMere, anTib);
            reglePk = string.Format(Textes.T("Parkha natal exact (règle Berzin, mère née en {0}), encadré d'or."),
                      th.AnneeMere.Value);
        }
        else
        {
            pkNat = ParkhaParAnimal[animNat];
            reglePk = Textes.T("Parkha natal approché (secteur de l'animal) — pour le parkha natal exact, saisir l'année de la mère en haut à gauche du sipa ho.");
        }
        double rAn = SipaRAn * tT, rSep = SipaRSep * tT,
               rExt = SipaRExt * tT, rPk = SipaRPk * tT;
        float tAn = (float)(SipaTAn * tT), tPk = (float)(SipaTPk * tT),
              tMe = (float)(SipaTMe * tT);
        // un cercle separateur entre les animaux et les parkhas, puis
        // douze traits radiaux a mi-chemin entre deux animaux voisins
        // (du separateur jusqu'au bord externe de la couronne)
        using (var penC = new Pen(Color.FromArgb(146, 108, 30), 2F))
        {
            g.DrawEllipse(penC, (float)(cxT - rSep), (float)(cyT - rSep),
                          2 * (float)rSep, 2 * (float)rSep);
            for (int i = 0; i < 12; i++)
            {
                double ang = (180 + 30 * (animNat - i) + 15) * Math.PI / 180.0;
                double co = Math.Cos(ang), si = Math.Sin(ang);
                g.DrawLine(penC, (float)(cxT + rSep * co), (float)(cyT + rSep * si),
                                (float)(cxT + rExt * co), (float)(cyT + rExt * si));
            }
        }
        // animaux : medaillons PNG embarques, avec repli emoji si une
        // ressource manque, orientes pour placer l'animal natal a l'est
        var ivoire = Color.FromArgb(255, 253, 244);
        using (var fMedA = new Font("Segoe UI Emoji", Math.Max(9F, tAn * 0.72F),
                                    FontStyle.Regular, GraphicsUnit.Pixel))
        {
            for (int i = 0; i < 12; i++)           // animaux, tous les 30 degres
            {
                double ang = (180 + 30 * (animNat - i)) * Math.PI / 180.0;
                float pxA = (float)(cxT + rAn * Math.Cos(ang)) - tAn / 2F;
                float pyA = (float)(cyT + rAn * Math.Sin(ang)) - tAn / 2F;
                var imA = Chinois.ImageAnimal(i);
                if (imA != null)
                    g.DrawImage(imA, pxA, pyA, tAn, tAn);
                else
                    DessineMedaillonSite(g, GlyphesAnimaux[i], fMedA, null,
                        cxT + rAn * Math.Cos(ang), cyT + rAn * Math.Sin(ang), tAn,
                        ivoire, Color.Black, 1.5F);
            }
        }
        // parkhas : images dessinees (pastilles embarquees), posees aux
        // positions FIXES de la boussole, meme convention que le site
        // (sud en haut, est a gauche), sans rotation ; en cas de
        // ressource absente, repli sur le medaillon au trigramme
        using (var fMedP = new Font("Segoe UI Symbol", Math.Max(7F, tPk * 0.52F),
                                    FontStyle.Regular, GraphicsUnit.Pixel))
        {
            for (int k = 0; k < 8; k++)
            {
                double ang = AnglesParkhas[k] * Math.PI / 180.0;
                float pxP = (float)(cxT + rPk * Math.Cos(ang)) - tPk / 2F;
                float pyP = (float)(cyT + rPk * Math.Sin(ang)) - tPk / 2F;
                var imPk = Chinois.ImageParkha(Calcul.Parkhas[k]);
                if (imPk != null)
                    g.DrawImage(imPk, pxP, pyP, tPk, tPk);
                else
                    DessineMedaillonSite(g, TrigrammesParkhas[k], fMedP,
                        Calcul.Parkhas[k], cxT + rPk * Math.Cos(ang),
                        cyT + rPk * Math.Sin(ang), tPk, ivoire, Color.Black, 1.5F);
            }
        }
        // mewas : grille carree 3x3 de cases jointives au centre du
        // disque, spirale traditionnelle 9 8 7 / 2 1 6 / 3 4 5 (case
        // centrale = mewa 1, blanc) ; images pastille embarquees, sinon
        // case de couleur avec le numero
        double gx0 = cxT - 1.5 * tMe, gy0 = cyT - 1.5 * tMe;
        for (int lig = 0; lig < 3; lig++)
            for (int col = 0; col < 3; col++)
            {
                int m = GrilleMewas[lig, col];
                var imM = Chinois.ImageMewa(m);
                float mxG = (float)(gx0 + col * tMe), myG = (float)(gy0 + lig * tMe);
                if (imM != null)
                    g.DrawImage(imM, mxG, myG, tMe, tMe);
                else
                {
                    using (var bM = new SolidBrush(FondMewa(m)))
                        g.FillRectangle(bM, mxG, myG, tMe, tMe);
                    using (var fMedM = new Font("Segoe UI", Math.Max(6F, tMe * 0.62F),
                                                FontStyle.Bold, GraphicsUnit.Pixel))
                    using (var bT2 = new SolidBrush(TexteMewa(m)))
                    {
                        var szM = g.MeasureString(m.ToString(), fMedM);
                        g.DrawString(m.ToString(), fMedM, bT2,
                                     mxG + tMe / 2F - szM.Width / 2F,
                                     myG + tMe / 2F - szM.Height / 2F);
                    }
                }
            }
        // liseres dorees des valeurs natales, tracees EN DERNIER pour
        // ne pas etre recouvertes par les images (meme regle que sur le
        // site) : case du mewa natal dans la grille et cadre du parkha
        // natal a sa place de la boussole
        using (var penOr = new Pen(Color.FromArgb(146, 108, 30), 3F))
        {
            for (int lig = 0; lig < 3; lig++)
                for (int col = 0; col < 3; col++)
                    if (GrilleMewas[lig, col] == mw)
                        g.DrawRectangle(penOr,
                            (float)(gx0 + col * tMe), (float)(gy0 + lig * tMe),
                            tMe, tMe);
            double angN = AnglesParkhas[pkNat] * Math.PI / 180.0;
            g.DrawRectangle(penOr,
                (float)(cxT + rPk * Math.Cos(angN)) - tPk / 2F - 1.5F,
                (float)(cyT + rPk * Math.Sin(angN)) - tPk / 2F - 1.5F,
                tPk + 3F, tPk + 3F);
        }
        // legende sous le dessin : ou se lisent les valeurs de naissance
        g.DrawString(string.Format(Textes.T("Sipa ho — à l'est (à gauche) : l'animal de naissance {0} ; le mewa natal {1} est surligné d'or dans la grille et le parkha natal {2} encadré d'or à sa place de la boussole."),
                     Textes.T(Calcul.AnimauxTib[animNat]), mw, Calcul.Parkhas[pkNat]),
                     fTxt, Brushes.Black, 8, y0 + hT + 6);
        g.DrawString(reglePk, fTxt, Brushes.Black, 8, y0 + hT + 40);

        fTitre.Dispose(); fTxt.Dispose(); fSigne.Dispose(); fCorps.Dispose();
    }

    void Dessine(object sender, PaintEventArgs e)
    {
        var p = (Panel)sender;
        DessineCarte(e.Graphics, p.Width, p.Height, th, c);
    }

    // ---- clic sur les medaillons du sipa ho ----

    // element du sipa ho situe au point (mx, my) du panneau : "A" +
    // indice d'animal (0..11), "P" + indice de parkha (0..7), "M" +
    // numero de mewa (1..9), ou null si rien n'est vise. La geometrie
    // est la meme que celle du dessin (constantes Sipa* : centre reel
    // du disque, rayons des anneaux, grille des mewas)
    string SipaCible(int w, int mx, int my)
    {
        if (ImageTortue() == null) return null;
        int tT = TortueTaille(w);
        int x0 = (w - tT) / 2, y0 = EnteteH(c) + 8;
        // centre REEL du disque, memes ratios que le dessin
        double cxT = x0 + SipaCx * tT, cyT = y0 + SipaCy * tT;
        double dx = mx - cxT, dy = my - cyT;
        double dist = Math.Sqrt(dx * dx + dy * dy);
        Calcul.TempsTibetain(c, out double lo, out int anTib);
        int animNat = (((anTib - 4) % 12) + 12) % 12;
        int pkNat;
        if (th.AnneeMere.HasValue)
        {
            int anTibMere = Calcul.AnneeTibetaine(
                new DateTime(th.AnneeMere.Value, 6, 15));
            pkNat = Calcul.ParkhaNatal(anTibMere, anTib);
        }
        else
            pkNat = ParkhaParAnimal[animNat];
        double rAn = SipaRAn * tT, rPk = SipaRPk * tT;
        double tAn = SipaTAn * tT, tPk = SipaTPk * tT, tMe = SipaTMe * tT;
        double ang = Math.Atan2(dy, dx) * 180.0 / Math.PI;
        // animaux : anneau circulaire, rotation sur l'animal de naissance
        if (Math.Abs(dist - rAn) <= tAn / 2 + 4)
            return "A" + (((animNat - (int)Math.Round((ang - 180) / 30.0))
                           % 12 + 12) % 12);
        // parkhas : images aux positions FIXES de la boussole
        for (int k = 0; k < 8; k++)
        {
            double aR = AnglesParkhas[k] * Math.PI / 180.0;
            double px = cxT + rPk * Math.Cos(aR), py = cyT + rPk * Math.Sin(aR);
            if (Math.Abs(mx - px) <= tPk / 2 + 4 &&
                Math.Abs(my - py) <= tPk / 2 + 4)
                return "P" + k;
        }
        // mewas : grille carree 3x3, meme spirale que le dessin
        double gx0 = cxT - 1.5 * tMe, gy0 = cyT - 1.5 * tMe;
        if (mx >= gx0 && mx < gx0 + 3 * tMe && my >= gy0 && my < gy0 + 3 * tMe)
        {
            int cG = (int)((mx - gx0) / tMe), rG = (int)((my - gy0) / tMe);
            if (cG >= 0 && cG < 3 && rG >= 0 && rG < 3)
                return "M" + GrilleMewas[rG, cG];
        }
        return null;
    }

    // curseur en forme de main sur les medaillons cliquables
    void SurvolSipa(object sender, MouseEventArgs e)
    {
        var p = (Panel)sender;
        p.Cursor = SipaCible(p.Width, e.X, e.Y) != null
            ? Cursors.Hand : Cursors.Default;
    }

    // clic sur un medaillon : fiche d'interpretation de l'animal, du
    // parkha ou du mewa vise
    void ClicSipa(object sender, MouseEventArgs e)
    {
        var p = (Panel)sender;
        string cible = SipaCible(p.Width, e.X, e.Y);
        if (cible == null) return;
        if (cible[0] == 'A')
        {
            int i = int.Parse(cible.Substring(1));
            new DirectionsForm(Textes.T("Sipa ho — Animal : ") +
                               Textes.T(Calcul.AnimauxTib[i]) + " — " + th.Nom,
                               InterpTib.AnimalZodiaqueInterpretation(i)).Show(this);
        }
        else if (cible[0] == 'P')
        {
            int k = int.Parse(cible.Substring(1));
            new DirectionsForm(Textes.T("Sipa ho — Parkha : ") +
                               Calcul.Parkhas[k] + " — " + th.Nom,
                               InterpTib.ParkhaInterpretation(k)).Show(this);
        }
        else
        {
            int m = int.Parse(cible.Substring(1));
            new DirectionsForm(Textes.T("Sipa ho — Mewa : ") + m + " — " + th.Nom,
                               MewasTexte.Interpretation(m)).Show(this);
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        // fermeture en cascade des fenetres filles ouvertes depuis ce
        // theme tibetain (fiches, interpretations, bag rtsis...)
        foreach (var o in Application.OpenForms.Cast<Form>().ToArray())
            if (o != this && o.Owner == this) o.Close();
        base.OnFormClosed(e);
    }
}
