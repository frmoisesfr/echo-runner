using System.Runtime.InteropServices;
using UnityEngine;

namespace EchoRunner
{
    /// <summary>Datos de pantalla que Unity no ofrece en la web: tamaño físico y márgenes de muescas.</summary>
    public static class WebScreen
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern float EchoCssHeight();
        [DllImport("__Internal")] static extern float EchoSafeInset(int side);
        /// <summary>Alto en puntos independientes de la densidad.</summary>
        public static float PointsHeight => EchoCssHeight();
        public static Rect SafeArea { get { float l = EchoSafeInset(0), r = EchoSafeInset(1), t = EchoSafeInset(2), b = EchoSafeInset(3); return new Rect(l * Screen.width, b * Screen.height, (1f - l - r) * Screen.width, (1f - t - b) * Screen.height); } }
#else
        /// <summary>Para probar en el editor: fuerza un alto en puntos (0 = automático).</summary>
        public static float EditorPointsHeight;
        public static float PointsHeight => EditorPointsHeight > 0f ? EditorPointsHeight : Application.isMobilePlatform && Screen.dpi > 0f ? Screen.height * 160f / Screen.dpi : Screen.height;
        public static Rect SafeArea => Screen.safeArea;
#endif
    }
}
