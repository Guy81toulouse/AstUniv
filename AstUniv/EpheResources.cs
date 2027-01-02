using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace AstUniv;

// Extraction contrôlée du payload d'éphémérides embarqué. La destination
// est versionnée par l'empreinte du manifeste ; aucun ancien dossier n'est
// modifié, fusionné ou supprimé.
public static class EpheResources
{
    public const string PayloadId = "34faae3f124da1899b09b16e09734de87dca4c0d0e065bcf6c8d828060809cdd";
    const int ExpectedManifestBytes = 1215;
    const long ExpectedTotalBytes = 7370619;

    sealed record ExpectedFile(string Name, long Bytes, string Sha256);

    public static string Initialize(string root)
    {
        if (string.IsNullOrWhiteSpace(root))
            throw new ArgumentException(Textes.T("Racine d'extraction absente."), nameof(root));
        byte[] manifest = ReadManifest();
        List<ExpectedFile> files = ParseManifest(manifest);
        string fullRoot = Path.GetFullPath(root);
        string destination = Path.Combine(fullRoot, PayloadId);

        if (Directory.Exists(destination))
        {
            VerifyDirectory(destination, manifest, files);
            return destination; // réutilisation en lecture seule, sans réécriture
        }
        if (File.Exists(destination))
            throw new InvalidDataException(Textes.T("Un fichier bloque le dossier du payload : ") + destination);

        Directory.CreateDirectory(fullRoot);
        string staging = Path.Combine(fullRoot,
            "." + PayloadId + "." + Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            Directory.CreateDirectory(staging);
            foreach (ExpectedFile file in files)
            {
                string target = Path.Combine(staging, file.Name);
                using (Stream source = OpenResource(file.Name))
                using (var output = new FileStream(target, FileMode.CreateNew,
                           FileAccess.Write, FileShare.None))
                    source.CopyTo(output);
                VerifyFile(target, file);
            }
            string manifestPath = Path.Combine(staging, "payload.manifest");
            using (var output = new FileStream(manifestPath, FileMode.CreateNew,
                       FileAccess.Write, FileShare.None))
                output.Write(manifest, 0, manifest.Length);
            VerifyDirectory(staging, manifest, files);

            try
            {
                Directory.Move(staging, destination);
            }
            catch (IOException) when (Directory.Exists(destination))
            {
                // Un autre démarrage a publié le même payload : ne le réutiliser
                // que s'il est strictement identique, puis nettoyer notre staging.
                VerifyDirectory(destination, manifest, files);
                Directory.Delete(staging, true);
            }
            return destination;
        }
        catch
        {
            // Nettoyage limité au staging unique créé par cette instance.
            try { if (Directory.Exists(staging)) Directory.Delete(staging, true); }
            catch { }
            throw;
        }
    }

    static Stream OpenResource(string name) =>
        typeof(EpheResources).Assembly.GetManifestResourceStream("AstUniv.EphePayload." + name)
        ?? throw new InvalidDataException(Textes.T("Ressource embarquée absente : ") + name);

