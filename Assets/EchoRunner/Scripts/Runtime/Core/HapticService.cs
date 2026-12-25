using UnityEngine;

namespace EchoRunner
{
    /// <summary>Vibración breve en Android (y la estándar en golpes en el resto de móviles).</summary>
    public static class HapticService
    {
        public static void Light() => Vibrate(18, false);
        public static void Heavy() => Vibrate(70, true);

        static void Vibrate(long ms, bool heavy)
        {
            if (!ProgressService.Settings.vibration) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer"); using var act = up.GetStatic<AndroidJavaObject>("currentActivity"); using var vib = act.Call<AndroidJavaObject>("getSystemService", "vibrator");
                using var fx = new AndroidJavaClass("android.os.VibrationEffect"); using var one = fx.CallStatic<AndroidJavaObject>("createOneShot", ms, -1); vib.Call("vibrate", one);
            }
            catch { if (heavy) Handheld.Vibrate(); }
#elif UNITY_IOS && !UNITY_EDITOR
            if (heavy) Handheld.Vibrate();
#endif
        }
    }
}
