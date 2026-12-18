# Air Hockey · V1

## Jouer

Dans la salle, choisir la table, toucher **Jouer** puis choisir un mode. Le premier à sept buts gagne. Le joueur cyan est en bas, le rose en haut. Le premier engagement revient au joueur du bas. Après chaque but, les maillets reviennent à leur position initiale et le palet repart vers le joueur qui vient d’encaisser.

| Mode | Contrôle |
| --- | --- |
| Solo | Sélectionner une difficulté. Glisser sur la moitié inférieure pour déplacer le maillet cyan. |
| Deux joueurs | Se placer de part et d’autre du même téléphone. Poser un doigt sur chaque moitié. Le score de chaque joueur est affiché en premier de son côté. |
| Souris | Maintenir le bouton gauche et glisser sur sa moitié. En local, une souris contrôle un seul maillet à la fois. |

Le maillet reste en place au relâchement. Commencer le geste sur le maillet pour une frappe rapide. Un contact éloigné entraîne un rattrapage limité. Traverser la ligne avec le doigt ne transfère jamais le contrôle à l’autre joueur. Les contacts maintenus pendant un but sont repris après le délai d’engagement.

**Pause** ou Échap donne accès à la reprise, au redémarrage et à la sortie. Un abandon en cours de partie doit être confirmé. La perte de focus met en pause une rencontre encore indécise. La reprise reste manuelle. Le bouton **Rejouer** garde le même mode et la même difficulté.

## Aperçus Unity

| Écran | Capture |
| --- | --- |
| Préparation | [Menu](Previews/AirHockey/Menu.png) · [Difficulté](Previews/AirHockey/Difficulty.png) · [Décompte](Previews/AirHockey/Countdown.png) |
| Match | [Solo](Previews/AirHockey/Playing.png) · [Local](Previews/AirHockey/Local.png) · [But](Previews/AirHockey/Goal.png) · [Pause](Previews/AirHockey/Pause.png) |
| Résultats | [Victoire](Previews/AirHockey/Victory.png) · [Statistiques](Previews/AirHockey/Statistics.png) |

Les captures sont des rendus Metal réalisés dans Unity sur Mac avec le profil Mobile. Le script de capture joue des matchs en mémoire avec deux IA et des graines connues. Il conserve les résultats de cette simulation jusqu’à la capture des statistiques. Il ne lit ni ne modifie les statistiques du joueur. Les marges iOS sont simulées.

## Architecture

Le module se trouve dans [MiniGames/AirHockey](../Assets/Arcade/MiniGames/AirHockey). Le chemin de la scène est inscrit dans la définition de la machine. La salle active le bouton de lancement selon sa disponibilité et charge la destination avec un fondu. Le jeu reste indépendant des deux autres bornes.

| Élément | Rôle |
| --- | --- |
| `AirHockeyGameController` | Instancie une `GameSession` par match, implémente `IMiniGame`, lit les commandes, avance le temps et répartit les événements. |
| `AirHockeyRules` | Gère Loading, Ready, Countdown, Playing, GoalScored, Paused et MatchFinished. Seul Playing accepte un but. Le premier événement bloque toute répétition. |
| `AirHockeyPhysics` | Maintient les positions, les vitesses, les contraintes et la détection des buts. La méthode Step renvoie le côté qui a encaissé. |
| `IMalletSource` | Produit une cible et une vitesse. L’entrée humaine et le bot passent par les mêmes limites. |
| `AirHockeyInputController` | Projette un rayon sur le plan de jeu et associe chaque contact selon sa zone initiale. Un second contact sur la même moitié ne vole pas le premier. |
| `AirHockeyAIController` | Planifie les déplacements à partir du palet et du maillet observés. Ne modifie jamais la simulation directement. |
| `AirHockeyView`, `AirHockeyUI` | Assurent cadrage, modèles 3D, HUD, boutons, score et effets. Le jeu emploie la vue orthographique verticale. Seul le menu incline la table. |
| `AirHockeyAudio` | Synthétise les sons du jeu une fois à l’entrée. Utilise le bus audio de la salle et ses préférences haptiques. |
| `AirHockeyStatistics` | Calcule et conserve les résultats locaux terminés, séparés par mode. |

Le modèle de la salle fournit les meshes du palet et des deux maillets. Le générateur ajoute des détails lumineux, des ombres de contact, les cages et le cadre. Le shader `Arcade/Rink` dessine les lignes et la microperforation de la glace. Le rendu réutilise les shaders de la V0, un éclairage directionnel et un bloom modéré. Une réserve de 64 éléments sert aux impacts, aux traînées et aux célébrations. Les boutons et les particules sont réutilisés pendant les revanches.

## Physique et réglages

