using System;
using UnityEngine;
using UnityEngine.UI;

namespace EchoRunner
{
    /// <summary>Cambia la resolución de referencia según orientación y tamaño físico, y avisa a los AdaptiveRect.</summary>
    [ExecuteAlways, RequireComponent(typeof(CanvasScaler)), DefaultExecutionOrder(-50)]
    public class AdaptiveCanvas : MonoBehaviour
    {
        [SerializeField] Vector2 portrait = new(1080, 1920), landscape = new(1600, 900);
        [SerializeField, Tooltip("Móvil tumbado: referencia más pequeña para que textos y botones se vean grandes")] Vector2 compact = new(1480, 760);
        [SerializeField, Tooltip("Por debajo de este alto en puntos se usa la referencia compacta")] float compactHeight = 520f;
        CanvasScaler scaler; bool? isPortrait;
        public static event Action<bool> OrientationChanged; static bool? current; public static bool Portrait => current ?? Screen.height >= Screen.width;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ResetStatics() { OrientationChanged = null; current = null; }
        void OnEnable() { scaler = GetComponent<CanvasScaler>(); isPortrait = null; Apply(); }
        void Update() => Apply();
        void Apply()
        {
            bool p = Screen.height >= Screen.width; var reference = p ? portrait : WebScreen.PointsHeight < compactHeight ? compact : landscape;
            if (scaler.referenceResolution != reference) scaler.referenceResolution = reference;
            if (isPortrait == p) return; isPortrait = p; current = p; OrientationChanged?.Invoke(p);
        }
    }
}
