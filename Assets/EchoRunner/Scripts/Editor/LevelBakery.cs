using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EchoRunner.EditorTools
{
    /// <summary>Crea los prefabs de nivel a partir de su receta. Después se pueden retocar a mano con la Tile Palette.</summary>
    public static class LevelBakery
    {
        const string Data = "Assets/EchoRunner/Data/", Levels = "Assets/EchoRunner/Prefabs/Levels/";
        public static LevelCatalog Catalog => AssetDatabase.LoadAssetAtPath<LevelCatalog>(Data + "LevelCatalog.asset");
        static LevelPieces Pieces => AssetDatabase.LoadAssetAtPath<LevelPieces>(Data + "LevelPieces.asset");
        static DifficultyProfile Difficulty => AssetDatabase.LoadAssetAtPath<DifficultyProfile>(Data + "DifficultyProfile.asset");

        public static DifficultySnapshot LabSnapshot => new() { width = 15, height = 17, enemies = 2, shards = 2, doors = 1, spikes = 1, glass = 2, decoys = 1, memorySeconds = 4, introMemory = 2, enemySpeed = 1, enemyHearing = 1, energyRegen = 1 };

        public static LevelRoot Bake(LevelDefinition def, string file)
        {
            bool lab = def == Catalog.lab; var layout = MazeGenerator.Generate(def.seed, lab ? LabSnapshot : Difficulty.Evaluate(def.progress));
            var level = LevelAssembler.Build(layout, Pieces, (o, parent) => PrefabUtility.InstantiatePrefab(o, parent), def.seed);
            PrefabUtility.UnpackPrefabInstance(level.gameObject, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);   // la raíz es propia; las piezas siguen enlazadas a su prefab
            level.name = file; var saved = PrefabUtility.SaveAsPrefabAsset(level.gameObject, Levels + file + ".prefab"); Object.DestroyImmediate(level.gameObject);
            def.prefab = saved.GetComponent<LevelRoot>(); def.parPulses = layout.parPulses; def.parTime = layout.parTime; EditorUtility.SetDirty(def); return def.prefab;
        }

        public static void BakeAll()
        {
            var c = Catalog; for (int i = 0; i < c.levels.Length; i++) Bake(c.levels[i], $"Level_{i + 1:00}"); Bake(c.lab, "Level_Lab"); AssetDatabase.SaveAssets();
        }

        [MenuItem("Echo Runner/Niveles/Regenerar todos (sobrescribe los prefabs)", priority = 20)]
        static void BakeMenu() { if (EditorUtility.DisplayDialog("Regenerar niveles", "Se sobrescribirán los 12 niveles y el laboratorio, incluidos los retoques hechos a mano.", "Regenerar", "Cancelar")) BakeAll(); }

        /// <summary>Lee un prefab ya montado (también si se ha editado a mano) y comprueba que se puede completar.</summary>
        public static string Validate(LevelRoot level)
        {
            // los Tilemaps de un prefab guardado solo se pueden leer con el prefab abierto
            string path = AssetDatabase.GetAssetPath(level); if (string.IsNullOrEmpty(path)) return ValidateInstance(level);
            var root = PrefabUtility.LoadPrefabContents(path); try { return ValidateInstance(root.GetComponent<LevelRoot>()); } finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static string ValidateInstance(LevelRoot level)
        {
            level.Floor.CompressBounds(); var b = level.Floor.cellBounds; var m = new MazeLayout { width = b.size.x, height = b.size.y, floor = new bool[b.size.x, b.size.y] };
            for (int x = 0; x < m.width; x++) for (int y = 0; y < m.height; y++) { var c = new Vector3Int(b.xMin + x, b.yMin + y, 0); m.floor[x, y] = level.Floor.HasTile(c) && !level.Walls.HasTile(c); }
            Vector2Int Cell(Component t) { var c = level.Floor.WorldToCell(t.transform.position); return new Vector2Int(c.x - b.xMin, c.y - b.yMin); }
            var exits = level.GetComponentsInChildren<ExitPortal>(true); if (exits.Length != 1) return $"debe haber una salida (hay {exits.Length})";
            m.start = Cell(level.PlayerSpawn); m.exit = Cell(exits[0]); if (!m.IsFloor(m.start)) return "la aparición del jugador no está sobre suelo"; if (!m.IsFloor(m.exit)) return "la salida no está sobre suelo";
            foreach (var s in level.GetComponentsInChildren<EchoShard>(true)) { m.shards.Add(Cell(s)); if (!m.IsFloor(m.shards[^1])) return $"{s.name} no está sobre suelo"; }
            var opened = new HashSet<EchoDoor>(); foreach (var r in level.GetComponentsInChildren<Resonator>(true)) foreach (var d in r.doors ?? System.Array.Empty<EchoDoor>()) { if (!d) return $"{r.name} tiene una puerta vacía"; opened.Add(d); m.doors.Add(new MazeLayout.Door { cell = Cell(d), resonator = Cell(r) }); }
            foreach (var d in level.GetComponentsInChildren<EchoDoor>(true)) if (!opened.Contains(d)) return $"{d.name} no tiene resonador";
            foreach (var e in level.GetComponentsInChildren<EnemyBrain>(true)) if (!m.IsFloor(Cell(e))) return $"{e.name} no está sobre suelo";
            if (!m.IsSolvable()) return "no se puede completar: hay un fragmento, resonador o salida inaccesible";
            var still = level.GetComponentsInChildren<EnemyBrain>(true).Where(e => e.Config.stationary || e.Config.startsDormant).Select(Cell).ToList();
            return m.IsSolvable(still) ? null : "un enemigo quieto tapa el único camino";
        }

        [MenuItem("Echo Runner/Niveles/Validar todos", priority = 21)]
        static void ValidateMenu()
        {
            int bad = 0; foreach (var d in Catalog.levels.Append(Catalog.lab)) { string e = d.prefab ? Validate(d.prefab) : "sin prefab"; if (e == null) continue; bad++; Debug.LogError($"{d.name}: {e}", d.prefab); }
            if (bad == 0) Debug.Log("Todos los niveles se pueden completar.");
        }

        [MenuItem("Echo Runner/Abrir escena del juego", priority = 0)] static void OpenScene() { if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene("Assets/EchoRunner/Scenes/EchoRunner.unity"); }
        [MenuItem("Echo Runner/Borrar progreso guardado", priority = 40)] static void ClearSave() { PlayerPrefs.DeleteKey("EchoRunner.Save"); Debug.Log("Progreso borrado."); }
    }

    [CustomEditor(typeof(LevelDefinition))]
    public class LevelDefinitionEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector(); var def = (LevelDefinition)target; EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Abrir prefab") && def.prefab) AssetDatabase.OpenAsset(def.prefab.gameObject);
                if (GUILayout.Button("Validar") && def.prefab) { string e = LevelBakery.Validate(def.prefab); if (e == null) Debug.Log($"{def.name}: correcto"); else Debug.LogError($"{def.name}: {e}"); }
                if (GUILayout.Button("Regenerar") && def.prefab && EditorUtility.DisplayDialog("Regenerar nivel", "Se perderán los retoques hechos a mano en este prefab.", "Regenerar", "Cancelar")) { LevelBakery.Bake(def, def.prefab.name); AssetDatabase.SaveAssets(); }
            }
        }
    }
}
