namespace AstUniv;

// Adaptation initiale aux petits écrans : ne change rien lorsque la taille
// courante tient dans la zone de travail avec les marges prévues.
internal static class FenetreAdaptative
{
    const int Marge = 16;
    const int LargeurMinimum = 520;
    const int HauteurMinimum = 300;

    public static void AppliquerSiTropGrand(Form form)
    {
        Rectangle zone = Screen.FromControl(form).WorkingArea;
        var nonClient = new Size(form.Width - form.ClientSize.Width,
                                 form.Height - form.ClientSize.Height);
        // Pendant certaines créations de handle, Windows peut déjà avoir
        // contraint la fenêtre. On réessaiera à l'événement suivant.
        if (nonClient.Width < 0 || nonClient.Height < 0) return;

        var maximum = new Size(zone.Width - 2 * Marge - nonClient.Width,
                               zone.Height - 2 * Marge - nonClient.Height);
        Size courante = form.ClientSize;
        if (courante.Width <= maximum.Width && courante.Height <= maximum.Height)
            return;

        var cible = new Size(
            Math.Max(LargeurMinimum, Math.Min(courante.Width, maximum.Width)),
            Math.Max(HauteurMinimum, Math.Min(courante.Height, maximum.Height)));

        form.StartPosition = FormStartPosition.Manual;
        form.ClientSize = cible;

        // Utilise les dimensions réelles après affectation : les bordures
        // peuvent varier selon le thème Windows et le DPI.
        int x = zone.Left + (zone.Width - form.Width) / 2;
        int y = zone.Top + (zone.Height - form.Height) / 2;
        form.Location = new Point(Math.Max(zone.Left + Marge, x),
                                  Math.Max(zone.Top + Marge, y));
    }
}
