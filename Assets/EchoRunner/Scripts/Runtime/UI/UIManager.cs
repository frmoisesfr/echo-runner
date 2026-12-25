using UnityEngine;

namespace EchoRunner
{
    /// <summary>Muestra una pantalla principal y, encima, ajustes o logros.</summary>
    public class UIManager : MonoBehaviour
    {
        [SerializeField] UIScreen[] screens; [SerializeField] IntroBanner intro; [SerializeField] GameObject labPanel;
        UIScreen current, overlay;

        void Awake() { foreach (var s in screens) s.Hide(true); intro.HideNow(); labPanel.SetActive(false); }
        UIScreen Get(ScreenId id) { foreach (var s in screens) if (s.Id == id) return s; return null; }

        public void Show(ScreenId id)
        {
            CloseOverlay(); var s = Get(id); if (current && current != s) current.Hide(); current = s; if (!s.Visible) s.Show();
            labPanel.SetActive(id == ScreenId.Hud && GameManager.Instance.Mode == GameMode.Lab);
        }

        public void ShowOverlay(ScreenId id) { CloseOverlay(); overlay = Get(id); overlay.Show(); }
        public void CloseOverlay() { if (overlay) overlay.Hide(); overlay = null; }
        public void HideAll(bool instant) { CloseOverlay(); foreach (var s in screens) s.Hide(instant); current = null; labPanel.SetActive(false); }
        public void ShowIntro(LevelManager.LevelInfo info, GameMode mode) => intro.Show(info, mode);
        public void HideIntro() => intro.Hide();
    }
}
