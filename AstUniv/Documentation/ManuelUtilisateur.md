# AstUniv — Manuel de l'utilisateur du programme

*Portage de l'application Borland C++Builder 5 — Swiss Ephemeris — base AstUnivDB.db*

---

## 1. Présentation

AstUniv est un logiciel d'astrologie occidentale qui réunit, dans une même application, quatre traditions :

- **l'astrologie occidentale** (thème natal, révolutions, transits, directions, synastrie, signature planétaire, harmoniques) ;
- **l'astrologie tibétaine** (carte carrée, Losar, Mewa, Parkha, demeures lunaires) ;
- **l'astrologie védique** (Jyotish : thème sidéral, nakshatras, vargas, périodes Vimshottari) ;
- **l'astrologie chinoise** (Ba Zi : 4 piliers, cycle sexagésimal, 28 demeures lunaires, Yi King).

Les positions sont calculées avec la **Swiss Ephemeris** (précision de référence), en 64 bits. Les thèmes sont enregistrés dans une base SQLite (`AstUnivDB.db`), placée dans `%LOCALAPPDATA%\AstUniv`. L'aide en ligne, ouverte à tout instant par la touche **F1** (menu **Aide en ligne...**), présente chaque fonction sur astuniv.org ; l'aide hors ligne (menu **Aide hors ligne...**) la résume ; le présent manuel explique tout, pas à pas.

---

## 2. Installation et premier lancement

