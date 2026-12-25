using System;
using UnityEngine;
using UnityEngine.UI;

namespace EchoRunner
{
    /// <summary>Cambia la resolución de referencia según la orientación y avisa a los AdaptiveRect.</summary>
    [ExecuteAlways, RequireComponent(typeof(CanvasScaler)), DefaultExecutionOrder(-50)]
    public class AdaptiveCanvas : MonoBehaviour
    {
        [SerializeField] Vector2 portrait = new(1080, 1920), landscape = new(1920, 1080);
        CanvasScaler scaler; bool? isPortrait;
        public static event Action<bool> OrientationChanged; static bool? current; public static bool Portrait => current ?? Screen.height >= Screen.width;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { OrientationChanged = null; current = null; }
        void OnEnable() { scaler = GetComponent<CanvasScaler>(); isPortrait = null; Apply(); }
        void Update() => Apply();
        void Apply() { bool p = Screen.height >= Screen.width; if (isPortrait == p) return; isPortrait = p; current = p; scaler.referenceResolution = p ? portrait : landscape; OrientationChanged?.Invoke(p); }
    }
}
