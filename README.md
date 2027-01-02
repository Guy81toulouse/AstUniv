# AstUniv

Logiciel d'astrologie **occidentale, védique, chinoise et tibétaine** — application Windows (Windows Forms, .NET 10, 64 bits), portage du code d'origine écrit en Borland C++Builder 5.

- Site du projet : https://astuniv.org/
- Licence : **GNU Affero General Public License v3** (texte complet dans `LICENSE`) — Copyright (C) 2027 Guy Ilczyn
- Attributions des composants tiers : voir `NOTICE.md`

## Fonctionnalités
- Quatre traditions dans une même application : thème, roue, domifications, concentration planétaire, correspondances chinoises (Ba Zi) et tibétaines.
- Calculs astronomiques par **Swiss Ephemeris**, avec payload d'éphémérides embarqué (`AstUniv/EphePayload/`, plage 1500–2501 ; empreintes dans `payload.manifest`).
- Base de travail **SQLite** `AstUnivDB.db` (même structure que l'application d'origine).
- Aide : la touche **F1** ouvre le mode d'emploi en ligne sur astuniv.org ; le menu **Aide hors ligne** ouvre le guide intégré (sommaire cliquable, crédits et licences au §20).
- **Interface anglaise (depuis 1.6.0)** : langue sélectionnable dans les préférences ; menus, fenêtres, fiches et aide intégrée traduits en anglais, et F1 ouvre alors le mode d'emploi en ligne en anglais.
- **Aucun texte d'interprétation tiers n'est distribué** : des emplacements sont prévus pour vos textes personnels (mécanisme décrit dans `AstUniv/Textes/Chinois/LIRE-MOI.txt`).

## Compiler
Prérequis : **.NET 10 SDK** (projet `net10.0-windows`, Windows Forms).

```bash
dotnet build AstUniv.sln
```

Ou ouvrez `AstUniv.sln` dans Visual Studio 2026 (charge de travail « Développement de bureau .NET ») puis F5. Le projet déclare `EnableWindowsTargeting` : la compilation est possible hors Windows (CI), l'exécution reste Windows.

Les binaires Swiss Ephemeris (`AstUniv/swedll32.dll`, `AstUniv/swedll64.dll`) sont **inclus dans ce dépôt** : build et exécution fonctionnent directement après clonage.

## Données utilisateur
Tout est stocké dans `%LOCALAPPDATA%\AstUniv` : base `AstUnivDB.db`, préférences `astuniv-preference.json`, données éphémérides extraites `ephe\<empreinte-du-lot>`. L'ancien fichier `%APPDATA%\Astro2026\preferences.json` n'est ni lu ni importé. Les calculs fonctionnent hors ligne.

## Swiss Ephemeris — source et licence
- Version distribuée : **2.10.04** ; binaires inclus dans ce dépôt (décision du projet).
- Notice officielle préservée intégralement : `AstUniv/NOTICE-SWISS-EPHEMERIS.txt` (copiée à côté de l'exe).
- Source upstream : https://www.astro.com/swisseph/ — le zip source exact est identifié par son sha256 dans `AstUniv/EphePayload/payload.manifest` (`source-zip-sha256`).
- **Offre de source (AGPLv3)** : le source correspondant aux binaires est disponible auprès du projet sur simple demande.
- AstUniv retient la **branche AGPL** de la double licence Swiss Ephemeris (AGPL / Professional).

## Structure du dépôt
- `AstUniv/` — sources C# (WinForms), payload d'éphémérides, images, textes
- `AstUniv/Documentation/ManuelUtilisateur.md` — manuel utilisateur
- `LICENSE` — texte AGPLv3 complet ; `NOTICE.md` — attributions et licences tierces
- `LISEZMOI.md` — notes de développement (historique du portage C++)

## Contribuer
Les contributions sont bienvenues, sous la même licence **AGPLv3**. Ouvrez une issue ou une pull request. Droits des images et textes embarqués : voir `NOTICE.md` §4.
