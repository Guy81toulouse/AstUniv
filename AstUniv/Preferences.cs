using System.Drawing;
using System.Text.Json;

namespace AstUniv;

// Preferences de l'utilisateur : couleurs des signes, type de zodiaque,
// affichage des noeuds lunaires, Lilith, asteroides, etoiles fixes.
// Sauvegardees en JSON dans %LOCALAPPDATA%\AstUniv\astuniv-preference.json.
public static class Prefs
{
    public static Color[] CouleursSignes = DefautCouleurs();
    public static int Zodiaque = 0;        // 0 = tropical, 1 = sideral Lahiri, 2 = sideral Fagan-Bradley, 3 = tibetain (Lahiri)
    public static int Dom = 0;             // domification (systeme de maisons), cf. Domifications
    public static int Noeuds = 1;          // 0 = aucun, 1 = noeud moyen, 2 = noeud vrai (le sud suit le nord)
    public static int Lilith = 0;          // 0 = aucun, 1 = moyenne, 2 = vraie
    public static bool Asteroides = false; // Ceres, Pallas, Junon, Vesta
    public static bool AspectsMineurs = false;  // aspects mineurs trace en pointilles
    public static bool AspectsAngles = false;   // aspects des planetes aux angles ASC et MC (listes et textes)
    public static bool Etoiles = false;
    public static string NomsEtoiles = "Aldebaran, Regulus, Antares, Spica, Sirius, Vega";
    public static string Langue = "fr";    // "fr" ou "en" : langue de l'interface (chantier version anglaise)
    public static int TailleGlyphes = 18;  // taille en points des glyphes (planetes et signes)
    public static Color CouleurAllumage = Color.FromArgb(255, 230, 80);  // allumage au clic gauche (roue)
    public static bool InverseSud = false; // hemisphere sud : inverser les signes (Belier <-> Balance...)
    // revolutions lunaires (mensales) : lieu de domification = l'endroit
    // ou se trouve la personne au moment de la lunaison (pas forcement le
    // lieu de naissance). Le dernier lieu utilise est memorise ici.
    public static string VilleLunaire = "";
    public static double LatLunaire = 999, LonLunaire = 999;

    static string Chemin => DataPaths.Preferences;

    // Systemes de maisons de Swiss Ephemeris (lettre du parametre hsys).
    // Placidus reste en tete (index 0, valeur par defaut des anciennes
    // preferences sauvegardees) : les nouveaux systemes sont ajoutes en fin
    // de tableau, ce qui preserve les index des preferences existantes.
    // Non proposes : Gauquelin ('G', 36 secteurs incompatibles avec la roue
    // a 12 maisons) et 'A' (synonyme de 'E', Egales depuis ASC).
    public static readonly (char Code, string Nom)[] Domifications =
    {
        ('P', "Placidus"),
        ('O', "Porphyre (Porphyrius)"),
        ('K', "Koch"),
        ('C', "Campanus"),
        ('R', "Regiomontanus"),
        ('E', "Égales (ASC)"),
        ('W', "Signes entiers"),
        ('T', "Polich-Page (topocentrique)"),
        ('M', "Morinus"),
        ('B', "Alcabitius"),
        ('V', "Vehlow"),
        ('S', "Sripati"),
        ('F', "Carter (poli-équatorial)"),
        ('L', "Pullen SD (néo-Porphyre)"),
        ('Q', "Pullen SR (sinusoïdal)"),
        ('X', "Méridien"),
        ('H', "Horizon (azimutal)"),
        ('U', "Krusinski-Pisa-Goelzer"),
        ('N', "Signes entiers (0° Bélier)"),
        ('D', "Égales (MC)"),
        ('I', "Sunshine (Makransky)"),
        ('Y', "APC (école du Bélier)")
    };

    public static char DomCode => Domifications[Dom].Code;

    // Orbes des aspects nataux, en degres (valeurs du BCB5). Indices 0-4 :
    // aspects majeurs (conjonction, sextile, carre, trigone, opposition) ;
    // 5-10 : aspects mineurs (semi-sextile, semi-carre, quintile,
    // sesquicarre, biquintile, quinconce), utilises seulement si la
    // preference les active. Reglables dans Preferences via OrbesForm.
    public static readonly double[] OrbesDefaut = { 8, 5, 7, 7, 8, 2, 2, 1, 1, 1, 1 };
    public static double[] Orbes = (double[])OrbesDefaut.Clone();

    // couleurs pastels par element : feu, terre, air, eau
    public static Color[] DefautCouleurs()
    {
        var feu = Color.FromArgb(255, 205, 205);
        var terre = Color.FromArgb(205, 240, 205);
        var air = Color.FromArgb(255, 235, 180);
        var eau = Color.FromArgb(200, 220, 250);
        return new Color[] { feu, terre, air, eau, feu, terre, air, eau, feu, terre, air, eau };
    }

