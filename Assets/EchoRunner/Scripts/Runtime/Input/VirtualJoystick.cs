using UnityEngine;
using UnityEngine.EventSystems;

namespace EchoRunner
{
    /// <summary>Joystick flotante: aparece donde se apoya el pulgar. Inclinación suave = sigilo.</summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] RectTransform area, baseRect, knob;
        [SerializeField] CanvasGroup group;
        [SerializeField] UnityEngine.UI.Image sneakRing;
        [SerializeField] float radius = 130f, idleAlpha = .35f;

        Vector2 home, center; int pointer = int.MinValue; bool homeSet;
        float RestAlpha => InputReader.Instance && !InputReader.Instance.UsingTouch ? 0f : idleAlpha;

        void Awake() { if (!homeSet) home = baseRect.anchoredPosition; group.alpha = RestAlpha; }
        void Update() { if (pointer == int.MinValue) group.alpha = Mathf.MoveTowards(group.alpha, RestAlpha, Time.unscaledDeltaTime * 2f); }
        /// <summary>Posición de reposo, medida desde la esquina inferior del lado del pulgar.</summary>
        public void SetHome(Vector2 fromCorner, bool right)
        {
            homeSet = true; baseRect.anchorMin = baseRect.anchorMax = new Vector2(right ? 1f : 0f, 0f); home = new Vector2(right ? -fromCorner.x : fromCorner.x, fromCorner.y);
            if (pointer == int.MinValue) baseRect.anchoredPosition = home;
        }
        void OnDisable() => Release();

        public void OnPointerDown(PointerEventData e)
        {
            if (pointer != int.MinValue) return;
            pointer = e.pointerId;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, e.position, e.pressEventCamera, out center);
            baseRect.localPosition = center; knob.anchoredPosition = Vector2.zero; group.alpha = 1f;
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.pointerId != pointer) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, e.position, e.pressEventCamera, out var p);
            Vector2 d = p - center;
            // si el pulgar se aleja, la base lo sigue: nunca se pierde el control
            if (d.magnitude > radius * 1.35f) { center = p - d.normalized * radius * 1.35f; baseRect.localPosition = center; d = p - center; }
            Vector2 v = Vector2.ClampMagnitude(d / radius, 1f);
            knob.anchoredPosition = v * radius;
            if (v.magnitude < .14f) v = Vector2.zero;
            if (InputReader.Instance) InputReader.Instance.SetVirtualMove(v);
            if (sneakRing) sneakRing.enabled = v != Vector2.zero && v.magnitude < .62f;
        }

        public void OnPointerUp(PointerEventData e) { if (e.pointerId == pointer) Release(); }

        void Release()
        {
            pointer = int.MinValue;
            if (knob) knob.anchoredPosition = Vector2.zero;
            if (baseRect) baseRect.anchoredPosition = home;
            if (group) group.alpha = RestAlpha;
            if (sneakRing) sneakRing.enabled = false;
            if (InputReader.Instance) InputReader.Instance.SetVirtualMove(Vector2.zero);
        }
    }
}
