namespace EchoRunner
{
    /// <summary>Persigue mientras sienta al jugador; al perderlo va al último punto conocido.</summary>
    public class ChaseState : EnemyState
    {
        float lost, repath;
        public ChaseState(EnemyBrain b) : base(b) { }
        public override EnemyStateId Id => EnemyStateId.Chase;

        public override void Enter() { lost = 0f; repath = 0f; AudioManager.PlayAt(Sfx.Growl, brain.Position); GameManager.Instance.RegisterDetection(); }

        public override bool OnNoise(in EchoHit hit)
        {
            if (hit.FromPlayer) { brain.PointOfInterest = hit.origin; lost = 0f; repath = 0f; }
            return true;
        }

        public override void Tick(float dt)
        {
            var cfg = brain.Config;
            if (brain.SensesPlayer(cfg.chaseSenseMultiplier)) { lost = 0f; brain.PointOfInterest = brain.Player.Position; } else lost += dt;

            bool tired = cfg.maxChaseTime > 0f && brain.Machine.TimeInState > cfg.maxChaseTime;
            if (lost > cfg.loseTime || tired) { brain.Machine.Go(EnemyStateId.Search); return; }

            brain.Motor.FaceTowards(brain.PointOfInterest);
            if (cfg.stationary) return;
            repath -= dt;
            if (repath <= 0f) { repath = .15f; brain.Motor.MoveTo(brain.PointOfInterest, cfg.chaseSpeed * brain.SpeedScale); }
        }
    }
}
