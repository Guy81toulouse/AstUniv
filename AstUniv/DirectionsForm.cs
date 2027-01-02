using System.Globalization;

namespace AstUniv;

// Petit dialogue : annee de debut et annee de fin des directions
// (equivalent de TAsk dans le BCB5).
public class DirAskForm : Form
{
    NumericUpDown nDeb, nFin;
    ComboBox cboCle;

    // cle = true : montre le choix de la cle de calcul des directions
    // symboliques (1 degre = 1 an, pas moyen du Soleil, pas du Soleil
    // de naissance) ; sinon dialogue identique a l'ancien.
    public DirAskForm(int deb, int fin, bool cle = false)
    {
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Text = "Directions";
        ClientSize = new Size(340, cle ? 190 : 130);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = MaximizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9F);

        Controls.Add(new Label { Text = Textes.T("Année de début :"), Left = 20, Top = 20, AutoSize = true });
        nDeb = new NumericUpDown { Left = 160, Top = 16, Width = 90, Minimum = 1500, Maximum = 2500, Value = deb };
        Controls.Add(nDeb);

        Controls.Add(new Label { Text = Textes.T("Année de fin :"), Left = 20, Top = 56, AutoSize = true });
        nFin = new NumericUpDown { Left = 160, Top = 52, Width = 90, Minimum = 1500, Maximum = 2500, Value = fin };
        Controls.Add(nFin);

        if (cle)
        {
            Controls.Add(new Label { Text = Textes.T("Clé de calcul :"), Left = 20, Top = 92, AutoSize = true });
            cboCle = new ComboBox { Left = 160, Top = 88, Width = 170, DropDownStyle = ComboBoxStyle.DropDownList };
            cboCle.Items.Add(Textes.T("1 degré = 1 an"));
            cboCle.Items.Add(Textes.T("Pas moyen du Soleil (Naibod)"));
            cboCle.Items.Add(Textes.T("Pas du Soleil de naissance"));
            cboCle.SelectedIndex = 0;
            Controls.Add(cboCle);
        }

        var bOk = new Button { Text = "OK", Left = 110, Top = cle ? 150 : 90, Width = 80, DialogResult = DialogResult.OK };
        var bAnn = new Button { Text = Textes.T("Annuler"), Left = 200, Top = cle ? 150 : 90, Width = 80, DialogResult = DialogResult.Cancel };
        Controls.Add(bOk);
        Controls.Add(bAnn);
        AcceptButton = bOk;
        CancelButton = bAnn;
    }

    public int Debut => (int)nDeb.Value;
    public int Fin => (int)nFin.Value;
    public int Cle => cboCle == null ? 0 : Math.Max(0, cboCle.SelectedIndex);
}

// Fenetre des directions : liste des evenements tries par age, affiches
// en AGE + ANNEE (pas de jour/mois, precision volontairement limitée),
// comme demande par l'utilisateur.
public class DirectionsForm : Form
{
    // largeur utile de la fenetre en caracteres Consolas 10 (543 px / 7,33 px)
    const int LargFiche = 72;

    // retour a la ligne d'une chaine trop longue, aux mots entiers, avec
    // retrait de 4 espaces sur les lignes de suite (meme presentation
    // que la fiche vedique)
    static string CoupeLigne(string ligne) => Coupe(ligne, LargFiche);

    // version partagee : les autres fenetres de texte passent leur propre
    // largeur utile (fiche vedique et theme chinois : 66 caracteres)
    public static string Coupe(string ligne, int max)
    {
        if (ligne.Length <= max) return ligne;
        var res = new List<string>();
        var mots = ligne.Split(' ').Where(m => m != "").ToArray();
        string cur = "";
        foreach (var m in mots)
        {
            if (cur.Length == 0) cur = m;
            else if (cur.Length + 1 + m.Length <= max) cur += " " + m;
            else { res.Add(cur); cur = "    " + m; }
        }
        if (cur.Length > 0) res.Add(cur);
        return string.Join("\r\n", res);
    }

    public DirectionsForm(string titre, List<string> lignes)
        : this(titre, lignes, false) { }

