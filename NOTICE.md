# NOTICE — AstUniv

AstUniv est distribué sous **GNU Affero General Public License v3** (texte complet dans `LICENSE`).
Concepteur et développeur : **Guy Ilczyn**. Code adapté et complété sur la base du code écrit avec Borland C++Builder 5.0.

## 1. Swiss Ephemeris — moteur de calcul astronomique
- Binaires `swedll32.dll` / `swedll64.dll` et données `EphePayload/*.se1`, `EphePayload/sefstars.txt`.
- Copyright (C) 1997–2021 Astrodienst AG, Suisse. Auteurs : Dieter Koch et Alois Treindl.
- Double licence AGPL / Swiss Ephemeris Professional ; **AstUniv retient la branche AGPL**.
- Notice officielle préservée intégralement : `AstUniv/NOTICE-SWISS-EPHEMERIS.txt` (copiée à côté de l'exe).
- Version distribuée : **2.10.04** (voir `EphePayload/payload.manifest`, plage 1500–2501).
- Source correspondant : Swiss Ephemeris sur https://www.astro.com/swisseph/ — le zip source exact est identifié par son empreinte dans `payload.manifest` (`source-zip-sha256` = `eda77fed777bcb79edff7c2acbaf96b4b0af569590d645f007a36d5c11cdb10d`).
- **Offre de source (AGPLv3)** : le source correspondant aux binaires `swedll32.dll` / `swedll64.dll` est disponible auprès du projet sur simple demande, en plus de la source upstream publique ci-dessus.
- Décision du 2027-01-01 (Guy) : les binaires `swedll32.dll` / `swedll64.dll` **restent dans le dépôt public** avec cette documentation.

## 2. SQLite et dépendances .NET
- SQLite est dans le **domaine public** — https://sqlite.org/copyright.html (fichier `AstUniv/LICENSE-SourceGear.sqlite3.txt`, copié à côté de l'exe).
- Dépendances NuGet : Microsoft.Data.Sqlite 10.0.0 (MIT), SQLitePCLRaw.bundle_e_sqlite3 3.0.1 (Apache-2.0/MIT), SourceGear.sqlite3 3.50.4.5.

## 3. Données d'étoiles et constellations
- `ConstellationsZodiacales.cs` : source astronomique **Verbunt & van Gent (2012), CDS J/A+A/544/A31** ; polylignes schématiques déduites des descriptions du catalogue, pas les frontières officielles.
- `sefstars.txt` : données d'étoiles fixes Swiss Ephemeris (voir §1).

## 4. Images et textes embarqués — droits confirmés
- Images : `ImagesAnimaux/animal_*.png` (12 animaux), `ImagesElements/*.png` (5 éléments), `ImagesParkhas/*.png` (8 parkhas), `ImagesMewas/*.png` (9 mewas), `ImagesTibet/sipaho-fond.png` (fond sipa ho, 992×992) et l'icône `astrologie.ico`.
- Textes : aucun texte tiers distribué ; le programme propose des emplacements pour textes personnels (mécanisme décrit dans `Textes/Chinois/LIRE-MOI.txt`).
- **Droits confirmés par Guy Ilczyn le 2027-01-01 : auteur ou titulaire des droits de publication de l'ensemble de ces images sous AGPLv3** (tous les groupes confirmés).
