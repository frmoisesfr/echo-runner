using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace EchoRunner
{
    /// <summary>Título del nivel durante la vista previa. Tocar la pantalla la salta.</summary>
    public class IntroBanner : MonoBehaviour, IPointerDownHandler
    {
        [SerializeField] CanvasGroup group; [SerializeField] TMP_Text sector, title, tip; [SerializeField] RectTransform line;
        public void HideNow() { group.alpha = 0f; gameObject.SetActive(false); }

        public void Show(LevelManager.LevelInfo info, GameMode mode)
        {
            gameObject.SetActive(true); Tween.Kill(group); sector.text = info.sector.ToUpperInvariant(); title.text = info.title.ToUpperInvariant(); sector.color = info.color; tip.text = mode == GameMode.Lab ? "Experimenta con la onda" : "Memoriza el laberinto";
            Tween.To(group, .7f, t => { group.alpha = t; title.characterSpacing = Mathf.Lerp(60f, 6f, t); line.localScale = new Vector3(t, 1f, 1f); }, Ease.OutCubic, .25f);
        }

        public void Hide() { Tween.Kill(group); float a = group.alpha; Tween.To(group, .3f, t => group.alpha = a * (1f - t), Ease.OutQuad, 0f, true, () => gameObject.SetActive(false)); }
        public void OnPointerDown(PointerEventData e) => GameManager.Instance.SkipIntro();
        void Update() { var k = UnityEngine.InputSystem.Keyboard.current; if (k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame)) GameManager.Instance.SkipIntro(); }
    }
}
