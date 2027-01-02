namespace AstUniv;

// Aide integree : sommaire a gauche (TreeView), texte a droite
// (RichTextBox lecture seule, selectionnable et copiable).
// Ouverte par le menu Aide hors ligne... ; F1 ouvre le mode d'emploi en ligne.
public class AideForm : Form
{
    TreeView sommaire;
    RichTextBox texte;

    public AideForm()
    {
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Text = Textes.T("Aide — AstUniv");
        ClientSize = new Size(940, 640);
        StartPosition = FormStartPosition.CenterScreen;

        sommaire = new TreeView { Dock = DockStyle.Left, Width = 250,
                                  Font = new Font("Segoe UI", 10F), HideSelection = false };
        texte = new RichTextBox { Dock = DockStyle.Fill, ReadOnly = true, TabStop = false,
                                  BorderStyle = BorderStyle.None,
                                  Font = new Font("Segoe UI", 10.5F), BackColor = Color.White };
        sommaire.AfterSelect += (s, e) => Montre(e.Node.Tag as string ?? "");

        var bas = new Panel { Dock = DockStyle.Bottom, Height = 38 };
        var bCopier = new Button { Text = Textes.T("Copier la page"), Left = 8, Top = 5, Width = 120 };
        bCopier.Click += (s, e) => Clipboard.SetText(texte.Text);
        var bFermer = new Button { Text = Textes.T("Fermer"), Left = 138, Top = 5, Width = 90,
                                   DialogResult = DialogResult.Cancel };
        bas.Controls.Add(bCopier);
        bas.Controls.Add(bFermer);

        Controls.Add(texte);
        Controls.Add(sommaire);
        Shown += (s, e) => texte.Select(0, 0);
        Controls.Add(bas);
        CancelButton = bFermer;

        // Ctrl+P : impression de la page affichee
        KeyPreview = true;
        KeyDown += (s, e) =>
        {
            if (e.Control && e.KeyCode == Keys.P)
            {
                e.Handled = true;
                ImpressionTexte.Imprimer(this, Text + " \u2014 " +
                    (sommaire.SelectedNode?.Text ?? ""), texte.Text, texte.Font);
            }
        };

        foreach (var (titre, contenu) in Chapitres())
            sommaire.Nodes.Add(new TreeNode(titre) { Tag = contenu });
        sommaire.ExpandAll();
        if (sommaire.Nodes.Count > 0) sommaire.SelectedNode = sommaire.Nodes[0];
    }

    void Montre(string t)
    {
        texte.Text = t;
        texte.SelectionStart = 0;
    }

    // ---- contenu de l'aide ----
    List<(string titre, string contenu)> Chapitres()
    {
        var res = new List<(string, string)>
        {
            (Textes.T("Bienvenue"), Textes.T(Bienvenue())),
            (Textes.T("1. Gérer les thèmes"), Textes.T(GererThemes())),
            (Textes.T("2. Le lieu de naissance (en ligne)"), Textes.T(GererLieux())),
            (Textes.T("3. Préférences"), Textes.T(PreferencesTxt())),
            (Textes.T("4. La roue du thème"), Textes.T(RoueTxt())),
            (Textes.T("5. Clic gauche : allumer"), Textes.T(AllumageTxt())),
            (Textes.T("6. Clic droit : correspondances"), Textes.T(CorrespondancesTxt())),
            (Textes.T("7. Les menus par tradition"), Textes.T(MenuVoirTxt())),
            (Textes.T("8. Le thème tibétain"), Textes.T(TibetainTxt())),
            (Textes.T("9. Le thème védique (Jyotish)"), Textes.T(VediqueTxt())),
            (Textes.T("10. Le tableau des aspects et les aspects datés"), Textes.T(AspectsTxt())),
            (Textes.T("11. Les directions"), Textes.T(DirectionsTxt())),
            (Textes.T("12. Signature planétaire"), Textes.T(SignatureTxt())),
            (Textes.T("13. Impression"), Textes.T(ImpressionTxt())),
            (Textes.T("14. La base de données"), Textes.T(BaseTxt())),
            (Textes.T("15. Le tirage du Yi King"), Textes.T(YiKingTxt())),
            (Textes.T("16. Les calculs du thème natal"), Textes.T(CalculsTxt())),
            (Textes.T("17. Questions fréquentes"), Textes.T(FaqTxt())),
            (Textes.T("18. Le thème mondial"), Textes.T(MondialTxt())),
            (Textes.T("19. La concentration planétaire"), Textes.T(ConcentrationTxt())),
            (Textes.T("20. Crédits et licences"), Textes.T(CreditsTxt()))
        };
        return res;
    }

    string Bienvenue() =>
        "AstUniv \u2014 aide de l'utilisateur\r\n" +
        "=====================================\r\n\r\n" +
        "AstUniv calcule et dessine des th\u00e8mes astraux avec la pr\u00e9cision de la\r\n" +
        "Swiss Ephemeris. Les th\u00e8mes sont enregistr\u00e9s dans la base AstUnivDB.db,\r\n" +
        "plac\u00e9e dans %LOCALAPPDATA%\\AstUniv.\r\n\r\n" +
        "Ce guide d\u00e9crit toutes les fonctions de l'application :\r\n\r\n" +
        "   1. G\u00e9rer les th\u00e8mes\r\n" +
        "   2. Le lieu de naissance\r\n" +
        "   3. Pr\u00e9f\u00e9rences\r\n" +
        "   4. La roue du th\u00e8me\r\n" +
        "   5. Clic gauche : allumer la roue\r\n" +
        "   6. Clic droit : correspondances\r\n" +
        "   7. Les menus par tradition (occidental, tib\u00e9tain, v\u00e9dique, chinois)\r\n" +
        "   8. Le th\u00e8me tib\u00e9tain (fonctions tib\u00e9taines)\r\n" +
        "   9. Le th\u00e8me v\u00e9dique (Jyotish)\r\n" +
        "  10. Le tableau des aspects et les aspects dat\u00e9s\r\n" +
        "  11. Les directions\r\n" +
        "  12. Signature plan\u00e9taire\r\n" +
        "  13. Impression\r\n" +
        "  14. La base de donn\u00e9es\r\n" +
        "  15. Le tirage du Yi King\r\n" +
        "  16. Les calculs du th\u00e8me natal\r\n" +
        "  17. Questions fr\u00e9quentes\r\n" +
        "  18. Le thème mondial\r\n" +
        "  19. La concentration planétaire\r\n" +
        "  20. Crédits et licences\r\n\r\n" +
        "Site en ligne\r\n" +
        "   En bas à droite de la fenêtre principale, le lien « Site en ligne :\r\n" +
        "   astuniv.org » ouvre https://astuniv.org/ dans le navigateur par\r\n" +
        "   défaut.\r\n\r\n" +
        "Cliquez sur un chapitre \u00e0 gauche pour afficher son texte \u00e0 droite.\r\n" +
        "Le bouton \u00ab Copier la page \u00bb copie le texte affich\u00e9 vers le\r\n" +
        "presse-papiers. Menu « Aide hors ligne... » : rouvrir cette aide ; F1 : mode d'emploi en ligne.\r\n";

