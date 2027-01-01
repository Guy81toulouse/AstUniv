using System;
using System.Collections.Generic;

namespace AstUniv;

// Demeures lunaires hindoues (nakshatras) : les 27 mansions de 13 deg 20
// a partir du 0 degree Belier sideral Lahiri — le meme decoupage que les
// gyoukar du theme tibetain (Calcul.GyoukarTib/Skt), avec les attributions
// du jyotish : divinite presidante, symbole, seigneur planetaire (ordre
// Vimshottari repetee 3 fois) et periodes Vimshottari dasha (cycle de
// 120 ans debitant par le seigneur de la demeure de la Lune natale).
// Sources : hindutone.com, vedicpupil.in, steer.coach, tempora.ltd,
// paramarsh.app, swamihoroscope.com.
public static class Nakshatras
{
    // largeur d'une demeure (13 deg 20) et d'un pada (3 deg 20)
    const double Demeure = 40.0 / 3.0;
    const double PadaDeg = Demeure / 4.0;

    // seigneurs Vimshottari dans l'ordre, et durees des mahadashas (ans)
    static readonly string[] Seigneurs =
        { "Ketu", "V\u00e9nus", "Soleil", "Lune", "Mars", "Rahu", "Jupiter", "Saturne", "Mercure" };
    static readonly double[] Durees = { 7, 20, 6, 10, 7, 18, 16, 19, 17 };

    // divinite presidante de chaque demeure
    static readonly string[] Devas =
    {
        "les Ashvins, jumeaux m\u00e9decins c\u00e9lestes",
        "Yama, dieu de la mort",
        "Agni, dieu du feu",
        "Brahma, le Cr\u00e9ateur",
        "Soma (la Lune), dieu du nectar",
        "Rudra, dieu de l'orage",
        "Aditi, m\u00e8re des dieux",
        "Brihaspati, pr\u00e9cepteur des dieux",
        "les Nagas, serpents sacr\u00e9s",
        "les Pitris, anc\u00eatres",
        "Bhaga, dieu du bonheur partag\u00e9",
        "Aryaman, dieu des pactes et de l'amiti\u00e9",
        "Savitar, pouvoir d'action du Soleil",
        "Vishvakarma, architecte c\u00e9leste",
        "Vayu, dieu du vent",
        "Indra et Agni, couple de souverainet\u00e9",
        "Mitra, dieu de l'amiti\u00e9 fid\u00e8le",
        "Indra, roi des dieux",
        "Nirriti, d\u00e9esse de la dissolution",
        "Apas, les eaux primordiales",
        "les Vishvadevas, dieux universels",
        "Vishnu, le Tout-P\u00e9n\u00e9trant",
        "les Vasus, tr\u00e9soriers des dieux",
        "Varuna, dieu des eaux cosmiques",
        "Aja Ekapada, la Ch\u00e8vre \u00e0 un pied",
        "Ahir Budhnya, serpent des profondeurs",
        "Pushan, protecteur des voyageurs"
    };

    // symbole traditionnel de chaque demeure (les textes varient un peu)
    static readonly string[] Symboles =
    {
        "t\u00eate de cheval",
        "yoni",
        "couteau ou lame",
        "char (ou chariot)",
        "t\u00eate de gazelle",
        "larme (ou t\u00eate humaine)",
        "maison (ou carquois de fl\u00e8ches)",
        "pis de vache (ou fleur)",
        "cercle de serpents enlac\u00e9s",
        "tr\u00f4ne (ou salle de c\u00e9r\u00e9monie)",
        "hamac (ou chemin\u00e9e)",
        "lit de mariage (ou deux jambes)",
        "main ouverte",
        "joyau brillant (ou perle)",
        "pousse d'herbe balanc\u00e9e par le vent",
        "arc triomphal (ou feuille de portique)",
        "lotus (ou couronne)",
        "talisman (ou oreille, parapluie)",
        "racines tenues ensemble",
        "\u00e9ventail (ou ivre de puissance)",
        "d\u00e9fense d'\u00e9l\u00e9phant (ou petit lit)",
        "trois empreintes de pas (ou oreille)",
        "tambour (ou fl\u00fbte de bambou)",
        "cercle vide (ou mille fleurs)",
        "\u00e9p\u00e9e (ou deux faces d'un encadrement)",
        "jumeaux arri\u00e8res (ou serpent des profondeurs)",
        "poisson (ou tambour de battage)"
    };

