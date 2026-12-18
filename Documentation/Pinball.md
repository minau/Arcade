# Flipper · Neon Galaxy

La [V3.1](Gameplay-V3.1.md) ajuste l’inertie, raccourcit les batteurs et ajoute deux sorties latérales. La V3 ouvre la troisième machine de la [salle](../Assets/Arcade/Generated/ArcadeRoom.unity). Elle propose un flipper solo en portrait, une partie de trois billes et des revanches gratuites immédiates. Les deux autres jeux restent accessibles depuis la même salle.

## Jouer

Toucher le flipper à gauche de la salle. Sa fiche cadre la machine en 3D et affiche le record local, les règles et le bouton **Jouer**. Pour un essai direct dans l’éditeur, ouvrir [Pinball.unity](../Assets/Arcade/MiniGames/Pinball/Generated/Pinball.unity) et passer en mode Play.

| Action | iPhone | Éditeur sur Mac |
| --- | --- | --- |
| Armer la bille prête | Maintenir à droite ou glisser vers le bas. La jauge se remplit en 0,83 s ou sur 16 % de la hauteur utile. | Espace ou bouton gauche de la souris à droite du plateau |
| Lancer | Relâcher. Une touche brève suffit pour un tir léger. | Relâcher |
| Lever les batteurs | Maintenir la moitié correspondante, y compris les bandes sous le plateau. Deux doigts peuvent agir ensemble. | Flèches gauche et droite, A et D ou les deux touches Maj |
| Baisser un batteur | Relâcher son doigt. Traverser le centre ne change pas le côté attribué. | Relâcher la touche |
| Pause | Bouton en haut à droite. La perte de focus suspend également la partie. | Bouton ou Échap |

La première perte dans les **4 secondes** après le lancement d’une nouvelle bille donne une seconde chance. La bille sauvée conserve le multiplicateur et revient sans nouvelle protection. Une perte ordinaire consomme une bille et remet le multiplicateur à ×1. Le service suivant prend 0,62 s. Les chevrons rouges indiquent les deux sorties latérales. Elles mènent derrière les batteurs et suivent la même règle de protection que la perte centrale. À la troisième perte, le bilan affiche le score, le record, les missions, le meilleur combo, les impacts et la durée active. **Rejouer** redémarre immédiatement. **Retour à la salle** quitte la scène.

La pause permet de reprendre, de réduire les effets, de couper le bruit des batteurs et de confirmer un redémarrage ou un abandon. Le temps de pause et l’attente au lanceur sont exclus du chronomètre. Une partie abandonnée ou remplacée ne compte pas dans les statistiques.

## Points et missions

| Événement | Points de base | Objectif |
| --- | ---: | --- |
| Bumper | 100 | Toucher chacun des trois bumpers |
| Slingshot | 50 | Rebond actif sur l’un des deux renvois latéraux |
| Cible | 250 | Allumer trois couleurs. Les deux rangées de trois cibles sont symétriques. |
| Couloir | 500 | Franchir trois passages différents parmi les trois en haut et les deux sur les côtés |
| Mission terminée | 2 000 | Bonus fixe et augmentation du multiplicateur pour les impacts suivants |

Les trois objectifs avancent ensemble. Les lampes montrent les éléments déjà validés. Une mission terminée réinitialise son groupe, déclenche une animation et un accord, puis augmente le facteur d’un cran jusqu’à **×5**. Les missions partielles survivent au changement de bille.

Les impacts qui rapportent des points à moins de 0,98 s d’intervalle forment un combo. Chaque impact précédent ajoute 25 points, jusqu’à 175 points supplémentaires dès le huitième. La longueur de la série peut continuer à croître. Le multiplicateur s’applique à la somme de la base et du bonus de combo. Ainsi, le troisième bumper distinct d’une série de trois à ×1 vaut 100 + 50 + 2 000 points. Le prochain impact bénéficie de ×2. Tout retour de bille interrompt la série.

## Captures Unity

Les images proviennent de la salle et des scènes du jeu rendues sur Mac avec Metal et le profil **Mobile**. Le Canvas de contrôle est rattaché à la caméra pour le rendu en texture. Le jeu utilise une superposition ancrée sur `Screen.safeArea`. Les marges sont simulées. Les captures des événements suivent deux parties reproduites avec les mêmes commandes et des statistiques en mémoire. La première établit le record, la seconde l’égale.

| Salle | Fiche | Règles |
| --- | --- | --- |
| ![Salle](Previews/Pinball/Room.png) | ![Fiche](Previews/Pinball/Machine.png) | ![Règles](Previews/Pinball/Rules.png) |

| Plateau | Partie | Combo | Mission |
| --- | --- | --- | --- |
| ![Plateau](Previews/Pinball/Table.png) | ![En jeu](Previews/Pinball/Playing.png) | ![Combo](Previews/Pinball/Combo.png) | ![Mission](Previews/Pinball/Mission.png) |