    string GererThemes() =>
        "1. G\u00c9RER LES TH\u00c8MES   (menu Th\u00e8mes)\r\n" +
        "=======================\r\n\r\n" +
        "Le menu \u00ab Th\u00e8mes \u00bb ouvre le panneau de gestion : liste des th\u00e8mes \u00e0\r\n" +
        "gauche, fiche de saisie \u00e0 droite.\r\n\r\n" +
        "Cr\u00e9er un th\u00e8me\r\n" +
        "   Bouton \u00ab Nouveau \u00bb : la fiche est vid\u00e9e. Saisissez le nom, le sexe,\r\n" +
        "   la date (AAAA-MM-JJ), l'heure (HH:MM), la ville, et cochez \u00e9t\u00e9 si\r\n" +
        "   l'heure saisie est l'heure l\u00e9gale d'\u00e9t\u00e9. Puis \u00ab Enregistrer \u00bb : une\r\n" +
        "   confirmation est demand\u00e9e. Un nom d\u00e9j\u00e0 existant est refus\u00e9 lors\r\n" +
        "   d'une cr\u00e9ation, pour ne jamais \u00e9craser un th\u00e8me par erreur.\r\n\r\n" +
        "Modifier un th\u00e8me\r\n" +
        "   Cliquez sur le th\u00e8me dans la liste, modifiez les champs, puis\r\n" +
        "   \u00ab Enregistrer \u00bb : c'est SA ligne qui est mise \u00e0 jour.\r\n\r\n" +
        "Supprimer un th\u00e8me\r\n" +
        "   S\u00e9lectionnez le th\u00e8me, bouton \u00ab Supprimer \u00bb, confirmez.\r\n\r\n" +
        "Afficher un th\u00e8me\r\n" +
        "   S\u00e9lectionnez le th\u00e8me puis menu \u00ab Th\u00e8mes \u00bb > \u00ab Afficher le th\u00e8me\r\n" +
        "   s\u00e9lectionn\u00e9 \u00bb : la roue s'ouvre (voir chapitre 4).\r\n";

    string GererLieux() =>
        "2. LE LIEU DE NAISSANCE   (recherche en ligne)\r\n" +
        "==============================================\r\n\r\n" +
        "Les coordonn\u00e9es g\u00e9ographiques sont enregistr\u00e9es avec le th\u00e8me\r\n" +
        "(champs Lat / Long) : le th\u00e8me est autonome, l'ancienne table des\r\n" +
        "lieux n'est plus utilis\u00e9e.\r\n\r\n" +
        "Rechercher le lieu en ligne\r\n" +
        "   Dans la fen\u00eatre des th\u00e8mes, bouton \u00ab Rechercher le lieu en\r\n" +
        "   ligne... \u00bb : tapez le nom de la ville (OpenStreetMap, gratuit,\r\n" +
        "   sans cl\u00e9), choisissez le r\u00e9sultat : le nom, la latitude et la\r\n" +
        "   longitude sont remplis, ainsi que le m\u00e9ridien civil et l'heure\r\n" +
        "   d'\u00e9t\u00e9 historiques \u00e0 la date de naissance si celle-ci est saisie.\r\n" +
        "   Le m\u00eame bouton existe dans le dialogue des r\u00e9volutions (lieu de\r\n" +
        "   domification).\r\n\r\n" +
        "Conventions\r\n" +
        "   Latitude : positive au nord, n\u00e9gative au sud.\r\n" +
        "   Longitude : positive \u00e0 l'est, n\u00e9gative \u00e0 l'ouest\r\n" +
        "   (Paris 2.35, New York -74.00).\r\n";

    string PreferencesTxt() =>
        "3. PR\u00c9F\u00c9RENCES   (menu Pr\u00e9f\u00e9rences...)\r\n" +
        "=======================================\r\n\r\n" +
        "Zodiaque\r\n" +
        "   Tropical (par d\u00e9faut), sid\u00e9ral Lahiri, sid\u00e9ral Fagan-Bradley.\r\n\r\n" +
        "Domification\r\n" +
        "   Syst\u00e8me de maisons : Placidus (par d\u00e9faut), Porphyre, Koch,\r\n" +
        "   Campanus, Regiomontanus, \u00c9gales (ASC), Signes entiers,\r\n" +
        "   Polich-Page (topocentrique), Morinus, Alcabitius, Vehlow,\r\n" +
        "   Sripati, Carter, Pullen (SD et SR), M\u00e9ridien, Horizon,\r\n" +
        "   Krusinski-Pisa-Goelzer, Signes entiers (0\u00b0 B\u00e9lier),\r\n" +
        "   \u00c9gales (MC), Sunshine, APC (\u00e9cole du B\u00e9lier). Les syst\u00e8mes\r\n" +
        "   M\u00e9ridien, Horizon, Morinus et \u00c9gales (MC) placent l'ASC hors\r\n" +
        "   de la pointe 1 : c'est normal. Les secteurs de Gauquelin\r\n" +
        "   (36 secteurs) ne sont pas propos\u00e9s.\r\n\r\n" +
        "Affichages optionnels\r\n" +
        "   N\u0153uds lunaires (moyen ou vrai ; le n\u0153ud sud, oppos\u00e9, est affich\u00e9\r\n" +
        "   avec le nord), Lilith (moyenne ou vraie), Chiron et les ast\u00e9ro\u00efdes (Chiron, C\u00e9r\u00e8s,\r\n" +
        "   Pallas, Junon, Vesta ; les fichiers seas_12.se1, seas_18.se1 et seas_24.se1 sont embarqu\u00e9s\r\n" +
        "   dans le programme et extraits dans un dossier local versionn\u00e9),\r\n" +
        "   \u00e9toiles fixes (liste de noms modifiable : Aldebaran, Regulus, Antares, Spica, Sirius, Vega ;\r\n" +
        "   le catalogue sefstars.txt est fourni et extrait avec ce m\u00eame payload).\r\n\r\n" +
        "Aspects mineurs\r\n" +
        "   Trac\u00e9s en pointill\u00e9 \u00e0 l'int\u00e9rieur de la roue, et pris en compte\r\n" +
        "   dans les correspondances et les transits.\r\n\r\n" +
        "Orbes des aspects\r\n" +
        "   Bouton \u00ab R\u00e9gler... \u00bb : orbe maximal de chaque aspect, de la\r\n" +
        "   conjonction au quinconce (valeurs du BCB5 par d\u00e9faut : conjonction\r\n" +
        "   8\u00b0, sextile 5\u00b0, carr\u00e9 7\u00b0, trigone 7\u00b0, opposition 8\u00b0). S'applique\r\n" +
        "   aux aspects nataux de la roue, du tableau et de la signature\r\n" +
        "   plan\u00e9taire ; les transits gardent leurs orbes propres.\r\n\r\n" +
        "Couleurs et taille\r\n" +
        "   Couleur de chaque signe (fonds de l'anneau du th\u00e8me),\r\n" +
        "   taille des glyphes (plan\u00e8tes et signes).\r\n\r\n" +
        "Les pr\u00e9f\u00e9rences sont enregistr\u00e9es automatiquement dans\r\n" +
        "%LOCALAPPDATA%\\AstUniv\\astuniv-preference.json.\r\n";

