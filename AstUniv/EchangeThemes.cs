using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace AstUniv;

// Export et import des themes dans un format d'echange portable.
// Deux formats, reconnus a l'extension du fichier :
//   .csv : colonnes separees par des points-virgules, ouvrable dans Excel
//   .json : tableau d'objets, fidele a 100 %, pour echange entre installations
// Regle permanente : l'import ne detruit jamais de donnees ; en cas de
// doublon de nom, une confirmation est demandee theme par theme, et
// l'action par defaut est "garder les deux".
public class ThemeEchange
{
    public string nom { get; set; } = "";
    public int sexe { get; set; }
    public string date { get; set; } = "";
    public string heure { get; set; } = "";
    public int ete { get; set; }
    public double meridien { get; set; }
    public string ville { get; set; } = "";
    public double? latg { get; set; }
    public double? longg { get; set; }
}

public static class EchangeThemes
{
    // ---------- conversions Theme <-> echange ----------

    public static ThemeEchange VersEchange(Theme t)
    {
        return new ThemeEchange
        {
            nom = t.Nom,
            sexe = t.Sexe,
            date = t.Date,
            heure = Db.FractionHeure(t.Heure),
            ete = t.Ete,
            meridien = t.Meridien,
            ville = t.Ville,
            latg = t.LatG,
            longg = t.LongG
        };
    }

