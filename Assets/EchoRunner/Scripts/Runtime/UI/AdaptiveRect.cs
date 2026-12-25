using UnityEngine;
using UnityEngine.UI;

namespace EchoRunner
{
    /// <summary>Dos disposiciones por elemento (vertical y horizontal). Usa el menú contextual para capturar cambios.</summary>
    [RequireComponent(typeof(RectTransform))]
    public class AdaptiveRect : MonoBehaviour
    {
        [System.Serializable] public struct Layout { public Vector2 anchorMin, anchorMax, pivot, position, size; public float scale; public int columns; }
        public Layout portrait, landscape;

        void OnEnable() { AdaptiveCanvas.OrientationChanged += Apply; Apply(AdaptiveCanvas.Portrait); }
        void OnDisable() => AdaptiveCanvas.OrientationChanged -= Apply;

        public void Apply(bool p)
        {
            var l = p ? portrait : landscape; var rt = (RectTransform)transform; rt.anchorMin = l.anchorMin; rt.anchorMax = l.anchorMax; rt.pivot = l.pivot; rt.anchoredPosition = l.position; rt.sizeDelta = l.size;
            if (l.scale > 0f) rt.localScale = Vector3.one * l.scale; if (l.columns > 0 && TryGetComponent(out GridLayoutGroup g)) g.constraintCount = l.columns;
        }

        Layout Capture() { var rt = (RectTransform)transform; return new Layout { anchorMin = rt.anchorMin, anchorMax = rt.anchorMax, pivot = rt.pivot, position = rt.anchoredPosition, size = rt.sizeDelta, scale = rt.localScale.x, columns = TryGetComponent(out GridLayoutGroup g) ? g.constraintCount : 0 }; }
        [ContextMenu("Capturar como VERTICAL")] void CapturePortrait() => portrait = Capture();
        [ContextMenu("Capturar como HORIZONTAL")] void CaptureLandscape() => landscape = Capture();
        [ContextMenu("Ver VERTICAL")] void PreviewPortrait() => Apply(true);
        [ContextMenu("Ver HORIZONTAL")] void PreviewLandscape() => Apply(false);
    }
}
