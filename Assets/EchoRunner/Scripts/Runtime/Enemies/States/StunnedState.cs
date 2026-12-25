namespace EchoRunner
{
    /// <summary>Aturdido por el eco de emergencia del jugador. Después se retira a su ruta: da una segunda oportunidad.</summary>
    public class StunnedState : EnemyState
    {
        public StunnedState(EnemyBrain b) : base(b) { }
        public override EnemyStateId Id => EnemyStateId.Stunned;
        public override void Enter() => brain.Motor.Stop();
        public override bool OnNoise(in EchoHit hit) => true;
        public override void Tick(float dt) { if (brain.Machine.TimeInState > brain.Config.stunTime) brain.Machine.Go(EnemyStateId.Return); }
    }
}
