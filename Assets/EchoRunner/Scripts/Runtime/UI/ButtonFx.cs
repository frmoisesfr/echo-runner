using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EchoRunner
{
    /// <summary>Respuesta de botón: hundimiento, rebote, onda de luz y sonido.</summary>
    public class ButtonFx : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler, ISubmitHandler
    {
        [SerializeField] RectTransform visual; [SerializeField] Image ripple; [SerializeField] bool back; Selectable selectable; float scale = 1f;
        void Awake() { selectable = GetComponent<Selectable>(); if (ripple) ripple.enabled = false; }
        void OnDisable() { scale = 1f; if (visual) visual.localScale = Vector3.one; if (ripple) ripple.enabled = false; }
        bool Active => !selectable || selectable.IsInteractable();
        void To(float s, float d, Ease e) { if (!visual) return; float a = scale; Tween.Kill(visual); Tween.To(visual, d, t => { scale = Mathf.LerpUnclamped(a, s, t); visual.localScale = Vector3.one * scale; }, e); }
        public void OnPointerDown(PointerEventData e) { if (Active) To(.93f, .08f, Ease.OutQuad); }
        public void OnPointerUp(PointerEventData e) => To(1f, .4f, Ease.OutBack);
        public void OnPointerEnter(PointerEventData e) { if (Active && e.pointerId < 0) To(1.04f, .18f, Ease.OutCubic); }
        public void OnPointerExit(PointerEventData e) => To(1f, .2f, Ease.OutCubic);
        public void OnPointerClick(PointerEventData e) => Click();
        public void OnSubmit(BaseEventData e) => Click();

        void Click()
        {
            if (!Active) { AudioManager.Play(Sfx.Empty, .6f); return; }
            AudioManager.Play(back ? Sfx.UIBack : Sfx.UIClick); HapticService.Light(); if (EventSystem.current) EventSystem.current.SetSelectedGameObject(null);
            if (!ripple) return; ripple.enabled = true; Tween.Kill(ripple); var c = ripple.color; Tween.To(ripple, .45f, t => { ripple.rectTransform.localScale = new Vector3(1f + t * .12f, 1f + t * .45f, 1f); c.a = (1f - t) * .8f; ripple.color = c; }, Ease.OutCubic, 0f, true, () => { if (ripple) ripple.enabled = false; });
        }
    }
}
