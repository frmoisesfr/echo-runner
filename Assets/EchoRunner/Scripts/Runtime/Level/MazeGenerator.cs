using System.Collections.Generic;
using UnityEngine;

namespace EchoRunner
{
    /// <summary>Plano de un laberinto, sin objetos de Unity: se puede probar y validar por separado.</summary>
    public class MazeLayout
    {
        public struct Door { public Vector2Int cell; public bool vertical; public Vector2Int resonator; }
        public struct Enemy { public int type; public List<Vector2Int> route; }

        public int width, height; public bool[,] floor; public Vector2Int start, exit;
        public readonly List<Vector2Int> shards = new(), spikes = new(), glass = new(), decoys = new(); public readonly List<Door> doors = new(); public readonly List<Enemy> enemies = new();
        public int parPulses; public float parTime;

        public bool IsFloor(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < width && c.y < height && floor[c.x, c.y];

        /// <summary>Distancias en pasos desde un punto; -1 = inalcanzable. Las celdas de "closed" cuentan como muro.</summary>
        public int[,] Distances(Vector2Int from, ICollection<Vector2Int> closed = null)
        {
            var d = new int[width, height]; for (int x = 0; x < width; x++) for (int y = 0; y < height; y++) d[x, y] = -1;
            var q = new Queue<Vector2Int>(); q.Enqueue(from); d[from.x, from.y] = 0;
            while (q.Count > 0) { var c = q.Dequeue(); foreach (var o in MazeGenerator.Dirs) { var n = c + o; if (!IsFloor(n) || d[n.x, n.y] >= 0 || closed != null && closed.Contains(n)) continue; d[n.x, n.y] = d[c.x, c.y] + 1; q.Enqueue(n); } }
            return d;
        }

        /// <summary>Celdas donde un enemigo duerme, vigila o se detiene al patrullar.</summary>
        public List<Vector2Int> GuardedCells() { var l = new List<Vector2Int>(); foreach (var e in enemies) l.AddRange(e.route); return l; }

        /// <summary>Simula la partida: abre puertas alcanzando sus resonadores y comprueba que todo es accesible. "avoid" = celdas que no se pueden pisar.</summary>
        public bool IsSolvable(IEnumerable<Vector2Int> avoid = null)
        {
            var closed = avoid != null ? new HashSet<Vector2Int>(avoid) : new HashSet<Vector2Int>(); int fixedCells = closed.Count; foreach (var d in doors) closed.Add(d.cell);
            while (true)
            {
                var dist = Distances(start, closed); bool opened = false;
                foreach (var d in doors) if (closed.Contains(d.cell) && dist[d.resonator.x, d.resonator.y] >= 0) { closed.Remove(d.cell); opened = true; }
                if (opened) continue;
                if (closed.Count > fixedCells || dist[exit.x, exit.y] < 0) return false;
                foreach (var s in shards) if (dist[s.x, s.y] < 0) return false;
                return true;
            }
        }
    }

    /// <summary>
    /// Laberinto por retroceso recursivo + "trenzado" (elimina callejones para que siempre haya escapatoria) + salas.
    /// Las puertas se colocan en cuellos de botella y su resonador siempre queda en el lado accesible.
    /// </summary>
    public static class MazeGenerator
    {
        public static readonly Vector2Int[] Dirs = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };

        public static MazeLayout Generate(int seed, DifficultySnapshot d)
        {
            MazeLayout best = null; int bestScore = -1;
            for (int attempt = 0; attempt < 60; attempt++)
            {
                var m = Build(new System.Random(seed * 7919 + attempt * 104729), d);
                if (!m.IsSolvable()) continue;
                int score = Mathf.Min(m.doors.Count, d.doors) + m.enemies.Count; if (score >= d.doors + d.enemies) return m;
                if (score > bestScore) { best = m; bestScore = score; }
            }
            return best;
        }

