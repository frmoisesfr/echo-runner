namespace EchoRunner
{
    /// <summary>Acude al lugar del ruido. Un centinela solo vigila en esa dirección.</summary>
    public class InvestigateState : EnemyState
    {
        public InvestigateState(EnemyBrain b) : base(b) { }
        public override EnemyStateId Id => EnemyStateId.Investigate;

        public override void Enter()
        {
            if (brain.Config.stationary) return;
            if (!brain.Motor.MoveTo(brain.PointOfInterest, brain.Config.investigateSpeed * brain.SpeedScale)) brain.Machine.Go(EnemyStateId.Search);
        }

        public override bool OnNoise(in EchoHit hit)
        {
            // un ruido nuevo cambia el destino sin repetir el aviso
            brain.PointOfInterest = hit.origin; brain.Motor.FaceTowards(hit.origin);
            if (!brain.Config.stationary) brain.Motor.MoveTo(hit.origin, brain.Config.investigateSpeed * brain.SpeedScale);
            return true;
        }

        public override void Tick(float dt)
        {
            if (brain.SensesPlayer()) { brain.Machine.Go(EnemyStateId.Chase); return; }
            if (brain.Config.stationary) { if (brain.Machine.TimeInState > 2.5f) brain.Machine.Go(EnemyStateId.Return); return; }
            if (!brain.Motor.HasPath) brain.Machine.Go(EnemyStateId.Search);
        }
    }
}
