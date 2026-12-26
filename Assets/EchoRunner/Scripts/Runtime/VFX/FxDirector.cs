using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace EchoRunner
{
    /// <summary>Efectos de pantalla: distorsión del pulso, aberración, viñeta de peligro, destellos y sacudidas.</summary>
    public class FxDirector : SceneSingleton<FxDirector>
    {
        [SerializeField] Volume volume; [SerializeField] Image flash; [SerializeField] Image danger;
        LensDistortion lens; ChromaticAberration chroma; Vignette vignette; float pulse, chromaBase, vignetteBase, dangerLevel, dangerTarget, hurt;

        protected override void Awake()
        {
            base.Awake(); var p = volume.profile;       // copia de instancia: no altera el asset
            p.TryGet(out lens); p.TryGet(out chroma); p.TryGet(out vignette); chromaBase = chroma ? chroma.intensity.value : 0f; vignetteBase = vignette ? vignette.intensity.value : 0f; SetAlpha(flash, 0f); SetAlpha(danger, 0f);
        }

        void OnEnable() { GameEvents.ThreatChanged += OnThreat; GameEvents.PlayerHit += OnHit; }
        void OnDisable() { GameEvents.ThreatChanged -= OnThreat; GameEvents.PlayerHit -= OnHit; }
        void OnThreat(ThreatLevel t) => dangerTarget = t == ThreatLevel.Chase ? 1f : t == ThreatLevel.Alert ? .12f : 0f;
        void OnHit(Vector2 _) { hurt = 1f; Shake(.35f, .45f); Flash(new Color(1f, .2f, .3f, .4f), .4f); HapticService.Heavy(); }

        static void SetAlpha(Graphic g, float a) { var c = g.color; c.a = a; g.color = c; g.enabled = a > .002f; }

        public static void Pulse(float amount) { if (Instance) Instance.pulse = Mathf.Max(Instance.pulse, amount * (ProgressService.Settings.reducedEffects ? .25f : 1f)); }
        public static void Shake(float amount, float time) { if (CameraRig.Instance) CameraRig.Instance.Shake(amount, time); }
        public static void ResetAll() { if (!Instance) return; Instance.pulse = Instance.hurt = Instance.dangerLevel = Instance.dangerTarget = 0f; SetAlpha(Instance.flash, 0f); SetAlpha(Instance.danger, 0f); }

        public static void Flash(Color color, float time)
        {
            if (!Instance) return; var f = Instance.flash; float a = color.a * (ProgressService.Settings.reducedEffects ? .3f : 1f); f.color = color; Tween.Kill(f); Tween.To(f, time, t => SetAlpha(f, a * (1f - t)), Ease.OutQuad);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime; pulse = Mathf.MoveTowards(pulse, 0f, dt * 2.6f); hurt = Mathf.MoveTowards(hurt, 0f, dt * 1.5f); dangerLevel = Mathf.MoveTowards(dangerLevel, dangerTarget, dt * 2f);
            float wave = Mathf.Sin(pulse * Mathf.PI);
            if (lens) lens.intensity.value = -.22f * wave - .15f * hurt;
            if (chroma) chroma.intensity.value = Mathf.Clamp01(chromaBase + .55f * pulse + .8f * hurt + .18f * dangerLevel);
            if (vignette) vignette.intensity.value = vignetteBase + .08f * dangerLevel;
            float beat = .7f + .3f * Mathf.Pow(Mathf.Abs(Mathf.Sin(Time.unscaledTime * Mathf.PI / .75f)), 2f); SetAlpha(danger, dangerLevel * .24f * beat + hurt * .35f);
        }
    }
}
