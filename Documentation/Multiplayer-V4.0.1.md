# Arcade V4.0.1 · Réseau local sur iPhone et iPad

## Pour jouer sur le réseau testé

1. Activer le Wi-Fi et le Bluetooth, garder les appareils proches et autoriser **Réseau local** pour Arcade. Laisser les deux applications au premier plan.
2. Sur un appareil, ouvrir **Multijoueur > Héberger une salle**. Sur l’autre, ouvrir **Multijoueur > Rejoindre une salle**.
3. Choisir la ligne **Proximité Apple** du bon hôte. Patienter quelques secondes. Si une ancienne annonce apparaît après une fermeture forcée, revenir en arrière et relancer la recherche.
4. Vérifier les pseudos et **2/2**. L’hôte sélectionne l’Air Hockey et invite. Vérifier le refus, la nouvelle invitation, le compte à rebours, le contrôle du maillet en bas de l’écran, les buts, la revanche et le retour. Recommencer en inversant les rôles.
5. Pour vérifier manuellement les messages d’erreur et le clavier, lancer séparément les tests IPv4 ci-dessous. Le choix de la ligne Apple est explicite. Saisir une IP lance uniquement une connexion IPv4 vers cette adresse.

## Conclusion des mesures

Le chemin IPv4 entre les deux appareils est resté indisponible sur le réseau fourni. La V4.0.1 offre une seconde liaison locale via Bonjour et Network.framework. Quatre matchs automatisés et deux interruptions ont été vérifiés sur l’iPhone 12 et l’iPad Air 11 pouces M4 via cette liaison. La sensation tactile et les interactions manuelles sur les deux écrans restent à évaluer.

### Reproduction avec le code réseau de la V4

- Le serveur macOS de référence écoutait déjà sur `*:47775`, port du scénario Mac. La propriété **ServerListenAddress** était distincte de l’adresse de connexion. Sur chaque hôte physique, le pilote a confirmé **0.0.0.0:47774** et **Listening = true**. L’hypothèse d’une écoute limitée à localhost est écartée pour ces essais.
- Les adresses Wi-Fi remontées par iOS étaient bien `192.168.1.180` pour l’iPhone et `192.168.1.181` pour l’iPad. L’export V4 et le produit Xcode signé contenaient les deux clés de confidentialité et le type `_arcade4._udp`.
- Pour chaque sens, le client a émis des paquets UTP, le serveur en a reçu zéro et aucune approbation NGO n’a commencé. Un socket UDP indépendant sur le port 47777 a reproduit la panne dans les deux sens avec **Host is down**. La recherche DNS-SD classique n’a trouvé aucune salle pendant le test dédié. Sur la version instrumentée du correctif avec l’iPhone hôte, l’iPad a de nouveau obtenu 0 réponse pour 4 sondes et 12 paquets de connexion UTP.
- L’échec intervient donc avant l’échange de messages du jeu. L’isolation des clients Wi-Fi, une règle de filtrage ou un problème de voisinage IP sont possibles. Les observations ne déterminent pas quel réglage du réseau est responsable. La configuration de la Freebox et les réglages de sécurité des appareils n’ont pas été modifiés.
- La V4 ne conservait pas les motifs détaillés après une tentative échouée. Une recherche infructueuse ne distinguait pas un refus système, une publication en attente et une absence de réponse. Une adresse de boucle locale pouvait également être présentée comme celle de l’hôte si aucune interface Wi-Fi n’était disponible.

### Corrections

