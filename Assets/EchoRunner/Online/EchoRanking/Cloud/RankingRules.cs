using System;

namespace EchoRanking.Cloud
{
    /// <summary>
    /// Reglas de puntuación y límites físicos de cada nivel. Se ejecutan en el servidor.
    /// Si cambia un laberinto, su par o la velocidad del jugador, hay que actualizar esta tabla y volver a desplegar:
    /// la prueba "ElServidorConoceLosNivelesActuales" avisa cuando no coincide.
    /// </summary>
    public static class RankingRules
    {
        public const int MemoryPoints = 4000, StealthPoints = 3500, TimePoints = 2500;

        /// <summary>Pulsos par, tiempo par y tiempo mínimo posible corriendo sin parar.</summary>
        public static readonly int[] ParPulses = { 4, 4, 4, 8, 9, 17, 12, 26, 18, 18, 25, 21 };
        public static readonly double[] ParTime = { 30, 30, 35, 45, 50, 85, 70, 130, 95, 95, 125, 110 };
        public static readonly double[] MinTime = { 8.7, 7.1, 5.5, 9.8, 11.4, 18.5, 21.2, 29.4, 23.4, 26.7, 30, 28.9 };
        public static int Levels => ParPulses.Length;

        /// <summary>Memoria (menos pulsos), sigilo (menos detecciones) y tiempo. Máximo teórico: 10.000.</summary>
        public static int Points(int pulses, int parPulses, int detections, double time, double parTime)
        {
            double memory = MemoryPoints * Clamp(1.0 - pulses / (2.0 * parPulses));
            double stealth = StealthPoints / (1.0 + detections);
            double speed = TimePoints * Clamp(1.0 - time / (2.0 * parTime));
            return (int)Math.Round(memory + stealth + speed, MidpointRounding.AwayFromZero);
        }

        static double Clamp(double v) => v < 0 ? 0 : v > 1 ? 1 : v;

        /// <summary>Semanas desde el lunes 28-12-2026 a las 00:00 UTC, igual que el reinicio de las tablas.</summary>
        public static int Week(DateTime utc) => (int)Math.Floor((utc - new DateTime(2026, 12, 28, 0, 0, 0, DateTimeKind.Utc)).TotalDays / 7.0);

        public static string LevelBoard(int level) => $"nivel_{level + 1:00}";
        public const string GlobalBoard = "global";
        /// <summary>Récords históricos: las mismas tablas, sin reinicio.</summary>
        public static string RecordBoard(int level) => $"record_{level + 1:00}";
        public const string GlobalRecordBoard = "record_global";

        /// <summary>Devuelve null si la partida es posible, o el motivo del rechazo.</summary>
        public static string Check(int level, int pulses, int detections, double time, double serverSeconds)
        {
            if (level < 0 || level >= Levels) return "nivel";
            if (pulses < 0 || pulses > 2000 || detections < 0 || detections > 1000) return "valores";
            if (double.IsNaN(time) || time < MinTime[level]) return "tiempo-imposible";
            if (time > serverSeconds + 3.0) return "reloj";   // dice haber jugado más de lo que ha pasado de verdad
            return null;
        }
    }
}