    // marquer : variante RichTextBox ou les lignes de titre (commencant
    // par le filet) et la ligne de valeur qui les suit (les 4 piliers
    // du destin) apparaissent en gras souligne ; impression Ctrl+P et
    // zoom Ctrl+molette comme la version simple.
    public DirectionsForm(string titre, List<string> lignes, bool marquer)
    {
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Text = titre;
        ClientSize = new Size(560, 620);
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Color.White;

        // TextBox multiligne (et non ListBox) : permet Ctrl+A puis Ctrl+C
        // pour recopier tout l'affichage dans un autre document (Ctrl+V) ;
        // RichTextBox quand des lignes doivent etre surlignees
        TextBoxBase texte = marquer ? new RichTextBox() : new TextBox();
        texte.Dock = DockStyle.Fill;
        texte.Multiline = true;
        // modifiable (sans sauvegarde) : l'astrologue peut annoter la fiche,
        // a recopier (Ctrl+C) ou imprimer (Ctrl+P) avant de fermer
        texte.TabStop = false;
        texte.Font = new Font("Consolas", 10F);
        texte.BackColor = Color.White;
        // plus aucune coupure de phrases dans les deux variantes : les
        // lignes longues passent a la ligne toutes seules (WordWrap),
        // demande de l'utilisateur (anciennement : coupe a 72 caracteres
        // dans la variante simple)
        texte.Text = string.Join(Environment.NewLine, lignes);
        if (texte is TextBox tb)
        {
            tb.WordWrap = true;
            tb.ScrollBars = ScrollBars.Vertical;
        }
        if (texte is RichTextBox rb)
        {
            rb.ScrollBars = RichTextBoxScrollBars.Vertical;
            rb.BorderStyle = BorderStyle.None;
        }
        Controls.Add(texte);
        // pas de selection automatique a l'ouverture : le focus reste
        // sur la fenetre et le texte s'affiche non selectionne ; il
        // reste copiable au clic (Ctrl+A puis Ctrl+C)
        ZoomTexte.Branche(texte);
        texte.TabStop = false;
        texte.SelectionStart = texte.TextLength;
        texte.SelectionLength = 0;
        if (marquer)
        {
            MarquerLignes((RichTextBox)texte);
            // le changement de police du zoom remet les caracteres au
            // style de base : on re-applique le gras souligne apres coup
            texte.MouseWheel += (s, e) =>
                BeginInvoke(() => MarquerLignes((RichTextBox)texte));
        }
        Shown += (s, e) => texte.Select(0, 0);
        // Ctrl+P : impression du texte affiche
        KeyPreview = true;
        KeyDown += (s, e) =>
        {
            if (e.Control && e.KeyCode == Keys.P)
            {
                e.Handled = true;
                ImpressionTexte.Imprimer(this, Text, texte.Text, texte.Font);
            }
        };
    }

