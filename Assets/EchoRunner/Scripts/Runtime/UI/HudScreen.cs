using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EchoRunner
{
    /// <summary>Interfaz de partida: energía, carga, vida, fragmentos, señuelos y nivel de amenaza.</summary>
    public class HudScreen : UIScreen
    {
        [SerializeField] Button pause; [SerializeField] Image[] energySegments, hearts; [SerializeField] Image chargeFill, threatIcon, threatFrame; [SerializeField] TMP_Text shards, decoyCount, threatLabel, levelLabel; [SerializeField] RectTransform pulseButton, shardGroup, sneakTag; [SerializeField] CanvasGroup decoyGroup, sneakGroup; [SerializeField] RectTransform joystick, actions;
        [SerializeField, Tooltip("Reposo del joystick desde la esquina")] Vector2 stickPortrait = new(250, 300), stickLandscape = new(220, 180); [SerializeField, Tooltip("Botón de señuelo respecto al centro del grupo (diestro)")] Vector2 decoyPortrait = new(20, 440), decoyLandscape = new(-235, 120);
        [SerializeField] Color energyOn = new(.3f, .92f, 1f), energyOff = new(1, 1, 1, .12f), calm = new(.45f, .6f, .75f), alert = new(1f, .75f, .25f), chase = new(1f, .25f, .38f); int lastFull = -1;

        void Awake() => pause.onClick.AddListener(() => GameManager.Instance.Pause());

        void OnEnable()
        {
            GameEvents.EnergyChanged += OnEnergy; GameEvents.ChargeChanged += OnCharge; GameEvents.EnergyEmpty += OnEmpty; GameEvents.ShardsChanged += OnShards; GameEvents.HealthChanged += OnHealth; GameEvents.DecoysChanged += OnDecoys; GameEvents.ThreatChanged += OnThreat; GameEvents.SneakChanged += OnSneak; AdaptiveCanvas.OrientationChanged += LayoutControls; Refresh();
        }

        void OnDisable()
        {
            GameEvents.EnergyChanged -= OnEnergy; GameEvents.ChargeChanged -= OnCharge; GameEvents.EnergyEmpty -= OnEmpty; GameEvents.ShardsChanged -= OnShards; GameEvents.HealthChanged -= OnHealth; GameEvents.DecoysChanged -= OnDecoys; GameEvents.ThreatChanged -= OnThreat; GameEvents.SneakChanged -= OnSneak; AdaptiveCanvas.OrientationChanged -= LayoutControls;
        }

        void Refresh()
        {
            var gm = GameManager.Instance; if (!gm || !LevelManager.Instance || !LevelManager.Instance.Current) return; lastFull = -1;
            OnEnergy(gm.Pulse.Energy, gm.Pulse.Config.maxEnergy); OnCharge(0f); OnShards(gm.ShardsTaken, LevelManager.Instance.Current.Shards.Length); OnHealth(gm.Player.Health, gm.Player.Config.maxHealth); OnDecoys(gm.Decoys.Count); OnThreat(ThreatLevel.Calm); sneakGroup.alpha = 0f; levelLabel.text = LevelManager.Instance.Info.title;
            LayoutControls(AdaptiveCanvas.Portrait);
        }

        /// <summary>Coloca joystick y acciones según la orientación y la mano dominante; también al girar el móvil en plena partida.</summary>
        void LayoutControls(bool portrait)
        {
            bool left = ProgressService.Settings.leftHanded; float width = portrait ? .58f : .5f, top = portrait ? .72f : .78f;
            joystick.anchorMin = new Vector2(left ? 1f - width : 0f, 0f); joystick.anchorMax = new Vector2(left ? 1f : width, top); joystick.offsetMin = joystick.offsetMax = Vector2.zero;
            joystick.GetComponent<VirtualJoystick>().SetHome(portrait ? stickPortrait : stickLandscape, left);
            float x = left ? 0f : 1f, margin = portrait ? 40f : 24f; actions.anchorMin = actions.anchorMax = actions.pivot = new Vector2(x, 0f); actions.anchoredPosition = new Vector2(left ? margin : -margin, portrait ? 60f : 20f);
            var d = portrait ? decoyPortrait : decoyLandscape; if (left) d.x = -d.x; ((RectTransform)decoyGroup.transform).anchoredPosition = d;
        }

        void OnEnergy(float e, int max)
        {
            for (int i = 0; i < energySegments.Length; i++)
            {
                float f = Mathf.Clamp01(e - i); var c = Color.Lerp(energyOff, energyOn, f >= 1f ? 1f : f * .45f); energySegments[i].color = c;
            }
            int full = Mathf.FloorToInt(e + .001f); if (lastFull >= 0 && full > lastFull) { var s = energySegments[Mathf.Min(full, energySegments.Length) - 1].rectTransform; Tween.Kill(s); Tween.To(s, .4f, t => s.localScale = Vector3.one * Mathf.LerpUnclamped(1.12f, 1f, t), Ease.OutBack); } lastFull = full;
        }

        void OnCharge(float c) { chargeFill.fillAmount = c; chargeFill.color = c >= 1f ? Color.white : new Color(1, 1, 1, .55f); }
        void OnEmpty() { Vector3 p = Vector3.zero; Tween.Kill(pulseButton); Tween.To(pulseButton, .35f, t => pulseButton.localPosition = p + Vector3.right * (Mathf.Sin(t * 30f) * (1f - t) * 16f), Ease.Linear); }
        void OnShards(int n, int total) { shardGroup.gameObject.SetActive(total > 0); shards.text = $"{n}/{total}"; if (n > 0) Tween.To(shardGroup, .5f, t => shardGroup.localScale = Vector3.one * Mathf.LerpUnclamped(1.35f, 1f, t), Ease.OutElastic); }

        void OnHealth(int hp, int max)
        {
            for (int i = 0; i < hearts.Length; i++) { hearts[i].gameObject.SetActive(i < max); hearts[i].color = i < hp ? new Color(1f, .33f, .45f) : new Color(1, 1, 1, .14f); }
            if (hp < max && hp >= 0 && hp < hearts.Length) { var h = hearts[hp].rectTransform; Tween.To(h, .5f, t => h.localScale = Vector3.one * Mathf.LerpUnclamped(1.8f, 1f, t), Ease.OutElastic); }
        }

        void OnDecoys(int n) { decoyCount.text = n.ToString(); decoyGroup.alpha = n > 0 ? 1f : 0f; decoyGroup.blocksRaycasts = n > 0; }
        void OnSneak(bool on) { float a = sneakGroup.alpha, b = on ? 1f : 0f; Tween.Kill(sneakGroup); Tween.To(sneakGroup, .2f, t => sneakGroup.alpha = Mathf.Lerp(a, b, t)); }

        void OnThreat(ThreatLevel t)
        {
            var c = t == ThreatLevel.Chase ? chase : t == ThreatLevel.Alert ? alert : calm; threatIcon.color = threatLabel.color = c; var f = c; f.a = t == ThreatLevel.Calm ? .25f : .9f; threatFrame.color = f; threatLabel.text = t == ThreatLevel.Chase ? "TE PERSIGUEN" : t == ThreatLevel.Alert ? "TE HAN OÍDO" : "SILENCIO";
            var rt = threatFrame.rectTransform; Tween.Kill(rt); if (t != ThreatLevel.Calm) Tween.To(rt, .4f, k => rt.localScale = Vector3.one * Mathf.LerpUnclamped(1.2f, 1f, k), Ease.OutBack);
        }
    }
}
