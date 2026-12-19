# Feuille de route

| Version | Objectif |
| --- | --- |
| V0 | Validée sur iPhone par l’utilisateur. Architecture et salle d’arcade 3D interactive, sélection de trois machines, paramètres, génération et tests |
| V1 | Air Hockey solo et deux joueurs sur le même appareil. Validée sur iPhone par l’utilisateur |
| V2 | [Basketball](Documentation/Basketball.md) solo et duel local à tour de rôle |
| V3 | [Flipper Neon Galaxy](Documentation/Pinball.md) jouable, statistiques locales et résultat de partie. Inclus dans la V3.1 validée |
| V3.1 | [Gameplay et sensations](Documentation/Gameplay-V3.1.md). Deux défis de Basketball, allègement du HUD, inertie et sorties du Flipper. Validée sur iPhone par l’utilisateur |
| V4 | [Multijoueur local](Documentation/Multiplayer.md), salle Wi-Fi partagée et Air Hockey à deux. Correctif [V4.0.1](Documentation/Multiplayer-V4.0.1.md) testé entre iPhone et iPad par proximité Apple. Validée par l’utilisateur |
| V4.1 | Duels Wi-Fi simultanés au Basketball et au Flipper. Validée par l’utilisateur |
| V4.2 | [Neon Reflex](Documentation/NeonReflex.md), quatrième borne. Contre-la-montre et Survie en solo et en duel local. Validation sur iPhone et iPad à réaliser |
| V5 | Jeu en ligne |
| V6 | Tournois et classements |
| V7 | Finitions et publication App Store |

Les versions V5 à V7 restent indicatives. Les tickets et récompenses sont reportés sans version attribuée. Les fonctionnalités économiques et sociales restent hors de cette livraison.

## Évolutions validées

Les principes de la [vision produit](Documentation/ProductVision.md) s’appliqueront à toutes les versions. Les jeux resteront accessibles gratuitement et sans limite, sans énergie, temps d’attente, vie payante, avantage compétitif vendu ni publicité imposée.

- Centraliser les récompenses de fin de partie et permettre de dépenser les tickets en cosmétiques. Un compte de points propre à un jeu reste distinct du solde de tickets.
- Personnaliser murs, sols, plafonds, éclairages, meubles, décorations et machines. Proposer des apparences propres à chaque jeu ainsi que des collections thématiques.
- Prévoir une monnaie premium nommée provisoirement Gold, des achats intégrés de monnaies ou de collections et des publicités facultatives, notamment pour doubler les tickets.
- Permettre aux joueurs de visiter d’autres salles et de montrer leurs collections.

## Validation de la V4.2

- Contrôler les neuf zones tactiles et les retours sonores et haptiques sur téléphone et tablette. Mesurer le budget de 16,7 ms par image sur les appareils.
- Essayer les deux modes hors connexion puis en duel. Inverser les rôles et vérifier les séquences, la fin de partie, les records et la revanche en suivant le [guide](Documentation/NeonReflex.md).

## Validation des V4 et V4.1

- Sur deux iPhone, vérifier le refus et la réactivation de l’accès local, Bonjour, la saisie manuelle et le jeu sans Internet.
- Contrôler le toucher, la vue inversée, les buts, la revanche et la conservation des données après déconnexion. Suivre la [procédure détaillée](Documentation/Multiplayer.md).

## Contrôles de compatibilité de la V3.1

- Vérifier les revanches et le passage du téléphone dans les deux défis, la lisibilité des gains près de l’arceau et les changements de vitesse après dix et vingt paniers.
- Vérifier le confort de retenue et de frappe au Flipper. Comparer les pertes centrales et latérales sur plusieurs parties.

## Vérifications de compatibilité de la V3

- Installer par-dessus la version déjà présente et vérifier les volumes, les records et l’ouverture des trois jeux.
- Jouer à deux pouces, vérifier les relâchements, la protection de départ, les missions, les combos et les pauses système.
- Vérifier le retour à la salle, le record après relance, les effets réduits, le son et les vibrations sur iPhone.
- Mesurer la latence des batteurs, le temps CPU et GPU, la mémoire et la chauffe en suivant le [protocole matériel](Documentation/Pinball.md#essais-sur-iphone).

## Vérifications de compatibilité de la V2

- Tester les gestes courts et longs, les tirs avec panneau, les Swish et les records conservés.
- Vérifier les séries, les points au buzzer, le passage du téléphone et les records distincts.
- Installer par-dessus la V1 et contrôler les statistiques Air Hockey et les réglages existants.
- Contrôler les interruptions, la reprise, les fins de match, les statistiques persistantes et le retour à la salle.
- Mesurer les temps CPU et GPU ainsi que la chauffe après plusieurs parties. Ajuster les paramètres à partir des essais sur appareil.
