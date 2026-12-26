#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#else
using UnityEngine;
#endif

namespace EchoRunner
{
    /// <summary>Compartir desde el navegador. En el editor abre el enlace o lo copia al portapapeles.</summary>
    public static class WebShare
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern int EchoCanShare();
        [DllImport("__Internal")] static extern void EchoShare(string text);
        [DllImport("__Internal")] static extern void EchoOpenTab(string url);
        [DllImport("__Internal")] static extern void EchoCopy(string text);
        [DllImport("__Internal")] static extern void EchoClearQuery();
        public static bool HasNative => EchoCanShare() == 1;
        public static void Native(string text) => EchoShare(text);
        public static void Open(string url) => EchoOpenTab(url);
        public static void Copy(string text) => EchoCopy(text);
        public static void ClearQuery() => EchoClearQuery();
#else
        public static bool HasNative => false;
        public static void Native(string text) { }
        public static void Open(string url) => Application.OpenURL(url);
        public static void Copy(string text) => GUIUtility.systemCopyBuffer = text;
        public static void ClearQuery() { }
#endif
    }
}
