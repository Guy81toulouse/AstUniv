namespace AstUniv;

// Emplacements des donnees locales AstUniv, propres a chaque ordinateur.
static class DataPaths
{
    public const string NomBase = "AstUnivDB.db";
    public const string NomPreferences = "astuniv-preference.json";
    public const string NomCopieBase = "AstUnivDB - Copie.db";

    public static string Dossier => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "AstUniv");

    public static string Base => Path.Combine(Dossier, NomBase);
    public static string Preferences => Path.Combine(Dossier, NomPreferences);
    public static string EpheRoot => Path.Combine(Dossier, "ephe");

    public static string CopieBasePresDe(string cheminBase) =>
        Path.Combine(Path.GetDirectoryName(cheminBase) ?? Dossier, NomCopieBase);
}
