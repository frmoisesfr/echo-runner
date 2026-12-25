using System.Collections;
using UnityEngine;

namespace EchoRunner
{
    /// <summary>Movimiento, pasos, sigilo y vida del corredor.</summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] PlayerConfig config;
        [SerializeField] PulseConfig pulseConfig;
        [SerializeField] PlayerVisual visual;

        Rigidbody2D body; float stepAccumulator; Vector2 lastPosition; float invulnerableUntil; bool sneaking;

        public PlayerConfig Config => config;
        public PlayerVisual Visual => visual;
        public Vector2 Position => body ? body.position : (Vector2)transform.position;
        public Vector2 Velocity => body.linearVelocity;
        public Vector2 Facing { get; private set; } = Vector2.up;
        public bool ControlEnabled { get; private set; }
        public bool IsSneaking => sneaking;
        public bool IsMoving => body.linearVelocity.sqrMagnitude > .09f;
        public bool IsRunning => IsMoving && !sneaking;
        public bool IsAlive => Health > 0;
        public bool IsInvulnerable => Time.time < invulnerableUntil;
        public int Health { get; private set; }
        public Color WaveColor { get; set; } = new(.30f, .92f, 1f);
        public float MemorySeconds { get; set; } = 4f;

        void Awake() { body = GetComponent<Rigidbody2D>(); }

        public void Spawn(Vector2 position)
        {
            gameObject.SetActive(true);
            transform.position = position; body.position = position; body.linearVelocity = Vector2.zero; lastPosition = position;
            Health = config.maxHealth; invulnerableUntil = 0f; stepAccumulator = 0f; Facing = Vector2.up;
            visual.ResetVisual();
            GameEvents.HealthChanged?.Invoke(Health, config.maxHealth);
        }

        public void SetControl(bool on)
        {
            ControlEnabled = on;
            body.simulated = on;
            if (!on) body.linearVelocity = Vector2.zero;
        }

        void FixedUpdate()
        {
            if (!ControlEnabled) return;
            var input = InputReader.Instance;
            Vector2 move = input ? input.Move : Vector2.zero;
            float mag = move.magnitude;
            bool nowSneaking = mag > .05f && (input.SneakHeld || mag < config.sneakThreshold);
            if (nowSneaking != sneaking) { sneaking = nowSneaking; GameEvents.SneakChanged?.Invoke(sneaking); }

            Vector2 target = mag < .05f ? Vector2.zero : move / mag * (sneaking ? config.sneakSpeed : config.runSpeed);
            body.linearVelocity = Vector2.MoveTowards(body.linearVelocity, target, config.acceleration * Time.fixedDeltaTime);
            if (mag > .05f) Facing = move / mag;

            float moved = Vector2.Distance(body.position, lastPosition); lastPosition = body.position;
            if (moved > .5f) return;                       // teletransporte
            stepAccumulator += moved;
            if (stepAccumulator >= pulseConfig.stepDistance) { stepAccumulator = 0f; Step(); }
        }

        void Step()
        {
            EchoWaveSystem.Instance.Emit(new EchoWave
            {
                origin = body.position, radius = sneaking ? pulseConfig.sneakStepRadius : pulseConfig.runStepRadius, speed = 7f, memory = pulseConfig.stepMemory,
                intensity = sneaking ? .28f : .42f, width = .10f, color = WaveColor, kind = EchoKind.Footstep, noiseRadius = sneaking ? 0f : pulseConfig.runStepNoise, source = this
            });
            AudioManager.Play(Sfx.Step, sneaking ? .25f : .7f, .12f);
        }

        /// <summary>Recibe un golpe. Con vida restante, el traje suelta un eco de emergencia que aturde.</summary>
        public bool Hit(Vector2 from)
        {
            if (!ControlEnabled || !IsAlive || IsInvulnerable) return false;
            Health--; invulnerableUntil = Time.time + config.invulnerability;
            GameEvents.HealthChanged?.Invoke(Health, config.maxHealth);
            GameEvents.PlayerHit?.Invoke(from);
            AudioManager.Play(Sfx.Hit);
            VfxManager.Spawn(VfxId.HitBurst, Position, new Color(1f, .3f, .4f));
            VfxManager.Ring(Position, 2.6f, .5f, new Color(1f, .35f, .45f, .9f));
            if (IsAlive)
            {
                visual.Hurt(config.invulnerability);
                EchoWaveSystem.Instance.Emit(new EchoWave { origin = Position, radius = 5f, speed = 12f, memory = 2f, intensity = .9f, width = .22f, color = new Color(1f, .45f, .5f), kind = EchoKind.Ambient, source = this });
            }
            else StartCoroutine(DieRoutine());
            return true;
        }

        IEnumerator DieRoutine()
        {
            SetControl(false); visual.Die();
            yield return null;
            GameManager.Instance.PlayerDied();
        }
    }
}