        static MazeLayout Build(System.Random rng, DifficultySnapshot d)
        {
            var m = new MazeLayout { width = d.width, height = d.height, floor = new bool[d.width, d.height] };
            Carve(m, rng); Braid(m, rng, .62f); Rooms(m, rng, d.width * d.height / 130);

            m.start = new Vector2Int(1 + 2 * rng.Next((m.width - 1) / 2), 1);
            var dist = m.Distances(m.start); int far = -1;
            for (int x = 1; x < m.width; x += 2) for (int y = 1; y < m.height; y += 2) if (dist[x, y] > far) { far = dist[x, y]; m.exit = new Vector2Int(x, y); }

            var used = new HashSet<Vector2Int> { m.start, m.exit }; foreach (var o in Dirs) used.Add(m.start + o);
            Doors(m, rng, d.doors, used);
            Shards(m, rng, d.shards, used);
            Enemies(m, rng, d, used, dist);
            Scatter(m, rng, d.decoys, used, dist, 3, m.decoys, false);
            Scatter(m, rng, d.spikes, used, dist, 5, m.spikes, true);
            Scatter(m, rng, d.glass, used, dist, 4, m.glass, true);
            Par(m);
            return m;
        }

        static void Carve(MazeLayout m, System.Random rng)
        {
            var stack = new Stack<Vector2Int>(); var c = new Vector2Int(1, 1); m.floor[1, 1] = true; stack.Push(c); var options = new List<Vector2Int>(4);
            while (stack.Count > 0)
            {
                c = stack.Peek(); options.Clear();
                foreach (var o in Dirs) { var n = c + o * 2; if (n.x > 0 && n.y > 0 && n.x < m.width - 1 && n.y < m.height - 1 && !m.floor[n.x, n.y]) options.Add(o); }
                if (options.Count == 0) { stack.Pop(); continue; }
                var p = options[rng.Next(options.Count)]; var a = c + p; var b = c + p * 2; m.floor[a.x, a.y] = m.floor[b.x, b.y] = true; stack.Push(b);
            }
        }

        static int Openings(MazeLayout m, Vector2Int c) { int n = 0; foreach (var o in Dirs) if (m.IsFloor(c + o)) n++; return n; }

        static void Braid(MazeLayout m, System.Random rng, float chance)
        {
            var walls = new List<Vector2Int>(4);
            for (int x = 1; x < m.width; x += 2) for (int y = 1; y < m.height; y += 2)
            {
                var c = new Vector2Int(x, y); if (Openings(m, c) != 1 || rng.NextDouble() > chance) continue;
                walls.Clear(); foreach (var o in Dirs) { var w = c + o; if (w.x > 0 && w.y > 0 && w.x < m.width - 1 && w.y < m.height - 1 && !m.floor[w.x, w.y]) walls.Add(w); }
                if (walls.Count > 0) { var w = walls[rng.Next(walls.Count)]; m.floor[w.x, w.y] = true; }
            }
        }

        static void Rooms(MazeLayout m, System.Random rng, int count)
        {
            for (int i = 0; i < count; i++)
            {
                int cx = 2 + 2 * rng.Next(Mathf.Max(1, (m.width - 3) / 2)), cy = 2 + 2 * rng.Next(Mathf.Max(1, (m.height - 3) / 2));
                for (int x = cx - 1; x <= cx + 1; x++) for (int y = cy - 1; y <= cy + 1; y++) if (x > 0 && y > 0 && x < m.width - 1 && y < m.height - 1) m.floor[x, y] = true;
            }
        }

        static List<Vector2Int> Path(MazeLayout m, int[,] distFromGoal, Vector2Int from)
        {
            var p = new List<Vector2Int> { from }; var c = from;
            while (distFromGoal[c.x, c.y] > 0) foreach (var o in Dirs) { var n = c + o; if (m.IsFloor(n) && distFromGoal[n.x, n.y] == distFromGoal[c.x, c.y] - 1) { c = n; p.Add(c); break; } }
            return p;
        }

