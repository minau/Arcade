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
        [Tooltip("Scene path in the build. Empty for unavailable games.")]
        public string gameScene;
        [TextArea] public string rules;
        public string recordKey;
        public ScreenOrientation orientation = ScreenOrientation.Portrait;
        public Color accent;
        [Range(100, 1200)] public int chimeHz;
    }
}