| Format compact | Pause | Fin de partie | Nouveau record |
| --- | --- | --- | --- |
| ![Compact](Previews/Pinball/Compact.png) | ![Pause](Previews/Pinball/Pause.png) | ![Bilan](Previews/Pinball/Results.png) | ![Record](Previews/Pinball/Record.png) |

## Architecture et réglages

Le [module Pinball](../Assets/Arcade/MiniGames/Pinball) dépend de Core, Runtime, uGUI et de l’Input System. Les autres jeux gardent leurs propres simulations et sauvegardes. Le [générateur](../Assets/Arcade/MiniGames/Pinball/Editor/PinballScene.cs) réutilise la fiche, le cadrage, le fondu, les matériaux et les outils de modélisation de la salle.

| Composant | Rôle |
| --- | --- |
| `PinballGameController` | Coordonne `IMiniGame`, `GameSession`, le temps accumulé, les contacts, le bilan et la sortie |
| `PinballInput` | Lit les doigts, la souris et le clavier, sépare la pause du lanceur et ignore les tirs annulés |
| `PinballRules` et `PinballScore` | Gèrent les états prêt, en jeu, en retour, en pause et terminé, ainsi que les objectifs, la protection et le score |
| `PinballLayout` et `PinballPhysics` | Décrivent le plateau et simulent les contacts indépendamment des modèles affichés |
| `PinballView` et `PinballUI` | Animent les modèles, les lampes, la bille, les particules et les interfaces |
| `PinballAudio` | Synthétise l’ambiance et les sons, limite leur répétition et dose les retours haptiques |
| `PinballStatistics` | Restaure les données, enregistre les parties et les options locales |

Les [réglages](../Assets/Arcade/MiniGames/Pinball/Settings.asset) sont ajustables dans l’inspecteur. Les valeurs sont exprimées en secondes et en unités de plateau. Après toute modification, relancer les simulations puis vérifier les sensations sur appareil.

- La bille roule sur un plan incliné simulé à **180 Hz**. L’accélération tangentielle vaut `63 × sin(6°)`. Le rayon vaut 0,167. La vitesse initiale varie de 14,7 à 18,6 et le plafond vaut 20. Le frottement de roulement ralentit progressivement la bille.
- Les rails, les poteaux et les batteurs utilisent des segments épaissis ou des cercles. La subdivision adaptative limite le déplacement relatif, extrémité du batteur comprise, à 49 % du rayon par sous-pas. Le contact corrige la pénétration et applique la restitution de l’acier ou du caoutchouc. Le portillon ferme le retour vers le lanceur.
- Les batteurs mesurent 1,11 unité de l’axe au centre de la pointe. Un batteur monte en 66 ms et redescend en 108 ms. Sa vitesse au point d’impact dépend de la distance à son axe. Les slingshots poussent plus fort au centre. Un délai de réarmement limite les allers-retours autoentretenus.
- Une bille restée dans un rayon de 0,4 unité pendant 2,15 s reçoit une impulsion, sauf en zone de retenue lorsqu’un batteur est levé. Si la situation persiste après deux impulsions, le solveur remet la bille en circulation. Une position hors limites ou un blocage dans le lanceur déclenche directement cette récupération sans consommer de bille.
- Le plateau conserve une seule bille active et deux couloirs latéraux au niveau du plan de jeu. Les rampes surélevées et le multibille restent hors de cette version. Le modèle simplifie les contacts en profondeur et ne simule pas le spin tridimensionnel.

## Présentation et personnalisation

Le fronton, les étoiles, la planète à anneaux, la nébuleuse, la bille chromée, les formes métalliques et le lettrage sont procéduraux. Le plateau utilise des meshes précalculés, des matériaux partagés et une réserve de 52 particules. Les sons originaux comprennent une boucle de huit secondes et quatorze signaux, dont les impacts métalliques, les renvois, les missions, la protection et le record. Le bus `ArcadeAudio` applique les volumes de la salle. L’intervalle minimal entre vibrations est de 120 ms par défaut. Les réglages spécifiques du Flipper restent indépendants des préférences globales.

Le thème par défaut [NeonGalaxy.asset](../Assets/Arcade/MiniGames/Pinball/NeonGalaxy.asset) porte l’identifiant `pinball.neon-galaxy`. Chaque pièce associe un emplacement stable à un identifiant d’apparence, un mesh et un matériau. On peut remplacer indépendamment le plateau, ses matériaux et textures, les rails, la bille, les deux batteurs, les bumpers, les cibles et les particules. La courbe de pulsation, les lumières, les effets sonores et l’ambiance ont leurs propres références. Le générateur de salle peut reprendre les meshes et matériaux d’un prefab extérieur alternatif sans en importer les scripts ni les colliders. Les paramètres physiques, les dimensions utiles, les missions et les points restent dans le solveur et les réglages de jeu.

