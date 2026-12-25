using UnityEngine;

namespace GravityShift
{
    /// <summary>Ajustes de tacto del juego. Se cambian en el inspector sin tocar código.</summary>
    [CreateAssetMenu(menuName = "Gravity Shift/Ajustes de juego")]
    public sealed class GameSettings : ScriptableObject
    {
        [Header("Movimiento")]
        public float walkSpeed = 5.5f;
        public float groundAcceleration = 60f;
        public float airAcceleration = 34f;

        [Header("Gravedad")]
        public float gravity = 32f;
        public float maxFallSpeed = 17f;
        [Tooltip("Multiplicador dentro de una zona de gravedad baja")] public float lowGravity = 0.28f;
        [Tooltip("Multiplicador dentro de una zona de gravedad alta")] public float highGravity = 2.2f;
        [Tooltip("Impulso inicial al cambiar la gravedad")] public float flipImpulse = 3f;
        [Tooltip("Espera mínima entre dos cambios")] public float flipCooldown = 0.12f;

        [Header("Vórtice")]
        public float vortexSeconds = 8f;

        [Header("Sin fin")]
        public int endlessLives = 3;

        [Header("Estrellas para abrir cada mundo")]
        public int[] worldStars = { 0, 5, 12, 20, 28, 38 };

        [Header("Robots")]
        public RobotSkin[] skins;
    }

    [System.Serializable]
    public struct RobotSkin
    {
        public string name;
        public Color color;
        public Color light;
        public int stars;
    }
}
