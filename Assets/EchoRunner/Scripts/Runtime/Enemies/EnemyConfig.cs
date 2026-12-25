using UnityEngine;

namespace EchoRunner
{
    [CreateAssetMenu(menuName = "Echo Runner/Enemy Config", fileName = "Enemy_")]
    public class EnemyConfig : ScriptableObject
    {
        public string displayName = "Acechador";
        public Color color = new(1f, .23f, .36f);

        [Header("Comportamiento inicial")]
        [Tooltip("Duerme quieto hasta que oye algo")] public bool startsDormant;
        [Tooltip("No abandona su puesto: gira, escucha y grita")] public bool stationary;
        [Tooltip("Al detectar, emite un grito que alerta a los demás")] public bool screams;
        public float screamRadius = 9f;

        [Header("Velocidades")] public float patrolSpeed = 1.25f, investigateSpeed = 2.1f, chaseSpeed = 2.9f;

        [Header("Sentidos (es ciego: oye y siente vibraciones)")]
        [Tooltip("Multiplica el alcance de cada ruido")] public float hearing = 1f;
        [Tooltip("Siente al jugador si corre a esta distancia, sin muro de por medio")] public float senseRunning = 2.6f;
        [Tooltip("Siente al jugador aunque vaya en sigilo")] public float senseTouch = 1.15f;
        [Tooltip("Ampliación de los sentidos durante la persecución")] public float chaseSenseMultiplier = 1.7f;
        public float catchRadius = .52f;

        [Header("Tiempos")]
        [Tooltip("Aviso antes de reaccionar: el margen del jugador para escapar")] public float alertTime = .65f;
        public float loseTime = 1.6f, searchTime = 4.5f, stunTime = 2.6f, waitAtWaypoint = .9f;
        [Tooltip("0 = persigue sin cansarse")] public float maxChaseTime;
    }
}
