namespace AstUniv;

// Table des symboles : legende de tous les glyphes utilises par le
// programme — planetes, points et asteroides, signes du zodiaque (avec
// element et mode), aspects majeurs et mineurs (avec leur angle). Fenetre de consultation :
// chaque ligne peut etre copiee, et le bouton Copier recopie toute la
// table dans le presse-papiers.
public class SymbolesForm : Form
{
    readonly ListView lv;

    public SymbolesForm()
    {
        Text = Textes.T("Table des symboles");
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(520, 460);
        Size = new Size(560, 640);
        KeyPreview = true;
        KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };

        lv = new ListView
        {
            Left = 12, Top = 12, Width = 520, Height = 545,
            View = View.Details, FullRowSelect = true, MultiSelect = false,
            HideSelection = false, Font = new Font("Segoe UI Symbol", 11f),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
        };
        lv.Columns.Add(Textes.T("Symbole"), 100);
        lv.Columns.Add(Textes.T("Nom"), 170);
        lv.Columns.Add(Textes.T("Détail"), 210);

        var gPl = new ListViewGroup(Textes.T("Planètes"));
        var gPt = new ListViewGroup(Textes.T("Points et astéroïdes"));
        var gSg = new ListViewGroup(Textes.T("Signes du zodiaque"));
        var gAs = new ListViewGroup(Textes.T("Aspects"));
        lv.Groups.AddRange(new[] { gPl, gPt, gSg, gAs });

        // planetes
        for (int i = 0; i < 10; i++)
            Ajoute(gPl, Calcul.GlyphesPlanetes[i], Textes.T(Calcul.NomsPlanetes[i]), "");

        // points et asteroides
        Ajoute(gPt, "AC", Textes.T("Ascendant"), Textes.T("point de l'est"));
        Ajoute(gPt, "MC", Textes.T("Milieu du ciel"), Textes.T("point du sud"));
        Ajoute(gPt, "\u2297", Textes.T("Part de Fortune"), Textes.T("Asc + Lune → Soleil"));
        Ajoute(gPt, "\u260a", Textes.T("Nœud nord"), Textes.T("nœud lunaire"));
        Ajoute(gPt, "\u260b", Textes.T("Nœud sud"), Textes.T("nœud lunaire"));
        Ajoute(gPt, "\u26b8", Textes.T("Lilith"), Textes.T("Lune noire"));
        string[] nomsAst = { "Chiron", "Cérès", "Pallas", "Junon", "Vesta" };
        string[] glyAst = { "\u26b7", "\u26b3", "\u26b4", "\u26b5", "\u26b6" };
        for (int k = 0; k < 5; k++)
            Ajoute(gPt, glyAst[k], Textes.T(nomsAst[k]), Textes.T("astéroïde (si activé)"));
        Ajoute(gPt, "\u2605", Textes.T("Étoile fixe"), Textes.T("selon préférence"));

        // signes : element (feu/terre/air/eau) et mode (cardinal/fixe/mutable)
        string[] elements = { "Feu", "Terre", "Air", "Eau" };
        string[] modes = { "cardinal", "fixe", "mutable" };
        for (int s = 0; s < 12; s++)
            Ajoute(gSg, Calcul.GlyphesSignes[s], Textes.T(Calcul.NomsSignes[s]),
                   Textes.T(elements[s % 4]) + ", " + Textes.T(modes[s % 3]));

        // aspects
        string[] nomsAs = { "Conjonction", "Sextile", "Carré", "Trigone", "Opposition" };
        int[] angles = { 0, 60, 90, 120, 180 };
        for (int k = 0; k < 5; k++)
            Ajoute(gAs, Calcul.GlyphesAspects[k], Textes.T(nomsAs[k]), angles[k] + "°");

        // aspects mineurs : memes glyphes que ceux des transits (Calcul.TransSym)
        var gAm = new ListViewGroup(Textes.T("Aspects mineurs"));
        lv.Groups.Add(gAm);
        string[] nomsAm = { "Semi-sextile", "Semi-carré", "Quintile", "Sesquicarré", "Biquintile", "Quinconce" };
        string[] glyAm = { "\u26ba", "\u2220", "Q", "\u2220", "Q", "\u26bb" };
        int[] anglesAm = { 30, 45, 72, 135, 144, 150 };
        for (int k = 0; k < 6; k++)
            Ajoute(gAm, glyAm[k], Textes.T(nomsAm[k]), anglesAm[k] + Textes.T("° — en pointillés, si activés"));

        var bCopier = new Button { Text = Textes.T("Copier"), Left = 12, Width = 110, Height = 30, Top = 565,
            Anchor = AnchorStyles.Bottom | AnchorStyles.Left };
        bCopier.Click += (s, e) =>
        {
            Clipboard.SetText(TexteTable());
            MessageBox.Show(this, Textes.T("Table copiée dans le presse-papiers."), Textes.T("Copier"));
        };
        var bFermer = new Button { Text = Textes.T("Fermer"), Left = 422, Width = 110, Height = 30, Top = 565,
            Anchor = AnchorStyles.Bottom | AnchorStyles.Right };
        bFermer.Click += (s, e) => Close();

        Controls.Add(lv);
        Controls.Add(bCopier);
        Controls.Add(bFermer);
    }

    void Ajoute(ListViewGroup g, string glyphe, string nom, string detail)
    {
        var it = new ListViewItem(glyphe, g);
        it.SubItems.Add(nom);
        it.SubItems.Add(detail);
        lv.Items.Add(it);
    }

    // texte entier de la table, pour le presse-papiers
    string TexteTable()
    {
        var sb = new System.Text.StringBuilder();
        foreach (ListViewGroup g in lv.Groups)
        {
            sb.Append(g.Header.ToUpperInvariant()).Append("\r\n");
            foreach (ListViewItem it in g.Items)
            {
                sb.Append("  ").Append(it.Text).Append("   ").Append(it.SubItems[1].Text);
                if (it.SubItems[2].Text != "")
                    sb.Append("  —  ").Append(it.SubItems[2].Text);
                sb.Append("\r\n");
            }
            sb.Append("\r\n");
        }
        return sb.ToString();
    }
}