- Double-cliquez sur `AstUniv.exe` (ou installez l'application avec l'installeur Inno Setup, qui demande des droits d'administrateur).
- La base de travail est `%LOCALAPPDATA%\AstUniv\AstUnivDB.db`. Si elle est absente, le programme propose de créer une base vide dans ce dossier ou de quitter ; il ne recherche, ne recopie et n'ouvre aucune ancienne base ou base externe. Si une base apparaît pendant la demande, elle est conservée sans être écrasée et le programme se ferme. Une copie de sécurité nommée `AstUnivDB - Copie.db` est créée ou renouvelée dans le même dossier au démarrage et lors de la sauvegarde manuelle ; elle n'est jamais restaurée automatiquement.
- L'icône `astrologie.ico` orne la fenêtre principale et toutes les fenêtres du programme.

### La sauvegarde

Le menu principal propose **Sauvegarder la base...** : il crée ou renouvelle `AstUnivDB - Copie.db` dans `%LOCALAPPDATA%\AstUniv`. Cette copie locale ne remplace pas une sauvegarde externe : conservez régulièrement une copie de `AstUnivDB.db` hors de ce dossier, par exemple sur une clé USB. La base contient tous vos thèmes et lieux.

---

## 3. Créer et gérer un thème

La fenêtre principale (à gauche) affiche la liste des thèmes enregistrés ; à droite, le panneau de saisie.

### Créer un nouveau thème

1. Remplissez le **nom**, le **sexe** (né/née), la **date de naissance**, l'**heure** de naissance.
2. Saisissez la **ville de naissance** ou cherchez-la en ligne (voir ci-dessous) : les coordonnées (latitude, longitude) sont alors enregistrées **avec le thème**, qui devient autonome.
3. Renseignez le **méridien civil** (décalage horaire de l'heure légale par rapport à Greenwich, **est positif** : Paris = +1, New York = −5) et cochez la case **Heure d'été** si l'heure de naissance était l'heure d'été.
4. Cliquez sur **Enregistrer** pour ajouter le thème à la base, puis sur **Afficher** pour dessiner la roue.

### Rechercher le lieu en ligne

Le bouton **Rechercher le lieu en ligne...** interroge OpenStreetMap (Nominatim, gratuit et sans clé) :

- tapez un nom de lieu (« Toulouse », « 31000 », « Kyoto ») et validez par Entrée ;
- choisissez un résultat : latitude, longitude et **fuseau horaire IANA** (ex. `Europe/Paris`) sont récupérés ;
- si la date de naissance est déjà renseignée, le programme **remplit automatiquement le méridien civil et la case Heure d'été** pour cette date historique (fuseau + TimeZoneInfo) ;
- **vérifiez toujours ces deux données** : le calcul automatique est une aide, pas une vérité absolue (certains régimes historiques sont complexes) ;
- le méridien **0.0 est une valeur valide** (Greenwich, Lomé, Accra...) : ne le considérez jamais comme vide.

### Modifier ou supprimer un thème

Choisissez un thème dans la liste : ses champs se remplissent. Modifiez puis **Enregistrer** ; le bouton **Supprimer** efface le thème (après confirmation).

### La table des lieux

L'onglet **Table** de la fenêtre principale affiche la table des thèmes enregistrés, consultable et imprimable ; fermer l'onglet ramène à la fenêtre initiale. Les lieux enregistrés (carnet d'adresses) restent disponibles pour préremplir les coordonnées.

---

## 4. Lire la roue du thème

La fenêtre du thème dessine la roue classique :

- **l'anneau extérieur** porte les 12 signes, colorés selon les couleurs choisies dans les préférences (feu : rouge/orange, terre : vert/brun, air : jaune/cyan, eau : bleu/violet) ;
- **le cercle des maisons** dépend du système de domification choisi (Placidus par défaut) ; les cuspides sont numérotées 1 à 12, l'ASC à gauche, le MC en haut ;
- **les planètes** sont placées à leur longitude, avec leur glyphe, leur degré et le signe ; un **(R)** signale une rétrogradation ;
- **les aspects** relient les planètes : trait plein rouge pour les durs (carré, opposition), bleu pour les souples (sextile, trigone), jaune/doré pour la conjonction ; les aspects mineurs, s'ils sont activés, sont en pointillés ;
- la **règle des 4°** : une planète placée à moins de 4° après une cuspide est considérée comme dans la maison suivante (convention classique) ;
- **hémisphère sud** : si la latitude de naissance est australe, l'option *Inverser les signes (hémisphère sud)* des préférences affiche les signes en miroir (Bélier ↔ Balance...) pour que les saisons correspondent ; les positions calculées restent les longitudes réelles.

Survolez ou cliquez : la roue réagit à la souris (voir les deux chapitres suivants).

---

## 5. Clic gauche : allumer la roue

Le clic gauche **allume** un élément et met en évidence tout ce qui s'y rapporte ; un second clic éteint.

- **clic sur une planète** : ses aspects majeurs, les maîtres de son signe, et les aspects de ces maîtres s'allument ;
- **clic sur un signe** : le signe, ses maîtres, leurs aspects et les planètes du signe s'allument ;
- **clic sur une cuspide** : le signe de la cuspide, les planètes du **secteur** (avec la règle des 4°), les corps à **moins de 10° de la cuspide** (de part et d'autre), les maîtres et leurs aspects s'allument ; les maîtres sont allumés sans leurs signes.

C'est le moyen le plus rapide de lire une roue : allumez le Soleil, regardez qui le rejoint, éteignez, passez à la Lune...

---

## 6. Clic droit : les correspondances

Le clic droit ouvre un menu contextuel. Sur un **signe** ou un **corps** de la roue, il propose l'**arbre des correspondances** : la chaîne complète des dispositants (le maître du signe, le maître du maître, jusqu'au domicile final), avec leurs aspects. Le bouton **Copier tout** copie l'arbre en texte, collable dans Word ou le Bloc-notes.

Le menu contextuel donne accès à **Signature planétaire...**.

---

## 7. Le menu Occidental

### Révolutions

- **Révolution solaire...** : le thème du retour du Soleil sur sa position natale, pour une année choisie ; le dialogue demande l'année et le lieu de domification.
- **Révolution solaire (Don Neroman)...** : variante française, l'année suffit.
- **Révolution lunaire...** : retour de la Lune, mois par mois, pour l'année choisie.

### Positions actuelles

Dessine les planètes du jour en rouge-marron sur le pourtour du thème natal ; la date se modifie avec le calendrier. Pratique pour repérer d'un coup d'œil les transits lents sur le thème.

### Transits annuels

Frise de l'année : trajectoires des planètes lentes (Mars à Pluton, plus Lilith si activée) sur le zodiaque, avec sous-menu pour ne garder qu'une planète. Les périodes rétrogrades apparaissent comme des boucles.

### Tableau des aspects

Grille de tous les aspects du thème, avec les orbes, dans les couleurs conventionnelles (jaune : conjonction, bleu : harmoniques, rouge : dissonants).

### Aspects datés du ciel

Calendrier des aspects **exacts** entre planètes en mouvement (transits), avec date **et heure** — l'outil des prévisions.

### Directions symboliques

Une position du thème progresse d'un degré par an (choix du corps à diriger et de l'élément de progression) ; les résultats s'affichent en fenêtre copiable.

### Thème composé et synastrie

- **Thème composé...** : fusionne deux thèmes (milieu des longitudes) — le thème « du couple ».
- **Synastrie...** : superpose deux thèmes et liste leurs aspects croisés (compatibilité).

Dans les deux cas, choisissez le second thème dans la liste.

### Signature planétaire

Classe les corps du thème par score selon un barème en 15 règles :

| Règle | Points |
|---|---|
| angulaire à 5° de l'ASC ou du MC | 10 |
| angulaire de 6 à 10° | 8 |
| en maison 1 ou 10 hors angularité | 5 |
| maître de I ou du signe solaire | 8 |
| conjointe au Soleil (orbe 10°) | 5 |
| conjointe à la Lune (orbe 10°) | 3 |
| conjointe aux maîtres Asc/Solaire (orbe 10°) | 3 |
| maître du signe des maîtres Asc/Solaire | 1 |
| en domicile | 2 |
| en exaltation | 1 |
| maître d'un signe contenant des planètes (par planète) | 1 |
| maître du signe de la Lune | 2 |
| encadrée par deux voisines de même élément | 1 |
| en aspect avec Soleil, Lune, maîtres Asc/Solaire (par aspect) | 1 |
| en sympathie avec un secteur | 1 |

L'exil (−2) et la chute (−3) sont déduits. La fenêtre affiche le classement, copiable, et la répartition par élément (Feu/Terre/Air/Eau). Les corps pris en compte : les 10 planètes, le nœud nord, plus Lilith, les astéroïdes et les étoiles fixes selon les préférences.

### Harmoniques

Astrologie harmonique (John Addey) : chaque longitude est multipliée par **n** (modulo 360). Choisissez n de 2 à 36 : la roue harmonique se redessine (0° Bélier à gauche, sans maisons), les aspects majeurs sont tracés (jaune : conjonction, bleu : harmoniques, rouge : dissonants) et la fiche copiable donne positions et aspects. Deux corps sans aspect dans le thème peuvent se révéler conjoints en D4, D5 ou D7...

---

## 8. Le menu Tibétain

### Thème tibétain

Carte carrée traditionnelle : **année tibétaine** (élément + animal, décalage du Losar d'environ +18 jours sur le nouvel an chinois), **Mewa** (neuf carrés magiques), **Parkha** (huit trigrammes), les 12 animaux illustrés. La carte tourne dans le sens horaire avec la souris en haut.

### Demeures lunaires (nakshatras)

Fiche texte des **27 demeures lunaires** : seigneur Vimshottari, divinité présidante et symbole ; interprétation non incluse, avis neutre affiché. Copiable et imprimable.

---

## 9. Le menu Védique

### Thème védique (Jyotish)

Fiche complète en **zodiaque sidéral Lahiri** (ayanamsa affiché) :

- **les grahas** (planètes, nœuds) avec signe, degré, nakshatra, pada, signe du **Navamsa (D9)** et **bhava** (maison = signe entier compté depuis l'Ascendant sidéral) ;
- le **nakshatra de la Lune** détaillé (divinité et symbole) ; interprétation non incluse dans la version open source ;
- les **vargas** (divisions du signe) : D2 Hora (ressources), D3 Drekkana (fratrie), D4 Chaturthamsa (fortune, biens), D7 Saptamsa (enfants, création), D9 Navamsa, D10 Dasamsa (carrière), D12 Dwadasamsa (parents, lignée) ;
- les **périodes Vimshottari Dasha** (cycle de 120 ans) : mahadashas puis antardashas de la période en cours à la naissance, avec dates ;
- le **navamsa D9 dessiné** en style sud-indien (grille fixe des 12 signes) ;
- la table des 27 demeures avec celles du thème marquées d'une étoile.

Seuls les neuf astres du Jyotish sont affichés : Soleil à Saturne, Rahu et Ketu. Uranus, Neptune et Pluton ne sont pas affichés dans cette fenêtre, et les nœuds lunaires ne portent pas de marque « R ».

---

## 10. Le menu Chinois

**Thème chinois (Ba Zi)** : roue circulaire des 12 animaux, 4 piliers du destin (année, mois, jour, heure), cycle sexagésimal et interactions des cinq agents. La fiche comprend aussi les 28 demeures lunaires (xiu) et l'hexagramme natal du Yi King ; interprétations non incluses.

---

## 11. Le menu Outils

- **Exporter l'image (PNG)...** : enregistre la roue en image (pour un document, un courriel).

---

## 12. La fenêtre principale

- **Thème mondial...** : pour une année donnée, chemin annuel des planètes lentes tracé sur la roue zodiacale (sans couleurs de fond, 0° Bélier à gauche) ; clic sur le glyphe de fin d'une piste : aspects exacts avec dates. La boucle annuelle s'arrête au 31 décembre : 365 échantillons pour une année non bissextile, 366 pour une année bissextile.
- **Concentration planétaire...** : frise de l'indice de concentration des corps cochés, graduée de 0 à 100. Le calcul repère le plus grand vide angulaire `G` entre leurs longitudes, y compris au passage de 0°. Le plus petit arc `A` qui les contient tous vaut `360° − G`, et l'indice vaut `I = 100 × G / 360`. Plus l'indice est élevé, plus l'arc occupé est petit : sans lissage, `A = 360° × (1 − I/100)` et un indice de 91,7 correspond à un arc de 30°. Le lissage (aucun, 7, 15 ou 30 jours) montre la tendance moyenne de l'indice ; pour 30 jours, la moyenne porte sur J−15 à J+14 inclus et, aux bords, seuls les jours disponibles sont moyennés. Cet indice décrit une répartition géométrique, pas une probabilité ni une gravité d'événement ; une lecture en termes de tension reste une interprétation astrologique.
- **Préférences...** : voir le chapitre suivant.
- **Sauvegarder la base...** : copie locale de sécurité (chapitre 2).
- **Aide en ligne...** (F1) : le mode d'emploi sur astuniv.org ; **Aide hors ligne...** : l'aide intégrée en 20 chapitres, dont le thème mondial (18) et la concentration planétaire (19) ; **Manuel d'astrologie en ligne...** et **Articles du blog...** : les pages correspondantes du site.
- **À propos** : version et renvoi aux crédits et licences du chapitre 20.

---

## 13. Les préférences en détail

| Préférence | Effet |
|---|---|
| **Zodiaque** | tropical, sidéral Lahiri, sidéral Fagan-Bradley |
| **Domification** | Placidus, Porphyre, Koch, Campanus, Regiomontanus, Égales (ASC), Signes entiers, Polich-Page, Morinus, Alcabitius, Vehlow, Sripati, Carter, Pullen SD, Pullen SR, Méridien, Horizon, Krusinski-Pisa-Goelzer, Signes entiers (0° Bélier), Égales (MC), Sunshine, APC |
| **Nœuds** | aucun, moyen, vrai (le nœud sud suit le nord) |
| **Lilith** | aucune, moyenne, vraie |
| **Astéroïdes** | Cérès, Pallas, Junon, Vesta (+ Chiron) |
| **Étoiles fixes** | liste modifiable (Aldebaran, Regulus, Antares, Spica, Sirius, Vega par défaut) ; le catalogue `sefstars.txt` est fourni dans le payload et extrait dans le dossier local versionné |
| **Aspects mineurs** | trace les aspects mineurs en pointillés |
| **Orbes des aspects** | bouton « Régler... » : orbe maximal de chaque aspect (valeurs du BCB5 par défaut) ; s'applique aux aspects nataux (roue, tableau, signature) |
| **Taille des glyphes** | 8 à 40 points |
| **Couleurs des signes** | 12 couleurs cliquables |
| **Couleur d'allumage** | couleur du surlignage au clic gauche |
| **Inverser les signes (hémisphère sud)** | affichage en miroir pour une naissance australe |

Les préférences sont enregistrées automatiquement dans `%LOCALAPPDATA%\AstUniv\astuniv-preference.json`. Si ce fichier est absent, les valeurs par défaut locales sont créées. L'ancien fichier `%APPDATA%\Astro2026\preferences.json` n'est ni lu, ni importé, ni effacé ; aucune migration automatique n'est effectuée.

---

## 14. L'impression

Chaque fenêtre de texte (signature, directions, fiches...) et la plupart des fenêtres graphiques proposent **Imprimer...** ; le raccourci **Ctrl+P** fonctionne partout. L'impression passe par l'aperçu de Windows : choisissez « Microsoft Print to PDF » pour obtenir un PDF de n'importe quelle fenêtre.

---

## 15. La base de données

- `%LOCALAPPDATA%\AstUniv\AstUnivDB.db` : base de travail contenant les thèmes et les lieux.
- `%LOCALAPPDATA%\AstUniv\AstUnivDB - Copie.db` : copie de sécurité créée ou renouvelée au démarrage et par **Sauvegarder la base...** ; elle n'est jamais restaurée automatiquement.
- `%LOCALAPPDATA%\AstUniv\astuniv-preference.json` : préférences locales de l'application.
- `%LOCALAPPDATA%\AstUniv\ephe\<empreinte-du-lot>` : données Swiss Ephemeris extraites et vérifiées au démarrage.
- Le programme ne recherche ni ne recopie une ancienne base. Une base existante est ouverte sans être remplacée par une ancienne base ; si une base apparaît pendant la demande de création, elle est conservée et le programme se ferme.
- **Restauration manuelle** : fermez AstUniv, sauvegardez d'abord le fichier `AstUnivDB.db` actuel sous un autre nom, puis copiez `AstUnivDB - Copie.db` dans le même dossier en le renommant `AstUnivDB.db`, et redémarrez. Cette opération remplace la base de travail : vérifiez que la copie correspond à la date voulue.
- **Transport sur un autre PC** : après avoir fermé AstUniv et sauvegardé la base existante de destination, copiez `AstUnivDB.db` dans `%LOCALAPPDATA%\AstUniv`. Aucun ancien fichier n'est importé automatiquement. Ce dossier étant propre à chaque ordinateur, la base et les préférences ne sont pas itinérantes.

---

## 16. Questions fréquentes

**Le programme ne démarre pas.** Vérifiez que `swedll64.dll` et `e_sqlite3.dll` sont à côté de l'exe. Si l'initialisation des éphémérides échoue, le message affiche le diagnostic et l'application se ferme avant l'ouverture de la base ou les calculs ; aucun dossier partiel n'est utilisé.

**Mon ascendant semble faux.** Vérifiez dans l'ordre : l'heure de naissance, le **méridien civil** (est +, ouest −), la case **Heure d'été** (cochée seulement si l'heure de naissance était en heure d'été). Une heure d'été en trop décale tout d'environ 30°.

**La recherche du lieu ne trouve rien.** La connexion internet est nécessaire (OpenStreetMap) ; un VPN peut la bloquer. En dernier recours, saisissez latitude et longitude à la main.

**Je ne vois pas Chiron ni les astéroïdes.** Les fichiers `seas_12.se1`, `seas_18.se1` et `seas_24.se1` sont embarqués puis extraits dans le dossier local versionné. Cochez la préférence correspondante. Hors de la plage 1500–2501, ces corps peuvent être indisponibles selon les fichiers requis et la couverture du repli Moshier.

**Les étoiles fixes n'apparaissent pas.** Le catalogue `sefstars.txt` est fourni dans le payload et extrait avec les autres fichiers ; il ne doit plus être placé manuellement. Hors 1500–2501, les étoiles fixes et les astéroïdes peuvent rester indisponibles. Pour les planètes classiques et les nœuds, le repli Moshier existant est moins précis et sa couverture diffère.

**Une fenêtre de texte paraît petite.** Tous les textes s'affichent en taille 11 et sont **copiables** (Ctrl+A puis Ctrl+C) pour être collés dans Word.

---

*Ce manuel source accompagne le développement d'AstUniv. L'aide en ligne (F1) est sur astuniv.org ; l'aide hors ligne, en 20 chapitres, est fournie avec l'application (menu Aide hors ligne...).*
