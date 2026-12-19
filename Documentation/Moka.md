# Moka · Mascotte d’Arcade

[Face](Previews/Moka/Face.png) · [Trois quarts](Previews/Moka/Smile.png) · [Profil](Previews/Moka/Side.png) · [Dos](Previews/Moka/Back.png) · [En vol](Previews/Moka/Jump.png) · [Dans la neige](Previews/Moka/Snow.png)

Moka est un teckel brun au dos très long, aux pattes courtes et à l’écharpe jaune bordée d’orange. Les sourcils clairs, les yeux à double reflet, le grand nez sombre et la langue mobile gardent son expression lisible à petite échelle. Après un échec, il ressort de la neige avec une petite coiffe blanche. Sa silhouette, son visage et son écharpe restent les repères communs aux jeux.

En V5.1, les commissures remontent sur les joues rosées, les yeux sont agrandis et la langue accompagne le sourire. Sur la luge, les oreilles se soulèvent et la queue bat plus vite lors du [ramassage des biscuits](Previews/Slide/Pickup.png). Pour reproduire cette réaction, appeler `Wag(time, joy)` après `Pose` à chaque image de l’animation, avec une intensité de 0 à 1.

## Utilisation

Le [prefab Moka](../Assets/Arcade/Shared/Mascot/Generated/Moka.prefab) se trouve dans `Assets/Arcade/Shared/Mascot/Generated`. La borne et la luge en utilisent deux instances. Les pièces, le matériau et les scripts sont originaux. Aucune texture ou licence externe n’est nécessaire.

1. Glisser le prefab sur un point d’attache. Le pivot est au sol sous le ventre. L’axe local +Z pointe vers le museau et +Y vers le haut. Conserver une échelle uniforme.
2. Référencer [DachshundRig](../Assets/Arcade/Shared/Mascot/DachshundRig.cs) depuis le composant de présentation. Le script appartient à `Arcade.Runtime` et n’a aucune dépendance vers Sausage Slide.
3. Appeler `Pose` une fois par image avec une horloge en secondes arrêtée en pause. Le troisième argument décrit la vitesse normalisée de 0 à 1, le quatrième l’inclinaison de −1 à +1. Le dernier est la progression d’un atterrissage ou de la sortie de neige.
4. Appeler `WearScarf(false)` pour enlever l’écharpe. Pour la faire réagir à un vent indépendant de la pose, appeler `Wind` juste après `Pose`.

```csharp
using Arcade.Mascot;
using UnityEngine;

public sealed class MascotExample : MonoBehaviour
{
    public DachshundRig dog;

    public void Show(float seconds, float speed, float axis, float gust)
    {
        dog.Pose(DogPose.Drive, seconds, speed, axis);
        dog.Wind(seconds, Mathf.Clamp01(speed + gust), axis);
    }
}
```

## Squelette et expressions

Le contrôleur anime une hiérarchie articulée de meshes rigides. Les profils courbes du corps, du museau, des oreilles, de la queue et du tissu sont construits par sections interpolées avec des normales lissées. Cette méthode permet de réutiliser les pièces et de remplacer un accessoire indépendamment. Il n’y a pas de dépendance à un Animator, à des clips importés ou à une simulation de tissu.

| Pose | Mouvement |
| --- | --- |
| `Rest`, `Waiting` | Respiration, clignement, rotation du regard et battement de queue à deux rythmes |
| `Excited`, `Celebrate` | Petits bonds, pattes relevées et museau en l’air |
| `Drive`, `Left`, `Right` | Inclinaison du dos et regard vers le virage. `Drive` accepte tout l’intervalle analogique |
| `Jump`, `Land` | Pattes déployées, oreilles au vent puis compression du corps |
| `Surprise` | Yeux ronds et petite bouche ouverte |
| `SnowDive` | Plongeon court, remontée, coiffe de neige et mouvement de tête |

Accrocher une nouvelle pièce à `Spine` pour un vêtement, à `Head` pour un chapeau, ou à `Scarf` pour un élément solidaire du col. Les os `ScarfRoot` et `ScarfTip` réagissent séparément. Préférer une variante du prefab ou un enfant ajouté par le jeu pour les accessoires futurs. Conserver le prefab source indépendant de la luge.

## Reconstruction

**Tools > Arcade > Generate Moka** régénère les pièces de la mascotte avec le [générateur](../Assets/Arcade/Shared/Mascot/Editor/MascotBuilder.cs), les [profils de forme](../Assets/Arcade/Editor/SculptLoft.cs) et le [shader Toffee](../Assets/Arcade/Shared/Mascot/Toffee.shader). Modifier ces sources avant une reconstruction. Les assets générés conservent leurs références avec `Store`. Ne pas retoucher les fichiers YAML. La commande batch `Arcade.Editor.MascotPreview.Batch` produit les vues fixes sans reconstruire le modèle.
