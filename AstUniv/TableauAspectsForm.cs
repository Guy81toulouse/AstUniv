namespace AstUniv;

// Tableau des aspects du theme (grille carree comme les grands logiciels).
// Corps du tableau : les 10 planetes, les corps supplementaires (noeuds,
// Lilith, Chiron, asteroides selon les preferences ; pas les etoiles
// fixes, la grille serait trop large), puis l'Ascendant et le Milieu du
// Ciel. Triangle superieur : glyphe de l'aspect colore ; triangle
// inferieur : orbe en degres-minutes ; diagonale : signe du corps. Un
// clic sur une case (ou sur l'en-tete d'un corps) allume la lecture dans
// la fiche du bas, comme l'allumage de la roue.
public class TableauAspectsForm : Form
{
    const int CS = 60;                       // taille d'une case
    const int Marge = 60;                    // marge : les en-tetes ne sont ni colles aux bords ni coupes

    readonly Carte c;
    readonly Theme th;
    readonly List<(string glyphe, string nom, double lon, bool retro)> corps;
    readonly List<Calcul.Aspect> aspects;
    readonly Panel grille;
    readonly TextBox tx;

    // couleurs des types d'aspects (0-4 majeurs, 5-10 mineurs)
    static readonly Color[] CoulType =
    {
        Color.FromArgb(210, 160, 0),         // conjonction (jaune/dore)
        Color.FromArgb(0, 110, 200),         // sextile (bleu harmonique)
        Color.FromArgb(200, 30, 30),         // carre (rouge dissonant)
        Color.FromArgb(0, 110, 200),         // trigone (bleu harmonique)
        Color.FromArgb(200, 30, 30),         // opposition (rouge dissonant)
        Color.FromArgb(140, 140, 140), Color.FromArgb(140, 140, 140),
        Color.FromArgb(140, 140, 140), Color.FromArgb(140, 140, 140),
        Color.FromArgb(140, 140, 140), Color.FromArgb(140, 140, 140)
    };
    static readonly string[] NomsAspects =
    {
        "conjonction", "sextile", "carre", "trigone", "opposition",
        "semi-sextile", "semi-carre", "quintile", "sesquicarre",
        "biquintile", "quinconce"
    };

    public TableauAspectsForm(Carte carte, Theme theme)
    {
        c = carte;
        th = theme;

        // corps du tableau : planetes + corps supplementaires + AS + MC
        var lc = new List<(string glyphe, string nom, double lon, bool retro)>();
        for (int i = 0; i <= 9; i++)
            lc.Add((Calcul.GlyphesPlanetes[i], Textes.T(Calcul.NomsPlanetes[i]), c.Lon[i], c.Retro[i]));
        foreach (var ex in c.Extra)
            if (ex.Genre != 3)               // etoiles fixes exclues : grille trop large
                lc.Add((ex.Glyphe, Textes.T(ex.Nom), ex.Lon, ex.RetroAffiche));
        lc.Add(("AC", Textes.T("Ascendant"), c.Asc, false));
        lc.Add(("MC", Textes.T("Milieu du Ciel"), c.Mc, false));
        corps = lc;
        aspects = AspectsEtendus();

        Text = Textes.T("Tableau des aspects") + " \u2014 " + th.Nom;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(500, 380);
        Size = new Size(820, 880);

        tx = new TextBox
        {
            Multiline = true, ReadOnly = true, Dock = DockStyle.Bottom,
            Height = 118, Font = new Font("Consolas", 11f),
            BackColor = Color.White, TabStop = false, WordWrap = true,
            Text = Textes.T("Cliquez sur une case : aspect ; sur une case de la diagonale : position du corps (avec maison) ; sur un en-t\u00eate : tous ses aspects. ") +
                   Textes.T("Le tableau comprend les plan\u00e8tes, les corps suppl\u00e9mentaires (n\u0153uds, Lilith, Chiron, ast\u00e9ro\u00efdes), l'Ascendant et le Milieu du Ciel.")
        };
        ZoomTexte.Branche(tx);
        tx.Select(0, 0);
        Shown += (s, e) => tx.Select(0, 0);

        grille = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        grille.Paint += GrillePaint;
        grille.MouseClick += GrilleClic;
        Controls.Add(grille);
        Controls.Add(tx);
    }

