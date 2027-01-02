using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Windows.Forms;

namespace AstUniv;

// Recherche d'un lieu sur internet (Nominatim / OpenStreetMap, service
// gratuit sans cle ni compte) : on tape un nom de ville, le service
// renvoie jusqu'a 8 resultats avec leur nom complet (region, pays) ; la
// selection remplit la ville, la latitude et la longitude, ainsi que le
// fuseau horaire IANA (extratags.timezone, ex. Europe/Paris) qui permet
// de calculer le meridien civil et l'heure d'ete historiques a la date
// de naissance (Calcul.HeureLocale).
public class RechercheLieu : Form
{
    static readonly HttpClient http = new HttpClient();

    public string Ville = "", Affiche = "", Fuseau = "";
    public double Latitude = 999, Longitude = 999;
    public bool Choisi = false;

    readonly TextBox edRech;
    readonly ListBox lbRes;
    readonly Button bOk;
    readonly List<(string nom, string affiche, double lat, double lon, string fuseau)> res =
        new List<(string, string, double, double, string)>();

    public RechercheLieu()
    {
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Text = Textes.T("Rechercher un lieu en ligne (OpenStreetMap)");
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(530, 430);

        var l = new Label { Text = Textes.T("Nom du lieu (ville, pays) :"), Left = 12, Top = 15, AutoSize = true };
        edRech = new TextBox { Left = 12, Top = 36, Width = 395 };
        var bCherche = new Button { Text = Textes.T("Rechercher"), Left = 418, Top = 34, Width = 100, Height = 26 };
        bCherche.Click += (s, e) => _ = RechercheAsync();
        edRech.KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; _ = RechercheAsync(); }
        };

        lbRes = new ListBox
        {
            Left = 12, Top = 72, Width = 505, Height = 285,
            IntegralHeight = false
        };
        lbRes.SelectedIndexChanged += (s, e) => bOk.Enabled = lbRes.SelectedIndex >= 0;
        lbRes.DoubleClick += (s, e) => { if (ValideSelection()) DialogResult = DialogResult.OK; };

        bOk = new Button { Text = "OK", Left = 330, Top = 385, Width = 90, Height = 28, Enabled = false };
        bOk.Click += (s, e) => { if (ValideSelection()) DialogResult = DialogResult.OK; };
        var bAnnule = new Button { Text = Textes.T("Annuler"), Left = 430, Top = 385, Width = 90, Height = 28 };
        bAnnule.Click += (s, e) => DialogResult = DialogResult.Cancel;

        Controls.AddRange(new Control[] { l, edRech, bCherche, lbRes, bOk, bAnnule });
        AcceptButton = bCherche;
    }

    async System.Threading.Tasks.Task RechercheAsync()
    {
        string q = edRech.Text.Trim();
        if (q == "") return;
        lbRes.Items.Clear();
        res.Clear();
        bOk.Enabled = false;
        lbRes.Items.Add(Textes.T("Recherche en cours..."));
        try
        {
            string url = "https://nominatim.openstreetmap.org/search?q=" +
                         Uri.EscapeDataString(q) +
                         "&format=jsonv2&limit=8&accept-language=" + (Textes.Langue == "en" ? "en" : "fr") + "&extratags=1";
            using (var req = new HttpRequestMessage(HttpMethod.Get, url))
            {
                // Nominatim exige un User-Agent identifiant l'application
                req.Headers.UserAgent.ParseAdd(
                    "AstUniv/1.0 (application astrologique personnelle)");
                using (var rep = await http.SendAsync(req))
                {
                    rep.EnsureSuccessStatusCode();
                    Parse(await rep.Content.ReadAsStringAsync());
                }
            }
        }
        catch (Exception ex)
        {
            lbRes.Items.Clear();
            MessageBox.Show(this,
                Textes.T("Recherche impossible (connexion internet ?)\n\n") + ex.Message,
                Textes.T("Recherche en ligne"));
            return;
        }
        lbRes.Items.Clear();
        foreach (var r in res) lbRes.Items.Add(r.affiche);
        if (res.Count == 0) lbRes.Items.Add(Textes.T("Aucun resultat trouve."));
    }

    void Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        foreach (var el in doc.RootElement.EnumerateArray())
        {
            string nom = el.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "";
            string aff = el.TryGetProperty("display_name", out var d) ? d.GetString() ?? "" : "";
            double la = 999, lo = 999;
            if (el.TryGetProperty("lat", out var pLa))
                double.TryParse(pLa.GetString(), NumberStyles.Float,
                                CultureInfo.InvariantCulture, out la);
            if (el.TryGetProperty("lon", out var pLo))
                double.TryParse(pLo.GetString(), NumberStyles.Float,
                                CultureInfo.InvariantCulture, out lo);
            string fuz = "";
            if (el.TryGetProperty("extratags", out var xt) &&
                xt.ValueKind == JsonValueKind.Object &&
                xt.TryGetProperty("timezone", out var tzp) &&
                tzp.ValueKind == JsonValueKind.String)
                fuz = tzp.GetString() ?? "";
            if (la < 900 && lo < 900) res.Add((nom, aff, la, lo, fuz));
        }
    }

    // fuseau horaire IANA d'un point geographique : service de secours
    // quand OpenStreetMap ne renvoie pas extratags.timezone (Open-Meteo,
    // service meteo gratuit sans cle, renvoie "timezone" pour des
    // coordonnees, ex. "Europe/Paris").
    public static async System.Threading.Tasks.Task<string> FuseauDeCoordonneesAsync(
        double lat, double lon)
    {
        try
        {
            string url = "https://api.open-meteo.com/v1/forecast?latitude=" +
                         lat.ToString("0.####", CultureInfo.InvariantCulture) +
                         "&longitude=" +
                         lon.ToString("0.####", CultureInfo.InvariantCulture) +
                         "&timezone=auto&forecast_days=1";
            using (var rep = await http.GetAsync(url))
            {
                rep.EnsureSuccessStatusCode();
                using var doc = JsonDocument.Parse(await rep.Content.ReadAsStringAsync());
                if (doc.RootElement.TryGetProperty("timezone", out var tz) &&
                    tz.ValueKind == JsonValueKind.String)
                    return tz.GetString() ?? "";
            }
        }
        catch (Exception) { }
        return "";
    }

    bool ValideSelection()
    {
        int i = lbRes.SelectedIndex;
        if (i < 0 || i >= res.Count) return false;
        Ville = res[i].nom != "" ? res[i].nom : res[i].affiche.Split(',')[0].Trim();
        // certains objets OpenStreetMap portent un nom du type
        // "Etampes (Essonne) FRANCE" : on garde la partie avant la parenthese
        int par = Ville.IndexOf(" (");
        if (par > 0) Ville = Ville.Substring(0, par).Trim();
        Affiche = res[i].affiche;
        Latitude = res[i].lat;
        Longitude = res[i].lon;
        Fuseau = res[i].fuseau;
        Choisi = true;
        return true;
    }
}