    // longitude siderale Lahiri d'un point du theme, quel que soit le
    // zodiaque des preferences (tropical : on ajoute l'ayanamsa Lahiri ;
    // Fagan-Bradley : on repasse par le tropical pour soustraire Lahiri)
    static double SidLahiriDe(Carte c, double lon)
    {
        SwissEph.SetSidMode(SwissEph.SE_SIDM_LAHIRI);
        double ay = SwissEph.AyanamsaUt(c.Tjd);
        return Calcul.Norme360(lon + c.Ayanamsa - ay);
    }

    // numero de demeure (0..26) et degres parcourus dans la demeure
    static (int nak, double dans) Position(double sidLon)
    {
        int nak = (int)(sidLon / Demeure) % 27;
        return (nak, sidLon - nak * Demeure);
    }

    // conversion Tjd -> date et heure civiles
    static (int an, int mois, int jour, int hh, int mm) DateDe(double tjd)
    {
        double z = Math.Floor(tjd + 0.5), f = tjd + 0.5 - z;
        double a = z;
        if (z >= 2299161) { double al = Math.Floor((z - 1867216.25) / 36524.25); a = z + 1 + al - Math.Floor(al / 4); }
        double b = a + 1524, cc = Math.Floor((b - 122.1) / 365.25), dd = Math.Floor(365.25 * cc), ee = Math.Floor((b - dd) / 30.6001);
        double jour = b - dd - Math.Floor(30.6001 * ee) + f;
        int j = (int)jour; double h = (jour - j) * 24.0;
        int mois = ee < 14 ? (int)ee - 1 : (int)ee - 13;
        int an = mois > 2 ? (int)cc - 4716 : (int)cc - 4715;
        int hh = (int)h, mm = (int)((h - hh) * 60);
        return (an, mois, j, hh, mm);
    }

    static string Frac(double v)
    {
        int d = (int)v, m = (int)Math.Round((v - d) * 60);
        if (m == 60) { d++; m = 0; }
        return d + "\u00b0" + m.ToString("00") + "'";
    }

    // Interpretations des 27 demeures retirees de la version open source ;
    // remplacement traditionnel (T) a preparer. Les faits et calculs restent.
    const string AvisInterpretation = "Interprétation non incluse dans la version open source (remplacement traditionnel ou texte personnel en préparation).";

    // detail complet d'une demeure (position, pada, seigneur Vimshottari,
    // divinite, symbole, interpretation) pour la fenetre du theme vedique
    public static List<string> DemeureDetail(int nak, double dans)
    {
        var l = new List<string>();
        int pada = (int)(dans / PadaDeg) + 1;
        int navamsa = (nak * 4 + pada - 1) % 12;
        l.Add("  " + Calcul.GyoukarSkt[nak] + ", demeure n\u00b0" + (nak + 1)
            + " sur 27, \u00e0 " + Frac(dans) + " \u00e0 l'int\u00e9rieur (demeure de 13\u00b020')");
        l.Add("  pada " + pada + " sur 4 (3\u00b020' chacun) \u2014 signe du navamsa (D9) : "
            + Calcul.NomsSignes[navamsa]);
        l.Add("  seigneur plan\u00e9taire (Vimshottari) : " + Seigneurs[nak % 9]);
        l.Add("  divinit\u00e9 : " + Devas[nak]);
        l.Add("  symbole : " + Symboles[nak]);
        l.Add("");
        l.Add("INTERPR\u00c9TATION DE LA DEMEURE :");
        l.Add("");
        l.Add("  " + AvisInterpretation);
        return l;
    }