    static byte[] ReadManifest()
    {
        using Stream source = OpenResource("payload.manifest");
        using var memory = new MemoryStream();
        source.CopyTo(memory);
        byte[] bytes = memory.ToArray();
        if (bytes.Length != ExpectedManifestBytes)
            throw new InvalidDataException(Textes.T("Taille inattendue du manifeste du payload."));
        string hash = Convert.ToHexString(SHA256.HashData(bytes));
        if (!string.Equals(hash, PayloadId, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException(Textes.T("Empreinte du manifeste du payload incorrecte."));
        return bytes;
    }

    static List<ExpectedFile> ParseManifest(byte[] bytes)
    {
        string text = Encoding.UTF8.GetString(bytes);
        if (text.Length == 0 || text[0] == '\uFEFF' || text.Contains('\r') || !text.EndsWith("\n"))
            throw new InvalidDataException(Textes.T("Manifeste non canonique."));
        string[] lines = text.Substring(0, text.Length - 1).Split('\n');
        if (lines.Length != 16)
            throw new InvalidDataException(Textes.T("Nombre de lignes inattendu dans le manifeste."));

        int index = 0;
        ExpectLine(lines[index++], "ASTUNIV-EPHE-PAYLOAD\t1");
        ExpectLine(lines[index++], "range\t1500-2501");
        ExpectLine(lines[index++], "dll\t2.10.04");
        ExpectHexLine(lines[index++], "source-zip-sha256");
        ExpectHexLine(lines[index++], "validation-sha256");

        var files = new List<ExpectedFile>();
        for (int i = 0; i < 10; i++)
        {
            string[] parts = lines[index++].Split('\t');
            Require(parts.Length == 5 && parts[0] == "file", Textes.T("Ligne de fichier invalide."));
            string name = parts[1];
            Require(SafeName(name), Textes.T("Nom de fichier dangereux dans le manifeste."));
            Require(long.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture,
                out long size) && size > 0, Textes.T("Taille invalide dans le manifeste."));
            Require(IsHex(parts[3], 8), Textes.T("CRC32 invalide dans le manifeste."));
            Require(IsHex(parts[4], 64), Textes.T("SHA-256 invalide dans le manifeste."));
            if (files.Count > 0 && string.CompareOrdinal(files[^1].Name, name) >= 0)
                throw new InvalidDataException(Textes.T("Fichiers non triés ou dupliqués dans le manifeste."));
            files.Add(new ExpectedFile(name, size, parts[4]));
        }

        string[] total = lines[index++].Split('\t');
        Require(total.Length == 2 && total[0] == "total" &&
            long.TryParse(total[1], NumberStyles.None, CultureInfo.InvariantCulture,
                out long expectedTotal) && expectedTotal == ExpectedTotalBytes &&
            files.Sum(file => file.Bytes) == ExpectedTotalBytes && index == lines.Length,
            Textes.T("Total invalide dans le manifeste."));
        return files;
    }

    static void ExpectLine(string actual, string expected)
    {
        Require(actual == expected, Textes.T("En-tête de manifeste inattendu."));
    }

    static void ExpectHexLine(string line, string key)
    {
        string[] parts = line.Split('\t');
        Require(parts.Length == 2 && parts[0] == key && IsHex(parts[1], 64),
            Textes.T("Empreinte invalide dans le manifeste : ") + key);
    }

    static bool SafeName(string name) =>
        !string.IsNullOrWhiteSpace(name) && name == Path.GetFileName(name) &&
        !Path.IsPathRooted(name) && !name.Contains('/') && !name.Contains('\\') &&
        name != "." && name != "..";

    static bool IsHex(string value, int length)
    {
        if (value == null || value.Length != length) return false;
        foreach (char c in value)
            if (!Uri.IsHexDigit(c)) return false;
        return true;
    }

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidDataException(message);
    }

    static void VerifyFile(string path, ExpectedFile expected)
    {
        var info = new FileInfo(path);
        if (!info.Exists || info.Length != expected.Bytes)
            throw new InvalidDataException(Textes.T("Fichier absent ou de taille incorrecte : ") + expected.Name);
        using Stream stream = File.OpenRead(path);
        string hash = Convert.ToHexString(SHA256.HashData(stream));
        if (!string.Equals(hash, expected.Sha256, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException(Textes.T("Empreinte incorrecte : ") + expected.Name);
    }

    static void VerifyDirectory(string path, byte[] manifest, List<ExpectedFile> files)
    {
        if (!Directory.Exists(path))
            throw new InvalidDataException(Textes.T("Dossier du payload absent : ") + path);
        var expectedNames = files.Select(file => file.Name)
            .Concat(new[] { "payload.manifest" }).ToHashSet(StringComparer.Ordinal);
        string[] actualNames = Directory.GetFiles(path, "*", SearchOption.TopDirectoryOnly)
            .Select(Path.GetFileName).ToArray();
        if (actualNames.Length != expectedNames.Count ||
            actualNames.Any(name => !expectedNames.Contains(name)) ||
            Directory.GetDirectories(path).Length != 0)
            throw new InvalidDataException(Textes.T("Inventaire inattendu dans le dossier du payload : ") + path);
        if (!File.ReadAllBytes(Path.Combine(path, "payload.manifest")).SequenceEqual(manifest))
            throw new InvalidDataException(Textes.T("Manifeste local différent : ") + path);
        foreach (ExpectedFile file in files)
            VerifyFile(Path.Combine(path, file.Name), file);
    }
}
