namespace AstUniv;

// Theme mondial : pour une annee donnee, chemin annuel des planetes
// lentes trace sur la roue zodiacale. Le zodiaque est dessine comme
// celui du theme natal (ombres, glyphes) mais SANS couleurs de fond,
// pour bien lire la trajectoire des transits ; il tourne pour
// placer 0 degre Belier a gauche (pas de maisons, pas d'angles).
// Les cercles vont de la planete la plus rapide a la plus lente :
// Mars (puis Lilith si activee) au plus pres du zodiaque, ensuite
// Jupiter, Saturne, Uranus, Neptune et Pluton a l'exterieur.
// Depart : 1er janvier (petit cercle gris) ; arrivee : 31 decembre
// (glyphe). Les periodes retrogrades sont dessinees comme des boucles
// detachees de la trajectoire (la piste s'interrompt, une boucle
// s'ecarte vers l'exterieur puis revient). Lilith, toujours
// retrograde, garde une piste continue signalee par le symbole R.
// MondialView est le controle de trace ; MondialForm la fenetre
// (ouverte depuis le menu de la fenetre principale ou le menu Voir).
public class MondialView : Panel
{
    readonly int annee;

    class Piste
    {
        public string Nom, Glyphe;
        public bool ToujoursRetro;                       // Lilith
        public List<double> Lons = new List<double>();
        public List<bool> Rets = new List<bool>();
    }
    readonly List<Piste> pistes = new List<Piste>();
    int allPiste = -1;   // piste allumee au clic (projection zodiaque)
    Form popupAspects;   // popup des aspects exacts de la piste allumee

    static readonly Color[] CoulPistes =
    {
        Color.FromArgb(180, 0, 0),     // Mars
        Color.FromArgb(150, 0, 150),   // Lilith
        Color.FromArgb(200, 110, 0),   // Jupiter
        Color.FromArgb(110, 80, 40),   // Saturne
        Color.FromArgb(0, 140, 140),   // Uranus
        Color.FromArgb(30, 60, 200),   // Neptune
        Color.FromArgb(90, 30, 110),   // Pluton
    };

    public MondialView(int annee)
    {
        this.annee = annee;
        Dock = DockStyle.Fill;
        DoubleBuffered = true;
        MouseClick += Mondial_MouseClick;
        Calcule();
    }

    void Calcule()
    {
        // du plus rapide au plus lent : Mars en premier, puis Lilith si
        // elle est activee, puis Jupiter, Saturne, Uranus, Neptune et
        // Pluton.
        var defs = new List<(int idx, string nom, string glyphe)>();
        defs.Add((4, Textes.T(Calcul.NomsPlanetes[4]), Calcul.GlyphesPlanetes[4]));
        if (Prefs.Lilith > 0)
            defs.Add((Prefs.Lilith == 1 ? SwissEph.SE_MEAN_APOG : SwissEph.SE_OSCU_APOG,
                      Textes.T(Prefs.Lilith == 1 ? "Lilith moyenne" : "Lilith vraie"), "\u26b8"));
        for (int i = 5; i <= 9; i++)
            defs.Add((i, Textes.T(Calcul.NomsPlanetes[i]), Calcul.GlyphesPlanetes[i]));

        double t0 = SwissEph.Julday(annee, 1, 1, 0.0);
        double t1 = SwissEph.Julday(annee + 1, 1, 1, 0.0);
        bool sid = Prefs.Zodiaque > 0;
        if (sid)
            SwissEph.SetSidMode(Prefs.Zodiaque == 2 ? SwissEph.SE_SIDM_FAGAN_BRADLEY
                                                    : SwissEph.SE_SIDM_LAHIRI);
        double ay = sid ? SwissEph.AyanamsaUt(t0) : 0.0;

        foreach (var d in defs)
        {
            var p = new Piste
            {
                Nom = d.nom,
                Glyphe = d.glyphe,
                ToujoursRetro = d.idx == SwissEph.SE_MEAN_APOG || d.idx == SwissEph.SE_OSCU_APOG
            };
            var xx = new double[6];
            var serr = new System.Text.StringBuilder(256);
            for (double t = t0; t < t1; t += 1.0)
            {
                int ret = SwissEph.CalcUt(t, d.idx, SwissEph.SEFLG_SWIEPH | SwissEph.SEFLG_SPEED, xx, serr);
                if (ret < 0)
                    ret = SwissEph.CalcUt(t, d.idx, SwissEph.SEFLG_MOSEPH | SwissEph.SEFLG_SPEED, xx, serr);
                if (ret < 0) { p.Lons.Add(double.NaN); p.Rets.Add(false); }
                else { p.Lons.Add(Calcul.Norme360(xx[0] - ay)); p.Rets.Add(xx[3] < 0); }
            }
            pistes.Add(p);
        }
    }