## Sauvegarde et résultat

La clé `arcade.pinball.stats` utilise le JSON local versionné de `LocalData`. Elle contient le record, les parties terminées, les totaux de points, missions, impacts et secondes, le meilleur combo, la dernière partie enregistrée et les deux options spécifiques. Une donnée absente ou illisible revient aux valeurs initiales. Les champs anciens présents sont conservés, les compteurs négatifs sont ramenés à zéro et l’écriture respecte les versions plus récentes. La fiche de la salle lit le record via `MachineRecord`. Les clés des versions précédentes restent indépendantes.

La dernière perte produit un [GameResult](../Assets/Arcade/Core/GameResult.cs) immuable. Il contient un GUID de partie, l’identifiant `Pinball`, le score, la durée active, le statut de fin, l’indication de record, les missions, le meilleur combo et les impacts. Le jeu enregistre le résultat, construit le bilan puis émet `Completed` une fois. Le dernier GUID évite une réécriture immédiate du même résultat. Le panneau `SummaryPanel` permet d’étendre le bilan ultérieurement. Le calcul des tickets relèvera du service central décrit dans la [vision produit](ProductVision.md). La V3 n’intègre aucune monnaie, offre commerciale, publicité, connexion ni fonctionnalité sociale.

## Régénération et tests

Le projet inclut la scène et les assets prêts à jouer. Hors du mode Play, **Tools > Arcade > Generate Pinball** demande confirmation, actualise le fronton et la fiche de la salle, recrée les modèles et la scène du jeu, puis l’inscrit une seule fois dans le build. Les réglages et affectations de thème existants sont conservés. Une reconstruction complète de la salle se fait séparément avec **Generate Arcade Room**. Garder les variantes personnalisées hors de `Generated`.

