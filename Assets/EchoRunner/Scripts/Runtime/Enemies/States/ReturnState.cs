using UnityEngine;

namespace EchoRunner
{
    /// <summary>Vuelve a su puesto o a su ruta y retoma la rutina.</summary>
    public class ReturnState : EnemyState
    {
        public ReturnState(EnemyBrain b) : base(b) { }
        public override EnemyStateId Id => EnemyStateId.Return;

        public override void Enter()
        {
            bool home = brain.Config.startsDormant || brain.Config.stationary || brain.Waypoints.Count == 0;
            Vector2 target = home ? brain.Home : brain.Waypoints[brain.WaypointIndex];
            if (Vector2.Distance(target, brain.Position) > .1f && !brain.Motor.MoveTo(target, brain.Config.patrolSpeed * 1.2f * brain.SpeedScale)) brain.Motor.MoveTo(brain.Home, brain.Config.patrolSpeed * brain.SpeedScale);
        }

        public override void Tick(float dt)
        {
            if (brain.SensesPlayer()) { brain.React(brain.Player.Position, true); return; }
            if (!brain.Motor.HasPath) brain.Machine.Go(brain.Config.startsDormant ? EnemyStateId.Dormant : EnemyStateId.Patrol);
        }
    }
}