    string RoueTxt() =>
        "4. LA ROUE DU TH\u00c8ME\r\n" +
        "===================\r\n\r\n" +
        "L'ascendant est pos\u00e9 \u00e0 l'horizontale, \u00e0 gauche. Lecture :\r\n\r\n" +
        "   - anneau color\u00e9 : les 12 signes (couleurs des pr\u00e9f\u00e9rences) ;\r\n" +
        "   - graduations tous les 5 degr\u00e9s ;\r\n" +
        "   - num\u00e9ros romains : les maisons, \u00e0 l'ext\u00e9rieur ;\r\n" +
        "   - plan\u00e8tes : pos\u00e9es \u00e0 l'ext\u00e9rieur du zodiaque ; R = r\u00e9trograde ;\r\n" +
        "   - conjonctions : hachures jaunes entre les deux corps ;\r\n" +
        "   - aspects : lignes \u00e0 l'int\u00e9rieur (bleu = harmoniques : sextile,\r\n" +
        "     trigone ; rouge = tensifs : carr\u00e9, opposition) ; aspects\r\n" +
        "     mineurs en pointill\u00e9 ;\r\n" +
        "   - \u00e9toiles fixes : nom en petit caract\u00e8re sous le glyphe.\r\n\r\n" +
        "La liste \u00e0 droite d\u00e9taille toutes les positions (degr\u00e9s, minutes,\r\n" +
        "signe, maison, r\u00e9trogradation) puis les aspects avec leurs orbes.\r\n" +
        "Tout est s\u00e9lectionnable : Ctrl+A puis Ctrl+C pour copier.\r\n\r\n" +
        "Table des symboles : dans le menu contextuel de la fen\u00eatre du th\u00e8me\r\n" +
        "(clic droit), \u00ab Table des symboles... \u00bb : l\u00e9gende compl\u00e8te des\r\n" +
        "glyphes (plan\u00e8tes, points et ast\u00e9ro\u00efdes, signes avec \u00e9l\u00e9ment et\r\n" +
        "mode, aspects majeurs et mineurs avec leur angle), copiable.\r\n" +
        "\r\n" +
        "Les trois familles de domifications (les 22 syst\u00e8mes des\r\n" +
        "pr\u00e9f\u00e9rences)\r\n" +
        "   1. \u00c9quatoriales (seul le plan de rotation de la Terre compte) :\r\n" +
        "      Morinus, M\u00e9ridien, Carter.\r\n" +
        "   2. G\u00e9ographiques (sph\u00e8re du lieu : horizon, z\u00e9nith) : Campanus,\r\n" +
        "      Horizon, Krusinski-Pisa-Goelzer. Zodiacales (l'\u00e9cliptique\r\n" +
        "      seul) : \u00c9gales (ASC ou MC), Vehlow, Signes entiers (ASC ou\r\n" +
        "      0\u00b0 B\u00e9lier), Porphyre, Sripati, Pullen (SD et SR).\r\n" +
        "   3. M\u00e9langes (rotation c\u00e9leste + horizon du lieu) : Placidus,\r\n" +
        "      Koch, Alcabitius, Polich-Page, Regiomontanus, APC, Sunshine.\r\n" +
        "   Dans les \u00e9quatoriales et certains m\u00e9langes (Regiomontanus),\r\n" +
        "   l'ASC n'est pas la pointe de la maison 1 : c'est propre au\r\n" +
        "   syst\u00e8me, pas une erreur d'affichage.\r\n";

    string AllumageTxt() =>
        "5. CLIC GAUCHE : ALLUMER LA ROUE\r\n" +
        "================================\r\n\r\n" +
        "Un clic gauche dans la roue \u00e9claire d'un coup d'\u0153il les\r\n" +
        "correspondances de l'\u00e9l\u00e9ment cliqu\u00e9 :\r\n\r\n" +
        "   - sur un signe : le secteur se voile de jaune, et s'allument le\r\n" +
        "     ma\u00eetre (et le ma\u00eetre moderne s'il diff\u00e8re) ainsi que tous les\r\n" +
        "     corps pos\u00e9s dans le signe ;\r\n" +
        "   - sur une plan\u00e8te (ou Lilith, un n\u0153ud, un ast\u00e9ro\u00efde, une \u00e9toile) :\r\n" +
        "     le corps s'allume, avec son signe, tous les signes qu'il\r\n" +
        "     gouverne et son disposant (le ma\u00eetre de son signe) ;\r\n" +
        "   - sur un num\u00e9ro de maison : le signe de la cuspide et tous les\r\n" +
        "     corps de la maison, ainsi que les corps \u00e0 moins de 10 degr\u00e9s\r\n" +
        "     de la cuspide (de part et d'autre).\r\n\r\n" +
        "Pour \u00e9teindre : re-cliquez sur le m\u00eame \u00e9l\u00e9ment, ou cliquez dans le\r\n" +
        "centre de la roue.\r\n";

    string CorrespondancesTxt() =>
        "6. CLIC DROIT : CORRESPONDANCES\r\n" +
        "===============================\r\n\r\n" +
        "Un clic droit sur un signe, une plan\u00e8te ou une maison ouvre un petit\r\n" +
        "arbre de correspondances : ma\u00eetres (avec leur position dans le\r\n" +
        "th\u00e8me), exaltation, chute, disposant, corps du signe ou de la maison,\r\n" +
        "aspects avec leurs orbes.\r\n\r\n" +
        "Le premier item du menu, \u00ab Ouvrir l'arbre dans une fen\u00eatre... \u00bb,\r\n" +
        "ouvre la m\u00eame arborescence en grand, d\u00e9roulable branche par branche,\r\n" +
        "avec la cha\u00eene compl\u00e8te des dispositants (le ma\u00eetre du ma\u00eetre,\r\n" +
        "jusqu'au domicile). Le bouton \u00ab Copier tout \u00bb copie l'arbre en\r\n" +
        "texte, collable dans Word ou le Bloc-notes.\r\n\r\n" +
        "Un clic droit ailleurs dans la roue ouvre le menu g\u00e9n\u00e9ral\r\n" +
        "(Signature plan\u00e9taire...).\r\n\r\n" +
        "Nakchatras (zodiaque sidéral Lahiri ou Fagan-Bradley)\r\n" +
        "   Dans le menu contextuel de la fenêtre du thème, « Nakchatras »\r\n" +
        "   ouvre une fiche avec, pour les points du thème, le numéro de la\r\n" +
        "   demeure (01 à 27), son nom, son pada et la position dans la\r\n" +
        "   demeure. Les planètes, l'Ascendant, le Milieu du ciel et les\r\n" +
        "   points supplémentaires sont listés ; la Part de Fortune est\r\n" +
        "   exclue. La fiche indique le référentiel sidéral Lahiri.\r\n";

