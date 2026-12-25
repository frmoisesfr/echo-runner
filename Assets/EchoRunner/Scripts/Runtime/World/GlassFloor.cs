using UnityEngine;

namespace EchoRunner
{
    /// <summary>Cristales rotos: correr sobre ellos delata al jugador; en sigilo apenas crujen.</summary>
    public class GlassFloor : MonoBehaviour
    {
        [SerializeField] float runNoise = 5.5f, sneakNoise = 1.2f, interval = .45f; [SerializeField] Transform visual; [SerializeField] Color waveColor = new(.75f, .9f, 1f);
        float next;
        void OnTriggerStay2D(Collider2D other)
        {
            if (Time.time < next || !other.CompareTag("Player") || !GameManager.IsPlaying) return;
            var p = GameManager.Instance.Player; if (!p.IsMoving) return;
            next = Time.time + interval; bool sneak = p.IsSneaking;
            EchoWaveSystem.Instance.Emit(new EchoWave { origin = p.Position, radius = sneak ? 1.4f : 3.2f, speed = 9f, memory = 1.4f, intensity = sneak ? .35f : .8f, width = .12f, color = waveColor, kind = EchoKind.Glass, noiseRadius = sneak ? sneakNoise : runNoise, source = this });
            AudioManager.Play(Sfx.Glass, sneak ? .2f : .9f, .15f);
            Tween.Kill(visual); Tween.To(visual, .25f, t => visual.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 20f) * (1f - t) * 6f), Ease.Linear, 0f, false);
        }
    }
}
