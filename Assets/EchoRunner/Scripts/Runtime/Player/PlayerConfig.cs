using UnityEngine;

namespace EchoRunner
{
    [CreateAssetMenu(menuName = "Echo Runner/Player Config", fileName = "PlayerConfig")]
    public class PlayerConfig : ScriptableObject
    {
        public float runSpeed = 3.3f, sneakSpeed = 1.7f, acceleration = 26f;
        [Range(0.2f, 0.9f), Tooltip("Por debajo de esta inclinación del joystick se camina en sigilo")] public float sneakThreshold = .62f;
        public int maxHealth = 3;
        public float invulnerability = 2.2f;
        [Header("Señuelo")] public float decoyRange = 5f, decoyNoise = 7f; public int decoyPings = 3; public float decoyInterval = .85f;
    }
}