    string MenuVoirTxt() =>
        "7. LES MENUS PAR TRADITION\r\n" +
        "==========================\r\n\r\n" +
        "La barre de la fen\u00eatre du th\u00e8me propose quatre menus de tradition,\r\n" +
        "auxquels s'ajoute le menu Outils :\r\n\r\n" +
        "Occidental\r\n" +
        "   R\u00e9volutions\r\n" +
        "      Solaire : le th\u00e8me du moment o\u00f9 le Soleil revient exactement\r\n" +
        "      sur sa position natale (l'anniversaire). On choisit l'ann\u00e9e\r\n" +
        "      et le lieu de domification : la roue obtenue donne le ton de\r\n" +
        "      l'ann\u00e9e \u00e0 venir.\r\n" +
        "      Solaire Don Neroman : variante fran\u00e7aise o\u00f9 l'ann\u00e9e suffit,\r\n" +
        "      le lieu de naissance \u00e9tant conserv\u00e9.\r\n" +
        "      Lunaire : retour de la Lune sur sa position natale (tous les\r\n" +
        "      27 jours environ), \u00e0 choisir par mois et ann\u00e9e : le climat\r\n" +
        "      d'un mois.\r\n" +
        "   Positions actuelles\r\n" +
        "      Les plan\u00e8tes du ciel du jour, dessin\u00e9es en rouge-marron sur le\r\n" +
        "      pourtour de la roue natale : les transits \u00e0 la date choisie\r\n" +
        "      (calendrier modifiable).\r\n" +
        "   Transits annuels\r\n" +
        "      Frise de l'ann\u00e9e pour les plan\u00e8tes lentes (Mars \u00e0 Pluton, plus\r\n" +
        "      Lilith) : leurs passages et leurs aspects au th\u00e8me, mois par\r\n" +
        "      mois ; sous-menu pour ne garder qu'une plan\u00e8te.\r\n" +
        "   Tableau des aspects\r\n" +
        "      Grille de tous les aspects du th\u00e8me, avec leurs orbes\r\n" +
        "      (chapitre 10).\r\n" +
        "   Aspects dat\u00e9s du ciel\r\n" +
        "      Calendrier des aspects exacts entre plan\u00e8tes en mouvement,\r\n" +
        "      avec heures (chapitre 10).\r\n" +
        "   Directions (chapitre 11)\r\n" +
        "      Le th\u00e8me dans le temps : directions symboliques (un jour\r\n" +
        "      apr\u00e8s la naissance vaut une ann\u00e9e de vie), secondaires ou\r\n" +
        "      progressions (le ciel du lendemain de naissance), primaires\r\n" +
        "      (le mouvement r\u00e9el du ciel autour du lieu). L'affichage liste,\r\n" +
        "      ann\u00e9e par ann\u00e9e, l'aspect form\u00e9 par la plan\u00e8te directrice\r\n" +
        "      avec la plan\u00e8te vis\u00e9e.\r\n" +
        "   Th\u00e8me compos\u00e9\r\n" +
        "      La roue des points m\u00e9dians : chaque position est la moyenne\r\n" +
        "      d'arc de la m\u00eame plan\u00e8te dans les deux th\u00e8mes (couple,\r\n" +
        "      association). Il faut choisir un second th\u00e8me.\r\n" +
        "   Synastrie\r\n" +
        "      La comparaison de deux th\u00e8mes : liste des aspects que les\r\n" +
        "      plan\u00e8tes du premier forment avec celles du second (rencontres\r\n" +
        "      entre deux personnes). Il faut choisir un second th\u00e8me.\r\n" +
        "   Harmoniques\r\n" +
        "      Roue de l'harmonique Dn (longitude \u00d7 n, modulo 360) avec ses\r\n" +
        "      aspects majeurs, fiche copiable \u2014 astrologie harmonique de\r\n" +
        "      John Addey.\r\n" +
        "Tib\u00e9tain\r\n" +
        "   Th\u00e8me tib\u00e9tain : sipa ho et en-tête complet (Losar, ann\u00e9e\r\n" +
        "   \u00e9l\u00e9ment + animal, temps tib\u00e9tain +18 jours) \u2014 chapitre 8.\r\n" +
        "   Demeures lunaires (nakshatras) : fiche texte des 27 demeures,\r\n" +
        "   copiable et imprimable.\r\n\r\n" +
        "V\u00e9dique\r\n" +
        "   Th\u00e8me v\u00e9dique (Jyotish) : d\u00e9crit au chapitre 9.\r\n\r\n" +
        "Chinois\r\n" +
        "   Th\u00e8me chinois (Ba Zi) : roue circulaire des 12 animaux et fiche\r\n" +
        "   des 4 piliers du destin, avec les interactions des cinq agents.\r\n" +
        "   La fiche comprend aussi les 28 demeures lunaires (xiu) et\r\n" +
        "   l'hexagramme natal du Yi King. Textes rempla\u00e7ables Textes\\Chinois.\r\n\r\n" +
        "Outils\r\n" +
        "   Export du th\u00e8me en image PNG ou PDF.\r\n\r\n" +
        "Les r\u00e9volutions et les autres th\u00e8mes s'ouvrent dans leur propre\r\n" +
        "fen\u00eatre, avec les m\u00eames clics gauche et droit que le th\u00e8me natal.\r\n";

    string TibetainTxt() =>
        "8. LE TH\u00c8ME TIB\u00c9TAIN\r\n" +
        "====================\r\n\r\n" +
        "Ouvrir : menu \u00ab Tib\u00e9tain \u00bb > \u00ab Th\u00e8me tib\u00e9tain... \u00bb. Si la pr\u00e9f\u00e9rence\r\n" +
        "de zodiaque est r\u00e9gl\u00e9e sur \u00ab Tib\u00e9tain \u00bb, la roue du th\u00e8me reste\r\n" +
        "circulaire mais trace les longitudes sid\u00e9rales Lahiri.\r\n\r\n" +
        "L'en-tête et la tortue\r\n" +
        "=======================\r\n" +
        "   La fenêtre s'ouvre sur un en-tête de texte : année\r\n" +
        "   tibétaine (élément + animal), date du Losar, nouvelle lune\r\n" +
        "   et temps tibétain (+18 j), date tibétaine exacte (calendrier\r\n" +
        "   Phugpa : jour lunaire, mois bissextile, jours omis ou\r\n" +
        "   dédoublés), 4 piliers (mois, jour, heure), planète du jour\r\n" +
        "   et gyoukar, mewa natal et ses compagnons, parkha de l'année\r\n" +
        "   et parkha progressé, cinq forces (Sok, Lü, Wang-tang,\r\n" +
        "   Lung-ta, La) avec leur comparaison annuelle, prochaine\r\n" +
        "   année d'obstacle (skag). Sous l'en-tête vient le sipa ho,\r\n" +
        "   décrit ci-dessous : trois anneaux antihoraires, valeurs de\r\n" +
        "   naissance à l'est ; pas de carte carrée ni de planètes dans\r\n" +
        "   cette fenêtre, l'astrologie tibétaine ignore l'Ascendant et\r\n" +
        "   les transsaturniennes.\r\n\r\n" +
        "Le menu \u00ab Fonctions tib\u00e9taines... \u00bb (bouton de la fen\u00eatre)\r\n" +
        "   Bag rtsis (couple)... : compatibilit\u00e9 de deux th\u00e8mes\r\n" +
        "   (protocole tibastro.be / Berzin).\r\n" +
        "   Interpr\u00e9tations... : une seule fen\u00eatre r\u00e9unissant gyoukar natal,\r\n" +
        "   \u00e9l\u00e9ment de naissance, animal de naissance et animal du jour\r\n" +
        "   lunaire. Les données factuelles sont conservées ; les textes tiers\r\n" +
        "   ne sont pas inclus. Un fichier personnel Textes\\Tibetain\\Gyoukar.txt\r\n" +
        "   peut être ajouté par l'utilisateur ; son contenu est alors affiché.\r\n" +
        "   Mewa (interprétation)... : données factuelles et avis de retrait.\r\n" +
        "   Parkha natal (m\u00e8re)... : demande l'ann\u00e9e de naissance de la m\u00e8re\r\n" +
        "   (calendrier occidental), calcule le parkha progress\u00e9 de la m\u00e8re\r\n" +
        "   l'ann\u00e9e de votre naissance (r\u00e8gle de Berzin) et affiche le r\u00e9sultat.\r\n" +
        "   L'ann\u00e9e est m\u00e9moris\u00e9e avec le th\u00e8me : le sipa ho pose ensuite\r\n" +
        "   le parkha natal exact \u00e0 l'est, automatiquement.\r\n" +
        "   Parkhas ann\u00e9e par ann\u00e9e... : le mouvement annuel des parkhas,\r\n" +
        "   horaire pour un homme, antihoraire pour une femme : premier\r\n" +
        "   cycle (\u00e2ges 1 \u00e0 8, avec les ann\u00e9es), parkha natal de Berzin\r\n" +
        "   \u00e0 part, puis l'ann\u00e9e en cours et les trois suivantes.\r\n" +
        "   Pratiques du jour... : d\u00e9it\u00e9 et rituel du jour lunaire de la date\r\n" +
        "   du th\u00e8me (Tara le 8e, Gourou Rinpoch\u00e9 le 10e, pleine lune le 15e,\r\n" +
        "   dakinis le 25e, dharmapalas le 29e, nouvelle lune le 30e), plus\r\n" +
        "   les quatre grands d\u00fcchen de l'ann\u00e9e.\r\n" +
        "   Calendrier d'un mois... : dialogue mois + ann\u00e9e ; la fen\u00eatre liste\r\n" +
        "   les journ\u00e9es de pratique du mois civil choisi (jour lunaire et\r\n" +
        "   d\u00e9it\u00e9), avec les d\u00e9buts des mois tib\u00e9tains (animal + \u00e9l\u00e9ment) et\r\n" +
        "   les jours doubles ou omis.\r\n\r\n" +
        "Le sipa ho (le dessin de la tortue d'or)\r\n" +
        "   Sous l'en-t\u00eate, la fen\u00eatre dessine la tortue d'or du calendrier\r\n" +
        "   (sipa ho) : autour de la tortue, trois anneaux concentriques\r\n" +
        "   \u2014 les 12 animaux \u00e0 l'ext\u00e9rieur, les 8 parkhas au milieu, les 9\r\n" +
        "   mewas au centre \u2014 et, \u00e0 l'est (\u00e0 gauche), les valeurs de\r\n" +
        "   naissance, puis les autres dans l'ordre antihoraire, comme sur\r\n" +
        "   les sipa ho traditionnels. Deux cercles dor\u00e9s s\u00e9parent les\r\n" +
        "   trois familles et l'anneau des animaux est divis\u00e9 en douze.\r\n" +
        "   Cliquez sur un animal, un parkha ou un mewa : une fiche\r\n" +
        "   explicative s'ouvre ; la l\u00e9gende sous la tortue rappelle la\r\n" +
        "   lecture et la r\u00e8gle du parkha de l'est.\r\n\r\n" +
        "Toutes ces fen\u00eatres de texte sont copiables (Ctrl+A, Ctrl+C) et\r\n" +
        "imprimables (Ctrl+P, voir le chapitre Impression).\r\n";

