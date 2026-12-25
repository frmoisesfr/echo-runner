using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace EchoRunner
{
    /// <summary>Avisos de logros y rangos, en cola.</summary>
    public class ToastView : MonoBehaviour
    {
        [SerializeField] CanvasGroup group; [SerializeField] RectTransform panel; [SerializeField] TMP_Text title, text; readonly Queue<(string, string)> queue = new(); bool showing;
        void Awake() => group.alpha = 0f;
        void OnEnable() => GameEvents.Toast += Add;
        void OnDisable() => GameEvents.Toast -= Add;
        void Add(string a, string b) { queue.Enqueue((a, b)); if (!showing) Next(); }
        void Next()
        {
            if (queue.Count == 0) { showing = false; return; } showing = true; (title.text, text.text) = queue.Dequeue(); AudioManager.Play(Sfx.Shard, .6f); float y = panel.anchoredPosition.y;
            Tween.To(group, .5f, t => { group.alpha = Mathf.Clamp01(t); panel.localScale = Vector3.one * Mathf.LerpUnclamped(.7f, 1f, t); }, Ease.OutBack); Tween.To(group, .35f, t => { group.alpha = 1f - t; panel.localScale = Vector3.one * (1f - t * .15f); }, Ease.InQuad, 2.8f, true, Next);
        }
    }
}
