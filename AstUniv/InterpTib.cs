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
            string.Format(Textes.T("Gyoukar {0}/27 : {1} ({2}) — {3}"),
                g + 1, Calcul.GyoukarTib[g], Calcul.GyoukarSkt[g], GyNomCornu[g]),
            string.Format(Textes.T("Maître : {0} — Élément : {1} — Qualité : {2}"),
                Textes.T(Calcul.GyoukarMaitre[g]), Textes.T(Gyelem[g]), Textes.T(GyQual[g])),
            ""
        };
        string natal = TexteGyoukar(g);
        if (natal != "")
        {
            r.Add(Textes.T("Texte personnel de la demeure (fichier Gyoukar.txt) :"));
            r.Add("");
            r.Add(natal);
            r.Add("");
        }
        r.Add(Textes.T(AvisRetrait));
        r.Add(Textes.T("(actions favorables du calendrier : interprétation non incluse ;"));
        r.Add(Textes.T("remplacement traditionnel ou texte personnel en préparation)"));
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
            string.Format(Textes.T("Année tibétaine {0} : {1} {2}"), anTib,
                Textes.T(Calcul.ElementsTib[el]), Textes.T(Calcul.AnimauxTib[an])),
            "",
            string.Format(Textes.T("Élément {0} — {1}"),
                Textes.T(Calcul.ElementsTib[el]), Textes.T(ElemCarac[el])),
            "",
            Textes.T(AvisRetrait),
            "",
            Textes.T("Les cinq forces de l'année de naissance :")
        };
        var f5 = Calcul.CinqForces(anTib);
        r.Add(string.Format(Textes.T("  Sok (vitalité) : {0} — {1}"),
            Textes.T(Calcul.ElementsTib[f5.sok]), Textes.T(ElemCarac[f5.sok])));
        r.Add(string.Format(Textes.T("  Lüs (corps) : {0} — {1}"),
            Textes.T(Calcul.ElementsTib[f5.lus]), Textes.T(ElemCarac[f5.lus])));
        r.Add(string.Format(Textes.T("  Wangtang (pouvoir) : {0} — {1}"),
            Textes.T(Calcul.ElementsTib[f5.wang]), Textes.T(ElemCarac[f5.wang])));
        r.Add(string.Format(Textes.T("  Lungta (chance) : {0} — {1}"),
            Textes.T(Calcul.ElementsTib[f5.lungta]), Textes.T(ElemCarac[f5.lungta])));
        r.Add(string.Format(Textes.T("  La (esprit de vie) : {0} — {1}"),
            Textes.T(Calcul.ElementsTib[f5.la]), Textes.T(ElemCarac[f5.la])));
        r.Add("");
        r.Add(Textes.T("(correspondances : tradition du Béryl Blanc ; texte de caractère retiré"));
        r.Add(Textes.T("en attendant l'autorisation — Tibetan Buddhist Encyclopedia)"));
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
        string pol = AnPolar[an], cat = AnCat[an];   // comparaisons sur le brut FR
        return new List<string>
        {
            entete,
            "",
            Textes.T(AvisRetrait),
            "",
            string.Format(Textes.T("Force de vie de l'animal : {0} (élément propre de l'animal, distinct de l'élément de"),
                Textes.T(AnForce[an])),
            Textes.T("l'année)"),
            string.Format(Textes.T("Polarité : {0}"), Textes.T(pol)) +
                (pol == "masculin"
                    ? Textes.T(" (méthode : stable, peu sensible, travaille régulièrement)")
                    : Textes.T(" (sagesse : sensible, créatif, s'adapte vite)")),
            string.Format(Textes.T("Catégorie : {0}"), Textes.T(cat)) +
                (cat == "Puissant" ? Textes.T(" (fort, ambitieux, tempéramentel)")
                 : cat == "Moyen" ? Textes.T(" (intellectuel, brillant)")
                 : Textes.T(" (sensible, artiste, perspicace, sans hâte)")),
            string.Format(Textes.T("Partenaires favorables (triade) : {0}"), Textes.T(AnAmis[an])),
            string.Format(Textes.T("Partenaires défavorables (opposition) : {0}"), Textes.T(AnEnnemis[an])),
            string.Format(Textes.T("Jour de la semaine favorable : {0}"), Textes.T(AnJourBon[an])),
            string.Format(Textes.T("Jour de la semaine défavorable : {0}"), Textes.T(AnJourMauvais[an])),
            "",
            Textes.T("(triades et oppositions : règles du bag rtsis ; élément de"),
            Textes.T("force de vie, polarité et catégories : tradition ; jours de la"),
            Textes.T("semaine : table de Berzin confirmée par divinologue.com)")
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
            ? t : Textes.T(AvisRetrait);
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
            string.Format(Textes.T("── SIGNE ANIMAL (ANNÉE TIBÉTAINE {0}) ──"), anTib),
            "",
            "  " + Textes.T(el) + " — " + Textes.T(nom),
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
        return FicheAnimal(an, string.Format(Textes.T("Année tibétaine {0} : {1} {2}"), anTib,
            Textes.T(Calcul.ElementsTib[el]), Textes.T(Calcul.AnimauxTib[an])));
    }

    public static List<string> AnimalDuJourInterpretation(int animalJour)
    {
        var res = FicheAnimal(animalJour, string.Format(Textes.T("Animal du jour lunaire : {0}"),
            Textes.T(Calcul.AnimauxTib[animalJour])));
        res.Insert(1, string.Format(Textes.T("Chaque jour lunaire est gouverné par un animal ; {0} est le jour de la semaine le plus favorable pour les activités de ce jour-là, {1} le plus défavorable."),
            Textes.T(AnJourBon[animalJour]).Split(' ')[0],
            Textes.T(AnJourMauvais[animalJour]).Split(' ')[0]));
        return res;
    }

    // interpretation d'un animal du zodiaque tibetain (clic sur un
    // medaillon du sipa ho) : meme fiche que l'animal du jour, sans la
    // ligne sur le jour de la semaine
    public static List<string> AnimalZodiaqueInterpretation(int an)
    {
        return FicheAnimal(an, string.Format(Textes.T("Animal du zodiaque tibétain : {0}"),
            Textes.T(Calcul.AnimauxTib[an])));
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
            Textes.T("Interprétation du parkha :"),
            string.Format(Textes.T("  Trigramme : {0} ({1})"),
                Calcul.Parkhas[pk], Textes.T(PkFamille[pk])),
            string.Format(Textes.T("  Nature : {0} — direction {1}"),
                Textes.T(Calcul.ParkhasElement[pk]), Textes.T(Calcul.ParkhasDirection[pk])),
            "  " + Textes.T(AvisRetrait)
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
            case 1:  return Textes.T("commun à toutes les écoles : début des activités pacifiques");
            case 8:  return Textes.T("toutes les écoles + uposatha (2 véhicules)");
            case 10: return Textes.T("Nyingma (Gourou Rinpoche), célébré par toutes les écoles");
            case 15: return Textes.T("toutes les écoles (Amitabha) + sojong (Gelug) + uposatha");
            case 25: return Textes.T("Nyingma et Kagyü (tsog des dakinis)");
            case 29: return Textes.T("Nyingma, Kagyü et Gelug (dharmapalas, Mahakala) ; nettoyage avant Losar");
            case 30: return Textes.T("toutes les écoles + uposatha (2 véhicules)");
            default: return "";
        }
    }

    static List<string> SectionsEcoles()
    {
        return new List<string>
        {
            Textes.T("Répartition selon les écoles :"),
            "",
            Textes.T("Jour  École(s)                          Pratique"),
            "----  ----------------------------------------------------------",
            Textes.T("1     toutes les écoles                 début des activités pacifiques"),
            Textes.T("8     toutes + uposatha (2 véhicules)   Tara, bouddha de Médecine"),
            Textes.T("10    Nyingma (célébré par toutes)      Gourou Rinpoché, Padmasambhava"),
            Textes.T("15    toutes, Amitabha, sojong (Gelug)  pleine lune, Amitabha, Shakyamouni"),
            Textes.T("25    Nyingma, Kagyü                    dakinis, tsog"),
            Textes.T("29    Nyingma, Kagyü, Gelug             dharmapalas, Mahakala"),
            Textes.T("30    toutes + uposatha (2 véhicules)   nouvelle lune, Shakyamouni"),
            "",
            Textes.T("(les quatre grands düchen sont communs à toutes les traditions)")
        };
    }

    public static List<string> PratiqueJourInterpretation(int jour, int anTib)
    {
        string prat = jour >= 1 && jour <= 30 ? PratiqueJour[jour - 1] : "—";
        var l = new List<string>
        {
            string.Format(Textes.T("Année tibétaine {0} ({1} de {2})"), anTib,
                Textes.T(Calcul.AnimauxTib[(((anTib - 4) % 12) + 12) % 12]),
                Textes.T(Calcul.ElementsTib[Calcul.ElementAnneeTib(anTib)])),
            string.Format(Textes.T("Jour lunaire {0} : {1}"), jour, Textes.T(prat)),
        };
        string eco = EcolesDuJour(jour);
        if (eco != "") l.Add(Textes.T("Écoles : ") + eco);
        l.Add("");
        l.AddRange(SectionsEcoles());
        l.AddRange(new List<string>
        {
            Textes.T("Journées de pratique du mois lunaire :"),
            Textes.T("  8e jour  : Tara (Drolma) et bouddha de Médecine — santé, compassion"),
            Textes.T("  10e jour : Gourou Rinpoché (Padmasambhava) — journée du gourou,"),
            Textes.T("             sadhanas du maître, tantras du père"),
            Textes.T("  15e jour : pleine lune — Amitabha (4 écoles), Shakyamouni,"),
            Textes.T("             les grands festivals (düchen) tombent un 15e jour"),
            Textes.T("  25e jour : dakinis (khandro, Yeshe Tsogyal) — tantras de la mère,"),
            Textes.T("             offrande du tsog"),
            Textes.T("  29e jour : dharmapalas (Mahakala, Palden Lhamo) — protection,"),
            Textes.T("             offrandes aux gardiens, nettoyage"),
            Textes.T("  30e jour : nouvelle lune — Shakyamouni, dédicace des mérites"),
            Textes.T("             du mois écoulé, activités d'abandon"),
            "",
            Textes.T("Les quatre grands düchen de l'année :"),
            Textes.T("  Chotrul Düchen  — 15e jour du 1er mois"),
            Textes.T("  Saga Dawa       — 15e jour du 4e mois"),
            Textes.T("  Chökor Düchen   — 4e jour du 6e mois"),
            Textes.T("  Lhabab Düchen   — 22e jour du 9e mois"),
            "",
            Textes.T("(jours doubles et jours omis du calendrier tibétain : la"),
            Textes.T(" correspondance avec le calendrier civil peut décaler d'un"),
            Textes.T(" jour — se référer au jour lunaire affiché sur la carte)")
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
            string.Format(Textes.T("Calendrier des pratiques bouddhistes — {0:00}/{1}"), mois, annee),
            Textes.T("(journee tibetaine de 5 h a 5 h ; jours doubles et jours"),
            Textes.T(" omis du calendrier tibetain indiques entre parentheses)"),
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
                string occ = d.MoisBissextile ? Textes.T("mois double (1re occurrence)")
                           : (d.Occurrence == 2 ? Textes.T("2e occurrence") : "");
                attente = new List<string>
                {
                    string.Format(Textes.T("Mois tibétain {0} ({1} de {2}{3}) — année tibétaine {4} ({5} de {6})"),
                        d.Mois, Textes.T(Calcul.AnimauxTib[animal]), Textes.T(Calcul.ElementsTib[elem]),
                        occ == "" ? "" : ", " + occ, d.Annee,
                        Textes.T(Calcul.AnimauxTib[(((d.Annee - 4) % 12) + 12) % 12]),
                        Textes.T(Calcul.ElementsTib[Calcul.ElementAnneeTib(d.Annee)])),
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
            string flag = d.JourDouble ? Textes.T(" (jour double)")
                        : (d.JourPrecedentOmis ? Textes.T(" (jour précédent omis)") : "");
            string eco = EcolesDuJour(d.Jour);
            l.Add(string.Format(Textes.T("{0:00}/{1:00}  *  jour lunaire {2}{3} : {4}{5}"),
                j, mois, d.Jour, flag, Textes.T(prat),
                eco == "" ? "" : "  — " + eco));
        }
        if (attente.Count > 0)
            l.Add(Textes.T("(aucune journée de pratique sur ce mois civil)"));
        l.AddRange(SectionsEcoles());
        l.Add("");
        l.Add(Textes.T("* journée de pratique : 8e Tara/Médecine, 10e Gourou"));
        l.Add(Textes.T("  Rinpoché, 15e pleine lune, 25e dakinis, 29e dharmapalas,"));
        l.Add(Textes.T("  30e nouvelle lune"));
        return l;
    }
}
