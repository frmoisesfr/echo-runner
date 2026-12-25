using UnityEngine;

namespace EchoRunner
{
    /// <summary>Logotipo vivo: los anillos-laberinto giran a destiempo y el núcleo late emitiendo ondas.</summary>
    public class LogoAnimator : MonoBehaviour
    {
        [SerializeField] RectTransform[] rings; [SerializeField] float[] speeds = { 14f, -22f, 34f }; [SerializeField] RectTransform core; [SerializeField] UnityEngine.UI.Image wave; [SerializeField] float period = 2.4f;
        float t;
        void Update()
        {
            t += Time.unscaledDeltaTime; for (int i = 0; i < rings.Length; i++) rings[i].Rotate(0, 0, speeds[i % speeds.Length] * Time.unscaledDeltaTime);
            float p = Mathf.Repeat(t, period) / period; core.localScale = Vector3.one * (1f + .16f * Mathf.Exp(-p * 9f));
            wave.rectTransform.localScale = Vector3.one * Mathf.Lerp(.2f, 1.9f, Tween.Evaluate(Ease.OutCubic, p)); var c = wave.color; c.a = (1f - p) * (1f - p) * .5f; wave.color = c;
        }
    }
}
