using UnityEngine;

namespace EchoRunner
{
    /// <summary>Ha perdido la pista: tantea celdas cercanas antes de rendirse.</summary>
    public class SearchState : EnemyState
    {
        float pause; Vector2 center;
        public SearchState(EnemyBrain b) : base(b) { }
        public override EnemyStateId Id => EnemyStateId.Search;

        public override void Enter() { brain.Motor.Stop(); center = brain.Position; pause = .6f; }

        public override void Tick(float dt)
        {
            if (brain.SensesPlayer()) { brain.Machine.Go(EnemyStateId.Chase); return; }
            if (brain.Machine.TimeInState > brain.Config.searchTime) { brain.Machine.Go(EnemyStateId.Return); return; }
            if (brain.Motor.HasPath) return;
            pause -= dt; if (pause > 0f) return;
            pause = Random.Range(.35f, .8f);
            if (brain.Config.stationary) brain.Motor.Face(Random.insideUnitCircle.normalized);
            else brain.Motor.MoveTo(center + Random.insideUnitCircle * 2.6f, brain.Config.patrolSpeed * 1.25f * brain.SpeedScale);
        }
    }
}
