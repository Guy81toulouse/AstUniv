namespace AstUniv;

// Harmoniques occidentales (John Addey) : la longitude de chaque corps
// est multipliee par n (modulo 360) ; deux corps qui ne se voient pas
// dans le theme de base peuvent se retrouver en aspect dans l'harmonique
// Dn, revelant une resonance cachee. La fenetre propose un choix de n
// (2 a 36) et dessine la roue harmonique (0 degre Belier a gauche,
// zodiaque colore, sans maisons ni angles) avec les aspects majeurs
// entre corps : conjonction en jaune/dore, sextile et trigone en bleu
// harmonique, carre et opposition en rouge dissonant (meme code
// couleurs que le tableau des aspects). Une fiche texte copiable donne
// les positions harmoniques et la liste des aspects.

// sous-classe pour activer le double tampon (propriete protegee)
public class RoueHarmonique : Panel
{
    public RoueHarmonique() { DoubleBuffered = true; }
}

public class HarmoniqueForm : Form
{
    readonly Carte c;
    readonly Theme th;
    readonly NumericUpDown edN;
    readonly RoueHarmonique roue;
    readonly TextBox fiche;

    class Corps
    {
        public string Nom, Glyphe;
        public double Lon;          // longitude harmonique (0..360)
    }

    struct Asp
    {
        public int A, B;            // indices dans la liste des corps
        public int Type;            // 0 conj, 1 sext, 2 carre, 3 trigone, 4 opp
        public double Orb;
    }

    static readonly double[] AngAsp = { 0, 60, 90, 120, 180 };
    static readonly double[] OrbAsp = { 8, 5, 7, 7, 8 };
    static readonly Color[] CoulAsp =
    {
        Color.FromArgb(210, 160, 0),   // conjonction (jaune/dore)
        Color.FromArgb(0, 110, 200),   // sextile (bleu harmonique)
        Color.FromArgb(200, 30, 30),   // carre (rouge dissonant)
        Color.FromArgb(0, 110, 200),   // trigone (bleu harmonique)
        Color.FromArgb(200, 30, 30)    // opposition (rouge dissonant)
    };
    static readonly string[] NomAsp =
        { "conjonction", "sextile", "carr\u00e9", "trigone", "opposition" };

    public HarmoniqueForm(Carte c, Theme th)
    {
        this.c = c; this.th = th;
        Text = Textes.T("Harmoniques") + " \u2014 " + th.Nom;
        Font = new Font("Segoe UI", 9F);
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(1150, 800);
        KeyPreview = true;
        KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };

        var haut = new Panel { Dock = DockStyle.Top, Height = 36 };
        haut.Controls.Add(new Label { Text = Textes.T("Harmonique D"), AutoSize = true, Location = new Point(12, 9) });
        edN = new NumericUpDown { Minimum = 2, Maximum = 36, Value = 4, Location = new Point(100, 5), Width = 62 };
        edN.ValueChanged += (s, e) => { roue.Invalidate(); RemplitFiche(); };
        haut.Controls.Add(edN);
        haut.Controls.Add(new Label
        {
            Text = Textes.T("(longitude \u00d7 n, modulo 360) \u2014 aspects : jaune = conjonction, bleu = harmonique, rouge = dissonant"),
            AutoSize = true, Location = new Point(172, 9)
        });

        fiche = new TextBox
        {
            Multiline = true, ReadOnly = true, TabStop = false, Dock = DockStyle.Fill,
            ScrollBars = ScrollBars.Vertical, WordWrap = false,
            Font = new Font("Consolas", 11F), BackColor = Color.White
        };
        ZoomTexte.Branche(fiche);
        var lateral = new Panel { Dock = DockStyle.Right, Width = 400 };
        lateral.Controls.Add(fiche);

        roue = new RoueHarmonique { Dock = DockStyle.Fill };
        roue.Paint += Roue_Paint;
        roue.Resize += (s, e) => roue.Invalidate();

        Controls.Add(roue);
        Controls.Add(lateral);
        Controls.Add(haut);

