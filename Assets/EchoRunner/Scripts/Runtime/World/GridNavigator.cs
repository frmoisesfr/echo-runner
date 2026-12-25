using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace EchoRunner
{
    /// <summary>
    /// Navegación sobre la rejilla del nivel. Lee los Tilemaps al cargar: si el equipo repinta el laberinto
    /// en el editor, los enemigos se adaptan solos. Búsqueda en anchura sin asignar memoria en juego.
    /// </summary>
    public class GridNavigator : MonoBehaviour
    {
        [SerializeField] Tilemap floor, walls;

        BoundsInt bounds; bool[] open; int[] blocked; int[] from; int[] queue; int[] stampOf; int stamp; int width, height;
        static readonly int[] Dx = { 0, 1, 0, -1 }, Dy = { 1, 0, -1, 0 };

        public void Build()
        {
            floor.CompressBounds(); bounds = floor.cellBounds; width = bounds.size.x; height = bounds.size.y;
            int n = width * height; open = new bool[n]; blocked = new int[n]; from = new int[n]; queue = new int[n]; stampOf = new int[n]; stamp = 0;
            for (int i = 0; i < n; i++) { var c = new Vector3Int(bounds.xMin + i % width, bounds.yMin + i / width, 0); open[i] = floor.HasTile(c) && !walls.HasTile(c); }
        }

        int Index(Vector2 world) { var c = floor.WorldToCell(world); int x = c.x - bounds.xMin, y = c.y - bounds.yMin; return x < 0 || y < 0 || x >= width || y >= height ? -1 : y * width + x; }
        Vector2 Center(int i) => floor.GetCellCenterWorld(new Vector3Int(bounds.xMin + i % width, bounds.yMin + i / width, 0));
        bool Free(int i) => i >= 0 && open[i] && blocked[i] == 0;

        public bool IsWalkable(Vector2 world) => Free(Index(world));
        /// <summary>Las puertas cerradas bloquean su celda.</summary>
        public void SetBlocked(Vector2 world, bool value) { int i = Index(world); if (i >= 0) blocked[i] = Mathf.Max(0, blocked[i] + (value ? 1 : -1)); }

        int Nearest(Vector2 world)
        {
            int i = Index(world); if (Free(i)) return i;
            int best = -1; float bestD = 9f;
            for (int dy = -2; dy <= 2; dy++) for (int dx = -2; dx <= 2; dx++)
            {
                int k = Index(world + new Vector2(dx, dy)); if (!Free(k)) continue;
                float d = (Center(k) - world).sqrMagnitude; if (d < bestD) { bestD = d; best = k; }
            }
            return best;
        }

        public bool FindPath(Vector2 start, Vector2 goal, List<Vector2> result)
        {
            result.Clear();
            int s = Nearest(start), g = Nearest(goal); if (s < 0 || g < 0) return false;
            stamp++; int head = 0, tail = 0; queue[tail++] = g; stampOf[g] = stamp; from[g] = -1;
            // se busca desde el destino: así la ruta queda ya en orden de avance
            while (head < tail && stampOf[s] != stamp)
            {
                int c = queue[head++]; int cx = c % width, cy = c / width;
                for (int d = 0; d < 4; d++)
                {
                    int nx = cx + Dx[d], ny = cy + Dy[d]; if (nx < 0 || ny < 0 || nx >= width || ny >= height) continue;
                    int k = ny * width + nx; if (stampOf[k] == stamp || !Free(k)) continue;
                    stampOf[k] = stamp; from[k] = c; queue[tail++] = k;
                }
            }
            if (stampOf[s] != stamp) return false;
            for (int c = s; c >= 0; c = from[c]) result.Add(Center(c));
            return true;
        }
    }
}