Pour reconstruire volontairement dans une copie de travail, utiliser la première commande ci-dessous. Les deux autres produisent les contrôles visuels. Définir `UNITY` et exécuter les deux suites comme indiqué dans le [README](../README.md#vérifier). Un périphérique graphique est nécessaire pour les aperçus.

```sh
"$UNITY" -batchmode -projectPath "$PWD" -executeMethod Arcade.Editor.RoomGenerator.PinballBatch \
  -replacePinball -logFile "$PWD/Logs/generate-pinball.log" -quit
"$UNITY" -batchmode -projectPath "$PWD" -executeMethod Arcade.Editor.RoomPreview.Batch \
  -logFile "$PWD/Logs/room.log" -quit
"$UNITY" -batchmode -projectPath "$PWD" -executeMethod Arcade.Editor.PinballPreview.Batch \
  -logFile "$PWD/Logs/pinball.log" -quit
```

Les PNG sont écrits dans `Logs/Previews` et `Logs/Previews/Pinball`. Inspecter les images et les journaux avant de les reporter dans la documentation. Les 54 fichiers de métadonnées du module ont conservé les mêmes empreintes après régénération.

## Bilan historique de la V3 sur Mac

Les [mesures V3.1 et les trois vidéos](Gameplay-V3.1.md) détaillent le réglage actuel. Les résultats ci-dessous correspondent au plateau d’origine.

Essais exécutés avec Unity **6000.7.1f1** dans une copie isolée pour préserver le projet ouvert. Les résultats XML et journaux locaux sont regroupés sous `Logs/ArcadeV3`, hors Git.

| Vérification | Résultat |
| --- | --- |
| EditMode | 48 sur 48, dont 13 pour le Flipper. Initialisation, points, missions, combo, protection, pause, résultat, données anciennes ou corrompues, apparences, collisions et récupération. |
| PlayMode | 21 sur 21, dont 4 pour le Flipper. Fiche, règles, événements tactiles simultanés, clavier, perte de focus, abandon, reprise, redémarrage, résultat et retour à la salle. |
| Rejouer | Six parties consécutives, six GUID distincts, un résultat par partie, nombre de modèles stable et deux sources audio. |
| Rythmes et transitions | Trois allers-retours avec les mêmes commandes à 30, 60 et 120 images/s simulées. Positions, points et états concordants aux instants comparés. Musique, modèle et contrôleur libérés à chaque sortie, nombre de sources de la salle stable. |
| Compatibilité | 108 matchs d’Air Hockey. 3 000 tirs de Basketball résolus et revenus, dont trois récupérations automatiques. Aucune étape invalide du Basketball. |
| Rendus | Contrôle du profil Mobile sur la salle et les trois jeux. Aucune erreur de compilation C# ou de shader du projet détectée. |

### Simulation du plateau

Le [test de simulation](../Assets/Arcade/Tests/PinballPhysicsTests.cs) varie la force de lancement et le moment des appuis avec 360 graines reproductibles. Un quart des parties se joue sans appui sur les batteurs. Les autres utilisent des réactions simples, parfois volontairement absentes. Le contrôle observe les positions, la vitesse, le total des événements de score et la fin de partie avant 900 secondes simulées par essai. Cette limite est propre au test.

| Mesure | Résultat |
| --- | ---: |
| Parties terminées | 360 sur 360 |
| Lancements et protections consommées | 1 159 et 79 |
| Temps de jeu actif cumulé | 40 049,8 s |
| Impacts comptabilisés et missions réussies | 75 450 et 8 677 |
| Scores extrêmes et plus long combo | 1 925 à 1 906 200 points, série de 80 |
| Impulsions de déblocage | 11 |
| Remises en circulation forcées, états hors limites, écarts de score | 0 |
| Pas de physique et durée du test sans rendu | 7 210 183 pas en 6,849 s |

Les premiers essais ont révélé un passage derrière une charnière et des renvois répétitifs. Des guides inférieurs ferment ce passage et la force du slingshot dépend du point de contact. Les résultats du tableau correspondent au réglage final. Les scores simulés renseignent sur la stabilité du jeu. L’équilibrage et le plaisir de jeu demandent des essais humains.

### Performances et limites

Avec le profil Mobile sur **Apple M1 Pro**, le diagnostic a mesuré **2,85 ms par image en moyenne** pour 60 rendus Metal à 900 × 1 950 après huit images de chauffe. Il avance la partie, met à jour le Canvas, rend hors écran et relit un pixel pour synchroniser le GPU. Ce coût inclut la lecture et exclut une boucle complète d’application sur iPhone. Les vérifications de durée de vie des objets ne quantifient ni la mémoire native totale ni les allocations de longue durée.

La cible sur appareil reste **60 images/s**, soit environ **16,7 ms** par image. La latence tactile, la mémoire, l’autonomie et la chauffe sur iPhone restent à mesurer.

### Compilation iOS

Unity a exporté la salle, la scène d’exemple conservée et les trois jeux dans `Builds/iOS-V3`. Le rapport de build indique zéro erreur et un avertissement lié à l’absence d’envoi des symboles natifs à Unity Cloud. Les shaders Chrome et Galaxy sont compilés pour le build. Les diagnostics de suppression de variantes URP concernent notamment des shaders de terrain et de réalité virtuelle inutilisés.

**Xcode 27.3** avec le SDK iOS 27.3 a compilé la cible `Unity-iPhone` en Debug pour une destination iOS générique, signature désactivée pour ce contrôle. Le binaire produit est arm64, en portrait, avec l’identifiant `com.guillaumeminault.arcade` et iOS 16.0 minimum. L’export livré conserve la signature automatique et l’équipe du projet précédent.

Xcode signale des API Unity dépréciées, des objets intermédiaires IL2CPP ciblant iOS 11 qui déclenchent un avertissement de libc++, et des étapes de scripts sans sorties déclarées. L’icône App Store 1 024 × 1 024 reste à fournir avant distribution. Aucun appareil n’a été utilisé pour cette compilation. Les exports antérieurs restent dans leurs dossiers respectifs.

## Essais sur iPhone

1. Relever les records des jeux existants et les volumes. Ouvrir `Builds/iOS-V3.1/Unity-iPhone.xcodeproj`, sélectionner **Unity-iPhone**, conserver la même équipe de signature et choisir l’iPhone. Utiliser **Run** par-dessus la version précédente sans désinstaller l’application.
2. Contrôler les volumes, les statistiques, les trois fiches, le zoom, le recentrage et les transitions. Faire une partie d’Air Hockey et une manche de Basketball.
3. Vérifier la lisibilité de la bille et du score, notamment sur petit écran et près de l’encoche et de l’indicateur d’accueil. Essayer lancer court, maintien, glissement et relâchement. Tester les deux pouces simultanément et les changements rapides.
4. Vérifier la protection de chaque bille, la retenue sur batteur, les retours latéraux, les missions, les combos et les pertes au centre. Évaluer la vitesse, les angles, la force des renvois et la difficulté.
5. Contrôler les volumes et vibrations activés puis coupés, le mode silencieux, l’écoute au casque, les interruptions et la reprise après verrouillage. Tester les options depuis la pause.
6. Battre le record, rejouer, quitter, relancer l’application et vérifier la fiche. Vérifier qu’un abandon ou un redémarrage ne crédite aucune partie.
7. Sur plusieurs séries de parties et d’allers-retours en salle, mesurer les temps CPU et GPU, les pics d’allocations, la mémoire résidente et la chauffe avec le Profiler et Instruments. Comparer les effets normaux et réduits et relever les chutes durables sous 60 images/s.
