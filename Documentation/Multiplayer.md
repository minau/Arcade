# Multijoueur local · Arcade V5.0

Le [bilan du correctif V4.0.1](Multiplayer-V4.0.1.md) décrit les mesures sur iPhone et iPad, le chemin de proximité et le diagnostic intégré.

La V5.0 utilise le protocole 7. La salle comporte cinq machines. La sélection de **Sausage Slide** est visible par les deux joueurs, avec une indication de jeu solo. Il faut quitter la salle partagée pour y jouer. Les duels restent réservés aux quatre autres machines.

## Démarrer à deux

Les deux appareils ouvrent la même version sur le même Wi-Fi. Le jeu fonctionne sans Internet. Le réseau doit autoriser les échanges entre clients. Les modes solo et le jeu sur écran partagé restent disponibles sans accès au réseau local.

1. Dans la [salle](Previews/Portrait.png), ouvrir [Multijoueur](Previews/Multiplayer.png). Le [menu Air Hockey](Previews/AirHockey/Menu.png) propose aussi un raccourci vers cette fenêtre. Saisir un pseudo de 12 caractères maximum, mémorisé sous `arcade.lan.nickname`.
2. Choisir **Héberger une salle**. L’autre joueur choisit **Rejoindre une salle** et touche le nom de l’hôte. Autoriser le réseau local sur les deux appareils. Entre appareils Apple, privilégier **Proximité Apple**. Si la liste reste vide et si le réseau autorise les échanges entre clients, saisir l’IPv4 et le port affichés chez l’hôte.
3. Vérifier les pseudos dans l’ordre hôte puis invité, le statut **Connectés** et le compteur **2/2**. La sélection de l’hôte éclaire la machine chez l’invité tant que celui-ci n’a pas sa propre fiche ouverte.
4. L’hôte sélectionne la machine et touche **Inviter**. Au Basketball, il choisit le [défi](Previews/NetworkModes.png). Sur Neon Reflex, il choisit Contre-la-montre ou Survie. L’invité accepte ou refuse. L’Air Hockey conserve la vue inversée avec le maillet du joueur en bas.
5. Pour le Basketball, le Flipper et Neon Reflex, chacun joue sur son terrain et voit les deux scores en direct. La pause s’applique aux deux appareils. Chaque joueur peut reprendre ou demander le retour commun à la salle.
6. Les deux joueurs doivent toucher **Rejouer** pour relancer le même défi. Pour changer de machine, choisir **Retour à la salle**. **Quitter** dans la salle coupe la connexion. Les modes hors connexion restent accessibles en dehors de la salle partagée.

## Duels de score V4.2

| Défi | Règles |
| --- | --- |
| [Basketball · Contre-la-montre](Previews/Basketball/Duel.png) | 60 secondes chacun. Le panier mobile, les séries, les bonus et les tirs déjà partis suivent les règles solo. |
| Basketball · Série infinie | Chacun continue jusqu’au premier échec. La plus longue série gagne. |
| [Flipper · Neon Galaxy](Previews/Pinball/Duel.png) | Trois billes chacun avec la protection au lancement, les missions, les combos et les multiplicateurs habituels. Le plus grand score gagne. |
| [Neon Reflex · Contre-la-montre](NeonReflex.md) | Même séquence pendant 30 secondes. Le score le plus élevé gagne. |
| Neon Reflex · Survie | Trois vies chacun. Le dernier en jeu gagne. À durée identique au pas près, le score départage les joueurs. |

Le premier joueur à terminer voit le score évoluer en attendant son adversaire. Une égalité est possible. Le [résultat du Basketball](Previews/Basketball/DuelResults.png) et le [résultat du Flipper](Previews/Pinball/DuelResults.png) incluent les victoires, nuls, défaites et le meilleur score personnel du défi. Le bilan Wi-Fi est enregistré uniquement à la fin confirmée, une fois par appareil. Les clés locales sont `arcade.lan.stats.TimeTrial`, `arcade.lan.stats.Endless`, `arcade.lan.stats.Pinball`, `arcade.lan.stats.ReflexTime` et `arcade.lan.stats.ReflexSurvival`. Les parties interrompues ne comptent pas. Les sauvegardes solo et sur écran partagé sont indépendantes.

