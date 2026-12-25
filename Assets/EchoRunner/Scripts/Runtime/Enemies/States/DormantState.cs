namespace EchoRunner
{
    /// <summary>Dormido: solo despierta con un ruido o si el jugador lo roza.</summary>
    public class DormantState : EnemyState
    {
        public DormantState(EnemyBrain b) : base(b) { }
        public override EnemyStateId Id => EnemyStateId.Dormant;
        public override void Enter() => brain.Motor.Stop();
        public override void Tick(float dt) { if (brain.SensesPlayer(.6f)) brain.React(brain.Player.Position, true); }
    }
}
