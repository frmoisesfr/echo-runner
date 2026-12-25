using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace EchoRunner
{
    /// <summary>Raíz de cada prefab de nivel. Localiza sus piezas al cargar, así que se pueden añadir o quitar a mano.</summary>
    public class LevelRoot : MonoBehaviour
    {
        [SerializeField] Tilemap floor, walls;
        [SerializeField] GridNavigator navigator;
        [SerializeField] Transform playerSpawn;

        public Transform PlayerSpawn => playerSpawn;
        public GridNavigator Navigator => navigator;
        public ExitPortal Exit { get; private set; }
        public EchoShard[] Shards { get; private set; }
        public EnemyBrain[] Enemies { get; private set; }
        public Bounds WorldBounds { get; private set; }
        public Tilemap Floor => floor;
        public Tilemap Walls => walls;

        public void Prepare()
        {
            navigator.Build();
            Exit = GetComponentInChildren<ExitPortal>(true); Shards = GetComponentsInChildren<EchoShard>(true); Enemies = GetComponentsInChildren<EnemyBrain>(true);
            walls.CompressBounds(); var b = walls.localBounds; WorldBounds = new Bounds(walls.transform.TransformPoint(b.center), b.size);
            foreach (var d in GetComponentsInChildren<EchoDoor>(true)) d.Prepare(navigator);
            foreach (var r in GetComponentsInChildren<Resonator>(true)) r.Prepare();
        }

        public void Wire(Tilemap f, Tilemap w, GridNavigator n, Transform spawn) { floor = f; walls = w; navigator = n; playerSpawn = spawn; }
    }
}
