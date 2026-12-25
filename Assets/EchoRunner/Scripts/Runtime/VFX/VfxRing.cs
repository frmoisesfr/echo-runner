using UnityEngine;

namespace EchoRunner
{
    /// <summary>Anillo expansivo corto que marca el origen de un sonido.</summary>
    public class VfxRing : MonoBehaviour
    {
        [SerializeField] SpriteRenderer sprite; float time, duration, radius; Color color;
        public void Play(Vector2 pos, float r, float d, Color c) { transform.position = pos; radius = r; duration = d; color = c; time = 0f; gameObject.SetActive(true); Apply(0f); }
        void Update() { time += Time.deltaTime; float t = time / duration; if (t >= 1f) { gameObject.SetActive(false); return; } Apply(t); }
        void Apply(float t) { transform.localScale = Vector3.one * (radius * 2f * Tween.Evaluate(Ease.OutExpo, t)); var c = color; c.a *= (1f - t) * (1f - t); sprite.color = c; }
    }
}
