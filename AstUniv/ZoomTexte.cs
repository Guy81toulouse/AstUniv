namespace AstUniv;

// Ctrl + molette de la souris : agrandit ou reduit la police du controle
// (comme dans Notepad++). A brancher sur chaque fenetre de texte :
// ZoomTexte.Branche(texte); bornes 7 a 22 points, pas de 1 point.
static class ZoomTexte
{
    public static void Branche(Control c)
    {
        c.MouseWheel += (s, e) =>
        {
            if (!Control.ModifierKeys.HasFlag(Keys.Control)) return;
            var f = c.Font;
            float taille = f.Size + (e.Delta > 0 ? 1f : -1f);
            if (taille < 7f) taille = 7f;
            if (taille > 22f) taille = 22f;
            if (taille != f.Size) c.Font = new Font(f.FontFamily, taille, f.Style);
            if (e is HandledMouseEventArgs hme) hme.Handled = true;
        };
    }
}