| Chemin | Comportement |
| --- | --- |
| IPv4 directe | [UnityLanLink](../Assets/Arcade/Multiplayer/UnityLanLink.cs) configure explicitement l’écoute sur 0.0.0.0, contrôle le port lié, le pilote et le serveur NGO. Le client cible l’IP et le port saisis. UTP tente jusqu’à 12 envois espacés de 750 ms. Limite globale de 12 s. |
| Bonjour classique | [BonjourRooms](../Assets/Arcade/Multiplayer/BonjourRooms.cs) choisit une IPv4 privée active, donne priorité à en0 et ne publie pas 127.0.0.1 par défaut. Le retour DNS-SD confirme la publication. Les erreurs incluent le code natif. Un problème de découverte laisse la connexion directe disponible. |
| Proximité Apple | [AppleNearby](../Assets/Arcade/Multiplayer/AppleNearby.cs) et [ArcadeNearby.mm](../Assets/Plugins/iOS/ArcadeNearby.mm) ajoutent le service déclaré `_arcade-p2p._udp` sur UDP 47778. Le navigateur reste actif pendant la résolution IPv6. Network.framework autorise les liens entre pairs et interdit l’interface cellulaire. Sur les appareils testés, le système a utilisé `awdl0`. Aucun nom d’interface Apple privée n’est imposé par le code. |
| Adaptation à UTP | Dans ce mode, chaque appareil transmet les datagrammes entre le pilote et son adaptateur natif sur sa propre boucle locale. Le port interne dynamique de l’invité peut donc apparaître dans le journal. Le trajet entre appareils est un lien réseau IPv6 réel. L’hôte conserve le serveur, la validation NGO et le solveur du palet. |
| Diagnostic | [LanDiagnostics](../Assets/Arcade/Multiplayer/LanDiagnostics.cs) conserve les 48 événements et les 8 dernières erreurs horodatées en mémoire. [UdpProbe](../Assets/Arcade/Multiplayer/UdpProbe.cs) teste l’aller-retour par un socket séparé. L’hôte répond en attente de son invité et ferme la sonde après connexion. |

Les premiers essais de proximité ont révélé un ancien nom de service encore présent en cache après le remplacement du binaire et des tentatives de connexion vers un port devenu obsolète. Le chemin livré utilise un service distinct de celui des prototypes, un port stable et une courte attente de résolution. Il ne garantit pas la disparition immédiate d’une annonce obsolète. Sur un réseau qui permet les échanges IPv4, le chemin direct reste disponible, notamment pour le Mac.

