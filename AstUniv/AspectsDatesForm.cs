namespace AstUniv;

// Aspects dates du ciel : liste chronologique des aspects exacts formes
// entre les planetes en mouvement (Soleil a Pluton, + Lilith selon la
// preference) sur la periode choisie. Heures locales du theme affiche.
public class AspectsDatesForm : Form
{
    readonly Theme th;
    readonly DateTimePicker dtp;
    readonly ComboBox cbDuree;
    readonly TextBox tx;
    static readonly int[] Durees = { 30, 90, 180, 365 };

    public AspectsDatesForm(Theme theme)
    {
        th = theme;
        Text = "Aspects dat\u00e9s du ciel \u2014 " + th.Nom;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(560, 400);
        Size = new Size(780, 860);

        var pan = new Panel { Dock = DockStyle.Top, Height = 40 };
        pan.Controls.Add(new Label { Text = "\u00c0 partir du :", Left = 12, Top = 11, AutoSize = true });
        dtp = new DateTimePicker { Left = 95, Top = 8, Width = 110, Format = DateTimePickerFormat.Short, Value = DateTime.Today };
        pan.Controls.Add(dtp);
        pan.Controls.Add(new Label { Text = "Dur\u00e9e :", Left = 222, Top = 11, AutoSize = true });
        cbDuree = new ComboBox { Left = 278, Top = 8, Width = 90, DropDownStyle = ComboBoxStyle.DropDownList };
        cbDuree.Items.AddRange(new object[] { "1 mois", "3 mois", "6 mois", "12 mois" });
        cbDuree.SelectedIndex = 1;
        pan.Controls.Add(cbDuree);
        var bOk = new Button { Text = "Recalculer", Left = 385, Top = 6, Width = 105 };
        bOk.Click += (s, e) => Calcule();
        pan.Controls.Add(bOk);

        tx = new TextBox
        {
            Multiline = true, ReadOnly = true, Dock = DockStyle.Fill,
            Font = new Font("Consolas", 10.5f), BackColor = Color.White,
            TabStop = false, ScrollBars = ScrollBars.Vertical, WordWrap = false
        };
        ZoomTexte.Branche(tx);
        Controls.Add(tx);
        Controls.Add(pan);
        tx.Select(0, 0);
        Shown += (s, e) => { tx.Select(0, 0); Calcule(); };
    }

    void Calcule()
    {
        int nbJours = Durees[cbDuree.SelectedIndex];
        UseWaitCursor = true;
        var lignes = Calcul.AspectsDates(dtp.Value.Date, nbJours, th.Meridien, th.Ete);
        UseWaitCursor = false;
        tx.Text = "Aspects exacts du ciel du " + dtp.Value.ToString("dd/MM/yyyy") +
                  " au " + dtp.Value.AddDays(nbJours).ToString("dd/MM/yyyy") +
                  "  (heures locales du th\u00e8me)\r\n\r\n" +
                  (lignes.Count > 0 ? string.Join("\r\n", lignes)
                                    : "(aucun aspect exact sur la p\u00e9riode)");
        tx.Select(0, 0);
    }
}
