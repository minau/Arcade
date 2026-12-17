using UnityEngine;

namespace Arcade.Room
{
    [CreateAssetMenu(menuName = "Arcade/Machine")]
    public sealed class MachineDefinition : ScriptableObject
    {
        public string id;
        public string title;
        [TextArea] public string description;
        public bool available;
        [Tooltip("Build scene path of the future game. Empty in V0.")]
        public string gameScene;
        public ScreenOrientation orientation = ScreenOrientation.Portrait;
        public Color accent;
        [Range(100, 1200)] public int chimeHz;
    }
}
