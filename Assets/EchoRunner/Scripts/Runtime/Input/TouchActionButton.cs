using UnityEngine;
using UnityEngine.EventSystems;

namespace EchoRunner
{
    /// <summary>Botón táctil de acción: pulso (mantener para cargar) o señuelo.</summary>
    public class TouchActionButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public enum Action { Pulse, Decoy }
        [SerializeField] Action action;
        [SerializeField] RectTransform visual;
        bool held;

        public void OnPointerDown(PointerEventData e)
        {
            held = true; Scale(.9f, .08f);
            if (!InputReader.Instance) return;
            if (action == Action.Pulse) InputReader.Instance.VirtualPulseDown(); else InputReader.Instance.VirtualDecoy();
        }

        public void OnPointerUp(PointerEventData e) => Release();
        void OnDisable() => Release();

        void Release()
        {
            if (!held) return;
            held = false; Scale(1f, .3f);
            if (action == Action.Pulse && InputReader.Instance) InputReader.Instance.VirtualPulseUp();
        }

        void Scale(float to, float time)
        {
            if (!visual) return;
            Tween.Kill(visual); float from = visual.localScale.x;
            Tween.To(visual, time, t => visual.localScale = Vector3.one * Mathf.LerpUnclamped(from, to, t), to > .95f ? Ease.OutBack : Ease.OutQuad);
        }
    }
}
