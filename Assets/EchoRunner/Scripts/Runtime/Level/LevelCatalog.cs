using UnityEngine;

namespace EchoRunner
{
    [CreateAssetMenu(menuName = "Echo Runner/Level Catalog", fileName = "LevelCatalog")]
    public class LevelCatalog : ScriptableObject
    {
        public LevelDefinition[] levels; public LevelDefinition lab;
        [Tooltip("Colores de onda del Abismo, uno por profundidad")] public Color[] abyssColors = { new(.30f, .92f, 1f) };
        public int Count => levels.Length;
    }
}
