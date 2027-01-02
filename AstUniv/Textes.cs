using System.Reflection;
using System.Text.Json;

namespace AstUniv;

// Traductions de l'interface (chantier version anglaise).
// T(texte francais) retourne la traduction anglaise si la langue choosee
// est l'anglais et que la traduction existe dans lang-en.json (embarque
// dans l'exe), sinon le texte francais d'origine. Le francais reste dans
// le code : sans traduction, rien ne change (zero regression).
public static class Textes
{
    public static string Langue = "fr";   // "fr" ou "en", initialise depuis Prefs.Langue au demarrage

    static Dictionary<string, string> _en;

    static Dictionary<string, string> En
    {
        get
        {
            if (_en == null)
            {
                _en = new Dictionary<string, string>();
                try
                {
                    using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("AstUniv.lang-en.json");
                    if (stream != null)
                    {
                        var dict = JsonSerializer.Deserialize<Dictionary<string, string>>(stream);
                        if (dict != null) _en = dict;
                    }
                }
                catch { }   // ressource absente ou illisible : tout reste en francais
            }
            return _en;
        }
    }

    // Retourne la traduction anglaise du texte francais si la langue est
    // l'anglais et que la traduction existe, sinon le texte francais.
    public static string T(string fr)
    {
        if (Langue == "en" && En.TryGetValue(fr, out var en) && !string.IsNullOrEmpty(en))
            return en;
        return fr;
    }

    // Abreviation de "Maison" dans les listes de positions et les pieds de
    // page d export : "M" en francais, "H" (House) en anglais (choix Guy).
    public static string AbbrMaison => Langue == "en" ? "H" : "M";

    // Abreviations de mois de la frise des transits (janvier -> decembre) :
    // certaines abreviations FR sont identiques aux mois complets (mars, mai,
    // juin, aout) -> impossible via les cles T(), d'ou cette propriete
    // (meme pattern que AbbrMaison). FR inchange, EN Jan..Dec.
    public static string[] MoisCourts => Langue == "en"
        ? new[] { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" }
        : new[] { "janv", "févr", "mars", "avr", "mai", "juin", "juil", "août", "sept", "oct", "nov", "déc" };

    // Abreviations de mois avec point (frise de concentration) : memes
    // collisions FR que MoisCourts (mars, mai, juin identiques aux mois
    // complets) -> propriete dediee. FR inchange, EN Jan..Dec.
    public static string[] MoisCourtsPoint => Langue == "en"
        ? new[] { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" }
        : new[] { "janv.", "févr.", "mars", "avr.", "mai", "juin", "juil.", "août", "sept.", "oct.", "nov.", "déc." };
}
