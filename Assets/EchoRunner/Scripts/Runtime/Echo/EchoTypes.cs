using UnityEngine;

namespace EchoRunner
{
    public enum EchoKind { PlayerPulse, PlayerCharged, Footstep, Glass, Decoy, EnemyCall, EnemyStep, Ambient }

    /// <summary>Descripción completa de una onda sonora: lo que se ve y lo que se oye.</summary>
    public struct EchoWave
    {
        public Vector2 origin;
        public float radius;        // alcance visual
        public float speed;         // unidades por segundo
        public float memory;        // segundos que tarda en olvidarse lo revelado
        public float intensity;
        public float width;         // grosor del frente
        public Color color;
        public EchoKind kind;
        public float noiseRadius;   // alcance sonoro (0 = silenciosa)
        public Object source;       // quien la emite, para no oírse a sí mismo
    }

    /// <summary>Aviso que recibe un oyente cuando el frente de onda llega hasta él.</summary>
    public readonly struct EchoHit
    {
        public readonly Vector2 origin; public readonly float distance, radius, noiseRadius; public readonly EchoKind kind; public readonly Object source;
        public EchoHit(in EchoWave w, float distance) { origin = w.origin; this.distance = distance; radius = w.radius; noiseRadius = w.noiseRadius; kind = w.kind; source = w.source; }
        public bool FromPlayer => kind == EchoKind.PlayerPulse || kind == EchoKind.PlayerCharged || kind == EchoKind.Footstep || kind == EchoKind.Glass;
    }

    public interface IEchoReceiver
    {
        Vector2 EchoPosition { get; }
        void OnEcho(in EchoHit hit);
    }
}
