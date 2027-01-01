namespace AstUniv;

// compatibilite de couple (bag rtsis) : selection de deux themes de la
// base (homme / femme), calcul des deux themes nataux, puis rapport
// copiable (DirectionsForm). Protocole tibastro.be / Berzin : relation
// des elements et des animaux, cinq forces (Sok, Lungta pour l'homme ;
// Lus, Wangtang pour la femme), bilan favorable / defavorable.
public class BagRtsisForm : Form
{
    ComboBox cbPartner;
    string nomFixe;             // theme demandeur (fixe d'un cote)
    bool hommeDemandeur;        // vrai = le demandeur est l'homme (marie)

    // le theme demandeur occupe deja un des deux cotes : si c'est un
    // homme, on choisit seulement la femme (epouse) ; si c'est une
    // femme, on choisit seulement l'homme (marie)
    public BagRtsisForm(Theme thDemandeur)
    {
        bool homme = thDemandeur == null || thDemandeur.Sexe == 0;
        hommeDemandeur = homme;
        nomFixe = thDemandeur != null ? thDemandeur.Nom : "";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Text = "Bag rtsis \u2014 compatibilit\u00e9 de couple";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(410, 116);   // place pour les boutons en bas

        var l1 = new Label
        {
            Text = homme ? "Homme (mari\u00e9) : " + nomFixe
                         : "Femme (\u00e9pouse) : " + nomFixe,
            Left = 12, Top = 15, AutoSize = true,
            Font = new Font(Font, FontStyle.Bold)
        };
        var l2 = new Label
        {
            Text = homme ? "Femme (\u00e9pouse) :" : "Homme (mari\u00e9) :",
            Left = 12, Top = 48, AutoSize = true
        };
        cbPartner = new ComboBox { Left = 140, Top = 45, Width = 250,
                                   DropDownStyle = ComboBoxStyle.DropDownList };
        var noms = Db.ListeThemes().ToArray();
        cbPartner.Items.AddRange(noms);
        int def = Array.IndexOf(noms, nomFixe);
        if (noms.Length > (def == 0 ? 1 : 0))
            cbPartner.SelectedIndex = def == 0 ? 1 : 0;

        var bOk = new Button { Text = "Calculer", Left = 140, Top = 80, Width = 115 };
        bOk.Click += (s, e) => Calculer();
        var bAn = new Button { Text = "Annuler", Left = 275, Top = 80, Width = 115, DialogResult = DialogResult.Cancel };
        bAn.Click += (s, e) => Close();
        AcceptButton = bOk;
        CancelButton = bAn;

        Controls.Add(l1);
        Controls.Add(l2); Controls.Add(cbPartner);
        Controls.Add(bOk); Controls.Add(bAn);
    }

    void Calculer()
    {
        if (cbPartner.SelectedItem == null) return;
        string nomPartner = cbPartner.SelectedItem.ToString();
        // le demandeur occupe son cote, le partenaire l'autre
        string nomH = hommeDemandeur ? nomFixe : nomPartner;
        string nomF = hommeDemandeur ? nomPartner : nomFixe;
        if (nomH == nomF)
        {
            MessageBox.Show(this, "Choisissez deux th\u00e8mes diff\u00e9rents.", "Bag rtsis");
            return;
        }
        var cH = CarteDepuisDb(nomH);
        var cF = CarteDepuisDb(nomF);
        if (cH == null || cF == null)
        {
            MessageBox.Show(this, "Lieu introuvable dans la base pour un des th\u00e8mes.", "Bag rtsis");
            return;
        }
        if (!cH.Ok || !cF.Ok)
        {
            MessageBox.Show(this, "Th\u00e8me indisponible : " + (!cH.Ok ? cH.Erreur : cF.Erreur), "Bag rtsis");
            return;
        }
        var rapport = new DirectionsForm("Bag rtsis \u2014 " + nomH + " / " + nomF,
                                         Calcul.BagRtsis(cH, cF, nomH, nomF));
        rapport.Show(Owner);   // proprietaire = fenetre du theme (sinon aucun)
        Close();
    }

    static Carte CarteDepuisDb(string nom)
    {
        if (!Db.ChercheTheme(nom, out Theme th)) return null;
        var lieu = Db.LieuDuTheme(th);
        if (lieu == null) return null;
        return Calcul.ThemeNatal(th, lieu);
    }
}