Sélectionner [Settings.asset](../Assets/Arcade/MiniGames/AirHockey/Settings.asset) dans l’inspecteur. Les distances sont exprimées en unités de table, les vitesses en unités par seconde, les masses en kilogrammes et les temps en secondes. Après une modification de géométrie, régénérer la table. Pour les autres essais, modifier l’asset hors du mode Play puis lancer une nouvelle partie.

Le solveur C# utilise `UnityEngine.Vector2` sur les axes X et Z. Le rendu 3D suit l’état calculé. Aucun Rigidbody dynamique ni changement global de PhysX n’est nécessaire. Un accumulateur avance à pas fixe, indépendamment de la fréquence d’affichage. La simulation borne le rattrapage à 75 ms par image afin de ne pas convertir une longue interruption en frappe instantanée.

Chaque pas calcule le premier instant de contact avec les bandes, les coins biseautés, les poteaux et les maillets mobiles. La vitesse relative est décomposée selon la normale et la tangente. L’impulsion tient compte des masses et de la restitution. Le solveur traite le temps restant après le rebond, dans la limite de dix contacts par pas. Le centre du disque doit franchir la ligne dans l’ouverture pour marquer. La compression simultanée des deux maillets bloque la composante de mouvement qui fermerait l’espace autour du disque.

| Réglage initial | Effet attendu |
| --- | --- |
| `width` 6, `length` 10,15, `goalWidth` 2,64 | Une ouverture plus grande augmente la fréquence des buts. |
| `puckRadius` 0,235, `malletRadius` 0,475 | Des rayons plus grands simplifient les interceptions et réduisent les passages libres. |
| `frequency` 120 | Deux pas par image à 60 images/s. Une hausse sollicite davantage le CPU. |
| `mass` 0,032, `malletMass` 0,285 | Le rapport des masses agit sur l’impulsion transmise au palet. |
| `restitution` 0,955, `strikeRestitution` 0,77 | Modulent le rebond normal respectivement contre les bandes et les maillets. |
| `friction` 0,016, `damping` 0,105 | La première agit sur la composante tangentielle au contact. Le second ralentit le palet pendant la glisse. |
| `puckSpeed` 14,8, `malletSpeed` 14,5, `grabSpeed` 4,8 | Plafonds du palet, du geste et du rattrapage au premier contact. |
| `stuckSeconds` 1,65, `releaseSpeed` 2,25 | Une immobilité prolongée, une compression persistante ou plusieurs secondes de trajet purement latéral déclenchent une petite impulsion de dégagement. |
| `countdown` 3, `goalDelay` 1,3, `serveDelay` 0,72 | Décompte initial, durée du signal de but et attente de remise en jeu. |
| `winningScore` 7, `serveSpeed` 1,2 | Score cible et vitesse de départ. |
| `effects` 1, `hapticStrength` 0,75, `hapticCooldown` 0,14 | Taille des effets, intensité haptique et intervalle minimal des vibrations d’impact. |

## IA hors ligne

Le bot raisonne dans un repère où sa cage se trouve en haut. Il revient en défense, prédit le point d’interception et replie la trajectoire selon les bandes latérales. En attaque, il se place derrière le palet avant de s’engager vers un bord du but ou une cible réfléchie sur une bande. Sa décision reste valable pendant un court intervalle. Les erreurs, le délai de réaction et la vitesse limitée rendent les changements de direction exploitables.

| Niveau | Réaction de base | Vitesse | Anticipation | Erreur | Choix d’un tir indirect |
| --- | ---: | ---: | ---: | ---: | ---: |
| Facile | 225 ms | 4 | 0,28 | 0,61 | 3 % |
| Normal | 150 ms | 6,15 | 0,64 | 0,45 | 23 % |
| Difficile | 96 ms | 7,3 | 0,86 | 0,21 | 23 % |

La probabilité porte sur le choix de la cible offensive. Le résultat réel dépend de l’angle de collision. Les champs `reaction`, `speed`, `prediction`, `error`, `bankChance` et `aggression` sont réglables séparément dans chaque profil.

## Données locales

`LocalData` sérialise les résultats dans PlayerPrefs, sous la clé stable `arcade.airhockey.stats`. Le schéma porte un champ `version`. Les ajouts de champs conservent leurs valeurs par défaut au chargement d’un ancien enregistrement. Prévoir une migration explicite avant tout renommage ou changement de type.

Le dernier but valide la partie avant les effets de fin. Un match abandonné ou recommencé avant le point décisif ne compte pas. La durée mesure le temps de jeu actif, sans pauses, décomptes ou animations de but. Seul le solo contribue aux victoires, défaites, buts pour et contre, taux de victoire, séries, records de temps et victoires par niveau. Les parties locales et buts de chaque côté ont leurs propres compteurs. Une partie locale n’interrompt pas la série solo. Aucune synchronisation distante.

