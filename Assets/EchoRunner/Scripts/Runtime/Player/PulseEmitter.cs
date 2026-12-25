using UnityEngine;

namespace EchoRunner
{
    /// <summary>Convierte la pulsación en onda: toque = eco corto, mantener = eco cargado (más alcance, más ruido).</summary>
    public class PulseEmitter : MonoBehaviour
    {
        [SerializeField] PlayerController player;
        [SerializeField] PulseConfig config;

        float energy, chargeStart = -1f; bool chargeSound;
        InputReader input;

        public PulseConfig Config => config;
        public float Energy => energy;
        public float RegenMultiplier { get; set; } = 1f;
        public bool Unlimited { get; set; }
        // ajustes en vivo del laboratorio
        public float RadiusScale { get; set; } = 1f;
        public float SpeedScale { get; set; } = 1f;

        void Start() { input = InputReader.Instance; if (input) { input.PulsePressed += Press; input.PulseReleased += Release; } }
        void OnDestroy() { if (input) { input.PulsePressed -= Press; input.PulseReleased -= Release; } }

        public void ResetEnergy() { energy = config.maxEnergy; chargeStart = -1f; GameEvents.EnergyChanged?.Invoke(energy, config.maxEnergy); GameEvents.ChargeChanged?.Invoke(0f); }
        public void CancelCharge() { if (chargeStart < 0f) return; chargeStart = -1f; AudioManager.StopCharge(); GameEvents.ChargeChanged?.Invoke(0f); }

        void Press()
        {
            if (!player.ControlEnabled || Time.timeScale == 0f) return;
            if (energy < config.tap.cost && !Unlimited) { AudioManager.Play(Sfx.Empty); GameEvents.EnergyEmpty?.Invoke(); return; }
            chargeStart = Time.time; chargeSound = false;
        }

        void Release()
        {
            if (chargeStart < 0f) return;
            bool charged = Time.time - chargeStart >= config.chargeTime && (energy >= config.charged.cost || Unlimited);
            CancelCharge();
            if (player.ControlEnabled && Time.timeScale > 0f) Emit(charged);
        }

        void Update()
        {
            if (!player.ControlEnabled) { CancelCharge(); return; }
            if (energy < config.maxEnergy)
            {
                energy = Mathf.Min(config.maxEnergy, energy + Time.deltaTime * RegenMultiplier / config.secondsPerCharge);
                GameEvents.EnergyChanged?.Invoke(energy, config.maxEnergy);
            }
            if (chargeStart >= 0f && (energy >= config.charged.cost || Unlimited))
            {
                float held = Time.time - chargeStart;
                if (held > .12f && !chargeSound) { chargeSound = true; AudioManager.StartCharge(); }
                GameEvents.ChargeChanged?.Invoke(Mathf.Clamp01((held - .08f) / (config.chargeTime - .08f)));
            }
        }

        public void Emit(bool charged)
        {
            var p = charged ? config.charged : config.tap;
            if (!Unlimited) { energy = Mathf.Max(0f, energy - p.cost); GameEvents.EnergyChanged?.Invoke(energy, config.maxEnergy); }
            float radius = p.radius * RadiusScale;
            EchoWaveSystem.Instance.Emit(new EchoWave
            {
                origin = player.Position, radius = radius, speed = p.speed * SpeedScale, memory = player.MemorySeconds, intensity = p.intensity, width = p.width,
                color = player.WaveColor, kind = charged ? EchoKind.PlayerCharged : EchoKind.PlayerPulse, noiseRadius = p.noiseRadius * RadiusScale, source = player
            });
            AudioManager.Play(charged ? Sfx.PulseCharged : Sfx.PulseTap, 1f, .04f);
            VfxManager.Ring(player.Position, charged ? 2.4f : 1.4f, charged ? .5f : .35f, player.WaveColor);
            if (charged) VfxManager.Spawn(VfxId.PulseSparks, player.Position, player.WaveColor);
            FxDirector.Pulse(charged ? 1f : .45f);
            HapticService.Light();
            GameEvents.PulseEmitted?.Invoke(charged);
        }
    }
}
