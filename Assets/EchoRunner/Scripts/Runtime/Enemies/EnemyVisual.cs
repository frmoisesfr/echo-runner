using UnityEngine;

namespace EchoRunner
{
    /// <summary>Criatura en penumbra: dibujo por dirección y paso, respiración y ojos que cambian de color según su estado.</summary>
    public class EnemyVisual : MonoBehaviour
    {
        [SerializeField] EnemyBrain brain;
        [SerializeField] Transform bodyRoot;
        [SerializeField] DirectionalSprite sprite;
        [SerializeField] SpriteRenderer[] eyes;
        [SerializeField, Tooltip("Ojo derecho sobre el modelo: x derecha, y arriba, z delante")] Vector3 eyePosition = new(.1f, 1.42f, .7f);
        [SerializeField] SpriteRenderer aura, alertIcon;
        [SerializeField, Tooltip("Color del cuerpo en calma; al detectar se acerca al color de peligro")] Color skin = new(.42f, .74f, .92f);
        [SerializeField] float stride = 7f;

        static readonly Color Calm = new(.45f, .95f, 1f), Heard = new(1f, .74f, .2f), Hunting = new(1f, .2f, .28f);
        Color color, eyeColor = Calm; float phase, angle, glow, stepTimer; Vector3 iconRest;

        void Awake()
        {
            color = brain.Config.color; iconRest = alertIcon.transform.localScale; alertIcon.enabled = false; Paint(sprite.Renderer, skin, 0f);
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

        static void Paint(SpriteRenderer r, Color c, float a) { c.a = a; r.color = c; }
        static Color EyesFor(EnemyStateId s) => s switch { EnemyStateId.Chase => Hunting, EnemyStateId.Alert or EnemyStateId.Investigate or EnemyStateId.Search => Heard, _ => Calm };

        void Update()
        {
            var state = brain.Machine.CurrentId; var motor = brain.Motor; float dt = Time.deltaTime;
            transform.position = Vector3.Lerp(transform.position, motor.Position, 1f - Mathf.Exp(-30f * dt));
            float target = Vector2.SignedAngle(Vector2.up, motor.Facing);
            angle = Mathf.LerpAngle(angle, target, 1f - Mathf.Exp(-(state == EnemyStateId.Chase ? 16f : 8f) * dt));
            float wobble = state == EnemyStateId.Stunned ? Mathf.Sin(Time.time * 26f) * 14f : state == EnemyStateId.Alert ? Mathf.Sin(Time.time * 50f) * 4f : 0f;
            bodyRoot.localRotation = Quaternion.Euler(0, 0, wobble);

            float speed = motor.CurrentSpeed; phase += dt * speed * stride; sprite.Show(angle, phase, speed > .15f);
            float breath = Mathf.Sin(Time.time * (state == EnemyStateId.Dormant ? 1.2f : 3f)) * (state == EnemyStateId.Dormant ? .05f : .025f);
            sprite.transform.localScale = new Vector3(1f - breath * .5f, 1f + breath, 1f);

            glow = Mathf.MoveTowards(glow, GlowFor(state), dt * 3.5f); eyeColor = Color.Lerp(eyeColor, EyesFor(state), 1f - Mathf.Exp(-12f * dt));
            float dist = brain.Player ? Vector2.Distance(brain.Player.Position, motor.Position) : 99f;
            // se intuye al acercarse: peligro legible sin gastar un pulso
            float near = Mathf.InverseLerp(4.2f, 1.6f, dist) * (state == EnemyStateId.Dormant ? .25f : .8f);
            Paint(sprite.Renderer, Color.Lerp(skin, color, glow * .45f), Mathf.Max(glow * .7f, near * .28f));
            float blink = Mathf.Repeat(Time.time + phase * .01f, 3.7f) < .12f ? .1f : 1f, shine = Mathf.Max(near, glow * 1.4f) * blink;
            for (int i = 0; i < eyes.Length; i++)
            {
                float side = i == 0 ? -1f : 1f; eyes[i].enabled = sprite.FacesCamera(new Vector3(side * .7f, 0f, 1f)); if (!eyes[i].enabled) continue;
                eyes[i].transform.localPosition = sprite.Project(new Vector3(side * eyePosition.x, eyePosition.y, eyePosition.z)); Paint(eyes[i], eyeColor, shine);
            }
            Paint(aura, color, glow * .22f);
            // quien está más abajo en la pantalla tapa al que está detrás
            if (brain.Player) { int order = motor.Position.y < brain.Player.Position.y ? 13 : 3; sprite.Renderer.sortingOrder = order; foreach (var e in eyes) e.sortingOrder = order + 1; }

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