    // longitude -> point (0 degre a gauche, sens antihoraire)
    static PointF PtF(double cx, double cy, double r, double lon)
    {
        double a = lon * Math.PI / 180.0;
        return new PointF((float)(cx - r * Math.Cos(a)), (float)(cy + r * Math.Sin(a)));
    }

    // tangente unitaire au point de longitude lon, rayon r, dans le sens
    // des longitudes croissantes (sens direct)
    static PointF Tangente(double lon)
    {
        double a = lon * Math.PI / 180.0;
        return new PointF((float)Math.Sin(a), (float)Math.Cos(a));
    }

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

    // couleur des aspects majeurs (meme code que ChartForm.CouleurAspect)
    static Color CoulAspect(int t)
    {
        switch (t)
        {
            case 0: return Color.Gold;                       // conjonction
            case 1: case 3: return Color.FromArgb(30, 90, 200);  // sextile/trigone
            case 2: return Color.FromArgb(200, 30, 30);      // carre
            default: return Color.FromArgb(200, 30, 30);     // opposition
        }
    }

    // ecart angulaire minimum entre deux longitudes (0..180)
    static double Ecart(double a, double b)
    {
        double d = Math.Abs(Calcul.Norme360(a) - Calcul.Norme360(b));
        return d > 180 ? 360 - d : d;
    }

    // aspects majeurs exacts de la piste allumee avec chaque autre corps :
    // un jour ou l'ecart angulaire traverse exactement 0/60/90/120/180
    // degres, on trace la corde entre les longitudes des deux corps ce
    // jour-la (petit cercle dore pour la conjonction)
    void DessineAspects(Graphics g, double cx, double cy, double rAsp)
    {
        double[] angles = { 0, 60, 90, 120, 180 };
        var deja = new HashSet<(int q, int t)>();   // un seul trace par
                                                    // couple et par aspect
        var P = pistes[allPiste];
        for (int q = 0; q < pistes.Count; q++)
        {
            if (q == allPiste) continue;
            var Q = pistes[q];
            int n = Math.Min(P.Lons.Count, Q.Lons.Count);
            for (int k = 1; k < n; k++)
            {
                double a = P.Lons[k - 1], b = Q.Lons[k - 1];
                double a2 = P.Lons[k], b2 = Q.Lons[k];
                if (double.IsNaN(a) || double.IsNaN(b) ||
                    double.IsNaN(a2) || double.IsNaN(b2)) continue;
                double d1 = Ecart(a, b), d2 = Ecart(a2, b2);
                for (int t = 0; t < angles.Length; t++)
                {
                    double s1 = d1 - angles[t], s2 = d2 - angles[t];
                    if (s1 == 0 || (s1 < 0) != (s2 < 0))
                    {
                        if (!deja.Add((q, t))) break;   // deja trace
                        int kx = Math.Abs(s1) <= Math.Abs(s2) ? k - 1 : k;
                        var p1 = PtF(cx, cy, rAsp, P.Lons[kx]);
                        var p2 = PtF(cx, cy, rAsp, Q.Lons[kx]);
                        using (var pen = new Pen(CoulAspect(t), t == 0 ? 2F : 1.6F))
                        {
                            if (t == 0)
                                g.DrawEllipse(pen, p1.X - 4F, p1.Y - 4F, 8F, 8F);
                            else
                                g.DrawLine(pen, p1, p2);
                        }
                        break;
                    }
                }
            }
        }
    }

    static string TxtDeg(double lon)
    {
        lon = Calcul.Norme360(lon);
        int s = Calcul.SigneDe(lon);
        double d = lon - s * 30;
        int dg = (int)d, mn = (int)Math.Round((d - dg) * 60);
        if (mn == 60) { mn = 0; dg++; }
        return string.Format("{0:00}\u00b0{1:00}' {2}", dg, mn, Calcul.GlyphesSignes[s]);
    }

