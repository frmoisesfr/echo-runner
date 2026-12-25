using UnityEngine;

namespace EchoRunner
{
    /// <summary>Respeta muescas, cámaras perforadas y barras de gestos.</summary>
    [ExecuteAlways, RequireComponent(typeof(RectTransform))]
    public class SafeArea : MonoBehaviour
    {
        Rect last; Vector2Int screen; RectTransform rt;
        void OnEnable() { rt = (RectTransform)transform; last = default; Apply(); }
        void Update() => Apply();
        void Apply()
        {
            var s = Screen.safeArea; var size = new Vector2Int(Screen.width, Screen.height); if (s == last && size == screen || size.x <= 0 || size.y <= 0) return;
            last = s; screen = size; Vector2 min = s.min / size, max = s.max / size; if (max.x > 1.001f || max.y > 1.001f || min.x < 0 || min.y < 0) { min = Vector2.zero; max = Vector2.one; }
            rt.anchorMin = min; rt.anchorMax = max; rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
