namespace AstUniv;

// Theme chinois (Ba Zi) : les 4 piliers du destin (annee, mois, jour,
// heure) dans le cycle sexagesimal classique chinois uniquement
// (annee solaire ancree a Lichun, mois jieqi, jour par numero julien,
// heure par branches de 2 h). La methode jungtsi tibetaine, distincte,
// est affichee dans la fenetre Theme tibetain. Les textes intègres
// ci-dessous sont remplaces article par article par vos fichiers
// Textes\Chinois (Animaux.txt, Elements.txt, Hexagrammes.txt, format
// [Nom] puis texte libre, meme modele que les autres textes).
public static class Chinois
{
    static Dictionary<string, string> dicoAnimaux = new();
    static Dictionary<string, string> dicoElements = new();
    static Dictionary<string, string> dicoHex = new();
    static Dictionary<string, string> dicoXiu = new();
    static bool lu;

    static string Dossier => Path.Combine(AppContext.BaseDirectory, "Textes", "Chinois");

    // lecture unique des fichiers personnels ; cle = nom entre crochets
    static void LitFichiers()
    {
        if (lu) return;
        lu = true;
        // Remplir les dictionnaires existants : Texte(...) reçoit leur
        // référence avant l'appel à LitFichiers. Les réassigner ici ferait
        // perdre les textes personnels lors du tout premier appel.
        foreach (var pair in Lit(Path.Combine(Dossier, "Animaux.txt")))
            dicoAnimaux[pair.Key] = pair.Value;
        foreach (var pair in Lit(Path.Combine(Dossier, "Elements.txt")))
            dicoElements[pair.Key] = pair.Value;
        foreach (var pair in Lit(Path.Combine(Dossier, "Hexagrammes.txt")))
            dicoHex[pair.Key] = pair.Value;
        foreach (var pair in Lit(Path.Combine(Dossier, "Xiu.txt")))
            dicoXiu[pair.Key] = pair.Value;
    }

