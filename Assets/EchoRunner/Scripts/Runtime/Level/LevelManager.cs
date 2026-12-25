using UnityEngine;
using Object = UnityEngine.Object;

namespace EchoRunner
{
    /// <summary>Carga y descarga niveles y aplica la dificultad a enemigos y jugador.</summary>
    public class LevelManager : SceneSingleton<LevelManager>
    {
        [SerializeField] LevelCatalog catalog; [SerializeField] LevelPieces pieces; [SerializeField] DifficultyProfile difficulty;
        [SerializeField, Tooltip("El nivel cargado cuelga de aquí")] Transform levelParent; [SerializeField, Tooltip("Señuelos y objetos creados durante la partida")] Transform dynamicRoot;

        public LevelCatalog Catalog => catalog; public DifficultyProfile Difficulty => difficulty; public Transform DynamicRoot => dynamicRoot;
        public LevelRoot Current { get; private set; } public DifficultySnapshot Snapshot { get; private set; } public LevelInfo Info { get; private set; }

        public struct LevelInfo { public string title, sector, hint; public Color color; public int parPulses; public float parTime; }

        public void Unload()
        {
            foreach (Transform t in dynamicRoot) Destroy(t.gameObject);
            if (Current) { Current.gameObject.SetActive(false); Destroy(Current.gameObject); Current = null; }
            EchoWaveSystem.Instance.Clear();
        }

        public void LoadDefinition(LevelDefinition def, int failures)
        {
            Unload(); Snapshot = difficulty.ApplyAssist(difficulty.Evaluate(def.progress), failures);
            Current = Instantiate(def.prefab, levelParent);
            Info = new LevelInfo { title = def.title, sector = def.sector, hint = InputReader.Instance.UsingTouch || string.IsNullOrEmpty(def.hintKeyboard) ? def.hint : def.hintKeyboard, color = def.waveColor, parPulses = def.parPulses, parTime = def.parTime };
            Finish();
        }

        /// <summary>Abismo: laberinto nuevo en cada descenso, cada vez más hostil.</summary>
        public void LoadAbyss(int depth, int seed, int failures)
        {
            Unload(); var s = difficulty.Evaluate(Mathf.Min(1.5f, .2f + depth * .085f)); var layout = MazeGenerator.Generate(seed + depth * 31, s); Snapshot = difficulty.ApplyAssist(s, failures);
            Current = LevelAssembler.Build(layout, pieces, (o, p) => Object.Instantiate(o, p), seed); Current.transform.SetParent(levelParent, false); Current.name = $"Abismo_{depth}";
            Info = new LevelInfo { title = "Profundidad " + depth, sector = "El Abismo", color = catalog.abyssColors[(depth - 1) % catalog.abyssColors.Length], parPulses = layout.parPulses, parTime = layout.parTime };
            Finish();
        }

        void Finish()
        {
            Physics2D.SyncTransforms(); Current.Prepare();
            var player = GameManager.Instance.Player;
            foreach (var e in Current.Enemies) e.Initialize(player, Current.Navigator, Snapshot.enemySpeed, Snapshot.enemyHearing);
        }
    }
}
