using System.Drawing;

namespace AstUniv;

// Fenetre de reglage des orbes des aspects nataux (Preferences).
// Une ligne par aspect : nom, angle exact, orbe en degres (0 a 15).
// Les valeurs par defaut (celles du BCB5) sont rappelables par le bouton dedie.
public class OrbesForm : Form
{
    NumericUpDown[] num = new NumericUpDown[11];
    readonly string[] Noms =
    {
        Textes.T("Conjonction (0\u00b0)"), Textes.T("Sextile (60\u00b0)"), Textes.T("Carr\u00e9 (90\u00b0)"), Textes.T("Trigone (120\u00b0)"),
        Textes.T("Opposition (180\u00b0)"), Textes.T("Semi-sextile (30\u00b0)"), Textes.T("Semi-carr\u00e9 (45\u00b0)"),
        Textes.T("Quintile (72\u00b0)"), Textes.T("Sesquicarr\u00e9 (135\u00b0)"), Textes.T("Biquintile (144\u00b0)"), Textes.T("Quinconce (150\u00b0)")
    };

    public OrbesForm()
    {
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Text = Textes.T("Orbes des aspects");
        ClientSize = new Size(330, 470);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9F);

        int y = 12;
        Controls.Add(new Label
        {
            Text = Textes.T("Orbe maximal (en degr\u00e9s) de chaque aspect :"),
            Left = 16, Top = y, AutoSize = true
        });
        y += 28;

        for (int i = 0; i < 11; i++)
        {
            Controls.Add(new Label { Text = Noms[i], Left = 16, Top = y + 3, AutoSize = true });
            num[i] = new NumericUpDown
            {
                Left = 215, Top = y, Width = 70,
                Minimum = 0, Maximum = 15, DecimalPlaces = 1, Increment = 0.5M,
                Value = (decimal)Prefs.Orbes[i]
            };
            Controls.Add(num[i]);
            y += 30;
        }

        var bDefaut = new Button { Text = Textes.T("Valeurs par d\u00e9faut"), Left = 16, Top = y + 8, Width = 120, Height = 28 };
        bDefaut.Click += (s, e) =>
        {
            for (int i = 0; i < 11; i++) num[i].Value = (decimal)Prefs.OrbesDefaut[i];
        };
        Controls.Add(bDefaut);

        var bOk = new Button { Text = "OK", Left = 148, Top = y + 8, Width = 80, Height = 28 };
        bOk.Click += (s, e) =>
        {
            for (int i = 0; i < 11; i++) Prefs.Orbes[i] = (double)num[i].Value;
            DialogResult = DialogResult.OK;
        };
        Controls.Add(bOk);

        var bAnnuler = new Button { Text = Textes.T("Annuler"), Left = 236, Top = y + 8, Width = 80, Height = 28, DialogResult = DialogResult.Cancel };
        Controls.Add(bAnnuler);
        AcceptButton = bOk;
        CancelButton = bAnnuler;
    }
}
