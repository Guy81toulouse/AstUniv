using System.Drawing;

namespace AstUniv;

// Fenetre de preferences : type de zodiaque, noeuds lunaires, Lilith,
// asteroides, etoiles fixes, et couleurs des 12 signes.
public class PrefsForm : Form
{
    ComboBox cbZodiaque, cbDom, cbNoeuds, cbLilith, cbLangue;
    NumericUpDown numTaille;
    CheckBox ckAsteroides, ckMineurs, ckAngles, ckEtoiles, ckSud;
    TextBox edEtoiles;
    Button[] boutonsSignes = new Button[12];
    Color[] couleurs = new Color[12];
    Color couleurAllum;

    public PrefsForm()
    {
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Text = Textes.T("Préférences");
        ClientSize = new Size(520, 718);   // +38 pour la ligne Langue (prototype version anglaise)
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9F);

        int y = 18;

        Controls.Add(new Label { Text = Textes.T("Langue :"), Left = 20, Top = y + 3, AutoSize = true });
        cbLangue = new ComboBox { Left = 160, Top = y, Width = 250, DropDownStyle = ComboBoxStyle.DropDownList };
        cbLangue.Items.Add("Français");
        cbLangue.Items.Add("English");
        cbLangue.SelectedIndex = Prefs.Langue == "en" ? 1 : 0;
        Controls.Add(cbLangue);
        y += 38;

        Controls.Add(new Label { Text = Textes.T("Zodiaque :"), Left = 20, Top = y + 3, AutoSize = true });
        cbZodiaque = new ComboBox { Left = 160, Top = y, Width = 250, DropDownStyle = ComboBoxStyle.DropDownList };
        cbZodiaque.Items.Add(Textes.T("Tropical"));
        cbZodiaque.Items.Add(Textes.T("Sidéral (Lahiri)"));
        cbZodiaque.Items.Add(Textes.T("Sidéral (Fagan-Bradley)"));
        // le zodiaque Tibetain reste accessible par le menu Voir
        // (theme tibetain), mais ne fait plus partie des preferences.
        cbZodiaque.SelectedIndex = Math.Min(Prefs.Zodiaque, 2);
        Controls.Add(cbZodiaque);
        y += 38;

        Controls.Add(new Label { Text = Textes.T("Domification :"), Left = 20, Top = y + 3, AutoSize = true });
        cbDom = new ComboBox { Left = 160, Top = y, Width = 250, DropDownStyle = ComboBoxStyle.DropDownList };
        foreach (var d in Prefs.Domifications) cbDom.Items.Add(Textes.T(d.Nom));
        cbDom.SelectedIndex = Prefs.Dom;
        Controls.Add(cbDom);
        y += 38;

        Controls.Add(new Label { Text = Textes.T("Nœuds lunaires :"), Left = 20, Top = y + 3, AutoSize = true });
        cbNoeuds = new ComboBox { Left = 160, Top = y, Width = 250, DropDownStyle = ComboBoxStyle.DropDownList };
        cbNoeuds.Items.Add(Textes.T("Ne pas afficher"));
        cbNoeuds.Items.Add(Textes.T("Nœud moyen"));
        cbNoeuds.Items.Add(Textes.T("Nœud vrai"));
        cbNoeuds.SelectedIndex = Prefs.Noeuds;
        Controls.Add(cbNoeuds);
        y += 38;

        Controls.Add(new Label { Text = Textes.T("Lilith :"), Left = 20, Top = y + 3, AutoSize = true });
        cbLilith = new ComboBox { Left = 160, Top = y, Width = 250, DropDownStyle = ComboBoxStyle.DropDownList };
        cbLilith.Items.Add(Textes.T("Ne pas afficher"));
        cbLilith.Items.Add(Textes.T("Lilith moyenne"));
        cbLilith.Items.Add(Textes.T("Lilith vraie"));
        cbLilith.SelectedIndex = Prefs.Lilith;
        Controls.Add(cbLilith);
        y += 38;