    // premiere longitude valide de la piste (1er janvier)
    static double PremierLon(Piste p)
    {
        foreach (double l in p.Lons) if (!double.IsNaN(l)) return l;
        return double.NaN;
    }

    // derniere longitude valide (31 decembre)
    static double DernierLon(Piste p)
    {
        for (int k = p.Lons.Count - 1; k >= 0; k--)
            if (!double.IsNaN(p.Lons[k])) return p.Lons[k];
        return double.NaN;
    }

    // rayon de la piste p (meme formule que Dessine)
    double RayonPiste(int p, int w, int ht)
    {
        double cx = w / 2.0, cy = ht / 2.0 + 30;
        double i = Math.Max(220, Math.Min(w, ht) / 2.0 - 36);
        double r0 = 0.46 * i + 24;
        double rMax = Math.Min(cx, cy - 30) - 28;
        double dr = pistes.Count > 1 ? (rMax - r0) / (pistes.Count - 1) : 0;
        return pistes.Count > 1 ? r0 + p * dr : (r0 + rMax) / 2;
    }

    // parcours d'une paire de pistes (indices p et q) : pour chaque
    // aspect majeur, ajoute dans trouve le PREMIER croisement de
    // l'annee dont la cle (couple, type) n'est pas encore prise, meme
    // regle que le trace sur la roue. Sans cette regle, Lilith
    // (toujours retrograde et tres lente) oscille autour du seuil et
    // donne des dizaines de passages parasites d'un meme aspect.
    // toutesPaires : mise en forme "X aspect Y" (fenetre par mois),
    // sinon "aspect avec Y" (popup de la piste allumee).
    void ScanPaire(int p, int q, double[] angles, string[] nomsA,
                   HashSet<(int c, int t)> deja, List<(int jour, string txt)> trouve,
                   bool toutesPaires)
    {
        var P = pistes[p];
        var Q = pistes[q];
        int cle = p < q ? p * 100 + q : q * 100 + p;
        int n = Math.Min(P.Lons.Count, Q.Lons.Count);
        for (int k = 1; k < n; k++)
        {
            double a = P.Lons[k - 1], b = Q.Lons[k - 1];
            double a2 = P.Lons[k], b2 = Q.Lons[k];
            if (double.IsNaN(a) || double.IsNaN(b) ||
                double.IsNaN(a2) || double.IsNaN(b2)) continue;
            double d1 = Ecart(a, b), d2 = Ecart(a2, b2);
            for (int t = 0; t < angles.Length; t++)
            {
                double s1 = d1 - angles[t], s2 = d2 - angles[t];
                if (s1 == 0 || (s1 < 0) != (s2 < 0))
                {
                    if (!deja.Add((cle, t))) break;   // deja liste
                    int kx = Math.Abs(s1) <= Math.Abs(s2) ? k - 1 : k;
                    var dt = new DateTime(annee, 1, 1).AddDays(kx);
                    string ligne = toutesPaires
                        ? string.Format("{0:dd/MM/yyyy}  {1} {2} {3}   {4} \u2013 {5}",
                            dt, P.Nom, Textes.T(nomsA[t]), Q.Nom,
                            TxtDeg(P.Lons[kx]), TxtDeg(Q.Lons[kx]))
                        : string.Format(Textes.T("{0:dd/MM/yyyy}  {1} avec {2}   {3} \u2013 {4}"),
                            dt, Textes.T(nomsA[t]).PadRight(11), Q.Nom,
                            TxtDeg(P.Lons[kx]), TxtDeg(Q.Lons[kx]));
                    trouve.Add((kx, ligne));
                    break;
                }
            }
        }
    }

    // liste (texte) des aspects majeurs exacts de la piste p avec tous
    // les autres corps, tries par date (popup de la piste allumee).
    List<string> ListeAspects(int p)
    {
        double[] angles = { 0, 60, 90, 120, 180 };
        string[] nomsA = { "Conjonction", "Sextile", "Carr\u00e9", "Trigone", "Opposition" };
        var deja = new HashSet<(int c, int t)>();
        var trouve = new List<(int jour, string txt)>();
        for (int q = 0; q < pistes.Count; q++)
        {
            if (q == p) continue;
            ScanPaire(p, q, angles, nomsA, deja, trouve, false);
        }
        trouve.Sort((x, y) => x.jour.CompareTo(y.jour));
        var res = new List<string>();
        foreach (var (_, txt) in trouve) res.Add(txt);
        return res;
    }

