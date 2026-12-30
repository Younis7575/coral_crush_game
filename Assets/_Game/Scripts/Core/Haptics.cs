using UnityEngine;

namespace EndlessRunner
{
    /// <summary>Short vibrations through Android's own vibrator. Does nothing elsewhere or when switched off.</summary>
    public static class Haptics
    {
        public static bool Enabled { get; set; } = true;
#if UNITY_ANDROID && !UNITY_EDITOR
        private static AndroidJavaObject vibrator; private static AndroidJavaClass effect; private static bool ready;
#endif
        /// <summary>Vibrates once. Strength is 1 to 255.</summary>
        public static void Pulse(int milliseconds, int strength)
        {
            if (!Enabled) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                if (!ready) { ready = true; using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"); using var activity = player.GetStatic<AndroidJavaObject>("currentActivity"); vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator"); effect = new AndroidJavaClass("android.os.VibrationEffect"); }
                if (vibrator == null) return; using var e = effect.CallStatic<AndroidJavaObject>("createOneShot", (long)milliseconds, strength); vibrator.Call("vibrate", e);
            }
            catch (AndroidJavaException e) { Debug.LogWarning("Vibration is not available: " + e.Message); vibrator = null; }
            if (milliseconds < 0) Handheld.Vibrate(); // never reached: naming it makes Unity add the VIBRATE permission
#endif
        }
    }
}