        Controls.Add(new Label { Text = Textes.T("Taille des glyphes :"), Left = 20, Top = y + 3, AutoSize = true });
        numTaille = new NumericUpDown { Left = 160, Top = y, Width = 80, Minimum = 8, Maximum = 40, Value = Prefs.TailleGlyphes };
        Controls.Add(numTaille);
        y += 38;

        ckAsteroides = new CheckBox { Text = Textes.T("Afficher Chiron et les astéroïdes"), Left = 20, Top = y, AutoSize = true, Checked = Prefs.Asteroides };
        Controls.Add(ckAsteroides);
        y += 30;


        ckMineurs = new CheckBox { Text = Textes.T("Afficher les aspects mineurs (30\u00b0, 45\u00b0, 72\u00b0, 135\u00b0, 144\u00b0, 150\u00b0 \u2014 en pointill\u00e9s)"), Left = 20, Top = y, AutoSize = true, Checked = Prefs.AspectsMineurs };
        Controls.Add(ckMineurs);
        y += 30;

        ckAngles = new CheckBox { Text = Textes.T("Marquer les aspects à l’ASC et au MC dans le thème (roue, listes, menus et textes)"), Left = 20, Top = y, AutoSize = true, Checked = Prefs.AspectsAngles };
        Controls.Add(ckAngles);
        y += 30;

        Controls.Add(new Label { Text = Textes.T("Orbes des aspects :"), Left = 20, Top = y + 3, AutoSize = true });
        var bOrbes = new Button { Text = Textes.T("R\u00e9gler..."), Left = 160, Top = y, Width = 110, Height = 27 };
        bOrbes.Click += (s, e) =>
        {
            var sauve = (double[])Prefs.Orbes.Clone();
            using var f = new OrbesForm();
            if (f.ShowDialog(this) != DialogResult.OK) Prefs.Orbes = sauve;
        };
        Controls.Add(bOrbes);
        y += 38;

        ckEtoiles = new CheckBox { Text = Textes.T("Afficher les étoiles fixes (noms séparés par des virgules) :"), Left = 20, Top = y, AutoSize = true, Checked = Prefs.Etoiles };
        ckEtoiles.CheckedChanged += (s, e) => edEtoiles.Enabled = ckEtoiles.Checked;
        Controls.Add(ckEtoiles);
        y += 26;

        edEtoiles = new TextBox { Left = 40, Top = y, Width = 440, Text = Prefs.NomsEtoiles, Enabled = Prefs.Etoiles };
        Controls.Add(edEtoiles);
        y += 40;

        // hemisphere sud : naissances sous l'equateur, option d'inversion des signes
        ckSud = new CheckBox { Text = Textes.T("H\u00e9misph\u00e8re sud : inverser les signes (naissances sous l'\u00e9quateur)"), Left = 20, Top = y, AutoSize = true, Checked = Prefs.InverseSud };
        Controls.Add(ckSud);
        y += 30;

        // couleur de l'allumage (clic gauche dans la roue)
        Controls.Add(new Label { Text = Textes.T("Couleur de l'allumage (clic gauche) :"), Left = 20, Top = y + 3, AutoSize = true });
        var bCouleur = new Button { Left = 290, Top = y, Width = 120, Height = 26 };
        Action<Color> majCouleur = c => { couleurAllum = c; bCouleur.BackColor = c; };
        majCouleur(Prefs.CouleurAllumage);
        bCouleur.Click += (s2, e2) =>
        {
            var cd = new ColorDialog { Color = couleurAllum, FullOpen = true };
            if (cd.ShowDialog(this) == DialogResult.OK) majCouleur(cd.Color);
        };
        Controls.Add(bCouleur);
        y += 40;

