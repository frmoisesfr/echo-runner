using UnityEngine;

namespace EchoRunner
{
    /// <summary>Púas con ritmo fijo: se oyen y destellan antes de salir. Hay que memorizar el compás.</summary>
    public class SpikeTrap : MonoBehaviour
    {
        [SerializeField] Transform blades; [SerializeField] SpriteRenderer bladeSprite; [SerializeField] float downTime = 1.9f, warnTime = .45f, upTime = .9f, phaseOffset; [SerializeField] float hitHalfSize = .40f;
        float timer; int stage; // 0 abajo, 1 aviso, 2 arriba
        public float PhaseOffset { set => phaseOffset = value; }

        /// <summary>Verdadero si las púas seguirán abajo durante esos segundos.</summary>
        public bool IsSafe(float seconds) => Mathf.Repeat(timer, downTime + warnTime + upTime) < downTime + warnTime - seconds;

        void Start() { timer = phaseOffset; blades.localScale = Vector3.zero; }

        void Update()
        {
            timer += Time.deltaTime; float cycle = downTime + warnTime + upTime, t = Mathf.Repeat(timer, cycle);
            int s = t < downTime ? 0 : t < downTime + warnTime ? 1 : 2;
            var p = GameManager.Instance ? GameManager.Instance.Player : null; float dist = p ? Vector2.Distance(p.Position, transform.position) : 99f;
            if (s != stage) { stage = s; if (s == 2 && dist < 6f && GameManager.IsPlaying) AudioManager.PlayAt(Sfx.Spikes, transform.position, .7f, 6f); }
            float target = s == 0 ? 0f : s == 1 ? .35f : 1f;
            blades.localScale = Vector3.one * Mathf.MoveTowards(blades.localScale.x, target, Time.deltaTime * 9f);
            float near = Mathf.InverseLerp(3.2f, 1.2f, dist); var c = bladeSprite.color; c.a = (s == 0 ? 0f : s == 1 ? .35f + .35f * Mathf.Sin(Time.time * 40f) : .8f) * near; bladeSprite.color = c;
            if (s != 2 || !p || !GameManager.IsPlaying) return;
            Vector2 d = p.Position - (Vector2)transform.position;
            if (Mathf.Abs(d.x) < hitHalfSize && Mathf.Abs(d.y) < hitHalfSize) p.Hit(transform.position);
        }
    }
}