    static Dictionary<string, string> Lit(string chemin)
    {
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            if (!File.Exists(chemin)) return d;
            string cle = "";
            var bloc = new List<string>();
            foreach (var l0 in File.ReadAllLines(chemin))
            {
                string l = l0.TrimEnd();
                if (l.StartsWith("[") && l.EndsWith("]"))
                {
                    if (cle != "" && bloc.Count > 0) d[cle] = string.Join("\r\n", bloc);
                    cle = l[1..^1].Trim();
                    bloc.Clear();
                }
                else if (cle != "" && (bloc.Count > 0 || l.Trim() != "")) bloc.Add(l);
            }
            if (cle != "" && bloc.Count > 0) d[cle] = string.Join("\r\n", bloc);
        }
        catch { }
        return d;
    }

    static string Texte(Dictionary<string, string> d, string nom, string defaut)
    {
        LitFichiers();
        return d.TryGetValue(nom, out var t) && t.Trim() != "" ? t : defaut;
    }

    public static string TexteAnimal(string nom) => Texte(dicoAnimaux, nom, TextesAnimaux[nom]);
    public static string TexteElement(string nom) => Texte(dicoElements, nom, AvisInterpretation);

    // medaillon graphique d'un agent ("Bois", "Feu", "Terre", "Métal",
    // "Eau") : figure traditionnelle des cinq jungwa, image PNG embarquée
    // dans l'exe (dossier ImagesElements). Renvoie null si le nom est
    // inconnu ou la ressource absente. Le flux est copié dans un
    // MemoryStream non fermé : GDI+ exige qu'il reste ouvert pendant
    // toute la vie de l'image.
    public static Image ImageElement(string elem)
    {
        string nom = elem == "Métal" ? "Metal" : elem;   // fichiers sans accent
        return LitImage("ImagesElements.element_" + nom + ".png");
    }

    // medaillon graphique d'un parkha (nom du code : "Li", "Khon", "Dva",
    // "Khen", "Kham", "Gin", "Zin", "Zon", table Calcul.Parkhas). Images
    // embarquées dans l'exe (dossier ImagesParkhas) ; orthographe du code
    // mappée sur celle des fichiers (Dva → Da, sans tréma).
    static readonly Dictionary<string, string> FichiersParkha = new()
    {
        ["Dva"] = "Da",
    };

    public static Image ImageParkha(string parkha)
    {
        string nom = FichiersParkha.TryGetValue(parkha, out var f) ? f : parkha;
        return LitImage("ImagesParkhas.parkha_" + nom + ".png");
    }

    // medaillon graphique d'un mewa (numero 1 a 9, comme la table
    // Calcul.Mewa et les textes de MewasTexte). Images embarquées dans
    // l'exe (dossier ImagesMewas) ; renvoie null hors de 1..9.
    public static Image ImageMewa(int mewa)
    {
        if (mewa < 1 || mewa > 9) return null;
        return LitImage("ImagesMewas.mewa_" + mewa + ".png");
    }

    static readonly string[] FichiersAnimaux =
    {
        "souris", "boeuf", "tigre", "lievre", "dragon", "serpent",
        "cheval", "mouton", "singe", "oiseau", "chien", "cochon"
    };

    public static Image ImageAnimal(int animal)
    {
        if (animal < 0 || animal >= FichiersAnimaux.Length) return null;
        return LitImage("ImagesAnimaux.animal_" + FichiersAnimaux[animal] + ".png");
    }

    // cache unique des medaillons : le même Image resservi à tous les
    // rafraichissements (le MemoryStream reste ouvert, exigence GDI+)
    static readonly Dictionary<string, Image> cacheImages = new();

    // lecture d'une ressource PNG embarquée (avec cache)
    static Image LitImage(string ressource)
    {
        if (cacheImages.TryGetValue(ressource, out var deja)) return deja;
        try
        {
            using var s = typeof(Chinois).Assembly
                .GetManifestResourceStream("AstUniv." + ressource);
            if (s == null) return null;
            var ms = new MemoryStream();
            s.CopyTo(ms);
            ms.Position = 0;
            var img = Image.FromStream(ms);
            cacheImages[ressource] = img;
            return img;
        }
        catch { return null; }
    }

    // ---- textes intègres ----

    // Textes des 12 animaux : RETIRÉS de la version open source (traductions
    // de pages anglophones protégées, sans autorisation écrite ; originaux
    // conservés hors projet, backup-animaux-20261230). Seule la rédaction est
    // concernée, pas les faits traditionnels (animaux, éléments, compatibilités).
    const string AvisAnimaux =
        "Interprétation non incluse dans la version open source " +
        "(autorisation de l'ayant droit en attente).";

    const string AvisInterpretation =
        "Interprétation non incluse dans la version open source " +
        "(remplacement traditionnel ou texte personnel en préparation).";

    static readonly Dictionary<string, string> TextesAnimaux = new()
    // Personnalisation conservée : Textes\Chinois\Animaux.txt, cle [nom de l'animal].
    {
        ["Souris"] = AvisAnimaux,
        ["Boeuf"] = AvisAnimaux,
        ["Tigre"] = AvisAnimaux,
        ["Lièvre"] = AvisAnimaux,
        ["Dragon"] = AvisAnimaux,
        ["Serpent"] = AvisAnimaux,
        ["Cheval"] = AvisAnimaux,
        ["Mouton"] = AvisAnimaux,
        ["Singe"] = AvisAnimaux,
        ["Oiseau"] = AvisAnimaux,
        ["Chien"] = AvisAnimaux,
        ["Cochon"] = AvisAnimaux
    };

    // Interpretations des cinq elements retirees ; avis neutre par defaut.

    // ---- demeures lunaires chinoises (28 xiu) ----
    // ordre pinyin + caractere + largeur traditionnelle en du chinois
    // (cercle de 365 du, table classique, somme = 365). L'ordre suit
    // l'ecliptique a partir de 角 Jiao (l'etoile Soupiere, Spica),
    // placee a 180 degres sideraux Lahiri par la definition meme de
    // cet ayanamsa — meme referentiel que le gyoukar tibetain.
    public static readonly string[] XiuPinyin =
    {
        "Jiao", "Kang", "Di", "Fang", "Xin", "Wei", "Ji",
        "Dou", "Niu", "Nu", "Xu", "Wei", "Shi", "Bi",
        "Kui", "Lou", "Wei", "Mao", "Bi", "Zi", "Shen",
        "Jing", "Gui", "Liu", "Xing", "Zhang", "Yi", "Zhen"
    };
    public static readonly string[] XiuCar =
    {
        "角", "亢", "氐", "房", "心", "尾", "箕",
        "斗", "牛", "女", "虚", "危", "室", "壁",
        "奎", "娄", "胃", "昴", "毕", "觜", "参",
        "井", "鬼", "柳", "星", "张", "翼", "轸"
    };
    public static readonly int[] XiuDu =
    {
        12, 9, 15, 5, 5, 18, 11,
        26, 8, 12, 10, 17, 16, 9,
        16, 12, 14, 11, 16, 2, 9,
        33, 4, 15, 7, 18, 18, 17
    };

    // Interprétations des 28 demeures retirées de la version open source.
    // Le fichier personnel Textes\Chinois\Xiu.txt reste prioritaire, cle =
    // [caractere] ou [pinyin] ; a defaut, AvisInterpretation est affiche.
    // Corpus des 28 xiu retire ; les tables factuelles sont conservees.

    // palais (4 symboles) : 7 demeures chacun, dans l'ordre de l'ecliptique
    public static readonly string[] PalaisNoms =
        { "Dragon azur", "Tortue noire", "Tigre blanc", "Oiseau vermillon" };
    public static readonly string[] PalaisElem = { "Bois", "Eau", "M\u00e9tal", "Feu" };
    public static readonly string[] PalaisOrien = { "Est", "Nord", "Ouest", "Sud" };

    // demeure lunaire (0..27) de la naissance : longitude siderale Lahiri
    // de la Lune, rapportee a l'ancre 180 degres (Spica) ; largeurs du
    // (cercle de 365) ramenees aux degres (360)
    public static int Demeure(Carte c)
    {
        if (c == null || !c.Ok) return -1;
        SwissEph.SetSidMode(SwissEph.SE_SIDM_LAHIRI);
        double ayL = SwissEph.AyanamsaUt(c.Tjd);
        double lonLun = Calcul.Norme360(c.Lon[1] + c.Ayanamsa - ayL);
        double rel = Calcul.Norme360(lonLun - 180.0);
        double seuil = 0.0;
        for (int i = 0; i < 28; i++)
        {
            double larg = XiuDu[i] * 360.0 / 365.0;
            if (rel < seuil + larg) return i;
            seuil += larg;
        }
        return 27;
    }

    // texte de la demeure : fichier personnel, sinon avis neutre
    public static string TexteXiu(string car)
    {
        LitFichiers();
        if (dicoXiu.TryGetValue(car, out var t) && t.Trim() != "") return t;
        int i = Array.IndexOf(XiuCar, car);
        if (i >= 0 && dicoXiu.TryGetValue(XiuPinyin[i], out t) && t.Trim() != "")
            return t;                          // cle acceptee aussi en pinyin
        return AvisInterpretation;
    }
    // ---- hexagramme natal du Yi King ----
    // regle retenue (validee) : trigramme superieur = pilier du Jour,
    // trigramme inferieur = pilier de l'Heure ; les branches terrestres
    // donnent les trigrammes par les 24 montagnes du Luo Pan (cercle
    // Houtian). Les 64 hexagrammes suivent l'ordre King Wen.

    static readonly string[] TrigNom = { "Qian", "Dui", "Li", "Zhen", "Xun", "Kan", "Gen", "Kun" };
    static readonly string[] TrigCar = { "\u4e7e", "\u5152", "\u96e2", "\u9707", "\u5dfd", "\u574e", "\u826e", "\u5764" };
    static readonly string[] TrigImage = { "Ciel", "Lac", "Feu", "Tonnerre", "Vent", "Eau", "Montagne", "Terre" };

    // traits de chaque trigramme, du bas vers le haut (1 = yang, 0 = yin)
    static readonly string[] TrigTraits = { "111", "110", "101", "100", "011", "010", "001", "000" };

    // composition des 64 hexagrammes (ordre King Wen) : HexSup =
    // trigramme superieur, HexInf = trigramme inferieur (0 Qian, 1 Dui,
    // 2 Li, 3 Zhen, 4 Xun, 5 Kan, 6 Gen, 7 Kun)
    static readonly int[] HexSup = { 0,7,5,6,5,0,7,5,4,0,7,0,0,2,7,3,1,6,7,4,2,6,6,7,0,6,6,1,5,2,1,3,0,3,2,7,4,2,5,3,6,4,1,0,1,7,1,5,1,2,3,6,4,3,3,2,4,1,4,5,4,3,5,2 };
    static readonly int[] HexInf = { 0,7,3,5,0,5,5,7,0,1,0,7,2,0,6,7,3,4,1,7,3,2,7,3,3,0,3,4,5,2,6,4,6,0,7,2,2,1,6,5,1,3,0,4,7,4,5,4,2,4,3,6,6,1,2,6,4,1,5,1,1,6,2,5 };

    static readonly string[] HexPinyin = { "Qian", "Kun", "Zhun", "Meng", "Xu", "Song", "Shi", "Bi", "Xiao Xu", "Lü", "Tai", "Pi", "Tong Ren", "Da You", "Qian", "Yu", "Sui", "Gu", "Lin", "Guan", "Shi He", "Bi", "Bo", "Fu", "Wu Wang", "Da Xu", "Yi", "Da Guo", "Kan", "Li", "Xian", "Heng", "Dun", "Da Zhuang", "Jin", "Ming Yi", "Jia Ren", "Kui", "Jian", "Xie", "Sun", "Yi", "Guai", "Gou", "Cui", "Sheng", "Kun", "Jing", "Ge", "Ding", "Zhen", "Gen", "Jian", "Gui Mei", "Feng", "Lü", "Xun", "Dui", "Huan", "Jie", "Zhong Fu", "Xiao Guo", "Ji Ji", "Wei Ji" };

    static readonly string[] HexFr = { "Le Créateur", "Le Réceptacle", "La Difficulté initiale", "La Jeunesse insouciante", "L'Attente", "Le Conflit", "L'Armée", "L'Union", "La Petite Force", "Le Portement", "La Paix", "La Stagnation", "La Communauté des hommes", "La Grande Possession", "La Modestie", "L'Enthousiasme", "La Suite", "L'Ouvrage sur l'abîmé", "L'Approche", "La Contemplation", "Mordre au travers", "La Grâce", "La Scission", "Le Retour", "L'Innocence", "La Grande Force", "Les Commissures", "Le Grand Excès", "L'Abîme", "L'Adhérence", "L'Influence", "La Durée", "La Retraite", "La Grande Puissance", "Le Progrès", "L'Obscurcissement de la lumière", "La Famille", "L'Opposition", "L'Obstacle", "La Délivrance", "La Diminution", "L'Augmentation", "Le Décisif", "La Rencontre", "Le Rassemblement", "La Montée", "L'Épuisement", "Le Puits", "La Révolution", "Le Chaudron", "L'Ébranlement", "L'Immobilité", "Le Progrès graduel", "La Jeune Fille mariée", "L'Abondance", "Le Voyageur", "La Douceur", "La Sérénité", "La Dispersion", "La Limitation", "La Vérité intérieure", "Le Petit Excès", "L'Après-Achèvement", "L'Avant-Achèvement" };

    // Les 64 jugements integres sont retires ; avis neutre par defaut.

    // Les 64 images integrees sont retirees ; avis neutre par defaut.


    // branche terrestre -> trigramme : les 24 montagnes du Luo Pan
    // (cercle Houtian). Zi -> Kan, Chou et Yin -> Gen, Mao -> Zhen,
    // Chen et Si -> Xun, Wu -> Li, Wei et Shen -> Kun, You -> Dui,
    // Xu et Hai -> Qian.
    public static int TrigBranche(int b) => new[] { 5, 6, 6, 3, 4, 4, 2, 7, 7, 1, 0, 0 }[b];

    static int NumeroHexagramme(int trigSup, int trigInf)
    {
        for (int i = 0; i < 64; i++)
            if (HexSup[i] == trigSup && HexInf[i] == trigInf) return i + 1;
        return 1;
    }

    public static string TexteHex(int n) => Texte(dicoHex, n.ToString(), AvisInterpretation);
    // Textes des 384 traits retires de la version open source.
    // Le fichier personnel Hexagrammes.txt reste prioritaire (cles
    // "[N trait K]") ; a defaut, AvisInterpretation est affiche.
    // Les 384 traits integres sont retires ; avis neutre par defaut.

    public static string TexteTrait(int n, int k) => Texte(dicoHex, n + " trait " + k, AvisInterpretation);

    public static string TexteImage(int n) => Texte(dicoHex, n + " image", AvisInterpretation);

    // ---- acces pour la fenetre Yi King (hexagramme natal et tirage) ----

    // les 6 traits d'un hexagramme compose des deux trigrammes, du bas
    // vers le haut : 7 = Yang, 8 = Yin (valeurs de tirage sans mutable)
    public static int[] TraitsHexagramme(int trigSup, int trigInf)
    {
        var t = new int[6];
        for (int k = 0; k < 3; k++) t[k] = TrigTraits[trigInf][k] == '1' ? 7 : 8;
        for (int k = 0; k < 3; k++) t[3 + k] = TrigTraits[trigSup][k] == '1' ? 7 : 8;
        return t;
    }

    // hexagramme (ordre King Wen) correspondant a 6 valeurs de tirage
    // (6 a 9) rangees du bas vers le haut
    public static int HexagrammeDeTraits(int[] v)
    {
        var b = new string[6];
        for (int i = 0; i < 6; i++) b[i] = v[i] == 7 || v[i] == 9 ? "1" : "0";
        int inf = Array.IndexOf(TrigTraits, b[0] + b[1] + b[2]);
        int sup = Array.IndexOf(TrigTraits, b[3] + b[4] + b[5]);
        return NumeroHexagramme(sup, inf);
    }

    public static string GlypheHex(int n) => ((char)(0x4DC0 + n - 1)).ToString();
    public static string NomHex(int n) => HexFr[n - 1] + " (" + HexPinyin[n - 1] + ")";
    public static string TrigrammeTxt(int t) =>
        TrigCar[t] + " " + TrigNom[t] + " (" + TrigImage[t] + ")";

    // ---- branches du Jour et de l'Heure, partagees par la fiche et
    // l'hexagramme natal ----
    // jdnLoc : numero julien du jour local ; animalJ : branche du jour ;
    // brancheH : branche de l'heure (branches de 2 h, Zi = 23 h - 1 h).
    // Tjd base midi (partie entiere = 12 h) : + 0,5 jour pour compter
    // l'heure locale en heures depuis minuit (sinon decalage de 12 h).
    public static (long jdnLoc, int animalJ, int brancheH) PiliersJourHeure(Carte c)
    {
        long jdnLoc = (long)Math.Floor(c.Tjd + c.LonGeo / 360.0 + 0.5);
        int animalJ = (int)(((jdnLoc + 49) % 12 + 12) % 12);
        double localH = c.Tjd + c.LonGeo / 360.0;   // lon/15 h = lon/360 j
        double hH = (localH + 0.5 - Math.Floor(localH + 0.5)) * 24.0;
        int brancheH = ((int)(hH + 1) % 24) / 2;
        return (jdnLoc, animalJ, brancheH);
    }

    // ---- les 4 piliers du Ba Zi (source unique du calcul) ----
    // troncs celestes (0..9 : Bois Yang ... Eau Yin) et branches
    // terrestres (0..11 : Souris ... Cochon) pour l'annee (solaire,
    // Lichun), le mois (jieqi), le jour et l'heure ; utilise par la
    // fiche du theme chinois.
    public static (int troncAn, int brancheAn, int troncM, int animalM,
                   int troncJ, int animalJ, int troncH, int brancheH)
        PiliersBaZi(Carte c)
    {
        double lonSol = Calcul.Norme360(c.Lon[0] + c.Ayanamsa);
        int idxM = (int)(Calcul.Norme360(lonSol - 315.0) / 30.0);
        var (jdnLoc, animalJ, brancheH) = PiliersJourHeure(c);
        int annee = new DateTime(1970, 1, 1).AddDays(jdnLoc - 2440588).Year;
        if (idxM >= 10) annee--;          // avant Lichun : année précédente
        int anT = annee - 4;
        int brancheAn = ((anT % 12) + 12) % 12;
        int troncAn = ((anT % 10) + 10) % 10;
        int troncM = (((troncAn % 5) * 2 + 2) + idxM) % 10;
        int animalM = (idxM + 2) % 12;
        int troncJ = (int)(((jdnLoc + 9) % 10 + 10) % 10);
        int troncH = ((troncJ % 5) * 2 + brancheH) % 10;
        return (troncAn, brancheAn, troncM, animalM, troncJ, animalJ,
                troncH, brancheH);
    }

    // ---- fiche : cycle sexagesimal classique chinois uniquement ----

    public static List<string> Fiche(Carte c)
    {
        var lignes = new List<string>();
        if (c == null || !c.Ok)
        {
            lignes.Add("Thème indisponible.");
            return lignes;
        }

        // ---- cycle sexagésimal classique (Ba Zi chinois standard) ----
        // année solaire : elle commence à Lichun (longitude solaire 315°,
        // vers le 4 février) — une naissance avant Lichun relève du
        // pilier de l'année précédente. Mois : jieqi, le Tigre commence
        // à Lichun ; tronc par la règle Wu Hu Dun calée sur l'année.
        // Jour : numéro julien du jour local (ancre 2000-01-01 = Wu Wu).
        // Heure : branches de 2 h (Zi = 23 h-1 h), tronc par la règle
        // Wu Zu Dun calée sur le jour.
        var p = PiliersBaZi(c);
        int troncAn = p.troncAn, brancheAn = p.brancheAn;
        int troncM = p.troncM, animalM = p.animalM;
        int troncJ = p.troncJ, animalJ = p.animalJ;
        int troncH = p.troncH, brancheH = p.brancheH;
        string elemAn = Calcul.ElementsTib[troncAn / 2];
        string polarAn = troncAn % 2 == 0 ? "Yang" : "Yin";
        string animalAn = Calcul.AnimauxTib[brancheAn];

        lignes.Add("THÈME CHINOIS (BA ZI) — LES 4 PILIERS DU DESTIN");
        lignes.Add("");
        lignes.Add("Le destin se lit dans quatre piliers : l'année, le mois, le");
        lignes.Add("jour et l'heure de naissance. Chaque pilier associe un tronc");
        lignes.Add("céleste (un des cinq éléments, Yang ou Yin) et une branche");
        lignes.Add("terrestre (un des douze animaux). Le pilier du jour est le");
        lignes.Add("plus personnel : c'est « soi ».");
        lignes.Add("");
        lignes.Add("L'année solaire chinoise commence à Lichun (le « réveil du");
        lignes.Add("printemps », vers le 4 février) : les naissances du 1er janvier");
        lignes.Add("au 4 février relèvent du pilier de l'année précédente.");
        lignes.Add("");
        lignes.Add("── PILIER DE L'ANNÉE (les ancêtres, la société, l'enfance) ──");
        lignes.Add("");
        lignes.Add("  " + TroncTxt(troncAn) + " — " + animalAn);
        lignes.Add("");
        lignes.Add("  " + TexteElement(elemAn));
        lignes.Add("  Tronc " + polarAn.ToLowerInvariant() + " : " +
            (troncAn % 2 == 0
                ? "le mouvement va vers l'extérieur — initiative, expansion, affirmation."
                : "le mouvement va vers l'intérieur — réceptivité, patience, maturation."));
        lignes.Add("");
        lignes.Add("  " + TexteAnimal(animalAn));
        lignes.Add("");

        Pilier(lignes, "PILIER DU MOIS (les parents, le milieu, la carrière)", troncM, animalM);
        Pilier(lignes, "PILIER DU JOUR (soi-même, le conjoint, le mariage)", troncJ, animalJ);
        Pilier(lignes, "PILIER DE L'HEURE (enfants, projets, seconde partie de vie)", troncH, brancheH);

        Equilibre(lignes, troncAn, troncM, troncJ, troncH);

        // demeure lunaire chinoise (xiu) de la Lune
        int xi = Demeure(c);
        if (xi >= 0)
        {
            int pal = xi / 7;
            lignes.Add("\u2500\u2500 DEMEURE LUNAIRE (XIU) \u2014 la Lune dans les 28 loges \u2500\u2500");
            lignes.Add("");
            lignes.Add("  Xiu " + (xi + 1) + "/28 : " + XiuCar[xi] + " " + XiuPinyin[xi] +
                       " \u2014 " + PalaisNoms[pal] + " (" + PalaisOrien[pal] + ", " +
                       PalaisElem[pal] + ")");
            lignes.Add("");
            lignes.Add("  Les 28 demeures se partagent en 4 palais de 7 : Dragon azur");
            lignes.Add("  (Est, Bois), Tortue noire (Nord, Eau), Tigre blanc (Ouest,");
            lignes.Add("  M\u00e9tal), Oiseau vermillon (Sud, Feu). La demeure de la Lune");
            lignes.Add("  colore le temp\u00e9rament nocturne, l'imaginaire et le foyer.");
            lignes.Add("");
            foreach (var tx in TexteXiu(XiuCar[xi]).Split('\n'))
                lignes.Add(tx == "" ? "" : "  " + tx);
            lignes.Add("");
        }
        // ---- hexagramme natal (Yi King) : sup = Jour, inf = Heure ----
        int trigSup = TrigBranche(animalJ);
        int trigInf = TrigBranche(brancheH);
        int numHex = NumeroHexagramme(trigSup, trigInf);

        lignes.Add("");
        lignes.Add("\u2500\u2500 HEXAGRAMME NATAL (YI KING) \u2500\u2500 " + (char)(0x4DC0 + numHex - 1) +
            " N\u00ba " + numHex + " \u2500\u2500");
        lignes.Add("");
        lignes.Add("  " + HexFr[numHex - 1] + " (" + HexPinyin[numHex - 1] + ")");
        lignes.Add("  Trigramme sup\u00e9rieur " + TrigCar[trigSup] + " " + TrigNom[trigSup] +
            " (" + TrigImage[trigSup] + ") \u2014 pilier du Jour");
        lignes.Add("  Trigramme inf\u00e9rieur " + TrigCar[trigInf] + " " + TrigNom[trigInf] +
            " (" + TrigImage[trigInf] + ") \u2014 pilier de l'Heure");
        lignes.Add("");
        for (int k = 6; k >= 1; k--)
        {
            int trig = k >= 4 ? trigSup : trigInf;
            string trait = TrigTraits[trig][(k - 1) % 3] == '1' ? "\u2500\u2500\u2500\u2500\u2500\u2500\u2500" : "\u2500\u2500\u2500 \u2500\u2500\u2500";
            lignes.Add("  " + trait + "   Trait " + k + " \u2014 " +
                (k >= 4 ? "Jour" : "Heure"));
        }
        lignes.Add("");
        lignes.Add("  Jugement : " + TexteHex(numHex));
        lignes.Add("");

        lignes.Add("LES 12 BRANCHES (animaux) dans l'ordre : Souris, Bœuf, Tigre,");
        lignes.Add("Lièvre, Dragon, Serpent, Cheval, Mouton, Singe, Oiseau, Chien,");
        lignes.Add("Cochon — le cycle de soixante ans marie les 10 troncs et les 12");
        lignes.Add("branches ; il recommence à Bois Yang — Souris (1984, 2044...).");
        lignes.Add("");
        lignes.Add("Vos textes : les dossiers Textes\\Chinois (Animaux.txt,");
        lignes.Add("Elements.txt, Xiu.txt, Hexagrammes.txt, format [Nom] ou");
        lignes.Add("[caractere] puis texte) remplacent ces textes int\u00e9gr\u00e9s,");
        lignes.Add("article par article, \u00e9dit\u00e9s dans Notepad++ (UTF-8).");
        return lignes;
    }

    // ---- interactions des cinq agents (wu xing) dans les 4 piliers
    // classiques ----
    // equilibre : presence des agents, dominant et absent ; puis
    // relations sheng (engendrement : Bois->Feu->Terre->Metal->Eau->Bois)
    // et ke (controle : Bois->Terre->Eau->Feu->Metal->Bois) de l'agent
    // du Jour (soi) avec chaque autre pilier.
    static void Equilibre(List<string> lignes, int troncAn, int troncM,
                          int troncJ, int troncH)
    {
        int[] els = { troncAn / 2, troncM / 2, troncJ / 2, troncH / 2 };
        string[] noms = { "Année", "Mois", "Jour", "Heure" };
        var nb = new int[5];
        foreach (int e in els) nb[e]++;

        lignes.Add("LES CINQ AGENTS DANS LES 4 PILIERS");
        lignes.Add("");
        lignes.Add("  Sheng (engendrement) : Bois -> Feu -> Terre -> Métal -> Eau -> Bois");
        lignes.Add("  Ke (contrôle) : Bois -> Terre -> Eau -> Feu -> Métal -> Bois");
        lignes.Add("");

        var presents = new List<string>();
        for (int e = 0; e < 5; e++) if (nb[e] > 0) presents.Add(Calcul.ElementsTib[e] + " x" + nb[e]);
        var absents = new List<int>();
        for (int e = 0; e < 5; e++) if (nb[e] == 0) absents.Add(e);
        lignes.Add("  Présents : " + string.Join("   ", presents) +
                   (absents.Count > 0 ? "   (absents : " +
                    string.Join(", ", absents.ConvertAll(e => Calcul.ElementsTib[e])) + ")" : ""));
        lignes.Add("");

        int max = nb.Max();
        if (max >= 2)
        {
            var dom = new List<int>();
            for (int e = 0; e < 5; e++) if (nb[e] == max) dom.Add(e);
            lignes.Add("  Agent dominant : " + string.Join(", ", dom.ConvertAll(e => Calcul.ElementsTib[e])) +
                       " — " + QualiteAgent(Calcul.ElementsTib[dom[0]]) + " :");
            lignes.Add("  ces qualités colorent l'ensemble du destin.");
        }
        if (absents.Count > 0)
        {
            lignes.Add("  Agent absent : " + string.Join(", ", absents.ConvertAll(e => Calcul.ElementsTib[e])) +
                       " — " + QualiteAgent(Calcul.ElementsTib[absents[0]]) + " :");
            lignes.Add("  qualité à développer, à chercher dans l'entourage ou dans");
            lignes.Add("  les années qui l'apportent.");
        }
        lignes.Add("");

        int elJ = troncJ / 2;
        lignes.Add("  L'agent du Jour (soi) face aux autres piliers :");
        lignes.Add("");
        for (int i = 0; i < 4; i++)
        {
            if (i == 2) continue;       // le pilier du Jour lui-meme
            int r = ((els[i] - elJ) % 5 + 5) % 5;
            string rel = r == 0 ? "même agent — renforce le Jour (excès possible)"
                      : r == 1 ? "le Jour l'engendre — énergie donnée à ce domaine"
                      : r == 2 ? "le Jour le contrôle — maîtrise de ce domaine"
                      : r == 3 ? "il contrôle le Jour — contrainte venant de ce domaine"
                               : "il engendre le Jour — soutien reçu de ce domaine";
            lignes.Add("    " + noms[i] + " (" + Calcul.ElementsTib[els[i]] + ") : " + rel);
        }
        lignes.Add("");
    }

    // qualite essentielle de chaque agent (phrase courte)
    static string QualiteAgent(string elem) => elem switch
    {
        "Bois" => "croissance, initiative, élan",
        "Feu" => "expansion, enthousiasme, rayonnement",
        "Terre" => "stabilité, enracinement, patience",
        "Métal" => "structure, précision, justesse",
        _ => "adaptation, écoute, profondeur"      // Eau
    };

    // bloc d'un pilier du mois, du jour ou de l'heure : tronc complet
    // (element + polarite) + animal, puis les deux textes
    static void Pilier(List<string> lignes, string titre, int tronc, int animal)
    {
        string elem = Calcul.ElementsTib[tronc / 2];
        string anim = Calcul.AnimauxTib[animal];
        lignes.Add("── " + titre + " ──");
        lignes.Add("");
        lignes.Add("  " + TroncTxt(tronc) + " — " + anim);
        lignes.Add("");
        lignes.Add("  " + TexteElement(elem));
        lignes.Add("  " + TexteAnimal(anim));
        lignes.Add("");
    }

    // texte d'un tronc celeste classique : element + polarite
    static string TroncTxt(int t) =>
        Calcul.ElementsTib[t / 2] + " " + (t % 2 == 0 ? "Yang" : "Yin");
}
