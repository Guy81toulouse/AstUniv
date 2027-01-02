using System.Drawing;

namespace AstUniv;

// Theme vedique (Jyotish) : grahas en zodiaque sideral Lahiri (signe,
// nakshatra et pada, bhava = maison en signes entiers, retrogradation),
// navamsa (D9) dessine en style sud-indien (grille fixe des 12 signes),
// et periodes Vimshottari dasha : mahadashas du cycle de 120 ans avec
// dates, antardashas de la mahadasha en cours a la naissance.
// Seuls les neuf astres du Jyotish sont retenus : Soleil a Saturne,
// Rahu et Ketu. Les noeuds lunaires ne recoivent pas de marque R.
public class VediqueForm : Form
{
    // ordre et durees (ans) des seigneurs Vimshottari
    static readonly string[] SeigneursV = { "Ketu", "V\u00e9nus", "Soleil", "Lune", "Mars",
                                            "Rahu", "Jupiter", "Saturne", "Mercure" };
    static readonly double[] DureesV = { 7, 20, 6, 10, 7, 18, 16, 19, 17 };

    Theme th; Carte c;
    Panel chart1, chart9;

    public VediqueForm(Theme th, Carte c)
    {
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        this.th = th; this.c = c;
        Text = Textes.T("Thème védique (Jyotish)") + " — " + th.Nom;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9F);

        var ecran = Screen.FromControl(this).Bounds;
        int cw = Math.Min(424, (ecran.Height - 150) / 2);

        var l1 = new Label { Text = Textes.T("Rasi (D1) — zodiaque sidéral Lahiri (nord-indien)"),
                             Left = 12, Top = 10, AutoSize = true };
        chart1 = new Panel { Left = 12, Top = 28, Width = cw, Height = cw };
        chart1.Paint += Chart1Paint;

        var l9 = new Label { Text = Textes.T("Navamsa (D9) — sud-indien"),
                             Left = 12, Top = 28 + cw + 8, AutoSize = true };
        chart9 = new Panel { Left = 12, Top = 28 + cw + 28, Width = cw, Height = cw };
        chart9.Paint += Chart9Paint;

        var tx = new TextBox
        {
            Left = 448, Top = 12, Width = 506, Height = 28 + cw + 28 + cw + 12 - 24,
            Multiline = true, ReadOnly = true, WordWrap = false, TabStop = false,
            ScrollBars = ScrollBars.Both,       // horizontal : lignes longues des tableaux
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            Font = new Font("Consolas", 10F),
            Text = FicheTexte()
        };

        ClientSize = new Size(966, 28 + cw + 28 + cw + 12);
        MinimumSize = new Size(980, 500);   // la fiche suit si on agrandit la fenetre

        Controls.Add(l1);
        Controls.Add(chart1);
        Controls.Add(l9);
        Controls.Add(chart9);
        Controls.Add(tx);

