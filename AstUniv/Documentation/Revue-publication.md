# Grille de relecture avant publication open source — AstUniv programme (B09)
Grille validée par Guy le 2027-01-01. Cases cochées le 2027-01-01 après vérifications (rescan B08 frais : 0 clé privée, 0 secret réel ; contenus restreints absents du code ; build isolé 0 erreur ; test visuel Guy concluant). La case B5 et le bloc E restent ouverts. Chaque action nécessite son feu vert.

## A. Sécurité & données personnelles
- [x] Scan secrets relancé sur le périmètre exact à publier (clés privées, tokens, mots de passe en dur, connection strings). Rescan du 2027-01-01 sur les 100 fichiers suivis : 0 clé privée, 0 secret réel (occurrences = faux positifs documentés dans le rapport B08).
- [x] Aucun chemin utilisateur réel dans les fichiers publiés (scan B08 + vérification docs par script du 2027-01-01 : uniquement des variables `%LOCALAPPDATA%` génériques). `README-LOCAL.md`, qui contient un chemin local réel (disque E:), est **exclu du périmètre public**.
- [x] Aucune donnée personnelle : pas de `.db`, `preferences.json`, contenu AppData dans le périmètre (`.gitignore` les exclut ; liste vérifiée — seul `Preferences.cs`, du code, est suivi).
- [x] Pas d'email personnel dans les fichiers du projet (seul un email upstream dans `sefstars.txt`, fichier de données Swiss Ephemeris conservé tel quel pour préserver le hash de validation du payload).
- [x] `.vs/`, `bin/`, `obj/` exclus (gitignore + contrôle de la liste : seul `.vs/` reste non suivi sur disque).

## B. Licences & attributions
- [x] `LICENSE` AGPL-3.0 à la racine, texte officiel verbatim (sha256 `0d96a4ff…abcb0`, téléchargé de gnu.org le 2027-01-01).
- [x] `NOTICE.md` à jour : §1 Swiss Ephemeris (version 2.10.04, sha256 du zip source, offre de source AGPL, décision « garder les DLL »), §2 SQLite/NuGet, §3 CDS Verbunt & van Gent (2012), §4 droits images confirmés par Guy.
- [x] `NOTICE-SWISS-EPHEMERIS.txt` et `LICENSE-SourceGear.sqlite3.txt` présents et copiés à côté de l'exe (vérifié dans les sorties du build isolé du 2027-01-01).
- [x] Aucun contenu tiers restreint (Janduz, aztèque, Sabian, tonalpohualli) dans le code et les textes — grep de confirmation du 2027-01-01 : 0 occurrence dans les `.cs`/`.txt` ; retraits validés précédemment.
- [x] Crédits de l'application (`AideForm.cs` §20) mis à jour **avant** le commit initial public (option A validée par Guy) : « AstUniv est distribué sous GNU AGPLv3… Copyright (C) 2027 Guy Ilczyn », renvoi à LICENSE/NOTICE.md et aux notices copiées à côté de l'exe (commit local 5561981, rebuild isolé 0 erreur, LICENSE + NOTICE.md bien copiés à côté de l'exe, crédits visibles au test visuel du clone).

## C. Cohérence documentaire
- [x] `README.md` à jour (build, licence, source Swiss Ephemeris, structure du dépôt) — ajouté le 2027-01-01 (commit f32c1c4).
- [x] `LISEZMOI.md` sans référence à l'arborescence du dépôt privé ni à des chemins de disque anciens (ligne 12 corrigée et ligne 29 généralisée le 2027-01-01 ; reste revérifié par script).
- [x] `Documentation/ManuelUtilisateur.md` : vérifié par script le 2027-01-01 — aucune référence à l'arborescence privée ni chemin local réel (uniquement des `%LOCALAPPDATA%` génériques).
- [x] `README-LOCAL.md` bien exclu du périmètre public (copie du build de vérification : 99 fichiers, sans lui).

## D. Build & tests de vérification
- [x] Build from scratch sur une copie propre du périmètre : `dotnet build AstUniv.sln -m:1` → 0 erreur, 2 avertissements CS1690 préexistants (build isolé du 2027-01-01, copie 99/99 fichiers hash-identiques).
- [x] DLL `bin` = `obj` (hashs identiques vérifiés sur les builds isolés ; note : les hashs de DLL ne sont pas comparables entre répertoires différents — chemin PDB embarqué et ordre des ressources — les critères retenus sont sources hash-identiques + build 0 erreur + bin=obj + sorties présentes).
- [x] Test visuel de l'exe produit par Guy le 2027-01-01 : « tous les tests sont concluants » (fenêtres, roue, concentration, petits écrans).
- [x] F1 ouvre le mode d'emploi en ligne ; menu Aide hors ligne ouvre le guide intégré (inclus dans le test visuel Guy du 2027-01-01).
- [x] `.gitattributes` à la racine protège les octets du payload et des binaires au clone (`AstUniv/EphePayload/* -text`, `*.dll`/`*.png`/`*.ico`/`*.se1 -text`) — ajouté le 2027-01-01 après l'incident « Taille inattendue du manifeste » sur le clone public (checkout autocrlf=true) ; vérifié par re-clone : manifeste 1215 octets, 0 CR, sha `34faae3f…` = PayloadId, 6/6 fichiers critiques octet-identiques.

## E. Publication (phase 4 — feu vert séparé requis)
- [x] Dépôt public créé à historique propre : **https://github.com/Guy81toulouse/AstUniv** — commit initial `4fb6673` (racine unique) puis correctifs `f2e4ccc` (.gitattributes) et `9f4c74e` (grille) ; 100 fichiers = suivis Git moins `README-LOCAL.md`, `.gitattributes` inclus, avec `LICENSE`, `NOTICE.md`, `README.md` et cette grille ; DLL swedll documentées. Créé le 2027-01-01 avec le feu vert de Guy (nom « AstUniv »).
- [x] **NI** Astro2026 rendu public (toujours privé), **NI** historique local poussé tel quel : le dépôt public a été construit par copie de fichiers dans un dépôt neuf (commit racine puis correctifs snapshot), jamais par push de l'historique local.
- [x] Vérifications post-publication faites le 2027-01-01 : arbre distant = 100 blobs dont 99/99 hashs identiques au local (+ `.gitattributes`), `LICENSE`/`NOTICE.md`/`README.md`/grille présents, scan des noms de chemins = 0 sensible, build après clone 0 erreur (DLL bin=obj), manifeste du clone octet-exact après correctif `.gitattributes` (1215 octets, 0 CR, sha `34faae3f…` = PayloadId, 6/6 fichiers critiques identiques), **test visuel Guy concluant** sur l'exe du clone corrigé.
