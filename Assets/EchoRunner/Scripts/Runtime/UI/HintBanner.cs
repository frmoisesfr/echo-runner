using TMPro;
using UnityEngine;

namespace EchoRunner
{
    public class HintBanner : MonoBehaviour
    {
        [SerializeField] CanvasGroup group; [SerializeField] TMP_Text label; [SerializeField] float seconds = 6f;
        void Awake() => group.alpha = 0f;
        void OnEnable() => GameEvents.HintRequested += Show;
        void OnDisable() => GameEvents.HintRequested -= Show;
        void Show(string text)
        {
            Tween.Kill(group); float a = group.alpha; if (string.IsNullOrEmpty(text)) { Tween.To(group, .2f, t => group.alpha = a * (1f - t)); return; }
            label.text = text; Tween.To(group, .4f, t => { group.alpha = Mathf.Lerp(a, 1f, t); group.transform.localScale = Vector3.one * Mathf.LerpUnclamped(.9f, 1f, t); }, Ease.OutBack); Tween.To(group, .5f, t => group.alpha = 1f - t, Ease.Linear, seconds, true);
        }
    }
}