    // table des 27 demeures (seigneur Vimshottari, divinite presidante,
    // symbole) ; celles occupees par un corps sont marquees d'une etoile
    // — partagee par la fiche tibetaine et la fenetre du theme vedique
    public static List<string> Table27(bool[] occupees)
    {
        var lignes = new List<string>();
        lignes.Add("LES 27 DEMEURES (celles du th\u00e8me sont marqu\u00e9es d'une \u00e9toile) :");
        lignes.Add("");
        for (int i = 0; i < 27; i++)
        {
            double deb = i * Demeure;
            int sg = (int)(deb / 30);
            lignes.Add((occupees[i] ? "  *" : "   ")
                + (i + 1).ToString("00") + "  " + Calcul.GyoukarSkt[i].PadRight(20)
                + Frac(deb % 30) + " " + Calcul.NomsSignes[sg]
                + "   " + Seigneurs[i % 9].PadRight(9) + Devas[i]);
            lignes.Add("       gyoukar : " + Calcul.GyoukarTib[i] + " — symbole : " + Symboles[i]);
        }
        lignes.Add("");
        lignes.Add("La 28e demeure Abhijit (au milieu d'Uttara Ashadha et Shravana)");
        lignes.Add("n'est plus utilis\u00e9e pour les natifs ; la Lune parcourt une");
        lignes.Add("demeure en environ un jour (p\u00e9riode 27,3 jours).");
        return lignes;
    }

