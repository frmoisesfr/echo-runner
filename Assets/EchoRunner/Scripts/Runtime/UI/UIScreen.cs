using UnityEngine;

namespace EchoRunner
{
    public enum ScreenId { Menu, Levels, Hud, Pause, Result, GameOver, Settings, Achievements, Ranking, Challenge }

    /// <summary>Base de todas las pantallas: entrada escalonada de sus elementos y salida rápida.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class UIScreen : MonoBehaviour
    {
        [SerializeField] ScreenId id; [SerializeField, Tooltip("Elementos que entran uno tras otro")] RectTransform[] stagger; [SerializeField] float staggerDelay = .05f;
        CanvasGroup group; CanvasGroup[] itemGroups; bool ready;
        public ScreenId Id => id; public bool Visible { get; private set; }

        void Setup()
        {
            if (ready) return; ready = true; group = GetComponent<CanvasGroup>(); group.alpha = 0f; itemGroups = new CanvasGroup[stagger.Length];
            for (int i = 0; i < stagger.Length; i++) if (!stagger[i].TryGetComponent(out itemGroups[i])) itemGroups[i] = stagger[i].gameObject.AddComponent<CanvasGroup>();
        }

        public void Show()
        {
            Setup(); gameObject.SetActive(true); Visible = true; Tween.Kill(group); group.blocksRaycasts = group.interactable = true;
            float from = group.alpha; Tween.To(group, .22f, t => group.alpha = Mathf.Lerp(from, 1f, t));
            OnShow();
            for (int i = 0; i < stagger.Length; i++)
            {
                var g = itemGroups[i]; var rt = stagger[i]; Tween.Kill(g); g.alpha = 0f;
                // se anima con escala y opacidad para no pelear con los Layout Groups
                Tween.To(g, .45f, t => { g.alpha = Mathf.Clamp01(t * 1.4f); rt.localScale = Vector3.one * Mathf.LerpUnclamped(.82f, 1f, t); }, Ease.OutBack, .06f + i * staggerDelay);
            }
        }

        public void Hide(bool instant = false)
        {
            Setup(); if (!gameObject.activeSelf) return; bool was = Visible; Visible = false; group.blocksRaycasts = group.interactable = false; Tween.Kill(group); if (was) OnHide();
            if (instant) { group.alpha = 0f; gameObject.SetActive(false); return; }
            float from = group.alpha; Tween.To(group, .16f, t => group.alpha = from * (1f - t), Ease.OutQuad, 0f, true, () => gameObject.SetActive(false));
        }

        protected virtual void OnShow() { }
        protected virtual void OnHide() { }
    }
}
