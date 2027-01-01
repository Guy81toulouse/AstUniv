# AstUniv — version C# / Windows Forms (Visual Studio 2026)

Portage complet de l'application Borland C++Builder 5 vers C# / .NET /
WinForms, **64 bits**. Astrologie occidentale, védique, tibétaine et
chinoise dans une même application, calculs Swiss Ephemeris,
base SQLite `AstUnivDB.db` (même structure que celle de l'application BCB5).

## Installation

1. **Visual Studio 2026** avec la charge de travail
   « Développement de bureau .NET » (WinForms).
2. Ouvrir `AstUniv.sln` puis **F5** (débogage) ou Ctrl+F5.
3. La base de travail est `%LOCALAPPDATA%\AstUniv\AstUnivDB.db`.
   Si elle est absente, l'application propose de créer une base vide
   dans ce dossier ou de quitter. Elle ne recherche, ne recopie et
   n'ouvre aucune ancienne base ou base externe. Une base existante
   est conservée ; les anciens fichiers ne sont pas importés.

## Swiss Ephemeris

- Le projet est compilé en **x64** ; la DLL **`swedll64.dll`**
  (Swiss Ephemeris 64 bits) est copiée automatiquement à côté de
  l'exe à la compilation.
- Neuf fichiers de données Swiss Ephemeris et le catalogue
  `sefstars.txt`, soit **dix fichiers de données au total**, sont
  embarqués dans le programme. Au démarrage, ils sont vérifiés puis
  extraits dans
  `%LOCALAPPDATA%\AstUniv\ephe\<empreinte-du-lot>`, sans utiliser
  l'ancien dossier `ephe` ni celui de l'application d'origine.
- La plage de données embarquée est **1500–2501**. Si l'initialisation
  du payload ou de la DLL échoue, un message s'affiche et l'application
  se ferme avant l'ouverture de la base ou les calculs.
- Hors de cette plage, le repli Moshier existant peut être utilisé pour
  les corps qu'il couvre : sa précision et sa couverture sont moindres,
  et Chiron, les astéroïdes ou les étoiles fixes peuvent être absents.
- Le catalogue des **étoiles fixes** `sefstars.txt` est fourni dans le
  payload et extrait avec les autres fichiers ; il n'a plus à être
  placé manuellement.

## Ce qui est fait

### Occidental
- Gestion des thèmes et des lieux (protection du méridien 0.0) ;
- thème natal : 10 planètes, maisons Placidus, ASC/MC, rétrogradations,
  aspects, **roue graphique** (ASC à gauche), liste de positions ;
- transits, directions (symboliques, secondaires, primaires),
  révolutions solaires, mi-points, dominantes, harmoniques
  (table des symboles et aspects mineurs incluses) ;
- fenêtres détachées, tableaux d'aspects, impression ;
- **heures d'été** : table IANA intégrée (France 1946-1975 et autres
  pays), dates antérieures à 1583 gérées ;
- **hémisphère sud** : inversion optionnelle des signes (`Sa()`).
- **Degrés symboliques Janduz** : fonctionnalité et textes retirés de la
  version open source. Les fichiers reproduisaient l'édition 1986 de
  M. Gabriel ; une réintroduction exige une autorisation écrite ou un
  texte original validé. La table des symboles (`SymbolesForm`) reste disponible.

### Védique
- positions sidérales (Lahiri, Fagan-Bradley), textes des signes
  personnalisables, retour mot et zoom Ctrl+molette.

### Tibétain
- calendrier Phugpa, élément/animal de l'année, du mois et du jour,
  Gyoukar ;
- **les 4 piliers (jungtsi)** avec fiche détaillée ;
- **pratiques bouddhistes** du mois (jours 8, 10, 15, 25, 29...),
  fêtes mensuelles ;
- calculs et correspondances des signes animaux, fenêtre des bag rtsis ; interprétations tierces non incluses.

