; Script Inno Setup pour AstUniv — version publique open source (AGPLv3).
;
; Il fabrique UN installateur 64 bits (le projet AstUniv est desormais
; compile en x64 uniquement). L'application cree sa base de donnees vide
; au premier lancement : AUCUNE base n'est incluse dans l'installateur.
;
; Prerequis : le dossier sortie\x64 doit exister (produit par construire.bat,
; qui lance aussi ce script).

#define MaVersion "1.5.0"

[Setup]
; Identifiant unique et immuable du programme (ne jamais changer) :
; conserve tel quel depuis la version 1.4.1 pour que les mises a jour
; s'installent par-dessus une installation existante.
AppId={{D4C1F8A2-6E39-4B57-9A20-C7F1B3D8E5A4}}
AppName=AstUniv
AppVersion={#MaVersion}
AppPublisher=AstUniv
UninstallDisplayName=AstUniv
; Mise a jour : relancer un installateur plus recent remplace le programme,
; sans jamais toucher aux donnees du profil (%LOCALAPPDATA%\AstUniv).
DefaultDirName={autopf}\AstUniv
DefaultGroupName=AstUniv
OutputDir=.
OutputBaseFilename=AstUniv-Setup-{#MaVersion}
SetupIconFile=..\AstUniv\astrologie.ico
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
; Sur un Windows 64 bits, {autopf} vaut "Program Files" (64 bits).
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=admin

[Languages]
Name: "french"; MessagesFile: "compiler:Languages\French.isl"

[Tasks]
Name: "desktopicon"; \
    Description: "Créer une icône sur le &bureau"; \
    GroupDescription: "Raccourcis :"

[Files]
; Application publiee en 64 bits (exe, dll .NET, swedll64.dll, LICENSE,
; NOTICE.md, notices tierces...). swedll32.dll est exclue : inutile dans
; un processus 64 bits (SwissEph.cs charge swedll64.dll).
; Les manuels personnels ne sont jamais inclus, meme si un ancien dossier
; de publication est reutilise par erreur.
Source: "sortie\x64\*"; DestDir: "{app}"; \
    Excludes: "Manuel.pdf,ManuelUtilisateur.html,swedll32.dll"; \
    Flags: ignoreversion recursesubdirs createallsubdirs

[InstallDelete]
; Protections : anciens manuels personnels eventuellement presents chez
; un utilisateur qui mettrait a jour depuis une tres ancienne version.
Type: files; Name: "{app}\Manuel.pdf"
Type: files; Name: "{app}\Documentation\ManuelUtilisateur.html"

[Icons]
Name: "{group}\AstUniv"; Filename: "{app}\AstUniv.exe"
Name: "{group}\Désinstaller AstUniv"; Filename: "{uninstallexe}"
Name: "{autodesktop}\AstUniv"; Filename: "{app}\AstUniv.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\AstUniv.exe"; Description: "Lancer AstUniv maintenant"; \
    Flags: nowait postinstall skipifsilent
