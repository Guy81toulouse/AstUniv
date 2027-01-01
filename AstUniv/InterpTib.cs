namespace AstUniv;

// Interprétations du thème tibétain — VERSION OPEN SOURCE (option A, 2026-12-30).
// Les textes d'interprétation d'origine tierce (magastral.com / astrotibet d'après
// Philippe Cornu et Namkhai Norbu ; Tibetan Buddhist Encyclopedia ; tibastro.be ;
// univers-tibet.com) sont RETIRÉS : les méthodes concernées renvoient AvisRetrait.
// Sont conservés : les calculs, les tables de correspondances traditionnelles et
// le mécanisme de textes personnels (Textes\Tibetain). Les originaux sont conservés
// HORS du projet (sauvegarde backup-optionA-20261230) pour réintégration éventuelle
// sur autorisation écrite des ayants droit.
public static class InterpTib
{
    const string AvisRetrait =
        "Interpr\u00e9tation non incluse dans la version open source " +
        "(autorisation de l'ayant droit en attente).";

    // ---- les 27 gyoukar : élément et qualité (tables traditionnels) ----
    // (remarque : les 27 constellations ne connaissent pas l'élément
    // Métal — Air, Feu, Terre, Eau seulement, Béryl Blanc)
    static readonly string[] Gyelem =
        { "Air", "Feu", "Feu", "Terre", "Air", "Eau", "Air", "Feu", "Eau",
          "Feu", "Feu", "Air", "Air", "Feu", "Air", "Feu", "Terre", "Terre",
          "Eau", "Eau", "Terre", "Terre", "Eau", "Terre", "Feu", "Eau", "Eau" };

    static readonly string[] GyQual =
        { "Rapide-Instable", "Stable", "Neutre", "Très Stable", "Rapide Bénéfique",
          "Mauvais", "Rapide Changeante", "Rapide Instable", "Mauvais Résultats",
          "Stable", "Stable", "Très Stable", "Rapide Instable", "Rapide Bénéfique",
          "Rapide Changeante", "Neutre", "Rapide Bénéfique", "Mauvais Résultats",
          "Mauvais Résultats", "Stable", "Très Stable", "Rapide Changeante",
          "Rapide Changeante", "Très Stable", "Stable", "Rapide Bénéfique",
          "Rapide Instable" };

    // noms francais des 27 gyoukar (P. Cornu, « L'astrologie tibetaine »)
    static readonly string[] GyNomCornu =
        { "Takar", "Dranyé", "Mindrouk", "Narma", "Go", "Lag", "Nabso",
          "Gyal", "Kak", "Tchou", "Dré", "Wo", "Méshyi", "Nagpa", "Sari",
          "Saga", "Lhatsam", "Nrön", "Noub", "Tchoutö", "Tchoume",
          "Drosbyin", "Möndré", "Möndrou", "Troumtö", "Troume", "Namdrou" };

    // personnalite natale de la demeure : fichier Textes\Tibetain\Gyoukar.txt
    // (cle = numero [1]..[27]). Ce fichier, qui reproduisait les p. 139-141 de
    // P. Cornu, est RETIRÉ de la version open source ; le mécanisme de lecture
    // est conservé : si l'utilisateur le restaure, la section s'affiche.
    static Dictionary<string, string> dicoGyoukar;
    static string TexteGyoukar(int g)
    {
        if (dicoGyoukar == null)
            dicoGyoukar = LitSignes(Path.Combine(Dossier, "Gyoukar.txt"));
        return dicoGyoukar.TryGetValue((g + 1).ToString(), out var t)
            ? t.Trim() : "";
    }

    public static List<string> GyoukarInterpretation(int g)
    {
        var r = new List<string>
        {
            "Gyoukar " + (g + 1) + "/27 : " + Calcul.GyoukarTib[g] + " (" +
                Calcul.GyoukarSkt[g] + ") — " + GyNomCornu[g],
            "Maître : " + Calcul.GyoukarMaitre[g] + " — Élément : " + Gyelem[g] +
                " — Qualité : " + GyQual[g],
            ""
        };
        string natal = TexteGyoukar(g);
        if (natal != "")
        {
            r.Add("Texte personnel de la demeure (fichier Gyoukar.txt) :");
            r.Add("");
            r.Add(natal);
            r.Add("");
        }
        r.Add(AvisRetrait);
        r.Add("(actions favorables du calendrier : interprétation non incluse ;");
        r.Add("remplacement traditionnel ou texte personnel en préparation)");
        return r;
    }

