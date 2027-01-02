using System.Drawing.Drawing2D;

namespace AstUniv;

// Fenetre Yi King du theme chinois. En haut : l'hexagramme de naissance (regle
// validee : trigramme superieur = pilier du Jour, inferieur = pilier de
// l'Heure, branches terrestres -> trigrammes par les 24 montagnes du
// Luo Pan). En dessous : une nouvelle consultation independante, avec le
// tirage interactif par les trois pieces, une valeur par trait du bas vers
// le haut (6 = vieux Yin mutable, 7 = jeune Yang, 8 = jeune Yin, 9 = vieux
// Yang mutable). Les traits mutables
// (pastille rouge pour le vieux Yang, bleue pour le vieux Yin) se
// transforment en leur contraire et
// donnent l'hexagramme transforme : le premier hexagramme decrit la
// situation presente, le second la tendance. Les jugements sont ceux
// de la fiche, personnalisables dans Textes\Chinois\Hexagrammes.txt.
public class YiKingForm : Form
{
    readonly Panel pNatal, pTirage;
    readonly RichTextBox tx;

    readonly int trigSup, trigInf, numNatal;

    int[] tirage;                 // 6 valeurs 6..9, du bas vers le haut
    int nbTraits;                 // traits deja tires (0 a 6)
    int numDepart, numArrivee;
    readonly TextBox tbQuestion;  // la question posee a l'oracle
    readonly Button bCommencer;   // lancer le tirage / nouveau tirage
    bool commence;                // le tirage est-il lance ?
    Rectangle rectPieces;         // zone cliquable des trois pieces

    static readonly Color CouleurTrait = Color.FromArgb(96, 64, 20);
    static readonly Color CouleurYangMute = Color.Firebrick;  // vieux Yang (9)
    static readonly Color CouleurYinMute = Color.RoyalBlue;   // vieux Yin (6)

