using UnityEngine;
using UnityEngine.Tilemaps;

namespace EchoRunner
{
    /// <summary>Piezas con las que se montan los niveles. Cambiar un prefab aquí lo cambia en todo el juego.</summary>
    [CreateAssetMenu(menuName = "Echo Runner/Level Pieces", fileName = "LevelPieces")]
    public class LevelPieces : ScriptableObject
    {
        public LevelRoot levelTemplate; public TileBase wall; public TileBase[] floors;
        public EchoShard shard; public ExitPortal exit; public Resonator resonator; public EchoDoor door; public SpikeTrap spikes; public GlassFloor glass; public DecoyPickup decoy; public HintZone hint;
        [Tooltip("De menos a más peligroso")] public EnemyBrain[] enemies;
    }
}
