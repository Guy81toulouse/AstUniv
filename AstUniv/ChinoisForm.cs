namespace AstUniv;

// Fenetre du theme chinois (Ba Zi) : deux roues distinctes et la fiche
// des 4 piliers en volet de droite (mise en forme identique a la fiche
// imprimable : titres et lignes de valeur en gras souligne).
//   1. Roue des 12 animaux : chaque secteur porte l'animal (medaillon
//      image) et son element fixe (medaillon + couleur du secteur :
//      Bois, Feu, Terre, Metal, Eau). Pas de planetes sur cette roue.
//   2. Zodiaque des constellations (sidereal Lahiri, comme le theme
//      vedique) : anneau exterieur = les 28 demeures lunaires chinoises
//      (xiu, celles de la fiche, ancrees sur Spica = 180 deg), anneau
//      interieur = les 27 nakshatras (0 deg Belier sideral) ; les 9
//      corps (Soleil, Lune, Mercure, Venus, Mars, Jupiter, Saturne,
//      Rahu, Ketu) sont places a leur longitude siderale reelle.
public class ChinoisForm : Form
{
    readonly Theme th;
    readonly Carte c;
    readonly Panel roue1, roue2;
    Label l2;
    SplitContainer split;

    public ChinoisForm(Theme th, Carte c)
    {
        this.th = th; this.c = c;
        Text = Textes.T("Thème chinois (Ba Zi)") + " — " + th.Nom;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9F);
        KeyPreview = true;
        KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); };

        var ecran = Screen.FromControl(this).Bounds;
        // taille de depart genereuse : sans elle la fenetre s'ouvre a la
        // taille par defaut, trop petite pour la fiche de droite
        ClientSize = new Size(Math.Min(1120, ecran.Width - 100),
                              Math.Min(780, ecran.Height - 120));
        int cw = Math.Min(380, (ecran.Height - 200) / 2);

        // separateur : volet de gauche (les deux roues) coulissant devant
        // le volet de droite (la fiche) ; le volet de garde garde sa
        // largeur quand on redimensionne la fenetre, les roues grossissent
        // marges minimales larges : le SplitContainer leve une exception
        // si la fenetre redevient trop etroite pour les respecter (DPI
        // eleve, petit ecran), on evite donc toute valeur contraignante
        split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            FixedPanel = FixedPanel.None,
            Panel1MinSize = 100,
            Panel2MinSize = 100,
            SplitterWidth = 6
        };

        // ---- roue 1 : les 12 animaux et leurs elements ----
        var l1 = new Label { Text = Textes.T("Roue des 12 animaux et des cinq éléments"),
                             Left = 12, Top = 10, AutoSize = true };
        roue1 = new Panel { Left = 12, Top = 28, Width = cw, Height = cw };
        roue1.Paint += Roue1Paint;
        roue1.MouseClick += Roue1Clic;

        // ---- roue 2 : constellations (28 xiu + 27 nakshatras) ----
        l2 = new Label { Text = Textes.T("Zodiaque sidéral (Lahiri) — 28 xiu et 27 nakshatras"),
                         Left = 12, Top = 28 + cw + 8, AutoSize = true };
        roue2 = new Panel { Left = 12, Top = 28 + cw + 28, Width = cw, Height = cw };
        roue2.Paint += Roue2Paint;
        roue2.MouseClick += Roue2Clic;

        // ---- volet de droite : la fiche comme pour l'impression ----
        var tx = new RichTextBox
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyle.None,
            WordWrap = true, TabStop = false,
            Font = new Font("Segoe UI", 10F),
            Text = string.Join(Environment.NewLine, Chinois.Fiche(c))
        };
        DirectionsForm.MarquerLignes(tx);
        ZoomTexte.Branche(tx);
        // le zoom change la police : on re-applique le gras souligne
        tx.MouseWheel += (s, e) => BeginInvoke(() => DirectionsForm.MarquerLignes(tx));

        split.Panel1.Controls.Add(l1);
        split.Panel1.Controls.Add(roue1);
        split.Panel1.Controls.Add(l2);
        split.Panel1.Controls.Add(roue2);
        split.Panel2.Controls.Add(tx);
        // bandeau du haut du volet de droite : ouverture de la fenetre Yi King
        var pHaut = new Panel { Dock = DockStyle.Top, Height = 32 };
        var bYi = new Button { Text = Textes.T("Tirage Yi King..."), Left = 8, Top = 3, Width = 130 };
        bYi.Click += (s, e) => new YiKingForm(th, c).Show(this);
        pHaut.Controls.Add(bYi);
        split.Panel2.Controls.Add(pHaut);
        Controls.Add(split);

        // double tampon partout : sans lui, le deplacement du separateur
        // et le redimensionnement laissent des trainees et des restes de
        // dessin sur les roues
        DoubleBuffered = true;
        DoubleTampon(roue1);
        DoubleTampon(roue2);
        DoubleTampon(split.Panel1);
        DoubleTampon(split.Panel2);
        split.SplitterMoved += (s, e) => { roue1.Invalidate(); roue2.Invalidate(); };

        Shown += (s, e) =>
        {
            // distance initiale bornee aux bornes autorisees du separateur
            int dist = 12 + cw + 12;
            int minD = split.Panel1MinSize + split.SplitterWidth;
            int maxD = split.Width - split.Panel2MinSize - split.SplitterWidth;
            if (maxD < minD) maxD = minD;
            dist = Math.Max(minD, Math.Min(dist, maxD));
            try { split.SplitterDistance = dist; } catch { }
            PlaceRoues();
            tx.Select(0, 0);
        };
        split.Panel1.Resize += (s, e) => PlaceRoues();
        // Ctrl+P : impression du volet de droite
        KeyDown += (s, e) =>
        {
            if (e.Control && e.KeyCode == Keys.P)
            {
                e.Handled = true;
                ImpressionTexte.Imprimer(this, Text, tx.Text, tx.Font);
            }
        };
    }

    // active le double tampon d'un controle (propriete protegee)
    static void DoubleTampon(Control ctl)
    {
        typeof(Control).GetProperty("DoubleBuffered",
            System.Reflection.BindingFlags.Instance |
            System.Reflection.BindingFlags.NonPublic)
            ?.SetValue(ctl, true);
    }

    // place les deux roues dans le volet coulissant : taille commune
    // maximale (largeur du volet, moitie de sa hauteur sous les titres)
    void PlaceRoues()
    {
        var p = split.Panel1;
        int cw2 = Math.Min(p.ClientSize.Width - 24, (p.ClientSize.Height - 68) / 2);
        if (cw2 < 90) cw2 = 90;
        roue1.SetBounds(12, 28, cw2, cw2);
        l2.SetBounds(12, 28 + cw2 + 8, l2.PreferredWidth, 20);
        roue2.SetBounds(12, 28 + cw2 + 28, cw2, cw2);
    }

    // ============ roue 1 : les 12 animaux et leurs elements ============
    void Roue1Paint(object sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;

        int W = roue1.ClientSize.Width, H = roue1.ClientSize.Height;
        float cx = W / 2f, cy = H / 2f;
        float R = Math.Min(W, H) / 2f - 12;
        if (R < 90)
        {
            g.DrawString(Textes.T("Fenêtre trop petite"), Font, Brushes.Gray, 10, 10);
            return;
        }
        float Ri = R * 0.68f;                    // rayon interieur de la couronne

        var elemAnimal = ElemAnimal;   // element fixe de chaque animal
        Color[] coulElem =
        {
            Color.FromArgb(80, 60, 140, 60),     // Bois : vert
            Color.FromArgb(80, 200, 60, 40),     // Feu : rouge
            Color.FromArgb(80, 170, 120, 40),    // Terre : ocre
            Color.FromArgb(80, 130, 130, 140),   // M\u00e9tal : gris
            Color.FromArgb(80, 40, 80, 180),     // Eau : bleu
        };
        var fCentre = new Font("Segoe UI", 11F, FontStyle.Bold);

        // anneau : 12 secteurs, animal s couvre [s*30, (s+1)*30)
        // (0\u00b0 \u00e0 gauche, sens antihoraire ; arc GDI = 180 - longitude)
        for (int s = 0; s < 12; s++)
        {
            float lon1 = s * 30f, lon2 = (s + 1) * 30f;
            using var pth = new System.Drawing.Drawing2D.GraphicsPath();
            pth.AddArc(cx - R, cy - R, 2 * R, 2 * R, 180f - lon2, 30f);
            pth.AddArc(cx - Ri, cy - Ri, 2 * Ri, 2 * Ri, 180f - lon1, -30f);
            pth.CloseFigure();
            using var br = new SolidBrush(coulElem[elemAnimal[s]]);
            g.FillPath(br, pth);
            g.DrawPath(Pens.Gray, pth);

            float lonM = lon1 + 15f;
            // medaillon de l'animal dans la couronne : PNG embarque,
            // avec repli sur l'emoji si la ressource est absente
            var pm = Pt(cx, cy, (R + Ri) / 2f + 6f, lonM);
            float t = (R - Ri) * 0.52f;
            var imA = Chinois.ImageAnimal(s);
            if (imA != null)
                g.DrawImage(imA, pm.X - t / 2f, pm.Y - t / 2f, t, t);
            else
            {
                using (var fAn = new Font("Segoe UI Emoji", Math.Max(9F, t * 0.72F),
                                          FontStyle.Regular, GraphicsUnit.Pixel))
                {
                    TibetainForm.DessineMedaillonSite(g, TibetainForm.GlyphesAnimaux[s],
                        fAn, null, pm.X, pm.Y, t,
                        Color.FromArgb(255, 253, 244), Color.Black, 1.5F);
                }
            }
            // medaillon de l'element fixe de l'animal, au bord interieur
            var imElem = Chinois.ImageElement(Calcul.ElementsTib[elemAnimal[s]]);
            var pe = Pt(cx, cy, Ri, lonM);           // sur le cercle interieur
            if (imElem != null)
            {
                int te = 20;
                g.DrawImage(imElem, pe.X - te / 2, pe.Y - te / 2, te, te);
                g.DrawRectangle(Pens.Gray, pe.X - te / 2, pe.Y - te / 2, te, te);
            }
        }

        // centre : theme et annee element + polarite + animal
        Calcul.TempsTibetain(c, out double losar, out int anTib);
        int anT = anTib - 4;
        int tronc = ((anT % 10) + 10) % 10;
        string annee = Textes.T(Calcul.ElementsTib[tronc / 2]) + " " +
            (tronc % 2 == 0 ? "Yang" : "Yin") + " — " +
            Textes.T(Calcul.AnimauxTib[((anT % 12) + 12) % 12]);
        // centre : nom en gras et remonte, annee element-polarite-animal ;
        // un seul medaillon d'element, seulement quand l'element de
        // l'annee est celui du signe animal (element "en nature")
        using (var fTitreC = new Font("Segoe UI", 12F, FontStyle.Bold))
        {
            var st = g.MeasureString(th.Nom, fTitreC);
            g.DrawString(th.Nom, fTitreC, Brushes.Black, cx - st.Width / 2, cy - 36);
        }
        var sa = g.MeasureString(annee, fCentre);
        g.DrawString(annee, fCentre, Brushes.Black, cx - sa.Width / 2, cy - 10);
        int animalAn = ((anT % 12) + 12) % 12;
        if (tronc / 2 == elemAnimal[animalAn])
        {
            var imN = Chinois.ImageElement(Calcul.ElementsTib[tronc / 2]);
            if (imN != null)
            {
                g.DrawImage(imN, cx - 16, cy + 16, 32, 32);
                g.DrawRectangle(Pens.Gray, cx - 16, cy + 16, 32, 32);
            }
        }

        fCentre.Dispose();
    }

    // ===== roue 2 : 28 xiu + 27 nakshatras + 9 corps sideraux =====
    void Roue2Paint(object sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;

        int W = roue2.ClientSize.Width, H = roue2.ClientSize.Height;
        float cx = W / 2f, cy = H / 2f;
        float R = Math.Min(W, H) / 2f - 12;
        if (R < 90)
        {
            g.DrawString(Textes.T("Fenêtre trop petite"), Font, Brushes.Gray, 10, 10);
            return;
        }
        float R1 = R * 0.74f;                    // limite xiu / nakshatras
        float Ri2 = R * 0.46f;                   // limite nakshatras / centre

        // longitudes siderales Lahiri (meme methode que Chinois.Demeure)
        SwissEph.SetSidMode(SwissEph.SE_SIDM_LAHIRI);
        double ayL = SwissEph.AyanamsaUt(c.Tjd);
        double Sid(double lon) => Calcul.Norme360(lon + c.Ayanamsa - ayL);

        var fXiu = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        var fPin = new Font("Segoe UI", 6.5F);
        var fNak = new Font("Segoe UI", 6F);
        var fCorps = new Font("Segoe UI Symbol", 11F, FontStyle.Bold);
        var fDeg = new Font("Segoe UI", 6.5F);
        var fCentre2 = new Font("Segoe UI", 8.5F);

        // ---- anneau exterieur : 28 xiu, couleur du palais ----
        // (Est/Bois vert, Nord/Eau bleu, Ouest/Metal gris, Sud/Feu rouge)
        Color[] coulPalais =
        {
            Color.FromArgb(80, 60, 140, 60),
            Color.FromArgb(80, 40, 80, 180),
            Color.FromArgb(80, 130, 130, 140),
            Color.FromArgb(80, 200, 60, 40),
        };
        double seuil = 0.0;
        for (int i = 0; i < 28; i++)
        {
            float lon1 = (float)(seuil * 360.0 / 365.0);
            float larg = (float)(Chinois.XiuDu[i] * 360.0 / 365.0);
            float lon2 = lon1 + larg;
            using var pth = new System.Drawing.Drawing2D.GraphicsPath();
            pth.AddArc(cx - R, cy - R, 2 * R, 2 * R, 180f - lon2, larg);
            pth.AddArc(cx - R1, cy - R1, 2 * R1, 2 * R1, 180f - lon1, -larg);
            pth.CloseFigure();
            using var br = new SolidBrush(coulPalais[i / 7]);
            g.FillPath(br, pth);
            g.DrawPath(Pens.Gray, pth);
            // caractere et pinyin de la demeure
            float lonM = lon1 + larg / 2f;
            var pc = Pt(cx, cy, (R + R1) / 2f + 8f, lonM);
            var szc = g.MeasureString(Chinois.XiuCar[i], fXiu);
            g.DrawString(Chinois.XiuCar[i], fXiu, Brushes.Black,
                         pc.X - szc.Width / 2, pc.Y - szc.Height / 2);
            var pp = Pt(cx, cy, R1 - 10f, lonM);
            var szp = g.MeasureString(Chinois.XiuPinyin[i], fPin);
            g.DrawString(Chinois.XiuPinyin[i], fPin, Brushes.DimGray,
                         pp.X - szp.Width / 2, pp.Y - szp.Height / 2);
            seuil += Chinois.XiuDu[i];
        }

        // ---- anneau interieur : 27 nakshatras (0\u00b0 Belier sideral),
        //      fond selon le seigneur Vimshottari (cycle de 9) ----
        Color[] coulSeig =
        {
            Color.FromArgb(80, 225, 220, 230),   // Ketu
            Color.FromArgb(80, 250, 220, 240),   // Venus
            Color.FromArgb(80, 255, 240, 200),   // Soleil
            Color.FromArgb(80, 225, 235, 255),   // Lune
            Color.FromArgb(80, 255, 215, 205),   // Mars
            Color.FromArgb(80, 228, 228, 228),   // Rahu
            Color.FromArgb(80, 215, 245, 215),   // Jupiter
            Color.FromArgb(80, 235, 230, 215),   // Saturne
            Color.FromArgb(80, 220, 250, 230),   // Mercure
        };
        var nak = NaksRoue2;        // noms abreges (texte radial)
        double larg27 = 360.0 / 27.0;
        for (int k = 0; k < 27; k++)
        {
            float lon1 = (float)(k * larg27), lon2 = (float)((k + 1) * larg27);
            using var pth = new System.Drawing.Drawing2D.GraphicsPath();
            pth.AddArc(cx - R1, cy - R1, 2 * R1, 2 * R1, 180f - lon2, (float)larg27);
            pth.AddArc(cx - Ri2, cy - Ri2, 2 * Ri2, 2 * Ri2, 180f - lon1, -(float)larg27);
            pth.CloseFigure();
            using var br = new SolidBrush(coulSeig[k % 9]);
            g.FillPath(br, pth);
            g.DrawPath(Pens.Gray, pth);
            float lonM = lon1 + (float)larg27 / 2f;
            var pm = Pt(cx, cy, (R1 + Ri2) / 2f, lonM);
            TexteRadial(g, nak[k], fNak, Brushes.Black, pm, lonM);
        }

        // ---- les 9 corps a leur longitude siderale ----
        var corps = new List<(string glyphe, double lon, string nom)>();
        for (int i = 0; i <= 6; i++)             // Soleil..Saturne
            corps.Add((Calcul.GlyphesPlanetes[i], Sid(c.Lon[i]),
                       Calcul.NomsPlanetes[i]));
        double rahu = -1;
        foreach (var ex in c.Extra)
            if (ex.Genre == 0 && ex.Nom.Contains("nord")) { rahu = Sid(ex.Lon); break; }
        if (rahu < 0)                            // noeuds desactives en prefs
        {
            var serr = new System.Text.StringBuilder(256);
            var xx = new double[6];
            int flag = SwissEph.SEFLG_SWIEPH | SwissEph.SEFLG_SPEED;
            int ret = SwissEph.CalcUt(c.Tjd, SwissEph.SE_MEAN_NODE, flag, xx, serr);
            if (ret < 0)
                ret = SwissEph.CalcUt(c.Tjd, SwissEph.SE_MEAN_NODE,
                                      SwissEph.SEFLG_MOSEPH | SwissEph.SEFLG_SPEED, xx, serr);
            if (ret >= 0)
                rahu = Sid(xx[0]);
        }
        if (rahu >= 0)
        {
            corps.Add(("\u260a", rahu, "Rahu"));
            corps.Add(("\u260b", rahu + 180.0, "Ketu"));
        }
        // decalage radial des corps trop proches (paliers de 16 px)
        var ordre = corps.OrderBy(b => b.lon).ToList();
        var offset = new float[ordre.Count];
        for (int k = 1; k < ordre.Count; k++)
            if (Calcul.Norme360(ordre[k].lon - ordre[k - 1].lon) < 9.0)
                offset[k] = Math.Min(offset[k - 1] + 16f, Ri2 - 42f);
        corpsRoue2.Clear();
        for (int k = 0; k < ordre.Count; k++)
        {
            var (glyphe, lon, nom) = ordre[k];
            var p = Pt(cx, cy, Ri2 - 16f - offset[k], lon);
            corpsRoue2.Add((p, nom));   // pour le clic droit
            var sz = g.MeasureString(glyphe, fCorps);
            var rct = new RectangleF(p.X - 3, p.Y - 3, sz.Width + 4, sz.Height + 1);
            using (var p2 = new SolidBrush(Color.FromArgb(210, 255, 255, 255)))
                g.FillEllipse(p2, rct);
            g.DrawEllipse(Pens.Gray, rct);
            g.DrawString(glyphe, fCorps, Brushes.Black, p.X - 2, p.Y - 3);
            string dm = Calcul.DegresMinPublic(lon);
            var sd = g.MeasureString(dm, fDeg);
            g.DrawString(dm, fDeg, Brushes.DimGray, p.X - sd.Width / 2, p.Y + 14);
        }

        // centre : theme et repere
        var sc = g.MeasureString(th.Nom, fCentre2);
        g.DrawString(th.Nom, fCentre2, Brushes.DimGray, cx - sc.Width / 2, cy - 12);
        string rep = "constellations (Lahiri)";
        var sr = g.MeasureString(rep, fCentre2);
        g.DrawString(rep, fCentre2, Brushes.DimGray, cx - sr.Width / 2, cy + 6);

        fXiu.Dispose(); fPin.Dispose(); fNak.Dispose();
        fCorps.Dispose(); fDeg.Dispose(); fCentre2.Dispose();
    }

    // texte place le long du rayon (noms des nakshatras) : lisible des
    // deux cotes de la roue (retourne de 180 deg sur la moitie gauche)
    static void TexteRadial(Graphics g, string s, Font f, Brush b, PointF p, double lon)
    {
        var st = g.Save();
        g.TranslateTransform(p.X, p.Y);
        double rot = (lon > 90.0 && lon < 270.0) ? 180.0 - lon : -lon;
        g.RotateTransform((float)rot);
        var sz = g.MeasureString(s, f);
        g.DrawString(s, f, b, -sz.Width / 2, -sz.Height / 2);
        g.Restore(st);
    }

    // ---- roue 2 : donnees et positions memorisees pour le clic droit ----
    // positions des 9 corps remplies a chaque dessin de Roue2Paint
    readonly List<(PointF p, string nom)> corpsRoue2 = new();

    // noms abreges des nakshatras (partages dessin / clic droit)
    static readonly string[] NaksRoue2 =
    {
        "Ashvini", "Bharani", "Krittika", "Rohini", "Mrigashira", "Ardra",
        "Punarvasu", "Pushya", "Ashlesha", "Magha", "P.Phalguni",
        "U.Phalguni", "Hasta", "Chitra", "Swati", "Vishakha", "Anuradha",
        "Jyeshtha", "Mula", "P.Ashadha", "U.Ashadha", "Shravana",
        "Dhanishtha", "Shatabhisha", "P.Bhadra", "U.Bhadra", "Revati"
    };

    // seigneurs Vimshottari (cycle de 9 a partir d'Ashvini)
    static readonly string[] SeigneursNakRoue2 =
        { "Ketu", "Vénus", "Soleil", "Lune", "Mars", "Rahu", "Jupiter",
          "Saturne", "Mercure" };

    // images traditionnelles des 28 xiu (meme ordre que Chinois.XiuCar)
    static readonly string[] XiuImageRoue2 =
    {
        "la Corne", "le Cou", "la Racine", "la Chambre", "le Cœur",
        "la Queue", "le Panier", "la Cuillère", "le Bœuf", "la Fille",
        "le Vide", "le Toit", "la Maison", "le Mur", "les Jambes",
        "le Lien", "l'Estomac", "la Tête", "le Filet", "le Bec",
        "les Trois Étoiles", "le Puits", "le Fantôme", "le Saule",
        "l'Étoile", "l'Arc", "l'Aile", "l'Attelage"
    };

    // tres courtes definitions des 27 nakshatras (image + ton)
    static readonly string[] DefNaksRoue2 =
    {
        "les juments célestes : guérison, départs",
        "la vulve de Yama : portage, rigueur",
        "les Pléiades : le feu qui tranche",
        "la biche rouge : fertilité, charme",
        "la tête de cerf : la quête",
        "la larme : tempête purificatrice",
        "le refuge : renouveau, retour",
        "la nourrice : protection, abondance",
        "le serpent : enlacement, intuition",
        "le trône des ancêtres : lignée",
        "le hamac : plaisir, union",
        "le lit nuptial : soutien, générosité",
        "la main : habileté, soin",
        "le joyau : éclat, création",
        "le vent : indépendance, souplesse",
        "la fourche : but obstiné",
        "la réussite : amitié, groupe",
        "l'aîné : autorité, protection",
        "la racine : enquête, déracinement",
        "l'éventail : déclaration, victoire",
        "l'éléphant : stabilité, leadership",
        "l'oreille : écoute, savoir",
        "le tambour : rythme, richesse",
        "le cercle des guérisseurs : mystère",
        "le poirier : ferveur, ascèse",
        "le serpent des profondeurs : sagesse",
        "la bergère : accompagnement, achèvement"
    };

    // tres courtes definitions des 9 corps
    static readonly Dictionary<string, string> DefCorpsRoue2 =
        new()
        {
            ["Soleil"] = "vitalité, cœur, souverain",
            ["Lune"] = "sensibilité, esprit, réceptivité",
            ["Mercure"] = "intelligence, parole, échange",
            ["Vénus"] = "beauté, harmonie, art",
            ["Mars"] = "audace, action, courage",
            ["Jupiter"] = "expansion, sagesse, fortune",
            ["Saturne"] = "structure, patience, limite",
            ["Rahu"] = "nœud nord : soif, élan",
            ["Ketu"] = "nœud sud : libération, mystique"
        };

    // clic droit sur la roue 2 : demeure xiu, nakshatra ou corps sidéral
    // survolé — nom et tres courte definition
    void Roue2Clic(object sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Right) return;
        int W = roue2.ClientSize.Width, H = roue2.ClientSize.Height;
        float cx = W / 2f, cy = H / 2f;
        float R = Math.Min(W, H) / 2f - 12;
        if (R < 90) return;
        float R1 = R * 0.74f, Ri2 = R * 0.46f;
        float dx = e.X - cx, dy = e.Y - cy;
        float rr = (float)Math.Sqrt(dx * dx + dy * dy);
        double lon = Math.Atan2(dy, -dx) * 180.0 / Math.PI;
        if (lon < 0) lon += 360.0;
        string txt = null;
        if (rr > R1 && rr <= R)
        {
            // 28 xiu, largeurs proportionnelles (Chinois.XiuDu, total 365)
            string[] palais =
            {
                Textes.T("palais de l'Est (Dragon azur)"),
                Textes.T("palais du Nord (Tortue noire)"),
                Textes.T("palais de l'Ouest (Tigre blanc)"),
                Textes.T("palais du Sud (Oiseau vermillon)")
            };
            double seuil2 = 0.0;
            for (int i = 0; i < Chinois.XiuCar.Length; i++)
            {
                double d2 = seuil2 + Chinois.XiuDu[i] * 360.0 / 365.0;
                if (lon >= seuil2 && lon < d2)
                {
                    txt = Chinois.XiuCar[i] + " (" + Chinois.XiuPinyin[i]
                        + ") — " + Textes.T(XiuImageRoue2[i]) + ", " + palais[i / 7];
                    break;
                }
                seuil2 = d2;
            }
        }
        else if (rr > Ri2 && rr <= R1)
        {
            // 27 nakshatras, 13 deg 20 min chacun
            int k = (int)(lon / (360.0 / 27.0));
            if (k > 26) k = 26;
            txt = NaksRoue2[k] + Textes.T(" — seigneur ")
                + Textes.T(SeigneursNakRoue2[k % 9]) + " : " + Textes.T(DefNaksRoue2[k]);
        }
        else
        {
            // corps sideraux : le plus proche a moins de 14 px
            foreach (var (p, nom) in corpsRoue2)
            {
                float ddx = e.X - p.X, ddy = e.Y - p.Y;
                if (ddx * ddx + ddy * ddy < 14f * 14f
                    && DefCorpsRoue2.TryGetValue(nom, out var def))
                {
                    txt = Textes.T(nom) + " — " + Textes.T(def);
                    break;
                }
            }
        }
        if (txt == null) return;
        var menu = new ContextMenuStrip();
        var item = menu.Items.Add(txt) as ToolStripMenuItem;
        item.Enabled = false;
        menu.Show(roue2, e.Location);
    }

    // element fixe de chaque animal, dans l'ordre de Calcul.AnimauxTib
    // (indices des couleurs : 0 Bois, 1 Feu, 2 Terre, 3 Metal, 4 Eau)
    static readonly int[] ElemAnimal = { 4, 2, 0, 0, 2, 1, 1, 2, 3, 3, 2, 4 };

    // tres courtes definitions pour le clic droit de la roue 1
    static readonly string[] DefAnimauxRoue =
    {
        "ruse et abondance, elle ouvre le cycle",
        "patience et travail opiniâtre",
        "courage, autorité, impétuosité",
        "diplomatie et chance paisible",
        "puissance et élan magique",
        "sagesse secrète et intuition",
        "ardeur, indépendance, voyages",
        "douceur, art et création",
        "adresse, curiosité, malice",
        "précision, franchise, parure",
        "fidélité, justice, protection",
        "générosité et contentement"
    };

    static readonly string[] DefElementsRoue =
    {
        "croissance, printemps, élan vers le haut",
        "rayonnement, été, éclat",
        "stabilité, patience, centre",
        "fermeté, justesse, automne",
        "profondeur, hiver, adaptation"
    };

    // clic droit sur la roue 1 : le glyphe survole (pastille d'animal
    // dans la couronne, ou medaillon d'element sur le cercle interieur)
    // propose son nom et une tres courte definition
    void Roue1Clic(object sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Right) return;
        int W = roue1.ClientSize.Width, H = roue1.ClientSize.Height;
        float cx = W / 2f, cy = H / 2f;
        float R = Math.Min(W, H) / 2f - 12;
        if (R < 90) return;
        float Ri = R * 0.68f;
        float dx = e.X - cx, dy = e.Y - cy;
        float rr = (float)Math.Sqrt(dx * dx + dy * dy);
        // longitude antihoraire depuis 0 deg a gauche (cf. Pt)
        double lon = Math.Atan2(dy, -dx) * 180.0 / Math.PI;
        if (lon < 0) lon += 360.0;
        int s = (int)(lon / 30.0);
        if (s < 0 || s > 11) return;
        string txt = null;
        float rAn = (R + Ri) / 2f + 6f, tAn = (R - Ri) * 0.52f;
        if (Math.Abs(rr - rAn) < tAn / 2f)
            txt = Textes.T(Calcul.AnimauxTib[s]) + " (" + Textes.T(Calcul.ElementsTib[ElemAnimal[s]])
                + ") — " + Textes.T(DefAnimauxRoue[s]);
        else if (Math.Abs(rr - Ri) < 14f)
            txt = Textes.T(Calcul.ElementsTib[ElemAnimal[s]]) + " — "
                + Textes.T(DefElementsRoue[ElemAnimal[s]]);
        if (txt == null) return;
        var menu = new ContextMenuStrip();
        var item = menu.Items.Add(txt) as ToolStripMenuItem;
        item.Enabled = false;
        menu.Show(roue1, e.Location);
    }

    // meme convention que la roue harmonique : 0\u00b0 Belier a gauche,
    // zodiaque en sens antihoraire
    static PointF Pt(float cx, float cy, float r, double lon)
    {
        double a = (180.0 + lon) * Math.PI / 180.0;
        return new PointF((float)(cx + r * Math.Cos(a)), (float)(cy - r * Math.Sin(a)));
    }
}
