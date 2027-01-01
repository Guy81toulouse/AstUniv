@echo off
rem Construit AstUniv en 64 bits puis fabrique l'installateur.
rem Prerequis : SDK .NET 10 et Inno Setup 6 installes.
rem A lancer depuis le dossier installateur\ du depot (double-clic).
setlocal
cd /d "%~dp0"

rem Evite les fichiers residuels : seul le dossier genere sortie est supprime.
if exist "sortie" (
    echo Suppression de l'ancien dossier de publication...
    rmdir /s /q "sortie"
    if errorlevel 1 goto erreur
)
if exist "sortie" goto erreur

echo [1/2] Publication de la version 64 bits...
dotnet publish ..\AstUniv\AstUniv.csproj -c Release -r win-x64 --self-contained true -m:1 -p:DebugType=none -p:DebugSymbols=false -o sortie\x64
if errorlevel 1 goto erreur

echo [2/2] Fabrication de l'installateur (compression, cela peut prendre quelques minutes)...
set "ISCC=%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe"
if not exist "%ISCC%" set "ISCC=%ProgramFiles%\Inno Setup 6\ISCC.exe"
if not exist "%ISCC%" (
    echo Inno Setup 6 introuvable.
    echo Installez-le depuis https://jrsoftware.org/isdl.php puis relancez.
    goto erreur
)
"%ISCC%" astuniv.iss
if errorlevel 1 goto erreur

echo.
echo Termine. L'installateur est : AstUniv-Setup-1.5.0.exe (dans ce dossier)
echo (Pour monter le numero de version : editer astuniv.iss, ligne MaVersion.)
pause
exit /b 0

:erreur
echo.
echo ERREUR : la construction a ete interrompue.
pause
exit /b 1
