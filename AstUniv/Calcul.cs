using System.Globalization;
using System.Text;

namespace AstUniv;

// Calculs astrologiques : positions planetaires et maisons.
// Repli automatique sur l'ephemeride de Moshier (SEFLG_MOSEPH) si les
// fichiers d'ephemeride .se1 sont absents.
public class Carte
{
    public bool Ok;
    public string Erreur = "";
    public double[] Lon = new double[10];    // longitudes ecliptiques (degres, 0 = Bélier)
    public double[] Vit = new double[10];    // vitesses (degres/jour)
    public bool[] Retro = new bool[10];
    public double[] Cusps = new double[13];  // cusps 1..12
    public double Asc, Mc;
    public double PartFortune;             // Part de Fortune (roue seulement)
    public bool HasPartFortune;
    public double Lat, LonGeo;
    public bool Sud;                           // naissance dans l'hemisphere sud (latitude < 0)
    public double Tjd;
    public double Ayanamsa;                  // > 0 en zodiaque sideral
    public List<Corps> Extra = new List<Corps>();  // noeuds, Lilith, asteroides, etoiles
    public List<string> Notes = new List<string>(); // messages d'information (ex. etoiles non trouvees)
}

// Corps supplementaire affichable sur la roue.
// Genre : 0 = noeud lunaire, 1 = Lilith, 2 = asteroide, 3 = etoile fixe,
//         4 = position actuelle (transit affiche sur le pourtour).
public struct Corps
{
    public string Nom, Glyphe;
    public double Lon, Vit;
    public bool Retro;
    public int Genre;

    // Affichage seulement : les noeuds lunaires sont toujours retrogrades,
    // sans marque R. Le noeud des positions actuelles porte Genre = 4,
    // d'ou le test de son glyphe. La valeur Retro reste intacte pour les calculs.
    public bool RetroAffiche => Retro && Genre != 0 && Glyphe != "☊" && Glyphe != "☋";
}

public static class Calcul
{
    public static readonly string[] NomsPlanetes =
        { "Soleil", "Lune", "Mercure", "Vénus", "Mars", "Jupiter", "Saturne", "Uranus", "Neptune", "Pluton" };

    public static readonly string[] GlyphesPlanetes =
        { "☉", "☽", "☿", "♀", "♂", "♃", "♄", "♅", "♆", "♇" };

    public static readonly string[] NomsSignes =
        { "Bélier", "Taureau", "Gémeaux", "Cancer", "Lion", "Vierge",
          "Balance", "Scorpion", "Sagittaire", "Capricorne", "Verseau", "Poissons" };

    public static readonly string[] GlyphesAspects =
        { "\u260c", "\u26b9", "\u25a1", "\u25b3", "\u260d",
          "\u26ba", "\u2220", "Q", "\u2220", "Q", "\u26bb" };   // majeurs puis mineurs

    public static readonly string[] GlyphesSignes =
        { "♈", "♉", "♊", "♋", "♌", "♍", "♎", "♏", "♐", "♑", "♒", "♓" };

    public static int SigneDe(double lon) => ((int)Math.Floor(Norme360(lon) / 30.0)) % 12;

    public static double Norme360(double x)
    {
        x %= 360.0;
        if (x < 0) x += 360.0;
        return x;
    }

    // numero de maison (1..12) pour une longitude donnee ; 0 si inconnu
    public static int MaisonDe(Carte c, double lon)
    {
        for (int h = 1; h <= 12; h++)
        {
            double deb = c.Cusps[h];
            double fin = c.Cusps[h % 12 + 1];
            double span = Norme360(fin - deb);
            double rel = Norme360(lon - deb);
            if (rel < span) return h;
        }
        return 0;
    }

    // heure locale (meridien civil) et heure d'ete HISTORIQUES a une date
    // donnee, via le fuseau horaire IANA renvoye par la recherche en ligne
    // (ex. "Europe/Paris") : .NET connait l'historique des regles, mais les
    // tables du systeme appliquent souvent les regles MODERNES a des annees
    // ou le pays n'avait PAS d'heure d'ete (ex. Suisse 1950, Suede 1970).
    // La table PeriodesSansHeureEte (ci-dessous, source : base IANA tzdata)
    // est consultee AVANT la table du systeme pour forcer 0 dans les
    // periodes entieres sans aucune heure d'ete. Retourne false si le
    // fuseau est vide ou inconnu ; dans ce cas hLocale contient le meridien
    // solaire approche (-lon/15 arrondi) et on n'impose pas d'heure d'ete.
    public static bool HeureLocale(double lat, double lon, string fuseau, DateTime date,
                                   out double hLocale, out int hete)
    {
        hete = 0;
        hLocale = Math.Round(lon / 15.0, 4);   // temps civil = TU + longitude/15
        if (string.IsNullOrWhiteSpace(fuseau)) return false;
        try
        {
            TimeZoneInfo tz = TimeZoneInfo.FindSystemTimeZoneById(fuseau.Trim());
            hLocale = tz.BaseUtcOffset.TotalHours;
            // table de validation : periodes sans aucune heure d'ete,
            // appliquees AVANT la table du systeme (voir commentaire).
            string zone = fuseau.Trim();
            int barre = zone.LastIndexOf('/');
            string seg = barre >= 0 ? zone[(barre + 1)..] : zone;
            bool sansEte = PeriodesSansHeureEte.TryGetValue(seg, out var periodes) &&
                           periodes.Any(p => date.Year >= p.Debut && date.Year <= p.Fin);
            hete = (!sansEte &&
                    tz.IsDaylightSavingTime(new DateTime(date.Year, date.Month, date.Day,
                                                         12, 0, 0, DateTimeKind.Unspecified))) ? 1 : 0;
            return true;
        }
        catch (Exception) { return false; }
    }

    // Table de validation de l'heure d'ete : pour chaque fuseau (dernier
    // segment du nom IANA), periodes ENTIERES sans aucune heure d'ete
    // (annees Debut..Fin incluses). Source : base IANA tzdata. Les annees
    // a heure d'ete partielle (guerre, transitions) sont volontairement
    // exclues. Les alias IANA partagent la periode de leur zone principale
    // (Monaco=Paris, Amsterdam/Luxembourg=Brussels, Copenhagen/Stockholm/
    // Oslo=Berlin, Vatican/San_Marino=Rome, Vaduz/Busingen=Zurich,
    // Bratislava=Prague, capitales ex-yougoslaves=Belgrade).
    // Cas particulier NON table : Grande-Bretagne et Irlande 1968-1971
    // (horloge avancee d'une heure TOUTE l'annee, sans changement
    // ete/hiver) : saisir le meridien +1 manuellement pour ces annees.
    static readonly Dictionary<string, (int Debut, int Fin)[]> PeriodesSansHeureEte =
        new()
        {
            ["Paris"]      = new[] { (1946, 1975) },   // France : 1916-1939, 1940-1945, puis 1976
            ["Monaco"]     = new[] { (1946, 1975) },
            ["Zurich"]     = new[] { (1943, 1979) },   // Suisse : 1941-1942, puis 1980
            ["Vaduz"]      = new[] { (1943, 1979) },   // Liechtenstein (= Zurich)
            ["Busingen"]   = new[] { (1943, 1979) },
            ["Brussels"]   = new[] { (1947, 1976) },   // Belgique : ...1946, puis 1977
            ["Amsterdam"]  = new[] { (1947, 1976) },   // Pays-Bas (= Brussels)
            ["Luxembourg"] = new[] { (1947, 1976) },
            ["Berlin"]     = new[] { (1950, 1979) },   // Allemagne : ...1949, puis 1980
            ["Copenhagen"] = new[] { (1950, 1979) },   // Danemark (= Berlin)
            ["Stockholm"]  = new[] { (1950, 1979) },   // Suede (= Berlin)
            ["Oslo"]       = new[] { (1950, 1979) },   // Norvege (= Berlin)
            ["Vienna"]     = new[] { (1949, 1979) },   // Autriche : 1946-1948, puis 1980
            ["Rome"]       = new[] { (1921, 1939), (1949, 1965) }, // Italie : ...1920, 1940-1948, puis 1966
            ["Vatican"]    = new[] { (1921, 1939), (1949, 1965) },
            ["San_Marino"] = new[] { (1921, 1939), (1949, 1965) },
            ["Malta"]      = new[] { (1921, 1939), (1949, 1965) }, // Malte : regles italiennes puis HE maltaise des 1966
            ["Madrid"]     = new[] { (1920, 1923), (1925, 1925), (1930, 1936),
                                     (1940, 1941), (1947, 1948), (1950, 1973) }, // Espagne
            ["Gibraltar"]  = new[] { (1920, 1923), (1925, 1925), (1930, 1936),
                                     (1940, 1941), (1947, 1948), (1950, 1973) }, // (= Madrid)
            ["Lisbon"]     = new[] { (1922, 1923), (1925, 1925), (1930, 1930),
                                     (1933, 1933) }, // Portugal : HE continue 1966-1976
                                                    // (Gabriel + IANA), ne rien forcer
            ["Andorra"]    = new[] { (1946, 1975) },   // Andorre : rien 1969-1975, HE des 1976
                                                       // (regles Espagne, cf. livre Gabriel)
            ["Athens"]     = new[] { (1933, 1940), (1944, 1951), (1953, 1974) }, // Grece : 1932, 1941-1943, 1952, puis 1975
            ["Helsinki"]   = new[] { (1943, 1980) },   // Finlande : 1942, puis 1981
            ["Warsaw"]     = new[] { (1920, 1943), (1950, 1956), (1965, 1976) }, // Pologne : 1944-1949, 1957-1964, puis 1977
            ["Prague"]     = new[] { (1950, 1978) },   // Tchequie : 1945-1949, puis 1979
            ["Bratislava"] = new[] { (1950, 1978) },   // Slovaquie (= Prague)
            ["Budapest"]   = new[] { (1921, 1944), (1950, 1953), (1958, 1979) }, // Hongrie : 1945-1949, 1954-1957, puis 1980
            ["Belgrade"]   = new[] { (1946, 1982) },   // ex-Yougoslavie : ete 1945 puis rien avant 1983
            ["Zagreb"]     = new[] { (1946, 1982) },
            ["Ljubljana"]  = new[] { (1946, 1982) },
            ["Sarajevo"]   = new[] { (1946, 1982) },
            ["Skopje"]     = new[] { (1946, 1982) },
            ["Podgorica"]  = new[] { (1946, 1982) },
            ["Sofia"]      = new[] { (1946, 1978) },   // Bulgarie : heure fixe 1945-1979
            ["Bucharest"]  = new[] { (1940, 1978) },   // Roumanie : 1932-1939, 1979-1980, 1991-1993
            ["Tirane"]     = new[] { (1944, 1973) },   // Albanie : 1940-1943, puis 1974
        };

    // texte des periodes sans heure d'ete de la table interne, pour la
    // fenetre de verification HeureEteForm ("" si le fuseau n'y figure pas)
    public static string PeriodesSansHeureEteTxt(string fuseau)
    {
        if (string.IsNullOrWhiteSpace(fuseau)) return "";
        string zone = fuseau.Trim();
        int barre = zone.LastIndexOf('/');
        string seg = barre >= 0 ? zone[(barre + 1)..] : zone;
        if (!PeriodesSansHeureEte.TryGetValue(seg, out var ps)) return "";
        var morceaux = new List<string>();
        foreach (var p in ps)
            morceaux.Add(p.Debut == p.Fin ? p.Debut.ToString() : p.Debut + "-" + p.Fin);
        return string.Join(", ", morceaux) + Textes.T(" (source : IANA tzdata)");
    }

    public static Carte ThemeNatal(Theme th, Lieu lieu)
    {
        var c = new Carte();
        DateTime dt;
        if (!DateTime.TryParseExact(th.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                                    DateTimeStyles.None, out dt))
        {
            c.Erreur = Textes.T("Date invalide : ") + th.Date;
            return c;
        }
        double hourUT = th.Heure * 24.0 - (th.Ete != 0 ? 1.0 : 0.0) - th.Meridien;
        double tjd = SwissEph.Julday(dt.Year, dt.Month, dt.Day, hourUT);
        c.Lat = lieu.Latitude;
        c.Sud = lieu.Latitude < 0;
        c.LonGeo = lieu.Longitude;
        c.Tjd = tjd;

        var xx = new double[6];
        var serr = new StringBuilder(256);
        for (int i = 0; i <= 9; i++)
        {
            int ret = SwissEph.CalcUt(tjd, i, SwissEph.SEFLG_SWIEPH | SwissEph.SEFLG_SPEED, xx, serr);
            if (ret == -2)          // DLL non chargee : Message de SwissEph.Erreur
            {
                c.Erreur = SwissEph.Erreur;
                return c;
            }
            if (ret < 0)            // echec SWIEPH : repli Moshier
                ret = SwissEph.CalcUt(tjd, i, SwissEph.SEFLG_MOSEPH | SwissEph.SEFLG_SPEED, xx, serr);
            if (ret < 0)
            {
                c.Erreur = string.Format(Textes.T("Calcul de {0} impossible : {1}"), Textes.T(NomsPlanetes[i]), serr.ToString());
                return c;
            }
            c.Lon[i] = xx[0];
            c.Vit[i] = xx[3];
            c.Retro[i] = xx[3] < 0;
        }

        var cusp = new double[37];
        var ascmc = new double[10];
        int r = SwissEph.Houses(tjd, lieu.Latitude, lieu.Longitude, (int)Prefs.DomCode, cusp, ascmc);
        if (r == -2)            // DLL non chargee
        {
            c.Erreur = SwissEph.Erreur;
            return c;
        }
        if (r < 0)
        {
            c.Erreur = Textes.T("Calcul des maisons impossible.");
            return c;
        }
        for (int i = 0; i <= 12; i++) c.Cusps[i] = cusp[i];
        c.Asc = ascmc[0];
        c.Mc = ascmc[1];

        CalculeExtras(c, tjd);
        AppliqueAyanamsa(c, tjd);

        c.Ok = true;
        CalculePartFortune(c);
        return c;
    }

    // Part de Fortune : formule utilisateur, Asc + distance dirigee de la
    // Lune vers le Soleil dans l'ordre des signes (Soleil - Lune modulo 360),
    // sans inversion jour/nuit. Calculee apres AppliqueAyanamsa pour utiliser
    // les longitudes dans le meme referentiel que Asc.
    static void CalculePartFortune(Carte c)
    {
        if (c == null || !c.Ok) return;
        double distance = Norme360(c.Lon[0] - c.Lon[1]); // Soleil - Lune
        c.PartFortune = Norme360(c.Asc + distance);
        c.HasPartFortune = true;
    }

