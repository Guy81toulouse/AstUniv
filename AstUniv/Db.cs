using System.Globalization;
using Microsoft.Data.Sqlite;

namespace AstUniv;

// Couche d'acces a la base SQLite AstUnivDB.db (meme structure que l'application BCB5).
// Conventions (voir MIGRATION.md §10) :
//   themes.meridien = heures, est positif (France +1, pre-1940 : 0)
//   themes.latg / longg : coordonnees enregistrees avec le theme.
//   L'ancienne table lieux est obsolete : le programme ne la lit plus
//   ni ne l'ecrit (elle reste physiquement dans la base, intacte).
public class Theme
{
    public string Nom = "";
    public int Sexe;            // 0 = né, 1 = née
    public string Date = "";    // AAAA-MM-JJ
    public double Heure;        // fraction de jour (0..1)
    public int Ete;             // 1 = heure d'été
    public double Meridien;     // heures, est positif
    public string Ville = "";
    public double? LatG;        // latitude enregistree avec le theme (degres, +Nord) ; null = ancien theme
    public double? LongG;       // longitude enregistree avec le theme (degres, +Est) ; null = ancien theme
    public int? AnneeMere;      // annee de naissance de la mere (parkha natal de Berzin) ; null = inconnue
}

public class Lieu
{
    public string Ville = "";
    public double Meridien;     // degrés, ouest positif
    public double Latitude;
    public double Longitude;    // est positif
}

public static class Db
{
    static SqliteConnection co;
    public static string Erreur = "";
    public static string Chemin = "";

    // noms réels des colonnes, détectés par PRAGMA (la base peut avoir des
    // variantes : meridie, Ville/ville...)
    static string cNom, cSexe, cDate, cHeure, cEte, cMeridien, cVilleTh;
    // theme autonome : coordonnees enregistrees avec le theme
    static string cLatG = "latg", cLongG = "longg";
    // annee de naissance de la mere (parkha natal de Berzin)
    static string cAnMere = "anneemere";

    public static bool Ouvre(string chemin, bool creerSansDemander = false)
    {
        Erreur = "";
        try
        {
            Chemin = chemin;
            var b = new SqliteConnectionStringBuilder { DataSource = chemin };
            co = new SqliteConnection(b.ToString());
            co.Open();

            // --- table themes ---
            var cols = Colonnes("themes");
            if (cols.Count == 0)
            {
                // fichier SQLite valide mais sans table themes : ce n'est
                // probablement pas une base Astro2026 -> demander avant
                // de modifier le fichier (jamais de modification sans
                // accord), sauf creation explicite d'une base neuve
                if (!creerSansDemander)
                {
                    var rep = MessageBox.Show(
                        Textes.T("Ce fichier n\u2019est pas une base AstUniv\n")
                        + Textes.T("(table \u00ab themes \u00bb absente).\n\n")
                        + Textes.T("Cr\u00e9er une table \u00ab themes \u00bb vide dans ce fichier ?\n")
                        + Textes.T("(Non : abandonner, rien n\u2019est modifi\u00e9.)"),
                        Textes.T("Base de donn\u00e9es"), MessageBoxButtons.YesNo,
                        MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2);
                    if (rep != DialogResult.Yes)
                    {
                        Erreur = Textes.T("Ouverture annul\u00e9e : table \u00ab themes \u00bb absente (rien n'a \u00e9t\u00e9 modifi\u00e9).");
                        co.Dispose();
                        Chemin = "";
                        return false;
                    }
                }
                Exec("CREATE TABLE IF NOT EXISTS themes (nom TEXT PRIMARY KEY, sexe INTEGER, " +
                     "date TEXT, heure TEXT, ete INTEGER, meridien REAL, Ville TEXT)");
                cols = Colonnes("themes");
            }
            cNom      = Cherche(cols, "nom", "field1") ?? "nom";
            cSexe     = Cherche(cols, "sexe") ?? "sexe";
            cDate     = Cherche(cols, "date") ?? "date";
            cHeure    = Cherche(cols, "heure") ?? "heure";
            cEte      = Cherche(cols, "ete") ?? "ete";
            cMeridien = Cherche(cols, "meridien", "meridie") ?? "meridien";
            cVilleTh  = Cherche(cols, "Ville", "ville") ?? "Ville";

            // theme autonome : colonnes ajoutees a la volee (retrocompatible,
            // les anciennes bases gardent toutes leurs donnees)
            if (Cherche(cols, "latg") == null) Exec("ALTER TABLE themes ADD COLUMN latg TEXT");
            if (Cherche(cols, "longg") == null) Exec("ALTER TABLE themes ADD COLUMN longg TEXT");
            if (Cherche(cols, "anneemere") == null)
                Exec("ALTER TABLE themes ADD COLUMN " + cAnMere + " INTEGER");

            // L'ancienne table lieux est obsolete : aucune creation,
            // aucune lecture, aucune ecriture, aucune suppression.
            return true;
        }
        catch (Exception ex) { Erreur = ex.Message; return false; }
    }

