using UnityEngine;

namespace EchoRunner
{
    /// <summary>Animación procedural del enemigo: patas, respiración, ojos y señales de alerta por estado.</summary>
    public class EnemyVisual : MonoBehaviour
    {
        [SerializeField] EnemyBrain brain;
        [SerializeField] Transform bodyRoot;
        [SerializeField] SpriteRenderer body;
        [SerializeField] SpriteRenderer[] eyes;
        [SerializeField] Transform[] legs;
        [SerializeField] SpriteRenderer aura, alertIcon;
        [SerializeField] float legSwing = 22f;

        Color color; float phase, angle, glow, stepTimer; Quaternion[] legRest; SpriteRenderer[] legSprites; Vector3 iconRest;

        void Awake()
        {
            color = brain.Config.color;
            legRest = new Quaternion[legs.Length]; for (int i = 0; i < legs.Length; i++) legRest[i] = legs[i].localRotation;
            iconRest = alertIcon.transform.localScale; alertIcon.enabled = false;
            legSprites = System.Array.ConvertAll(legs, l => l.GetComponent<SpriteRenderer>());
            foreach (var l in legSprites) SetColor(l, 0f);
        }

        void OnEnable() => brain.Machine.Changed += OnState;
        void OnDisable() => brain.Machine.Changed -= OnState;

        static float GlowFor(EnemyStateId s) => s switch { EnemyStateId.Alert => .75f, EnemyStateId.Investigate => .35f, EnemyStateId.Chase => 1f, EnemyStateId.Search => .3f, EnemyStateId.Stunned => .4f, _ => 0f };

        void OnState(EnemyStateId from, EnemyStateId to)
        {
            if (to == EnemyStateId.Alert) Pop(new Color(1f, .8f, .25f)); else if (to == EnemyStateId.Chase) Pop(new Color(1f, .25f, .35f));
        }

        void Pop(Color c)
        {
            var tr = alertIcon.transform; Tween.Kill(alertIcon); alertIcon.enabled = true; alertIcon.color = c;
            Tween.To(alertIcon, .35f, t => tr.localScale = iconRest * t, Ease.OutBack, 0f, false);
            Tween.To(alertIcon, .3f, t => { var k = c; k.a = 1f - t; alertIcon.color = k; }, Ease.Linear, .9f, false, () => alertIcon.enabled = false);
        }

        void SetColor(SpriteRenderer r, float a) { if (!r) return; var c = color; c.a = a; r.color = c; }

        void Update()
        {
            var state = brain.Machine.CurrentId; var motor = brain.Motor; float dt = Time.deltaTime;
            transform.position = Vector3.Lerp(transform.position, motor.Position, 1f - Mathf.Exp(-30f * dt));
            float target = Vector2.SignedAngle(Vector2.up, motor.Facing);
            angle = Mathf.LerpAngle(angle, target, 1f - Mathf.Exp(-(state == EnemyStateId.Chase ? 16f : 8f) * dt));
            float wobble = state == EnemyStateId.Stunned ? Mathf.Sin(Time.time * 26f) * 14f : state == EnemyStateId.Alert ? Mathf.Sin(Time.time * 50f) * 4f : 0f;
            bodyRoot.localRotation = Quaternion.Euler(0, 0, angle + wobble);

            float speed = motor.CurrentSpeed; phase += dt * (2f + speed * 7f);
            for (int i = 0; i < legs.Length; i++) legs[i].localRotation = legRest[i] * Quaternion.Euler(0, 0, Mathf.Sin(phase + i * 2.1f) * legSwing * Mathf.Clamp01(.15f + speed));
            float breath = 1f + Mathf.Sin(Time.time * (state == EnemyStateId.Dormant ? 1.2f : 3f)) * (state == EnemyStateId.Dormant ? .07f : .03f);
            body.transform.localScale = new Vector3(breath, 2f - breath, 1f);

            glow = Mathf.MoveTowards(glow, GlowFor(state), dt * 3.5f);
            SetColor(body, glow * .75f);
            for (int i = 0; i < legs.Length; i++) SetColor(legSprites[i], glow * .6f);
            float dist = brain.Player ? Vector2.Distance(brain.Player.Position, motor.Position) : 99f;
            // los ojos se intuyen al acercarse: peligro legible sin gastar un pulso
            float near = Mathf.InverseLerp(4.2f, 1.6f, dist) * (state == EnemyStateId.Dormant ? .25f : .8f);
            float blink = Mathf.Repeat(Time.time + angle * .01f, 3.7f) < .12f ? .1f : 1f;
            foreach (var e in eyes) SetColor(e, Mathf.Max(near, glow * 1.4f) * blink);
            var a = color; a.a = glow * .22f; aura.color = a;

            Steps(state, speed, dist, dt);
        }

        /// <summary>Las pisadas enemigas también se ven como ondas rojas cuando el jugador está cerca.</summary>
        void Steps(EnemyStateId state, float speed, float dist, float dt)
        {
            if (speed < .2f || dist > 7f || !GameManager.IsPlaying) return;
            stepTimer -= dt * speed; if (stepTimer > 0f) return;
            stepTimer = 1.15f; bool chase = state == EnemyStateId.Chase;
            EchoWaveSystem.Instance.Emit(new EchoWave { origin = brain.Position, radius = chase ? 1.9f : 1.3f, speed = 4.5f, memory = .7f, intensity = chase ? .5f : .3f, width = .09f, color = color, kind = EchoKind.EnemyStep, source = brain });
            AudioManager.PlayAt(Sfx.Step, brain.Position, chase ? .8f : .45f);
        }
    }
}