    // zodiaque sideral : retranche l'ayanamsa a toutes les longitudes
    static void AppliqueAyanamsa(Carte c, double tjd)
    {
        if (Prefs.Zodiaque <= 0) return;
        SwissEph.SetSidMode(Prefs.Zodiaque == 2 ? SwissEph.SE_SIDM_FAGAN_BRADLEY
                                                : SwissEph.SE_SIDM_LAHIRI);
        c.Ayanamsa = SwissEph.AyanamsaUt(tjd);
        for (int i = 0; i <= 9; i++) c.Lon[i] = Norme360(c.Lon[i] - c.Ayanamsa);
        for (int i = 1; i <= 12; i++) c.Cusps[i] = Norme360(c.Cusps[i] - c.Ayanamsa);
        c.Asc = Norme360(c.Asc - c.Ayanamsa);
        c.Mc = Norme360(c.Mc - c.Ayanamsa);
        for (int i = 0; i < c.Extra.Count; i++)
        {
            var e = c.Extra[i];
            e.Lon = Norme360(e.Lon - c.Ayanamsa);
            c.Extra[i] = e;
        }
    }

    // date-heure UT lisible depuis un jour julien
    public static string DateHeureUT(double tjd)
    {
        var d = new DateTime(1970, 1, 1).AddDays(tjd - 2440587.5);
        return d.ToString("yyyy-MM-dd") + "  " + d.ToString("HH:mm") + " " + Textes.T("TU");
    }