### Chinois
- **roue circulaire des 12 animaux** avec les quatre éléments ;
- **les 4 piliers (Ba Zi)** : cycle sexagésimal classique, année ancrée
  à Lichun, mois jieqi, jour JDN, heure double branche ; interactions
  des cinq agents (sheng/ke, équilibre, dominant/absent) ;
- fiche imprimable avec piliers soulignés, zoom Ctrl+molette ;
- **les 28 demeures lunaires (xiu)** : position de la Lune, 4 palais,
  tables factuelles de chaque demeure ; interprétations non incluses ;
- **Yi King** : hexagramme natal (trigramme supérieur = pilier du Jour,
  inférieur = pilier de l'Heure, branches via les 24 montagnes du Luo
  Pan) et **fenêtre de tirage** ; interprétations non incluses.

### Commun
- **textes personnalisables** dans le dossier `Textes\` :
  `Textes\Chinois\Animaux.txt`, `Xiu.txt`, `Hexagrammes.txt`... —
  format `[clé]` puis texte ; le fichier personnel prime article par
  article. Pour les interprétations retirées, un avis neutre s'affiche
  en l'absence de texte personnel ; les tables factuelles restent intégrées ;
- fenêtres de textes **modifiables** (zoom Ctrl+molette 7-22 pts),
  impression Ctrl+P ;
- manuels PDF/MD/HTML accessibles depuis le menu Aide.

## Distribution

Voir `installateur\LIRE-MOI.txt` à la racine du dépôt : installeur
Inno Setup tout inclus (le .NET est embarqué), base préservée lors
des mises à jour. L'ancien dossier `Distribution` est historique et
ne décrit plus l'installeur actuel.

## Préférences (menu Préférences...)

- **Zodiaque** : tropical, ou sidéral (Lahiri / Fagan-Bradley) —
  l'ayanamsa est retranchée de toutes les longitudes.
- **Nœuds lunaires** : aucun / moyen / vrai ; **Lilith** (Lune noire
  moyenne) ; **astéroïdes** (Cérès, Pallas, Junon, Vesta) ; **étoiles
  fixes** (noms séparés par des virgules, ex. Aldebaran, Regulus,
  Antares, Spica, Sirius, Vega).
- **Couleurs des signes** : un clic sur chaque case ouvre la palette ;
  bouton « Couleurs par défaut » pour revenir aux pastels par élément.
- **Hémisphère sud** : inversion des signes pour les thèmes calculés
  au-dessous de l'équateur.
- Les préférences sont enregistrées dans
  `%LOCALAPPDATA%\AstUniv\astuniv-preference.json`. Si ce fichier est
  absent, les valeurs par défaut locales sont créées. L'ancien fichier
  `%APPDATA%\Astro2026\preferences.json` n'est ni lu, ni importé, ni
  effacé.
- Roue : l'**Ascendant est à l'horizontale, à gauche** (position 9 h) ;
  toute la roue tourne avec lui.

## À venir

- table des heures d'été des autres pays (cas de la Suisse à revoir) ;
- traduction anglaise (programme et site) ;
- portage **Mac via Avalonia**.

## Remarques

- Si Visual Studio signale que le SDK `net10.0-windows` est absent,
  remplacez dans `AstUniv.csproj` la ligne
  `<TargetFramework>net10.0-windows</TargetFramework>`
  par `<TargetFramework>net8.0-windows</TargetFramework>`.
- Licence Swiss Ephemeris : AGPL (usage personnel et logiciel libre OK).
- L'application BCB5 et ses anciens fichiers restent inchangés :
  AstUniv ne les importe plus automatiquement. Pour transporter les
  thèmes, fermez AstUniv, sauvegardez la base de destination, puis
  copiez manuellement `AstUnivDB.db` dans `%LOCALAPPDATA%\AstUniv`.
  La copie `AstUnivDB - Copie.db` n'est jamais restaurée automatiquement.
