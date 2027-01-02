using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace AstUniv;

// Fenetre des transits annuels : frise graphique sur l'annee, comme
// AfficheTransits du BCB5 (barres colorees par famille d'aspect, repere
// du jour de l'aspect exact, colonnes mensuelles), defilement vertical.
// Les transits qui se chevauchent dans le temps sont etales sur des
// sous-lignes a l'interieur de chaque cible (sinon, avec les orbes de
// transit larges, les barres se superposent et deviennent illisibles).
// La hauteur des lignes est mesuree dans la police reellement utilisee
// (mise a l'echelle DPI de Windows).
public class TransitsForm : Form
{
    // une ligne par cible ; chaque ligne contient des sous-lanes sans
    // chevauchement de barres
    class LigneCible
    {
        public string Nom, Glyphe;
        public List<List<Calcul.Transit>> Lanes = new List<List<Calcul.Transit>>();
    }

    readonly List<Calcul.Transit> transits;
    readonly List<LigneCible> lignes = new List<LigneCible>();
    readonly int annee, nbJours, hLigne, hEntete, hTotale;
    readonly string titre;

    readonly int MG;        // marge gauche (colonne nom + glyphe), mesuree
    readonly int xGlyphe;   // x du glyphe de la cible, cale avant la frise
    const int MD = 16;      // marge droite
    const int HT = 46;      // hauteur de l'entete (titre + mois)
    const int LH = 24;      // hauteur minimale d'une ligne

    readonly Font fTitre = new Font("Segoe UI", 9.5F, FontStyle.Bold);
    readonly Font fMois = new Font("Segoe UI", 8F);
    readonly Font fNom = new Font("Segoe UI", 8F);
    readonly Font fGlyphe = new Font("Segoe UI Symbol", 10.5F);

    public TransitsForm(string titre, List<Calcul.Transit> transits, int annee)
    {
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        this.titre = titre;
        this.transits = transits;
        this.annee = annee;
        nbJours = DateTime.IsLeapYear(annee) ? 366 : 365;
        Text = titre;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9F);
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScroll = true;

        // repartition des transits : une ligne par cible, une sous-lane
        // par paquet de barres qui ne se chevauchent pas
        foreach (var t in transits)
        {
            var lig = lignes.Find(l => l.Nom == t.CibleNom);
            if (lig == null)
            {
                lig = new LigneCible { Nom = t.CibleNom, Glyphe = t.CibleGlyphe };
                lignes.Add(lig);
            }
            bool place = false;
            foreach (var lane in lig.Lanes)
            {
                if (!lane.Exists(b => t.JourDebut <= b.JourFin && b.JourDebut <= t.JourFin))
                {
                    lane.Add(t); place = true; break;
                }
            }
            if (!place) lig.Lanes.Add(new List<Calcul.Transit> { t });
        }

        // colonne des noms dimensionnee sur le nom le plus long dans la
        // langue affichee (sinon les noms longs mordent sur le glyphe) ;
        // le glyphe est cale a droite, juste avant le debut de la frise
        float maxNom = 0, maxGlyphe = 0;
        foreach (var lig in lignes)
        {
            maxNom = Math.Max(maxNom, TextRenderer.MeasureText(Textes.T(lig.Nom), fNom).Width);
            maxGlyphe = Math.Max(maxGlyphe, TextRenderer.MeasureText(lig.Glyphe, fGlyphe).Width);
        }
        MG = Math.Max(110, (int)Math.Ceiling(4 + maxNom + 12 + maxGlyphe + 10));
        xGlyphe = MG - (int)Math.Ceiling(maxGlyphe) - 10;

        // hauteurs mesurees dans la police reellement utilisee
        hLigne = Math.Max(LH, TextRenderer.MeasureText("Ag \u2609 \u25b3 AC", fGlyphe).Height + 9);
        hEntete = Math.Max(HT, TextRenderer.MeasureText(titre, fTitre).Height +
                                TextRenderer.MeasureText("janvier", fMois).Height + 10);
        int nl = 0;
        foreach (var lig in lignes) nl += Math.Max(1, lig.Lanes.Count);
        hTotale = hEntete + nl * hLigne + 14;

