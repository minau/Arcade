namespace Arcade.Sound
{
    internal static class Haptics
    {
#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern void ArcadePlayHaptic(int machine, float strength);
#endif
        internal static void Play(bool machine, float strength = .55f)
        {
#if UNITY_IOS && !UNITY_EDITOR
            ArcadePlayHaptic(machine ? 1 : 0, strength);
#elif UNITY_ANDROID && !UNITY_EDITOR
            UnityEngine.Handheld.Vibrate();
#endif
        }
    }
}