    string VediqueTxt() =>
        "9. LE TH\u00c8ME V\u00c9DIQUE (JYOTISH)\r\n" +
        "=============================\r\n\r\n" +
        "Ouvrir : menu \u00ab V\u00e9dique \u00bb > \u00ab Th\u00e8me v\u00e9dique... \u00bb.\r\n\r\n" +
        "Le zodiaque sid\u00e9ral\r\n" +
        "   L'astrologie v\u00e9dique travaille dans le zodiaque sid\u00e9ral Lahiri :\r\n" +
        "   les positions sont recul\u00e9es de l'ayanamsa (environ 24\u00b0 de nos\r\n" +
        "   jours) par rapport au zodiaque tropical de la roue occidentale.\r\n" +
        "   L'ayanamsa utilis\u00e9 est affich\u00e9 en t\u00eate de la fiche.\r\n\r\n" +
        "Le rasi (D1), graphique nord-indien\r\n" +
        "   Le losange du haut : les 12 maisons y ont toujours la m\u00eame\r\n" +
        "   place, et la maison 1 (haut centre) contient le signe de\r\n" +
        "   l'Ascendant sid\u00e9ral, marqu\u00e9 ASC en rouge. Les grahas (plan\u00e8tes)\r\n" +
        "   sont pos\u00e9s dans la maison de leur signe ; R signale une\r\n" +
        "   r\u00e9trogradation pour les plan\u00e8tes. Les neuf astres sont le Soleil,\r\n" +
        "   la Lune, Mercure, V\u00e9nus, Mars, Jupiter, Saturne, Rahu et Ketu.\r\n" +
        "   Rahu et Ketu (n\u0153uds lunaires), toujours r\u00e9trogrades, ne portent\r\n" +
        "   jamais de R ; Uranus, Neptune et Pluton ne sont pas affich\u00e9s.\r\n\r\n" +
        "Couleurs\r\n" +
        "   Les signes sont color\u00e9s par \u00e9l\u00e9ment, comme dans la roue\r\n" +
        "   occidentale : feu (B\u00e9lier, Lion, Sagittaire) en rouge, terre\r\n" +
        "   (Taureau, Vierge, Capricorne) en vert, air (G\u00e9meaux, Balance,\r\n" +
        "   Verseau) en ocre, eau (Cancer, Scorpion, Poissons) en bleu.\r\n" +
        "   Les fonds p\u00e2les du losange et du carr\u00e9 suivent la m\u00eame\r\n" +
        "   convention.\r\n\r\n" +
        "Le navamsa (D9), graphique sud-indien\r\n" +
        "   Le carr\u00e9 du bas divise chaque signe en neuf parties de 3\u00b020' :\r\n" +
        "   chart du mariage et de la maturit\u00e9, grille fixe o\u00f9 les signes\r\n" +
        "   gardent toujours la m\u00eame case.\r\n\r\n" +
        "La fiche de droite\r\n" +
        "   Grahas : signe, degr\u00e9s, nakshatra et pada, signe du D9, bhava\r\n" +
        "   (maison en signes entiers compt\u00e9s depuis l'Ascendant sid\u00e9ral),\r\n" +
        "   r\u00e9trogradation.\r\n" +
        "   Nakshatra de la Lune : la demeure lunaire (l'esprit, le\r\n" +
        "   mental) avec son pada, son seigneur Vimshottari, sa divinit\u00e9\r\n" +
        "   pr\u00e9sidante, son symbole ; interpr\u00e9tation non incluse.\r\n" +
        "   P\u00e9riodes Vimshottari dasha : les neuf mahadashas du cycle de\r\n" +
        "   120 ans, d\u00e9bit\u00e9 par le seigneur de la demeure de la Lune\r\n" +
        "   natale, et les antardashas de la p\u00e9riode en cours \u00e0 la\r\n" +
        "   naissance.\r\n" +
        "   Vargas : divisions du signe — D2 Hora (ressources, régent\r\n" +
        "   Soleil ou Lune), D3 Drekkana (fratrie, courage) et D10\r\n" +
        "   Dasamsa (carrière, actions) pour chaque graha et l'Ascendant.\r\n" +
        "   Table des 27 demeures : seigneur, divinit\u00e9 et symbole de\r\n" +
        "   chacune ; celles du th\u00e8me sont marqu\u00e9es d'une \u00e9toile.\r\n\r\n" +
        "La fiche est copiable et imprimable (Ctrl+P).\r\n";

    string AspectsTxt() =>
        "10. LE TABLEAU DES ASPECTS ET LES ASPECTS DAT\u00c9S\r\n" +
        "===============================================\r\n\r\n" +
        "TABLEAU DES ASPECTS   (menu Occidental -> Tableau des aspects...)\r\n\r\n" +
        "La fen\u00eatre montre une grille 10 x 10 comme les grands logiciels :\r\n" +
        "une case par couple de plan\u00e8tes, en-t\u00eates = glyphes des plan\u00e8tes.\r\n" +
        "   - triangle sup\u00e9rieur : le glyphe de l'aspect, en couleur :\r\n" +
        "     bleu = harmonique (sextile, trigone), rouge = dissonant\r\n" +
        "     (carr\u00e9, opposition), jaune dor\u00e9 = conjonction ; gris =\r\n" +
        "     aspects mineurs si la pr\u00e9f\u00e9rence les active ;\r\n" +
        "   - triangle inf\u00e9rieur : l'orbe en degr\u00e9s et minutes\r\n" +
        "     (+ = resserr\u00e9, - = large) ;\r\n" +
        "   - diagonale : le signe et le degr\u00e9 de chaque corps\r\n" +
        "     (R = r\u00e9trograde).\r\n" +
        "Un clic allume la lecture en bas : sur une case, l'aspect complet ;\r\n" +
        "sur la diagonale, la position du corps ; sur un en-t\u00eate, la liste\r\n" +
        "de tous les aspects de cette plan\u00e8te. Les orbes sont identiques \u00e0\r\n" +
        "ceux dessin\u00e9s sur la roue.\r\n\r\n" +
        "ASPECTS DAT\u00c9S DU CIEL   (menu Occidental -> Aspects dat\u00e9s du ciel...)\r\n\r\n" +
        "Liste chronologique de tous les aspects exacts que forment entre eux\r\n" +
        "les corps en mouvement (Soleil \u00e0 Pluton, plus Lilith selon la\r\n" +
        "pr\u00e9f\u00e9rence) sur la p\u00e9riode choisie (1, 3, 6 ou 12 mois \u00e0 partir de\r\n" +
        "la date choisie). L'heure exacte de chaque aspect est calcul\u00e9e au\r\n" +
        "minute pr\u00e8s (interpolation entre deux jours) et donn\u00e9e en heures\r\n" +
        "locales du th\u00e8me affich\u00e9. Exemple de ligne :\r\n" +
        "   14/12/2026 \u00e0 09h42   \u263f Mercure \u25a1 \u2644 Saturne\r\n" +
        "Ces aspects concernent le ciel lui-m\u00eame ; pour les aspects des\r\n" +
        "plan\u00e8tes du jour \u00e0 un th\u00e8me natal, utilise les transits annuels\r\n" +
        "(frise) ou les Positions actuelles.\r\n";

