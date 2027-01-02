using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace AstUniv;

// Fenetre de verification des heures d'ete : pour un fuseau IANA et une
// plage d'annees, affiche annee par annee ce que Calcul.HeureLocale
// applique (heure d'hiver du fuseau, heure d'ete au 1er janvier et au
// 1er juillet, periodes de la table interne PeriodesSansHeureEte).
// Meme logique que les themes : ce que ce tableau montre est ce que les
// themes recoivent. Source de reference utilisateur : M. Gabriel,
// "Traite de l'Heure dans le monde", La Grande Conjonction.
public class HeureEteForm : Form
{
    readonly TextBox edFuseau = new();
    readonly NumericUpDown edAn1 = new(), edAn2 = new();

    public HeureEteForm()
    {
        Text = Textes.T("Heures d'\u00e9t\u00e9") + " \u2014 " + Textes.T("v\u00e9rification");
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        ClientSize = new Size(430, 170);
        KeyPreview = true;
        KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };

        var lbl = new Label
        {
            Text = Textes.T("Fuseau horaire IANA (ex. Europe/Zurich, Europe/Paris) :"),
            Left = 12, Top = 14, AutoSize = true
        };
        edFuseau.Left = 12; edFuseau.Top = 34; edFuseau.Width = 300;
        edFuseau.Text = "Europe/Zurich";

        var lblAn = new Label
        {
            Text = Textes.T("Ann\u00e9es (de \u2026 \u00e0 \u2026) :"),
            Left = 12, Top = 66, AutoSize = true
        };
        edAn1.Left = 12; edAn1.Top = 88; edAn1.Width = 70;
        edAn1.Minimum = 1500; edAn1.Maximum = 2100; edAn1.Value = 1900;
        var lblA = new Label { Text = Textes.T("\u00e0"), Left = 90, Top = 90, AutoSize = true };
        edAn2.Left = 110; edAn2.Top = 88; edAn2.Width = 70;
        edAn2.Minimum = 1500; edAn2.Maximum = 2100; edAn2.Value = 2030;

        var bAff = new Button
        {
            Text = Textes.T("Afficher le tableau"),
            Left = 12, Top = 126, Width = 160, Height = 30
        };
        bAff.Click += (s, e) => Afficher();

        Controls.AddRange(new Control[] { lbl, edFuseau, lblAn, edAn1, lblA, edAn2, bAff });
        AcceptButton = bAff;
    }

    void Afficher()
    {
        string fuseau = edFuseau.Text.Trim();
        if (fuseau == "")
        {
            MessageBox.Show(this, Textes.T("Saisissez un fuseau horaire IANA (ex. Europe/Zurich)."),
                            Textes.T("Heures d'\u00e9t\u00e9"));
            return;
        }
        int an1 = (int)edAn1.Value, an2 = (int)edAn2.Value;
        if (an2 < an1) (an1, an2) = (an2, an1);
        if (an2 - an1 > 300)
        {
            MessageBox.Show(this, Textes.T("Plage trop large : 300 ann\u00e9es au maximum."),
                            Textes.T("Heures d'\u00e9t\u00e9"));
            return;
        }

        var lignes = new List<string>
        {
            string.Format(Textes.T("\u2500\u2500 HEURES D'\u00c9T\u00c9 \u2014 {0} \u2500\u2500 de {1} \u00e0 {2}"), fuseau, an1, an2)
        };

        // periodes sans heure d'ete imposees par la table interne,
        // AVANT la table du systeme (source : IANA tzdata)
        string per = Calcul.PeriodesSansHeureEteTxt(fuseau);
        if (per != "") lignes.Add(Textes.T("Table interne (sans HE, avant la table du syst\u00e8me) : ") + per);

        // annee par annee, exactement la logique des themes (Calcul.HeureLocale)
        bool fuseauOk = true;
        for (int an = an1; an <= an2; an++)
        {
            if (!Calcul.HeureLocale(0, 0, fuseau, new DateTime(an, 1, 1),
                                    out double h1, out int e1))
            {
                lignes.Add("");
                lignes.Add(string.Format(Textes.T("Fuseau \u00ab {0} \u00bb inconnu du syst\u00e8me : v\u00e9rifiez l'orthographe"), fuseau));
                lignes.Add(Textes.T("(ex. Europe/Zurich, Europe/Paris, America/New_York)."));
                fuseauOk = false;
                break;
            }
            Calcul.HeureLocale(0, 0, fuseau, new DateTime(an, 7, 1), out _, out int e7);
            string hiver = Textes.T("TU") + (h1 >= 0 ? "+" : "") + h1.ToString("0.##");
            if (e1 == 1 && e7 == 1)
                lignes.Add(string.Format(Textes.T("{0} \u2014 HE TOUTE L'ANN\u00c9E ({1}) \u2014 cas particulier, \u00e0 v\u00e9rifier"), an, hiver));
            else if (e7 == 1)
                lignes.Add(string.Format(Textes.T("{0} \u2014 hiver {1}, \u00e9t\u00e9 TU{2}"), an, hiver,
                           (h1 + e7 >= 0 ? "+" : "") + (h1 + e7).ToString("0.##")));
            else
                lignes.Add(string.Format(Textes.T("{0} \u2014 heure fixe {1} (pas d'heure d'\u00e9t\u00e9)"), an, hiver));
        }

        if (fuseauOk)
        {
            lignes.Add("");
            lignes.Add(Textes.T(" Lecture : le 1er janvier repr\u00e9sente l'hiver, le 1er juillet l'\u00e9t\u00e9 ;"));
            lignes.Add(Textes.T(" les ann\u00e9es de transition exacte (guerre, ajustements) peuvent"));
            lignes.Add(Textes.T(" diff\u00e9rer de quelques mois. Source de v\u00e9rification conseill\u00e9e :"));
            lignes.Add(Textes.T(" M. Gabriel, \u00ab Trait\u00e9 de l'Heure dans le monde \u00bb (La Grande"));
            lignes.Add(Textes.T(" Conjonction), et la base IANA tzdata pour les \u00e9poques modernes."));
        }

        new DirectionsForm(Textes.T("Heures d'\u00e9t\u00e9") + " \u2014 " + fuseau, lignes, true).Show(this);
    }
}
