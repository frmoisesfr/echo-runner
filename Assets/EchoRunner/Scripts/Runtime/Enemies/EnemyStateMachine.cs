namespace EchoRunner
{
    public enum EnemyStateId { Dormant, Patrol, Alert, Investigate, Chase, Search, Return, Stunned }

    /// <summary>Contrato de un estado. Cada estado vive en su propio archivo (carpeta States).</summary>
    public abstract class EnemyState
    {
        protected readonly EnemyBrain brain;
        protected EnemyState(EnemyBrain brain) { this.brain = brain; }
        public abstract EnemyStateId Id { get; }
        public virtual void Enter() { }
        public virtual void Tick(float dt) { }
        public virtual void Exit() { }
        /// <summary>Ha oído un ruido. Devuelve true si el estado lo gestiona por su cuenta.</summary>
        public virtual bool OnNoise(in EchoHit hit) => false;
    }

    public class EnemyStateMachine
    {
        readonly EnemyState[] states = new EnemyState[8];
        public EnemyState Current { get; private set; }
        public EnemyStateId CurrentId => Current?.Id ?? EnemyStateId.Dormant;
        public float TimeInState { get; private set; }
        public event System.Action<EnemyStateId, EnemyStateId> Changed;

        public void Add(EnemyState s) => states[(int)s.Id] = s;

        public void Go(EnemyStateId id)
        {
            var from = CurrentId; Current?.Exit();
            Current = states[(int)id]; TimeInState = 0f;
            Current.Enter();
            Changed?.Invoke(from, id);
        }

        public void Tick(float dt) { TimeInState += dt; Current?.Tick(dt); }
    }
}