        static void Doors(MazeLayout m, System.Random rng, int count, HashSet<Vector2Int> used)
        {
            if (count <= 0) return;
            var path = Path(m, m.Distances(m.exit), m.start); var chokes = new List<int>();
            for (int i = 4; i < path.Count - 1; i++)
            {
                var c = path[i]; bool h = !m.IsFloor(c + Vector2Int.up) && !m.IsFloor(c + Vector2Int.down), v = !m.IsFloor(c + Vector2Int.left) && !m.IsFloor(c + Vector2Int.right);
                if (h == v || c.x % 2 == 1 && c.y % 2 == 1) continue;       // solo en pasillos rectos entre dos celdas
                if (m.Distances(m.start, new[] { c })[m.exit.x, m.exit.y] < 0) chokes.Add(i);
            }
            if (chokes.Count == 0) return;
            var chosen = new List<int>();
            for (int k = 0; k < count; k++)
            {
                float want = path.Count * (k + 1f) / (count + 1f); int best = -1;
                foreach (int i in chokes) { bool near = false; foreach (int j in chosen) near |= Mathf.Abs(i - j) < 5; if (!near && (best < 0 || Mathf.Abs(i - want) < Mathf.Abs(best - want))) best = i; }
                if (best >= 0) chosen.Add(best);
            }
            chosen.Sort(); var closed = new HashSet<Vector2Int>(); foreach (int i in chosen) closed.Add(path[i]);
            foreach (int i in chosen)
            {
                var cell = path[i]; var reach = m.Distances(m.start, closed); var fromDoor = m.Distances(cell);
                var options = new List<Vector2Int>();
                for (int x = 1; x < m.width; x += 2) for (int y = 1; y < m.height; y += 2) { var c = new Vector2Int(x, y); if (reach[x, y] >= 3 && fromDoor[x, y] >= 3 && !used.Contains(c)) options.Add(c); }
                if (options.Count == 0) continue;
                options.Sort((a, b) => Openings(m, a) != Openings(m, b) ? Openings(m, a).CompareTo(Openings(m, b)) : fromDoor[b.x, b.y].CompareTo(fromDoor[a.x, a.y]));
                var r = options[rng.Next(Mathf.Min(3, options.Count))];
                m.doors.Add(new MazeLayout.Door { cell = cell, vertical = !m.IsFloor(cell + Vector2Int.up), resonator = r });
                used.Add(cell); used.Add(r); closed.Remove(cell);
            }
        }

        static void Shards(MazeLayout m, System.Random rng, int count, HashSet<Vector2Int> used)
        {
            // cada fragmento se coloca lejos de los ya puestos: obliga a explorar
            var anchors = new List<Vector2Int> { m.start, m.exit };
            for (int k = 0; k < count; k++)
            {
                Vector2Int best = default; float bestScore = float.MinValue;
                for (int x = 1; x < m.width; x += 2) for (int y = 1; y < m.height; y += 2)
                {
                    var c = new Vector2Int(x, y); if (!m.IsFloor(c) || used.Contains(c)) continue;
                    float s = float.MaxValue; foreach (var a in anchors) s = Mathf.Min(s, Mathf.Abs(a.x - x) + Mathf.Abs(a.y - y));
                    s += (float)rng.NextDouble() * 2f + (Openings(m, c) == 1 ? 3f : 0f); if (s > bestScore) { bestScore = s; best = c; }
                }
                if (bestScore == float.MinValue) return;
                m.shards.Add(best); anchors.Add(best); used.Add(best);
            }
        }

