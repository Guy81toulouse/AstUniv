using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace AstUniv;

// Frise de l'indice de concentration planetaire sur une periode choisie
// (positions reelles du jour a 0h UT, independantes de tout theme natal).
// L'indice I = 100 * G / 360 mesure le resserrement des corps coches :
// G est le plus grand vide angulaire et A = 360 - G le plus petit arc
// contenant tous les corps. Plus I est eleve, plus A est petit, donc
// plus la concentration est forte. I decrit une geometrie, pas une
// probabilite ni une tension etablie.
// Version souple, independante des preferences : cases a cocher pour
// les planetes rapides (Soleil, Lune, Mercure, Venus) et lentes (Mars ->
// Pluton), plus Lilith moyenne et Noeud nord vrai (pas d'asteroides). La
// periode se choisit par annee de debut (courante par defaut, la fenetre
// ne devient jamais obsolete) et duree de 1 a 10 ans. Les corps decoches
// sont simplement retires de la courbe, sans recalcul des positions.
// Lilith y est prise en moyenne : la vraie oscille de plusieurs degres
// par jour et brouillerait la lecture de la tendance.
public class ConcentrationForm : Form
{
    DateTime debut, fin;
    int nbJours;
    // positions journalieres par corps (cle -1 = Lilith, moyenne ou vraie
    // selon la preference, quel que soit son identifiant swiss ephemeris)
    readonly Dictionary<int, double[]> positions = new Dictionary<int, double[]>();
    readonly NumericUpDown numAnnee;
    readonly ComboBox cmbDuree, cmbLissage;
    readonly List<(CheckBox chk, int corps)> cases = new List<(CheckBox, int)>();
    readonly FlowLayoutPanel flux;
    readonly Panel pan;
    readonly Button btnOk;
    bool layoutEnCours;
    bool compactLayout;
    readonly Font fTitre = new Font("Segoe UI", 9.5F, FontStyle.Bold);
    readonly Font fMois = new Font("Segoe UI", 8F);
    readonly Font fAxe = new Font("Segoe UI", 7.5F);

    const int MG = 44;      // marge gauche (echelle 0-100)
    const int MD = 16;      // marge droite
    const int HH = 68;      // bandeau : periode + cases des corps
    const int HM = 24;      // entete des mois
    const int HB = 10;      // marge basse
    static readonly int[] DureesAns = { 1, 2, 5, 10 };
    static readonly int[] LissagesJours = { 0, 7, 15, 30 };
    // gris des textes secondaires de l'en-tete et des graduations (#4D4D4D, contraste 8,45:1 sur blanc)
    static readonly Brush GrisTexte = new SolidBrush(Color.FromArgb(77, 77, 77));

    // cle -1 = Lilith moyenne (SE_MEAN_APOG, independant des preferences ;
    // la vraie vibre de plusieurs degres par jour et ferait osciller
    // l'indice quand elle borde le grand vide du zodiaque) ; le noeud
    // nord vrai garde son identifiant swiss ephemeris (11)
    static readonly (string nom, int corps)[] Corps =
    {
        ("Soleil", 0), ("Lune", 1), ("Mercure", 2), ("V\u00e9nus", 3),
        ("Mars", 4), ("Jupiter", 5), ("Saturne", 6), ("Uranus", 7),
        ("Neptune", 8), ("Pluton", 9), ("Lilith moy.", -1), ("N\u0153ud nord", 11)
    };

    double Position(int corps, int jr)
    {
        return positions.TryGetValue(corps, out var pos) && jr < pos.Length ? pos[jr] : -1000;
    }

    // courbe journaliere de l'indice pour les corps coches, lissee par
    // une moyenne mobile (7 et 15 centrees ; 30 : J-15 a J+14) (les planetes rapides, surtout la Lune,
    // font osciller l'indice brut du jour au lendemain : le lissage fait
    // apparaitre la tendance)
    double[] Courbe()
    {
        var brut = new double[nbJours + 1];
        var lons = new List<double>();
        for (int jr = 0; jr <= nbJours; jr++)
        {
            lons.Clear();
            foreach (var (chk, corps) in cases)
            {
                if (!chk.Checked) continue;
                double v = Position(corps, jr);
                if (v > -999) lons.Add(v);
            }
            brut[jr] = Calcul.IndiceConcentration(lons);
        }
        int longueur = LissagesJours[Math.Max(0, cmbLissage.SelectedIndex)];
        if (longueur == 0) return brut;
        int avant = longueur / 2;
        int apres = longueur - avant - 1;
        var c = new double[nbJours + 1];
        for (int jr = 0; jr <= nbJours; jr++)
        {
            double somme = 0;
            int n = 0;
            int debutFenetre = Math.Max(0, jr - avant);
            int finFenetre = Math.Min(nbJours, jr + apres);
            for (int k = debutFenetre; k <= finFenetre; k++)
            {
                somme += brut[k];
                n++;
            }
            c[jr] = somme / n;
        }
        return c;
    }

