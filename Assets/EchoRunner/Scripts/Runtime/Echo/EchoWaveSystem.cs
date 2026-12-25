using System.Collections.Generic;
using UnityEngine;

namespace EchoRunner
{
    /// <summary>
    /// Corazón del juego. Guarda las ondas activas, las envía al shader SG_EchoReveal como variables globales
    /// y avisa a los oyentes (enemigos, resonadores) justo cuando el frente de onda los alcanza.
    /// </summary>
    public class EchoWaveSystem : SceneSingleton<EchoWaveSystem>
    {
        public const int MaxWaves = 16;

        struct Active { public EchoWave wave; public float start; public ulong hitMask; public float Front(float clock) => (clock - start) * wave.speed; public float End => start + wave.radius / wave.speed + wave.memory; }

        static readonly int IdWaves = Shader.PropertyToID("_EchoWaves"), IdShape = Shader.PropertyToID("_EchoShape"), IdColors = Shader.PropertyToID("_EchoColors"),
                            IdCount = Shader.PropertyToID("_EchoWaveCount"), IdClock = Shader.PropertyToID("_EchoClock"), IdAmbient = Shader.PropertyToID("_EchoAmbient");

        readonly List<Active> active = new(MaxWaves);
        readonly IEchoReceiver[] receivers = new IEchoReceiver[64];   // la posición es el bit de la máscara de impactos
        readonly Vector4[] waves = new Vector4[MaxWaves], shape = new Vector4[MaxWaves], colors = new Vector4[MaxWaves];
        float clock; bool dirty = true; Color ambient = Color.clear; Color sentAmbient = Color.magenta;

        public float Clock => clock;
        public int ActiveCount => active.Count;

        /// <summary>Luz global (rgb = color, a = cantidad). La usan el laboratorio y la pantalla de derrota.</summary>
        public Color Ambient { get => ambient; set => ambient = value; }

        protected override void Awake() { base.Awake(); Push(); }

        public void Emit(in EchoWave wave)
        {
            if (active.Count >= MaxWaves) EvictWeakest();
            active.Add(new Active { wave = wave, start = clock });
            dirty = true;
        }

        void EvictWeakest()
        {
            int victim = 0; float best = float.MaxValue;
            for (int i = 0; i < active.Count; i++)
            {
                var a = active[i];
                bool small = a.wave.kind == EchoKind.Footstep || a.wave.kind == EchoKind.EnemyStep;
                float score = (a.End - clock) + (small ? 0f : 100f);
                if (score < best) { best = score; victim = i; }
            }
            active.RemoveAt(victim);
        }

        public void Register(IEchoReceiver r)
        {
            for (int i = 0; i < receivers.Length; i++)
                if (receivers[i] == null)
                {
                    receivers[i] = r;
                    // un oyente nuevo no debe reaccionar a ondas anteriores a él
                    for (int k = 0; k < active.Count; k++) { var a = active[k]; a.hitMask |= 1UL << i; active[k] = a; }
                    return;
                }
            Debug.LogWarning("EchoWaveSystem: demasiados oyentes (máximo 64).");
        }

        public void Unregister(IEchoReceiver r) { for (int i = 0; i < receivers.Length; i++) if (ReferenceEquals(receivers[i], r)) receivers[i] = null; }

        public void Clear() { active.Clear(); clock = 0f; ambient = Color.clear; dirty = true; Push(); }

        void Update()
        {
            clock += Time.deltaTime;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                if (i >= active.Count) continue;           // un oyente pudo vaciar la lista
                var a = active[i];
                float front = a.Front(clock);
                if (a.wave.kind != EchoKind.EnemyStep && a.wave.kind != EchoKind.Ambient) Notify(i, a, front);
                if (i < active.Count && clock > a.End) { active.RemoveAt(i); dirty = true; }
            }
        }

        void Notify(int index, Active a, float front)
        {
            float reach = Mathf.Max(a.wave.radius, a.wave.noiseRadius * 2f);
            ulong mask = a.hitMask; bool changed = false;
            for (int r = 0; r < receivers.Length; r++)
            {
                var rec = receivers[r];
                if (rec == null || (mask >> r & 1UL) != 0) continue;
                float d = Vector2.Distance(rec.EchoPosition, a.wave.origin);
                if (d > front || d > reach) continue;
                mask |= 1UL << r; changed = true;
                // se guarda antes de avisar: el oyente puede emitir otra onda
                if (index < active.Count && active[index].start == a.start) { var s = active[index]; s.hitMask = mask; active[index] = s; }
                rec.OnEcho(new EchoHit(a.wave, d));
            }
            if (changed && index < active.Count && active[index].start == a.start) { var s = active[index]; s.hitMask |= mask; active[index] = s; }
        }

        void LateUpdate() => Push();

        void Push()
        {
            Shader.SetGlobalFloat(IdClock, clock);
            if (ambient != sentAmbient) { Shader.SetGlobalVector(IdAmbient, ambient); sentAmbient = ambient; }
            if (!dirty) return;
            dirty = false;
            for (int i = 0; i < active.Count; i++)
            {
                var w = active[i].wave;
                waves[i] = new Vector4(w.origin.x, w.origin.y, active[i].start, w.radius);
                shape[i] = new Vector4(w.speed, w.memory, w.intensity, w.width);
                colors[i] = w.color;
            }
            Shader.SetGlobalVectorArray(IdWaves, waves); Shader.SetGlobalVectorArray(IdShape, shape); Shader.SetGlobalVectorArray(IdColors, colors);
            Shader.SetGlobalFloat(IdCount, active.Count);
        }
    }
}
