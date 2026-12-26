using UnityEngine;

namespace EchoRunner
{
    /// <summary>Respeta muescas, cámaras perforadas y barras de gestos.</summary>
    [ExecuteAlways, RequireComponent(typeof(RectTransform))]
    public class SafeArea : MonoBehaviour
    {
        Rect last; Vector2Int screen; RectTransform rt; float next;
        void OnEnable() { rt = (RectTransform)transform; last = default; Apply(); }
        void Update() { if (Time.unscaledTime < next && screen.x == Screen.width && screen.y == Screen.height) return; next = Time.unscaledTime + .5f; Apply(); }
        void Apply()
        {
            var s = WebScreen.SafeArea; var size = new Vector2Int(Screen.width, Screen.height); if (s == last && size == screen || size.x <= 0 || size.y <= 0) return;
            last = s; screen = size; Vector2 min = s.min / size, max = s.max / size; if (max.x > 1.001f || max.y > 1.001f || min.x < 0 || min.y < 0) { min = Vector2.zero; max = Vector2.one; }
            rt.anchorMin = min; rt.anchorMax = max; rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