    string DirectionsTxt() =>
        "11. LES DIRECTIONS\r\n" +
        "=================\r\n\r\n" +
        "Trois techniques sont disponibles dans le menu \u00ab Occidental \u00bb :\r\n\r\n" +
        "   - Directions symboliques, avec au choix :\r\n" +
        "     1 degr\u00e9 = 1 an ;\r\n" +
        "     Pas moyen du Soleil (Naibod) ;\r\n" +
        "     Pas du Soleil de naissance ;\r\n" +
        "   - Directions secondaires, ou progressions (un jour apr\u00e8s la naissance = un an) ;\r\n" +
        "   - Directions primaires.\r\n\r\n" +
        "Choisissez l'ann\u00e9e de d\u00e9but et l'ann\u00e9e de fin. L'affichage donne, pour\r\n" +
        "chaque ann\u00e9e (\u00e2ge et ann\u00e9e), l'aspect form\u00e9 par la plan\u00e8te directrice\r\n" +
        "avec la plan\u00e8te vis\u00e9e, le symbole de l'aspect \u00e9tant rappel\u00e9 entre\r\n" +
        "parenth\u00e8ses en fin de ligne.\r\n\r\n" +
        "La fen\u00eatre de r\u00e9sultats est un texte copiable : Ctrl+A (tout\r\n" +
        "s\u00e9lectionner) puis Ctrl+C, et collez-le o\u00f9 vous voulez.\r\n\r\n" +
        "";

    string SignatureTxt() =>
        "12. SIGNATURE PLAN\u00c9TAIRE\r\n" +
        "=========================\r\n\r\n" +
        "Clic droit dans la roue (hors signe, plan\u00e8te ou maison), puis \u00ab Signature plan\u00e9taire... \u00bb : la fen\u00eatre classe les\r\n" +
        "corps du th\u00e8me par score : angularit\u00e9 (10 pts \u00e0 5\u00b0 de l'ASC ou du\r\n" +
        "MC, 8 pts \u00e0 10\u00b0), maison 1 ou 10 hors angularit\u00e9 (5), ma\u00eetres de\r\n" +
        "l'ascendant et du signe solaire (8), conjonction au Soleil (5), \u00e0 la\r\n" +
        "Lune (3) et aux ma\u00eetres Asc/Solaire (3, orbe 10\u00b0), domicile (2) et\r\n" +
        "exaltation (1) \u2014 l'exil (-2) et la chute (-3) sont d\u00e9duits \u2014,\r\n" +
        "ma\u00eetre du signe de la Lune (2), ma\u00eetres des signes occup\u00e9s (1 par\r\n" +
        "corps), ma\u00eetres du signe o\u00f9 se trouvent les ma\u00eetres Asc/Solaire (1),\r\n" +
        "encadrement par deux voisines imm\u00e9diates de m\u00eame \u00e9l\u00e9ment (1),\r\n" +
        "aspects au Soleil, \u00e0 la Lune et aux ma\u00eetres Asc/Solaire (1 par\r\n" +
        "aspect), sympathie avec un secteur (le signe de la cuspide du\r\n" +
        "secteur occup\u00e9 est de son \u00e9l\u00e9ment) (1). R\u00e9partition par \u00e9l\u00e9ment\r\n" +
        "(Feu, Terre, Air, Eau). Texte copiable.\r\n";

    string ImpressionTxt() =>
        "13. IMPRESSION\r\n" +
        "==============\r\n\r\n" +
        "Bouton \u00ab Imprimer... \u00bb \u00e0 droite de la roue : choix de l'imprimante,\r\n" +
        "aper\u00e7u, puis impression en paysage avec l'en-t\u00eate d'identit\u00e9 (nom,\r\n" +
        "date et lieu de naissance), la roue \u00e0 gauche et le d\u00e9tail des\r\n" +
        "positions \u00e0 droite.\r\n\r\n" +
        "Fen\u00eatres de texte (r\u00e9sultats, interpr\u00e9tations, aide) : la\r\n" +
        "combinaison Ctrl+P imprime le texte affich\u00e9 (choix de\r\n" +
        "l'imprimante, pagination automatique, titre en t\u00eate de page).\r\n";

    string BaseTxt() =>
        "14. LA BASE DE DONN\u00c9ES\r\n" +
        "======================\r\n\r\n" +
        "Les th\u00e8mes sont enregistr\u00e9s dans AstUnivDB.db (format SQLite), dans\r\n" +
        "%LOCALAPPDATA%\\AstUniv. Si ce fichier est absent, le programme propose\r\n" +
        "de cr\u00e9er une base vide dans ce dossier ou de quitter. Il ne recherche,\r\n" +
        "ne recopie et n'ouvre aucune base externe. Les anciens fichiers sont\r\n" +
        "conserv\u00e9s sans \u00eatre import\u00e9s automatiquement.\r\n\r\n" +
        "Une copie de s\u00e9curit\u00e9 nomm\u00e9e \u00ab AstUnivDB - Copie.db \u00bb est cr\u00e9\u00e9e ou\r\n" +
        "renouvel\u00e9e dans le m\u00eame dossier \u00e0 chaque d\u00e9marrage et par le menu de\r\n" +
        "sauvegarde. Elle ne restaure jamais automatiquement la base de travail.\r\n" +
        "Conservez aussi une copie hors de ce dossier et n'\u00e9ditez pas la base\r\n" +
        "pendant que le programme est ouvert.\r\n\r\n" +
        "Le fichier astuniv-preference.json conserve vos pr\u00e9f\u00e9rences dans le\r\n" +
        "m\u00eame dossier. Si ce fichier est absent, les valeurs par d\u00e9faut locales\r\n" +
        "sont enregistr\u00e9es. L'ancien fichier %APPDATA%\\Astro2026\\preferences.json\r\n" +
        "n'est ni lu, ni import\u00e9, ni effac\u00e9.\r\n\r\n" +
        "Sauvegarde et restauration manuelles\r\n" +
        "AstUniv ne restaure jamais automatiquement la copie. Pour restaurer\r\n" +
        "manuellement : fermez AstUniv, sauvegardez d'abord le fichier\r\n" +
        "AstUnivDB.db actuel sous un autre nom, puis copiez\r\n" +
        "\u00ab AstUnivDB - Copie.db \u00bb dans le m\u00eame dossier en le renommant\r\n" +
        "AstUnivDB.db. Red\u00e9marrez AstUniv. Cette op\u00e9ration remplace la base de\r\n" +
        "travail ; v\u00e9rifiez que la copie correspond \u00e0 la date voulue.\r\n\r\n" +
        "Pour transporter les th\u00e8mes sur un autre PC, copiez AstUnivDB.db dans\r\n" +
        "le dossier %LOCALAPPDATA%\\AstUniv de destination apr\u00e8s avoir ferm\u00e9\r\n" +
        "AstUniv et sauvegard\u00e9 la base existante. Aucun ancien fichier n'est\r\n" +
        "import\u00e9 automatiquement.\r\n";

