using UnityEngine;

namespace EchoRunner
{
    /// <summary>Fragmento de eco: reunirlos todos activa el portal.</summary>
    public class EchoShard : MonoBehaviour
    {
        [SerializeField] Transform visual; [SerializeField] SpriteRenderer sprite, glow; [SerializeField] Color waveColor = new(1f, .82f, .35f);
        bool taken; float seed;
        void Awake() => seed = transform.position.x * 1.7f + transform.position.y;

        void Update()
        {
            if (taken) return;
            float t = Time.time * 2f + seed;
            visual.localPosition = new Vector3(0, Mathf.Sin(t) * .06f, 0); visual.localScale = new Vector3(Mathf.Lerp(.72f, 1f, Mathf.Abs(Mathf.Cos(t * .8f))), 1f, 1f);
            // tintineo tenue muy cerca: recompensa la exploración a oscuras
            var p = GameManager.Instance ? GameManager.Instance.Player : null;
            float near = p ? Mathf.InverseLerp(2.4f, .8f, Vector2.Distance(p.Position, transform.position)) : 0f;
            var c = sprite.color; c.a = near * .55f; sprite.color = c; var g = glow.color; g.a = near * .3f; glow.color = g;
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (taken || !other.CompareTag("Player")) return;
            taken = true; Vector2 pos = transform.position;
            AudioManager.Play(Sfx.Shard); VfxManager.Spawn(VfxId.ShardBurst, pos, waveColor); VfxManager.Ring(pos, 1.6f, .45f, waveColor); HapticService.Light();
            EchoWaveSystem.Instance.Emit(new EchoWave { origin = pos, radius = 2.6f, speed = 6f, memory = 2f, intensity = .7f, width = .14f, color = waveColor, kind = EchoKind.Ambient, source = this });
            GameManager.Instance.ShardCollected();
            var c = sprite.color; c.a = 1f; sprite.color = c;
            Tween.To(this, .4f, t => { visual.localScale = new Vector3((1f - t) * (1f + t), 1f + t * 1.6f, 1f); visual.localPosition = Vector3.up * t * .7f; var k = sprite.color; k.a = 1f - t; sprite.color = k; var g = glow.color; g.a = (1f - t) * .6f; glow.color = g; }, Ease.OutQuad, 0f, false, () => gameObject.SetActive(false));
        }
    }
}