    // liste des aspects majeurs exacts entre TOUTES les planetes lentes
    // de l'annee, tries par date et groupes sous un en-tete par mois
    // (fenetre « Aspects par mois » ouverte depuis la barre de boutons).
    public List<string> ListeAspectsMois()
    {
        double[] angles = { 0, 60, 90, 120, 180 };
        string[] nomsA = { "Conjonction", "Sextile", "Carr\u00e9", "Trigone", "Opposition" };
        var deja = new HashSet<(int c, int t)>();
        var trouve = new List<(int jour, string txt)>();
        for (int i = 0; i < pistes.Count; i++)
            for (int j = i + 1; j < pistes.Count; j++)
                ScanPaire(i, j, angles, nomsA, deja, trouve, true);
        trouve.Sort((x, y) => x.jour.CompareTo(y.jour));
        string[] mois = { Textes.T("JANVIER"), Textes.T("F\u00c9VRIER"), Textes.T("MARS"), Textes.T("AVRIL"), Textes.T("MAI"), Textes.T("JUIN"),
                          Textes.T("JUILLET"), Textes.T("AO\u00dbT"), Textes.T("SEPTEMBRE"), Textes.T("OCTOBRE"), Textes.T("NOVEMBRE"), Textes.T("D\u00c9CEMBRE") };
        var res = new List<string>();
        int mc = -1;
        foreach (var (jour, txt) in trouve)
        {
            var dt = new DateTime(annee, 1, 1).AddDays(jour);
            if (dt.Month != mc)
            {
                mc = dt.Month;
                if (res.Count > 0) res.Add("");
                res.Add("\u2500\u2500 " + mois[mc - 1] + " " + annee + " \u2500\u2500");
                res.Add("");
            }
            res.Add(txt);
        }
        return res;
    }

    // popup listant les aspects exacts de la piste allumee (dates et
    // positions) ; fermee au re-clic (extinction) ou a l'allumage
    // d'une autre piste
    void MontrePopupAspects()
    {
        FermePopup();
        var lignes = ListeAspects(allPiste);
        var owner = FindForm();
        var f = new Form
        {
            Text = pistes[allPiste].Nom + Textes.T(" \u2014 aspects exacts ") + annee,
            StartPosition = FormStartPosition.Manual,
            Location = new Point(owner != null ? Math.Max(0, owner.Right - 660) : 100,
                                 owner != null ? owner.Top + 70 : 100),
            ShowInTaskbar = false,
            Size = new Size(640, 430),
            Owner = owner
        };
        var tb = new TextBox
        {
            Multiline = true, ReadOnly = true, TabStop = false, Dock = DockStyle.Fill,
            ScrollBars = ScrollBars.Vertical,
            Font = new Font("Consolas", 10F),
            Text = lignes.Count > 0
                ? string.Join(Environment.NewLine, lignes)
                : Textes.T("Aucun aspect majeur exact cette ann\u00e9e.")
        };
        ZoomTexte.Branche(tb);
        f.Controls.Add(tb);
        f.Shown += (s2, e2) => tb.Select(0, 0);
        f.Show(owner);
        popupAspects = f;
    }

    void FermePopup()
    {
        if (popupAspects != null)
        {
            popupAspects.Close();
            popupAspects.Dispose();
            popupAspects = null;
        }
    }

    // clic sur le GLYPHE d'une planete (fin d'annee) : allume la
    // projection de son deplacement sur le zodiaque ; re-clic = eteint.
    // Le clic sur le reste de la piste reste sans effet.
    void Mondial_MouseClick(object sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        int w = ClientSize.Width, ht = ClientSize.Height;
        double cx = w / 2.0, cy = ht / 2.0 + 30;
        double i = Math.Max(220, Math.Min(w, ht) / 2.0 - 36);
        int best = -1; double bd = 1e9;
        for (int p = 0; p < pistes.Count; p++)
        {
            double lonFin = DernierLon(pistes[p]);
            if (double.IsNaN(lonFin)) continue;
            var pg = PtF(cx, cy, RayonPiste(p, w, ht) + 14, lonFin);
            double dd = Math.Sqrt((e.X - pg.X) * (e.X - pg.X) +
                                  (e.Y - pg.Y) * (e.Y - pg.Y));
            if (dd < bd) { bd = dd; best = p; }
        }
        if (bd <= 18)
        {
            allPiste = (allPiste == best) ? -1 : best;
            if (allPiste >= 0) MontrePopupAspects();
            else FermePopup();
        }
        Invalidate();
    }