[ScoreDuel](../Assets/Arcade/Multiplayer/ScoreDuel.cs) transmet les événements de l’invité à l’hôte dans l’ordre avec le numéro de manche et le nombre de pas de simulation écoulés. Les contrôles et la physique restent locaux. L’hôte reproduit les règles de score à 120 Hz pour le Basketball et Neon Reflex et 180 Hz pour le Flipper. Il vérifie la séquence, l’état, les tirs et les fins de partie. Il ne recalcule pas les collisions physiques de l’autre appareil. Les contacts et les résultats des tirs supposent donc un partenaire de confiance.

### Vérifier Neon Reflex

Avec un lecteur Mac de développement V5.0, démarrer une instance avec `-reflexHost` et une autre avec `-reflexGuest`. Le parcours [DuelSmoke](../Assets/Arcade/Validation/DuelSmoke.cs) joue un contre-la-montre à égalité et deux survies avec inversion du gagnant. Il vérifie la pause, la reprise, le résultat, la revanche et le retour. Les deux journaux doivent afficher `REFLEX PASS 3`. Vérifier l’IPv4 réellement utilisée sur la ligne `DUEL discovery`. Ces contrôles s’effectuent sans écrire de statistiques.

### Validation de la V4.1

- Unity a exécuté 83 tests EditMode et 25 tests PlayMode. Les quatre séries de rendus Unity ont été produites sur Mac.
- Sur Mac, les deux instances du [scénario de duel](../Assets/Arcade/Validation/DuelSmoke.cs) ont lancé cinq matchs via l’IPv4 locale annoncée par Bonjour. Utiliser les options `-duelHost` et `-duelGuest` du lecteur de développement. Les deux scénarios de régression Air Hockey, normal et perturbé, ont également réussi.
- Sur l’iPhone 12 et l’iPad Air M4, cinq matchs par hôte ont emprunté **Proximité Apple**. Chaque série inclut un contre-la-montre, deux séries infinies et deux parties de Flipper, avec pauses, reprises, votes et retours en salle. Les journaux sont conservés dans `Logs/ArcadeV4.1`.
- Les scénarios automatisés accélèrent le déroulement des parties, déclenchent les commandes par code et désactivent la sauvegarde des résultats. L’export iOS livré exclut le pilote d’essai. Pour la validation manuelle, vérifier les gestes, les scores en direct, une interruption en cours de jeu et le bilan après relance. Les essais physiques ont utilisé un iPhone et un iPad.

## Transport et salle

[LanHub](../Assets/Arcade/Multiplayer/LanHub.cs) survit aux transitions de scène. Il ne crée de pilote réseau qu’à l’ouverture d’une session. L’hôte lance un serveur NGO sur son appareil et joue directement dans la scène. Un seul identifiant client distant est accepté. Le chargement de scènes NGO et la création de personnages réseau sont désactivés. Les fondus et scènes d’Arcade restent en charge de la présentation.

[UnityLanLink](../Assets/Arcade/Multiplayer/UnityLanLink.cs) emploie Netcode for GameObjects 2.14.0 et Unity Transport 6.7.0 intégré à Unity 6000.7.1f1. L’interface `ILanLink` expose envoi, réception, connexion, perte de connexion, horloge serveur et RTT. Un autre transport pourrait remplacer l’adaptateur et la découverte dans le point de création de `LanHub`. Le pilote ne dépend d’aucune assembly de jeu. Aucun Relay, Lobby, Authentication, hébergement externe ou compte.

[BonjourRooms](../Assets/Arcade/Multiplayer/BonjourRooms.cs) utilise DNS-SD sur macOS et iOS. L’hôte publie le service `_arcade4._udp` dans le domaine local avec le port et un champ TXT `ip`. L’invité parcourt et résout les annonces. Unity interroge sans attente les descripteurs sur le thread principal. L’annonce s’arrête quand la salle est complète. L’interface privilégie en0. La connexion manuelle accepte les IPv4 privées, les adresses de liaison locale et la boucle locale pour les essais sur un Mac. La saisie manuelle reste limitée à IPv4. Le chemin de proximité Apple utilise IPv6. Aucun mécanisme de traversée NAT, de chiffrement applicatif ou de contrôle d’identité n’est ajouté. Utiliser un réseau de confiance. Les pseudos et l’adresse d’hébergement sont visibles sur le LAN.