    // fiche complete affichee dans une fenetre copiable/imprimable
    public static List<string> Fiche(Carte c)
    {
        var lignes = new List<string>();
        // demeures occupees par les corps (pour marquer la table)
        var occupees = new bool[27];
        var pos = new List<(string nom, string glyphe, int nak, double dans)>();
        for (int i = 0; i <= 9; i++)
        {
            var p = Position(SidLahiriDe(c, c.Lon[i]));
            occupees[p.nak] = true;
            pos.Add((Calcul.NomsPlanetes[i], Calcul.GlyphesPlanetes[i], p.nak, p.dans));
        }
        foreach (var ex in c.Extra)
            if (ex.Genre == 0 && ex.Nom.Contains("nord"))
            {
                var p = Position(SidLahiriDe(c, ex.Lon));
                occupees[p.nak] = true;
                pos.Add(("Noeud nord (Rahu)", "\u260a", p.nak, p.dans));
            }

        lignes.Add("DEMEURES LUNAIRES (NAKSHATRAS) — zodiaque sid\u00e9ral Lahiri");
        lignes.Add("");
        lignes.Add("Demeure occup\u00e9e par chaque plan\u00e8te :");
        lignes.Add("");
        foreach (var b in pos)
        {
            int pada = (int)(b.dans / PadaDeg) + 1;
            lignes.Add("  " + b.glyphe + " " + b.nom.PadRight(22)
                + Calcul.GyoukarSkt[b.nak] + ", pada " + pada
                + "   (gyoukar tib\u00e9tain : " + Calcul.GyoukarTib[b.nak] + ")");
        }
        lignes.Add("");

        // detail de la demeure de la Lune
        var (nakL, dansL) = Position(SidLahiriDe(c, c.Lon[1]));
        int padaL = (int)(dansL / PadaDeg) + 1;
        int navamsa = (nakL * 4 + padaL - 1) % 12;
        int seignL = nakL % 9;
        lignes.Add("LA LUNE : " + Calcul.GyoukarSkt[nakL].ToUpperInvariant());
        lignes.Add("  demeure n\u00b0" + (nakL + 1) + " sur 27, \u00e0 " + Frac(dansL)
            + " \u00e0 l'int\u00e9rieur (demeure de 13\u00b020')");
        lignes.Add("  gyoukar tib\u00e9tain : " + Calcul.GyoukarTib[nakL]);
        lignes.Add("  pada " + padaL + " sur 4 (3\u00b020' chacun) — signe du navamsa (D9) : "
            + Calcul.NomsSignes[navamsa]);
        lignes.Add("  seigneur plan\u00e9taire (Vimshottari) : " + Seigneurs[seignL]);
        lignes.Add("  divinit\u00e9 : " + Devas[nakL]);
        lignes.Add("  symbole : " + Symboles[nakL]);
        lignes.Add("");
        lignes.Add("INTERPR\u00c9TATION DE LA DEMEURE DE LA LUNE :");
        lignes.Add("");
        lignes.Add("  " + AvisInterpretation);
        lignes.Add("");

        // periodes Vimshottari : la premiere mahadasha est celle du
        // seigneur de la demeure de la Lune ; elle avait deja cours a la
        // naissance (la Lune etait a "dansL" dans la demeure)
        var (an, mois, j, hh, mm) = DateDe(c.Tjd);
        lignes.Add("P\u00c9RIODES VIMSHOTTARI DASHA (cycle de 120 ans, naissance le "
            + j.ToString("00") + "/" + mois.ToString("00") + "/" + an + " \u00e0 "
            + hh.ToString("00") + "h" + mm.ToString("00") + ") :");
        lignes.Add("");
        double t0 = c.Tjd - (dansL / Demeure) * Durees[seignL] * 365.25;
        double t = t0;
        for (int k = 0; k < 9; k++)
        {
            int idx = (seignL + k) % 9;
            double fin = t + Durees[idx] * 365.25;
            var d1 = DateDe(t); var d2 = DateDe(fin);
            string cours = (c.Tjd >= t && c.Tjd < fin) ? "  <— en cours \u00e0 la naissance" : "";
            lignes.Add("  " + Seigneurs[idx].PadRight(9)
                + d1.jour.ToString("00") + "/" + d1.mois.ToString("00") + "/" + d1.an
                + "  \u00e0  " + d2.jour.ToString("00") + "/" + d2.mois.ToString("00") + "/" + d2.an
                + "   (" + Durees[idx].ToString("0") + " ans)" + cours);
            t = fin;
        }
        lignes.Add("");

        lignes.AddRange(Table27(occupees));
        return lignes;
    }

    // Vue compacte pour le popup des fenêtres sidérales : chaque point
    // du thème est situé dans sa demeure, avec son pada et sa position.
    public static List<string> FichePoints(Carte c)
    {
        var lignes = new List<string>
        {
            "NAKCHATRAS — DEMEURES LUNAIRES (référentiel sidéral Lahiri)",
            ""
        };

        void Ajoute(string nom, string glyphe, double lon)
        {
            var p = Position(SidLahiriDe(c, lon));
            int pada = (int)(p.dans / PadaDeg) + 1;
            lignes.Add("  " + (glyphe + " " + nom).PadRight(26)
                + (p.nak + 1).ToString("00") + " "
                + Calcul.GyoukarSkt[p.nak].PadRight(20)
                + "pada " + pada + "  à " + Frac(p.dans));
        }

        for (int i = 0; i <= 9; i++)
            Ajoute(Calcul.NomsPlanetes[i], Calcul.GlyphesPlanetes[i], c.Lon[i]);
        Ajoute("Ascendant", "AC", c.Asc);
        Ajoute("Milieu du ciel", "MC", c.Mc);
        foreach (var ex in c.Extra)
            if (ex.Genre != 4)                 // exclure les positions actuelles
                Ajoute(ex.Nom, ex.Glyphe, ex.Lon);

        lignes.Add("");
        lignes.Add("Demeure de 13°20' ; pada de 3°20'. Position indiquée dans la demeure.");
        return lignes;
    }
}