## Génération et tests

Les deux scènes sont livrées. Pour reconstruire, utiliser **Tools > Arcade > Generate Air Hockey**. La confirmation concerne les modèles et la scène dans `MiniGames/AirHockey/Generated`, la fiche Air Hockey et la liste des scènes. L’asset de réglages est créé uniquement s’il manque. Sauvegarder les retouches de scène ailleurs avant de reconstruire. Le générateur de salle conserve l’activation du jeu.

Pour lancer les tests, suivre le [README](../README.md). Pour reconstruire dans une copie de travail, utiliser ces commandes avec la variable `UNITY` du README. La deuxième commande seule permet de recréer les captures sans reconstruire la scène.

```sh
"$UNITY" -batchmode -projectPath "$PWD" -executeMethod Arcade.Editor.RoomGenerator.HockeyBatch \
  -replaceHockey -logFile "$PWD/Logs/hockey-generate.log" -quit
"$UNITY" -batchmode -projectPath "$PWD" -executeMethod Arcade.Editor.HockeyPreview.Batch \
  -logFile "$PWD/Logs/hockey-preview.log" -quit
```

Les PNG sont dans `Logs/Previews/Hockey`. Inspecter les images et le journal avant de mettre à jour les captures documentaires. Les simulations EditMode font jouer 36 matchs par niveau face à un bot normal avec des graines fixes. Elles contrôlent les positions, les vitesses et la fin à sept buts. Une autre épreuve emploie 50 000 pas de commandes aléatoires. Le PlayMode couvre les entrées virtuelles, les transitions, la pause, les confirmations, six parties consécutives et le retour. Le nombre d’objets et de sources audio est contrôlé à chaque revanche. Ces contrôles ne mesurent pas la consommation mémoire sur la durée.

### Résultats de la V1

Avec Unity 6000.7.1f1, 24 tests EditMode et 8 tests PlayMode ont réussi, y compris les tests de la salle. Les 108 matchs simulés ont atteint sept buts. Sur 1 192 086 pas de simulation et 1 145 buts, le dispositif de dégagement a été sollicité 34 fois.

| Adversaire en haut | Victoires face au bot Normal du bas | Dégagements automatiques |
| --- | ---: | ---: |
| Facile | 2 sur 36 | 3 |
| Normal | 17 sur 36 | 11 |
| Difficile | 28 sur 36 | 20 |

Le build macOS arm64 a été compilé et sa signature locale vérifiée après extraction. Le projet iOS a compilé dans Xcode en Debug pour une destination iOS générique, sans signature. Le binaire indique iOS 16.0 minimum, comme la V0. Le compilateur signale que certains fichiers intermédiaires IL2CPP sont compilés avec une cible iOS 11, ainsi que des API Unity dépréciées. Il manque l’icône App Store 1024 × 1024 pour une éventuelle distribution. Les tests de jeu ont été réalisés dans Unity sur Mac. L’utilisateur a ensuite validé la V1 sur iPhone.

## Compilation et validation sur appareil

L’export local est dans `Builds/iOS-V1/Unity-iPhone.xcodeproj`. Dans la cible **Unity-iPhone**, contrôler l’équipe et la signature automatique, choisir l’iPhone puis lancer **Run**.

Pour refaire un build, dans Build Profiles, conserver `ArcadeRoom` en premier et inclure `AirHockey`. Choisir macOS Apple Silicon pour un test Mac ou le profil iOS avec Metal et IL2CPP pour Xcode. Exporter dans un dossier distinct de l’export V0. Depuis la V2, les réglages Unity contiennent l’identifiant iOS `com.guillaumeminault.arcade` et l’équipe de la V1. Conserver la scène Basketball lors de l’export du projet actuel.

Sur appareil, essayer plusieurs séries avec et sans vibrations. Vérifier la réactivité sur les bords, les contacts qui se croisent, les changements d’application, le maintien des doigts pendant les remises en jeu et la persistance après relance. Mesurer les temps CPU et GPU, les allocations et la chauffe en visant 16,7 ms par image. L’intensité ressentie des vibrations et la latence audio dépendent du matériel.

Pour équilibrer, isoler un paramètre à la fois. Commencer par `grabSpeed` et `malletSpeed` si le suivi semble lent, puis `puckSpeed` si le palet devient difficile à suivre. Ajuster `damping` et `restitution` pour la longueur des échanges. Affiner enfin `reaction` et `error` avec des joueurs humains. Les résultats entre bots servent à détecter les régressions et ne prédisent pas un taux de victoire humain.