    // ---- les 5 éléments (jung-tsi) : correspondances ----
    static readonly string[] ElemCarac =
        {
            "arbre, vert, Est, printemps/aube, activité : mobilité, orgue : foie, Jupiter, parkhas Tsin/Zön",
            "flamme, rouge, Sud, été/midi, activité : combustion, orgue : cœur, Soleil et Mars, parkha Li",
            "carré, jaune, Centre, intersaisons/après-midi, activité : solidification, orgue : rate, Saturne, parkha Khön",
            "épée, blanc, Ouest, automne/soir, activité : trancher, orgue : poumons, Vénus, parkha Dva",
            "vagues, bleu-noir, Nord, hiver/nuit, activité : imprégner, orgue : reins, Mercure et Lune, parkha Kham"
        };

    public static List<string> ElementInterpretation(int anTib)
    {
        int el = Calcul.ElementAnneeTib(anTib);
        int an = (((anTib - 4) % 12) + 12) % 12;
        var r = new List<string>
        {
            "Année tibétaine " + anTib + " : " + Calcul.ElementsTib[el] + " " +
                Calcul.AnimauxTib[an],
            "",
            "Élément " + Calcul.ElementsTib[el] + " — " + ElemCarac[el],
            "",
            AvisRetrait,
            "",
            "Les cinq forces de l'année de naissance :"
        };
        var f5 = Calcul.CinqForces(anTib);
        r.Add("  Sok (vitalité) : " + Calcul.ElementsTib[f5.sok] + " — " + ElemCarac[f5.sok]);
        r.Add("  Lüs (corps) : " + Calcul.ElementsTib[f5.lus] + " — " + ElemCarac[f5.lus]);
        r.Add("  Wangtang (pouvoir) : " + Calcul.ElementsTib[f5.wang] + " — " + ElemCarac[f5.wang]);
        r.Add("  Lungta (chance) : " + Calcul.ElementsTib[f5.lungta] + " — " + ElemCarac[f5.lungta]);
        r.Add("  La (esprit de vie) : " + Calcul.ElementsTib[f5.la] + " — " + ElemCarac[f5.la]);
        r.Add("");
        r.Add("(correspondances : tradition du Béryl Blanc ; texte de caractère retiré");
        r.Add("en attendant l'autorisation — Tibetan Buddhist Encyclopedia)");
        return r;
    }

    // ---- les 12 animaux : affinités et correspondances (tables) ----
    // Les textes de caractère, atouts, défis et métiers d'origine tierce sont
    // retirés (voir AvisRetrait) ; triades, oppositions, polarités, catégories,
    // éléments de force de vie et jours de la semaine sont conservés.
    static readonly string[] AnAmis =
        {
            "Dragon, Singe", "Serpent, Oiseau", "Cheval, Chien", "Mouton, Cochon",
            "Souris, Singe", "Oiseau, Bœuf", "Tigre, Chien", "Lièvre, Cochon",
            "Souris, Dragon", "Bœuf, Serpent", "Tigre, Cheval", "Lièvre, Mouton"
        };

    static readonly string[] AnEnnemis =
        {
            "Cheval, Lièvre, Oiseau, Tigre, Chien",
            "Mouton, Chien, Dragon, Cochon, Lièvre",
            "Singe, Serpent, Cochon, Dragon, Souris",
            "Oiseau, Cheval, Souris, Serpent, Bœuf",
            "Chien, Mouton, Bœuf, Tigre, Cheval",
            "Cochon, Singe, Tigre, Mouton, Lièvre",
            "Souris, Lièvre, Oiseau, Dragon, Singe",
            "Bœuf, Chien, Dragon, Oiseau, Serpent",
            "Tigre, Cochon, Serpent, Chien, Cheval",
            "Lièvre, Souris, Cheval, Mouton, Cochon",
            "Dragon, Bœuf, Mouton, Souris, Singe",
            "Serpent, Oiseau, Tigre, Bœuf, Singe"
        };

    // element de force de vie de l'animal (TBE - The twelve animals,
    // d'apres sorigastro) : Tigre/Lievre Bois, Cheval/Serpent Feu,
    // Singe/Oiseau Metal, Cochon/Souris Eau, Boeuf/Dragon/Mouton/Chien
    // Terre. (different de l'element de l'annee de naissance)
    static readonly string[] AnForce =
        { "Eau", "Terre", "Bois", "Bois", "Terre", "Feu",
          "Feu", "Terre", "M\u00e9tal", "M\u00e9tal", "Terre", "Eau" };

