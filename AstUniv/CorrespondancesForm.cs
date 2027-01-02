namespace AstUniv;

// Fenetre de l'arbre des correspondances (ouverte par le menu contextuel
// de la roue, item "Ouvrir l'arbre dans une fenetre...") : TreeView
// deroulant, avec export copiable en texte indente (Ctrl+C possible
// vers un traitement de texte).
public class CorrespondancesForm : Form
{
    TreeView arbre;

    public CorrespondancesForm(string titre, TreeNode[] racines)
    {
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Text = titre;
        ClientSize = new Size(620, 660);
        StartPosition = FormStartPosition.CenterScreen;

        arbre = new TreeView { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 10F),
                               HideSelection = false };
        arbre.Nodes.AddRange(racines);
        arbre.ExpandAll();

        var bas = new Panel { Dock = DockStyle.Bottom, Height = 38 };
        var bCopier = new Button { Text = Textes.T("Copier tout"), Left = 8, Top = 5, Width = 110 };
        bCopier.Click += (s, e) => Clipboard.SetText(TexteArbre());
        var bFermer = new Button { Text = Textes.T("Fermer"), Left = 128, Top = 5, Width = 90,
                                   DialogResult = DialogResult.Cancel };
        bas.Controls.Add(bCopier);
        bas.Controls.Add(bFermer);

        Controls.Add(arbre);
        Controls.Add(bas);
        CancelButton = bFermer;
    }

    // export de l'arbre en texte indente (arborescence visible)
    string TexteArbre()
    {
        var sb = new System.Text.StringBuilder();
        void Ecrit(TreeNodeCollection noeuds, string indent)
        {
            foreach (TreeNode n in noeuds)
            {
                sb.AppendLine(indent + n.Text);
                Ecrit(n.Nodes, indent + "   ");
            }
        }
        Ecrit(arbre.Nodes, "");
        return sb.ToString();
    }
}