    // revolution solaire (retour du Soleil a sa position natale), portage
    // ameliore du RSolaire du BCB5 : recherche du jour du passage puis
    // convergence iterative sur la vitesse solaire (plus precise que
    // l'interpolation lineaire en 24 h). Carte etablie pour le lieu de
    // naissance, maisons selon les memes regles que le theme natal.
    public static Carte RevolutionSolaire(Carte natale, Theme th, Lieu lieu, int annee)
    {
        var c = new Carte();
        var xx = new double[6];
        var serr = new StringBuilder(256);

        // longitude natale TROPICALE du Soleil
        int ret = SwissEph.CalcUt(natale.Tjd, 0, SwissEph.SEFLG_SWIEPH | SwissEph.SEFLG_SPEED, xx, serr);
        if (ret < 0)
            ret = SwissEph.CalcUt(natale.Tjd, 0, SwissEph.SEFLG_MOSEPH | SwissEph.SEFLG_SPEED, xx, serr);
        if (ret < 0)
        {
            c.Erreur = string.Format(Textes.T("Calcul du Soleil natal impossible : {0}"), serr.ToString());
            return c;
        }
        double soleilNatal = xx[0];

        // premiere estimation : anniversaire de l'annee, a l'heure TU de naissance
        DateTime dt = DateTime.ParseExact(th.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        int jour = dt.Day;
        if (dt.Month == 2 && dt.Day == 29 && !DateTime.IsLeapYear(annee)) jour = 28;
        double hourUT = th.Heure * 24.0 - (th.Ete != 0 ? 1.0 : 0.0) - th.Meridien;
        double tjd = SwissEph.Julday(annee, dt.Month, jour, hourUT);

        // convergence : le Soleil avance de xx[3] degres par jour
        for (int it = 0; it < 8; it++)
        {
            ret = SwissEph.CalcUt(tjd, 0, SwissEph.SEFLG_SWIEPH | SwissEph.SEFLG_SPEED, xx, serr);
            if (ret < 0)
                ret = SwissEph.CalcUt(tjd, 0, SwissEph.SEFLG_MOSEPH | SwissEph.SEFLG_SPEED, xx, serr);
            if (ret < 0)
            {
                c.Erreur = string.Format(Textes.T("Calcul du Soleil impossible : {0}"), serr.ToString());
                return c;
            }
            double diff = xx[0] - soleilNatal;
            while (diff > 180) diff -= 360;
            while (diff < -180) diff += 360;
            tjd -= diff / (xx[3] != 0 ? xx[3] : 0.9856);
        }

        return CarteDepuisTjd(tjd, lieu);
    }

    // carte complete (planetes, maisons selon la preference de domification,
    // extras, ayanamsa) pour un instant tjd donne et un lieu donne
    static Carte CarteDepuisTjd(double tjd, Lieu lieu)
    {
        var c = new Carte();
        var xx = new double[6];
        var serr = new StringBuilder(256);
        c.Tjd = tjd;
        for (int i = 0; i <= 9; i++)
        {
            int ret = SwissEph.CalcUt(tjd, i, SwissEph.SEFLG_SWIEPH | SwissEph.SEFLG_SPEED, xx, serr);
            if (ret < 0)
                ret = SwissEph.CalcUt(tjd, i, SwissEph.SEFLG_MOSEPH | SwissEph.SEFLG_SPEED, xx, serr);
            if (ret < 0)
            {
                c.Erreur = string.Format(Textes.T("Calcul de {0} impossible : {1}"), Textes.T(NomsPlanetes[i]), serr.ToString());
                return c;
            }
            c.Lon[i] = xx[0];
            c.Vit[i] = xx[3];
            c.Retro[i] = xx[3] < 0;
        }
        var cusp = new double[37];
        var ascmc = new double[10];
        if (SwissEph.Houses(tjd, lieu.Latitude, lieu.Longitude, (int)Prefs.DomCode, cusp, ascmc) < 0)
        {
            c.Erreur = Textes.T("Calcul des maisons impossible.");
            return c;
        }
        for (int i = 0; i <= 12; i++) c.Cusps[i] = cusp[i];
        c.Asc = ascmc[0];
        c.Mc = ascmc[1];
        c.Lat = lieu.Latitude;
        c.Sud = lieu.Latitude < 0;   // vaut aussi pour les revolutions et la lunaire (via CarteDepuisTjd)
        c.LonGeo = lieu.Longitude;

        CalculeExtras(c, tjd);
        AppliqueAyanamsa(c, tjd);

        c.Ok = true;
        return c;
    }

    // temps sideral moyen a Greenwich en degres (formule IAU 1982,
    // precision ~0.1 s : suffisant pour l'heure de la revolution)
    static double GstDeg(double tjd)
    {
        double d = tjd - 2451545.0;
        double t = d / 36525.0;
        double g = 280.46061837 + 360.98564736629 * d
                 + 0.000387933 * t * t - t * t * t / 38710000.0;
        g %= 360.0;
        if (g < 0) g += 360.0;
        return g;
    }

    // revolution solaire Don Neroman (MRTS du BCB5) : la carte n'est pas
    // coudee au moment exact du retour du Soleil, mais le jour du retour,
    // a l'heure ou le temps sideral de Greenwich revient a celui de la
    // naissance, corrige par l'equation logarithmique de Neroman :
    //   N(age) = 629.024 * log10(4*age + 3) - 300.1207   (en degres)
    // A l'age 0, N = 0 : le retour coide avec le theme natal.
    public static Carte RevolutionNeroman(Carte natale, Theme th, Lieu lieu, int annee)
    {
        // date du retour solaire (moment exact du passage du Soleil)
        var sr = RevolutionSolaire(natale, th, lieu, annee);
        if (!sr.Ok) return sr;
        var jour = new DateTime(1970, 1, 1).AddDays(sr.Tjd - 2440587.5);

        int anNais = int.Parse(th.Date.Substring(0, 4));
        int age = annee - anNais;
        if (age < 0) age = 0;

        // equation de Neroman : age converti en degres de rotation siderale
        double n = 629.024 * Math.Log10(4.0 * age + 3.0) - 300.1207;

        // temps sideral vise = TS natal (comme le TS du BCB5) - N(age)
        double vise = Norme360(GstDeg(natale.Tjd) - n);

        // heure UT ou le temps sideral de Greenwich vaut <vise>, le jour
        // du retour solaire (equivalent de (D/15) - TSI chez Neroman)
        double gst0h = GstDeg(SwissEph.Julday(jour.Year, jour.Month, jour.Day, 0.0));
        double hourUT = vise / 15.0 - gst0h / 15.0;
        hourUT = ((hourUT % 24.0) + 24.0) % 24.0;

        return CarteDepuisTjd(SwissEph.Julday(jour.Year, jour.Month, jour.Day, hourUT), lieu);
    }

    // revolution lunaire : carte domifiee a l'instant ou la Lune en transit
    // retrouve exactement sa position natale (retour de Lune, mois sidéral
    // de 27 j 7 h 43 min). Convergence de Newton sur la longitude lunaire
    // (vitesse ~13,2 deg/jour, tres rapide a converger). Le retour retenue
    // est celui qui tombe dans le mois demande.
    // moyenne de deux longitudes par le plus court arc (pour le theme
    // compose) : l'ecart est ramene dans ]-180 ; 180] (toujours le plus
    // court chemin, quel que soit l'ordre des deux themes — sinon le
    // resultat depend de celui des deux themes qui est pris premier)
    public static double MoyenneArc(double l1, double l2)
    {
        double d = Norme360(l2 - l1);
        if (d > 180.0) d -= 360.0;
        return Norme360(l1 + d / 2.0);
    }

    // theme compose : moyenne au plus court arc de chaque point des deux
    // themes (planetes, Asc, MC, cusps, noeuds et Lilith homonymes).
    // Le resultat est une carte sans date propre, representant la
    // relation elle-meme consideree comme une entite.
    public static Carte ThemeCompose(Carte a, Carte b)
    {
        var c = new Carte();
        c.Ok = a.Ok && b.Ok;
        if (!c.Ok)
        {
            c.Erreur = a.Ok ? b.Erreur : a.Erreur;
            return c;
        }
        for (int i = 0; i <= 9; i++)
        {
            c.Lon[i] = MoyenneArc(a.Lon[i], b.Lon[i]);
            c.Vit[i] = 0;
            c.Retro[i] = false;   // la retrogradation n'a pas de sens ici
        }
        c.Asc = MoyenneArc(a.Asc, b.Asc);
        c.Mc = MoyenneArc(a.Mc, b.Mc);
        for (int i = 1; i <= 12; i++)
            c.Cusps[i] = MoyenneArc(a.Cusps[i], b.Cusps[i]);
        c.Ayanamsa = a.Ayanamsa;  // les deux cartes ont le meme referentiel
        c.Tjd = a.Tjd;
        c.Lat = a.Lat;
        c.LonGeo = a.LonGeo;
        c.Sud = a.Sud;           // compose : reference = premier theme
        foreach (var ex in a.Extra)
        {
            int j = b.Extra.FindIndex(x => x.Nom == ex.Nom);
            if (j < 0) continue;
            var m = b.Extra[j];
            c.Extra.Add(new Corps
            {
                Nom = ex.Nom,
                Glyphe = ex.Glyphe,
                Lon = MoyenneArc(ex.Lon, m.Lon),
                Vit = 0,
                Retro = false,
                Genre = ex.Genre
            });
        }
        return c;
    }

    // liste des points significatifs d'une carte (planetes, noeud nord,
    // Lilith, Asc, MC) pour la synastrie
    static List<(string nom, string glyphe, double lon)> PointsSynastrie(Carte c)
    {
        var pts = new List<(string nom, string glyphe, double lon)>();
        for (int i = 0; i <= 9; i++)
            pts.Add((Textes.T(NomsPlanetes[i]), GlyphesPlanetes[i], Norme360(c.Lon[i])));
        foreach (var ex in c.Extra)
        {
            if (ex.Genre == 0 && ex.Nom.Contains("nord"))
                pts.Add((Textes.T("Noeud nord"), "\u260a", Norme360(ex.Lon)));
            if (ex.Genre == 1)
                pts.Add((Textes.T(ex.Nom), ex.Glyphe, Norme360(ex.Lon)));
        }
        pts.Add((Textes.T("Ascendant"), "AC", Norme360(c.Asc)));
        pts.Add((Textes.T("Milieu du ciel"), "MC", Norme360(c.Mc)));
        return pts;
    }

    // synastrie : aspects entre les points du theme A et ceux du theme B,
    // memes orbes que les transits annuels (conj 10, sextile 4, carre 5,
    // trigone 6, opposition 8) ; les aspects sont tries par orbe croissant
    public static List<string> Synastrie(Carte a, Carte b)
    {
        var ptsA = PointsSynastrie(a);
        var ptsB = PointsSynastrie(b);
        double[] angles = { 0, 60, 90, 120, 180 };
        double[] orbes = { 10, 4, 5, 6, 8 };
        var trouv = new List<(double orb, string ligne)>();
        foreach (var A in ptsA)
            foreach (var B in ptsB)
            {
                double d = Math.Abs(Norme360(B.lon - A.lon));
                if (d > 180.0) d = 360.0 - d;
                for (int k = 0; k < 5; k++)
                {
                    double o = Math.Abs(d - angles[k]);
                    if (o > orbes[k]) continue;
                    trouv.Add((o, "  " + (A.nom + " " + A.glyphe).PadRight(24)
                                 + GlyphesAspects[k] + "  "
                                 + (B.glyphe + " " + B.nom).PadRight(24)
                                 + "(" + Textes.T("orbe") + " " + o.ToString("0.0") + "\u00b0)"));
                }
            }
        trouv.Sort((x, y) => x.orb.CompareTo(y.orb));
        var lignes = new List<string>
        {
            Textes.T("SYNASTRIE — aspects entre les deux themes"),
            "",
            Textes.T("Les aspects sont classes du plus precis au plus large ;"),
            Textes.T("orbes identiques aux transits annuels :"),
            Textes.T("  conjonction 10\u00b0, sextile 4\u00b0, carre 5\u00b0, trigone 6\u00b0, opposition 8\u00b0"),
            "",
            Textes.T("Les points de gauche appartiennent au premier theme,"),
            Textes.T("ceux de droite au second."),
            ""
        };
        foreach (var t in trouv)
            lignes.Add(t.ligne);
        lignes.Add("");
        lignes.Add(string.Format(Textes.T("{0} aspect(s) trouv\u00e9(s)."), trouv.Count));
        return lignes;
    }

    public static Carte RevolutionLunaire(Carte natale, Lieu lieu, int annee, int mois)
    {
        var vide = new Carte { Ok = false, Erreur = Textes.T("R\u00e9volution lunaire impossible : theme invalide") };
        if (natale == null || !natale.Ok) return vide;
        double l0 = Norme360(natale.Lon[1]);
        double t = SwissEph.Julday(annee, mois, 1, 0.0);
        var xx = new double[6];
        var serr = new StringBuilder(256);

        for (int essai = 0; essai < 3; essai++)
        {
            for (int i = 0; i < 12; i++)
            {
                int ret = SwissEph.CalcUt(t, 1, SwissEph.SEFLG_SWIEPH | SwissEph.SEFLG_SPEED, xx, serr);
                if (ret < 0)
                    ret = SwissEph.CalcUt(t, 1, SwissEph.SEFLG_MOSEPH | SwissEph.SEFLG_SPEED, xx, serr);
                if (ret < 0)
                    return new Carte { Ok = false, Erreur = string.Format(Textes.T("Calcul de la Lune impossible : {0}"), serr.ToString()) };
                double d = l0 - Norme360(xx[0]);
                while (d > 180) d -= 360;
                while (d < -180) d += 360;
                if (Math.Abs(d) < 1e-7) break;
                t += d / (Math.Abs(xx[3]) > 1e-9 ? xx[3] : 13.176);
            }
            // le retour retenue doit tomber dans le mois demande ; sinon
            // (convergence sur le retour du mois precedent) on passe au suivant
            var dt = new DateTime(1970, 1, 1).AddDays(t - 2440587.5);
            if (dt.Year == annee && dt.Month == mois) break;
            t += 27.3;
        }
        return CarteDepuisTjd(t, lieu);
    }

    // ---- signature planetaire (bar\u00e8me de l'utilisateur, remplace le
    // bar\u00e8me CalculDominante du BCB5) : angularite MC/ASC (10 pts a 5
    // degres, 8 pts a 10), maisons 1 et 10 hors angularite (+5), maitres
    // de l'ascendant et du signe solaire (+8), conjonctions (Soleil +5,
    // Lune +3, maitres +3, orbe 10 degres), domicile +2 et exaltation +1
    // (exil -2 et chute -3 conserves), maitre du signe lunaire +2,
    // maitres des signes occupes (+1 par corps), maitres du signe des
    // maitres Asc/Solaire (+1), encadrement par deux voisines de meme
    // element (+1), aspects au Soleil, a la Lune et aux maitres (+1 par
    // aspect), sympathie avec un secteur (signe de cuspide de son
    // element, +1).

    // maitres de chaque signe (planetes 0..9 ; -1 = aucun), ordre (diurne, nocturne) = logique Guy
    // ensembles inchanges -> scores de la Signature planetaire strictement identiques
    static readonly int[][] MaitriseSigne =
    {
        new[] { 9, 4 }, new[] { -1, 3 }, new[] { -1, 2 }, new[] { -1, 1 },
        new[] { 0, -1 }, new[] { 2, -1 }, new[] { 3, -1 }, new[] { 4, 9 },
        new[] { 5, 8 }, new[] { 6, 7 }, new[] { 7, 6 }, new[] { 8, 5 }
    };

    // exaltation de chaque signe (planete 0..9 ; -1 = aucune)
    static readonly int[] ExaltationSigne = { 0, 1, -1, 5, -1, 2, 6, -1, -1, 4, -1, 3 };

    // element d'un signe : 0 feu, 1 terre, 2 air, 3 eau
    static int Element(int signe) => signe % 4;

    // plus petit ecart angulaire entre deux longitudes (0..180)
    static double EcartAng(double a, double b)
    {
        double d = Math.Abs(Norme360(a - b));
        return d > 180 ? 360 - d : d;
    }

    public static List<string> SignaturePlanetaire(Carte c)
    {
        var res = new List<string>();
        if (c == null || !c.Ok) return res;

        // corps pris en compte : 10 planetes + noeud nord + Lilith +
        // asteroides, chiron et etoiles fixes selon les preferences
        var noms = new List<string>();
        var glyphes = new List<string>();
        var lons = new List<double>();
        var idxPl = new List<int>();          // index planete 0..9, -1 sinon
        for (int i = 0; i <= 9; i++)
        {
            noms.Add(NomsPlanetes[i]); glyphes.Add(GlyphesPlanetes[i]);
            lons.Add(Norme360(c.Lon[i])); idxPl.Add(i);
        }
        foreach (var ex in c.Extra)
        {
            if (ex.Genre == 0 && ex.Nom.Contains("nord"))
            { noms.Add(ex.Nom); glyphes.Add("\u260a"); lons.Add(Norme360(ex.Lon)); idxPl.Add(-1); }
            if (ex.Genre == 1 && Prefs.Lilith > 0)
            { noms.Add(ex.Nom); glyphes.Add("\u26b8"); lons.Add(Norme360(ex.Lon)); idxPl.Add(-1); }
            if (ex.Genre == 2 && Prefs.Asteroides)
            { noms.Add(ex.Nom); glyphes.Add(ex.Glyphe); lons.Add(Norme360(ex.Lon)); idxPl.Add(-1); }
            if (ex.Genre == 3 && Prefs.Etoiles)
            { noms.Add(ex.Nom); glyphes.Add(ex.Glyphe); lons.Add(Norme360(ex.Lon)); idxPl.Add(-1); }
        }
        int nb = noms.Count;
        var plan = new int[nb];
        var pps = new int[12];

        // maitres du signe de l'Ascendant et du signe solaire
        // (regles 3, 7, 8 et 14 du bareme)
        var maitresAscSol = new List<int>();
        foreach (int s in new[] { SigneDe(c.Asc), SigneDe(c.Lon[0]) })
            foreach (int m in MaitriseSigne[s])
                if (m >= 0 && !maitresAscSol.Contains(m)) maitresAscSol.Add(m);

        // maitres du signe occupe par la Lune (regle 12)
        var maitresLune = new List<int>();
        foreach (int m in MaitriseSigne[SigneDe(c.Lon[1])])
            if (m >= 0 && !maitresLune.Contains(m)) maitresLune.Add(m);

        // aspect entre deux longitudes (majeurs, mineurs si preference),
        // avec les orbes natales comme dans la roue
        double[] angAsp = { 0, 60, 90, 120, 180, 30, 45, 72, 135, 144, 150 };
        double[] orbAsp = Prefs.Orbes;   // orbes reglables en Preferences
        bool EnAspect(double l1, double l2)
        {
            double d = EcartAng(l1, l2);
            int n = Prefs.AspectsMineurs ? 11 : 5;
            for (int k = 0; k < n; k++)
                if (Math.Abs(d - angAsp[k]) <= orbAsp[k]) return true;
            return false;
        }

        for (int i = 0; i < nb; i++)
        {
            double lon = lons[i];
            int signe = SigneDe(lon);
            pps[signe]++;

            // regles 1-2 : angularite au MC puis a l'ASC ;
            // regle 4 : maison 10 ou 1 hors angularite (+5)
            double ang = EcartAng(lon, c.Mc);
            if (ang <= 5) plan[i] += 10;
            else if (ang <= 10) plan[i] += 8;
            else if (MaisonDe(c, lon) == 10) plan[i] += 5;
            ang = EcartAng(lon, c.Asc);
            if (ang <= 5) plan[i] += 10;
            else if (ang <= 10) plan[i] += 8;
            else if (MaisonDe(c, lon) == 1) plan[i] += 5;

            int idx = idxPl[i];
            // regles 5-6 : conjonction au Soleil puis a la Lune (orbe 10)
            if (idx != 0 && EcartAng(lon, c.Lon[0]) <= 10) plan[i] += 5;
            if (idx != 1 && EcartAng(lon, c.Lon[1]) <= 10) plan[i] += 3;

            // regles 9-10 : domicile +2, exaltation +1 ;
            // exil -2 et chute -3 conserves
            if (idx >= 0)
            {
                if (MaitriseSigne[signe].Contains(idx)) plan[i] += 2;              // domicile
                if (ExaltationSigne[signe] == idx) plan[i] += 1;                   // exaltation
                if (MaitriseSigne[(signe + 6) % 12].Contains(idx)) plan[i] -= 2;   // exil
                if (ExaltationSigne[(signe + 6) % 12] == idx) plan[i] -= 3;        // chute
            }

            // regle 7 : conjonction aux maitres des signes Ascendant et
            // solaire (orbe 10)
            foreach (int m in maitresAscSol)
                if (m != idx && EcartAng(lon, c.Lon[m]) <= 10) plan[i] += 3;

            // regle 15 : sympathie avec un secteur (le signe de la cuspide
            // du secteur occupe est de son element)
            int maison = MaisonDe(c, lon);
            if (maison >= 1 && maison <= 12 &&
                Element(SigneDe(c.Cusps[maison])) == Element(signe)) plan[i] += 1;
        }

        // regle 3 : maitre de I ou du signe solaire : +8
        foreach (int m in maitresAscSol) plan[idxPl.IndexOf(m)] += 8;

        // regle 12 : maitre du signe occupe par la Lune : +2
        foreach (int m in maitresLune) plan[idxPl.IndexOf(m)] += 2;

        // regle 11 : maitres des signes occupes : +1 par corps du signe
        for (int s = 0; s < 12; s++)
        {
            if (pps[s] == 0) continue;
            foreach (int m in MaitriseSigne[s])
            {
                if (m < 0) continue;
                int j = idxPl.IndexOf(m);
                if (j >= 0) plan[j] += pps[s];
            }
        }

        // regle 8 : maitres du signe ou se trouvent les maitres Asc/Solaire : +1
        foreach (int m in maitresAscSol)
            foreach (int m2 in MaitriseSigne[SigneDe(c.Lon[m])])
            {
                if (m2 < 0) continue;
                int j = idxPl.IndexOf(m2);
                if (j >= 0) plan[j] += 1;
            }

        // regle 13 : encadree par deux planetes voisines (immediates en
        // longitude) de meme element
        var ordreLon = Enumerable.Range(0, nb).OrderBy(j => lons[j]).ToList();
        if (nb >= 3)
            for (int k = 0; k < nb; k++)
            {
                int i = ordreLon[k];
                int prev = ordreLon[(k - 1 + nb) % nb];
                int next = ordreLon[(k + 1) % nb];
                if (Element(SigneDe(lons[prev])) == Element(SigneDe(lons[i])) &&
                    Element(SigneDe(lons[next])) == Element(SigneDe(lons[i])))
                    plan[i] += 1;
            }

        // regle 14 : en aspect avec le Soleil, la Lune et les maitres
        // Asc/Solaire : +1 par aspect
        for (int i = 0; i < nb; i++)
        {
            if (idxPl[i] != 0 && EnAspect(lons[i], c.Lon[0])) plan[i] += 1;
            if (idxPl[i] != 1 && EnAspect(lons[i], c.Lon[1])) plan[i] += 1;
            foreach (int m in maitresAscSol)
                if (m != idxPl[i] && EnAspect(lons[i], c.Lon[m])) plan[i] += 1;
        }

        // resultat trie par score decroissant
        var ordre = Enumerable.Range(0, nb).OrderByDescending(j => plan[j]).ToList();
        foreach (int j in ordre)
            res.Add(string.Format("{0,3}  {1} {2}", plan[j], glyphes[j], Textes.T(noms[j])));
        res.Add("");
        res.Add(string.Format(Textes.T("Feu : {0}   Terre : {1}   Air : {2}   Eau : {3}"),
                              pps[0] + pps[4] + pps[8], pps[1] + pps[5] + pps[9],
                              pps[2] + pps[6] + pps[10], pps[3] + pps[7] + pps[11]));
        return res;
    }

    // ---- theme tibetain (ThemeTibetain du BCB5, giastro.cpp) ----

    public static readonly string[] AnimauxTib =
        { "Souris", "Boeuf", "Tigre", "Li\u00e8vre", "Dragon", "Serpent", "Cheval",
          "Mouton", "Singe", "Oiseau", "Chien", "Cochon" };

    public static readonly string[] ElementsTib = { "Bois", "Feu", "Terre", "M\u00e9tal", "Eau" };

    // nouvelle lune (elongation Soleil-Lune = 0) ; renvoie la premiere
    // nouvelle lune APRES l'instant de depart. Etape 1 : saut approximatif
    // vers la NM suivante ; puis affinage de Newton sur l'elongation SIGNEE.
    // (L'ancienne version ajoutait toujours un pas positif calcule sur
    // l'elongation 0..360 : elle pouvait sauter de lunation en lunation sans
    // jamais converger, d'ou des Losar deplaces de plusieurs mois selon la
    // phase au 1er fevrier - exemple 1953/1954.)
    public static double NouvelleLune(double tjdDepart)
    {
        double t = tjdDepart;
        var xx = new double[6];
        var serr = new StringBuilder(256);
        for (int i = 0; i < 15; i++)
        {
            double lonSol = 0, lonLun = 0, vitSol = 0.9856, vitLun = 13.176;
            for (int p = 0; p < 2; p++)
            {
                int ret = SwissEph.CalcUt(t, p, SwissEph.SEFLG_SWIEPH | SwissEph.SEFLG_SPEED, xx, serr);
                if (ret < 0)
                    ret = SwissEph.CalcUt(t, p, SwissEph.SEFLG_MOSEPH | SwissEph.SEFLG_SPEED, xx, serr);
                if (ret < 0) return t;
                if (p == 0) { lonSol = xx[0]; if (Math.Abs(xx[3]) > 1e-6) vitSol = xx[3]; }
                else { lonLun = xx[0]; if (Math.Abs(xx[3]) > 1e-6) vitLun = xx[3]; }
            }
            double rel = Math.Abs(vitLun - vitSol) > 1e-6 ? vitLun - vitSol : 12.19;
            double d = Norme360(lonLun - lonSol);              // elongation 0..360
            double e = d > 180.0 ? d - 360.0 : d;              // elongation signee
            double pas = (i == 0) ? (360.0 - d) / rel : -e / rel;
            if (Math.Abs(pas) < 1e-6) break;
            t += pas;
        }
        return t;
    }

    // Losar (nouvel an tibetain) : premiere nouvelle lune suivant le
    // 1er fevrier de l'annee (approximation du ThemeTibetain du BCB5)
    public static double Losar(int annee)
    {
        return NouvelleLune(SwissEph.Julday(annee, 2, 1, 0.0));
    }

    // temps de naissance tibetain du BCB5 : nouvelle lune precedente la
    // naissance (recherchee a partir du Losar par pas de 28 jours), + 18 jours.
    // Renvoie l'instant ; losar et l'annee tibetaine par reference.
    public static double TempsTibetain(Carte c, out double losar, out int anTib)
    {
        losar = 0; anTib = 0;
        var dtNais = new DateTime(1970, 1, 1).AddDays(c.Tjd - 2440587.5);
        double l = Losar(dtNais.Year);
        if (c.Tjd < l) { dtNais = dtNais.AddYears(-1); l = Losar(dtNais.Year); }
        losar = l;
        anTib = dtNais.Year;
        int lg = (int)((c.Tjd - l) / 28.0);
        return NouvelleLune(l + lg * 28.0) + 18.0;
    }

    // ---- mewa et parkha (astrologie elementale tibetaine) ----
    // tables du ThemeTibetain du BCB5 (giastro.cpp)
    public static readonly string[] MewasColor =
        { "Blanc", "Noir", "Bleu", "Vert", "Jaune", "Blanc", "Rouge", "Blanc", "Rouge" };
    public static readonly string[] MewasElement =
        { "M\u00e9tal", "Eau", "Eau", "Bois", "Terre", "M\u00e9tal", "Feu", "M\u00e9tal", "Feu" };
    public static readonly string[] MewasDirection =
        { "Nord", "Sud-Ouest", "Est", "Sud-Est", "Centre", "Nord-Ouest", "Ouest", "Nord-Est", "Sud" };
    public static readonly string[] Parkhas = { "Li", "Khon", "Dva", "Khen", "Kham", "Gin", "Zin", "Zon" };
    public static readonly string[] ParkhasElement =
        { "Feu", "Terre", "Fer", "Ciel", "Eau", "Montagne", "Bois", "Vent" };
    public static readonly string[] ParkhasDirection =
        { "Sud", "Sud-Ouest", "Ouest", "Nord-Ouest", "Nord", "Nord-Est", "Est", "Sud-Est" };

    // mewa de l'annee (cycle de 9, le nombre baisse d'un par an ; ancre
    // verifiee : 1990 et 1999 = 1 Blanc, 2013 = 5 Jaune, 2000 = 9 Rouge)
    public static int Mewa(int annee) => 1 + ((((1999 - annee) % 9) + 9) % 9);

    // mewas d'une personne : corps = mewa de naissance ; vitalite (sok) =
    // mewa 4 places avant (la naissance compte comme place 1) ; pouvoir
    // (wangtang) = mewa 4 places apres. Verifie sur les 9 fiches "Mewa
    // information" de tibastro.be (ex. Blanc 1 : srog Rouge 7, richesse
    // Vert 4 ; Vert 4 : srog Blanc 1, richesse Rouge 7 ; Rouge 9 : srog
    // Blanc 6, richesse Bleu 3 - les 9 concordent).
    public static int MewaVitalite(int mewa) => ((((mewa - 4) % 9) + 9) % 9) + 1;
    public static int MewaPouvoir(int mewa) => ((((mewa + 2) % 9) + 9) % 9) + 1;

    // mewa du lungta (klung rta, regle tibastro.be "General mewa") : cle
    // selon l'animal de l'annee de naissance - Tigre/Cheval/Chien ->
    // Metal-Singe, Cochon/Mouton/Lievre -> Feu-Serpent, Oiseau/Boeuf/
    // Serpent -> Eau-Cochon, Souris/Dragon/Singe -> Bois-Tigre ; on
    // cherche l'annee de la cle dans le meme cycle de 60 ans (aligne sur
    // 1024 Bois-Souris) et son mewa de vitalite est le lungta. Exemple
    // tibastro : ne en 1942 Cheval d'Eau -> cle Metal-Singe = 1980 ->
    // lungta = vitalite de 1980 = Blanc 8.
    public static int MewaLungta(int anTib)
    {
        int animal = (((anTib - 4) % 12) + 12) % 12;
        int elCle, anCle;
        if (animal == 2 || animal == 6 || animal == 10)      { elCle = 3; anCle = 8; }
        else if (animal == 11 || animal == 7 || animal == 3) { elCle = 1; anCle = 5; }
        else if (animal == 9 || animal == 1 || animal == 5)  { elCle = 4; anCle = 11; }
        else                                                 { elCle = 0; anCle = 2; }
        int baseCyc = anTib - ((((anTib - 1024) % 60) + 60) % 60);
        for (int yy = baseCyc; yy < baseCyc + 60; yy++)
        {
            if (((((yy - 4) % 12) + 12) % 12) == anCle && ElementAnneeTib(yy) == elCle)
                return MewaVitalite(Mewa(yy));
        }
        return Mewa(anTib);   // repli (ne devrait pas arriver)
    }

    // papme (mewa negatif, regle tibastro.be "Papme calculation") : il
    // suit l'age (1 a la naissance) ; on part du mewa natal au centre
    // (compte 1) et l'on parcourt la couronne en spirale, retour au
    // centre au compte 10, etc. Le sens depend du GENRE DE L'ANNEE
    // COURANTE (paire = masculine : spirale antihoraire ouest->sud->est
    // ->nord ; impaire = feminine : horaire ouest->nord->est->sud),
    // pas du sexe de la personne. Exemples verifies du site : ne en
    // 1942 (4 Vert), annee 2002, age 61 -> compte 7 -> 1 Blanc ;
    // ne en 1943 (3 Bleu), annee 2002, age 60 -> compte 6 -> 5 Jaune.
    // NB : distinct du mewa progresse de Berzin (sexe de la personne).
    public static int Papme(int mewa, int age, bool anneeMasculine)
    {
        int compte = ((age - 1) % 9) + 1;
        if (compte == 1) return mewa;                  // centre = age 1, 10, 19...
        int[] sp = anneeMasculine ? new[] { 7, 3, 5, 1, 2, 6, 4, 8 }   // antihoraire
                                  : new[] { 7, 8, 4, 6, 2, 1, 5, 3 };  // horaire
        int off = sp[compte - 2];
        return ((mewa - 1 + off) % 9 + 9) % 9 + 1;
    }

    // mewa d'un jour lunaire (regle tibastro.be "Day mewa") : le jour 1
    // du mois depend du groupe de l'animal du mois (mois 1 = Dragon) :
    // Dragon/Mouton/Chien/Boeuf -> 7 Rouge ; Serpent/Singe/Cochon/Tigre
    // -> 1 Blanc ; Cheval/Oiseau/Souris/Lievre -> 4 Vert ; puis la suite
    // 1-2-...-9. Le mewa change aussi les jours omis et reste le meme
    // les jours dedoubles (2e occurrence = meme valeur que la 1re).
    public static int MewaDuJour(int mois, int jour)
    {
        int animal = (((mois + 3) % 12) + 12) % 12;
        int m1;
        if (animal == 4 || animal == 7 || animal == 10 || animal == 1)
            m1 = 7;                                    // Dragon, Mouton, Chien, Boeuf
        else if (animal == 5 || animal == 8 || animal == 11 || animal == 2)
            m1 = 1;                                    // Serpent, Singe, Cochon, Tigre
        else
            m1 = 4;                                    // Cheval, Oiseau, Souris, Lievre
        return ((((m1 - 1 + jour - 1) % 9) + 9) % 9) + 1;
    }

    // ---- mewa et parkha progressés (règles Berzin, Details of Tibetan
    // Astrology 4) ----
    // mewa progressé d'une année d'âge : le mewa natal occupe la case
    // centrale (age 1), la case immediatement a gauche est l'age 2, puis
    // on tourne autour de la couronne : horaire pour un homme, antihoraire
    // pour une femme (age 9 = coin bas-gauche chez l'homme, haut-gauche
    // chez la femme, centre a nouveau a l'age 10). Dans le carre construit
    // a partir du nombre natal, les nombres suivants occupent les cases :
    // bas-droite (+1), milieu-droite (+2), bas-gauche (+3), bas-centre
    // (+4), haut-droite (+5), haut-gauche (+6), milieu-gauche (+7),
    // haut-centre (+8) [ordre standard du carre magique, 5 au centre].
    public static int MewaProgresse(int mewa, int age, bool homme)
    {
        int pos = (age - 1) % 9;
        if (pos == 0) return mewa;                     // centre = age 1, 10, 19...
        int k = pos - 1;                               // 0..7 : couronne depuis milieu-gauche
        // offsets en ordre HORAIRE depuis milieu-gauche :
        // haut-gauche, haut-centre, haut-droite, milieu-droite,
        // bas-droite, bas-centre, bas-gauche
        int[] cw = { 6, 8, 5, 2, 1, 4, 3 };
        int off = (k == 0) ? 7 : (homme ? cw[k - 1] : cw[6 - (k - 1)]);
        return ((mewa - 1 + off) % 9 + 9) % 9 + 1;
    }

    // parkha progressé d'une année d'âge : tout homme commence à Li
    // (feu) à l'age 1 puis compte dans le sens horaire de la suite
    // post-heavens ; toute femme commence à Kham (eau) puis compte en
    // antihoraire. La table Parkhas = { Li, Khon, Dva, Khen, Kham, Gin,
    // Zin, Zon } est justement l'ordre horaire (Li sud, Khon sud-ouest,
    // Dva ouest, Khen nord-ouest, Kham nord, Gin nord-est, Zin est,
    // Zon sud-est).
    public static int ParkhaProgresse(int age, bool homme)
    {
        return homme ? (((age - 1) % 8) + 8) % 8
                     : (((4 - (age - 1)) % 8) + 8) % 8;
    }

    // parkha natal : parkha progressé de la mère à son âge tibétain
    // (1 à sa naissance) l'année de naissance de l'enfant (règle
    // Berzin ; il faut donc l'année de naissance de la mère)
    public static int ParkhaNatal(int anTibMere, int anTibEnfant)
    {
        int ageMere = anTibEnfant - anTibMere + 1;
        if (ageMere < 1) ageMere = 1;
        return ParkhaProgresse(ageMere, false);        // la mere est une femme
    }

    // annee tibetaine (numero) contenant une date : le Losar tombe apres
    // le 1er fevrier ; avant, on est encore dans l'annee precedente
    public static int AnneeTibetaine(DateTime date)
    {
        var dtLosar = new DateTime(1970, 1, 1).AddDays(Losar(date.Year) - 2440587.5);
        return date < dtLosar ? date.Year - 1 : date.Year;
    }

    // parkha descendant d'une annee pour une personne (regle documentee,
    // Erlewine / Tibet Journal) : a la naissance on part de Li (homme) ou
    // Kham (femme), puis un parkha par annee, sens horaire pour un homme,
    // antihoraire pour une femme. sexe : 0 = homme, 1 = femme.
    public static int ParkhaDescendant(int sexe, int anneeTibNaissance, int anneeTibCourante)
    {
        int idx = (((anneeTibCourante - anneeTibNaissance) % 8) + 8) % 8;
        return sexe == 1 ? ((4 - idx) + 8) % 8 : idx;   // femme : antihoraire depuis Kham (indice 4)
    }

    // ---- les cinq forces de l'astrologie elementaire tibetaine ----
    // (protocole documente : lama Tulku Dondrub Dorje / tibastro.be).
    // Elements en ordre de generation : 0 = Bois, 1 = Feu, 2 = Terre,
    // 3 = Metal, 4 = Eau. La mere precede, le fils suit, l'ami est a
    // +2 (l'element que l'on maitrise), l'ennemi a +3.
    public static int Mere(int e) => (e + 4) % 5;

    // sok (force vitale) : element de l'animal de l'annee
    // (Souris, Boeuf, Tigre, Lievre, Dragon, Serpent, Cheval, Mouton,
    //  Singe, Oiseau, Chien, Cochon)
    static readonly int[] SokAnimaux = { 4, 2, 0, 0, 2, 1, 1, 2, 3, 3, 2, 4 };

    // lungta (chance) : triades harmonieuses d'animaux
    static readonly int[] LungtaAnimaux = { 0, 4, 3, 1, 0, 4, 3, 1, 0, 4, 3, 1 };

    // lus (sante) : cle par groupes de signes, puis relation de
    // l'element de l'annee avec cette cle (meme, enfant, ami, ennemi,
    // mere) -> table de correspondance
    static readonly int[] CleAnimaux = { 0, 0, 4, 4, 3, 3, 0, 0, 4, 4, 3, 3 };
    static readonly int[] LusRelation = { 3, 4, 1, 2, 0 };  // meme,enfant,ami,ennemi,mere

    // les cinq forces d'une annee (indices d'elements 0..4) :
    // sok, lus, wangthang (element de l'annee), lungta, la (mere du sok)
    public static (int sok, int lus, int wang, int lungta, int la) CinqForces(int annee)
    {
        int anT = annee - 4;
        int animal = ((anT % 12) + 12) % 12;
        int elem = ((((anT % 10) + 10) % 10) / 2);
        int sok = SokAnimaux[animal];
        int cle = CleAnimaux[animal];
        int rel = ((elem - cle) % 5 + 5) % 5;
        return (sok, LusRelation[rel], elem, LungtaAnimaux[animal], Mere(sok));
    }

    // ---- calendrier tibetain Phugpa : date tibetaine exacte d'un jour ----
    // (portage fidele de caltib - Tsogtgerel Gantumur - et de son port Dart
    // kharag_calendar ; constantes traditionnelles de Janson/Henning,
    // arithmetique entiere exacte). Validations : Losar 1953-2026 conformes
    // a la Table 1 de Janson ; mois double 8 et jour 19 omis du mois 1 de
    // 2021 ; jour 19 omis du mois 1 de 2012 (kharag/caltib).
    const int TibEchDate = 11312;      // unites de date moyenne par jour
    const int TibEchVraie = 102317040; // unites de date vraie par jour
    const int TibTourSol = 4824;       // unites de phase solaire par tour
    const long TibM0 = 27431294178;    // Phugpa, epoch 1927 (13715647089/5656 j)
    const int TibS0 = 4494;            // longitude solaire moyenne a l'epoch (749/804 tour)
    const int TibA0 = 1741;            // anomalie lunaire a l'epoch (1741/3528 tour)
    const int TibP = 65, TibQ = 67;    // 65 mois solaires = 67 lunaisons
    const int TibBeta = 72;            // 55 + (65 - 48) : constante d'intercalation
    static readonly int[] TibTabLune = { 0, 5, 10, 15, 19, 22, 24, 25 };
    static readonly int[] TibTabSoleil = { 0, 6, 10, 11 };

    static long TibDiv(long a, long b)
    { long q = a / b; if (a % b != 0 && ((a < 0) != (b < 0))) q--; return q; }
    static long TibMod(long a, long b) => a - b * TibDiv(a, b);

    // table quart d'onde (eval exacte, valeur x step)
    static int TibTable(int[] quart, int pas, long phase)
    {
        int periode = 4 * (quart.Length - 1);
        long tour = (long)periode * pas;
        long ph = TibMod(phase, tour);
        int signe = 1;
        long demi = tour / 2;
        if (ph > demi) { signe = -1; ph = tour - ph; }
        long quartTour = tour / 4;
        if (ph > quartTour) ph = demi - ph;
        long i = ph / pas;
        if (i >= periode / 4) return (int)(signe * quart[quart.Length - 1] * pas);
        long t = ph - i * pas;
        return (int)(signe * (quart[i] * pas + t * (quart[i + 1] - quart[i])));
    }

    static long TibDateVraie(long x)
    {
        long n = TibDiv(x, 30), d = TibMod(x, 30);
        long moyenne = TibM0 + 334050L * n + 11135L * d;      // mois = 167025/5656 j
        long lune = 1741L + 253L * n + 126L * d;              // anomalie par lunation 253/3528 tour
        long soleil = (TibS0 - TibTourSol / 4) + 390L * n + 13L * d;
        return moyenne * (TibEchVraie / TibEchDate)
             + TibTable(TibTabLune, 126, lune) * (TibEchVraie / (60 * 126))
             - TibTable(TibTabSoleil, 402, soleil) * (TibEchVraie / (60 * 402));
    }

    static long TibJourCivil(long x) => TibDiv(TibDateVraie(x), TibEchVraie);

    // indice absolu du tithi en cours a l'aube du jour civil jdn
    static long TibTithi(long jdn)
    {
        long x = (jdn * TibEchDate - TibM0) / 11135;
        long cible = jdn * TibEchVraie;
        while (TibDateVraie(x - 1) > cible) x--;
        while (TibDateVraie(x) <= cible) x++;
        while (true)
        {
            if (jdn <= TibJourCivil(x - 1)) x--;
            else if (jdn > TibJourCivil(x)) x++;
            else return x;
        }
    }

    // date tibetaine d'un jour civil (resultat)
    public class DateTib
    {
        public int Annee, Mois, Jour;   // jour = jour lunaire 1..30
        public bool MoisBissextile;     // mois double (leap, le premier du couple)
        public int Occurrence;          // 1 = normale ou 1re occurrence, 2 = 2e
        public bool JourDouble;         // le meme jour lunaire couvre deux aubes
        public bool JourPrecedentOmis;  // le jour lunaire precedent n'existe pas
        // ---- les 4 piliers (indices dans AnimauxTib / ElementsTib) ----
        public int MoisAnimal = -1, MoisElem = -1;
        public int JourAnimal = -1, JourElem = -1;
        public int HeureAnimal = -1, HeureElem = -1;
        public int HeureDebut = -1;     // debut de la double-heure (0, 2, ... 22)
        public int JourSemaine = -1;    // 0 = dimanche ... 6 = samedi (jour tibetain 5h-5h)
        public int Gyoukar = -1;        // mansion lunaire 0..26 a l'instant de naissance
    }

    // date tibetaine Phugpa du jour de naissance (tjd = julien UT)
    public static DateTib DateTibetaine(double tjd)
    {
        long jdn = (long)Math.Floor(tjd + 0.5);
        long x = TibTithi(jdn);
        long n = TibDiv(x - 1, 30);
        long cumul = TibDiv(TibP * n - TibBeta - 1, TibQ) + 1 + 3;
        long cumulSuiv = TibDiv(TibP * (n + 1) - TibBeta - 1, TibQ) + 1 + 3;
        long finPrec = TibJourCivil(x - 1);
        return new DateTib
        {
            Annee = 1927 + (int)TibDiv(cumul - TibMod(cumul - 1, 12) - 1, 12),
            Mois = (int)(TibMod(cumul - 1, 12) + 1),
            Jour = (int)(TibMod(x - 1, 30) + 1),
            MoisBissextile = (cumulSuiv == cumul),
            Occurrence = (int)(jdn - finPrec),
            JourDouble = (TibJourCivil(x) > jdn),
            JourPrecedentOmis = (finPrec == TibJourCivil(x - 2))
        };
    }

    // ---- planete du jour et 27 constellations lunaires (gyoukar) ----
    // noms d'apres le VaiDurya dKar po / Pawo Tsuklag Threngwa (kalacakra.org)
    // planete du jour (jour de semaine ; la journee tibetaine va de 5 h a 5 h)
    public static readonly string[] PlanetesJourTib =
        { "Nyima", "Dawa", "Migmar", "Lhakpa", "Phurbu", "Pasang", "Penpa" };
    public static readonly string[] PlanetesJourFr =
        { "Soleil", "Lune", "Mars", "Mercure", "Jupiter", "Venus", "Saturne" };

    // les 27 mansions lunaires (rgyu skar), 13 deg 20 min chacun a partir
    // du 0 degree Belier sideral ; maitres planetaires traditionnels
    public static readonly string[] GyoukarTib =
        { "tha skar", "bra nye", "smin drug", "snar ma", "mgo", "lag", "nabs so",
          "rgyal", "skag", "mchu", "gre", "dbo", "me bzhi", "nag pa", "sa ri",
          "sa ga", "lha mtshams", "snron", "snrubs", "chu stod", "chu smad",
          "gro bzhin", "mon gre", "mon gru", "khrums stod", "khrums smad", "nam gru" };
    public static readonly string[] GyoukarSkt =
        { "Ashvini", "Bharani", "Krittika", "Rohini", "Mrigashiras", "Ardra", "Punarvasu",
          "Pushya", "Ashlesha", "Magha", "Purvaphalguni", "Uttaraphalguni", "Hasta",
          "Chitra", "Swati", "Vishakha", "Anuradha", "Jyeshtha", "Mula", "Purvashadha",
          "Uttarashadha", "Shravana", "Dhanishtha", "Shatabhishaj", "Purvabhadrapada",
          "Uttarabhadrapada", "Revati" };
    public static readonly string[] GyoukarMaitre =
        { "Soleil", "Lune", "Mars", "Mercure", "Jupiter", "Venus", "Saturne",
          "Soleil", "Lune", "Mars", "Mercure", "Jupiter", "Venus", "Saturne",
          "Soleil", "Lune", "Mars", "Mercure", "Jupiter", "Venus", "Saturne",
          "Soleil", "Mars", "Mercure", "Jupiter", "Venus", "Saturne" };

    // element du pilier "annee" d'une annee tibetaine (celui affiche,
    // regle BCB5 : anT = annee - 4, element = (anT mod 10) / 2)
    public static int ElementAnneeTib(int anneeTib)
    {
        int anT = anneeTib - 4;
        return ((((anT % 10) + 10) % 10) / 2);
    }

    // ---- les 4 piliers : element + animal du mois, du jour, de l'heure ----
    // regles elementaires tibetaines (Dondrub Dorje / tibastro.be, valide
    // sur son exemple 2012 : Eau Dragon / mois 5 Metal Singe / jour 6
    // Eau Mouton / 07h Feu Dragon ; voir aussi Berzin, studybuddhism) :
    // - mois : signes fixes (1 = Dragon ... 11 = Tigre, 12 = Lievre) ;
    //   les mois 11-12 prennent l'enfant de l'element de l'annee qui suit,
    //   puis un enfant de plus par paire de mois (1-2, 3-4, ...) ; un mois
    //   bissextile reprend la combinaison du mois qu'il double ;
    // - jour : date lunaire 1-30 du calendrier Phugpa ; les mois impairs
    //   (masculins) commencent au Tigre, les pairs (feminins) au Singe ;
    //   l'element du jour 1 est l'enfant de l'element du mois, puis un
    //   enfant de plus par jour (les elements ne vont pas par paires) ;
    // - heure : journee tibetaine de 5 h (aube) a 5 h, 12 doubles-heures
    //   (05-07 Lievre ... 23-01 Souris ... 03-05 Tigre) ; l'element de la
    //   premiere periode est l'enfant de l'element du jour, puis un enfant
    //   par periode. Heure solaire locale reconstruite depuis le Tjd.
    public static DateTib DateTibetainePiliers(Carte c)
    {
        // heure solaire locale (longitude est positive) ; la journee
        // tibetaine commence a 5 h : avant, on est encore dans la
        // journee tibetaine precedente. Unite : le Tjd est en JOURS,
        // le decalage horaire de la longitude est lon/15 HEURES, soit
        // lon/360 JOURS (erreur d'unite corrigee : lon/15 jours
        // decalait l'heure de plusieurs heures).
        double local = c.Tjd + c.LonGeo / 360.0;
        // Tjd base midi (partie entiere = 12 h) : + 0,5 jour pour compter
        // l'heure locale en heures depuis minuit (sinon decalage de 12 h)
        double h = (local + 0.5 - Math.Floor(local + 0.5)) * 24.0;
        var d = DateTibetaine(h < 5.0 ? c.Tjd - 1.0 : c.Tjd);

        // pilier du mois
        int m = d.Mois;
        d.MoisAnimal = (m + 3) % 12;
        if (m >= 11)
            d.MoisElem = (ElementAnneeTib(d.Annee + 1) + 1) % 5;
        else
            d.MoisElem = (ElementAnneeTib(d.Annee) + 2 + (m - 1) / 2) % 5;

        // pilier du jour
        d.JourAnimal = ((m % 2 == 1 ? 2 : 8) + d.Jour - 1) % 12;
        d.JourElem = (d.MoisElem + d.Jour) % 5;

        // pilier de l'heure (doubles-heures compte a partir de 5 h)
        int k = (((int)Math.Floor(h) - 5) + 24) % 24 / 2;
        d.HeureAnimal = (3 + k) % 12;
        d.HeureElem = (d.JourElem + 1 + k) % 5;
        d.HeureDebut = (5 + 2 * k) % 24;

        // planete du jour : jour de semaine du jour tibetain (JDN 0 = lundi)
        long jdnTib = (long)Math.Floor((h < 5.0 ? c.Tjd - 1.0 : c.Tjd) + 0.5);
        d.JourSemaine = (int)((jdnTib + 1) % 7);

        // gyoukar : mansion de la Lune en longitude siderale Lahiri
        // (reconstruite : lon tropicale = c.Lon + c.Ayanamsa du referentiel
        // d'affichage, puis on retire l'ayanamsa Lahiri, quelles que soient
        // les preferences de zodiaque)
        SwissEph.SetSidMode(SwissEph.SE_SIDM_LAHIRI);
        double ayL = SwissEph.AyanamsaUt(c.Tjd);
        double lonLun = Norme360(c.Lon[1] + c.Ayanamsa - ayL);
        d.Gyoukar = (int)(lonLun / (360.0 / 27.0));
        return d;
    }

    // ---- bag rtsis : compatibilite de couple ----
    // protocole documente (tibastro.be, Dondrub Dorje ; Berzin) : relation
    // des elements et des animaux de naissance, puis comparaison des cinq
    // forces : Sok et Lungta pour l'homme (il doit assurer hors du foyer,
    // il lui faut vitalite et chance), Lus et Wangtang pour la femme
    // (elle donne naissance et tient la maison). La notation detaillee
    // "pebbles" (O/X) de tibastro n'est pas publique : on indique pour
    // chaque force la relation (mere = soutien, fils = depense, ami =
    // chance, ennemi = obstacle, meme = neutre) et un bilan general.
    public static List<string> BagRtsis(Carte h, Carte f, string nomH, string nomF)
    {
        var res = new List<string>();
        double lo; int anH, anF;
        TempsTibetain(h, out lo, out anH);
        TempsTibetain(f, out lo, out anF);
        int atH = anH - 4, atF = anF - 4;
        int anH12 = ((atH % 12) + 12) % 12, anF12 = ((atF % 12) + 12) % 12;
        int elH = (((atH % 10) + 10) % 10) / 2, elF = (((atF % 10) + 10) % 10) / 2;
        res.Add(string.Format(Textes.T("{0} : {1} {2} (annee tibetaine {3})"), nomH, Textes.T(ElementsTib[elH]), Textes.T(AnimauxTib[anH12]), anH));
        res.Add(string.Format(Textes.T("{0} : {1} {2} (annee tibetaine {3})"), nomF, Textes.T(ElementsTib[elF]), Textes.T(AnimauxTib[anF12]), anF));
        res.Add("");
        int rEl = RelationElements(elH, elF);
        res.Add(string.Format(Textes.T("Elements : l'element de {0} est {1} de celui de {2} ; {2} par rapport a {0} : {3}"),
                nomF, Textes.T(RelationsCinqForces[rEl]), nomH, Textes.T(RelationsCinqForces[RelationElements(elF, elH)])));
        int da = ((anF12 - anH12) % 12 + 12) % 12;
        string relAn = da == 0 ? Textes.T("meme animal")
                     : (da == 4 || da == 8) ? Textes.T("triade harmonieuse")
                     : da == 6 ? Textes.T("opposition (desaccord)") : Textes.T("neutre");
        res.Add(Textes.T("Animaux : ") + relAn);
        res.Add("");
        var fH = CinqForces(anH); var fF = CinqForces(anF);
        int rS = RelationElements(fH.sok, fF.sok);
        int rG = RelationElements(fH.lungta, fF.lungta);
        int rL = RelationElements(fF.lus, fH.lus);
        int rW = RelationElements(fF.wang, fH.wang);
        res.Add(Textes.T("Cinq forces (relation de l'element de l'autre au sien) :"));
        res.Add(string.Format(Textes.T("  Sok (homme {0} / femme {1}) : {2}"), Textes.T(ElementsTib[fH.sok]), Textes.T(ElementsTib[fF.sok]), Textes.T(RelationsCinqForces[rS])));
        res.Add(string.Format(Textes.T("  Lungta (homme {0} / femme {1}) : {2}"), Textes.T(ElementsTib[fH.lungta]), Textes.T(ElementsTib[fF.lungta]), Textes.T(RelationsCinqForces[rG])));
        res.Add(string.Format(Textes.T("  Lus (femme {0} / homme {1}) : {2}"), Textes.T(ElementsTib[fF.lus]), Textes.T(ElementsTib[fH.lus]), Textes.T(RelationsCinqForces[rL])));
        res.Add(string.Format(Textes.T("  Wangtang (femme {0} / homme {1}) : {2}"), Textes.T(ElementsTib[fF.wang]), Textes.T(ElementsTib[fH.wang]), Textes.T(RelationsCinqForces[rW])));
        res.Add("");
        int fav = 0, def = 0;
        foreach (int r in new int[] { rS, rG, rL, rW })
        {
            if (r == 4 || r == 2) fav++;
            else if (r == 3 || r == 1) def++;
        }
        res.Add(string.Format(Textes.T("Bilan : {0} relation(s) favorable(s) (mere, ami), {1} defavorable(s) (ennemi, fils)."), fav, def));
        res.Add(Textes.T("Interpretation de l'union non incluse dans la version open source ") +
                Textes.T("(remplacement traditionnel ou texte personnel en preparation)."));
        return res;
    }

    // relation de l'element de l'annee avec celui de la naissance pour une
    // force : indice = (elemCourant - elemNaissance) mod 5 dans l'ordre de
    // generation (Bois->Feu->Terre->Metal->Eau) : 0 = meme element
    // (neutre), 1 = fils (depense), 2 = ami (chance), 3 = ennemi
    // (obstacle), 4 = mere (soutien).
    public static int RelationElements(int elemNaissance, int elemCourant)
        => ((elemCourant - elemNaissance) % 5 + 5) % 5;

    public static readonly string[] RelationsCinqForces =
        { "neutre", "d\u00e9pense", "chance", "obstacle", "soutien" };

    // positions planetaires a une date donnee (midi TU), pour l'affichage
    // "positions actuelles" sur le pourtour de la roue (planact du BCB5).
    // 10 planetes + noeud nord selon preference ; SANS asteroides,
    // Lilith ni etoiles fixes.
    public static List<Corps> PositionsActuelles(DateTime date)
    {
        var res = new List<Corps>();
        double tjd = SwissEph.Julday(date.Year, date.Month, date.Day, 12.0);
        double ay = 0;
        if (Prefs.Zodiaque > 0)
        {
            SwissEph.SetSidMode(Prefs.Zodiaque == 2 ? SwissEph.SE_SIDM_FAGAN_BRADLEY
                                                    : SwissEph.SE_SIDM_LAHIRI);
            ay = SwissEph.AyanamsaUt(tjd);
        }
        var xx = new double[6];
        var serr = new StringBuilder(256);
        for (int i = 0; i <= 9; i++)
        {
            int ret = SwissEph.CalcUt(tjd, i, SwissEph.SEFLG_SWIEPH | SwissEph.SEFLG_SPEED, xx, serr);
            if (ret < 0)
                ret = SwissEph.CalcUt(tjd, i, SwissEph.SEFLG_MOSEPH | SwissEph.SEFLG_SPEED, xx, serr);
            if (ret < 0) continue;
            res.Add(new Corps
            {
                Nom = "",
                Glyphe = GlyphesPlanetes[i],
                Lon = Norme360(xx[0] - ay),
                Vit = xx[3],
                Retro = xx[3] < 0,
                Genre = 4
            });
        }
        if (Prefs.Noeuds != 0)
        {
            int id = Prefs.Noeuds == 1 ? SwissEph.SE_MEAN_NODE : SwissEph.SE_TRUE_NODE;
            int ret = SwissEph.CalcUt(tjd, id, SwissEph.SEFLG_SWIEPH | SwissEph.SEFLG_SPEED, xx, serr);
            if (ret < 0)
                ret = SwissEph.CalcUt(tjd, id, SwissEph.SEFLG_MOSEPH | SwissEph.SEFLG_SPEED, xx, serr);
            if (ret >= 0)
                res.Add(new Corps
                {
                    Nom = "",
                    Glyphe = "\u260a",
                    Lon = Norme360(xx[0] - ay),
                    Vit = xx[3],
                    Retro = xx[3] < 0,
                    Genre = 4
                });
        }
        return res;
    }

    // directions symboliques : liste des evenements (aspect d'une planete
    // dirigee a un point natal) tries par age.
    // Convention du BCB5 (SetDS) : la planete dirigee lon_i + arc atteint
    // la cible lon_j avec l'angle de l'aspect ; recurrence tous les 360 deg.
    // Cibles : les corps nataux + ASC et MC (conjonction seulement).
    // Cle de calcul (choix de l'utilisateur) :
    //   0 : 1 degre = 1 an (regle classique)
    //   1 : pas moyen du Soleil = 1 an (cle de Naibod, 360/365.2422 deg)
    //   2 : pas du Soleil de naissance = 1 an (vitesse journaliere natale)
    public static List<string> DirectionsSymboliques(Carte c, Theme th, int anDebut, int anFin, int cle = 0)
    {
        var res = new List<string>();

        // corps diriges : 10 planetes + noeud nord (pas d'asteroides,
        // d'etoiles ni de noeud sud)
        var corps = new List<(string nom, string glyphe, double lon)>();
        for (int i = 0; i <= 9; i++) corps.Add((Textes.T(NomsPlanetes[i]), GlyphesPlanetes[i], Norme360(c.Lon[i])));
        foreach (var ex in c.Extra)
        {
            if (ex.Genre == 0 && ex.Nom.Contains("nord"))
                corps.Add((Textes.T(ex.Nom), "\u260a", Norme360(ex.Lon)));
            if (ex.Genre == 1 && Prefs.Lilith > 0)
                corps.Add((Textes.T(ex.Nom), "\u26b8", Norme360(ex.Lon)));
        }

        // cibles : les memes + ASC et MC
        var cibles = new List<(string nom, string glyphe, double lon)>(corps);
        cibles.Add(("ASC", "AC", Norme360(c.Asc)));
        cibles.Add(("MC", "MC", Norme360(c.Mc)));

        DateTime dt = DateTime.ParseExact(th.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        int anNaissance = dt.Year;
        double ageDebut = Math.Max(0, anDebut - anNaissance);
        double ageFin = Math.Min(120, anFin - anNaissance);
        if (ageFin < ageDebut) return res;

        // pas annuel du corps dirige (degres/an) selon la cle demandee
        double pas = cle == 1 ? 360.0 / 365.2422
                   : cle == 2 ? Math.Max(0.05, Math.Abs(c.Vit[0]))
                   : 1.0;

        string[] nomsAsp = { "conjonction", "sextile", "carr\u00e9", "trigone", "opposition",
                             "semi-sextile", "semi-carr\u00e9", "quintile", "sesquicarr\u00e9", "biquintile", "quinconce" };
        double[] angle = { 0, 60, 90, 120, 180 };   // aspects majeurs uniquement
        int n = 5;

        var evenements = new List<(double age, string txt)>();
        for (int i = 0; i < corps.Count; i++)
        {
            for (int j = 0; j < cibles.Count; j++)
            {
                for (int k = 0; k < n; k++)
                {
                    if (i == j && k == 0) continue;
                    if (j >= corps.Count && k != 0) continue;   // ASC/MC : conjonction seulement
                    // age exact ou la planete dirigee (lon_i + age, qui avance
                    // de 1 degre par an) forme l'aspect k avec la cible : elle
                    // est alors en (lon_cible + angle), cote direct
                    double age0 = Norme360(cibles[j].lon + angle[k] - corps[i].lon);
                    for (double arc = age0; ; arc += 360)
                    {
                        double a = arc / pas;
                        if (a > ageFin) break;
                        if (a < ageDebut) continue;
                        if (a < 1) continue;    // age 0 = theme natal : exclu
                        int annee = anNaissance + (int)Math.Floor(a);
                        string libelle = a < 2 ? Textes.T("1 an") : string.Format(Textes.T("{0:0} ans"), Math.Floor(a));
                        evenements.Add((a, string.Format("{0} \u2014 {1} : {2} {3} {4}  ({5} {6} {7})",
                            libelle, annee, corps[i].nom, Textes.T(nomsAsp[k]), cibles[j].nom,
                            corps[i].glyphe, GlyphesAspects[k], cibles[j].glyphe)));
                    }
                }
            }
        }
        evenements.Sort((x, y) => x.age.CompareTo(y.age));
        foreach (var ev in evenements) res.Add(ev.txt);
        return res;
    }

    // directions secondaires (progressions) : 1 jour apres la naissance =
    // 1 an de vie (convention du BCB5 : tjd + i). Une planete progressee
    // avance dans l'annee de sa vitesse journaliere (deg/jour ~ deg/an) ;
    // l'evenement est date par interpolation dans l'annee. Cibles : corps
    // nataux + ASC/MC (conjonction seulement).
    public static List<string> DirectionsSecondaires(Carte c, Theme th, int anDebut, int anFin)
    {
        var res = new List<string>();
        DateTime dt = DateTime.ParseExact(th.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        int anNaissance = dt.Year;
        double ageDebut = Math.Max(0, anDebut - anNaissance);
        double ageFin = Math.Min(120, anFin - anNaissance);
        if (ageFin < ageDebut) return res;

        // cibles natales : 10 planetes + noeud nord + ASC + MC (pas
        // d'asteroides, d'etoiles ni de noeud sud)
        var cibles = new List<(string nom, string glyphe, double lon)>();
        for (int i = 0; i <= 9; i++) cibles.Add((Textes.T(NomsPlanetes[i]), GlyphesPlanetes[i], Norme360(c.Lon[i])));
        foreach (var ex in c.Extra)
        {
            if (ex.Genre == 0 && ex.Nom.Contains("nord"))
                cibles.Add((Textes.T(ex.Nom), "\u260a", Norme360(ex.Lon)));
            if (ex.Genre == 1 && Prefs.Lilith > 0)
                cibles.Add((Textes.T(ex.Nom), "\u26b8", Norme360(ex.Lon)));
        }
        cibles.Add(("ASC", "AC", Norme360(c.Asc)));
        cibles.Add(("MC", "MC", Norme360(c.Mc)));
        int nbCorps = cibles.Count - 2;     // ASC/MC : conjonction seulement

        string[] nomsAsp = { "conjonction", "sextile", "carr\u00e9", "trigone", "opposition" };
        double[] angle = { 0, 60, 90, 120, 180 };   // aspects majeurs uniquement
        int n = 5;

        var evenements = new List<(double age, string txt)>();
        var xx = new double[6];
        var serr = new StringBuilder(256);
        for (int annee = (int)Math.Ceiling(ageDebut); annee <= (int)ageFin; annee++)
        {
            double tjd = c.Tjd + annee;     // 1 jour = 1 an
            double ay = 0;
            if (Prefs.Zodiaque > 0)
            {
                SwissEph.SetSidMode(Prefs.Zodiaque == 2 ? SwissEph.SE_SIDM_FAGAN_BRADLEY
                                                        : SwissEph.SE_SIDM_LAHIRI);
                ay = SwissEph.AyanamsaUt(tjd);
            }
            for (int j = 0; j <= 9; j++)    // planetes progressees
            {
                int ret = SwissEph.CalcUt(tjd, j, SwissEph.SEFLG_SWIEPH | SwissEph.SEFLG_SPEED, xx, serr);
                if (ret < 0)
                    ret = SwissEph.CalcUt(tjd, j, SwissEph.SEFLG_MOSEPH | SwissEph.SEFLG_SPEED, xx, serr);
                if (ret < 0) continue;
                double prog = Norme360(xx[0] - ay);
                double vit = Math.Abs(xx[3]);
                if (vit < 0.0001) vit = 0.0001;
                for (int x = 0; x < cibles.Count; x++)
                {
                    for (int k = 0; k < n; k++)
                    {
                        if (j == x && k == 0) continue;
                        if (x >= nbCorps && k != 0) continue;
                        // la planete progressee atteint la cible+angle dans
                        // l'annee si l'ecart est couvert par sa vitesse
                        double delta = Norme360(cibles[x].lon + angle[k] - prog);
                        if (delta <= vit)
                        {
                            // planete progressee retrograde : le vrai
                            // croisement a eu lieu AVANT l'anniversaire
                            // (limite connue : croisement rate si la vitesse
                            // varie trop dans l'annee, pres d'une station)
                            double age = xx[3] < 0 ? annee - delta / vit
                                                   : annee + delta / vit;
                            if (age < ageDebut || age > ageFin) continue;
                            int an = anNaissance + (int)Math.Floor(age);
                            string libelle = age < 2 ? Textes.T("1 an") : string.Format(Textes.T("{0:0} ans"), Math.Floor(age));
                            evenements.Add((age, string.Format("{0} \u2014 {1} : {2} {3} {4}  ({5} {6} {7})",
                                libelle, an, Textes.T(NomsPlanetes[j]), Textes.T(nomsAsp[k]), cibles[x].nom,
                                GlyphesPlanetes[j], GlyphesAspects[k], cibles[x].glyphe)));
                        }
                    }
                }
            }
        }
        evenements.Sort((x, y) => x.age.CompareTo(y.age));
        foreach (var ev in evenements) res.Add(ev.txt);
        return res;
    }

    // directions primaires : portage fidele du cas MDirPri du BCB5
    // (giastro.cpp). 1 degre d'arc oblique = 1 an (cle de Naibod).
    // Corps dirige : RA, declinaison (avec latitude planetaire), distance
    // au meridien, pole, ascension oblique ao1. Cible (latitude nulle) :
    // ascension oblique ao2 ; evenement quand arc = ao2 - ao1.
    // Les positions TROPICALES sont recalculees ici : l'ayanamsa du
    // zodiaque sideral ne doit pas entrer dans la trigonometrie.
    public static List<string> DirectionsPrimaires(Carte c, Theme th, int anDebut, int anFin)
    {
        var res = new List<string>();
        DateTime dt = DateTime.ParseExact(th.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        int anNaissance = dt.Year;
        double ageDebut = Math.Max(0, anDebut - anNaissance);
        double ageFin = Math.Min(360, anFin - anNaissance);   // arc <= 360 degres
        if (ageFin < ageDebut) return res;

        const double eps = 0.4091342655;      // obliquite (comme le BCB5)
        double phi = c.Lat * Math.PI / 180.0; // latitude geographique
        double PI = Math.PI;

        // positions tropicales a la naissance
        var xx = new double[6];
        var serr = new StringBuilder(256);
        var lonPl = new double[10];
        var latPl = new double[10];
        for (int i = 0; i <= 9; i++)
        {
            int ret = SwissEph.CalcUt(c.Tjd, i, SwissEph.SEFLG_SWIEPH | SwissEph.SEFLG_SPEED, xx, serr);
            if (ret < 0)
                ret = SwissEph.CalcUt(c.Tjd, i, SwissEph.SEFLG_MOSEPH | SwissEph.SEFLG_SPEED, xx, serr);
            if (ret < 0) return res;
            lonPl[i] = Norme360(xx[0]);
            latPl[i] = xx[1];
        }
        var cusp = new double[37];
        var ascmc = new double[10];
        if (SwissEph.Houses(c.Tjd, c.Lat, c.LonGeo, (int)Prefs.DomCode, cusp, ascmc) < 0) return res;
        double ascT = Norme360(ascmc[0]), mcT = Norme360(ascmc[1]);

        // RAMC (ascension droite du meridien) deduite du MC tropical :
        // RA = atan2(sin(MC)·cos(eps), cos(MC))
        double armc = Math.Atan2(Math.Sin(mcT * Math.PI / 180.0) * Math.Cos(eps),
                                 Math.Cos(mcT * Math.PI / 180.0));

        // corps diriges et cibles : 10 planetes (+ noeud selon preference)
        // avec latitude, puis ASC et MC (latitude nulle)
        var noms = new List<string>();
        var glyD = new List<string>();
        var lonD = new List<double>();      // degres
        var latD = new List<double>();      // degres
        for (int i = 0; i <= 9; i++)
        {
            noms.Add(Textes.T(NomsPlanetes[i])); glyD.Add(GlyphesPlanetes[i]);
            lonD.Add(lonPl[i]); latD.Add(latPl[i]);
        }
        if (Prefs.Noeuds != 0)
            foreach (var ex in c.Extra)
                if (ex.Genre == 0 && ex.Nom.Contains("nord"))
                {
                    // noeud tropical = noeud sidereal + ayanamsa
                    SwissEph.SetSidMode(Prefs.Zodiaque == 2 ? SwissEph.SE_SIDM_FAGAN_BRADLEY
                                                            : SwissEph.SE_SIDM_LAHIRI);
                    double ay = Prefs.Zodiaque > 0 ? SwissEph.AyanamsaUt(c.Tjd) : 0;
                    noms.Add(Textes.T(ex.Nom)); glyD.Add("\u260a");
                    lonD.Add(Norme360(ex.Lon + ay)); latD.Add(0);
                    break;
                }
        if (Prefs.Lilith > 0)
            foreach (var ex in c.Extra)
                if (ex.Genre == 1)
                {
                    // Lilith tropicale = Lilith sidereal + ayanamsa ; latitude
                    // negligee (nulle pour la moyenne, faible pour la vraie)
                    SwissEph.SetSidMode(Prefs.Zodiaque == 2 ? SwissEph.SE_SIDM_FAGAN_BRADLEY
                                                            : SwissEph.SE_SIDM_LAHIRI);
                    double ayL = Prefs.Zodiaque > 0 ? SwissEph.AyanamsaUt(c.Tjd) : 0;
                    noms.Add(Textes.T(ex.Nom)); glyD.Add("\u26b8");
                    lonD.Add(Norme360(ex.Lon + ayL)); latD.Add(0);
                    break;
                }
        noms.Add("ASC"); glyD.Add("AC"); lonD.Add(ascT); latD.Add(0);
        noms.Add("MC"); glyD.Add("MC"); lonD.Add(mcT); latD.Add(0);
        int nbCorps = noms.Count - 2;       // ASC/MC : conjonction seulement

        string[] nomsAsp = { "conjonction", "sextile", "carr\u00e9", "trigone", "opposition" };
        double[] angle = { 0, 60, 90, 120, 180 };   // aspects majeurs uniquement
        int n = 5;

        var evenements = new List<(double age, string txt)>();
        for (int i = 0; i < noms.Count; i++)
        {
            // --- corps dirige : dec, RA, distance au meridien, pole, ao1 ---
            double lon1 = lonD[i] * Math.PI / 180.0, lat1 = latD[i] * Math.PI / 180.0;
            double dec1 = Math.Asin(Math.Cos(eps) * Math.Sin(lat1) + Math.Sin(eps) * Math.Cos(lat1) * Math.Sin(lon1));
            // RA par atan2 : quadrant exact meme pres de 0 deg Belier pour
            // les corps de forte latitude (Pluton)
            double ar1 = Math.Atan2(Math.Sin(lon1) * Math.Cos(eps) - Math.Tan(lat1) * Math.Sin(eps),
                                    Math.Cos(lon1));
            if (ar1 < 0) ar1 += 2 * PI;
            double dm1 = ar1 - armc; dm1 %= 2 * PI; if (dm1 < 0) dm1 += 2 * PI;
            if (dm1 > PI) dm1 -= 2 * PI;        // angle horaire signe (est < 0)
            double h = Math.Abs(dm1);           // |angle horaire|, sans repli
            // pole exact du cercle de position (astre + points nord/sud de
            // l'horizon) ; son signe suit le cote : est -> positif (ascension
            // oblique), ouest -> negatif (descension)
            double t = Math.Tan(dec1) * Math.Tan(phi);
            double D = Math.Sqrt((t + Math.Cos(h)) * (t + Math.Cos(h)) + Math.Sin(h) * Math.Sin(h));
            double pole = Math.Sign(Math.Sin(phi) * Math.Sin(dm1))
                          * Math.Atan(Math.Abs(Math.Tan(phi) * Math.Sin(h)) / D);
            double da1 = Math.Asin(Math.Max(-1, Math.Min(1, Math.Tan(dec1) * Math.Tan(pole))));
            double ao1 = ar1 - da1;             // AO/OD = RA - DA (DA signee)

            // --- cibles : ascension oblique ao2 (latitude nulle) ---
            for (int j = 0; j < noms.Count; j++)
            {
                for (int k = 0; k < n; k++)
                {
                    if (i == j && k == 0) continue;
                    if (j >= nbCorps && k != 0) continue;
                    double pla = Norme360(lonD[j] + angle[k]) * Math.PI / 180.0;
                    double dec2 = Math.Asin(Math.Sin(eps) * Math.Sin(pla));
                    double ar2 = Math.Acos(Math.Max(-1, Math.Min(1, Math.Cos(pla) / Math.Cos(dec2))));
                    if (Norme360(lonD[j] + angle[k]) >= 180) ar2 = 2 * PI - ar2;
                    double da2 = Math.Asin(Math.Max(-1, Math.Min(1, Math.Tan(pole) * Math.Tan(dec2))));
                    double ao2 = ar2 - da2;     // AO = RA - DA (DA signee)
                    double arc = (ao2 - ao1) * 180.0 / PI;
                    if (arc < 0) arc += 360;
                    if (arc < 1) continue;              // age 0 = theme natal : exclu
                    if (arc < ageDebut || arc > ageFin) continue;
                    int an = anNaissance + (int)Math.Floor(arc);
                    string libelle = arc < 2 ? Textes.T("1 an") : string.Format(Textes.T("{0:0} ans"), Math.Floor(arc));
                    evenements.Add((arc, string.Format("{0} \u2014 {1} : {2} {3} {4}  ({5} {6} {7})",
                        libelle, an, noms[i], Textes.T(nomsAsp[k]), noms[j],
                        glyD[i], GlyphesAspects[k], glyD[j])));
                }
            }
        }
        evenements.Sort((x, y) => x.age.CompareTo(y.age));
        foreach (var ev in evenements) res.Add(ev.txt);
        return res;
    }

    // noeuds lunaires, Lilith, asteroides, etoiles fixes selon les preferences
    static void CalculeExtras(Carte c, double tjd)
    {
        var serr = new StringBuilder(256);
        var xx = new double[6];
        int flag = SwissEph.SEFLG_SWIEPH | SwissEph.SEFLG_SPEED;

        if (Prefs.Noeuds > 0)
        {
            int ipl = Prefs.Noeuds == 1 ? SwissEph.SE_MEAN_NODE : SwissEph.SE_TRUE_NODE;
            int ret = SwissEph.CalcUt(tjd, ipl, flag, xx, serr);
            if (ret < 0) ret = SwissEph.CalcUt(tjd, ipl, SwissEph.SEFLG_MOSEPH | SwissEph.SEFLG_SPEED, xx, serr);
            if (ret >= 0)
            {
                string nom = Prefs.Noeuds == 1 ? "Noeud nord moyen" : "Noeud nord vrai";
                c.Extra.Add(new Corps { Nom = nom, Glyphe = "☊", Lon = xx[0], Vit = xx[3],
                                        Retro = xx[3] < 0, Genre = 0 });
                // noeud sud : point oppose du noeud nord
                c.Extra.Add(new Corps { Nom = nom.Replace("nord", "sud"), Glyphe = "☋",
                                        Lon = Norme360(xx[0] + 180.0), Vit = xx[3],
                                        Retro = xx[3] < 0, Genre = 0 });
            }
        }

        if (Prefs.Lilith > 0)
        {
            int ipl = Prefs.Lilith == 1 ? SwissEph.SE_MEAN_APOG : SwissEph.SE_OSCU_APOG;
            int ret = SwissEph.CalcUt(tjd, ipl, flag, xx, serr);
            if (ret < 0) ret = SwissEph.CalcUt(tjd, ipl, SwissEph.SEFLG_MOSEPH | SwissEph.SEFLG_SPEED, xx, serr);
            if (ret >= 0)
                c.Extra.Add(new Corps { Nom = Prefs.Lilith == 1 ? "Lilith moyenne" : "Lilith vraie",
                                        Glyphe = "⚸", Lon = xx[0], Vit = xx[3],
                                        Retro = xx[3] < 0, Genre = 1 });
        }

        if (Prefs.Asteroides)
        {
            int[] ids = { SwissEph.SE_CHIRON, SwissEph.SE_CERES, SwissEph.SE_PALLAS, SwissEph.SE_JUNO, SwissEph.SE_VESTA };
            string[] noms = { "Chiron", "Cérès", "Pallas", "Junon", "Vesta" };
            string[] glyphes = { "\u26b7", "⚳", "⚴", "⚵", "⚶" };
            int nbAst = 0;
            string derErreur = "";
            for (int k = 0; k < 5; k++)
            {
                int ret = SwissEph.CalcUt(tjd, ids[k], flag, xx, serr);
                if (ret >= 0)
                {
                    nbAst++;
                    c.Extra.Add(new Corps { Nom = noms[k], Glyphe = glyphes[k], Lon = xx[0],
                                            Vit = xx[3], Retro = xx[3] < 0, Genre = 2 });
                }
                else if (ret > -2) derErreur = serr.ToString().Trim();
            }
            if (nbAst == 0)
                c.Notes.Add(Textes.T("Chiron et astéroïdes : calcul impossible") +
                            (derErreur != "" ? " (" + derErreur + ")" : "") +
                            Textes.T(". Vérifiez que le payload local n'a pas été modifié après le démarrage."));
        }

        if (Prefs.Etoiles)
        {
            int nbEtoiles = 0;
            string derErreur = "";
            foreach (string nomBrut in Prefs.NomsEtoiles.Split(','))
            {
                string nom = nomBrut.Trim();
                if (nom == "") continue;
                int ret = SwissEph.FixStar(nom, tjd, flag, xx, serr);
                if (ret >= 0)
                {
                    nbEtoiles++;
                    c.Extra.Add(new Corps { Nom = nom, Glyphe = "★", Lon = xx[0],
                                            Vit = 0, Retro = false, Genre = 3 });
                }
                else if (ret > -2) derErreur = serr.ToString().Trim();
                else if (SwissEph.Charge() && !SwissEph.FixStarDisponible())
                    derErreur = Textes.T("fonction swe_fixstar absente de la Swiss Ephemeris (swedll64.dll)");
            }
            if (nbEtoiles == 0)
                c.Notes.Add(Textes.T("Étoiles fixes : aucune trouvée") +
                            (derErreur != "" ? " (" + derErreur + ")" : "") +
                            Textes.T(". Vérifiez que le payload local n'a pas été modifié après le démarrage."));
        }
    }

    // aspects entre planetes : retourne liste (i, j, type)
    // types : 0 conjonction, 1 sextile, 2 carre, 3 trigone, 4 opposition
    public struct Aspect
    {
        public int I, J, Type;
        public double Orb;
    }

    public static List<Aspect> Aspects(Carte c)
    {
        // 0-4 : aspects majeurs ; 5-10 : aspects mineurs (table du BCB5,
        // giastro.cpp t_asp : semi-sextile, semi-carre, quintile,
        // sesquicarre, biquintile, quinconce). Les mineurs ne sont pris
        // en compte que si la preference les active.
        var liste = new List<Aspect>();
        int[] type = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 };
        double[] angle = { 0, 60, 90, 120, 180, 30, 45, 72, 135, 144, 150 };
        double[] orb = Prefs.Orbes;   // orbes reglables en Preferences
        int n = Prefs.AspectsMineurs ? 11 : 5;
        for (int i = 0; i <= 9; i++)
        {
            for (int j = i + 1; j <= 9; j++)
            {
                double d = Math.Abs(Norme360(c.Lon[i] - c.Lon[j]));
                if (d > 180) d = 360 - d;
                for (int k = 0; k < n; k++)
                {
                    if (Math.Abs(d - angle[k]) <= orb[k])
                    {
                        liste.Add(new Aspect { I = i, J = j, Type = type[k], Orb = d - angle[k] });
                        break;      // le majeur a la priorite (teste en premier)
                    }
                }
            }
        }
        return liste;
    }

    // ---- transits annuels (MTAnn du BCB5 : TransitsAnnuel, giastro.cpp) ----
    // periode pendant laquelle une planete transite forme un aspect avec un
    // point du theme. Balayage jour par jour du 1er janvier de l'annee a 0h,
    // orbes de transit larges du BCB5 (table t_asp) : conj 10, sextile 4,
    // carre 5, trigone 6, opposition 8 ; mineurs 2/2/1/1/1/1 si la
    // preference les active.

    public class Transit
    {
        public string NomTrans = "", GlypheTrans = "";  // corps transitant
        public int Aspect;                               // 0..10 (indice TransSym)
        public string CibleNom = "", CibleGlyphe = "";   // point natal vise
        public int JourDebut, JourFin;                   // jours ecoules depuis le 1er janvier
        public int JourExact = -1;                       // jour de l'aspect exact (-1 si aucun)
    }

    public static readonly string[] TransSym =
        { "\u260c", "\u26b9", "\u25a1", "\u25b3", "\u260d",
          "\u26ba", "\u2220", "Q", "\u2220", "Q", "\u26bb" };

    static readonly double[] TransAngle = { 0, 60, 90, 120, 180, 30, 45, 72, 135, 144, 150 };
    static readonly double[] TransOrbe = { 10, 4, 5, 6, 8, 2, 2, 1, 1, 1, 1 };

    // indice d'aspect entre deux longitudes, ou -1 ; ecart a l'aspect exact
    static int AspectTransit(double lon1, double lon2, out double ecart)
    {
        double d = Math.Abs(Norme360(lon1 - lon2));
        if (d > 180) d = 360 - d;
        int n = Prefs.AspectsMineurs ? 11 : 5;
        for (int k = 0; k < n; k++)
        {
            ecart = d - TransAngle[k];
            if (Math.Abs(ecart) <= TransOrbe[k]) return k;
        }
        ecart = 999;
        return -1;
    }

    public static List<Transit> TransitsAnnuels(Carte c, int annee)
    {
        var res = new List<Transit>();
        if (c == null || !c.Ok) return res;
        double tjd0 = SwissEph.Julday(annee, 1, 1, 0.0);
        int nbJours = DateTime.IsLeapYear(annee) ? 366 : 365;

        // corps transitants : planetes lentes seulement (Mars a Pluton)
        // + Lilith selon la preference ; pas d'asteroides ni d'etoiles.
        // Soleil, Lune, Mercure, Venus et noeud lunaire bougent trop vite
        // pour une frise annuelle lisible (choix de l'utilisateur).
        var idx = new List<int>();
        var noms = new List<string>();
        var glyphes = new List<string>();
        for (int i = 4; i <= 9; i++) { idx.Add(i); noms.Add(NomsPlanetes[i]); glyphes.Add(GlyphesPlanetes[i]); }
        if (Prefs.Lilith > 0)
        {
            idx.Add(Prefs.Lilith == 1 ? SwissEph.SE_MEAN_APOG : SwissEph.SE_OSCU_APOG);
            noms.Add(Prefs.Lilith == 1 ? "Lilith moyenne" : "Lilith vraie"); glyphes.Add("\u26b8");
        }

        // cibles natales : 10 planetes + noeud nord + Lilith + ASC + MC
        var cibles = new List<(string nom, string glyphe, double lon)>();
        for (int i = 0; i <= 9; i++) cibles.Add((NomsPlanetes[i], GlyphesPlanetes[i], Norme360(c.Lon[i])));
        foreach (var ex in c.Extra)
        {
            if (ex.Genre == 0 && ex.Nom.Contains("nord")) cibles.Add((ex.Nom, "\u260a", Norme360(ex.Lon)));
            if (ex.Genre == 1 && Prefs.Lilith > 0) cibles.Add((ex.Nom, "\u26b8", Norme360(ex.Lon)));
        }
        cibles.Add(("ASC", "AC", Norme360(c.Asc)));
        cibles.Add(("MC", "MC", Norme360(c.Mc)));

        // positions journalieres de chaque corps transitant (calculees une
        // seule fois, reutilisees pour toutes les cibles)
        var xx = new double[6];
        var serr = new StringBuilder(256);
        var pos = new double[idx.Count][];
        for (int it = 0; it < idx.Count; it++)
        {
            pos[it] = new double[nbJours + 1];
            for (int jr = 0; jr <= nbJours; jr++)
            {
                int ret = SwissEph.CalcUt(tjd0 + jr, idx[it], SwissEph.SEFLG_SWIEPH | SwissEph.SEFLG_SPEED, xx, serr);
                if (ret < 0)
                    ret = SwissEph.CalcUt(tjd0 + jr, idx[it], SwissEph.SEFLG_MOSEPH | SwissEph.SEFLG_SPEED, xx, serr);
                pos[it][jr] = ret < 0 ? -1000 : Norme360(xx[0] - c.Ayanamsa);
            }
        }

        // detection des segments d'aspect, couple par couple
        for (int it = 0; it < idx.Count; it++)
        {
            for (int j = 0; j < cibles.Count; j++)
            {
                int s = -1, deb = 0, fin = 0, jEx = -1;
                double memMin = 999;
                void Ajoute()
                {
                    res.Add(new Transit
                    {
                        NomTrans = noms[it], GlypheTrans = glyphes[it], Aspect = s,
                        CibleNom = cibles[j].nom, CibleGlyphe = cibles[j].glyphe,
                        JourDebut = deb, JourFin = fin, JourExact = jEx
                    });
                }
                for (int jr = 0; jr <= nbJours; jr++)
                {
                    double ecart = 999;
                    int v = pos[it][jr] < -999 ? -1 : AspectTransit(pos[it][jr], cibles[j].lon, out ecart);
                    if (v != -1 && s == -1)
                    {
                        s = v; deb = jr; fin = jr; jEx = jr; memMin = Math.Abs(ecart);
                    }
                    else if (v == s && s != -1)
                    {
                        fin = jr;
                        if (Math.Abs(ecart) < memMin) { memMin = Math.Abs(ecart); jEx = jr; }
                    }
                    else if (s != -1)
                    {
                        Ajoute();
                        s = v;                 // -1 ou nouvel aspect le meme jour
                        if (v != -1) { deb = jr; fin = jr; jEx = jr; memMin = Math.Abs(ecart); }
                    }
                }
                if (s != -1) Ajoute();         // segment encore ouvert au 31/12
            }
        }
        return res;
    }

    // ---- aspects dates du ciel courant (entre planetes en mouvement) ----
    // balayage jour par jour de la periode ; pour chaque couple de corps
    // et chaque aspect, un passage a l'exact est un changement de signe de
    // l'ecart signe (ecart normalise a 180 degres, donc continu y compris
    // pour la conjonction a la jonction Belier/Poissons). L'heure exacte
    // est deduite par interpolation lineaire entre les deux jours qui
    // encadrent le passage ; les lignes sont triees chronologiquement.
    // aspects des planetes aux angles ASC et MC (preference) ; meme
    // table d'aspects et memes orbes que Aspects(). Angle : 0 = ASC,
    // 1 = MC.
    public struct AspectAngle
    {
        public int Planete, Angle, Type;
        public double Orb;
        public double Lon;      // longitude du corps, pour le trace sur la roue
        public string Nom;      // nom affiche : planete ou noeud lunaire
    }

    public static List<AspectAngle> AspectsAngles(Carte c)
    {
        var liste = new List<AspectAngle>();
        if (!Prefs.AspectsAngles) return liste;
        int[] type = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 };
        double[] angle = { 0, 60, 90, 120, 180, 30, 45, 72, 135, 144, 150 };
        double[] orb = Prefs.Orbes;
        int n = Prefs.AspectsMineurs ? 11 : 5;
        double[] angles = { c.Asc, c.Mc };
        for (int a = 0; a < 2; a++)
        {
            for (int i = 0; i <= 9; i++)
            {
                double d = Math.Abs(Norme360(c.Lon[i] - angles[a]));
                if (d > 180) d = 360 - d;
                for (int k = 0; k < n; k++)
                    if (Math.Abs(d - angle[k]) <= orb[k])
                    {
                        liste.Add(new AspectAngle { Nom = NomsPlanetes[i], Planete = i, Angle = a, Type = type[k], Orb = d - angle[k], Lon = c.Lon[i] });
                        break;
                    }
            }
            // noeuds lunaires (c.Extra, genre 0) : le noeud nord n'est pas
            // dans c.Lon qui ne contient que les 10 planetes
            foreach (var e in c.Extra)
            {
                if (e.Genre != 0) continue;
                double d = Math.Abs(Norme360(e.Lon - angles[a]));
                if (d > 180) d = 360 - d;
                for (int k = 0; k < n; k++)
                    if (Math.Abs(d - angle[k]) <= orb[k])
                    {
                        liste.Add(new AspectAngle { Nom = e.Nom, Planete = -1, Angle = a, Type = type[k], Orb = d - angle[k], Lon = e.Lon });
                        break;
                    }
            }
        }
        return liste;
    }

    public static List<string> AspectsDates(DateTime debut, int nbJours,
                                            double meridien, int ete)
    {
        var res = new List<string>();
        var idx = new List<int>();
        var noms = new List<string>();
        var glyphes = new List<string>();
        for (int i = 0; i <= 9; i++)
        { idx.Add(i); noms.Add(Textes.T(NomsPlanetes[i])); glyphes.Add(GlyphesPlanetes[i]); }
        if (Prefs.Lilith > 0)
        {
            idx.Add(Prefs.Lilith == 1 ? SwissEph.SE_MEAN_APOG : SwissEph.SE_OSCU_APOG);
            noms.Add(Textes.T(Prefs.Lilith == 1 ? "Lilith moyenne" : "Lilith vraie"));
            glyphes.Add("\u26b8");
        }
        int nb = idx.Count;
        double tjd0 = SwissEph.Julday(debut.Year, debut.Month, debut.Day, 0.0);
        var xx = new double[6];
        var serr = new StringBuilder(256);
        var pos = new double[nb][];
        for (int b = 0; b < nb; b++)
        {
            pos[b] = new double[nbJours + 1];
            for (int jr = 0; jr <= nbJours; jr++)
            {
                int ret = SwissEph.CalcUt(tjd0 + jr, idx[b],
                                          SwissEph.SEFLG_SWIEPH | SwissEph.SEFLG_SPEED, xx, serr);
                if (ret < 0)
                    ret = SwissEph.CalcUt(tjd0 + jr, idx[b],
                                          SwissEph.SEFLG_MOSEPH | SwissEph.SEFLG_SPEED, xx, serr);
                pos[b][jr] = ret < 0 ? -1000 : Norme360(xx[0]);
            }
        }

        // ecart signe a l'aspect exact : norme a (-180, +180] pour que le
        // zero crossing soit detectable dans tous les cas (meme conjonction)
        double Ecart(double l1, double l2, int k)
        {
            double d = Norme360(l1 - l2) - TransAngle[k];
            if (d > 180) d -= 360;
            if (d < -180) d += 360;
            return d;
        }

        var evts = new List<(DateTime t, string ligne)>();
        int nAsp = Prefs.AspectsMineurs ? 11 : 5;
        for (int b1 = 0; b1 < nb; b1++)
            for (int b2 = b1 + 1; b2 < nb; b2++)
                for (int k = 0; k < nAsp; k++)
                {
                    double ec0 = 0; bool ok0 = false;
                    for (int jr = 0; jr <= nbJours; jr++)
                    {
                        if (pos[b1][jr] < -999 || pos[b2][jr] < -999) { ok0 = false; continue; }
                        double ec = Ecart(pos[b1][jr], pos[b2][jr], k);
                        if (ok0 && ec0 * ec < 0)
                        {
                            double frac = ec0 / (ec0 - ec);          // 0..1 entre jr-1 et jr
                            DateTime ex = debut.AddDays(jr - 1 + frac);
                            DateTime loc = ex.AddHours(meridien + (ete != 0 ? 1.0 : 0.0));
                            evts.Add((loc, string.Format(Textes.T("{0:dd/MM/yyyy} \u00e0 {0:HH'h'mm}   {1} {2} {3}"),
                                loc, glyphes[b1] + " " + noms[b1], TransSym[k],
                                glyphes[b2] + " " + noms[b2])));
                        }
                        ec0 = ec; ok0 = true;
                    }
                }
        evts.Sort((x, y) => x.t.CompareTo(y.t));
        foreach (var e in evts) res.Add(e.ligne);
        return res;
    }

    // ---- points medians (astrologie uranienne) ----
    // pour chaque paire de corps (10 planetes + ASC + MC, soit 66 paires),
    // le point median est le milieu du plus petit arc entre les deux
    // corps. Un point est marque "occupe" quand un troisieme corps se
    // trouve a 1 degre 30 ou moins (structures medianes classiques).
    public static List<string> Midpoints(Carte c)
    {
        var res = new List<string>();
        if (c == null || !c.Ok) return res;
        var noms = new List<string>();
        var glyphes = new List<string>();
        var lons = new List<double>();
        for (int i = 0; i <= 9; i++)
        { noms.Add(Textes.T(NomsPlanetes[i])); glyphes.Add(GlyphesPlanetes[i]); lons.Add(Norme360(c.Lon[i])); }
        noms.Add("ASC"); glyphes.Add("AC"); lons.Add(Norme360(c.Asc));
        noms.Add("MC"); glyphes.Add("MC"); lons.Add(Norme360(c.Mc));
        int n = noms.Count;

        // hemisphere sud tropical avec inversion : travailler dans le
        // zodiaque AFFICHE (inverse), pour que chaque mi-point tombe
        // entre les deux corps tels qu'on les lit sur la roue. Rotation
        // de 180 deg de tous les corps : les arcs et les occupations
        // sont strictement conserves.
        bool inv = Prefs.InverseSud && c.Sud && c.Ayanamsa == 0;
        if (inv)
            for (int i = 0; i < n; i++) lons[i] = Norme360(lons[i] + 180.0);

        const double orbOcc = 1.5;
        var pts = new List<(double lon, string ligne)>();
        int occupes = 0;
        for (int i = 0; i < n; i++)
            for (int j = i + 1; j < n; j++)
            {
                double d = Norme360(lons[j] - lons[i]);
                if (d > 180) d -= 360;                 // petit arc signe
                double m = Norme360(lons[i] + d / 2);
                string occ = "";
                for (int k = 0; k < n; k++)
                {
                    if (k == i || k == j) continue;
                    double e = Norme360(m - lons[k]);
                    if (e > 180) e -= 360;
                    if (Math.Abs(e) <= orbOcc)
                    {
                        occ = Textes.T("  < occupé par ") + glyphes[k] + " " + noms[k] +
                              " (" + EcartStr(e) + ")";
                        occupes++;
                        break;
                    }
                }
                string paire = (glyphes[i] + " " + noms[i] + " / " +
                                glyphes[j] + " " + noms[j]).PadRight(36);
                pts.Add((m, paire + DegresMin(m) + " " + Textes.T(NomsSignes[SigneDe(m)]) + occ));
            }
        pts.Sort((a, b) => a.lon.CompareTo(b.lon));
        res.Add(Textes.T("Points médians — milieu du plus petit arc entre deux corps.") +
                (inv ? Textes.T(" (hémisphère sud : zodiaque inversé)") : ""));
        res.Add(string.Format(Textes.T("Orbe d'occupation : 1°30' — {0} point(s) occupé(s) sur {1}."), occupes, pts.Count));
        res.Add("");
        foreach (var p in pts) res.Add(p.ligne);
        return res;
    }

    static string DegresMin(double lon)
    {
        double d = lon % 30.0; if (d < 0) d += 30.0;
        int deg = (int)d, min = (int)Math.Round((d - deg) * 60);
        if (min == 60) { deg++; min = 0; }
        return deg + "°" + min.ToString("00") + "'";
    }

    // variante publique pour les fenetres qui affichent un degre dans un signe
    public static string DegresMinPublic(double lon) => DegresMin(lon);

    static string EcartStr(double e)
    {
        double o = Math.Abs(e);
        int dg = (int)o, mn = (int)Math.Round((o - dg) * 60);
        if (mn == 60) { dg++; mn = 0; }
        return dg + "°" + mn.ToString("00") + "'";
    }

    // ---- indice de concentration planetaire (monde, independant de tout
    // theme natal) ----
    // Soit G le plus grand vide angulaire entre les longitudes triees,
    // y compris au passage par zero, et A = 360 - G le plus petit arc
    // contenant tous les corps consideres. L'indice vaut I = 100 * G / 360,
    // soit I = 100 * (360 - A) / 360 : plus I est eleve, plus A est petit,
    // donc plus la concentration est forte. 0 correspond a la dispersion
    // limite (ou a aucun corps), 100 a tous les corps au meme point (ou a
    // un seul corps). Cet indice decrit une geometrie, pas une probabilite
    // ni une tension etablie.
    public static double IndiceConcentration(List<double> lons)
    {
        int n = lons.Count;
        if (n < 2) return n == 1 ? 100 : 0;
        var t = new List<double>();
        foreach (double l in lons) t.Add(Norme360(l));
        t.Sort();
        double maxGap = 360.0 - t[n - 1] + t[0];
        for (int i = 1; i < n; i++)
            if (t[i] - t[i - 1] > maxGap) maxGap = t[i] - t[i - 1];
        return Math.Max(0.0, Math.Min(100.0, maxGap / 360.0 * 100.0));
    }

    // positions journalieres (0h UT, zodiaque tropical) des corps demandes
    // pour l'annee : une liste de nbJours+1 valeurs par corps, -1000 si le
    // calcul a echoue. Meme principe que TransitsAnnuels.
    public static List<double[]> PositionsJournalieres(int annee, List<int> corps)
    {
        int nbJours = DateTime.IsLeapYear(annee) ? 366 : 365;
        return PositionsJournalieres(new DateTime(annee, 1, 1), nbJours, corps);
    }

    // variante periode libre : debut quelconque, nbJours jours a compter
    // de ce jour (du jour debut inclus au jour debut+nbJours)
    public static List<double[]> PositionsJournalieres(DateTime debut, int nbJours, List<int> corps)
    {
        double tjd0 = SwissEph.Julday(debut.Year, debut.Month, debut.Day, 0.0);
        var xx = new double[6];
        var serr = new StringBuilder(256);
        var res = new List<double[]>();
        foreach (int pl in corps)
        {
            var p = new double[nbJours + 1];
            for (int jr = 0; jr <= nbJours; jr++)
            {
                int ret = SwissEph.CalcUt(tjd0 + jr, pl, SwissEph.SEFLG_SWIEPH | SwissEph.SEFLG_SPEED, xx, serr);
                if (ret < 0)
                    ret = SwissEph.CalcUt(tjd0 + jr, pl, SwissEph.SEFLG_MOSEPH | SwissEph.SEFLG_SPEED, xx, serr);
                p[jr] = ret < 0 ? -1000 : Norme360(xx[0]);
            }
            res.Add(p);
        }
        return res;
    }
}