    // gras + souligne des titres (lignes commençant par le filet) et de
    // la ligne de valeur qui les suit ; conserve apres chaque zoom.
    // Important : on découpe le texte sur les retours à la ligne réels
    // (caractères \n) et non sur les lignes affichées —
    // GetFirstCharIndexFromLine compte les lignes VISUELLES, donc le
    // retour à la ligne automatique décalait tout le marquage dès
    // qu'un paragraphe long se repliait sur plusieurs lignes (mots
    // colorés ou soulignés sans raison au milieu d'un texte). On
    // applique aussi un retrait suspendu : les continuations du retour
    // à la ligne automatique s'alignent sous le texte (après les deux
    // espaces) au lieu de revenir au bord gauche, ce qui évitait des
    // sauts de ligne qui paraissaient inutiles.
    public static void MarquerLignes(RichTextBox texte)
    {
        // Découpage en lignes logiques, avec les positions comptées en
        // unités du contrôle (EM_EXSETSEL) : RichEdit compte UN seul
        // caractère par fin de ligne, mais la propriété Text renvoie
        // "\r\n" (deux caractères) tant que le contrôle n'est pas créé,
        // puis "\n" seulement après. Compter directement depuis Text
        // décalait donc le marquage d'un caractère par ligne située
        // au-dessus — le soulignement commençait au milieu des phrases,
        // de pire en pire vers le bas de la fiche.
        string brut = texte.Text;
        var debuts = new List<int>();
        var lignes = new List<string>();
        int pos = 0;        // position en unités du contrôle
        int curseur = 0;    // curseur dans la chaîne renvoyée par Text
        while (curseur <= brut.Length)
        {
            int fin = brut.IndexOf('\n', curseur);
            string lig = fin < 0 ? brut[curseur..] : brut[curseur..fin];
            if (lig.EndsWith("\r")) lig = lig[..^1];
            debuts.Add(pos);
            lignes.Add(lig);
            pos += lig.Length + 1;   // la fin de ligne compte pour UN caractère
            if (fin < 0) break;
            curseur = fin + 1;
        }

        bool attendValeur = false;
        using var fMarque = new Font(texte.Font, FontStyle.Bold | FontStyle.Underline);
        int retrait = TextRenderer.MeasureText("  ", texte.Font).Width;
        for (int i = 0; i < lignes.Count; i++)
        {
            string lig = lignes[i];
            bool marque;
            if (lig.StartsWith("\u2500\u2500"))
            { marque = true; attendValeur = true; }
            else if (attendValeur && lig.StartsWith("  ") && lig.Trim().Length > 0)
            { marque = true; attendValeur = false; }
            else
            { marque = false; if (lig.Trim().Length > 0) attendValeur = false; }

            // retrait suspendu : toutes les lignes de texte en retrait
            // alignent leurs continuations sous le texte
            texte.SelectionStart = debuts[i];
            texte.SelectionLength = lig.Length;
            if (lig.StartsWith("  ") && lig.Trim().Length > 0)
                texte.SelectionHangingIndent = retrait;
            if (!marque) continue;
            texte.SelectionFont = (Font)fMarque.Clone();
            texte.SelectionColor = Color.FromArgb(96, 64, 20);
        }
        texte.SelectionStart = texte.TextLength;
        texte.SelectionLength = 0;
    }
}

// Petit dialogue : annee et lieu de domification (revolution solaire),
// equivalent du UAsk du BCB5 qui prenait l'annee et le lieu anniversaire.
public class SolaireForm : Form
{
    NumericUpDown n;
    TextBox edLieu;
    ComboBox cbMois;
    bool avecMois;
    double latChoisi = 999, lonChoisi = 999;

    public SolaireForm(int anneeDefaut, string villeDefaut, bool avecLieu = true,
                       bool avecMois = false, Lieu lieuDefaut = null)
    {
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        this.avecMois = avecMois;
        Text = Textes.T("Révolution");
        AutoScaleMode = AutoScaleMode.Dpi;   // bouton jamais tronque en haute resolution
        ClientSize = new Size(avecLieu ? 560 : (avecMois ? 400 : 300),
                              (avecLieu && avecMois) ? 172
                                          : (avecLieu || avecMois) ? 140 : 108);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MinimizeBox = MaximizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9F);

        Controls.Add(new Label { Text = Textes.T("Année :"), Left = 20, Top = 20, AutoSize = true });
        n = new NumericUpDown { Left = 150, Top = 16, Width = 90, Minimum = 1500, Maximum = 2500, Value = anneeDefaut };
        Controls.Add(n);