La salle de révision 3 est la scène 3D préconstruite, identique sur les deux appareils. Le propriétaire, les présences et la machine sélectionnée viennent du réseau. Les mouvements de caméra restent indépendants. Une future personnalisation pourra ajouter un état initial versionné après `Welcome`, puis des changements fiables émis par l’hôte. La V4 ne transmet aucun modèle 3D.

## Protocole

[LanSession](../Assets/Arcade/Multiplayer/LanSession.cs) filtre par rôle, phase et numéro de manche. Le client présente `7|pseudo` en UTF-8 à l’approbation. L’hôte refuse la mauvaise version ou une salle pleine. Les messages NGO sans nom transportent une structure fixe par copie mémoire, avec le pseudo UTF-8 ajouté à `Welcome`. Les deux versions doivent partager la disposition de `Packet` et les valeurs des énumérations. Incrémenter le protocole à chaque rupture de compatibilité.

| Messages | Livraison et comportement |
| --- | --- |
| Welcome, Focus, Away, Present | Fiable ordonnée. Version du protocole, révision de salle, propriétaire, sélection et disponibilité. |
| Invite, Accept, Decline, Cancel | Fiable ordonnée. L’hôte numérote les invitations et annule après 30 s. |
| Load, Ready, Start | Fiable ordonnée. Les deux scènes confirment leur initialisation. Retour après 25 s de chargement incomplet. Départ sur l’horloge serveur à au moins 450 ms ou deux RTT, puis décompte du jeu. Neon Reflex reçoit la graine dans `Load.b` et décompte 2 s. |
| PlayEvent | Fiable ordonné de l’invité vers l’hôte. Lancement, résolution de tir, contact, perte de bille, appui sur une case, horloge ou fin individuelle. |
| Progress | Fiable ordonné de l’hôte vers l’invité. Scores confirmés, nombre de billes ou de vies et état du joueur hôte. En Survie, `seq` porte le temps de l’hôte en pas de 1/120 s, également dans `Result`. |
| Input | Non fiable. L’invité envoie la cible, la vitesse, le numéro de séquence, la phase et le score de référence. |
| Snapshot, Impact | Non fiable. L’hôte indique séquence, dernière commande traitée, positions, vitesse du palet, phase, score, service et temps. Les impacts sont des effets audiovisuels. |
| Change, Pause, Resume, Result | Fiable ordonnée. L’hôte confirme les changements de phase, chaque but et le résultat. Les positions périodiques ne changent pas le score. |
| Again, Return, Close | Fiable ordonnée. Deux votes déclenchent un nouveau chargement logique avec un autre numéro. Retour et fermeture sont distincts. La perte du transport reste détectable sans message final. |

## Physique et affichage

Le [contrôleur réseau](../Assets/Arcade/MiniGames/AirHockey/Runtime/AirHockeyGameController.Network.cs) réutilise le [réglage existant](../Assets/Arcade/MiniGames/AirHockey/Settings.asset) à 120 Hz et le premier à sept buts. Seul l’hôte valide les collisions, les buts et le résultat. La cadence réseau cible 60 Hz par sens avec au plus un envoi périodique par image. Les performances de rendu peuvent donc limiter cette cadence.

[HockeyStream](../Assets/Arcade/MiniGames/AirHockey/Runtime/HockeyStream.cs) refuse les séquences dépassées, les valeurs non finies et les vitesses hors limites. L’hôte contraint la cible au camp autorisé et immobilise le maillet distant après 220 ms sans commande. L’invité tourne les coordonnées de 180°, permute les scores et prédit son seul maillet. Il rejoue au plus 64 commandes non acquittées depuis le dernier changement d’état. Le doigt garde la main pendant le geste et la correction s’applique progressivement au relâchement.