        // ---- couleurs des signes : 4 x 3 boutons ----
        Controls.Add(new Label { Text = Textes.T("Couleurs des signes (cliquez pour changer) :"), Left = 20, Top = y, AutoSize = true });
        y += 26;
        string[] glyphes = Calcul.GlyphesSignes;
        for (int i = 0; i < 12; i++)
        {
            couleurs[i] = Prefs.CouleursSignes[i];
            int idx = i;
            var b = new Button
            {
                Left = 40 + (i % 4) * 115,
                Top = y + (i / 4) * 40,
                Width = 100,
                Height = 32,
                Text = glyphes[i],
                Font = new Font("Segoe UI Symbol", 12F),
                BackColor = couleurs[i],
                FlatStyle = FlatStyle.Flat
            };
            b.FlatAppearance.BorderColor = Color.Gray;
            b.Click += (s, e) => { using (var dlg = new ColorDialog { Color = couleurs[idx], FullOpen = true }) if (dlg.ShowDialog(this) == DialogResult.OK) { couleurs[idx] = dlg.Color; b.BackColor = dlg.Color; } };
            boutonsSignes[i] = b;
            Controls.Add(b);
        }
        y += 3 * 40 + 12;

        var bDefauts = new Button { Text = Textes.T("Valeurs par défaut"), Left = 40, Top = y, Width = 150, Height = 30 };
        bDefauts.Click += (s, e) =>
        {
            // remise a zero de TOUS les reglages de la fenetre et
            // enregistrement immediat du fichier astuniv-preference.json
            Prefs.Defauts();
            cbZodiaque.SelectedIndex = Prefs.Zodiaque;
            cbDom.SelectedIndex = Prefs.Dom;
            cbNoeuds.SelectedIndex = Prefs.Noeuds;
            cbLilith.SelectedIndex = Prefs.Lilith;
            numTaille.Value = Prefs.TailleGlyphes;
            ckAsteroides.Checked = Prefs.Asteroides;
            ckMineurs.Checked = Prefs.AspectsMineurs;
            ckAngles.Checked = Prefs.AspectsAngles;
            ckEtoiles.Checked = Prefs.Etoiles;
            edEtoiles.Text = Prefs.NomsEtoiles;
            edEtoiles.Enabled = Prefs.Etoiles;
            ckSud.Checked = Prefs.InverseSud;
            majCouleur(Prefs.CouleurAllumage);
            var def = Prefs.CouleursSignes;
            for (int i = 0; i < 12; i++) { couleurs[i] = def[i]; boutonsSignes[i].BackColor = def[i]; }
        };
        Controls.Add(bDefauts);

        var bOk = new Button { Text = "OK", Left = 300, Top = y, Width = 85, Height = 30 };
        bOk.Click += (s, e) => { Applique(); DialogResult = DialogResult.OK; };
        Controls.Add(bOk);

        var bAnnuler = new Button { Text = Textes.T("Annuler"), Left = 395, Top = y, Width = 85, Height = 30, DialogResult = DialogResult.Cancel };
        Controls.Add(bAnnuler);
        AcceptButton = bOk;
        CancelButton = bAnnuler;
    }

    void Applique()
    {
        var langueAvant = Prefs.Langue;
        Prefs.Langue = cbLangue.SelectedIndex == 1 ? "en" : "fr";
        Textes.Langue = Prefs.Langue;
        Prefs.Zodiaque = cbZodiaque.SelectedIndex;
        Prefs.Dom = cbDom.SelectedIndex;
        Prefs.Noeuds = cbNoeuds.SelectedIndex;
        Prefs.Lilith = cbLilith.SelectedIndex;
        Prefs.Asteroides = ckAsteroides.Checked;
        Prefs.AspectsMineurs = ckMineurs.Checked;
        Prefs.AspectsAngles = ckAngles.Checked;
        Prefs.Etoiles = ckEtoiles.Checked;
        Prefs.NomsEtoiles = edEtoiles.Text;
        Prefs.TailleGlyphes = (int)numTaille.Value;
        for (int i = 0; i < 12; i++) Prefs.CouleursSignes[i] = couleurs[i];
        Prefs.CouleurAllumage = couleurAllum;
        Prefs.InverseSud = ckSud.Checked;
        Prefs.Sauve();
        if (Prefs.Langue != langueAvant)
            MessageBox.Show(this,
                Textes.T("Langue modifiée. Rouvrez les fenêtres pour les afficher dans la nouvelle langue ; redémarrez AstUniv pour appliquer partout."),
                Textes.T("Langue"), MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}