    // polarite : masculins = methode (stable, peu sensible, travail
    // regulier), feminins = sagesse (sensible, creatif, s'adapte vite)
    static readonly string[] AnPolar =
        { "masculin", "f\u00e9minin", "masculin", "f\u00e9minin", "masculin",
          "f\u00e9minin", "masculin", "f\u00e9minin", "masculin", "f\u00e9minin",
          "masculin", "f\u00e9minin" };

    // trois categories de caracteristiques (tibastro.be SignGeneral,
    // TBE The twelve animals, sorigastro)
    static readonly string[] AnCat =
        { "Moyen", "Cardinal", "Puissant", "Moyen", "Cardinal", "Puissant",
          "Moyen", "Cardinal", "Puissant", "Moyen", "Cardinal", "Puissant" };

    // jour de la semaine favorable / defavorable selon l'animal
    // (Wikipedia - Tibetan astrology, d'apres Berzin ; confirme par
    // divinologue.com)
    static readonly string[] AnJourBon =
        { "mercredi (Mercure)", "samedi (Saturne)", "jeudi (Jupiter)",
          "jeudi (Jupiter)", "dimanche (Soleil)", "mardi (Mars)",
          "mardi (Mars)", "vendredi (V\u00e9nus)", "vendredi (V\u00e9nus)",
          "vendredi (V\u00e9nus)", "lundi (Lune)", "mercredi (Mercure)" };
    static readonly string[] AnJourMauvais =
        { "samedi (Saturne)", "jeudi (Jupiter)", "vendredi (V\u00e9nus)",
          "vendredi (V\u00e9nus)", "jeudi (Jupiter)", "mercredi (Mercure)",
          "mercredi (Mercure)", "jeudi (Jupiter)", "mardi (Mars)",
          "mardi (Mars)", "jeudi (Jupiter)", "samedi (Saturne)" };

    static List<string> FicheAnimal(int an, string entete)
    {
        return new List<string>
        {
            entete,
            "",
            AvisRetrait,
            "",
            "Force de vie de l'animal : " + AnForce[an] +
                " (\u00e9l\u00e9ment propre de l'animal, distinct de l'\u00e9l\u00e9ment de",
            "l'ann\u00e9e)",
            "Polarit\u00e9 : " + AnPolar[an] +
                (AnPolar[an] == "masculin"
                    ? " (m\u00e9thode : stable, peu sensible, travaille r\u00e9guli\u00e8rement)"
                    : " (sagesse : sensible, cr\u00e9atif, s'adapte vite)"),
            "Cat\u00e9gorie : " + AnCat[an] +
                (AnCat[an] == "Puissant" ? " (fort, ambitieux, temp\u00e9ramentel)"
                 : AnCat[an] == "Moyen" ? " (intellectuel, brillant)"
                 : " (sensible, artiste, perspicace, sans h\u00e2te)"),
            "Partenaires favorables (triade) : " + AnAmis[an],
            "Partenaires d\u00e9favorables (opposition) : " + AnEnnemis[an],
            "Jour de la semaine favorable : " + AnJourBon[an],
            "Jour de la semaine d\u00e9favorable : " + AnJourMauvais[an],
            "",
            "(triades et oppositions : r\u00e8gles du bag rtsis ; \u00e9l\u00e9ment de",
            "force de vie, polarit\u00e9 et cat\u00e9gories : tradition ; jours de la",
            "semaine : table de Berzin confirm\u00e9e par divinologue.com)"
        };
    }

    // ---- les 12 signes animaux : textes personnels uniquement ----
    // Les interprétations intégrées d'origine tierce (fichier AstTib.fr.txt,
    // astrotibet / magastral.com) sont RETIRÉES. Personnalisation conservée :
    // Textes\Tibetain\Signes.txt, cle = [nom de l'animal] ; à défaut,
    // AvisRetrait est affiché.
    static Dictionary<string, string> dicoSignes;
    static string Dossier => Path.Combine(AppContext.BaseDirectory,
                                          "Textes", "Tibetain");