L’invité conserve 24 états et utilise le temps de simulation de l’hôte dans chaque échange. Sa marge d’interpolation habituelle de 25 ms augmente progressivement jusqu’à 60 ms quand les paquets arrivent par groupes espacés de plus de 120 ms. Cette réserve se résorbe quand le rythme redevient stable.

La V4.0.2 arrêtait le palet à la première bande ou après 80 ms à vitesse maximale. La V4.0.3 repart du dernier état connu sur une table de prévisualisation réutilisée. Pendant au plus 330 ms, cette table reproduit les rebonds par pas de 1/120 s et une fraction de pas pour le rendu. Elle rejoue les commandes locales en attente et amortit le mouvement estimé du maillet adverse sur 160 ms. Un but anticipé bloque le palet à la ligne en attendant la confirmation ou la correction de l’hôte. Aucun son, score, effet ou enregistrement ne provient de la prévision. L’affichage étale la correction de trajectoire sur plusieurs images et limite le déplacement par image, y compris si le message de but précède la dernière position. Les changements de phase et la reprise après pause réinitialisent cet historique. Le format des messages reste identique.

Les matchs réseau terminés ajoutent les champs `lanWins`, `lanLosses`, `lanScored` et `lanConceded` à la clé existante `arcade.airhockey.stats`. Le nombre de matchs et le taux de victoire sont calculés séparément. Le total historique solo et écran partagé reste inchangé. Le résultat est enregistré une fois par partie terminée. Une interruption avant le résultat n’attribue ni victoire ni défaite. Il n’existe pas de transaction distribuée si le lien disparaît exactement pendant l’envoi du résultat final.

## Mesures V4.0.3

Les 74 tests EditMode et les 24 tests PlayMode ont réussi. Les nouveaux cas de l’Air Hockey couvrent les tirs contre les bandes à 60 et 120 images/s avec 300 ms entre états, la fin de la prévision et la reprise après une entrée dans le but démentie par l’hôte. Le plafond de vitesse passe de 16,5 à 14,8 m/s et la restitution des frappes de 0,81 à 0,77 dans tous les modes. Le service et les maillets gardent leur vitesse.

Sur Mac, deux processus ont joué deux matchs puis vérifié une interruption dans chaque scénario. Les deux scénarios ont utilisé l’IPv4 de l’interface locale annoncée par Bonjour. Le second retarde de 50 ms les échantillons de chaque sens et en écarte un sur dix. Les quatre processus ont terminé avec le code 0.

Sur l’iPhone 12 et l’iPad Air M4, les tests sont passés par **Proximité Apple** avec une inversion des rôles. Le [scénario](../Assets/Arcade/MiniGames/AirHockey/Runtime/LanSmoke.cs) lance un tir oblique rapide puis vise un maillet en mouvement. Il compte les images entre 350 ms après le début de l’échange et 300 ms avant le placement artificiel du palet, ou jusqu’au but si celui-ci survient plus tôt. Une compilation de mesure a aussi rejoué le calcul du palet de la V4.0.2 en parallèle, avec les mêmes vitesses et les mêmes paquets. Seule la nouvelle version est affichée. La livraison iOS exclut ce scénario et la copie du calcul précédent.

| Invité | Images analysées | Images presque immobiles avant → après | Grands sauts avant → après |
| --- | ---: | ---: | ---: |
| iPad | 611 | 101 → 0 | 8 → 2 |
| iPhone | 570 | 115 → 10 | 12 → 2 |
| Total | 1 181 | 216 → 10 | 20 → 4 |

Sur les quatre matchs, 837 images analysées correspondent à une vitesse reçue supérieure à 7 m/s. Le plus grand intervalle entre arrivées atteint 284,3 ms. Le 95ᵉ percentile de la durée d’image Unity varie de 16,73 à 17,35 ms selon le match, légèrement au-dessus de la cible de 16,7 ms.

Une image presque immobile correspond à un déplacement inférieur à 10 % du déplacement attendu, un grand saut à plus de 220 %. La référence est la dernière vitesse reçue multipliée par la durée de l’image, pour une vitesse supérieure à 0,5 m/s. Un rebond peut faire naturellement varier cette mesure. Les compteurs décrivent ces échanges automatisés. Ils ne mesurent ni le délai entre le toucher et l’écran, ni la durée du rendu GPU. Des corrections restent possibles en cas de contact imprévisible ou de coupure prolongée.

