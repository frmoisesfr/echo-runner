using UnityEngine;

namespace EchoRunner
{
    /// <summary>Recorre sus puntos de patrulla (o gira en su puesto si es un centinela).</summary>
    public class PatrolState : EnemyState
    {
        float wait, turn; int failures;
        public PatrolState(EnemyBrain b) : base(b) { }
        public override EnemyStateId Id => EnemyStateId.Patrol;

        public override void Enter() { wait = 0f; turn = 1.5f; failures = 0; brain.Motor.Stop(); if (!Guards) GoToWaypoint(); }

        bool Guards => brain.Config.stationary || brain.Waypoints.Count == 0;

        void GoToWaypoint()
        {
            if (failures >= brain.Waypoints.Count) return;
            if (!brain.Motor.MoveTo(brain.Waypoints[brain.WaypointIndex], brain.Config.patrolSpeed * brain.SpeedScale)) { failures++; Next(); } else failures = 0;
        }

        void Next() => brain.WaypointIndex = (brain.WaypointIndex + 1) % brain.Waypoints.Count;

        public override void Tick(float dt)
        {
            if (brain.SensesPlayer()) { brain.React(brain.Player.Position, true); return; }
            if (Guards)
            {
                turn -= dt; if (turn > 0f) return;
                turn = 1.6f; var f = brain.Motor.Facing; brain.Motor.Face(new Vector2(f.y, -f.x));
                return;
            }
            if (brain.Motor.HasPath) return;
            wait += dt;
            if (wait < brain.Config.waitAtWaypoint) return;
            wait = 0f; Next(); GoToWaypoint();
        }
    }
}