    // aspects entre tous les corps du tableau, memes angles et orbes que
    // Calcul.Aspects pour les planetes (majeurs d'abord, mineurs si la
    // preference les active)
    List<Calcul.Aspect> AspectsEtendus()
    {
        var liste = new List<Calcul.Aspect>();
        double[] angle = { 0, 60, 90, 120, 180, 30, 45, 72, 135, 144, 150 };
        double[] orb = Prefs.Orbes;
        int na = Prefs.AspectsMineurs ? 11 : 5;
        for (int i = 0; i < corps.Count; i++)
            for (int j = i + 1; j < corps.Count; j++)
            {
                double d = Math.Abs(Calcul.Norme360(corps[i].lon - corps[j].lon));
                if (d > 180) d = 360 - d;
                for (int k = 0; k < na; k++)
                {
                    if (Math.Abs(d - angle[k]) <= orb[k])
                    {
                        liste.Add(new Calcul.Aspect { I = i, J = j, Type = k, Orb = d - angle[k] });
                        break;      // le majeur a la priorite (teste en premier)
                    }
                }
            }
        return liste;
    }

    Rectangle Cellule(int i, int j) =>
        new Rectangle(Marge + j * CS, Marge + i * CS, CS, CS);

    Calcul.Aspect? Cherche(int i, int j)
    {
        if (i > j) (i, j) = (j, i);
        foreach (var a in aspects) if (a.I == i && a.J == j) return a;
        return null;
    }

    void GrillePaint(object sender, PaintEventArgs g)
    {
        var fGly = new Font("Segoe UI Symbol", 13f, FontStyle.Regular);
        var fTxt = new Font("Segoe UI", 7.5f);
        var pGrille = new Pen(Color.FromArgb(200, 200, 200));
        int n = corps.Count;
        g.Graphics.TranslateTransform(grille.AutoScrollPosition.X, grille.AutoScrollPosition.Y);

        // lignes du quadrillage
        for (int k = 0; k <= n; k++)
        {
            g.Graphics.DrawLine(pGrille, Marge + k * CS, Marge, Marge + k * CS, Marge + n * CS);
            g.Graphics.DrawLine(pGrille, Marge, Marge + k * CS, Marge + n * CS, Marge + k * CS);
        }

        // en-tetes : glyphes des corps (haut et gauche)
        for (int k = 0; k < n; k++)
        {
            Color coulTete = Color.FromArgb(90, 60, 30);
            StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.Graphics.DrawString(corps[k].glyphe, fGly, new SolidBrush(coulTete),
                                  Cellule(-1, k), sf);
            g.Graphics.DrawString(corps[k].glyphe, fGly, new SolidBrush(coulTete), Cellule(k, -1), sf);
            if (k < 10)   // noms des planetes au-dessus ; les autres corps : glyphe suffit
                g.Graphics.DrawString(Textes.T(Calcul.NomsPlanetes[k]), fTxt, new SolidBrush(coulTete),
                                      new Rectangle(Marge + k * CS, Marge - 26, CS, 14), sf);
        }

        // cases : diagonale (signe + degre), triangle haut (aspect),
        // triangle bas (orbe)
        for (int i = 0; i < n; i++)
        {
            for (int j = 0; j < n; j++)
            {
                var r = Cellule(i, j);
                StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                if (i == j)
                {
                    int sg = Calcul.SigneDe(corps[i].lon);
                    g.Graphics.DrawString(Calcul.GlyphesSignes[sg], fGly,
                                          new SolidBrush(Color.FromArgb(120, 90, 40)), r, sf);
                    g.Graphics.DrawString(DegMin(corps[i].lon), fTxt,
                                          new SolidBrush(Color.FromArgb(90, 90, 90)),
                                          new Rectangle(r.X, r.Y + r.Height - 19, r.Width, 15), sf);
                }
                else if (j > i)
                {
                    var a = Cherche(i, j);
                    if (a != null)
                        g.Graphics.DrawString(Calcul.GlyphesAspects[a.Value.Type], fGly,
                                              new SolidBrush(CoulType[a.Value.Type]), r, sf);
                }
                else
                {
                    var a = Cherche(i, j);
                    if (a != null)
                        g.Graphics.DrawString(OrbStr(a.Value.Orb), fTxt,
                                              new SolidBrush(Color.FromArgb(120, 120, 120)), r, sf);
                }
            }
        }
        g.Graphics.ResetTransform();
    }

