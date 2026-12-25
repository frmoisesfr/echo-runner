using UnityEngine;
using UnityEngine.UI;

namespace EchoRunner
{
    /// <summary>Cortinilla circular con ondas (shader SG_SonarTransition). Se abre desde el jugador.</summary>
    [RequireComponent(typeof(Image))]
    public class SonarTransition : MonoBehaviour
    {
        static readonly int Open_ = Shader.PropertyToID("_Open"), Center = Shader.PropertyToID("_Center"), Aspect = Shader.PropertyToID("_Aspect");
        [SerializeField] float duration = .7f; Image image; Material material; float value;

        void Awake() { image = GetComponent<Image>(); material = new Material(image.material) { name = "SonarTransition (instancia)" }; image.material = material; }
        void OnDestroy() { if (material) Destroy(material); }
        void Apply(float v) { value = v; material.SetFloat(Open_, v); image.enabled = v < .999f; image.raycastTarget = v < .6f; }
        void SetCenter(Vector2 c) { var rect = ((RectTransform)transform).rect; float a = rect.height > 0f ? rect.width / rect.height : 1f; material.SetVector(Center, c); material.SetVector(Aspect, a > 1f ? new Vector4(1f, 1f / a) : new Vector4(a, 1f)); }

        public void SetClosed() => Apply(0f);
        public void Open(Vector2 center, float delay = 0f) { SetCenter(center); Tween.Kill(this); Tween.To(this, duration, Apply, Ease.InOutCubic, delay); }

        public CustomYieldInstruction Close(Vector2 center)
        {
            SetCenter(center); Tween.Kill(this); float from = Mathf.Min(value, .8f); bool done = false; Tween.To(this, duration * .75f, t => Apply(from * (1f - t)), Ease.InOutQuad, 0f, true, () => done = true); return new WaitUntil(() => done);
        }
    }
}