    string YiKingTxt() =>
        "15. LE TIRAGE DU YI KING   (fen\u00eatre du th\u00e8me chinois)\r\n" +
        "=========================================================\r\n\r\n" +
        "Ouvrir : dans la fen\u00eatre du th\u00e8me chinois (Ba Zi), bouton\r\n" +
        "\u00ab Yi King \u00bb.\r\n\r\n" +
        "L'hexagramme natal\r\n" +
        "   Affich\u00e9 en haut de la fen\u00eatre, en r\u00e9duction : trigramme\r\n" +
        "   sup\u00e9rieur = pilier du Jour, trigramme inf\u00e9rieur = pilier de\r\n" +
        "   l'Heure, branches terrestres converties en trigrammes par les\r\n" +
        "   24 montagnes du Luo Pan.\r\n\r\n" +
        "Le tirage par les trois pi\u00e8ces\r\n" +
        "   Posez votre question puis \u00ab Commencer... \u00bb : les trois pi\u00e8ces\r\n" +
        "   apparaissent ; chaque clic sur elles jette un trait, du bas\r\n" +
        "   vers le haut. Chaque pi\u00e8ce vaut 2 (pile) ou 3 (face) ; la\r\n" +
        "   somme donne la valeur du trait : 6 vieux Yin mutable, 7 jeune\r\n" +
        "   Yang, 8 jeune Yin, 9 vieux Yang mutable. Apr\u00e8s six jets,\r\n" +
        "   l'hexagramme s'affiche avec son jugement et le texte de ses\r\n" +
        "   traits.\r\n\r\n" +
        "Les traits mutables et la tendance\r\n" +
        "   Les traits 6 et 9 se transforment en leur contraire et donnent\r\n" +
        "   l'hexagramme r\u00e9sultant : le vieux Yin (6, pastille bleue)\r\n" +
        "   devient Yang, le vieux Yang (9, pastille rouge) devient Yin ;\r\n" +
        "   premier d\u00e9crit la situation pr\u00e9sente, le second la tendance ;\r\n" +
        "   sans trait mutable, l'oracle est fixe.\r\n\r\n" +
        "Les jugements sont ceux de la fiche, personnalisables dans\r\n" +
        "Textes\\Chinois\\Hexagrammes.txt. Fen\u00eatre fermable par \u00c9chap.\r\n";


    string CalculsTxt() =>
        "16. LES CALCULS DU TH\u00c8ME NATAL\r\n" +
        "==================================\r\n\r\n" +
        "Comment AstUniv calcule un th\u00e8me : tout se passe sur votre\r\n" +
        "ordinateur, hors ligne. Seule la recherche du lieu utilise internet.\r\n" +
        "\r\n" +
        "Le moteur : la Swiss Ephemeris\r\n" +
        "   Les positions sont calcul\u00e9es par la Swiss Ephemeris (swedll64.dll copi\u00e9 \u00e0 c\u00f4t\u00e9 de l'exe).\r\n" +
        "   Dix fichiers de donn\u00e9es sont embarqu\u00e9s puis extraits dans\r\n" +
        "   %LOCALAPPDATA%\\AstUniv\\ephe\\<empreinte-du-lot> : plan\u00e8tes, Lune et\r\n" +
        "   ast\u00e9ro\u00efdes principaux pour 1500\u20132501, avec le catalogue sefstars.txt.\r\n" +
        "   Si l'initialisation \u00e9choue, un message s'affiche et l'application se ferme.\r\n" +
        "   Hors de la plage 1500\u20132501, les plan\u00e8tes classiques et les n\u0153uds peuvent\r\n" +
        "   utiliser le repli Moshier, moins pr\u00e9cis et \u00e0 couverture diff\u00e9rente ; Chiron,\r\n" +
        "   les ast\u00e9ro\u00efdes et les \u00e9toiles fixes peuvent \u00eatre indisponibles selon les fichiers requis.\r\n\r\n" +
        "Les positions\r\n" +
        "   Les dix plan\u00e8tes classiques (Soleil \u00e0 Pluton) : longitude\r\n" +
        "   \u00e9cliptique et vitesse en degr\u00e9s par jour (une vitesse n\u00e9gative\r\n" +
        "   donne le R de r\u00e9trogradation). L'Ascendant, le Milieu du Ciel\r\n" +
        "   et les 12 cusps d\u00e9pendent du syst\u00e8me de domification choisi\r\n" +
        "   dans les pr\u00e9f\u00e9rences (22 syst\u00e8mes, voir le chapitre 4).\r\n\r\n" +
        "Les corps suppl\u00e9mentaires (pr\u00e9f\u00e9rences)\r\n" +
        "   N\u0153uds lunaires (moyen ou vrai ; le n\u0153ud sud, oppos\u00e9 du nord,\r\n" +
        "   est affich\u00e9 avec lui), Lilith (moyenne ou vraie), Chiron,\r\n" +
        "   ast\u00e9ro\u00efdes (C\u00e9r\u00e8s, Pallas, Junon, Vesta) et \u00e9toiles fixes.\r\n\r\n" +
        "Le zodiaque\r\n" +
        "   Tropical par d\u00e9faut. En sid\u00e9ral (Lahiri ou Fagan-Bradley),\r\n" +
        "   l'ayanamsa est retranch\u00e9e des longitudes.\r\n\r\n" +
        "L'heure de naissance : du temps local au temps universel\r\n" +
        "   heure universelle = heure saisie - heure d'\u00e9t\u00e9 (si coch\u00e9e)\r\n" +
        "   - m\u00e9ridien\r\n" +
        "   Le m\u00e9ridien est le d\u00e9calage civil du pays \u00e0 la date de\r\n" +
        "   naissance (1 pour la France actuelle, 0 pour la France\r\n" +
        "   d'avant 1940, qui vivait \u00e0 l'heure de Paris). La recherche du\r\n" +
        "   lieu en ligne fournit le fuseau horaire (ex. Europe/Paris) et\r\n" +
        "   calcule le m\u00e9ridien et l'heure d'\u00e9t\u00e9 HISTORIQUES \u00e0 la date\r\n" +
        "   choisie, gr\u00e2ce \u00e0 une table des p\u00e9riodes enti\u00e8res sans aucune\r\n" +
        "   heure d'\u00e9t\u00e9 (source : base IANA tzdata) consult\u00e9e avant les\r\n" +
        "   tables du syst\u00e8me : ainsi la Suisse 1950 ou la Su\u00e8de 1970 ne\r\n" +
        "   re\u00e7oivent pas par erreur les r\u00e8gles modernes.\r\n" +
        "   Cas particulier non table : Grande-Bretagne et Irlande\r\n" +
        "   1968-1971 (horloge avanc\u00e9e d'une heure TOUTE l'ann\u00e9e) :\r\n" +
        "   saisissez le m\u00e9ridien +1. Si le fuseau est inconnu, le\r\n" +
        "   programme prend le temps civil du m\u00e9ridien (longitude/15) et\r\n" +
        "   n'impose pas d'heure d'\u00e9t\u00e9.\r\n\r\n" +
        "Protection du m\u00e9ridien historique\r\n" +
        "   \u00c0 l'enregistrement, un m\u00e9ridien d\u00e9j\u00e0 saisi pour une ville (par\r\n" +
        "   exemple 0 pour un th\u00e8me fran\u00e7ais ancien) n'est pas \u00e9cras\u00e9 par\r\n" +
        "   erreur si vous ne changez pas la ville.\r\n\r\n" +
        "Les aspects\r\n" +
        "   Conjonction, sextile, carr\u00e9, trigone, opposition, calcul\u00e9s sur\r\n" +
        "   les longitudes avec les orbes des pr\u00e9f\u00e9rences ; aspects\r\n" +
        "   mineurs optionnels. Tout le reste (harmoniques, directions,\r\n" +
        "   r\u00e9volutions, transits) d\u00e9coule de ces m\u00eames positions.\r\n";