        static void Enemies(MazeLayout m, System.Random rng, DifficultySnapshot d, HashSet<Vector2Int> used, int[,] fromStart)
        {
            if (d.enemies <= 0) return;
            var closed = new HashSet<Vector2Int>(); foreach (var k in m.doors) closed.Add(k.cell);
            int max = 0; foreach (int v in fromStart) max = Mathf.Max(max, v);
            var homes = new List<Vector2Int>(); int safe = Mathf.Clamp(max / 4, 6, 12);
            for (int e = 0; e < d.enemies; e++)
            {
                var options = new List<(float score, Vector2Int cell)>();
                for (int x = 1; x < m.width; x += 2) for (int y = 1; y < m.height; y += 2)
                {
                    var c = new Vector2Int(x, y); if (fromStart[x, y] < safe || used.Contains(c)) continue;
                    float s = 12f; foreach (var h in homes) s = Mathf.Min(s, Mathf.Abs(h.x - x) + Mathf.Abs(h.y - y)); s += (float)rng.NextDouble() * 5f; options.Add((s, c));
                }
                if (options.Count == 0) return;
                options.Sort((a, b) => b.score.CompareTo(a.score)); var home = options[0].cell;
                // reparto: acechador, luego cazador y centinela a medida que hay más
                int type = e switch { 0 => 0, 1 => 0, 2 => 1, 3 => 2, 4 => 0, 5 => 2, _ => e % 3 };
                // ningún enemigo puede tapar el único camino: siempre se le puede rodear
                var guarded = m.GuardedCells(); bool Avoidable(Vector2Int c) { guarded.Add(c); bool ok = m.IsSolvable(guarded); if (!ok) guarded.RemoveAt(guarded.Count - 1); return ok; }
                int pick = options.FindIndex(o => Avoidable(o.cell)); if (pick < 0) continue; home = options[pick].cell;
                homes.Add(home); used.Add(home);
                var route = new List<Vector2Int> { home };
                if (type == 0)
                {
                    var from = m.Distances(home, closed); var near = new List<Vector2Int>();
                    for (int x = 1; x < m.width; x += 2) for (int y = 1; y < m.height; y += 2) if (from[x, y] >= 4 && from[x, y] <= 10 && fromStart[x, y] >= 5) near.Add(new Vector2Int(x, y));
                    while (route.Count < 3 && near.Count > 0) { int i = rng.Next(near.Count); if (Avoidable(near[i])) route.Add(near[i]); near.RemoveAt(i); }
                }
                m.enemies.Add(new MazeLayout.Enemy { type = type, route = route });
            }
        }

        static void Scatter(MazeLayout m, System.Random rng, int count, HashSet<Vector2Int> used, int[,] fromStart, int minDist, List<Vector2Int> into, bool corridors)
        {
            var options = new List<Vector2Int>();
            for (int x = 1; x < m.width - 1; x++) for (int y = 1; y < m.height - 1; y++)
            {
                var c = new Vector2Int(x, y); bool node = x % 2 == 1 && y % 2 == 1; if (!m.IsFloor(c) || node == corridors || used.Contains(c) || fromStart[x, y] < minDist) continue;
                bool clash = false; foreach (var o in Dirs) clash |= corridors && (m.doors.Exists(k => k.cell == c + o) || into.Contains(c + o) || m.exit == c + o); if (!clash) options.Add(c);
            }
            for (int k = 0; k < count && options.Count > 0; k++)
            {
                int i = rng.Next(options.Count); var c = options[i]; into.Add(c); used.Add(c);
                options.RemoveAll(o => Mathf.Abs(o.x - c.x) + Mathf.Abs(o.y - c.y) < 4);
            }
        }

        /// <summary>Objetivos a partir de la longitud real del recorrido (visita voraz de resonadores, fragmentos y salida).</summary>
        static void Par(MazeLayout m)
        {
            var goals = new List<Vector2Int>(m.shards); foreach (var d in m.doors) goals.Add(d.resonator);
            var pos = m.start; int total = 0;
            while (goals.Count > 0) { var dist = m.Distances(pos); goals.Sort((a, b) => dist[a.x, a.y].CompareTo(dist[b.x, b.y])); total += dist[goals[0].x, goals[0].y]; pos = goals[0]; goals.RemoveAt(0); }
            total += m.Distances(pos)[m.exit.x, m.exit.y];
            m.parPulses = Mathf.Max(3, Mathf.CeilToInt(total / 8f) + m.doors.Count); m.parTime = Mathf.Ceil((total / 2f + 12f + m.enemies.Count * 4f) / 5f) * 5f;
        }
    }
}