    // voile de la zone zodiacale parcourue par la planete dans l'annee :
    // degres couverts jour par jour (retrogradations comprises), puis
    // segments continus dessines en voile translucide
    void VoileZodiaque(Graphics g, RectangleF rectExt, Piste pi)
    {
        var couvert = new bool[360];
        for (int k = 1; k < pi.Lons.Count; k++)
        {
            if (double.IsNaN(pi.Lons[k]) || double.IsNaN(pi.Lons[k - 1])) continue;
            double a = pi.Lons[k - 1], b = pi.Lons[k];
            double dd = b - a;
            if (dd > 180) dd -= 360;
            if (dd < -180) dd += 360;
            int n = (int)Math.Ceiling(Math.Abs(dd));
            for (int j = 0; j <= n; j++)
            {
                double x = Calcul.Norme360(a + dd * j / Math.Max(1, n));
                couvert[(int)Math.Floor(x) % 360] = true;
            }
        }
        using (var bV = new SolidBrush(Color.FromArgb(110, Prefs.CouleurAllumage)))
        {
            int k = 0;
            while (k < 360)
            {
                if (!couvert[k]) { k++; continue; }
                int e = k;
                while (e < 360 && couvert[e]) e++;
                float debut = (float)(180 - e);      // longitude k..e degres
                g.FillPie(bV, rectExt, debut, e - k);
                k = e;
            }
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Dessine(e.Graphics, ClientSize.Width, ClientSize.Height);
    }

    void Dessine(Graphics g, int w, int ht)
    {
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
        double cx = w / 2.0, cy = ht / 2.0 + 30;
        double i = Math.Max(220, Math.Min(w, ht) / 2.0 - 36);
        double CInt = 0.30 * i, CExt = 0.46 * i, Cmi = 0.38 * i;

        using (var fSigne = new Font("Segoe UI Symbol", 16F))
        using (var fTxt = new Font("Segoe UI", 10F))
        using (var fGlyphe = new Font("Segoe UI Symbol", 16F, FontStyle.Bold))
        using (var fPetit = new Font("Segoe UI", 9F))
        using (var fLegende = new Font("Segoe UI Symbol", 9.5F))
        using (var fTitre = new Font("Segoe UI", 13F, FontStyle.Bold))
        {
            g.DrawString(Textes.T("Th\u00e8me mondial") + " \u2014 " + annee,
                         fTitre, Brushes.Black, 10, 8);

            // --- anneau du zodiaque, identique au theme natal ---
            var rectExt = new RectangleF((float)(cx - CExt), (float)(cy - CExt),
                                         (float)(2 * CExt), (float)(2 * CExt));
            // anneau du zodiaque : fond blanc SANS couleurs de signes,
            // pour bien lire la trajectoire des transits sur le zodiaque
            // (les glyphes des signes restent colores par element)
            using (var bBlanc = new SolidBrush(Color.White))
                g.FillEllipse(bBlanc, rectExt);
            // piste allumee : projection du deplacement de la planete sur
            // le zodiaque (voile sur les longitudes traversees dans l'annee)
            if (allPiste >= 0 && allPiste < pistes.Count)
                VoileZodiaque(g, rectExt, pistes[allPiste]);
            g.FillEllipse(Brushes.White, (float)(cx - CInt), (float)(cy - CInt),
                          (float)(2 * CInt), (float)(2 * CInt));
            // piste allumee : aspects MAJEURS exacts avec les autres corps,
            // traces a l'interieur du zodiaque, couleurs des aspects majeurs
            if (allPiste >= 0 && allPiste < pistes.Count)
                DessineAspects(g, cx, cy, CInt);
            using (var penNoir = new Pen(Color.Black, 1.2F))
            {
                g.DrawEllipse(penNoir, (float)(cx - CExt), (float)(cy - CExt),
                              (float)(2 * CExt), (float)(2 * CExt));
                g.DrawEllipse(penNoir, (float)(cx - CInt), (float)(cy - CInt),
                              (float)(2 * CInt), (float)(2 * CInt));
                using (var penGris = new Pen(Color.FromArgb(110, 110, 110)))
                {
                    for (int s = 0; s < 12; s++)
                    {
                        g.DrawLine(penNoir, PtF(cx, cy, CInt, s * 30), PtF(cx, cy, CExt, s * 30));
                        for (int d = 5; d < 30; d += 5)
                        {
                            double prof = (d % 10 == 0) ? (CExt - CInt) / 4.0 : (CExt - CInt) / 8.0;
                            g.DrawLine(penGris, PtF(cx, cy, CExt, s * 30 + d),
                                       PtF(cx, cy, CExt - prof, s * 30 + d));
                        }
                    }
                }
            }
            // glyphes des signes : ombre noire puis couleur d'element
            for (int s = 0; s < 12; s++)
            {
                var pt = PtF(cx, cy, Cmi, s * 30.0 + 15.0);
                SizeF ts = g.MeasureString(Calcul.GlyphesSignes[s], fSigne);
                float x = pt.X - ts.Width / 2, y = pt.Y - ts.Height / 2;
                g.DrawString(Calcul.GlyphesSignes[s], fSigne, Brushes.Black, x + 1.5F, y + 1.5F);
                g.DrawString(Calcul.GlyphesSignes[s], fSigne,
                             new SolidBrush(CouleurElement(s)), x, y);
            }

            // --- pistes : du plus pres du zodiaque (Mars, puis Lilith)
            //     vers l'exterieur (Pluton), bien espacees ---
            if (pistes.Count == 0) return;
            double r0 = CExt + 24;
            double rMax = Math.Min(cx, cy - 30) - 28;
            double dr = pistes.Count > 1 ? (rMax - r0) / (pistes.Count - 1) : 0;
            // hauteur d'une boucle : la moitie de l'espace entre pistes
            double H = Math.Min(18, dr * 0.45);
            for (int p = 0; p < pistes.Count; p++)
            {
                var pi = pistes[p];
                var coul = CoulPistes[p % CoulPistes.Length];
                double r = pistes.Count > 1 ? r0 + p * dr : (r0 + rMax) / 2;

                // trace jour par jour : uniquement les segments directs.
                // (Lilith, toujours retrograde, garde une piste continue.)
                var coulPen = new Pen(Color.FromArgb(150, coul), 2F);
                try
                {
                    double? dernier = null;
                    PointF prec = PointF.Empty;
                    for (int k = 0; k < pi.Lons.Count; k++)
                    {
                        double lon = pi.Lons[k];
                        bool bloque = double.IsNaN(lon) || (pi.Rets[k] && !pi.ToujoursRetro);
                        if (bloque) { dernier = null; continue; }
                        var pt = PtF(cx, cy, r, lon);
                        // coupure au passage de 0 degre Belier
                        if (dernier.HasValue && Math.Abs(lon - dernier.Value) > 180.0)
                            dernier = null;
                        if (dernier.HasValue)
                            g.DrawLine(coulPen, prec, pt);
                        prec = pt;
                        dernier = lon;
                    }
                }
                finally { coulPen.Dispose(); }

                // periodes retrogrades : une boucle par episode, detachee
                // de la trajectoire (courbe de Bezier qui s'ecarte vers
                // l'exterieur, fait le tour et revient sur la piste)
                if (!pi.ToujoursRetro)
                {
                    int deb = -1;
                    for (int k = 0; k <= pi.Lons.Count; k++)
                    {
                        bool retro = k < pi.Lons.Count && !double.IsNaN(pi.Lons[k]) && pi.Rets[k];
                        if (retro && deb < 0) deb = k;
                        if (!retro && deb >= 0)
                        {
                            double A = pi.Lons[deb], B = pi.Lons[k - 1];
                            double somme = 0, plusLoin = 0;
                            for (int j = deb + 1; j < k; j++)
                            {
                                double dd = pi.Lons[j] - pi.Lons[j - 1];
                                if (dd > 180) dd -= 360;
                                if (dd < -180) dd += 360;
                                somme += dd;
                                if (Math.Abs(somme) > Math.Abs(plusLoin)) plusLoin = somme;
                            }
                            double mid = Calcul.Norme360(A + plusLoin / 2);
                            double span = Math.Abs(A - B);
                            if (span > 180) span = 360 - span;
                            if (span > 0.5)
                            {
                                // points d'appui : A et B sur la piste,
                                // centre de boucle decale vers l'exterieur
                                var pA = PtF(cx, cy, r, A);
                                var pB = PtF(cx, cy, r, B);
                                var pC = PtF(cx, cy, r + H, mid);
                                var tF = Tangente(mid);
                                double arc = span / 360.0 * 2 * Math.PI * r;
                                float f = (float)Math.Min(60, arc * 0.45);
                                var p1 = new PointF(pC.X + tF.X * f, pC.Y + tF.Y * f);
                                var p2 = new PointF(pC.X - tF.X * f, pC.Y - tF.Y * f);
                                using (var penR = new Pen(Color.FromArgb(200, coul), 1.8F))
                                    g.DrawBezier(penR, pA, p1, p2, pB);
                            }
                            deb = -1;
                        }
                    }
                }

                // depart : petit cercle gris au 1er janvier
                double lonDep = PremierLon(pi);
                double lonFin = DernierLon(pi);
                if (!double.IsNaN(lonDep))
                {
                    var pd = PtF(cx, cy, r, lonDep);
                    using (var penG = new Pen(Color.Gray, 2F))
                        g.DrawEllipse(penG, pd.X - 5F, pd.Y - 5F, 10, 10);
                }
                // arrivee : glyphe au 31 decembre (R pour Lilith),
                // decale vers l'exterieur pour ne pas masquer le trace
                if (!double.IsNaN(lonFin))
                {
                    var pf = PtF(cx, cy, r + 14, lonFin);
                    string gFin = pi.Glyphe + (pi.ToujoursRetro ? "\u211e" : "");
                    SizeF tg = g.MeasureString(gFin, fGlyphe);
                    using (var bB = new SolidBrush(Color.White))
                        g.FillEllipse(bB, pf.X - tg.Width / 2 - 2, pf.Y - tg.Height / 2 - 2,
                                      tg.Width + 4, tg.Height + 4);
                    g.DrawString(gFin, fGlyphe, new SolidBrush(coul),
                                 pf.X - tg.Width / 2, pf.Y - tg.Height / 2);
                }
            }

            // --- legende en haut a droite ---
            double boxW = 270, boxH = pistes.Count * 22 + 14;
            var rect = new RectangleF((float)(w - boxW - 14), 40, (float)boxW, (float)boxH);
            g.FillRectangle(Brushes.White, rect);
            g.DrawRectangle(Pens.Gray, rect.X, rect.Y, rect.Width, rect.Height);
            for (int p = 0; p < pistes.Count; p++)
            {
                var pi = pistes[p];
                var coul = CoulPistes[p % CoulPistes.Length];
                float y = rect.Y + 8 + p * 22;
                g.DrawString(pi.Glyphe + (pi.ToujoursRetro ? "\u211e" : ""),
                             fGlyphe, new SolidBrush(coul), rect.X + 8, y);
                double lonDep = PremierLon(pi), lonFin = DernierLon(pi);
                string txt = "";
                if (!double.IsNaN(lonDep) && !double.IsNaN(lonFin))
                    txt = TxtDeg(lonDep) + " \u2192 " + TxtDeg(lonFin);
                g.DrawString(txt, fLegende, Brushes.Black, rect.X + 46, y + 1);
            }
        }
    }
}

// fenetre du theme mondial (menu de la fenetre principale ou menu Voir
// d'un theme) : meme presentation qu'une fenetre de theme natal
public class MondialForm : Form
{
    public MondialForm(int annee)
    {
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Text = Textes.T("Th\u00e8me mondial") + " \u2014 " + annee;
        ClientSize = new Size(980, 840);
        StartPosition = FormStartPosition.CenterParent;
        var vue = new MondialView(annee);
        var bar = new Panel { Dock = DockStyle.Top, Height = 36 };
        var bAsp = new Button { Text = Textes.T("Aspects par mois..."), Left = 8, Top = 5, Width = 140 };
        bAsp.Click += (s, e) =>
            new DirectionsForm(Textes.T("Aspects des plan\u00e8tes lentes") + " \u2014 " + annee,
                               vue.ListeAspectsMois(), true).Show(this);
        bar.Controls.Add(bAsp);
        Controls.Add(vue);
        Controls.Add(bar);
    }
}
