using UnityEngine;

namespace EchoRunner
{
    /// <summary>Aviso legible: se detiene, se gira hacia el ruido y da al jugador un instante para reaccionar.</summary>
    public class AlertState : EnemyState
    {
        public AlertState(EnemyBrain b) : base(b) { }
        public override EnemyStateId Id => EnemyStateId.Alert;

        public override void Enter() { brain.Motor.Stop(); brain.Motor.FaceTowards(brain.PointOfInterest); AudioManager.PlayAt(Sfx.Alert, brain.Position, .8f); }

        public override bool OnNoise(in EchoHit hit) { brain.PointOfInterest = hit.origin; if (hit.FromPlayer && hit.distance < 1.8f) brain.AlertLeadsToChase = true; return true; }

        public override void Tick(float dt)
        {
            if (brain.Machine.TimeInState < brain.Config.alertTime) return;
            if (brain.Config.screams) Scream();
            bool chase = brain.AlertLeadsToChase && brain.SensesPlayer(brain.Config.chaseSenseMultiplier);
            brain.Machine.Go(chase ? EnemyStateId.Chase : EnemyStateId.Investigate);
        }

        void Scream()
        {
            EchoWaveSystem.Instance.Emit(new EchoWave { origin = brain.Position, radius = 5f, speed = 9f, memory = 1.4f, intensity = .8f, width = .2f, color = brain.Config.color, kind = EchoKind.EnemyCall, noiseRadius = brain.Config.screamRadius, source = brain });
            AudioManager.PlayAt(Sfx.Scream, brain.Position);
            VfxManager.Ring(brain.Position, 2.2f, .5f, brain.Config.color);
            FxDirector.Shake(.12f, .25f);
        }
    }
}
