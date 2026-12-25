using UnityEngine;

namespace EchoRunner
{
    /// <summary>Puzle de eco: se activa cuando un pulso del jugador (o un señuelo) llega hasta él y abre sus puertas.</summary>
    public class Resonator : MonoBehaviour, IEchoReceiver
    {
        [Tooltip("Puertas que controla")] public EchoDoor[] doors;
        [SerializeField, Tooltip("Distancia máxima a la que debe sonar el pulso")] float activationRange = 3.4f;
        [SerializeField, Tooltip("0 = permanente. Si es mayor, las puertas se cierran pasado ese tiempo")] float openSeconds;
        [SerializeField] Transform core; [SerializeField] SpriteRenderer coreSprite, baseSprite, glow; [SerializeField] Color waveColor = new(.72f, .45f, 1f);
        bool active; float timer, spin;
        public bool IsActive => active;
        public Vector2 EchoPosition => transform.position;

        public void Prepare() { if (EchoWaveSystem.Instance) EchoWaveSystem.Instance.Register(this); }
        void OnDisable() { if (EchoWaveSystem.Instance) EchoWaveSystem.Instance.Unregister(this); }

        public void OnEcho(in EchoHit hit)
        {
            if (active || !GameManager.IsPlaying) return;
            if (hit.kind != EchoKind.PlayerPulse && hit.kind != EchoKind.PlayerCharged && hit.kind != EchoKind.Decoy) return;
            if (hit.distance > Mathf.Min(activationRange, hit.radius)) return;
            active = true; timer = openSeconds;
            AudioManager.Play(Sfx.Resonator); VfxManager.Ring(transform.position, 2f, .6f, waveColor); VfxManager.Spawn(VfxId.PulseSparks, transform.position, waveColor); HapticService.Light();
            Tween.To(this, .5f, t => { core.localScale = Vector3.one * Mathf.LerpUnclamped(.6f, 1.15f, t); SetAlpha(t); }, Ease.OutElastic, 0f, false);
            Tween.Delay(this, .35f, () => SetDoors(true), false);
        }

        void SetAlpha(float a) { var c = coreSprite.color; c.a = a; coreSprite.color = c; c = baseSprite.color; c.a = a * .4f; baseSprite.color = c; c = glow.color; c.a = a * .3f; glow.color = c; }
        void SetDoors(bool open) { foreach (var d in doors) if (d) d.SetOpen(open); }

        void Update()
        {
            spin = Mathf.MoveTowards(spin, active ? 140f : 18f, Time.deltaTime * 200f); core.Rotate(0, 0, spin * Time.deltaTime);
            if (!active || openSeconds <= 0f) return;
            timer -= Time.deltaTime; if (timer > 0f) return;
            active = false; SetAlpha(0f); core.localScale = Vector3.one; SetDoors(false);
        }

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            Gizmos.color = waveColor; if (doors != null) foreach (var d in doors) if (d) Gizmos.DrawLine(transform.position, d.transform.position);
            Gizmos.color = new Color(waveColor.r, waveColor.g, waveColor.b, .25f); Gizmos.DrawWireSphere(transform.position, activationRange);
        }
#endif
    }
}