    // normalise une date lue dans un fichier d'echange : le format de
    // la base est AAAA-MM-JJ ; on accepte aussi JJ/MM/AAAA (format
    // francais), JJ-MM-AAAA, JJ.MM.AAAA et AAAA/MM/JJ. Une date
    // illisible est conservee telle quelle (aucune donnee perdue).
    static string NormaliseDate(string s)
    {
        s = (s ?? "").Trim();
        if (s == "") return "";
        if (DateTime.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                                   DateTimeStyles.None, out _)) return s;
        string[] formats = { "dd/MM/yyyy", "dd-MM-yyyy", "dd.MM.yyyy", "yyyy/MM/dd" };
        if (DateTime.TryParseExact(s, formats, CultureInfo.InvariantCulture,
                                   DateTimeStyles.None, out DateTime dt))
            return dt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        return s;
    }

    public static Theme VersTheme(ThemeEchange e)
    {
        return new Theme
        {
            Nom = (e.nom ?? "").Trim(),
            Sexe = e.sexe == 1 ? 1 : 0,
            Date = NormaliseDate(e.date),
            Heure = Db.HeureFraction(e.heure ?? ""),
            Ete = e.ete == 1 ? 1 : 0,
            Meridien = e.meridien,
            Ville = (e.ville ?? "").Trim(),
            LatG = e.latg,
            LongG = e.longg
        };
    }

    // ---------- CSV ----------

    static string ChampCsv(string v)
    {
        v = v ?? "";
        if (v.Contains(';') || v.Contains('"') || v.Contains('\n') || v.Contains('\r'))
            return "\"" + v.Replace("\"", "\"\"") + "\"";
        return v;
    }

    public static string VersCsv(List<Theme> themes)
    {
        var sb = new StringBuilder();
        sb.Append("nom;sexe;date;heure;ete;meridien;ville;latg;longg\r\n");
        foreach (var t in themes)
        {
            var e = VersEchange(t);
            sb.Append(ChampCsv(e.nom)).Append(';')
              .Append(e.sexe).Append(';')
              .Append(ChampCsv(e.date)).Append(';')
              .Append(ChampCsv(e.heure)).Append(';')
              .Append(e.ete).Append(';')
              .Append(e.meridien.ToString("0.####", CultureInfo.InvariantCulture)).Append(';')
              .Append(ChampCsv(e.ville)).Append(';')
              .Append(e.latg.HasValue ? e.latg.Value.ToString("0.####", CultureInfo.InvariantCulture) : "").Append(';')
              .Append(e.longg.HasValue ? e.longg.Value.ToString("0.####", CultureInfo.InvariantCulture) : "")
              .Append("\r\n");
        }
        return sb.ToString();
    }

    static List<string> LigneCsv(string ligne)
    {
        var champs = new List<string>();
        var sb = new StringBuilder();
        bool entre = false;
        for (int i = 0; i < ligne.Length; i++)
        {
            char c = ligne[i];
            if (entre)
            {
                if (c == '"')
                {
                    if (i + 1 < ligne.Length && ligne[i + 1] == '"') { sb.Append('"'); i++; }
                    else entre = false;
                }
                else sb.Append(c);
            }
            else if (c == '"') entre = true;
            else if (c == ';') { champs.Add(sb.ToString()); sb.Clear(); }
            else sb.Append(c);
        }
        champs.Add(sb.ToString());
        return champs;
    }

    // lecture d'un texte CSV -> liste de themes.
    // Si la premiere ligne est un en-tete (premier champ "nom"), les
    // colonnes sont reconnues PAR LEUR NOM : l'ordre n'a plus d'importance,
    // une colonne absente vaut la valeur par defaut, une colonne en plus
    // est ignoree. Sans en-tete, l'ordre positionnel
    // nom;sexe;date;heure;ete;meridien;ville;latg;longg est attendu.
    // ignorees = nombre de lignes non exploitables (annonce dans le bilan).
    // nom de colonne reconnu -> index du champ (0..8), sinon -1
    static int IndexColonne(string f)
    {
        switch (f)
        {
            case "nom": return 0;
            case "sexe": return 1;
            case "date": return 2;
            case "heure": return 3;
            case "ete": return 4;
            case "meridien": case "meridie": return 5;
            case "ville": case "lieu": return 6;
            case "latg": case "latitude": return 7;
            case "longg": case "longitude": return 8;
        }
        return -1;
    }

    // la premiere ligne est un en-tete si elle commence par "nom", ou si
    // au moins 3 de ses champs sont des noms de colonnes reconnus et que
    // les colonnes non reconnues sont rares (tolerance : 2 au plus)
    static bool LigneEntete(List<string> c)
    {
        if (c.Count == 0) return false;
        if (c[0].Trim().ToLower() == "nom") return true;
        if (c.Count < 3) return false;
        int reconnus = 0;
        foreach (var f in c) if (IndexColonne(f.Trim().ToLower()) >= 0) reconnus++;
        return reconnus >= 3 && reconnus >= c.Count - 2;
    }

    public static List<Theme> DepuisCsv(string texte, out int ignorees)
    {
        ignorees = 0;
        var liste = new List<Theme>();
        int[] col = null;   // indices des colonnes d'apres l'en-tete (null = positionnel)
        bool enteteVue = false;
        foreach (var ligneBrute in texte.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n'))
        {
            var ligne = ligneBrute.Trim();
            if (ligne == "") continue;
            var c = LigneCsv(ligne);
            if (!enteteVue && LigneEntete(c))
            {
                enteteVue = true;
                col = new int[9];
                for (int i = 0; i < 9; i++) col[i] = -1;
                for (int i = 0; i < c.Count; i++)
                {
                    int k = IndexColonne(c[i].Trim().ToLower());
                    if (k >= 0) col[k] = i;
                }
                continue;
            }
            enteteVue = true;
            string champ(int n) =>
                col != null ? (col[n] >= 0 && col[n] < c.Count ? c[col[n]] : "")
                            : (n < c.Count ? c[n] : "");
            if (col == null && c.Count < 7) { ignorees++; continue; }
            if (champ(0).Trim() == "" || (col != null && champ(2).Trim() == ""))
            { ignorees++; continue; }
            var e = new ThemeEchange
            {
                nom = champ(0),
                sexe = champ(1).Trim() == "1" ? 1 : 0,
                date = champ(2).Trim(),
                heure = champ(3).Trim(),
                ete = champ(4).Trim() == "1" ? 1 : 0,
                meridien = Db.Reel(champ(5)),
                ville = champ(6)
            };
            if (champ(7).Trim() != "") e.latg = Db.Reel(champ(7));
            if (champ(8).Trim() != "") e.longg = Db.Reel(champ(8));
            liste.Add(VersTheme(e));
        }
        return liste;
    }

    // ---------- JSON ----------

    static readonly JsonSerializerOptions JsonOpts = new JsonSerializerOptions
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static string VersJson(List<Theme> themes)
    {
        var liste = new List<ThemeEchange>();
        foreach (var t in themes) liste.Add(VersEchange(t));
        return JsonSerializer.Serialize(liste, JsonOpts);
    }

    public static List<Theme> DepuisJson(string texte, out int ignorees)
    {
        ignorees = 0;
        var liste = new List<Theme>();
        var lue = JsonSerializer.Deserialize<List<ThemeEchange>>(texte);
        if (lue == null) return liste;
        foreach (var e in lue)
        {
            if ((e.nom ?? "").Trim() == "") { ignorees++; continue; }
            liste.Add(VersTheme(e));
        }
        return liste;
    }

    // lecture d'un fichier d'echange, format reconnu a l'extension
    // (ignorees = nombre de lignes/entrees non exploitables)
    public static List<Theme> LitFichier(string chemin, out int ignorees)
    {
        string texte = File.ReadAllText(chemin);
        if (chemin.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            return DepuisJson(texte, out ignorees);
        return DepuisCsv(texte, out ignorees);
    }
}

// ---------- fenetre d'export ----------

public class ExportThemesForm : Form
{
    public ExportThemesForm()
    {
        Text = Textes.T("Exporter les th\u00e8mes");
        ClientSize = new Size(440, 520);
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        FormBorderStyle = FormBorderStyle.FixedDialog;

        var lTitre = new Label { Text = Textes.T("Th\u00e8mes \u00e0 exporter :"), Left = 12, Top = 12, AutoSize = true };
        var liste = new CheckedListBox
        {
            Left = 12, Top = 36, Width = 416, Height = 380,
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            CheckOnClick = true, IntegralHeight = false
        };
        var tous = Db.TousLesThemes();
        if (tous.Count == 0)
        {
            MessageBox.Show(this, Textes.T("Aucun th\u00e8me \u00e0 exporter dans la base."), Textes.T("Exporter"),
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
            Shown += (s, e) => Close();
            return;
        }
        foreach (var t in tous) liste.Items.Add(t.Nom, true);

        var bTous = new Button { Text = Textes.T("Tout cocher"), Left = 12, Top = 470, Width = 100, Height = 30, Anchor = AnchorStyles.Bottom | AnchorStyles.Left };
        var bAucun = new Button { Text = Textes.T("Tout d\u00e9cocher"), Left = 120, Top = 470, Width = 110, Height = 30, Anchor = AnchorStyles.Bottom | AnchorStyles.Left };
        var bOk = new Button { Text = Textes.T("Exporter..."), Left = 326, Top = 470, Width = 102, Height = 30, Anchor = AnchorStyles.Bottom | AnchorStyles.Right };
        var bAn = new Button { Text = Textes.T("Annuler"), Left = 238, Top = 470, Width = 80, Height = 30, Anchor = AnchorStyles.Bottom | AnchorStyles.Right };

        bTous.Click += (s, e) => { for (int i = 0; i < liste.Items.Count; i++) liste.SetItemChecked(i, true); };
        bAucun.Click += (s, e) => { for (int i = 0; i < liste.Items.Count; i++) liste.SetItemChecked(i, false); };
        bOk.Click += (s, e) =>
        {
            if (liste.CheckedIndices.Count == 0)
            {
                MessageBox.Show(this, Textes.T("Cochez au moins un th\u00e8me \u00e0 exporter."), Textes.T("Exporter"),
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            var selection = new List<Theme>();
            foreach (int i in liste.CheckedIndices) selection.Add(tous[i]);
            using (var dlg = new SaveFileDialog
            {
                Title = Textes.T("Exporter les th\u00e8mes"),
                Filter = Textes.T("Fichier CSV (Excel) (*.csv)|*.csv|Fichier JSON (*.json)|*.json"),
                FileName = "themes-" + DateTime.Now.ToString("yyyy-MM-dd") + ".csv"
            })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                try
                {
                    string contenu = dlg.FileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase)
                        ? EchangeThemes.VersJson(selection)
                        : EchangeThemes.VersCsv(selection);
                    // BOM pour que Excel reconnaisse l'UTF-8 (accents corrects)
                    File.WriteAllText(dlg.FileName, contenu, new UTF8Encoding(true));
                    MessageBox.Show(this, string.Format(Textes.T("{0} th\u00e8me(s) export\u00e9(s) dans\r\n{1}"), selection.Count, dlg.FileName),
                                    Textes.T("Exporter"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                    DialogResult = DialogResult.OK;
                    Close();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, Textes.T("Erreur lors de l'\u00e9criture du fichier :\r\n") + ex.Message,
                                    Textes.T("Exporter"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        };
        bAn.Click += (s, e) => Close();

        Controls.Add(lTitre);
        Controls.Add(liste);
        Controls.Add(bTous);
        Controls.Add(bAucun);
        Controls.Add(bOk);
        Controls.Add(bAn);
        AcceptButton = bOk;
        CancelButton = bAn;
    }
}

// ---------- fenetre d'import ----------

public class ImportThemesForm : Form
{
    List<Theme> lues = new List<Theme>();
    int ignoreesLues = 0;   // lignes/entrees non exploitables du dernier fichier lu
    CheckedListBox liste;
    Label lInfo;

    public ImportThemesForm()
    {
        Text = Textes.T("Importer des th\u00e8mes");
        ClientSize = new Size(440, 520);
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = false;
        MinimizeBox = false;
        FormBorderStyle = FormBorderStyle.FixedDialog;

        var bFichier = new Button { Text = Textes.T("Choisir un fichier..."), Left = 12, Top = 12, Width = 180, Height = 30 };
        lInfo = new Label { Left = 202, Top = 20, Width = 226, Height = 20, AutoSize = true,
                            ForeColor = SystemColors.GrayText };
        liste = new CheckedListBox
        {
            Left = 12, Top = 50, Width = 416, Height = 366,
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            CheckOnClick = true, IntegralHeight = false
        };
        var bOk = new Button { Text = Textes.T("Importer"), Left = 308, Top = 470, Width = 120, Height = 30,
                               Anchor = AnchorStyles.Bottom | AnchorStyles.Right, Enabled = false };
        var bAn = new Button { Text = Textes.T("Annuler"), Left = 220, Top = 470, Width = 80, Height = 30,
                               Anchor = AnchorStyles.Bottom | AnchorStyles.Right };

        bFichier.Click += (s, e) => ChargeFichier();
        bOk.Click += (s, e) => { if (Importe()) { DialogResult = DialogResult.OK; Close(); } };
        bAn.Click += (s, e) => Close();

        Controls.Add(bFichier);
        Controls.Add(lInfo);
        Controls.Add(liste);
        Controls.Add(bOk);
        Controls.Add(bAn);
        CancelButton = bAn;

        // ouverture directe de la boite de choix de fichier
        Shown += (s, e) => ChargeFichier();
    }

    void ChargeFichier()
    {
        using (var dlg = new OpenFileDialog
        {
            Title = Textes.T("Importer des th\u00e8mes"),
            Filter = Textes.T("Fichiers d'\u00e9change (*.csv;*.json)|*.csv;*.json|Fichier CSV (Excel) (*.csv)|*.csv|Fichier JSON (*.json)|*.json")
        })
        {
            if (dlg.ShowDialog(this) != DialogResult.OK) return;
            if (liste.Items.Count > 0 && MessageBox.Show(
                    this, Textes.T("Un fichier est d\u00e9j\u00e0 charg\u00e9 : la nouvelle lecture le remplacera. Continuer ?"),
                    Textes.T("Importer"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            try
            {
                lues = EchangeThemes.LitFichier(dlg.FileName, out ignoreesLues);
            }
            catch (Exception ex)
            {
                lues = new List<Theme>();
                ignoreesLues = 0;
                MessageBox.Show(this, Textes.T("Lecture impossible :\r\n") + ex.Message, Textes.T("Importer"),
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            liste.Items.Clear();
            foreach (var t in lues) liste.Items.Add(t.Nom, true);
            lInfo.Text = string.Format(Textes.T("{0} th\u00e8me(s) lu(s)"), lues.Count) +
                (ignoreesLues > 0 ? ", " + string.Format(Textes.T("{0} ligne(s) ignor\u00e9e(s)"), ignoreesLues) : "");
            foreach (Control c in Controls)
                if (c is Button b && b.Text == Textes.T("Importer")) b.Enabled = lues.Count > 0;
        }
    }

    bool Importe()
    {
        if (liste.CheckedIndices.Count == 0)
        {
            MessageBox.Show(this, Textes.T("Cochez au moins un th\u00e8me \u00e0 importer."), Textes.T("Importer"),
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
            return false;
        }
        int ajoutes = 0, remplaces = 0, renommes = 0, ignores = 0;
        foreach (int i in liste.CheckedIndices)
        {
            var t = lues[i];
            if (t.Nom == "") { ignores++; continue; }
            bool existe = Db.ChercheTheme(t.Nom, out _);
            if (existe)
            {
                var rep = MessageBox.Show(this,
                    string.Format(Textes.T("Un th\u00e8me nomm\u00e9 \u00ab {0} \u00bb existe d\u00e9j\u00e0 dans la base.\r\n\r\n"), t.Nom) +
                    Textes.T("Oui \u2013 remplacer l'ancien par celui du fichier\r\n") +
                    Textes.T("Non \u2013 garder les deux (ajout sous un nouveau nom)\r\n") +
                    Textes.T("Annuler \u2013 ignorer ce th\u00e8me"),
                    Textes.T("Doublon"), MessageBoxButtons.YesNoCancel,
                    MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
                if (rep == DialogResult.Cancel) { ignores++; continue; }
                if (rep == DialogResult.No)
                {
                    t.Nom = NomLibre(t.Nom);
                    renommes++;
                }
                else remplaces++;
            }
            else ajoutes++;
            if (!Db.EnregistreTheme(t))
            {
                MessageBox.Show(this, string.Format(Textes.T("Erreur en enregistrant \u00ab {0} \u00bb :\r\n"), t.Nom) + Db.Erreur,
                                Textes.T("Importer"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                ignores++;
            }
        }
        MessageBox.Show(this,
            Textes.T("Import termin\u00e9 :\r\n") +
            "\u2022 " + string.Format(Textes.T("{0} ajout\u00e9(s)"), ajoutes) + "\r\n" +
            "\u2022 " + string.Format(Textes.T("{0} remplac\u00e9(s)"), remplaces) + "\r\n" +
            "\u2022 " + string.Format(Textes.T("{0} gard\u00e9(s) sous un nouveau nom"), renommes) + "\r\n" +
            "\u2022 " + string.Format(Textes.T("{0} ignor\u00e9(s)"), ignores) +
            (ignoreesLues > 0 ? "\r\n\u2022 " + string.Format(Textes.T("{0} ligne(s) illisible(s) dans le fichier"), ignoreesLues) : ""),
            Textes.T("Importer"), MessageBoxButtons.OK, MessageBoxIcon.Information);
        return ajoutes + remplaces + renommes > 0;
    }

    // premier nom libre : "Marie (2)", "Marie (3)"...
    string NomLibre(string nom)
    {
        for (int i = 2; ; i++)
        {
            string c = nom + " (" + i + ")";
            if (!Db.ChercheTheme(c, out _)) return c;
        }
    }
}