    public YiKingForm(Theme th, Carte c)
    {
        Text = Textes.T("Yi King") + " — " + th.Nom;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9F);
        KeyPreview = true;
        KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };

        var ecran = Screen.FromControl(this).Bounds;
        int lh = Math.Min(320, ecran.Height - 480);       // zone de dessin
        if (lh < 160) lh = 160;
        ClientSize = new Size(780, lh + 298);

        // ---- hexagramme de naissance, reduit de moitie, en haut de la fenetre ----
        var lN = new Label { Text = Textes.T("Hexagramme de naissance — sup = Jour, inf = Heure"),
                             Left = 12, Top = 10, AutoSize = true };
        pNatal = new Panel { Left = 12, Top = 30, Width = 230, Height = (lh - 14) / 2 + 30 };
        pNatal.Paint += PNatalPaint;

        // ---- nouvelle consultation independante, puis tirage par les trois pieces ----
        int qy = pNatal.Bottom + 12;
        var lQ = new Label { Text = Textes.T("Nouvelle consultation :\n(tirage indépendant)"), Left = 12, Top = qy + 3, AutoSize = true };
        tbQuestion = new TextBox { Left = 165, Top = qy, Width = 400 };
        bCommencer = new Button { Left = 585, Top = qy - 2, Width = 130, Height = 28,
                                  Text = Textes.T("Commencer...") };
        bCommencer.Click += (s, e) => Commencer();
        pTirage = new Panel { Left = 12, Top = qy + 54, Width = ClientSize.Width - 24,
                              Height = ClientSize.Height - (qy + 54) - 142 };
        pTirage.Paint += PTiragePaint;
        pTirage.MouseClick += PTirageMouseClick;

        // ---- volet de texte (modifiable, comme les autres fenetres) ----
        tx = new RichTextBox
        {
            Left = 12, Top = pTirage.Bottom + 6,
            Width = ClientSize.Width - 24,
            Height = 120,
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom,
            BorderStyle = BorderStyle.FixedSingle,
            WordWrap = true, TabStop = false,
            Font = new Font("Segoe UI", 10F)
        };
        ZoomTexte.Branche(tx);
        // le zoom change la police : on re-applique le gras souligne
        tx.MouseWheel += (s, e) => BeginInvoke(() => DirectionsForm.MarquerLignes(tx));

        Controls.Add(lN);
        Controls.Add(pNatal);
        Controls.Add(lQ);
        Controls.Add(tbQuestion);
        Controls.Add(bCommencer);
        Controls.Add(pTirage);
        Controls.Add(tx);

        var pil = Chinois.PiliersJourHeure(c);
        trigSup = Chinois.TrigBranche(pil.animalJ);
        trigInf = Chinois.TrigBranche(pil.brancheH);
        numNatal = Chinois.HexagrammeDeTraits(Chinois.TraitsHexagramme(trigSup, trigInf));

        MAJTextes();
    }

    // ---- tirage : trois pieces par trait, du bas vers le haut ----
    // chaque piece vaut 2 (pile) ou 3 (face) ; la somme donne la valeur
    // du trait : 6 = vieux Yin, 7 = jeune Yang, 8 = jeune Yin, 9 = vieux
    // Yang (probabilites classiques 1/8, 3/8, 3/8, 1/8).
    // le bouton lance le tirage ; les pieces prennent le relais dans le panneau
    void Commencer()
    {
        tirage = null; nbTraits = 0; numDepart = numArrivee = 0;
        commence = true;
        bCommencer.Text = Textes.T("Nouveau tirage...");
        pTirage.Invalidate();
        MAJTextes();
    }

    // un clic sur les pieces du panneau = un trait ; six jets composent
    // l'hexagramme, du bas vers le haut
    void TirerUnTrait()
    {
        if (!commence || nbTraits >= 6) return;
        var rnd = new Random();
        if (tirage == null) tirage = new int[6];
        int v = 0;
        for (int k = 0; k < 3; k++) v += rnd.Next(2) == 0 ? 2 : 3;
        tirage[nbTraits++] = v;
        if (nbTraits == 6)
        {
            numDepart = Chinois.HexagrammeDeTraits(tirage);
            numArrivee = Chinois.HexagrammeDeTraits(Transforme());
        }
        pTirage.Invalidate();
        MAJTextes();
    }

    void PTirageMouseClick(object s, MouseEventArgs e)
    {
        if (commence && nbTraits < 6 && rectPieces.Contains(e.Location))
            TirerUnTrait();
    }

    // les trois pieces chinoises (rondes, trou carre), cliquables
    static void DessinePieces(Graphics g, Rectangle r)
    {
        int d = Math.Min(r.Height - 4, 34);
        int y = r.Y + (r.Height - d) / 2;
        int pas = (r.Width - d) / 2;
        for (int i = 0; i < 3; i++)
        {
            int x = r.X + i * pas;
            using var b = new SolidBrush(Color.FromArgb(206, 162, 92));
            g.FillEllipse(b, x, y, d, d);
            using var pr = new Pen(Color.FromArgb(122, 84, 34), 1.8f);
            g.DrawEllipse(pr, x, y, d, d);
            int c = d / 3;
            using var bh = new SolidBrush(SystemColors.Control);
            g.FillRectangle(bh, x + (d - c) / 2, y + (d - c) / 2, c, c);
            g.DrawRectangle(pr, x + (d - c) / 2, y + (d - c) / 2, c, c);
        }
    }

    // les traits mutables se transforment en leur contraire
    int[] Transforme()
    {
        var t = (int[])tirage.Clone();
        for (int i = 0; i < 6; i++)
        {
            if (t[i] == 9) t[i] = 8;          // vieux Yang -> jeune Yin
            else if (t[i] == 6) t[i] = 7;     // vieux Yin -> jeune Yang
        }
        return t;
    }

    // ---- dessin d'un hexagramme : 6 traits du bas vers le haut ----
    // (7 = Yang, 8 = Yin, 9 = vieux Yang, 6 = vieux Yin ; pastille rouge
    // = vieux Yang, bleue = vieux Yin : le trait mutable se transforme)
    static void DessineHexagramme(Graphics g, Rectangle r, int[] traits, int nb = 6)
    {
        float h = r.Height / 6f;
        float lw = Math.Min(r.Width * 0.72f, h * 5f);
        float x0 = r.Left + (r.Width - lw) / 2f;
        float ep = Math.Max(3f, h * 0.16f);
        using var pen = new Pen(CouleurTrait, ep);
        for (int i = 0; i < nb; i++)
        {
            float y = r.Bottom - (i + 0.5f) * h;
            bool yang = traits[i] == 7 || traits[i] == 9;
            if (yang)
            {
                g.DrawLine(pen, x0, y, x0 + lw, y);
            }
            else
            {
                float demi = lw / 2f, g2 = Math.Max(6f, lw * 0.12f);
                g.DrawLine(pen, x0, y, x0 + demi - g2 / 2, y);
                g.DrawLine(pen, x0 + demi + g2 / 2, y, x0 + lw, y);
            }
            if (traits[i] == 6 || traits[i] == 9)
            {
                using var b = new SolidBrush(
                    traits[i] == 9 ? CouleurYangMute : CouleurYinMute);
                float d = Math.Max(7f, h * 0.3f);
                g.FillEllipse(b, x0 + lw / 2 - d / 2, y - d / 2, d, d);
            }
        }
    }

    void Centre(Graphics g, string txt, Font f, int y, int largeur)
    {
        var sz = g.MeasureString(txt, f);
        g.DrawString(txt, f, Brushes.Black, (largeur - sz.Width) / 2f, y);
    }

    void PNatalPaint(object s, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var fT = new Font(Font.FontFamily, 8.25F);
        using var fG = new Font(Font.FontFamily, 10F, FontStyle.Bold);
        var traits = Chinois.TraitsHexagramme(trigSup, trigInf);
        DessineHexagramme(g, new Rectangle(30, 4, pNatal.Width - 60, pNatal.Height - 44), traits);
        Centre(g, Chinois.GlypheHex(numNatal) + "  N\u00ba " + numNatal, fG, pNatal.Height - 38, pNatal.Width);
        Centre(g, Chinois.NomHex(numNatal), fT, pNatal.Height - 16, pNatal.Width);
    }

    void PTiragePaint(object s, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var fT = new Font(Font.FontFamily, 8.25F);
        int w = pTirage.Width, h = pTirage.Height;

        if (!commence)
            return;                     // question posee, tirage non lance

        // les pieces restent visibles pendant tout le tirage
        if (nbTraits < 6)
        {
            rectPieces = new Rectangle(w / 2 - 60, 6, 120, 38);
            DessinePieces(g, rectPieces);
            Centre(g, nbTraits == 0
                       ? Textes.T("Pressez six fois sur les pièces, du bas vers le haut")
                       : string.Format(Textes.T("Pressez encore {0} fois sur les pièces"), 6 - nbTraits),
                   fT, 50, w);
        }

        if (nbTraits == 0) return;      // pas encore de trait : rien d'autre

        int hz = h - 106;
        if (nbTraits < 6)
        {
            DessineHexagramme(g, new Rectangle(w / 2 - 90, 64, 180, hz), tirage, nbTraits);
            Centre(g, string.Format(Textes.T("Trait {0} sur 6"), nbTraits), fT, h - 38, w);
            return;
        }

        bool aMute = tirage.Any(v => v == 6 || v == 9);
        if (aMute)
        {
            // hexagramme de depart a gauche, transforme a droite, fleche
            int lg = w / 2 - 46;
            DessineHexagramme(g, new Rectangle(8, 64, lg, hz), tirage);
            DessineHexagramme(g, new Rectangle(w / 2 + 38, 64, lg, hz), Transforme());
            using (var pen = new Pen(CouleurTrait, 2f))
            {
                pen.CustomEndCap = new AdjustableArrowCap(5, 6);
                g.DrawLine(pen, w / 2 - 32, 64 + hz / 2, w / 2 + 32, 64 + hz / 2);
            }
            string cg = Chinois.GlypheHex(numDepart) + " N\u00ba " + numDepart + Textes.T(" — présent");
            string cd = Chinois.GlypheHex(numArrivee) + " N\u00ba " + numArrivee + Textes.T(" — tendance");
            var sc = g.MeasureString(cg, fT);
            var sd = g.MeasureString(cd, fT);
            g.DrawString(cg, fT, Brushes.Black, 8 + (lg - sc.Width) / 2f, h - 38);
            g.DrawString(cd, fT, Brushes.Black, w / 2 + 38 + (lg - sd.Width) / 2f, h - 38);
        }
        else
        {
            DessineHexagramme(g, new Rectangle(w / 2 - 90, 64, 180, hz), tirage);
            Centre(g, Chinois.GlypheHex(numDepart) + "  N\u00ba " + numDepart +
                      Textes.T("— aucun trait mutable : l'oracle est fixe"), fT, h - 38, w);
        }
    }

    // ---- volet de texte : natal + tirage, mise en forme marquee ----
    void MAJTextes()
    {
        var lignes = new List<string>();
        lignes.Add(Textes.T("── HEXAGRAMME DE NAISSANCE (YI KING) ──"));
        lignes.Add("");
        lignes.Add("  " + Chinois.GlypheHex(numNatal) + " N\u00ba " + numNatal + " \u2014 " + Chinois.NomHex(numNatal));
        lignes.Add(string.Format(Textes.T("  Trigramme supérieur : {0} — pilier du Jour"), Chinois.TrigrammeTxt(trigSup)));
        lignes.Add(string.Format(Textes.T("  Trigramme inférieur : {0} — pilier de l'Heure"), Chinois.TrigrammeTxt(trigInf)));
        lignes.Add("  " + Textes.T("Jugement : ") + Chinois.TexteHex(numNatal));
        lignes.Add("  " + Textes.T("Image : ") + Chinois.TexteImage(numNatal));

        if (commence)
        {
            lignes.Add("");
            lignes.Add(Textes.T("── NOUVELLE CONSULTATION ──"));
            lignes.Add(Textes.T("── TIRAGE INDÉPENDANT PAR LES TROIS PIÈCES ──"));
            lignes.Add("");
            string q = tbQuestion.Text.Trim();
            lignes.Add("  " + Textes.T("Question : ") + (q.Length > 0 ? q : Textes.T("(non précisée)")));
            lignes.Add("");
            if (nbTraits < 6)
            {
                lignes.Add(nbTraits == 0
                    ? Textes.T("  Tirage lancé : pressez six fois sur les piéces.")
                    : string.Format(Textes.T("  Tirage en cours : trait {0} sur 6 — pressez encore {1} fois."),
                        nbTraits, 6 - nbTraits));
                if (nbTraits > 0)
                    lignes.Add(string.Format(Textes.T("  Traits déjà tirés (du bas vers le haut) : {0}   (6 vieux Yin bleu, 7 jeune Yang, 8 jeune Yin, 9 vieux Yang rouge)"),
                               string.Join("  ", tirage.Take(nbTraits))));
            }
            else
            {
            lignes.Add("  " + Chinois.GlypheHex(numDepart) + " N\u00ba " + numDepart + " \u2014 " + Chinois.NomHex(numDepart));
            lignes.Add(string.Format(Textes.T("  Traits du bas vers le haut : {0}   (6 vieux Yin bleu, 7 jeune Yang, 8 jeune Yin, 9 vieux Yang rouge)"),
                       string.Join("  ", tirage)));
            var mut = Enumerable.Range(0, 6).Where(i => tirage[i] == 6 || tirage[i] == 9).ToList();
            foreach (int i in mut)
            {
                lignes.Add(string.Format(Textes.T("  Trait {0} : {1}"), i + 1,
                    tirage[i] == 9 ? Textes.T("vieux Yang (pastille rouge) — il se transforme en Yin") :
                                      Textes.T("vieux Yin (pastille bleue) — il se transforme en Yang")));
                lignes.Add("      " + Chinois.TexteTrait(numDepart, i + 1));
            }
            lignes.Add("  " + Textes.T("Jugement : ") + Chinois.TexteHex(numDepart));
            lignes.Add("  " + Textes.T("Image : ") + Chinois.TexteImage(numDepart));
            if (mut.Count > 0)
            {
                lignes.Add("");
                lignes.Add("  " + Textes.T("Tendance : ") + Chinois.GlypheHex(numArrivee) + " N\u00ba " + numArrivee +
                           " \u2014 " + Chinois.NomHex(numArrivee));
                lignes.Add("  " + Textes.T("Jugement de la tendance : ") + Chinois.TexteHex(numArrivee));
                lignes.Add("  " + Textes.T("Image de la tendance : ") + Chinois.TexteImage(numArrivee));
            }
            else
            {
                lignes.Add(Textes.T("  Aucun trait mutable : l'oracle est fixe, pas de tendance."));
            }
            }
        }

        tx.Text = string.Join(Environment.NewLine, lignes);
        DirectionsForm.MarquerLignes(tx);
    }
}