        ZoomTexte.Branche(tx);
        // plus de selection bleue automatique a l'ouverture
        Shown += (s, e) => tx.Select(0, 0);
    }

    // ---- conversions sidérales (même méthode que les nakshatras) ----

    double Sid(double lon)
    {
        SwissEph.SetSidMode(SwissEph.SE_SIDM_LAHIRI);
        double ay = SwissEph.AyanamsaUt(c.Tjd);
        return Calcul.Norme360(lon + c.Ayanamsa - ay);
    }

    double AyanamsaLahiri()
    {
        SwissEph.SetSidMode(SwissEph.SE_SIDM_LAHIRI);
        return SwissEph.AyanamsaUt(c.Tjd);
    }

    // navamsa (D9) : 12 divisions de 3 deg 20 par signe ; la formule
    // (longitude / 3deg20) modulo 12 donne le signe D9 depuis le Belier
    int D9(double sidLon) => (int)(sidLon / (10.0 / 3.0)) % 12;

    // D2 Hora : le signe est coupe en deux moitites de 15 deg. Signe
    // impair (masculin) : la premiere moitie appartient a la hora du
    // Soleil (Lion), la seconde a celle de la Lune (Cancer) ; signe pair
    // (feminin) : l'inverse. La hora parle des ressources, de la richesse.
    int D2(double sid)
    {
        int sg = (int)(sid / 30.0) % 12;
        int moitie = (int)(sid % 30.0) < 15 ? 0 : 1;
        bool soleil = (sg % 2 == 0) ? (moitie == 0) : (moitie == 1);
        return soleil ? 4 : 3;   // 4 = Lion (Soleil), 3 = Cancer (Lune)
    }

    // D3 Drekkana : divisions de 10 deg ; le signe lui-meme, puis son
    // 5e signe (+4), puis son 9e (+8) : fratrie, courage, initiatives.
    int D3(double sid) =>
        ((int)(sid / 30.0) % 12 + (int)(sid / 10.0) % 3 * 4) % 12;

    // D10 Dasamsa : divisions de 3 deg ; on part du signe lui-meme s'il
    // est impair, de son 9e signe (+8) s'il est pair : carriere, actions
    // publiques, statut social.
    int D10(double sid)
    {
        int sg = (int)(sid / 30.0) % 12;
        int depart = (sg % 2 == 0) ? sg : (sg + 8) % 12;
        return (depart + (int)(sid / 3.0) % 10) % 12;
    }

    // D4 Chaturthamsa : divisions de 7 deg 30 ; le signe lui-meme, puis
    // son 4e (+3), 7e (+6) et 10e (+9) : fortune, biens, habitations.
    int D4(double sid) =>
        ((int)(sid / 30.0) % 12 + (int)(sid / 7.5) % 4 * 3) % 12;

    // D7 Saptamsa : divisions de 30/7 deg ; on part du signe lui-meme
    // s'il est impair, de son 7e (+6) s'il est pair : enfants, creation.
    int D7(double sid) =>
        ((int)(sid / 30.0) % 12 + ((int)(sid / 30.0) % 2 == 0 ? 0 : 6)
         + (int)(sid / (30.0 / 7.0)) % 7) % 12;

    // D12 Dwadasamsa : divisions de 2 deg 30, comptees depuis le signe
    // lui-meme : parents, lignee, heritage ancestral.
    int D12(double sid) =>
        ((int)(sid / 30.0) % 12 + (int)(sid / 2.5) % 12) % 12;

    static string Frac(double v)
    {
        int d = (int)v, m = (int)Math.Round((v - d) * 60);
        if (m == 60) { d++; m = 0; }
        return d + "\u00b0" + m.ToString("00") + "'";
    }

    static (int an, int mois, int jour, int hh, int mm) DateDe(double tjd)
    {
        double z = Math.Floor(tjd + 0.5), f = tjd + 0.5 - z;
        double a = z;
        if (z >= 2299161) { double al = Math.Floor((z - 1867216.25) / 36524.25); a = z + 1 + al - Math.Floor(al / 4); }
        double b = a + 1524, cc = Math.Floor((b - 122.1) / 365.25), dd = Math.Floor(365.25 * cc), ee = Math.Floor((b - dd) / 30.6001);
        double jour = b - dd - Math.Floor(30.6001 * ee) + f;
        int j = (int)jour; double h = (jour - j) * 24.0;
        int mois = ee < 14 ? (int)ee - 1 : (int)ee - 13;
        int an = mois > 2 ? (int)cc - 4716 : (int)cc - 4715;
        int hh = (int)h, mm = (int)((h - hh) * 60);
        return (an, mois, j, hh, mm);
    }

    static string DateFr(double tjd)
    {
        var (an, mois, j, hh, mm) = DateDe(tjd);
        return j.ToString("00") + "/" + mois.ToString("00") + "/" + an;
    }

    // ---- liste des neuf astres : nom, glyphe, longitude sidérale, retro ----

    List<(string nom, string glyphe, double sid, bool retro)> Corps()
    {
        var l = new List<(string, string, double, bool)>();
        for (int i = 0; i <= 6; i++)   // Soleil..Saturne : sept grahas
            l.Add((Calcul.NomsPlanetes[i], Calcul.GlyphesPlanetes[i],
                   Sid(c.Lon[i]), c.Retro[i]));
        foreach (var ex in c.Extra)
            if (ex.Genre == 0 && ex.Nom.Contains("nord"))
            {
                double rahu = Sid(ex.Lon);
                l.Add(("Rahu", "\u260a", rahu, ex.RetroAffiche));
                l.Add(("Ketu", "\u260b", Calcul.Norme360(rahu + 180.0), ex.RetroAffiche));
            }
        return l;
    }

    // ---- fiche texte : grahas + dashas ----

    string FicheTexte()
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine(Textes.T("THEME VEDIQUE (JYOTISH)") + " — " + th.Nom);
        sb.AppendLine(string.Format(Textes.T("Zodiaque sidéral Lahiri (ayanamsa {0}°)"),
            AyanamsaLahiri().ToString("0.####")));
        sb.AppendLine("");
        sb.AppendLine(Textes.T("GRAHAS (planètes) — les maisons (bhava) sont des signes"));
        sb.AppendLine(Textes.T("entiers comptés depuis le signe de l'Ascendant sidéral :"));
        sb.AppendLine("");

        double asc = Sid(c.Asc);
        int signeAsc = (int)(asc / 30.0) % 12;
        foreach (var b in Corps())
        {
            int signe = (int)(b.sid / 30.0) % 12;
            int nak = (int)(b.sid / (40.0 / 3.0)) % 27;
            double dans = b.sid - nak * (40.0 / 3.0);
            int pada = (int)(dans / (10.0 / 3.0)) % 4 + 1;
            int bhava = ((signe - signeAsc) % 12 + 12) % 12 + 1;
            sb.AppendLine("  " + b.glyphe + " " + Textes.T(b.nom).PadRight(11)
                + Textes.T(Calcul.NomsSignes[signe]).PadRight(11) + Frac(b.sid % 30.0).PadRight(9)
                + Calcul.GyoukarSkt[nak].PadRight(13) + "pada " + pada);
            sb.AppendLine("      " + ("D9 : " + Textes.T(Calcul.NomsSignes[D9(b.sid)])).PadRight(21)
                + "bhava " + bhava.ToString("00")
                + (b.retro ? "  R" : ""));
        }
        sb.AppendLine("  Ascendant       " + Textes.T(Calcul.NomsSignes[signeAsc]).PadRight(11)
            + Frac(asc % 30.0));
        sb.AppendLine("");
        // detail complet de la demeure de la Lune (divinite, symbole,
        // interpretation : meme richesse que la fiche tibetaine)
        var lune = Corps().First(x => x.nom == "Lune");
        int nakL = (int)(lune.sid / (40.0 / 3.0)) % 27;
        double dansL = lune.sid - nakL * (40.0 / 3.0);
        sb.AppendLine(Textes.T("NAKSHATRA DE LA LUNE (l'esprit, le mental védique) :"));
        foreach (var l in Nakshatras.DemeureDetail(nakL, dansL))
            sb.AppendLine(Wrap(l));
        sb.AppendLine("");

        // ---- periodes Vimshottari ----
        sb.AppendLine(Textes.T("PERIODES VIMSHOTTARI DASHA (cycle de 120 ans) :"));
        sb.AppendLine("");
        int seignL = nakL % 9;
        double[] durees = DureesV;
        string[] seigneurs = SeigneursV;
        double t0 = c.Tjd - (dansL / (40.0 / 3.0)) * durees[seignL] * 365.25;
        sb.AppendLine(Textes.T("  Mahadashas (la naissance tombe dans la première) :"));
        double t = t0;
        for (int k = 0; k < 9; k++)
        {
            int idx = (seignL + k) % 9;
            double fin = t + durees[idx] * 365.25;
            sb.AppendLine("    " + Textes.T(seigneurs[idx]).PadRight(10)
                + DateFr(t) + "  \u2192  " + DateFr(fin)
                + (k == 0 ? Textes.T("   (naissance)") : ""));
            t = fin;
        }
        sb.AppendLine("");
        // antardashas de la mahadasha en cours a la naissance (la premiere)
        sb.AppendLine(string.Format(Textes.T("  Antardashas de la mahadasha {0} (en cours à la naissance) :"),
            Textes.T(seigneurs[seignL])));
        double ta = t0;
        for (int j = 0; j < 9; j++)
        {
            int idx = (seignL + j) % 9;
            double dur = durees[seignL] * durees[idx] / 120.0 * 365.25;
            double fin = ta + dur;
            bool naissance = c.Tjd >= ta && c.Tjd < fin;
            sb.AppendLine("      " + Textes.T(seigneurs[seignL]) + " / " + Textes.T(seigneurs[idx]).PadRight(10)
                + DateFr(ta) + "  \u2192  " + DateFr(fin)
                + (naissance ? Textes.T("   (naissance)") : ""));
            ta = fin;
        }
        sb.AppendLine("");
        // ---- vargas : D2 Hora, D3 Drekkana, D4, D7, D10, D12 ----
        sb.AppendLine(Textes.T("VARGAS (divisions du signe) — D2 Hora (ressources,"));
        sb.AppendLine(Textes.T("régents Soleil et Lune), D3 Drekkana (fratrie, courage),"));
        sb.AppendLine(Textes.T("D4 Chaturthamsa (fortune, biens, habitations), D7 Saptamsa"));
        sb.AppendLine(Textes.T("(enfants, création), D10 Dasamsa (carrière, actions"));
        sb.AppendLine(Textes.T("publiques), D12 Dwadasamsa (parents, lignée) :"));
        sb.AppendLine("");
        foreach (var b in Corps())
        {
            int d2 = D2(b.sid);
            sb.AppendLine("  " + b.glyphe + " " + Textes.T(b.nom).PadRight(14)
                + ("D2 : " + Textes.T(Calcul.NomsSignes[d2]) + " (" + (d2 == 4 ? Textes.T(Calcul.NomsPlanetes[0]) : Textes.T(Calcul.NomsPlanetes[1])) + ")").PadRight(20)
                + ("D3 : " + Textes.T(Calcul.NomsSignes[D3(b.sid)])).PadRight(15)
                + "D4 : " + Textes.T(Calcul.NomsSignes[D4(b.sid)]));
            sb.AppendLine("      " + ("D7 : " + Textes.T(Calcul.NomsSignes[D7(b.sid)])).PadRight(15)
                + ("D10 : " + Textes.T(Calcul.NomsSignes[D10(b.sid)])).PadRight(16)
                + "D12 : " + Textes.T(Calcul.NomsSignes[D12(b.sid)]));
        }
        int d2a = D2(asc);
        sb.AppendLine("  Ascendant".PadRight(18)
            + ("D2 : " + Textes.T(Calcul.NomsSignes[d2a]) + " (" + (d2a == 4 ? Textes.T(Calcul.NomsPlanetes[0]) : Textes.T(Calcul.NomsPlanetes[1])) + ")").PadRight(20)
            + ("D3 : " + Textes.T(Calcul.NomsSignes[D3(asc)])).PadRight(15)
            + "D4 : " + Textes.T(Calcul.NomsSignes[D4(asc)]));
        sb.AppendLine(new string(' ', 18)
            + ("D7 : " + Textes.T(Calcul.NomsSignes[D7(asc)])).PadRight(15)
            + ("D10 : " + Textes.T(Calcul.NomsSignes[D10(asc)])).PadRight(16)
            + "D12 : " + Textes.T(Calcul.NomsSignes[D12(asc)]));
        sb.AppendLine("");
        // table des 27 demeures comme dans la fiche tibetaine : seigneur
        // Vimshottari, divinite presidante et symbole de chacune ; celles
        // du theme sont marquees d'une etoile
        var occupees = new bool[27];
        foreach (var b in Corps())
            occupees[(int)(b.sid / (40.0 / 3.0)) % 27] = true;
        foreach (var l in Nakshatras.Table27(occupees))
            sb.AppendLine(l);
        sb.AppendLine("");
        return sb.ToString();
    }

    // largeur utile de la fiche en caracteres Consolas 10 (489 px / 7,33 px)
    const int LargFiche = 66;

    // retour a la ligne d'une chaine trop longue, aux mots entiers, avec
    // retrait de 4 espaces sur les lignes de suite
    static string Wrap(string ligne)
    {
        if (ligne.Length <= LargFiche) return ligne;
        var res = new List<string>();
        var mots = ligne.Split(' ').Where(m => m != "").ToArray();
        string cur = "";
        foreach (var m in mots)
        {
            if (cur.Length == 0) cur = m;
            else if (cur.Length + 1 + m.Length <= LargFiche) cur += " " + m;
            else { res.Add(cur); cur = "    " + m; }
        }
        if (cur.Length > 0) res.Add(cur);
        return string.Join("\r\n", res);
    }

    // ---- rasi (D1) dessine, style nord-indien (losange) ----

    // ancrages (fractions de la case) de chaque maison nord-indienne :
    // etiquette du signe puis colonne des corps ; maison 1 en haut au
    // centre, puis 2 a 12 dans le sens antihoraire
    static readonly double[][] Maisons =
    {
        new double[] { 0.50, 0.10, 0.50, 0.26 },   // 1  haut centre
        new double[] { 0.25, 0.08, 0.25, 0.20 },   // 2  haut gauche (haut)
        new double[] { 0.10, 0.27, 0.09, 0.40 },   // 3  haut gauche (gauche)
        new double[] { 0.25, 0.47, 0.25, 0.58 },   // 4  centre gauche
        new double[] { 0.10, 0.71, 0.09, 0.80 },   // 5  bas gauche (gauche)
        new double[] { 0.25, 0.91, 0.25, 0.79 },   // 6  bas gauche (bas)
        new double[] { 0.50, 0.91, 0.50, 0.76 },   // 7  bas centre
        new double[] { 0.75, 0.91, 0.75, 0.79 },   // 8  bas droite (bas)
        new double[] { 0.91, 0.71, 0.92, 0.80 },   // 9  bas droite (droite)
        new double[] { 0.75, 0.47, 0.75, 0.58 },   // 10 centre droit
        new double[] { 0.91, 0.27, 0.92, 0.40 },   // 11 haut droite (droite)
        new double[] { 0.75, 0.08, 0.75, 0.20 }    // 12 haut droite (haut)
    };

    // couleur d'un signe par element (feu, terre, air, eau),
    // meme convention que la roue du theme occidental (ChartForm)
    static Color CouleurElement(int sg)
    {
        switch (sg % 4)
        {
            case 0: return Color.FromArgb(200, 0, 0);        // feu
            case 1: return Color.FromArgb(0, 130, 0);        // terre
            case 2: return Color.FromArgb(190, 150, 0);      // air
            default: return Color.FromArgb(0, 60, 200);      // eau
        }
    }

    // polygones (fractions x, y) des 12 maisons nord-indiennes, dans le
    // meme ordre que Maisons : quads centraux en haut/gauche/bas/droite
    // pour 1, 4, 7, 10, triangles aux coins pour les autres
    static readonly double[][] MaisonsPoly =
    {
        new double[] { .5, 0, .75, .25, .5, .5, .25, .25 },      // 1
        new double[] { .5, 0, .25, .25, 0, 0 },                  // 2
        new double[] { 0, 0, .25, .25, 0, .5 },                  // 3
        new double[] { 0, .5, .25, .25, .5, .5, .25, .75 },      // 4
        new double[] { 0, .5, .25, .75, 0, 1 },                  // 5
        new double[] { 0, 1, .25, .75, .5, 1 },                  // 6
        new double[] { .5, 1, .75, .75, .5, .5, .25, .75 },      // 7
        new double[] { .5, 1, .75, .75, 1, 1 },                  // 8
        new double[] { 1, 1, .75, .75, 1, .5 },                  // 9
        new double[] { 1, .5, .75, .75, .5, .5, .75, .25 },      // 10
        new double[] { 1, .5, .75, .25, 1, 0 },                  // 11
        new double[] { 1, 0, .75, .25, .5, 0 }                   // 12
    };

    void Chart1Paint(object sender, PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        int w = chart1.ClientSize.Width, h = chart1.ClientSize.Height;

        // fond de chaque maison dans la teinte pale de l'element du signe
        int sAsc = (int)(Sid(c.Asc) / 30.0) % 12;
        for (int maison = 1; maison <= 12; maison++)
        {
            int signe = (sAsc + maison - 1) % 12;
            var vx = MaisonsPoly[maison - 1];
            var pts = new PointF[vx.Length / 2];
            for (int v = 0; v < pts.Length; v++)
                pts[v] = new PointF((float)(vx[2 * v] * w), (float)(vx[2 * v + 1] * h));
            using var bFond = new SolidBrush(Color.FromArgb(55, CouleurElement(signe)));
            g.FillPolygon(bFond, pts);
        }

        // cadre, diagonales et losange central (lignes fixes du style
        // nord-indien : les 12 maisons y ont toujours la meme place)
        using var pen = new Pen(Color.Black);
        g.DrawRectangle(pen, 0, 0, w - 1, h - 1);
        g.DrawLine(pen, 0, 0, w - 1, h - 1);
        g.DrawLine(pen, w - 1, 0, 0, h - 1);
        g.DrawLine(pen, w / 2, 0, 0, h / 2);
        g.DrawLine(pen, w / 2, 0, w - 1, h / 2);
        g.DrawLine(pen, 0, h / 2, w / 2, h - 1);
        g.DrawLine(pen, w - 1, h / 2, w / 2, h - 1);

        double asc = Sid(c.Asc);
        int signeAsc = (int)(asc / 30.0) % 12;
        var parSigne = new List<string>[12];
        for (int sgn = 0; sgn < 12; sgn++) parSigne[sgn] = new List<string>();
        foreach (var b in Corps())
            parSigne[(int)(b.sid / 30.0) % 12].Add(b.glyphe + (b.retro ? " R" : ""));

        using var fSigne = new Font("Segoe UI", 8F, FontStyle.Bold, GraphicsUnit.Point);
        using var fCorps = new Font("Segoe UI Symbol", 11F, FontStyle.Bold, GraphicsUnit.Point);
        using var bNoir = new SolidBrush(Color.Black);
        using var bRouge = new SolidBrush(Color.FromArgb(160, 55, 30));

        // la maison 1 contient le signe de l'Ascendant sidéral, puis les
        // maisons suivent : chaque maison affiche son signe et les grahas
        for (int maison = 1; maison <= 12; maison++)
        {
            int signe = (signeAsc + maison - 1) % 12;
            var a = Maisons[maison - 1];
            float xl = (float)(a[0] * w), yl = (float)(a[1] * h);
            float xc = (float)(a[2] * w), yc = (float)(a[3] * h);
            string nom = Textes.T(Calcul.NomsSignes[signe]).Substring(0, 3);
            var sz = g.MeasureString(nom, fSigne);
            // etiquette du signe dans la couleur de son element
            using var bSigne = new SolidBrush(CouleurElement(signe));
            g.DrawString(nom, fSigne, bSigne, xl - sz.Width / 2, yl);
            if (maison == 1)
                g.DrawString("ASC", fSigne, bRouge, xl - sz.Width / 2, yl + sz.Height);
            float dy = 0;
            foreach (var gl in parSigne[signe])
            {
                var sz2 = g.MeasureString(gl, fCorps);
                g.DrawString(gl, fCorps, bNoir, xc - sz2.Width / 2, yc + dy);
                dy += sz2.Height - 2;
            }
        }
    }

    // ---- navamsa D9 dessine, style sud-indien (grille fixe) ----

    // position fixe de chaque signe dans la grille 4x4 (-1 = centre vide)
    static readonly int[,] Cellules =
    {
        { 11,  0,  1,  2 },
        { 10, -1, -1,  3 },
        {  9, -1, -1,  4 },
        {  8,  7,  6,  5 }
    };

    void Chart9Paint(object sender, PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        int cw = chart9.ClientSize.Width / 4, ch = chart9.ClientSize.Height / 4;
        using var pen = new Pen(Color.Gray);
        for (int i = 0; i <= 4; i++)
        {
            g.DrawLine(pen, i * cw, 0, i * cw, 4 * ch);
            g.DrawLine(pen, 0, i * ch, 4 * cw, i * ch);
        }

        // D9 de chaque corps (glyphe direct) ; ascendant sidéral
        var parSigne = new List<string>[12];
        for (int s = 0; s < 12; s++) parSigne[s] = new List<string>();
        foreach (var b in Corps()) parSigne[D9(b.sid)].Add(b.glyphe);
        int asc9 = D9(Sid(c.Asc));

        using var fSigne = new Font("Segoe UI Symbol", 9F, FontStyle.Regular, GraphicsUnit.Point);
        using var fCorps = new Font("Segoe UI Symbol", 12F, FontStyle.Bold, GraphicsUnit.Point);
        using var bNoir = new SolidBrush(Color.Black);
        using var bRouge = new SolidBrush(Color.FromArgb(160, 55, 30));

        for (int r = 0; r < 4; r++)
            for (int k = 0; k < 4; k++)
            {
                int signe = Cellules[r, k];
                if (signe < 0) continue;
                int x = k * cw, y = r * ch;
                using var bFond = new SolidBrush(Color.FromArgb(55, CouleurElement(signe)));
                g.FillRectangle(bFond, x + 1, y + 1, cw - 2, ch - 2);
                // glyphe du signe (rappel de la grille fixe)
                using var bSg = new SolidBrush(CouleurElement(signe));
                g.DrawString(Calcul.GlyphesSignes[signe].ToString(), fSigne, bSg, x + 5, y + 3);
                if (signe == asc9)
                    g.DrawString("ASC", fSigne, bRouge, x + cw - 34, y + 3);
                // corps du signe D9, en colonnes de 2
                var lst = parSigne[signe];
                for (int n = 0; n < lst.Count; n++)
                {
                    int col = n / 2, lig = n % 2;
                    g.DrawString(lst[n], fCorps, bNoir, x + 8 + col * 46, y + 22 + lig * 42);
                }
            }
    }
}
