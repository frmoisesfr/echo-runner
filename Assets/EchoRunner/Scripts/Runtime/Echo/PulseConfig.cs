using UnityEngine;

namespace EchoRunner
{
    [CreateAssetMenu(menuName = "Echo Runner/Pulse Config", fileName = "PulseConfig")]
    public class PulseConfig : ScriptableObject
    {
        [System.Serializable] public class Pulse { public float radius = 4.4f, noiseRadius = 4.4f, speed = 9f, intensity = 1f, width = .16f; public int cost = 1; }

        [Header("Toque corto")] public Pulse tap = new();
        [Header("Pulsación cargada")] public Pulse charged = new() { radius = 9f, noiseRadius = 9.5f, speed = 11f, intensity = 1.15f, width = .24f, cost = 2 };
        [Tooltip("Segundos manteniendo pulsado para cargar")] public float chargeTime = .45f;

        [Header("Energía")] public int maxEnergy = 4;
        [Tooltip("Segundos para recuperar una carga (se escala con la dificultad)")] public float secondsPerCharge = 4.5f;

        [Header("Pasos")]
        public float stepDistance = .8f;
        public float runStepRadius = 2f, runStepNoise = 2.1f, sneakStepRadius = 1.35f, stepMemory = 1.1f;
    }
}
