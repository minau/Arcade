# Neon Reflex · Arcade V4.2

[La borne dans la salle](Previews/NeonReflex.png) · [Règles](Previews/ReflexRules.png) · [Menu téléphone](Previews/Reflex/Menu.png) · [Petit écran](Previews/Reflex/Compact.png) · [Survie sur tablette](Previews/Reflex/Survival.png)

Ces captures proviennent de rendus Unity sur Mac avec les marges iOS simulées.

## Jouer

Choisir la borne devant le Flipper, puis **Jouer**. Au terme du décompte de deux secondes, toucher les bumpers dès leur activation. Le cercle lumineux se resserre à mesure que le temps disponible diminue. Chaque appui compte une seule fois. Garder le doigt posé ne déclenche pas la prochaine cible.

| Cible | Action | Effet |
| --- | --- | --- |
| Mire cyan | Toucher avant extinction | +100 × multiplicateur |
| Étoile dorée | Toucher rapidement | +300 × multiplicateur. Sa fenêtre vaut 72 % de celle d’une cible normale |
| Croix rose | Laisser s’éteindre | Aucun effet si on l’évite |
| Bumper éteint | Ne pas toucher | Un appui compte comme une erreur, y compris après un succès |

Le multiplicateur passe à ×2 à la troisième réussite, ×3 à la sixième, ×4 à la neuvième et ×5 à la douzième. Une cible positive manquée ou un appui incorrect annule la série.

- **Contre-la-montre** dure 30 secondes. Le score le plus élevé gagne.
- **Survie** commence avec trois vies. Chaque erreur ou cible positive manquée coûte une vie. La troisième perte arrête la partie. La durée de jeu, hors décompte et pauses, départage les joueurs au pas près. À durée égale, le score tranche. Deux résultats identiques donnent un nul.

En solo, **Statistiques** sépare les parties terminées, cibles touchées, meilleures séries, scores et durée de survie. **Rejouer** relance le même mode. En duel, utiliser la [salle partagée](Multiplayer.md) avec deux installations V4.2. L’hôte invite sur le mode choisi. Les deux joueurs jouent simultanément et peuvent mettre en pause. Le premier à terminer suit la progression de l’autre. Les deux votes relancent le défi avec une nouvelle séquence commune.

## Réglages et intégration

[Settings.asset](../Assets/Arcade/MiniGames/NeonReflex/Settings.asset) centralise les valeurs. La difficulté progresse sur les 30 secondes du contre-la-montre et sur 75 secondes de survie, puis reste au niveau maximal. À 120 pas/s, l’intervalle entre apparitions passe de 103 à 33 pas en contre-la-montre et à 19 en survie. La fenêtre normale passe de 149 à 79 ou 54 pas. Plusieurs cibles peuvent donc coexister. La première est cyan, les pièges ne se suivent pas et une case frappée reste réservée jusqu’à son expiration prévue.

- [ReflexRules](../Assets/Arcade/Core/ReflexRules.cs) ne dépend pas de Unity. La graine, les réglages et le temps de jeu déterminent les cibles indépendamment des gestes. Seuls les appuis sont à transmettre en plus des messages de progression et de fin. [ReflexJudge](../Assets/Arcade/MiniGames/NeonReflex/Runtime/ReflexJudge.cs) rejoue les gestes de l’invité chez l’hôte.
- [ReflexView](../Assets/Arcade/MiniGames/NeonReflex/Runtime/ReflexView.cs) réutilise les meshes de capuchons et d’étincelles, la caméra projette les gestes sur le plateau. Les neuf gains animés sont réutilisés. [ReflexGameController](../Assets/Arcade/MiniGames/NeonReflex/Runtime/ReflexGameController.cs) synthétise deux sons à l’ouverture, module la hauteur selon la série et utilise les préférences audio et haptiques communes.
- Les clés solo sont `arcade.reflex.Timed` et `arcade.reflex.Survival`. Les clés de duel sont `arcade.lan.stats.ReflexTime` et `arcade.lan.stats.ReflexSurvival`. L’écriture du bilan réseau attend la confirmation de l’hôte. Quitter une partie avant la fin ne crée aucun résultat.
- Le modèle, les inscriptions, les meshes et les sons sont générés dans le projet. Aucun nouvel asset tiers ou service externe.

Pour mettre à jour la scène et la fiche après modification des réglages, utiliser **Tools > Arcade > Generate Neon Reflex**. La commande conserve les réglages et remplace uniquement la borne et le jeu concernés. En batch, utiliser `Arcade.Editor.RoomGenerator.ReflexBatch -replaceReflex`. Les aperçus fixes sont produits par `Arcade.Editor.ReflexPreview.Batch`.

## Contrôles sur iPhone et iPad

1. Installer le même export V4.2 sur les deux appareils sans désinstaller Arcade. Vérifier les volumes et les records antérieurs. En mode avion, tester les deux modes, la pause, la revanche et la conservation des records après relance.
2. Tester les neuf zones, les appuis simultanés et les touches prolongées. Contrôler le rebond, le son qui monte avec la série, la vibration discrète et sa désactivation. Vérifier les marges et mesurer le temps CPU et GPU au niveau de difficulté maximal. La cible est 16,7 ms par image à 60 images/s.
3. Rétablir le réseau local. Héberger sur l’iPhone, rejoindre depuis l’iPad, puis inverser les rôles. Vérifier les deux modes, le même premier bumper, les mêmes couleurs et emplacements malgré des actions différentes, la pause et la reprise.
4. Laisser un joueur perdre ses trois vies en premier. Vérifier l’attente, les durées, le vainqueur et le bilan identiques sur les deux appareils. Voter chacun pour la revanche, puis quitter en cours de jeu. Vérifier qu’aucun résultat supplémentaire n’est enregistré.