Pour vérifier le ressenti, alterner les tirs directs et les tirs contre les bandes, reprendre après un but et après une pause, puis échanger les rôles. Les journaux de cette version se trouvent localement sous `Logs/ArcadeV4.0.3`.

## Mesures historiques de la V4.0.2 sur iPhone et iPad

Les deux appareils ont échangé par **Proximité Apple** sur l’interface `awdl0`. La fréquence moyenne de réception des états masque des intervalles de 283 à 301 ms sans nouvel état pendant les premiers échanges. L’ancien affichage interpolait selon les heures de réception. Plusieurs états reçus sur la même image se retrouvaient au même instant, ce qui alternait immobilité et rattrapage brusque. Le correctif utilise l’horloge de l’hôte et demande aussi à iOS la classe de service `responsive_data` pour ces données interactives. Cette demande ne garantit aucun délai.

Le scénario de mesure de la V4.0.2 rejouait l’ancien calcul de position sur les mêmes paquets que le nouvel affichage. Les compteurs portent sur le palet lors des premières 0,25 à 2,6 secondes de chaque premier échange, avant les placements artificiels utilisés pour finir les matchs. Une image presque immobile correspond à moins de 10 % du déplacement attendu, un grand saut à plus de 220 %. La référence est la dernière vitesse reçue multipliée par la durée de l’image, pour une vitesse supérieure à 0,5 m/s.

| Invité | Images analysées | Images presque immobiles avant → après | Grands sauts avant → après |
| --- | ---: | ---: | ---: |
| iPhone 12 | 282 | 137 → 35 | 19 → 0 |
| iPad Air M4 | 282 | 125 → 33 | 20 → 3 |
| Total | 564 | 262 → 68 | 39 → 3 |

Les deux rôles ont chacun été testés sur deux matchs à sept buts avec revanche, retour en salle et interruption d’une troisième partie. Les résultats du scénario ne sont pas sauvegardés. Les contrôles automatisés Unity couvrent 71 tests EditMode et 24 PlayMode. Le binaire iOS livré exclut le scénario instrumenté.

Ces mesures isolent le calcul du mouvement sur quatre séquences courtes. Elles ne mesurent ni le retard du doigt à l’écran, ni la fluidité du GPU, ni l’effet propre de la classe de service iOS. Un changement de direction pendant une coupure peut encore entraîner une correction. Pour vérifier le ressenti, jouer deux parties manuelles en inversant l’hôte, alterner les gestes lents et les tirs puissants contre les bandes, puis comparer les reprises après un but ou une pause. Les frappes sont réglées à 16,5 m/s maximum et la restitution au maillet à 0,81 dans tous les modes. La vitesse des maillets et le service sont inchangés.

## Essai sur Mac Apple Silicon

L’archive locale `Builds/Arcade-V4.1-macOS-arm64.zip` contient un build de développement avec signature ad hoc, non notarié. On peut aussi créer un Development Build macOS arm64 avec les quatre scènes du projet, en commençant par ArcadeRoom. Pour jouer manuellement sur un Mac, ouvrir deux instances avec `open -n Arcade.app`. Utiliser des fenêtres portrait et l’adresse 127.0.0.1 pour la saisie manuelle. Deux processus sur le même Mac peuvent partager leurs PlayerPrefs. Utiliser les scénarios automatisés pour ne pas sauvegarder les résultats.

Depuis la racine du dépôt, ces commandes lancent les deux scénarios de développement à la suite. Libérer les ports de test avant le lancement.

```sh
mkdir -p Logs/ArcadeV4
dir=$(mktemp -d)
ditto -x -k Builds/Arcade-V4.1-macOS-arm64.zip "$dir"
app="$dir/Arcade.app/Contents/MacOS/Arcade"
run_arcade_pair() {
    label="$1"
    shift
    "$app" -batchmode -nographics -lanHost "$@" -logFile "$PWD/Logs/ArcadeV4/${label}Host.log" &
    host_pid=$!
    sleep 2
    "$app" -batchmode -nographics -lanGuest "$@" -logFile "$PWD/Logs/ArcadeV4/${label}Guest.log" &
    guest_pid=$!
    wait "$host_pid"
    echo "Hôte $?"
    wait "$guest_pid"
    echo "Invité $?"
    grep '^LAN ' Logs/ArcadeV4/"$label"*.log
}
run_arcade_pair normal
run_arcade_pair perturbe -lanImpair
```

