using UnityEngine;

namespace EchoRunner
{
    [CreateAssetMenu(menuName = "Echo Runner/Level Definition", fileName = "LVL_")]
    public class LevelDefinition : ScriptableObject
    {
        public string title = "Nivel"; public string sector = "Sector 1";
        [TextArea, Tooltip("Pista inicial en móvil")] public string hint; [TextArea, Tooltip("Pista inicial con teclado o mando (vacío = la misma)")] public string hintKeyboard;
        [ColorUsage(false)] public Color waveColor = new(.30f, .92f, 1f);
        [Tooltip("Prefab editable del nivel")] public LevelRoot prefab;
        [Range(0, 1), Tooltip("Posición en las curvas del DifficultyProfile")] public float progress;
        [Header("Objetivos de estrellas")] public int parPulses = 5; public float parTime = 60f;
        [Header("Receta (para regenerar el prefab)")] public int seed = 1;
    }
}
