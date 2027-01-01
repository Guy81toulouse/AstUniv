using System.Runtime.InteropServices;
using System.Text;

namespace AstUniv;

// Acces a la Swiss Ephemeris par chargement DYNAMIQUE (LoadLibrary +
// GetProcAddress). Le programme est compile en x64 et charge swedll64.dll
// (Swiss Ephemeris 64 bits d'Astrodienst, embarquee avec le projet et
// copiee a cote de l'exe a la compilation). En 32 bits (ancienne build),
// il chargerait swedll32.dll : le code reste compatible avec les deux.
//
// Les fonctions swe_* n'ont PAS de nom d'export garanti : selon la version
// de la DLL, elles s'appellent "swe_julday" (cdecl), "_swe_julday@24"
// (stdcall decore), etc. On essaie donc automatiquement plusieurs
// variantes et on interroge la table des exports de la DLL pour trouver
// la bonne. Si rien ne convient, un message clair liste les exports reels.
public static class SwissEph
{
    public const int SE_SUN = 0, SE_MOON = 1, SE_MERCURY = 2, SE_VENUS = 3, SE_MARS = 4,
                     SE_JUPITER = 5, SE_SATURN = 6, SE_URANUS = 7, SE_NEPTUNE = 8, SE_PLUTO = 9,
                     SE_MEAN_NODE = 10, SE_TRUE_NODE = 11, SE_MEAN_APOG = 12, SE_OSCU_APOG = 13,
                     SE_CHIRON = 15, SE_CERES = 17, SE_PALLAS = 18, SE_JUNO = 19, SE_VESTA = 20;
    public const int SEFLG_SWIEPH = 2;
    public const int SEFLG_MOSEPH = 4;
    public const int SEFLG_SPEED = 256;
    public const int SE_GREG_CAL = 1;
    public const int SE_SIDM_FAGAN_BRADLEY = 0;
    public const int SE_SIDM_LAHIRI = 1;

    // ---------- delegates : cdecl (noms simples) ----------
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    delegate double DJulday(int y, int m, int d, double h, int f);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    delegate int DCalc(double tjd, int ipl, int iflag, double[] xx, StringBuilder serr);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    delegate int DHouses(double tjd, double lat, double lon, int hsys, double[] cusp, double[] ascmc);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    delegate void DSetPath([MarshalAs(UnmanagedType.LPStr)] string path);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    delegate void DClose();

