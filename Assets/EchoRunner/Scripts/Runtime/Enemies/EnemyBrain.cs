using System.Collections.Generic;
using UnityEngine;

namespace EchoRunner
{
    /// <summary>
    /// Cerebro del enemigo: reúne sentidos y memoria y delega las decisiones en la máquina de estados.
    /// Dormant/Patrol → Alert → Investigate → Chase → Search → Return
    /// </summary>
    [RequireComponent(typeof(EnemyMotor))]
    public class EnemyBrain : MonoBehaviour, IEchoReceiver
    {
        [SerializeField] EnemyConfig config;
        [SerializeField] LayerMask wallMask;
        [Tooltip("Hijos de este objeto = puntos de patrulla, en orden. Se pueden mover en la escena.")]
        [SerializeField] Transform patrolRoute;

        readonly EnemyStateMachine machine = new();
        readonly List<Vector2> waypoints = new();
        bool initialized;

        public EnemyConfig Config => config;
        public EnemyMotor Motor { get; private set; }
        public EnemyStateMachine Machine => machine;
        public PlayerController Player { get; private set; }
        public IReadOnlyList<Vector2> Waypoints => waypoints;
        public Vector2 Home { get; private set; }
        public Vector2 PointOfInterest { get; set; }
        public int WaypointIndex { get; set; }
        /// <summary>Si la alerta termina en persecución directa en lugar de investigar.</summary>
        public bool AlertLeadsToChase { get; set; }
        public float SpeedScale { get; private set; } = 1f;
        public float HearingScale { get; private set; } = 1f;
        public Vector2 Position => Motor.Position;
        public Vector2 EchoPosition => Motor ? Motor.Position : (Vector2)transform.position;
        public float HearingRadius(float noise) => noise * config.hearing * HearingScale;

        void Awake()
        {
            Motor = GetComponent<EnemyMotor>();
            machine.Add(new DormantState(this)); machine.Add(new PatrolState(this)); machine.Add(new AlertState(this)); machine.Add(new InvestigateState(this));
            machine.Add(new ChaseState(this)); machine.Add(new SearchState(this)); machine.Add(new ReturnState(this)); machine.Add(new StunnedState(this));
        }

        public void Initialize(PlayerController player, GridNavigator navigator, float speedScale, float hearingScale)
        {
            Player = player; SpeedScale = speedScale; HearingScale = hearingScale;
            Motor.Initialize(navigator); Home = Motor.Position; WaypointIndex = 0;
            waypoints.Clear();
            if (patrolRoute) foreach (Transform t in patrolRoute) waypoints.Add(t.position);
            initialized = true;
            EchoWaveSystem.Instance.Register(this);
            machine.Go(config.startsDormant ? EnemyStateId.Dormant : EnemyStateId.Patrol);
        }

        void OnDisable() { if (EchoWaveSystem.Instance) EchoWaveSystem.Instance.Unregister(this); }

        void FixedUpdate()
        {
            if (!initialized || !GameManager.IsPlaying) return;
            machine.Tick(Time.fixedDeltaTime);
            Motor.Tick(Time.fixedDeltaTime);
            TryCatchPlayer();
        }

        public void OnEcho(in EchoHit hit)
        {
            if (!initialized || !GameManager.IsPlaying || ReferenceEquals(hit.source, this) || hit.noiseRadius <= 0f) return;
            if (hit.distance > HearingRadius(hit.noiseRadius)) return;
            if (machine.CurrentId == EnemyStateId.Stunned || machine.Current.OnNoise(hit)) return;
            if (hit.kind == EchoKind.Decoy) ProgressService.Unlock(AchievementId.MasterOfDistraction);
            React(hit.origin, hit.FromPlayer && hit.distance < 1.8f);
        }

        /// <summary>Un ruido o una vibración llama su atención: pasa por la alerta antes de moverse.</summary>
        public void React(Vector2 point, bool direct) { PointOfInterest = point; AlertLeadsToChase = direct; machine.Go(EnemyStateId.Alert); }

        /// <summary>Siente las vibraciones del jugador si está cerca y no hay muro en medio.</summary>
        public bool SensesPlayer(float multiplier = 1f)
        {
            if (!Player || !Player.IsAlive || !Player.ControlEnabled) return false;
            float d = Vector2.Distance(Player.Position, Position);
            float reach = (Player.IsRunning ? config.senseRunning : config.senseTouch) * multiplier;
            return d <= reach && HasLineOfSight(Player.Position);
        }

        public bool HasLineOfSight(Vector2 p) => !Physics2D.Linecast(Position, p, wallMask);

        void TryCatchPlayer()
        {
            if (machine.CurrentId == EnemyStateId.Stunned || !Player || Player.IsInvulnerable || !Player.IsAlive) return;
            if (Vector2.Distance(Player.Position, Position) > config.catchRadius || !Player.Hit(Position)) return;
            machine.Go(EnemyStateId.Stunned);
        }

        public void Stun() { if (initialized && machine.CurrentId != EnemyStateId.Stunned) machine.Go(EnemyStateId.Stunned); }

#if UNITY_EDITOR
        void OnDrawGizmos()
        {
            if (!config) return;
            Gizmos.color = config.color; Gizmos.DrawWireSphere(transform.position, .3f);
            if (!patrolRoute) return;
            Vector3 prev = transform.position;
            foreach (Transform t in patrolRoute) { Gizmos.DrawLine(prev, t.position); Gizmos.DrawSphere(t.position, .1f); prev = t.position; }
        }

        void OnDrawGizmosSelected()
        {
            if (!config) return;
            Gizmos.color = new Color(1, 1, 0, .6f); Gizmos.DrawWireSphere(transform.position, config.senseRunning);
            Gizmos.color = new Color(1, 0, 0, .8f); Gizmos.DrawWireSphere(transform.position, config.senseTouch);
        }
#endif
    }
}