    // lecture unique du fichier personnel ; cle = nom entre crochets
    static Dictionary<string, string> LitSignes(string chemin)
    {
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            if (!File.Exists(chemin)) return d;
            string cle = "";
            var blocL = new List<string>();
            foreach (var l0 in File.ReadAllLines(chemin))
            {
                string l = l0.TrimEnd();
                if (l.StartsWith("[") && l.EndsWith("]"))
                {
                    if (cle != "" && blocL.Count > 0) d[cle] = string.Join("\r\n", blocL);
                    cle = l[1..^1].Trim();
                    blocL.Clear();
                }
                else if (cle != "" && (blocL.Count > 0 || l.Trim() != "")) blocL.Add(l);
            }
            if (cle != "" && blocL.Count > 0) d[cle] = string.Join("\r\n", blocL);
        }
        catch { }
        return d;
    }

    // texte du signe : fichier personnel Signes.txt sinon AvisRetrait
    // (l'ancien texte intégré d'origine tierce est retiré)
    public static string TexteSigne(string nom)
    {
        if (dicoSignes == null)
            dicoSignes = LitSignes(Path.Combine(Dossier, "Signes.txt"));
        int idx = Array.IndexOf(Calcul.AnimauxTib, nom);
        if (idx < 0) return "";
        return dicoSignes.TryGetValue(nom, out var t) && t.Trim() != ""
            ? t : AvisRetrait;
    }

    // fiche complete du signe animal de l'annee tibetaine (fenetre
    // marquee : titre souligne, valeur, paragraphes du texte)
    public static List<string> SigneInterpretation(int anTib)
    {
        int an = (((anTib - 4) % 12) + 12) % 12;
        string nom = Calcul.AnimauxTib[an];
        string el = Calcul.ElementsTib[Calcul.ElementAnneeTib(anTib)];
        var lignes = new List<string>
        {
            "── SIGNE ANIMAL (ANNÉE TIBÉTAINE " + anTib + ") ──",
            "",
            "  " + el + " — " + nom,
            ""
        };
        foreach (var p in TexteSigne(nom).Split('\n'))
            if (p.TrimEnd() != "" || lignes[^1] != "") lignes.Add(p.TrimEnd());
        return lignes;
    }

    public static List<string> AnimalInterpretation(int anTib)
    {
        int an = (((anTib - 4) % 12) + 12) % 12;
        int el = Calcul.ElementAnneeTib(anTib);
        return FicheAnimal(an, "Ann\u00e9e tib\u00e9taine " + anTib + " : " +
            Calcul.ElementsTib[el] + " " + Calcul.AnimauxTib[an]);
    }

    public static List<string> AnimalDuJourInterpretation(int animalJour)
    {
        var res = FicheAnimal(animalJour, "Animal du jour lunaire : " +
            Calcul.AnimauxTib[animalJour]);
        res.Insert(1,
            "Chaque jour lunaire est gouvern\u00e9 par un animal ; " +
            AnJourBon[animalJour].Split(' ')[0] +
            " est le jour de la semaine le plus favorable pour les activit\u00e9s " +
            "de ce jour-l\u00e0, " + AnJourMauvais[animalJour].Split(' ')[0] +
            " le plus d\u00e9favorable.");
        return res;
    }

    // interpretation d'un animal du zodiaque tibetain (clic sur un
    // medaillon du sipa ho) : meme fiche que l'animal du jour, sans la
    // ligne sur le jour de la semaine
    public static List<string> AnimalZodiaqueInterpretation(int an)
    {
        return FicheAnimal(an, "Animal du zodiaque tib\u00e9tain : " +
            Calcul.AnimauxTib[an]);
    }

    // ---- interpretation des huit parkhas (trigrammes du I Ching / ----
    // Vaidurya dKar-po) : membre de la famille, nature, symbolique
    static readonly string[] PkFamille =
        { "fille du milieu", "m\u00e8re", "fille cadette", "p\u00e8re",
          "fils du milieu", "fils cadet", "fils a\u00een\u00e9", "fille a\u00een\u00e9e" };

    public static List<string> ParkhaInterpretation(int pk)
    {
        return new List<string>
        {
            "Interpr\u00e9tation du parkha :",
            "  Trigramme : " + Calcul.Parkhas[pk] + " (" + PkFamille[pk] + ")",
            "  Nature : " + Calcul.ParkhasElement[pk] +
                " \u2014 direction " + Calcul.ParkhasDirection[pk],
            "  " + AvisRetrait
        };
    }

    // ---- calendrier des pratiques bouddhistes : deites et rituels ----
    // des jours lunaires (usage des monasteres tibetains : Tara le 8e,
    // Gourou Rinpoche le 10e, pleine lune le 15e, dakinis le 25e,
    // dharmapalas le 29e, nouvelle lune le 30e)
    static readonly string[] PratiqueJour =
        {
            "début de la lune croissante : activités pacifiques (paix, santé, longévité)",
            "jour ordinaire : aucune pratique particulière",
            "jour ordinaire : aucune pratique particulière",
            "jour ordinaire : aucune pratique particulière",
            "jour ordinaire : aucune pratique particulière",
            "jour ordinaire : aucune pratique particulière",
            "veille de la journée de Tara : préparation",
            "Tara (Drolma) et bouddha de Médecine (Sangye Menla)",
            "jour ordinaire : aucune pratique particulière",
            "Gourou Rinpoché (Padmasambhava) : journée du gourou",
            "jour ordinaire : aucune pratique particulière",
            "jour ordinaire : aucune pratique particulière",
            "jour ordinaire : aucune pratique particulière",
            "veille de la pleine lune : préparation",
            "pleine lune : Amitabha (4 écoles) et Shakyamouni, journée d'accumulation ; un grand festival (düchen) peut y tomber",
            "jour ordinaire : aucune pratique particulière",
            "jour ordinaire : aucune pratique particulière",
            "jour ordinaire : aucune pratique particulière",
            "jour ordinaire : aucune pratique particulière",
            "jour ordinaire : aucune pratique particulière",
            "jour ordinaire : aucune pratique particulière",
            "jour ordinaire : aucune pratique particulière",
            "jour ordinaire : aucune pratique particulière",
            "jour ordinaire : aucune pratique particulière",
            "dakinis (khandro, Yeshe Tsogyal) : tantras de la mère",
            "jour ordinaire : aucune pratique particulière",
            "jour ordinaire : aucune pratique particulière",
            "jour ordinaire : aucune pratique particulière",
            "dharmapalas (Mahakala, Palden Lhamo) : pratiques de protection",
            "nouvelle lune : Shakyamouni, dédicace des mérites du mois"
        };

    // repartition des journees selon les ecoles : les quatre ecoles
    // tibetaines (Nyingma, Kagyu, Sakya, Gelug) et le bouddhisme general
    // des deux vehicules (uposatha des 8e, 15e et 30e jours)
    static string EcolesDuJour(int jour)
    {
        switch (jour)
        {
            case 1:  return "commun à toutes les écoles : début des activités pacifiques";
            case 8:  return "toutes les écoles + uposatha (2 véhicules)";
            case 10: return "Nyingma (Gourou Rinpoche), célébré par toutes les écoles";
            case 15: return "toutes les écoles (Amitabha) + sojong (Gelug) + uposatha";
            case 25: return "Nyingma et Kagyü (tsog des dakinis)";
            case 29: return "Nyingma, Kagyü et Gelug (dharmapalas, Mahakala) ; nettoyage avant Losar";
            case 30: return "toutes les écoles + uposatha (2 véhicules)";
            default: return "";
        }
    }

    static List<string> SectionsEcoles()
    {
        return new List<string>
        {
            "Répartition selon les écoles :",
            "",
            "Jour  École(s)                          Pratique",
            "----  ----------------------------------------------------------",
            "1     toutes les écoles                 début des activités pacifiques",
            "8     toutes + uposatha (2 véhicules)   Tara, bouddha de Médecine",
            "10    Nyingma (célébré par toutes)      Gourou Rinpoché, Padmasambhava",
            "15    toutes, Amitabha, sojong (Gelug)  pleine lune, Amitabha, Shakyamouni",
            "25    Nyingma, Kagyü                    dakinis, tsog",
            "29    Nyingma, Kagyü, Gelug             dharmapalas, Mahakala",
            "30    toutes + uposatha (2 véhicules)   nouvelle lune, Shakyamouni",
            "",
            "(les quatre grands düchen sont communs à toutes les traditions)"
        };
    }

    public static List<string> PratiqueJourInterpretation(int jour, int anTib)
    {
        string prat = jour >= 1 && jour <= 30 ? PratiqueJour[jour - 1] : "—";
        var l = new List<string>
        {
            "Année tibétaine " + anTib + " (" +
                Calcul.AnimauxTib[(((anTib - 4) % 12) + 12) % 12] + " de " +
                Calcul.ElementsTib[Calcul.ElementAnneeTib(anTib)] + ")",
            "Jour lunaire " + jour + " : " + prat,
        };
        string eco = EcolesDuJour(jour);
        if (eco != "") l.Add("Écoles : " + eco);
        l.Add("");
        l.AddRange(SectionsEcoles());
        l.AddRange(new List<string>
        {
            "Journées de pratique du mois lunaire :",
            "  8e jour  : Tara (Drolma) et bouddha de Médecine — santé, compassion",
            "  10e jour : Gourou Rinpoché (Padmasambhava) — journée du gourou,",
            "             sadhanas du maître, tantras du père",
            "  15e jour : pleine lune — Amitabha (4 écoles), Shakyamouni,",
            "             les grands festivals (düchen) tombent un 15e jour",
            "  25e jour : dakinis (khandro, Yeshe Tsogyal) — tantras de la mère,",
            "             offrande du tsog",
            "  29e jour : dharmapalas (Mahakala, Palden Lhamo) — protection,",
            "             offrandes aux gardiens, nettoyage",
            "  30e jour : nouvelle lune — Shakyamouni, dédicace des mérites",
            "             du mois écoulé, activités d'abandon",
            "",
            "Les quatre grands düchen de l'année :",
            "  Chotrul Düchen  — 15e jour du 1er mois",
            "  Saga Dawa       — 15e jour du 4e mois",
            "  Chökor Düchen   — 4e jour du 6e mois",
            "  Lhabab Düchen   — 22e jour du 9e mois",
            "",
            "(jours doubles et jours omis du calendrier tibétain : la",
            " correspondance avec le calendrier civil peut décaler d'un",
            " jour — se référer au jour lunaire affiché sur la carte)"
        });
        return l;
    }

    // calendrier des pratiques d'un mois civil saisi : pour chaque jour,
    // le jour lunaire tibetain (calendrier Phugpa) et sa pratique ; les
    // mois tibetains (animal + element) sont rappeles a leur debut
    public static List<string> CalendrierPratiques(int annee, int mois)
    {
        var l = new List<string>
        {
            "Calendrier des pratiques bouddhistes — " +
                mois.ToString("00") + "/" + annee,
            "(journee tibetaine de 5 h a 5 h ; jours doubles et jours",
            " omis du calendrier tibetain indiques entre parentheses)",
            ""
        };
        int nb = DateTime.DaysInMonth(annee, mois);
        int moisPrec = -1;
        var attente = new List<string>();   // en-tete de mois en attente
        for (int j = 1; j <= nb; j++)
        {
            // midi UT : le jour tibetain (debut a 5 h locale) correspond
            // toujours a la date civile du calendrier
            double tjd = SwissEph.Julday(annee, mois, j, 12.0);
            var d = Calcul.DateTibetaine(tjd);
            if (d.Mois != moisPrec)
            {
                moisPrec = d.Mois;
                int animal = (d.Mois + 3) % 12;
                int elem = d.Mois >= 11
                    ? (Calcul.ElementAnneeTib(d.Annee + 1) + 1) % 5
                    : (Calcul.ElementAnneeTib(d.Annee) + 2 + (d.Mois - 1) / 2) % 5;
                string occ = d.MoisBissextile ? "mois double (1re occurrence)"
                           : (d.Occurrence == 2 ? "2e occurrence" : "");
                attente = new List<string>
                {
                    "Mois tibétain " + d.Mois + " (" +
                        Calcul.AnimauxTib[animal] + " de " +
                        Calcul.ElementsTib[elem] +
                        (occ == "" ? "" : ", " + occ) +
                        ") — année tibétaine " + d.Annee + " (" +
                        Calcul.AnimauxTib[(((d.Annee - 4) % 12) + 12) % 12] + " de " +
                        Calcul.ElementsTib[Calcul.ElementAnneeTib(d.Annee)] + ")",
                    ""
                };
            }
            string prat = PratiqueJour[d.Jour - 1];
            if (prat.StartsWith("jour ordinaire"))
                continue;   // seules les journees de pratique sont listees
            if (attente.Count > 0)
            {
                l.AddRange(attente);
                attente = new List<string>();
            }
            string flag = d.JourDouble ? " (jour double)"
                        : (d.JourPrecedentOmis ? " (jour précédent omis)" : "");
            string eco = EcolesDuJour(d.Jour);
            l.Add(j.ToString("00") + "/" + mois.ToString("00") +
                  "  *  jour lunaire " + d.Jour + flag + " : " + prat +
                  (eco == "" ? "" : "  — " + eco));
        }
        if (attente.Count > 0)
            l.Add("(aucune journée de pratique sur ce mois civil)");
        l.AddRange(SectionsEcoles());
        l.Add("");
        l.Add("* journée de pratique : 8e Tara/Médecine, 10e Gourou");
        l.Add("  Rinpoché, 15e pleine lune, 25e dakinis, 29e dharmapalas,");
        l.Add("  30e nouvelle lune");
        return l;
    }
}