        int topBtn = 92;
        string[] nomsMois = { "janvier", "février", "mars", "avril", "mai", "juin",
                              "juillet", "août", "septembre", "octobre", "novembre", "décembre" };
        if (avecLieu && avecMois)
        {
            // revolution lunaire : le mois ET le lieu de domification
            // (par defaut le lieu de naissance, comme pour la solaire)
            Controls.Add(new Label { Text = Textes.T("Mois :"), Left = 20, Top = 52, AutoSize = true });
            cbMois = new ComboBox { Left = 150, Top = 48, Width = 210, DropDownStyle = ComboBoxStyle.DropDownList };
            foreach (string m in nomsMois) cbMois.Items.Add(Textes.T(m));
            cbMois.SelectedIndex = DateTime.Now.Month - 1;
            Controls.Add(cbMois);

            Controls.Add(new Label { Text = Textes.T("Lieu (domification) :"), Left = 20, Top = 84, AutoSize = true });
            edLieu = new TextBox { Left = 150, Top = 80, Width = 210 };
            if (lieuDefaut != null)
            {
                edLieu.Text = lieuDefaut.Ville;
                latChoisi = lieuDefaut.Latitude;
                lonChoisi = lieuDefaut.Longitude;
            }
            else if (!string.IsNullOrEmpty(villeDefaut)) edLieu.Text = villeDefaut;
            Controls.Add(edLieu);

            var bRech2 = new Button { Text = Textes.T("Rechercher en ligne..."), Left = 375, Top = 79, Width = 170, Height = 23 };
            bRech2.Click += (s2, e2) =>
            {
                using (var dlg = new RechercheLieu())
                {
                    if (dlg.ShowDialog(this) != DialogResult.OK || !dlg.Choisi) return;
                    edLieu.Text = dlg.Ville;
                    latChoisi = dlg.Latitude;
                    lonChoisi = dlg.Longitude;
                }
            };
            Controls.Add(bRech2);
            topBtn = 124;
        }
        else if (avecLieu)
        {
            Controls.Add(new Label { Text = Textes.T("Lieu (domification) :"), Left = 20, Top = 52, AutoSize = true });
            edLieu = new TextBox { Left = 150, Top = 48, Width = 210 };
            if (lieuDefaut != null)
            {
                // lieu du theme par defaut : nom et coordonnees enregistres
                // avec le theme (theme autonome)
                edLieu.Text = lieuDefaut.Ville;
                latChoisi = lieuDefaut.Latitude;
                lonChoisi = lieuDefaut.Longitude;
            }
            else if (!string.IsNullOrEmpty(villeDefaut)) edLieu.Text = villeDefaut;
            Controls.Add(edLieu);

            // recherche en ligne du lieu de domification : remplit le nom
            // et les coordonnees utilisees pour la revolution
            var bRech = new Button { Text = Textes.T("Rechercher en ligne..."), Left = 375, Top = 47, Width = 170, Height = 23 };
            bRech.Click += (s2, e2) =>
            {
                using (var dlg = new RechercheLieu())
                {
                    if (dlg.ShowDialog(this) != DialogResult.OK || !dlg.Choisi) return;
                    edLieu.Text = dlg.Ville;
                    latChoisi = dlg.Latitude;
                    lonChoisi = dlg.Longitude;
                }
            };
            Controls.Add(bRech);
        }
        else if (avecMois)
        {
            Controls.Add(new Label { Text = Textes.T("Mois :"), Left = 20, Top = 52, AutoSize = true });
            cbMois = new ComboBox { Left = 150, Top = 48, Width = 210, DropDownStyle = ComboBoxStyle.DropDownList };
            foreach (string m in nomsMois) cbMois.Items.Add(Textes.T(m));
            cbMois.SelectedIndex = DateTime.Now.Month - 1;
            Controls.Add(cbMois);
        }
        else topBtn = 60;

        var bOk = new Button { Text = "OK", Left = 100, Top = topBtn, Width = 80, DialogResult = DialogResult.OK };
        var bAnn = new Button { Text = Textes.T("Annuler"), Left = 190, Top = topBtn, Width = 80, DialogResult = DialogResult.Cancel };
        Controls.Add(bOk);
        Controls.Add(bAnn);
        AcceptButton = bOk;
        CancelButton = bAnn;
    }

    public int Annee => (int)n.Value;
    public int Mois => cbMois != null && cbMois.SelectedIndex >= 0 ? cbMois.SelectedIndex + 1
                                                                   : DateTime.Now.Month;
    public string Ville => edLieu != null ? edLieu.Text.Trim() : "";

    // coordonnees du lieu de domification (999 = non determinees)
    public double Lat => latChoisi;
    public double Lon => lonChoisi;
}