    static List<string> Colonnes(string table)
    {
        var liste = new List<string>();
        using (var cmd = co.CreateCommand())
        {
            cmd.CommandText = "PRAGMA table_info(" + table + ")";
            using (var rd = cmd.ExecuteReader())
                while (rd.Read()) liste.Add(rd.GetString(1));
        }
        return liste;
    }

    static string Cherche(List<string> cols, params string[] candidats)
    {
        foreach (string c in candidats)
            foreach (string col in cols)
                if (string.Equals(col, c, StringComparison.OrdinalIgnoreCase)) return col;
        return null;
    }

    static void Exec(string sql)
    {
        using (var cmd = co.CreateCommand())
        {
            cmd.CommandText = sql;
            cmd.ExecuteNonQuery();
        }
    }

    static int Ent(object o)
    {
        if (o == null || o is DBNull) return 0;
        return Convert.ToInt32(o);
    }

    static string Str(object o)
    {
        return (o == null || o is DBNull) ? "" : Convert.ToString(o);
    }

    // entier ou null : distingue un champ vide/NULL d'une valeur
    static int? EntNul(object o)
    {
        if (o == null || o is DBNull) return null;
        return Convert.ToInt32(o);
    }

    // ---------- utilitaires de conversion ----------

    public static double Reel(string s)
    {
        s = (s ?? "").Trim().Replace(',', '.');
        double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out double v);
        return v;
    }

    // reel ou null : distingue un champ vide/NULL de la valeur 0
    // (0.0 est une valeur valide, notamment le meridien)
    static double? ReelNul(object o)
    {
        if (o == null || o is DBNull) return null;
        string s = Convert.ToString(o);
        if (s == null || s.Trim() == "") return null;
        double v = Reel(s);
        return double.IsNaN(v) ? (double?)null : v;
    }

    public static double HeureFraction(string s)   // "HH:MM[:SS]" -> fraction de jour
    {
        s = (s ?? "").Trim();
        if (s == "") return 0.5;
        string[] p = s.Split(':');
        double h = Reel(p[0]);
        double m = p.Length > 1 ? Reel(p[1]) : 0;
        double sec = p.Length > 2 ? Reel(p[2]) : 0;
        return (h + m / 60.0 + sec / 3600.0) / 24.0;
    }

    public static string FractionHeure(double f)   // fraction de jour -> "HH:MM:SS"
    {
        f -= Math.Floor(f);
        double tot = f * 24.0;
        int h = (int)tot;
        int m = (int)((tot - h) * 60.0);
        int sec = (int)(((tot - h) * 60.0 - m) * 60.0);
        return string.Format("{0:00}:{1:00}:{2:00}", h, m, sec);
    }

    // ---------- themes ----------

    public static List<string> ListeThemes()
    {
        var liste = new List<string>();
        Erreur = "";
        try
        {
            using (var cmd = co.CreateCommand())
            {
                cmd.CommandText = "SELECT \"" + cNom + "\" FROM themes ORDER BY 1";
                using (var rd = cmd.ExecuteReader())
                    while (rd.Read()) liste.Add(rd.GetString(0));
            }
        }
        catch (Exception ex) { Erreur = ex.Message; }
        return liste;
    }

    // tous les themes avec tous leurs champs (export)
    public static List<Theme> TousLesThemes()
    {
        var liste = new List<Theme>();
        Erreur = "";
        try
        {
            using (var cmd = co.CreateCommand())
            {
                cmd.CommandText = "SELECT \"" + cNom + "\", \"" + cSexe + "\", \"" + cDate +
                                  "\", \"" + cHeure + "\", \"" + cEte + "\", \"" + cMeridien +
                                  "\", \"" + cVilleTh + "\", \"" + cLatG + "\", \"" + cLongG +
                                  "\", \"" + cAnMere + "\" FROM themes ORDER BY 1";
                using (var rd = cmd.ExecuteReader())
                    while (rd.Read())
                        liste.Add(new Theme
                        {
                            Nom = Str(rd.GetValue(0)),
                            Sexe = Ent(rd.GetValue(1)),
                            Date = Str(rd.GetValue(2)),
                            Heure = HeureFraction(Str(rd.GetValue(3))),
                            Ete = Ent(rd.GetValue(4)),
                            Meridien = Reel(Str(rd.GetValue(5))),
                            Ville = Str(rd.GetValue(6)).Trim(),
                            LatG = ReelNul(rd.GetValue(7)),
                            LongG = ReelNul(rd.GetValue(8)),
                            AnneeMere = EntNul(rd.GetValue(9))
                        });
            }
        }
        catch (Exception ex) { Erreur = ex.Message; }
        return liste;
    }

    public static bool ChercheTheme(string nom, out Theme th)
    {
        th = new Theme();
        Erreur = "";
        try
        {
            using (var cmd = co.CreateCommand())
            {
                cmd.CommandText = "SELECT \"" + cSexe + "\", \"" + cDate + "\", \"" + cHeure +
                                  "\", \"" + cEte + "\", \"" + cMeridien + "\", \"" + cVilleTh +
                                  "\", \"" + cLatG + "\", \"" + cLongG + "\", \"" + cAnMere +
                                  "\" FROM themes WHERE \"" + cNom + "\" = @n";
                cmd.Parameters.AddWithValue("@n", nom);
                using (var rd = cmd.ExecuteReader())
                {
                    if (!rd.Read()) return false;
                    th.Nom = nom;
                    th.Sexe = Ent(rd.GetValue(0));
                    th.Date = Str(rd.GetValue(1));
                    th.Heure = HeureFraction(Str(rd.GetValue(2)));
                    th.Ete = Ent(rd.GetValue(3));
                    th.Meridien = Reel(Str(rd.GetValue(4)));
                    th.Ville = Str(rd.GetValue(5)).Trim();
                    th.LatG = ReelNul(rd.GetValue(6));
                    th.LongG = ReelNul(rd.GetValue(7));
                    th.AnneeMere = EntNul(rd.GetValue(8));
                    return true;
                }
            }
        }
        catch (Exception ex) { Erreur = ex.Message; return false; }
    }

    public static bool EnregistreTheme(Theme th)
    {
        Erreur = "";
        try
        {
            using (var cmd = co.CreateCommand())
            {
                cmd.CommandText = "INSERT OR REPLACE INTO themes (\"" + cNom + "\", \"" + cSexe +
                                  "\", \"" + cDate + "\", \"" + cVilleTh + "\", \"" + cHeure +
                                  "\", \"" + cEte + "\", \"" + cMeridien + "\", \"" + cLatG +
                                  "\", \"" + cLongG + "\", \"" + cAnMere +
                                  "\") VALUES (@n, @s, @d, @v, @h, @e, @m, @lg, @lo, @am)";
                cmd.Parameters.AddWithValue("@n", th.Nom);
                cmd.Parameters.AddWithValue("@s", th.Sexe == 0 ? 0 : 1);
                cmd.Parameters.AddWithValue("@d", th.Date);
                cmd.Parameters.AddWithValue("@v", th.Ville);
                cmd.Parameters.AddWithValue("@h", FractionHeure(th.Heure));
                cmd.Parameters.AddWithValue("@e", th.Ete == 0 ? 0 : 1);
                cmd.Parameters.AddWithValue("@m", th.Meridien);
                cmd.Parameters.AddWithValue("@lg", th.LatG.HasValue
                    ? (object)th.LatG.Value.ToString("0.####", CultureInfo.InvariantCulture)
                    : DBNull.Value);
                cmd.Parameters.AddWithValue("@lo", th.LongG.HasValue
                    ? (object)th.LongG.Value.ToString("0.####", CultureInfo.InvariantCulture)
                    : DBNull.Value);
                cmd.Parameters.AddWithValue("@am", th.AnneeMere.HasValue
                    ? (object)th.AnneeMere.Value : DBNull.Value);
                cmd.ExecuteNonQuery();
            }
            return true;
        }
        catch (Exception ex) { Erreur = ex.Message; return false; }
    }

    // memorise l'annee de naissance de la mere d'un theme (parkha natal
    // de Berzin) : UPDATE cible, aucune autre donnee n'est touchee ;
    // renvoie false si le theme n'existe pas dans la base
    public static bool EnregistreAnneeMere(string nom, int annee)
    {
        Erreur = "";
        try
        {
            using (var cmd = co.CreateCommand())
            {
                cmd.CommandText = "UPDATE themes SET \"" + cAnMere +
                                  "\" = @a WHERE \"" + cNom + "\" = @n";
                cmd.Parameters.AddWithValue("@a", annee);
                cmd.Parameters.AddWithValue("@n", nom);
                return cmd.ExecuteNonQuery() > 0;
            }
        }
        catch (Exception ex) { Erreur = ex.Message; return false; }
    }

    public static bool SupprimeTheme(string nom)
    {
        Erreur = "";
        try
        {
            using (var cmd = co.CreateCommand())
            {
                cmd.CommandText = "DELETE FROM themes WHERE \"" + cNom + "\" = @n";
                cmd.Parameters.AddWithValue("@n", nom);
                cmd.ExecuteNonQuery();
            }
            return true;
        }
        catch (Exception ex) { Erreur = ex.Message; return false; }
    }

    // ---------- lieu du theme ----------

    // lieu d'un theme : coordonnees enregistrees avec le theme (theme
    // autonome). L'ancienne table lieux n'est plus utilisee ; elle reste
    // dans la base mais le programme ne la lit ni ne l'ecrit.
    public static Lieu LieuDuTheme(Theme th)
    {
        if (th == null) return null;
        if (th.LatG.HasValue && th.LongG.HasValue)
            return new Lieu { Ville = th.Ville, Latitude = th.LatG.Value, Longitude = th.LongG.Value };
        return null;
    }

    // ---------- sauvegarde ----------

    // sauvegarde de securite de la base (API de sauvegarde SQLite :
    // copie coherente meme pendant une session). Ne modifie jamais la
    // base elle-meme : seule la copie est creee/renouvelee.
    public static bool Sauvegarde(string cheminDestination)
    {
        Erreur = "";
        try
        {
            using var dest = new SqliteConnection(
                new SqliteConnectionStringBuilder { DataSource = cheminDestination }.ToString());
            dest.Open();
            co.BackupDatabase(dest);
            return true;
        }
        catch (Exception ex) { Erreur = ex.Message; return false; }
    }
}
