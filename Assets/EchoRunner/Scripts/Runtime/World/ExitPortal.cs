using UnityEngine;

namespace EchoRunner
{
    /// <summary>Salida. Inactiva hasta reunir los fragmentos; después late como un faro para orientar al jugador.</summary>
    public class ExitPortal : MonoBehaviour
    {
        [SerializeField] Transform ring, swirl; [SerializeField] SpriteRenderer ringSprite, swirlSprite, glow; [SerializeField] Color waveColor = new(.35f, 1f, .72f); [SerializeField] float beaconInterval = 4f;
        bool open, used; float beacon;
        public bool IsOpen => open;

        void Awake() { swirl.localScale = Vector3.zero; SetGlow(0f); }
        void SetGlow(float a) { var c = glow.color; c.a = a; glow.color = c; }

        public void Open(bool silent = false)
        {
            if (open) return; open = true; beacon = silent ? 2f : .5f;
            var rc = ringSprite.color; rc.a = .8f; ringSprite.color = rc;
            Tween.To(this, .9f, t => { swirl.localScale = Vector3.one * t * .95f; SetGlow(t * .35f); }, Ease.OutElastic, 0f, false);
            if (silent) return;
            AudioManager.Play(Sfx.PortalOpen); VfxManager.Ring(transform.position, 3f, .8f, waveColor);
        }

        void Update()
        {
            ring.Rotate(0, 0, (open ? 60f : 12f) * Time.deltaTime);
            if (!open) return;
            SetGlow(.3f + .1f * Mathf.Sin(Time.time * 3f));
            if (!GameManager.IsPlaying) return;
            beacon -= Time.deltaTime; if (beacon > 0f) return;
            beacon = beaconInterval;
            EchoWaveSystem.Instance.Emit(new EchoWave { origin = transform.position, radius = 6f, speed = 5f, memory = 1.3f, intensity = .55f, width = .16f, color = waveColor, kind = EchoKind.Ambient, source = this });
            AudioManager.PlayAt(Sfx.Star, transform.position, .25f);
        }

        void OnTriggerStay2D(Collider2D other)
        {
            if (!open || used || !other.CompareTag("Player") || Vector2.Distance(other.transform.position, transform.position) > .45f) return;
            if (!GameManager.IsPlaying) return;
            used = true; GameManager.Instance.PlayerReachedExit(this);
        }

        public void PlayEnter() => Tween.To(this, .8f, t => { swirl.localScale = Vector3.one * Mathf.LerpUnclamped(.95f, 1.6f, Mathf.Sin(t * Mathf.PI)); SetGlow(.35f + Mathf.Sin(t * Mathf.PI) * .65f); }, Ease.InOutQuad, 0f, false);
    }
}
