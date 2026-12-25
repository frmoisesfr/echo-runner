using System;
using UnityEngine;
using UnityEngine.UI;

namespace EchoRunner
{
    public class SwitchToggle : MonoBehaviour
    {
        [SerializeField] Button button; [SerializeField] RectTransform knob; [SerializeField] Image track; [SerializeField] float travel = 34f; [SerializeField] Color on = new(.3f, .92f, 1f), off = new(1, 1, 1, .18f); bool value;
        public event Action<bool> Changed;
        void Awake() => button.onClick.AddListener(() => { value = !value; Animate(); Changed?.Invoke(value); });
        public void Set(bool v) { value = v; Tween.Kill(knob); Apply(v ? 1f : 0f); }
        void Apply(float t) { knob.anchoredPosition = new Vector2(Mathf.LerpUnclamped(-travel, travel, t), 0f); track.color = Color.Lerp(off, on, t); }
        void Animate() { float b = value ? 1f : 0f, a = 1f - b; Tween.Kill(knob); Tween.To(knob, .28f, t => Apply(Mathf.LerpUnclamped(a, b, t)), Ease.OutBack); }
    }
}