    // additions : mode sideral, ayanamsa, etoiles fixes
    // Pour les etoiles fixes, le premier parametre est un TAMON de 256
    // octets : swe_fixstar ecrit le nom complet de l'etoile dedans
    // (ex. "Aldebaran" -> "Aldebaran,Aldebaran"), d'ou StringBuilder.
    [UnmanagedFunctionPointer(CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
    delegate int DFixStar(StringBuilder star, double tjd, int iflag, double[] xx, StringBuilder serr);
    [UnmanagedFunctionPointer(CallingConvention.StdCall, CharSet = CharSet.Ansi)]
    delegate int DFixStarS(StringBuilder star, double tjd, int iflag, double[] xx, StringBuilder serr);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
    delegate int DFixStar2(StringBuilder star, double tjd, int iflag, double[] xx, StringBuilder serr);
    [UnmanagedFunctionPointer(CallingConvention.StdCall, CharSet = CharSet.Ansi)]
    delegate int DFixStar2S(StringBuilder star, double tjd, int iflag, double[] xx, StringBuilder serr);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
    delegate int DFixStarUt(StringBuilder star, double tjd, int iflag, double[] xx, StringBuilder serr);
    [UnmanagedFunctionPointer(CallingConvention.StdCall, CharSet = CharSet.Ansi)]
    delegate int DFixStarUtS(StringBuilder star, double tjd, int iflag, double[] xx, StringBuilder serr);

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    delegate void DSidMode(int mode, double t0, double ayan);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    delegate void DSidModeS(int mode, double t0, double ayan);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    delegate double DAyanamsa(double tjd);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    delegate double DAyanamsaS(double tjd);
    // (les delegates etoiles fixes sont declares plus haut)

    // ---------- delegates : stdcall (noms decorés _nom@N) ----------
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    delegate double DJuldayS(int y, int m, int d, double h, int f);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    delegate int DCalcS(double tjd, int ipl, int iflag, double[] xx, StringBuilder serr);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    delegate int DHousesS(double tjd, double lat, double lon, int hsys, double[] cusp, double[] ascmc);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    delegate void DSetPathS([MarshalAs(UnmanagedType.LPStr)] string path);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    delegate void DCloseS();

    // ---------- API kernel32 ----------
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern IntPtr LoadLibrary(string lpFileName);
    [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
    static extern IntPtr GetProcAddress(IntPtr hModule, string lpProcName);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern int GetModuleFileName(IntPtr hModule, StringBuilder sb, int taille);

    static IntPtr hDll = IntPtr.Zero;
    static bool essaiFait = false;          // true des qu'une tentative a eu lieu
    static bool chargeOk = false;           // resultat de la derniere tentative
    static readonly List<string> exports = new List<string>();
    static readonly Dictionary<string, Delegate> fct = new Dictionary<string, Delegate>();

    public static string Erreur = "";

    // Renvoie true si la DLL est chargee et les 5 fonctions resolues.
    // Idempotent : les essais suivants ne refont pas le travail.
    public static bool Charge()
    {
        if (essaiFait) return chargeOk;
        essaiFait = true;
        chargeOk = Charge0();
        return chargeOk;
    }

    static bool Charge0()
    {
        Erreur = "";
        exports.Clear();
        fct.Clear();

        // 1) charger la DLL : d'abord a cote de l'exe, sinon recherche standard
        string nomDll = Environment.Is64BitProcess ? "swedll64.dll" : "swedll32.dll";
        string local = Path.Combine(AppContext.BaseDirectory, nomDll);
        hDll = File.Exists(local) ? LoadLibrary(local) : LoadLibrary(nomDll);
        if (hDll == IntPtr.Zero)
        {
            Erreur = nomDll + " introuvable (erreur Win32 " + Marshal.GetLastWin32Error() + ")." +
                     " Placez la " + nomDll + " a cote de AstUniv.exe ; elle est copiee" +
                     " automatiquement a la compilation, depuis le dossier du projet.";
            return false;
        }

        // 2) lire la table des exports (sert au diagnostic et a la recherche)
        var sb = new StringBuilder(1024);
        string fichier = "";
        if (GetModuleFileName(hDll, sb, 1024) != 0) fichier = sb.ToString();
        if (fichier != "") LireExports(fichier);

        // 3) resoudre les 5 fonctions
        Trouve("julday", "swe_julday", typeof(DJulday), typeof(DJuldayS));
        Trouve("calc", "swe_calc_ut", typeof(DCalc), typeof(DCalcS));
        Trouve("houses", "swe_houses", typeof(DHouses), typeof(DHousesS));
        Trouve("setpath", "swe_set_ephe_path", typeof(DSetPath), typeof(DSetPathS));
        Trouve("close", "swe_close", typeof(DClose), typeof(DCloseS));
        Trouve("sidmode", "swe_set_sid_mode", typeof(DSidMode), typeof(DSidModeS));
        Trouve("ayanamsa", "swe_get_ayanamsa_ut", typeof(DAyanamsa), typeof(DAyanamsaS));
        Trouve("fixstar", "swe_fixstar", typeof(DFixStar), typeof(DFixStarS));
        Trouve("fixstar2", "swe_fixstar2", typeof(DFixStar2), typeof(DFixStar2S));
        Trouve("fixstar_ut", "swe_fixstar_ut", typeof(DFixStarUt), typeof(DFixStarUtS));
        Trouve("fixstar2_ut", "swe_fixstar2_ut", typeof(DFixStar2), typeof(DFixStar2S));

        if (fct.Count >= 5) return true;

        var manquants = new List<string>();
        if (!fct.ContainsKey("julday")) manquants.Add("swe_julday");
        if (!fct.ContainsKey("calc")) manquants.Add("swe_calc_ut");
        if (!fct.ContainsKey("houses")) manquants.Add("swe_houses");
        if (!fct.ContainsKey("setpath")) manquants.Add("swe_set_ephe_path");
        if (!fct.ContainsKey("close")) manquants.Add("swe_close");

        Erreur = nomDll + " est chargee, mais les fonctions attendues n'ont pas ete trouvees :\n" +
                 "  " + string.Join(", ", manquants) + "\n\n" +
                 "Exports de la DLL : " + DiagExports() + "\n\n" +
                 "Cette DLL n'est probablement pas la Swiss Ephemeris prevue.\n" +
                 "Placez la " + nomDll + " officielle (Swiss Ephemeris, Astrodienst) a cote de AstUniv.exe,\n" +
                 "puis envoyez-moi une capture de ce message.";
        return false;
    }

    // Cherche "nom" sous plusieurs formes :
    //   nom           -> cdecl
    //   _nom          -> cdecl (variante BCB/MSVC)
    //   _nom@N / nom@N (trouves dans la table d'exports) -> stdcall
    // Si la table d'exports n'a rien donne, essaie quelques decorations connues.
    static void Trouve(string cle, string nom, Type tCdecl, Type tStdCall)
    {
        IntPtr p = GetProcAddress(hDll, nom);
        if (p != IntPtr.Zero)
        {
            fct[cle] = (Delegate)Marshal.GetDelegateForFunctionPointer(p, tCdecl);
            return;
        }
        p = GetProcAddress(hDll, "_" + nom);
        if (p != IntPtr.Zero)
        {
            fct[cle] = (Delegate)Marshal.GetDelegateForFunctionPointer(p, tCdecl);
            return;
        }

        // variantes decorees : on utilise les noms EXACTS de la table d'exports
        foreach (string e in exports)
        {
            if (!e.StartsWith("_" + nom + "@") && !e.StartsWith(nom + "@")) continue;
            p = GetProcAddress(hDll, e);
            if (p != IntPtr.Zero)
            {
                fct[cle] = (Delegate)Marshal.GetDelegateForFunctionPointer(p, tStdCall);
                return;
            }
        }

        // repli : decorations stdcall connues (si la table d'exports est illisible)
        int[] tailles;
        if (nom == "swe_julday" || nom == "swe_calc_ut") tailles = new int[] { 24 };
        else if (nom == "swe_houses") tailles = new int[] { 36, 32, 28 };
        else if (nom == "swe_set_ephe_path") tailles = new int[] { 4 };
        else tailles = new int[0];
        foreach (int n in tailles)
        {
            p = GetProcAddress(hDll, "_" + nom + "@" + n);
            if (p != IntPtr.Zero)
            {
                fct[cle] = (Delegate)Marshal.GetDelegateForFunctionPointer(p, tStdCall);
                return;
            }
        }
    }

    // Lecture de la table d'exports du fichier PE (PE32 ou PE32+).
    // Remplit la liste "exports" ; renvoie "" ou un message d'erreur.
    static string LireExports(string fichier)
    {
        try
        {
            byte[] b = File.ReadAllBytes(fichier);
            if (b.Length < 0x40) return "fichier trop court";
            int pe = BitConverter.ToInt32(b, 0x3C);
            if (pe <= 0 || pe + 24 + 96 + 8 > b.Length || BitConverter.ToInt32(b, pe) != 0x4550)
                return "format PE non reconnu";
            int nbSec = BitConverter.ToUInt16(b, pe + 6);
            int tailleOpt = BitConverter.ToUInt16(b, pe + 20);
            int opt = pe + 24;
            int magic = BitConverter.ToUInt16(b, opt);
            int dirExp = (magic == 0x20B) ? opt + 112 : opt + 96;   // DataDirectory[0] = exports
            int rva = BitConverter.ToInt32(b, dirExp);
            if (rva == 0) return "pas de table d'exports";

            int debutSec = opt + tailleOpt;
            Func<int, int> rvaVersOffset = delegate(int r)
            {
                for (int i = 0; i < nbSec; i++)
                {
                    int s = debutSec + 40 * i;
                    int va = BitConverter.ToInt32(b, s + 12);
                    int tailleVirt = BitConverter.ToInt32(b, s + 8);
                    int brut = BitConverter.ToInt32(b, s + 20);
                    int tailleBrut = BitConverter.ToInt32(b, s + 16);
                    if (r >= va && r < va + Math.Max(tailleVirt, tailleBrut))
                        return brut + (r - va);
                }
                return -1;
            };

            int off = rvaVersOffset(rva);
            if (off < 0) return "table d'exports illisible";
            int nbNoms = BitConverter.ToInt32(b, off + 24);
            int offNoms = rvaVersOffset(BitConverter.ToInt32(b, off + 32));
            if (offNoms < 0) return "table des noms illisible";
            for (int i = 0; i < nbNoms; i++)
            {
                int o = rvaVersOffset(BitConverter.ToInt32(b, offNoms + 4 * i));
                if (o < 0 || o >= b.Length) continue;
                int fin = o;
                while (fin < b.Length && b[fin] != 0) fin++;
                exports.Add(Encoding.ASCII.GetString(b, o, fin - o));
            }
        }
        catch (Exception ex)
        {
            return ex.Message;
        }
        return "";
    }

    // Diagnostic : liste les exports qui ressemblent a des fonctions swe_*
    static string DiagExports()
    {
        var liste = new List<string>();
        foreach (string e in exports)
        {
            string low = e.ToLowerInvariant();
            if (low.Contains("julday") || low.Contains("calc") || low.Contains("houses") ||
                low.Contains("ephe") || low.Contains("close"))
            {
                liste.Add(e);
                if (liste.Count >= 25) break;
            }
        }
        if (liste.Count == 0)
            return exports.Count + " export(s) au total, aucun ne contient julday/calc/houses/ephe";
        return string.Join(", ", liste);
    }

    // ---------- wrappers publics ----------
    // Convention : si Charge() echoue, Julday renvoie 0, CalcUt/Houses
    // renvoient -2 (Erreur contient alors le diagnostic), SetEphePath et
    // Close sont silencieux (no-op). ThemeNatal signale l'erreur.

    public static double Julday(int y, int m, int d, double hour)
    {
        if (!Charge()) return 0;
        object o = fct["julday"];
        if (o is DJulday c) return c(y, m, d, hour, SE_GREG_CAL);
        return ((DJuldayS)o)(y, m, d, hour, SE_GREG_CAL);
    }

    public static int CalcUt(double tjd, int ipl, int iflag, double[] xx, StringBuilder serr)
    {
        if (!Charge()) return -2;
        object o = fct["calc"];
        if (o is DCalc c) return c(tjd, ipl, iflag, xx, serr);
        return ((DCalcS)o)(tjd, ipl, iflag, xx, serr);
    }

    public static int Houses(double tjd, double lat, double lon, int hsys, double[] cusp, double[] ascmc)
    {
        if (!Charge()) return -2;
        object o = fct["houses"];
        if (o is DHouses c) return c(tjd, lat, lon, hsys, cusp, ascmc);
        return ((DHousesS)o)(tjd, lat, lon, hsys, cusp, ascmc);
    }

    public static void SetEphePath(string path)
    {
        if (!Charge()) return;
        object o = fct["setpath"];
        if (o is DSetPath c) c(path);
        else ((DSetPathS)o)(path);
    }

    public static void Close()
    {
        if (!Charge()) return;
        try
        {
            object o = fct["close"];
            if (o is DClose c) c();
            else ((DCloseS)o)();
        }
        catch { }
    }

    // ---------- additions : sideral / etoiles fixes ----------

    // Choisit l'ayanamsa pour le zodiaque sideral (0 = Fagan-Bradley, 1 = Lahiri).
    public static void SetSidMode(int mode)
    {
        if (!Charge() || !fct.ContainsKey("sidmode")) return;
        object o = fct["sidmode"];
        if (o is DSidMode c) c(mode, 0.0, 0.0);
        else ((DSidModeS)o)(mode, 0.0, 0.0);
    }

    // Ayanamsa (difference tropical - sideral) pour une date donnee.
    public static double AyanamsaUt(double tjd)
    {
        if (!Charge() || !fct.ContainsKey("ayanamsa")) return 0;
        object o = fct["ayanamsa"];
        return o is DAyanamsa c ? c(tjd) : ((DAyanamsaS)o)(tjd);
    }

    // Position d'une etoile fixe (ex. "Aldebaran"). Necessite le fichier
    // sefstars.txt dans le dossier ephe. Essaie dans l'ordre :
    // swe_fixstar2_ut, swe_fixstar2, swe_fixstar_ut, swe_fixstar
    // (selon la version de la DLL). Renvoie -2 si DLL non chargee ou
    // aucune fonction trouvée, < 0 en cas d'erreur (nom inconnu, fichier
    // sefstars.txt manquant).
    // true si au moins une fonction swe_fixstar est disponible dans la DLL
    public static bool FixStarDisponible()
    {
        return Charge() && (fct.ContainsKey("fixstar2_ut") || fct.ContainsKey("fixstar2")
            || fct.ContainsKey("fixstar_ut") || fct.ContainsKey("fixstar"));
    }

    public static int FixStar(string nom, double tjd, int iflag, double[] xx, StringBuilder serr)
    {
        if (!Charge()) return -2;
        // tampon de 256 octets : swe_fixstar y ecrit le nom complet de l'etoile
        var sbNom = new StringBuilder(nom, 256);
        int ret = -2;
        foreach (var cle in new[] { "fixstar2_ut", "fixstar2", "fixstar_ut", "fixstar" })
        {
            if (!fct.ContainsKey(cle)) continue;
            object o = fct[cle];
            ret = o switch
            {
                DFixStar2 c2 => c2(sbNom, tjd, iflag, xx, serr),
                DFixStar2S c2s => c2s(sbNom, tjd, iflag, xx, serr),
                DFixStarUt c3 => c3(sbNom, tjd, iflag, xx, serr),
                DFixStarUtS c3s => c3s(sbNom, tjd, iflag, xx, serr),
                DFixStar c => c(sbNom, tjd, iflag, xx, serr),
                _ => ((DFixStarS)o)(sbNom, tjd, iflag, xx, serr)
            };
            if (ret >= 0) return ret;
            if (ret == -2) break;   // fonction presente mais echec d'appel : ne pas insister
        }
        return ret;
    }
}
