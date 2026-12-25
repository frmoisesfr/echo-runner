using UnityEngine;

namespace EchoRunner
{
    /// <summary>Valores resueltos para un nivel concreto.</summary>
    [System.Serializable]
    public struct DifficultySnapshot
    {
        public float memorySeconds, introMemory, enemySpeed, enemyHearing, energyRegen;
        public int width, height, enemies, shards, doors, spikes, glass, decoys;
    }

    /// <summary>
    /// Curvas de progresión: eje X = avance de la campaña (0 = primer nivel, 1 = último; el Abismo llega a 1,5).
    /// Todo el equilibrio del juego se ajusta desde este único asset.
    /// </summary>
    [CreateAssetMenu(menuName = "Echo Runner/Difficulty Profile", fileName = "DifficultyProfile")]
    public class DifficultyProfile : ScriptableObject
    {
        [Header("Percepción")]
        [Tooltip("Segundos que se recuerda lo revelado")] public AnimationCurve memorySeconds = new(new(0, 6f), new(1, 3f), new(1.5f, 2.4f));
        [Tooltip("Segundos de vista previa del laberinto")] public AnimationCurve introMemory = new(new(0, 4f), new(1, 2.2f), new(1.5f, 1.6f));
        [Header("Enemigos")]
        public AnimationCurve enemySpeed = new(new(0, .82f), new(1, 1f), new(1.5f, 1.14f));
        public AnimationCurve enemyHearing = new(new(0, .75f), new(1, 1.1f), new(1.5f, 1.25f));
        [Header("Jugador")] public AnimationCurve energyRegen = new(new(0, 1.35f), new(1, .9f), new(1.5f, .8f));
        [Header("Generación del laberinto")]
        public AnimationCurve width = new(new(0, 9), new(1, 19), new(1.5f, 21));
        public AnimationCurve height = new(new(0, 11), new(1, 27), new(1.5f, 31));
        public AnimationCurve enemies = new(new(0, 0), new(.1f, 1), new(1, 6), new(1.5f, 8));
        public AnimationCurve shards = new(new(0, 1), new(1, 5), new(1.5f, 6));
        public AnimationCurve doors = new(new(0, 0), new(.25f, 1), new(1, 2.2f), new(1.5f, 3));
        public AnimationCurve spikes = new(new(0, 0), new(.35f, .6f), new(1, 5), new(1.5f, 7));
        public AnimationCurve glass = new(new(0, 0), new(.2f, 1), new(1, 6), new(1.5f, 8));
        public AnimationCurve decoys = new(new(0, 0), new(.28f, 1), new(1, 2), new(1.5f, 2));

        [Header("Ayuda dinámica (tras varias derrotas seguidas en un nivel)")]
        public int failuresBeforeAssist = 2; [Range(0, .2f)] public float assistPerFailure = .08f; [Range(0, .5f)] public float maxAssist = .32f;

        static int Odd(float v) { int i = Mathf.RoundToInt(v); return i % 2 == 0 ? i + 1 : i; }

        public DifficultySnapshot Evaluate(float t) => new()
        {
            memorySeconds = memorySeconds.Evaluate(t), introMemory = introMemory.Evaluate(t), enemySpeed = enemySpeed.Evaluate(t), enemyHearing = enemyHearing.Evaluate(t), energyRegen = energyRegen.Evaluate(t),
            width = Odd(width.Evaluate(t)), height = Odd(height.Evaluate(t)), enemies = Mathf.RoundToInt(enemies.Evaluate(t)), shards = Mathf.Max(1, Mathf.RoundToInt(shards.Evaluate(t))), doors = Mathf.RoundToInt(doors.Evaluate(t)),
            spikes = Mathf.RoundToInt(spikes.Evaluate(t)), glass = Mathf.RoundToInt(glass.Evaluate(t)), decoys = Mathf.RoundToInt(decoys.Evaluate(t))
        };

        /// <summary>Suaviza el nivel si el jugador se atasca. No cambia el laberinto: su memoria sigue sirviendo.</summary>
        public DifficultySnapshot ApplyAssist(DifficultySnapshot s, int failures)
        {
            float a = AssistAmount(failures);
            s.enemyHearing *= 1f - a; s.enemySpeed *= 1f - a * .5f; s.memorySeconds *= 1f + a; s.energyRegen *= 1f + a; s.introMemory *= 1f + a;
            return s;
        }

        public float AssistAmount(int failures) => Mathf.Min(maxAssist, Mathf.Max(0, failures - failuresBeforeAssist + 1) * assistPerFailure);
    }
}
