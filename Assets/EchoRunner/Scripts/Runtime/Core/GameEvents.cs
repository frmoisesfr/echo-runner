using System;
using UnityEngine;

namespace EchoRunner
{
    /// <summary>Bus de eventos: los sistemas se comunican sin conocerse entre sí.</summary>
    public static class GameEvents
    {
        public static Action<GameState> StateChanged;
        public static Action<float, int> EnergyChanged;          // energía actual, máxima
        public static Action<float> ChargeChanged;               // 0..1
        public static Action EnergyEmpty;
        public static Action<bool> PulseEmitted;                 // true = cargado
        public static Action<int, int> ShardsChanged;            // recogidos, total
        public static Action<int, int> HealthChanged;
        public static Action<int> DecoysChanged;
        public static Action<ThreatLevel> ThreatChanged;
        public static Action<bool> SneakChanged;
        public static Action<string> HintRequested;              // null = ocultar
        public static Action<string, string> Toast;              // título, texto
        public static Action<Vector2> PlayerHit;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            StateChanged = null; EnergyChanged = null; ChargeChanged = null; EnergyEmpty = null; PulseEmitted = null; ShardsChanged = null; HealthChanged = null;
            DecoysChanged = null; ThreatChanged = null; SneakChanged = null; HintRequested = null; Toast = null; PlayerHit = null;
        }
    }

    public enum GameState { Boot, Menu, Loading, Intro, Playing, Paused, Won, Lost }
    public enum GameMode { Campaign, Endless, Lab, Attract }
    public enum ThreatLevel { Calm, Alert, Chase }
}
