using UnityEngine;

namespace EchoRunner
{
    /// <summary>Animación procedural: giro suave, zancada, estiramiento, visor y aura de carga.</summary>
    public class PlayerVisual : MonoBehaviour
    {
        [SerializeField] PlayerController player;
        [SerializeField] Transform bodyRoot, footLeft, footRight;
        [SerializeField] SpriteRenderer[] parts;
        [SerializeField] SpriteRenderer aura, chargeRing;
        [SerializeField] TrailRenderer trail;
        [SerializeField] float strideFrequency = 11f, strideLength = .13f;

        float phase, angle, blinkUntil, charge, squash; Vector3 footL, footR; Color[] baseColors; bool dead; Color auraColor;

        void Awake()
        {
            footL = footLeft.localPosition; footR = footRight.localPosition;
            baseColors = new Color[parts.Length]; for (int i = 0; i < parts.Length; i++) baseColors[i] = parts[i].color;
            auraColor = aura.color;
        }

        void OnEnable() { GameEvents.ChargeChanged += OnCharge; GameEvents.PulseEmitted += OnPulse; }
        void OnDisable() { GameEvents.ChargeChanged -= OnCharge; GameEvents.PulseEmitted -= OnPulse; }
        void OnCharge(float c) => charge = c;
        void OnPulse(bool charged) => squash = charged ? 1f : .6f;

        public void ResetVisual()
        {
            Tween.Kill(this); dead = false; blinkUntil = 0f; charge = 0f; angle = 0f; squash = 0f;
            transform.localScale = Vector3.one; bodyRoot.localRotation = Quaternion.identity; SetVisible(1f); trail.Clear();
        }

        public void Hurt(float time) => blinkUntil = Time.time + time;

        public void Die()
        {
            dead = true;
            Tween.To(this, .7f, t => { transform.localScale = Vector3.one * (1f - t); bodyRoot.localRotation = Quaternion.Euler(0, 0, angle + t * 540f); }, Ease.InCubic);
        }

        /// <summary>Entrada en el portal: giro, estiramiento y desaparición.</summary>
        public void EnterPortal(Vector2 portal, float time)
        {
            dead = true; Vector3 from = player.transform.position;
            Tween.To(this, time, t => { player.transform.position = Vector3.Lerp(from, portal, t); transform.localScale = new Vector3(1f - t, (1f - t) * (1f + .6f * Mathf.Sin(t * Mathf.PI)), 1f); bodyRoot.localRotation = Quaternion.Euler(0, 0, angle + t * 720f); }, Ease.InQuad);
        }

        /// <summary>Aparición al empezar el nivel.</summary>
        public void Appear() { transform.localScale = Vector3.zero; Tween.To(this, .6f, t => transform.localScale = Vector3.one * t, Ease.OutBack); }

        void SetVisible(float a)
        {
            for (int i = 0; i < parts.Length; i++) { var c = baseColors[i]; c.a *= a; parts[i].color = c; }
        }

        void Update()
        {
            if (dead) { aura.color = Color.clear; chargeRing.enabled = false; return; }
            Vector2 v = player.Velocity; float speed = v.magnitude;
            float target = Vector2.SignedAngle(Vector2.up, player.Facing);
            angle = Mathf.LerpAngle(angle, target, 1f - Mathf.Exp(-16f * Time.deltaTime));
            bodyRoot.localRotation = Quaternion.Euler(0, 0, angle);

            float k = Mathf.Clamp01(speed / 3.3f);
            phase += Time.deltaTime * strideFrequency * Mathf.Lerp(.55f, 1f, k) * (speed > .1f ? 1f : 0f);
            float s = Mathf.Sin(phase) * strideLength * k;
            footLeft.localPosition = footL + Vector3.up * s; footRight.localPosition = footR - Vector3.up * s;

            squash = Mathf.MoveTowards(squash, 0f, Time.deltaTime * 3.2f);
            float bob = Mathf.Abs(Mathf.Sin(phase)) * .05f * k, breath = Mathf.Sin(Time.time * 2.4f) * .018f * (1f - k);
            float shake = charge * .03f * Mathf.Sin(Time.time * 60f);
            float punch = Mathf.Sin(squash * Mathf.PI * 2f) * squash * .22f;
            bodyRoot.localScale = new Vector3(1f - .07f * k + breath + punch + shake - charge * .08f, 1f + .07f * k + bob + breath + punch - shake - charge * .08f, 1f);

            var a = auraColor; a.a *= .75f + .25f * Mathf.Sin(Time.time * 3f) + charge * 1.6f; aura.color = a;
            aura.transform.localScale = Vector3.one * (1.7f + charge * .7f);
            chargeRing.enabled = charge > .02f;
            if (chargeRing.enabled) { chargeRing.transform.localScale = Vector3.one * Mathf.Lerp(2.3f, .75f, charge); var c = player.WaveColor; c.a = charge; chargeRing.color = c; }

            if (Time.time < blinkUntil) SetVisible(Mathf.Repeat(Time.time * 9f, 1f) > .45f ? 1f : .15f); else if (blinkUntil > 0f) { blinkUntil = 0f; SetVisible(1f); }
        }
    }
}