Le [post-traitement Xcode](../Assets/Arcade/Editor/LocalNetworkPlist.cs) lie Network.framework et déclare `NSLocalNetworkUsageDescription`, `NSBonjourServices`, `_arcade4._udp` et `_arcade-p2p._udp`. La signature de développement existante a fonctionné sans capacité multicast additionnelle. Voir les indications Apple sur [la confidentialité du réseau local](https://developer.apple.com/documentation/technotes/tn3179-understanding-local-network-privacy) et [les liaisons Wi-Fi entre appareils Apple](https://developer.apple.com/forums/thread/751839).

## Diagnostic sur appareil

Le bouton **Diagnostic réseau** est disponible dans le menu multijoueur, pendant l’hébergement, la recherche et la connexion, après un échec et dans la salle connectée. Faire défiler le panneau. **Copier le diagnostic** copie le rapport et le journal complet encore en mémoire. Le rapport peut contenir des pseudonymes, adresses locales et informations système. Rien n’est envoyé automatiquement.

- Sur l’hôte, laisser ouverte l’attente d’un invité et vérifier le serveur actif, le socket UTP, la publication Wi-Fi et le statut Apple.
- Sur l’invité, saisir l’IP de l’hôte dans la recherche ou directement dans le diagnostic. Toucher **Tester UDP**. Ce test n’utilise ni Bonjour ni NGO et vise toujours 47777. Il envoie au plus quatre requêtes de 16 octets avec identifiant aléatoire pendant trois secondes. L’hôte répond uniquement au format prévu. Vérifier les deux compteurs.
- Si l’écho revient, essayer l’adresse directe et le port du jeu 47774. Si l’écho réussit mais que le jeu échoue, consulter les événements UTP puis NGO. L’écho ne prouve pas l’ouverture du port du jeu.
- Sans réponse, vérifier les autorisations, les adresses actuelles, l’état d’attente de l’hôte et le réseau principal plutôt que le réseau invité. Un autre Wi-Fi autorisant les échanges entre clients permet une comparaison. Un délai seul ne prouve pas une isolation. Pour jouer immédiatement sur les deux appareils testés, choisir **Proximité Apple**.

## Validation du 18 décembre 2026

Les tests physiques ont utilisé une compilation IL2CPP signée avec le scénario conditionnel [LanSmoke](../Assets/Arcade/MiniGames/AirHockey/Runtime/LanSmoke.cs). Une compilation de test peut ajouter `ARCADE_DEVICE_TESTS` aux définitions du build iOS et définir la variable de lancement `ARCADE_CHECK` à `host` sur un appareil, puis `browse` sur l’autre, dans un environnement avec une seule salle Apple de test. Une IPv4 à la place de `browse` lance d’abord la sonde et l’essai direct. Ce pilote est exclu de la livraison iOS. Il déplace les maillets, accélère les buts via le placement du palet côté hôte et désactive la sauvegarde des résultats d’essai.

| Hôte | Manche | Score hôte | RTT hôte / invité | États reçus par l’invité | Commandes reçues par l’hôte |
| --- | --- | --- | --- | --- | --- |
| iPad | 1 | 7–0 | 91,8 / 103 ms | 58,9 Hz | 45,2 Hz |
| iPad | Revanche | 0–7 | 117,1 / 34 ms | 58,1 Hz | 44,5 Hz |
| iPhone | 1 | 7–0 | 58,1 / 186 ms | 59,1 Hz | 45,5 Hz |
| iPhone | Revanche | 0–7 | 60,1 / 34 ms | 59,0 Hz | 43,7 Hz |

Le RTT est la moyenne des relevés pendant les échanges et les fréquences sont celles de la dernière fenêtre d’environ une seconde. L’invité a observé 0 % de trous dans les séquences d’états. Côté hôte, 14,24 à 16,15 % des numéros de commandes étaient manquants ou devenus inapplicables. Ce compteur inclut les changements de phase. Il ne mesure pas directement les pertes radio. La latence variable peut affecter les sensations.

Chaque paire de journaux contient le refus, l’acceptation, le départ, les deux résultats concordants, le retour commun et une troisième manche interrompue sans augmentation du nombre de parties. Les quatre processus physiques ont écrit `LAN interruption OK` et `LAN PASS 2`. La collecte console a ensuite expiré car l’application iOS reste ouverte. Les preuves sont les événements enregistrés et les assertions du scénario. Extraits locaux dans `Logs/ArcadeV4.0.1/appareils.txt`.

- Unity 6000.7.1f1 a exécuté 65 tests EditMode et 24 PlayMode, tous réussis. Les quatre séries de rendus de contrôle ont été produites et inspectées. Deux paires de processus Mac ont terminé les scénarios normal et perturbé via l’adresse annoncée sur en0. Ces tests Mac seuls ne démontrent pas un passage entre machines.
- Le build final Xcode 27.3 Debug arm64 pour iOS 16 minimum a été signé avec l’équipe existante, pour `com.guillaumeminault.arcade`. Les deux services ont été vérifiés dans le produit compilé. La livraison sans pilote iOS a été installée par mise à jour et lancée sur les deux appareils. Les quatre matchs ci-dessus ont été exécutés sur le build de test. Les exports précédents sont conservés.
- Les avertissements de compilation incluent les symboles non envoyés à Unity Cloud, la cible interne IL2CPP/libc++, des API dépréciées et l’icône App Store 1024 px manquante. Les journaux, archives et exports sont locaux et exclus de Git.
- Restent à valider manuellement le clavier et la copie du diagnostic, le confort tactile, la conservation visible des historiques, ainsi qu’une connexion IPv4 entre deux machines sur un réseau qui autorise ces échanges. Les modes hors ligne, l’économie et le gameplay n’ont pas changé.