[LanSmoke](../Assets/Arcade/MiniGames/AirHockey/Runtime/LanSmoke.cs) n’agit que dans le lecteur macOS de développement avec les options de rôle. Il utilise le port 47775 ou 47776 avec perturbations. Vérifier `LAN discovered` avec une adresse et un port non nul pour prouver la découverte. Après six secondes sans annonce, l’invité essaie 127.0.0.1. Pour tester cette voie, démarrer l’hôte juste après le message de découverte vide de l’invité.

Chaque processus doit sortir avec le code 0 et écrire `LAN interruption OK` et `LAN PASS 2`. Le parcours couvre le refus, la nouvelle invitation, l’acceptation, le démarrage commun, le déplacement des maillets, les buts, les résultats opposés, la revanche, le retour commun et une troisième partie interrompue. Le test déplace les maillets par les commandes du jeu et accélère les buts en plaçant le palet devant une cage côté hôte. Le solveur valide chaque franchissement. Le scénario normal ferme l’hôte, le scénario perturbé fait partir l’invité. Le nombre de matchs doit rester inchangé sur les deux appareils pendant l’interruption.

## Mesures historiques de la V4 sur Mac

En Development Build, le bouton **ms** en haut à gauche pendant le duel affiche le RTT du transport, les trous de séquence, la cadence reçue et l’amplitude de la réconciliation. Mise à jour toutes les 300 ms. L’hôte reçoit des commandes et l’invité reçoit les états. L’amplitude est la distance entre la position prédite et la cible réconciliée en unités du plateau, avant lissage.

Deux processus par session sur un même Mac, sans rendu, connectés via l’adresse locale annoncée par Bonjour. Les valeurs suivantes proviennent des deux manches de chaque série dans `Logs/ArcadeV4/clean5*.log` et `loss5*.log`. RTT moyen pendant les échanges, dernière fenêtre de fréquence d’environ une seconde, pertes cumulées sur la manche et correction moyenne puis maximale côté invité.

| Série | Score hôte | RTT hôte / invité (ms) | Commandes / états (Hz) | Manquants hôte / invité | Correction invitée (u) |
| --- | --- | --- | --- | --- | --- |
| Normale | 7–0 | 17,1 / 23,0 | 59,2 / 59,3 | 0,08 % / 0 % | 0,0022 / 0,0800 |
| Revanche | 0–7 | 16,6 / 17,0 | 58,8 / 60,2 | 0 % / 0 % | 0,0010 / 0,0400 |
| Perturbée | 7–0 | 16,4 / 6,0 | 52,9 / 46,4 | 14,61 % / 14,54 % | 0,0016 / 0,0782 |
| Revanche perturbée | 1–7 | 16,5 / 17,0 | 51,5 / 50,3 | 14,72 % / 14,54 % | 0,0022 / 0,0781 |

`-lanImpair` retarde les échantillons de 50 ms à la réception dans chaque sens, après le transport, et supprime une commande ou un état sur dix. Les impacts sont retardés. Le RTT du transport et les messages fiables ne subissent pas ce délai ajouté. Les trous de séquence comprennent les échantillons rejetés après un changement de phase. Cela explique que la proportion inutilisée puisse dépasser les 10 % injectés. Ces essais ne mesurent ni la radio Wi-Fi entre téléphones, ni le délai entre le toucher et l’écran, ni les performances GPU.

Un troisième essai sur l’application extraite de l’archive Mac a démarré l’invité avant l’hôte. Après une découverte vide, la connexion directe sur 127.0.0.1 a réussi. Les deux processus ont terminé les matchs puis contrôlé l’interruption, avec un code de sortie 0. Les journaux `directGuest.log` et `directHost.log` complètent les deux séries Bonjour. Cette vérification emprunte la voie IP du client. La saisie au clavier sur iPhone reste à tester.

