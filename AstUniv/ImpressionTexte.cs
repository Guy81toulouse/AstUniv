using System.Drawing.Printing;

namespace AstUniv;

// impression d'un texte par Ctrl+P (fenetres de resultats DirectionsForm
// et aide AideForm) : dialogue d'impression, pagination automatique,
// titre en tete de page.
public static class ImpressionTexte
{
    public static void Imprimer(Form parent, string titre, string contenu, Font police)
    {
        if (string.IsNullOrWhiteSpace(contenu)) return;
        try
        {
            using var doc = new PrintDocument { DocumentName = titre };
            var policeImp = new Font(police.FontFamily, 10F);
            var policeTitre = new Font(police.FontFamily, 10F, FontStyle.Bold);
            int pos = 0;
            doc.PrintPage += (s, e) =>
            {
                var marge = e.MarginBounds;
                e.Graphics.DrawString(titre, policeTitre, Brushes.Black,
                                      marge.Left, marge.Top);
                var zone = new RectangleF(marge.Left, marge.Top + 28,
                                          marge.Width, marge.Height - 28);
                var fmt = new StringFormat(StringFormat.GenericTypographic);
                // nombre de caracteres tenant dans la zone (pagination)
                e.Graphics.MeasureString(contenu.Substring(pos), policeImp,
                    new SizeF(zone.Width, zone.Height), fmt,
                    out int nbCar, out int nbLignes);
                if (nbCar <= 0) nbCar = contenu.Length - pos;
                e.Graphics.DrawString(contenu.Substring(pos, nbCar),
                                      policeImp, Brushes.Black, zone, fmt);
                pos += nbCar;
                e.HasMorePages = pos < contenu.Length;
            };
            using var dlg = new PrintDialog { Document = doc, UseEXDialog = true };
            if (dlg.ShowDialog(parent) == DialogResult.OK)
                doc.Print();
        }
        catch (Exception ex)
        {
            MessageBox.Show(parent, Textes.T("Impression impossible : ") + ex.Message,
                            Textes.T("Impression"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