    string MondialTxt() =>
        "18. LE THÈME MONDIAL\r\n" +
        "=====================\r\n\r\n" +
        "Ouvrez le menu « Thème mondial », puis la commande « Table du thème mondial... ». Choisissez l’année et validez : la fenêtre affiche les trajectoires annuelles de Mars, Jupiter, Saturne, Uranus, Neptune et Pluton, avec Lilith si elle est activée — moyenne ou vraie selon les préférences. La légende indique les positions de début et de fin de chaque piste.\r\n\r\n" +
        "Cliquez avec le bouton gauche sur le glyphe placé à la fin d’une piste, et non sur le reste de la piste. La zone du zodiaque parcourue est voilée. Les aspects majeurs détectés avec les autres corps — conjonction, sextile, carré, trigone et opposition — sont dessinés, puis listés avec leurs dates et leurs positions dans une fenêtre. Un second clic sur le même glyphe désélectionne la piste et ferme cette fenêtre.\r\n\r\n" +
        "Le bouton « Aspects par mois... » ouvre la liste des aspects majeurs détectés entre les corps affichés, triée par date et regroupée par mois pour l’année choisie.\r\n";

    string ConcentrationTxt() =>
        "19. LA CONCENTRATION PLANÉTAIRE\r\n" +
        "===============================\r\n\r\n" +
        "Ouvrez le menu « Thème mondial », puis « Concentration planétaire... ». Choisissez l’année de début — de 1600 à 2400, avec l’année courante par défaut — et la durée : 1, 2, 5 ou 10 ans. Cliquez ensuite sur « Recalculer ». La période va du 1er janvier de l’année de début au 31 décembre de la dernière année concernée.\r\n\r\n" +
        "Le lissage propose Aucun, 7 jours, 15 jours ou 30 jours ; le réglage initial est 7 jours. Pour 7 et 15 jours, la moyenne mobile est centrée sur le jour courant. Pour 30 jours, elle porte sur les 15 jours précédents, le jour courant et les 14 jours suivants, soit 30 points. Aux extrémités de la période, seuls les jours disponibles sont moyennés.\r\n\r\n" +
        "Les cases permettent de retenir le Soleil, la Lune, Mercure, Vénus, Mars, Jupiter, Saturne, Uranus, Neptune, Pluton, Lilith moyenne et le Nœud nord. Par défaut, les corps de Mars à Pluton, Lilith moyenne et le Nœud nord sont cochés ; le Soleil, la Lune, Mercure et Vénus ne le sont pas. La fenêtre utilise Lilith moyenne et le nœud nord vrai. Les positions journalières sont calculées à 0 h UT, en zodiaque tropical, indépendamment d’un thème natal.\r\n\r\n" +
        "Modifier les cases ou le lissage actualise la courbe à partir des positions déjà calculées. Après un changement d’année ou de durée, cliquez sur « Recalculer ».\r\n\r\n" +
        "La frise affiche la courbe journalière avec des repères mensuels et une échelle verticale de 0 à 100. Pour chaque jour, le calcul repère le plus grand vide angulaire G entre les longitudes des corps cochés, y compris au passage de 0°. Le plus petit arc A qui les contient tous vaut 360° − G, et l’indice vaut I = 100 × G / 360.\r\n\r\n" +
        "Plus l’indice est élevé, plus l’arc occupé est petit. Sans lissage, A = 360° × (1 − I/100) ; un indice de 91,7 correspond ainsi à des corps contenus dans un arc de 30°. Avec lissage, la courbe montre la tendance moyenne de l’indice. Cet indice décrit une répartition géométrique, pas une probabilité ni une gravité d’événement ; une lecture en termes de tension reste une interprétation astrologique.\r\n";

    string CreditsTxt() =>
        "20. CRÉDITS ET LICENCES\r\n" +
        "========================\r\n\r\n" +
        "AstUniv\r\n" +
        "   Concepteur et développeur : Guy Ilczyn.\r\n" +
        "   Adapté et complété sur la base du code écrit avec Borland C++Builder v5.0.\r\n\r\n" +
        "Code et distribution\r\n" +
        "   AstUniv est distribué sous GNU AGPLv3 (licence complète :\r\n" +
        "   fichier LICENSE ; attributions tierces : fichier NOTICE.md).\r\n" +
        "   Copyright (C) 2027 Guy Ilczyn.\r\n\r\n" +
        "Autres composants\r\n" +
        "   Les composants tiers conservent leurs notices et licences propres\r\n" +
        "   (Swiss Ephemeris sous AGPL, SQLite domaine public, catalogues CDS),\r\n" +
        "   copiées à côté de l'exécutable et détaillées dans NOTICE.md.\r\n";

    string FaqTxt() =>
        "17. QUESTIONS FR\u00c9QUENTES\r\n" +
        "========================\r\n\r\n" +
        "Message \u00ab Fen\u00eatre trop petite \u00bb\r\n" +
        "   Agrandissez la fen\u00eatre : le dessin de la roue demande environ\r\n" +
        "   460 pixels de c\u00f4t\u00e9.\r\n\r\n" +
        "Les \u00e9toiles fixes n'apparaissent pas\r\n" +
        "   Le catalogue sefstars.txt est fourni dans le payload et extrait avec les autres fichiers.\r\n" +
        "   Si l'initialisation du payload \u00e9choue, l'application affiche le diagnostic puis se ferme.\r\n" +
        "   Hors 1500\u20132501, les plan\u00e8tes classiques peuvent utiliser Moshier ; les \u00e9toiles fixes\r\n" +
        "   et les ast\u00e9ro\u00efdes peuvent rester indisponibles.\r\n\r\n" +
        "Rien ne se passe au clic gauche\r\n" +
        "   V\u00e9rifiez que le zodiaque n'est pas r\u00e9gl\u00e9 sur \u00ab Tib\u00e9tain \u00bb dans\r\n" +
        "   les pr\u00e9f\u00e9rences (sid\u00e9ral Lahiri : l'allumage tropical n'y est\r\n" +
        "   pas g\u00e9r\u00e9).\r\n\r\n" +
        "Heure d'\u00e9t\u00e9\r\n" +
        "   Cochez la case seulement si l'heure saisie est l'heure l\u00e9gale\r\n" +
        "   d'\u00e9t\u00e9 : le calcul la retire pour obtenir l'heure universelle.\r\n\r\n" +
        "Rouvrir cette aide\r\n" +
        "   Menu « Aide hors ligne... » depuis la fenêtre principale.\r\n" +
        "   F1 ouvre le mode d'emploi en ligne dans le navigateur.\r\n" +
        "Raccourcis clavier\r\n" +
        "   Ctrl+N : table des th\u00e8mes ; Ctrl+S : sauvegarde de la base ;\r\n" +
        "   Ctrl+O : import de th\u00e8mes ; Ctrl+G : export de la roue en image\r\n" +
        "   PNG ou PDF (fen\u00eatre de th\u00e8me) ; Ctrl+P : impression ;\r\n" +
        "   Ctrl + molette : zoom du texte ; \u00c9chap : fermer la fen\u00eatre ;\r\n" +
        "   F1 : mode d'emploi en ligne ; menu Aide hors ligne... : cette aide.\r\n";
}