    public ConcentrationForm()
    {
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Text = Textes.T("Concentration plan\u00e9taire");
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(960, 520);

        // ligne 1 : annee de debut (courante par defaut) et duree
        var lblAn = new Label { Text = Textes.T("Ann\u00e9e de d\u00e9but :"), AutoSize = true, Location = new Point(MG, 10) };
        numAnnee = new NumericUpDown { Minimum = 1600, Maximum = 2400, Value = DateTime.Now.Year, Width = 66, Location = new Point(MG + 100, 6) };
        var lblDuree = new Label { Text = Textes.T("Dur\u00e9e :"), AutoSize = true, Location = new Point(MG + 176, 10) };
        cmbDuree = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 66, Location = new Point(MG + 236, 6) };
        foreach (int a in DureesAns) cmbDuree.Items.Add(a + Textes.T(a > 1 ? " ans" : " an"));
        cmbDuree.SelectedIndex = 0;
        var lblLissage = new Label { Text = Textes.T("Lissage :"), AutoSize = true, Location = new Point(MG + 312, 10) };
        cmbLissage = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 74, Location = new Point(MG + 372, 6) };
        string[] nomsLissage = { Textes.T("Aucun"), Textes.T("7 jours"), Textes.T("15 jours"), Textes.T("30 jours") };
        foreach (string t in nomsLissage) cmbLissage.Items.Add(t);
        cmbLissage.SelectedIndex = 1;
        cmbLissage.SelectedIndexChanged += (s, e) => pan.Invalidate();
        btnOk = new Button { Text = Textes.T("Recalculer"), Location = new Point(ClientSize.Width - MD - 96, 4), Size = new Size(96, 26), Anchor = AnchorStyles.Top | AnchorStyles.Right };
        btnOk.Click += (s, e) => Calcule();
        Controls.Add(lblAn);
        Controls.Add(numAnnee);
        Controls.Add(lblDuree);
        Controls.Add(cmbDuree);
        Controls.Add(lblLissage);
        Controls.Add(cmbLissage);
        Controls.Add(btnOk);

        // ligne 2 : cases des corps (toutes cochees par defaut)
        flux = new FlowLayoutPanel
        {
            Location = new Point(MG, 38),
            Size = new Size(ClientSize.Width - MG - MD, 26),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            WrapContents = true
        };
        foreach (var (nom, corps) in Corps)
            AjouteCase(Textes.T(nom), corps, corps >= 4 || corps == -1 || corps == 11);   // lentes + Lilith + noeud par defaut : les rapides font trop osciller l'indice
        Controls.Add(flux);

        pan = new Panel
        {
            Location = new Point(0, HH),
            Size = new Size(ClientSize.Width, ClientSize.Height - HH),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
        };
        pan.Paint += PanPaint;
        Controls.Add(pan);
        flux.Layout += (s, e) => AjusteLayout();
        Resize += (s, e) => AjusteLayout();
        Layout += (s, e) => AjusteLayout();
        AjusteLayout();

        Calcule();
    }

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

    void AjusteLayout()
    {
        if (layoutEnCours) return;
        layoutEnCours = true;
        try
        {
            bool compact = ClientSize.Width < 640;
            if (compact)
            {
                compactLayout = true;
                btnOk.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                btnOk.Location = new Point(MG, 38);
                flux.Location = new Point(MG, 72);
            }
            else if (compactLayout)
            {
                compactLayout = false;
                flux.Location = new Point(MG, 38);
                btnOk.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                btnOk.Location = new Point(ClientSize.Width - MD - btnOk.Width, 4);
            }

            float layoutScale = btnOk.Width / 96f;
            int rightMargin = (int)Math.Round(MD * layoutScale);
            flux.Width = Math.Max(100, ClientSize.Width - flux.Left - rightMargin);
            flux.PerformLayout();
            int contentBottom = 0;
            foreach (Control c in flux.Controls)
                contentBottom = Math.Max(contentBottom, c.Bounds.Bottom + c.Margin.Bottom);
            flux.Height = Math.Max(26, contentBottom + 2);
            int panelTop = flux.Bottom + 4;
            pan.SetBounds(0, panelTop, ClientSize.Width, Math.Max(0, ClientSize.Height - panelTop));
            pan.Invalidate();
        }
        finally { layoutEnCours = false; }
    }

    void AjouteCase(string nom, int corps, bool cochee)
    {
        var chk = new CheckBox { Text = nom, AutoSize = true, Checked = cochee, Margin = new Padding(2, 4, 8, 0) };
        chk.CheckedChanged += (s, e) => pan.Invalidate();
        cases.Add((chk, corps));
        flux.Controls.Add(chk);
    }

    void Calcule()
    {
        int annee = (int)numAnnee.Value;
        int ans = DureesAns[Math.Max(0, cmbDuree.SelectedIndex)];
        debut = new DateTime(annee, 1, 1);
        fin = new DateTime(annee + ans, 1, 1).AddDays(-1);
        nbJours = (int)(fin - debut).TotalDays;

        // positions journalieres de tous les corps possibles (une seule
        // fois) : les cases a cocher filtrent ensuite sans recalcul.
        // Lilith moyenne et Noeud nord vrai, independamment des preferences
        // (la Lilith vraie vibre trop pour une courbe de tendance).
        var corps = new List<int>();
        foreach (var (nom, c) in Corps)
            corps.Add(c == -1 ? SwissEph.SE_MEAN_APOG : c);
        UseWaitCursor = true;
        try
        {
            var res = Calcul.PositionsJournalieres(debut, nbJours, corps);
            positions.Clear();
            for (int i = 0; i < corps.Count; i++)
                positions[Corps[i].corps] = res[i];
        }
        finally { UseWaitCursor = false; }
        pan.Invalidate();
    }

    sealed record HeaderLine(string Text, Font Font, Brush Brush, float X, float Y);

    List<string> WrapText(Graphics gr, string text, Font font, float maxWidth)
    {
        var lines = new List<string>();
        string current = "";
        foreach (string word in text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
        {
            if (gr.MeasureString(word, font).Width > maxWidth)
            {
                if (current.Length > 0) { lines.Add(current); current = ""; }
                string part = "";
                foreach (char c in word)
                {
                    if (part.Length > 0 && gr.MeasureString(part + c, font).Width > maxWidth)
                    {
                        lines.Add(part);
                        part = "";
                    }
                    part += c;
                }
                current = part;
                continue;
            }
            string candidate = current.Length == 0 ? word : current + " " + word;
            if (current.Length > 0 && gr.MeasureString(candidate, font).Width > maxWidth)
            {
                lines.Add(current);
                current = word;
            }
            else current = candidate;
        }
        if (current.Length > 0) lines.Add(current);
        return lines;
    }

    List<HeaderLine> BuildHeader(Graphics gr, int width, out int headerHeight, out bool wideHeader)
    {
        string title = string.Format(Textes.T("Concentration plan\u00e9taire \u2014 du {0} au {1}"),
                       debut.ToString("dd/MM/yyyy"), fin.ToString("dd/MM/yyyy"));
        string label = Textes.T("0 = dispers\u00e9 \u2014 100 = concentration maximale");
        const string formula = "I = 100 \u00d7 G / 360 ; A = 360\u00b0 \u2212 G";
        string defaultText = Textes.T("D\u00e9faut : plan\u00e8tes lentes + Lilith + N\u0153ud nord (les rapides font beaucoup osciller l'indice)");
        int plotW = width - MG - MD;
        int rightX = MG + plotW - 230;
        float titleWidth = gr.MeasureString(title, fTitre).Width;
        float labelWidth = gr.MeasureString(label, fAxe).Width;
        float formulaWidth = gr.MeasureString(formula, fAxe).Width;
        float defaultWidth = gr.MeasureString(defaultText, fAxe).Width;
        var lines = new List<HeaderLine>();

        bool wide = rightX >= MG && MG + titleWidth <= rightX && MG + defaultWidth <= rightX &&
                    rightX + labelWidth <= width && rightX + formulaWidth <= width;
        if (wide)
        {
            lines.Add(new HeaderLine(title, fTitre, Brushes.Black, MG, 2));
            lines.Add(new HeaderLine(label, fAxe, GrisTexte, rightX, 2));
            lines.Add(new HeaderLine(formula, fAxe, GrisTexte, rightX, 16));
            lines.Add(new HeaderLine(defaultText, fAxe, GrisTexte, MG, 16));
            headerHeight = HM;
            wideHeader = true;
            return lines;
        }

        wideHeader = false;
        float maxWidth = Math.Max(40, plotW);
        float y = 2;
        void AddWrapped(string text, Font font, Brush brush)
        {
            foreach (string line in WrapText(gr, text, font, maxWidth))
            {
                lines.Add(new HeaderLine(line, font, brush, MG, y));
                y += font.Height + 2;
            }
        }
        AddWrapped(title, fTitre, Brushes.Black);
        AddWrapped(label, fAxe, GrisTexte);
        AddWrapped(formula, fAxe, GrisTexte);
        AddWrapped(defaultText, fAxe, GrisTexte);
        headerHeight = (int)Math.Ceiling(y);
        return lines;
    }

    void PanPaint(object sender, PaintEventArgs g)
    {
        Graphics gr = g.Graphics;
        int w = pan.ClientSize.Width, ht = pan.ClientSize.Height;
        gr.Clear(Color.White);

        int plotW = w - MG - MD;
        if (plotW < 100)
        {
            gr.DrawString(Textes.T("Fen\u00eatre trop petite"), Font, Brushes.Gray, 10, 10);
            return;
        }
        var header = BuildHeader(gr, w, out int headerHeight, out bool wideHeader);
        int haut = headerHeight + 4;
        int bas = ht - HB;
        int plotH = bas - haut;
        if (plotH < 40)
        {
            gr.DrawString(Textes.T("Fen\u00eatre trop petite"), Font, Brushes.Gray, 10, 10);
            return;
        }
        if (wideHeader)
        {
            var title = header[0];
            gr.DrawString(title.Text, title.Font, title.Brush, title.X, title.Y);
        }

        // echelle verticale 0-100, graduee tous les 10
        for (int v = 0; v <= 100; v += 10)
        {
            int y = bas - (int)(v / 100.0 * plotH);
            using (var pen = new Pen(v % 50 == 0 ? Color.Gainsboro : Color.WhiteSmoke))
                gr.DrawLine(pen, MG, y, MG + plotW, y);
            gr.DrawString(v.ToString(), fAxe, GrisTexte, 8, y - 6);
        }
        foreach (var line in header.Skip(wideHeader ? 1 : 0))
            gr.DrawString(line.Text, line.Font, line.Brush, line.X, line.Y);

        // colonnes mensuelles ; etiquettes adaptees a la place disponible
        int totalMois = (fin.Year - debut.Year) * 12 + fin.Month - debut.Month + 1;
        double moisPx = plotW / (double)Math.Max(1, totalMois);
        var cur = new DateTime(debut.Year, debut.Month, 1);
        if (cur < debut) cur = cur.AddMonths(1);
        bool premier = true;
        while (cur <= fin)
        {
            int jr = (int)(cur - debut).TotalDays;
            int x = MG + (int)(jr / (double)nbJours * plotW);
            using (var pen = new Pen(Color.Gainsboro))
                gr.DrawLine(pen, x, haut, x, bas);
            bool afficher = moisPx >= 20 || cur.Month == 1 || premier;
            if (afficher)
            {
                string txt = moisPx >= 42 ? Textes.MoisCourtsPoint[cur.Month - 1] + " " + cur.ToString("yy")
                           : moisPx >= 20 ? Textes.MoisCourtsPoint[cur.Month - 1]
                           : cur.Year.ToString();
                int xm = x + Math.Max(6, (int)(moisPx / 2));
                gr.DrawString(txt, fMois, Brushes.Black, xm - 20, ht - HB - 14);
            }
            premier = false;
            cur = cur.AddMonths(1);
        }

        // courbe de l'indice : aire remplie + trait
        var courbe = Courbe();
        var pts = new List<PointF>();
        for (int jr = 0; jr <= nbJours; jr++)
            pts.Add(new PointF(MG + (float)(jr / (double)nbJours * plotW),
                               bas - (float)(courbe[jr] / 100.0 * plotH)));
        var fond = new List<PointF>(pts) { new PointF(MG + plotW, bas), new PointF(MG, bas) };
        using (var b = new SolidBrush(Color.FromArgb(70, 70, 130, 200)))
            gr.FillPolygon(b, fond.ToArray());
        using (var p = new Pen(Color.FromArgb(160, 20, 60, 140), 1.8F))
            gr.DrawLines(p, pts.ToArray());
    }
}