    class Data
    {
        public string[] Couleurs { get; set; }
        public int Zodiaque { get; set; }
        public int Dom { get; set; }
        public int Noeuds { get; set; }
        public int LilithMode { get; set; }    // 0 = aucun, 1 = moyenne, 2 = vraie
        public bool? Lilith { get; set; }      // ancien format (bool) : true = moyenne
        public bool Asteroides { get; set; }
        public bool AspectsMineurs { get; set; }
        public bool AspectsAngles { get; set; }
        public bool Etoiles { get; set; }
        public string NomsEtoiles { get; set; }
        public int? TailleGlyphes { get; set; }
        public string CouleurAllumage { get; set; }
        public bool InverseSud { get; set; }
        public double[] Orbes { get; set; }
        public string VilleLunaire { get; set; }
        public string Langue { get; set; }
        public double? LatLunaire { get; set; }
        public double? LonLunaire { get; set; }
    }

    public static void Charge()
    {
        try
        {
            if (!File.Exists(Chemin)) { Sauve(); return; }
            var d = JsonSerializer.Deserialize<Data>(File.ReadAllText(Chemin));
            if (d == null) return;
            if (d.Couleurs != null && d.Couleurs.Length == 12)
            {
                var cols = new Color[12];
                for (int i = 0; i < 12; i++)
                    cols[i] = ColorTranslator.FromHtml(d.Couleurs[i]);
                CouleursSignes = cols;
            }
            Zodiaque = d.Zodiaque;
            if (Zodiaque < 0 || Zodiaque > 2) Zodiaque = 0;   // tibetain retire : passe par le menu Voir
            if (d.Dom >= 0 && d.Dom < Domifications.Length) Dom = d.Dom;
            Noeuds = d.Noeuds;
            Lilith = d.LilithMode;
            if (Lilith == 0 && d.Lilith == true) Lilith = 1;   // ancien fichier
            Asteroides = d.Asteroides;
            AspectsMineurs = d.AspectsMineurs;
            AspectsAngles = d.AspectsAngles;
            Etoiles = d.Etoiles;
            if (!string.IsNullOrEmpty(d.NomsEtoiles)) NomsEtoiles = d.NomsEtoiles;
            if (d.TailleGlyphes >= 8 && d.TailleGlyphes <= 40) TailleGlyphes = d.TailleGlyphes.Value;
            if (!string.IsNullOrEmpty(d.CouleurAllumage))
            { try { CouleurAllumage = ColorTranslator.FromHtml(d.CouleurAllumage); } catch { } }
            InverseSud = d.InverseSud;
            if (!string.IsNullOrEmpty(d.VilleLunaire) && d.LatLunaire.HasValue && d.LonLunaire.HasValue)
            {
                VilleLunaire = d.VilleLunaire;
                LatLunaire = d.LatLunaire.Value;
                LonLunaire = d.LonLunaire.Value;
            }
            if (!string.IsNullOrEmpty(d.Langue)) Langue = d.Langue;
            if (d.Orbes != null && d.Orbes.Length == OrbesDefaut.Length)
            {
                var o = new double[OrbesDefaut.Length];
                for (int i = 0; i < o.Length; i++)
                    o[i] = Math.Clamp(d.Orbes[i], 0, 15);   // hors bornes : borne
                Orbes = o;
            }
        }
        catch { }   // preferences illisibles : valeurs par defaut
    }

    // remet a leurs valeurs d'origine tous les reglages de la fenetre
    // Preferences, et enregistre immediatement le fichier
    // astuniv-preference.json.
    public static void Defauts()
    {
        CouleursSignes = DefautCouleurs();
        Zodiaque = 0;
        Dom = 0;
        Noeuds = 1;
        Lilith = 0;
        Asteroides = false;
        AspectsMineurs = false;
        AspectsAngles = false;
        Etoiles = false;
        NomsEtoiles = "Aldebaran, Regulus, Antares, Spica, Sirius, Vega";
        TailleGlyphes = 18;
        CouleurAllumage = Color.FromArgb(255, 230, 80);
        InverseSud = false;
        Orbes = (double[])OrbesDefaut.Clone();
        VilleLunaire = "";
        LatLunaire = LonLunaire = 999;
        Sauve();
    }

    public static void Sauve()
    {
        try
        {
            var d = new Data
            {
                Couleurs = new string[12],
                Zodiaque = Zodiaque,
                Dom = Dom,
                Noeuds = Noeuds,
                LilithMode = Lilith,
                Asteroides = Asteroides,
                AspectsMineurs = AspectsMineurs,
                AspectsAngles = AspectsAngles,
                Etoiles = Etoiles,
                NomsEtoiles = NomsEtoiles,
                TailleGlyphes = TailleGlyphes,
                CouleurAllumage = ColorTranslator.ToHtml(CouleurAllumage),
                InverseSud = InverseSud,
                Orbes = Orbes,
                VilleLunaire = VilleLunaire,
                LatLunaire = LatLunaire,
                LonLunaire = LonLunaire,
                Langue = Langue
            };
            for (int i = 0; i < 12; i++)
                d.Couleurs[i] = ColorTranslator.ToHtml(CouleursSignes[i]);
            Directory.CreateDirectory(Path.GetDirectoryName(Chemin));
            File.WriteAllText(Chemin, JsonSerializer.Serialize(d, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { }   // pas grave si l'ecriture echoue
    }
}