        int w = Math.Min(1250, Screen.FromControl(this).Bounds.Width - 80);
        var p = new Panel { Width = w, Height = hTotale };
        p.Paint += Dessine;
        Controls.Add(p);
        ClientSize = new Size(Math.Min(w + 22, Screen.FromControl(this).Bounds.Width - 60),
                              Math.Min(hTotale + 8, Screen.FromControl(this).Bounds.Height - 80));
    }

    void Dessine(object sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Color.White);
        int w = ((Panel)sender).Width;
        double lm = (w - MG - MD) / (double)nbJours;   // largeur d'un jour

        // titre
        g.DrawString(titre, fTitre, Brushes.Black, MG, 2);

        // noms des mois, colonnes verticales aux bords de mois
        int[] djm = { 31, DateTime.IsLeapYear(annee) ? 29 : 28, 31, 30, 31, 30,
                      31, 31, 30, 31, 30, 31 };
        string[] mois = Textes.MoisCourts;
        int yMois = hEntete - TextRenderer.MeasureText("janvier", fMois).Height - 2;
        double cum = 0;
        for (int m = 0; m < 12; m++)
        {
            float x = (float)(MG + cum * lm);
            using (var pen = new Pen(Color.FromArgb(190, 190, 190)))
                g.DrawLine(pen, x, hEntete - 4, x, ((Panel)sender).Height);
            g.DrawString(mois[m], fMois, Brushes.Gray, x + 3, yMois);
            cum += djm[m];
        }

        // lignes : nom et glyphe de la cible a gauche, barres dans les lanes
        int y = hEntete;
        foreach (var lig in lignes)
        {
            int nLanes = Math.Max(1, lig.Lanes.Count);

            // fond alterne par cible + separateur
            if (lignes.IndexOf(lig) % 2 == 1)
            {
                using (var b = new SolidBrush(Color.FromArgb(246, 246, 250)))
                    g.FillRectangle(b, 0, y, w, nLanes * hLigne);
            }
            using (var pen = new Pen(Color.FromArgb(210, 210, 220)))
                g.DrawLine(pen, 0, y, w, y);
            int yc = y + (nLanes * hLigne - fNom.Height) / 2;
            g.DrawString(Textes.T(lig.Nom), fNom, Brushes.Black, 4, yc);
            g.DrawString(lig.Glyphe, fGlyphe, Brushes.Black, xGlyphe, yc);

            for (int k = 0; k < lig.Lanes.Count; k++)
            {
                foreach (var t in lig.Lanes[k])
                {
                    int yb = y + k * hLigne + 3;

                    Color c1, c2;
                    switch (t.Aspect)
                    {
                        case 0:     // conjonction : pale cyan / exact marron
                            c1 = Color.FromArgb(205, 250, 255); c2 = Color.FromArgb(128, 0, 0);
                            break;
                        case 1:     // sextile
                        case 3:     // trigone : harmonieux, pale jaune / exact bleu
                            c1 = Color.FromArgb(255, 252, 195); c2 = Color.FromArgb(0, 0, 200);
                            break;
                        default:    // tensif (carre, opposition) et mineurs : pale violet / exact rouge
                            c1 = Color.FromArgb(226, 208, 250); c2 = Color.FromArgb(200, 0, 0);
                            break;
                    }

                    float x1 = (float)(MG + t.JourDebut * lm);
                    float x2 = (float)(MG + (t.JourFin + 1) * lm);
                    using (var b = new SolidBrush(c1))
                        g.FillRectangle(b, x1, yb, Math.Max(3, x2 - x1), hLigne - 7);
                    if (t.JourExact >= 0)
                    {
                        float xe = (float)(MG + t.JourExact * lm);
                        using (var b = new SolidBrush(c2))
                            g.FillRectangle(b, xe, yb, Math.Max(2, (float)lm), hLigne - 7);
                    }
                    g.DrawString(t.GlypheTrans + " " + Calcul.TransSym[t.Aspect] + " " + t.CibleGlyphe,
                                 fGlyphe, Brushes.Black, x1 + 3, yb - 3);
                }
            }
            y += nLanes * hLigne;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { fTitre.Dispose(); fMois.Dispose(); fNom.Dispose(); fGlyphe.Dispose(); }
        base.Dispose(disposing);
    }
}