## Validation historique de la V4 et limites

- Les [commandes Unity](../README.md) ont exécuté 63 tests EditMode et 23 tests PlayMode, tous réussis. Les [tests du protocole](../Assets/Arcade/Tests/MultiplayerTests.cs) couvrent notamment les refus de version et de troisième joueur, la sélection, les délais, les commandes invalides, les anciennes séquences, la prédiction, les votes et les sauvegardes. Le [test de l’interface](../Assets/Arcade/Tests/PlayMode/MultiplayerFlowTests.cs) vérifie la saisie invalide et le retour hors ligne. Les tests historiques des trois jeux restent actifs. Les quatre séries de rendus Unity ont été produites sur Mac.
- Export `Builds/iOS-V4/Unity-iPhone.xcodeproj`. iOS 16 minimum, portrait, `com.guillaumeminault.arcade`, signature automatique conservée. Compilation Debug arm64 réussie avec Xcode 27.3 sur destination iOS générique, signature désactivée pour ce contrôle. Journaux locaux et synthèse dans `Logs/ArcadeV4`. Les exports et journaux sont exclus de Git.
- Unity signale la gestion explicite des champs statiques de `LanHub` et des rappels DNS-SD (UAL0010 et UAL0013). Le singleton est libéré à la destruction et les délégués natifs restent référencés. Aucun symbole natif n’a été envoyé au cloud. Xcode signale entre autres la cible interne de libc++ dans IL2CPP, des API Unity dépréciées et l’icône App Store 1024 px manquante. La compilation de contrôle ne valide pas une publication.
- [LocalNetworkPlist](../Assets/Arcade/Editor/LocalNetworkPlist.cs) déclare `NSLocalNetworkUsageDescription` et `NSBonjourServices` pour `_arcade4._udp`. DNS-SD utilise le service déclaré du système sans ajouter de capacité multicast. Voir la [note technique Apple sur la confidentialité du réseau local](https://developer.apple.com/documentation/technotes/tn3179-understanding-local-network-privacy).
- Le port de jeu est UDP 47774. Sans annonce après 4 s, vérifier le Wi-Fi et l’isolation des clients. Si Bonjour est filtré, utiliser l’IP. En cas de refus système, autoriser Arcade dans **Réglages > Confidentialité et sécurité > Réseau local**, puis rouvrir le menu. La connexion manuelle dépend aussi de cette permission. Certains refus apparaissent comme une indisponibilité ou un délai dépassé. En V4.0.1, la tentative de connexion est bornée à 12 s et le délai de déconnexion du transport est configuré à 5,5 s.
- La mise en arrière-plan ferme la session. Une rupture pendant le duel ramène les joueurs à leur salle hors ligne. Aucune migration d’hôte ni reprise d’une manche interrompue. Après une coupure, héberger de nouveau la salle.

### Recette manuelle complémentaire sur deux appareils

1. Installer par-dessus la V3.1 sans supprimer l’application. Relever les anciens scores et volumes. Vérifier les trois jeux en mode avion avant d’activer le Wi-Fi.
2. Sur un même Wi-Fi sans Internet, tester autorisation, refus, réactivation, recherche vide et IP erronée. Rejoindre successivement par Bonjour puis par IP. Contrôler les claviers, marges et pseudos longs.
3. Inverser les rôles. Vérifier sélection, refus, invitation suivante, affichage de chaque camp, synchronisation du compte à rebours, tirs rapides, collisions et score. Tester pause, retour, revanche acceptée et retour après un seul vote. Ouvrir les autres jeux et revenir dans la session.
4. Mettre chaque appareil en arrière-plan à tour de rôle. Couper le Wi-Fi en plein échange, quitter comme invité puis fermer comme hôte. Contrôler l’absence de résultat supplémentaire et la reconnexion. Vérifier les six statistiques Wi-Fi après relance.
5. Mesurer la fluidité sur chaque appareil, avec une cible de 16,7 ms par image à 60 images/s. Relever le panneau **ms** dans un Development Build iOS, comparer les corrections et le confort au mode hors ligne. Attendre la validation utilisateur avant toute nouvelle version.