        RemplitFiche();
    }

    // ---- corps harmoniques : 10 planetes + noeud nord + Lilith selon prefs ----

    List<Corps> CorpsH()
    {
        var l = new List<Corps>();
        for (int i = 0; i <= 9; i++)
            l.Add(new Corps
            {
                Nom = Calcul.NomsPlanetes[i],
                Glyphe = Calcul.GlyphesPlanetes[i],
                Lon = Calcul.Norme360(c.Lon[i] * (double)edN.Value)
            });
        foreach (var ex in c.Extra)
        {
            if (ex.Genre == 0 && ex.Nom.Contains("nord"))
                l.Add(new Corps { Nom = ex.Nom, Glyphe = "\u260a",
                                  Lon = Calcul.Norme360(ex.Lon * (double)edN.Value) });
            if (ex.Genre == 1 && Prefs.Lilith > 0)
                l.Add(new Corps { Nom = ex.Nom, Glyphe = "\u26b8",
                                  Lon = Calcul.Norme360(ex.Lon * (double)edN.Value) });
        }
        return l;
    }

    // aspects majeurs entre corps harmoniques (orbes natales)
    List<Asp> Aspects(List<Corps> corps)
    {
        var res = new List<Asp>();
        for (int i = 0; i < corps.Count; i++)
            for (int j = i + 1; j < corps.Count; j++)
            {
                double d = Math.Abs(corps[i].Lon - corps[j].Lon);
                if (d > 180) d = 360 - d;
                for (int k = 0; k < 5; k++)
                    if (Math.Abs(d - AngAsp[k]) <= OrbAsp[k])
                    {
                        res.Add(new Asp { A = i, B = j, Type = k, Orb = Math.Abs(d - AngAsp[k]) });
                        break;
                    }
            }
        return res;
    }

    static string OrbFr(double orb)
    {
        int d = (int)orb, m = (int)Math.Round((orb - d) * 60);
        if (m == 60) { d++; m = 0; }
        return d + "\u00b0" + m.ToString("00") + "'";
    }

    // ---- fiche texte : positions + aspects ----

    void RemplitFiche()
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine(Textes.T("HARMONIQUE D") + edN.Value + " \u2014 " + th.Nom);
        sb.AppendLine(string.Format(Textes.T("longitude \u00d7 {0}, modulo 360"), edN.Value));
        sb.AppendLine("");
        sb.AppendLine(Textes.T("POSITIONS :"));
        var corps = CorpsH();
        foreach (var b in corps)
            sb.AppendLine("  " + b.Glyphe + " " + Textes.T(b.Nom).PadRight(14)
                + Textes.T(Calcul.NomsSignes[Calcul.SigneDe(b.Lon)]).PadRight(11)
                + Calcul.DegresMinPublic(b.Lon));
        sb.AppendLine("");
        sb.AppendLine(Textes.T("ASPECTS MAJEURS :"));
        var asp = Aspects(corps);
        if (asp.Count == 0) sb.AppendLine("  " + Textes.T("(aucun)"));
        foreach (var a in asp.OrderBy(x => x.Orb))
            sb.AppendLine("  " + corps[a.A].Glyphe + " " + Textes.T(corps[a.A].Nom).PadRight(14)
                + Textes.T(NomAsp[a.Type]).PadRight(13)
                + corps[a.B].Glyphe + " " + Textes.T(corps[a.B].Nom).PadRight(14)
                + "(" + Textes.T("orbe") + " " + OrbFr(a.Orb) + ")");
        fiche.Text = sb.ToString();
    }

    // ---- roue harmonique ----

    static PointF Pt(float cx, float cy, float r, double lon)
    {
        // 0 degre Belier a gauche, zodiaque en sens antihoraire
        double a = (180.0 + lon) * Math.PI / 180.0;
        return new PointF((float)(cx + r * Math.Cos(a)), (float)(cy - r * Math.Sin(a)));
    }

    void Roue_Paint(object sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

        float cx = roue.ClientSize.Width / 2F, cy = roue.ClientSize.Height / 2F;
        float R = Math.Min(roue.ClientSize.Width, roue.ClientSize.Height) / 2F - 30F;
        if (R < 80) return;
        float R1 = R - 26F;                       // bord interieur de la bande zodiacale
        var corps = CorpsH();
        var asp = Aspects(corps);

        // titre
        g.DrawString(Textes.T("Harmonique D") + edN.Value, new Font("Segoe UI", 11F, FontStyle.Bold),
                     Brushes.Black, 10, 8);

        // bande zodiacale coloree (transparence 80) + glyphes des signes
        using (var fSigne = new Font("Segoe UI Symbol", 12F, FontStyle.Bold))
            for (int sgn = 0; sgn < 12; sgn++)
            {
                var pts = new List<PointF>();
                for (int k = 0; k <= 6; k++) pts.Add(Pt(cx, cy, R, sgn * 30 + k * 5));
                for (int k = 6; k >= 0; k--) pts.Add(Pt(cx, cy, R1, sgn * 30 + k * 5));
                g.FillPolygon(new SolidBrush(Color.FromArgb(80, Prefs.CouleursSignes[sgn])), pts.ToArray());
            }

        // cercles et graduations des 30 degres
        using (var penN = new Pen(Color.Black, 1.4F))
        {
            g.DrawEllipse(penN, cx - R, cy - R, 2 * R, 2 * R);
            g.DrawEllipse(penN, cx - R1, cy - R1, 2 * R1, 2 * R1);
            for (int s = 0; s < 12; s++)
                g.DrawLine(penN, Pt(cx, cy, R1, s * 30), Pt(cx, cy, R, s * 30));
        }
        using (var fSigne = new Font("Segoe UI Symbol", 13F, FontStyle.Bold))
            for (int sgn = 0; sgn < 12; sgn++)
            {
                var p = Pt(cx, cy, (R + R1) / 2F, sgn * 30 + 15);
                var sz = g.MeasureString(Calcul.GlyphesSignes[sgn], fSigne);
                g.DrawString(Calcul.GlyphesSignes[sgn], fSigne, Brushes.Black,
                             p.X - sz.Width / 2F, p.Y - sz.Height / 2F);
            }

        // positions des corps : declage radial pour les conjonctions
        // harmoniques (groupes rapproches a moins de 9 degres)
        var ordre = Enumerable.Range(0, corps.Count).OrderBy(i => corps[i].Lon).ToList();
        var rayon = new float[corps.Count];
        float offset = 0;
        double precLon = -99;
        foreach (int i in ordre)
        {
            if (precLon > -99)
            {
                double d = corps[i].Lon - precLon;
                if (d < 0) d += 360;
                offset = d < 9 ? Math.Min(offset + 22F, 66F) : 0;
            }
            rayon[i] = R1 - 26F - offset;
            precLon = corps[i].Lon;
        }

        // lignes d'aspects (entre les glyphes)
        using (var penAsp = new Pen(Color.Black, 1F))
            foreach (var a in asp)
            {
                penAsp.Color = CoulAsp[a.Type];
                penAsp.Width = a.Type == 0 ? 1.6F : 1.2F;
                var p1 = Pt(cx, cy, rayon[a.A], corps[a.A].Lon);
                var p2 = Pt(cx, cy, rayon[a.B], corps[a.B].Lon);
                g.DrawLine(penAsp, p1, p2);
            }

        // glyphes des corps + degre
        using (var fG = new Font("Segoe UI Symbol", 14F, FontStyle.Bold))
        using (var fD = new Font("Segoe UI", 7.5F))
            foreach (var i in Enumerable.Range(0, corps.Count).OrderBy(i => i))
            {
                var p = Pt(cx, cy, rayon[i], corps[i].Lon);
                var sz = g.MeasureString(corps[i].Glyphe, fG);
                g.DrawString(corps[i].Glyphe, fG, Brushes.Black,
                             p.X - sz.Width / 2F, p.Y - sz.Height / 2F);
                string deg = Calcul.DegresMinPublic(corps[i].Lon);
                g.DrawString(deg, fD, Brushes.DimGray, p.X - 10F, p.Y + 9F);
            }
    }
}