    void GrilleClic(object sender, MouseEventArgs e)
    {
        // coordonnees contenues (le tableau peut defiler)
        int dx = e.X - grille.AutoScrollPosition.X, dy = e.Y - grille.AutoScrollPosition.Y;
        int j = (dx - Marge) / CS, i = (dy - Marge) / CS;
        if (i < -1 || j < -1 || i >= corps.Count || j >= corps.Count) return;
        if (i >= 0 && j >= 0)
        {
            if (i == j) { tx.Text = PositionStr(i); return; }
            var a = Cherche(i, j);
            tx.Text = a == null ? string.Format(Textes.T("Aucun aspect entre {0} et {1}."), corps[i].nom, corps[j].nom)
                                : AspectStr(i, j, a.Value);
            return;
        }
        // en-tete : tous les aspects du corps
        int p = i >= 0 ? i : j;
        var lignes = new List<string> { string.Format(Textes.T("{0} \u2014 tous ses aspects :"), corps[p].nom) };
        foreach (var a in aspects)
        {
            if (a.I == p) lignes.Add("   " + AspectStr(a.I, a.J, a));
            else if (a.J == p) lignes.Add("   " + AspectStr(a.J, a.I, a));
        }
        if (lignes.Count == 1) lignes.Add("   " + Textes.T("(aucun)"));
        tx.Text = string.Join("\r\n", lignes);
    }

    string AspectStr(int i, int j, Calcul.Aspect a) =>
        corps[i].nom + " " + Calcul.GlyphesAspects[a.Type] + " " +
        corps[j].nom + "   (" + Textes.T(NomsAspects[a.Type]) +
        (a.Type >= 5 ? " " + Textes.T("mineur") : "") + ", " + Textes.T("orbe") + " " + OrbStr(a.Orb) + ")";

    string PositionStr(int i)
    {
        var b = corps[i];
        int sg = Calcul.SigneDe(b.lon);
        int m = Calcul.MaisonDe(c, b.lon);
        return b.nom + " : " + Textes.T(Calcul.NomsSignes[sg]) + " " + DegMin(b.lon) +
               (b.retro ? "  " + Textes.T("R (r\u00e9trograde)") : "") +
               (m >= 1 ? " " + Textes.T(" \u2014 Maison ") + m : "");
    }

    static string DegMin(double lon)
    {
        double d = lon % 30.0; if (d < 0) d += 30.0;
        int deg = (int)d, min = (int)Math.Round((d - deg) * 60);
        if (min == 60) { deg++; min = 0; }
        return deg + "\u00b0" + min.ToString("00") + "'";
    }

    static string OrbStr(double orb)
    {
        double o = Math.Abs(orb);
        int dg = (int)o, mn = (int)Math.Round((o - dg) * 60);
        if (mn == 60) { dg++; mn = 0; }
        return (orb < 0 ? "-" : "+") + dg + "\u00b0" + mn.ToString("00") + "'";
    }
}
