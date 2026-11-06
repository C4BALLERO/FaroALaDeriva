using UnityEngine;

namespace FaroALaDeriva.Player
{
    // Modo de prueba solo editor: input automático en círculo para probar la red sin teclado.
    public enum EditorAutoMoveMode
    {
        Off,            // input real (teclado / mando)
        MppmClonesOnly, // solo los clones de Multiplayer Play Mode se mueven solos
        AllInstances    // todas las instancias del editor se mueven solas
    }

    // Datos de diseño del guardafaros: movimiento, animación, aparición y pruebas.
    [CreateAssetMenu(fileName = "PlayerConfig", menuName = "Faro a la Deriva/Player/Player Config")]
    public class PlayerConfig : ScriptableObject
    {
        [Header("Movimiento (m/s)")]
        [Tooltip("Velocidad al caminar.")]
        [Min(0f)] public float walkSpeed = 4f;

        [Tooltip("Velocidad al correr (mantener Shift / botón de correr).")]
        [Min(0f)] public float runSpeed = 7f;

        [Tooltip("Aceleración horizontal (m/s²). Alta = respuesta rápida.")]
        [Min(0f)] public float acceleration = 40f;

        [Tooltip("Frenado al soltar el movimiento (factor por segundo del NetworkCharacterController).")]
        [Min(0f)] public float braking = 12f;

        [Tooltip("Rapidez con la que el personaje gira hacia donde se mueve.")]
        [Min(0f)] public float rotationSpeed = 15f;

        [Header("Salto y gravedad")]
        [Tooltip("Altura máxima del salto en metros.")]
        [Min(0f)] public float jumpHeight = 1.2f;

        [Tooltip("Gravedad (m/s², negativa).")]
        public float gravity = -20f;

        [Header("Plataformas móviles")]
        [Tooltip("Distancia bajo los pies (m) a la que se busca una plataforma móvil (faro, botes) para heredar su movimiento.")]
        [Min(0f)] public float platformProbeDistance = 0.3f;

        [Tooltip("Solo visual: tiempo (s) con que entra y sale el ajuste de los compañeros a la plataforma " +
                 "al saltar o aterrizar (en los clientes se dibujan en otro instante que el faro).")]
        [Min(0f)] public float platformVisualBlendTime = 0.15f;

        [Header("Animación")]
        [Tooltip("Suavizado del parámetro Speed del Animator (s).")]
        [Min(0f)] public float animatorSpeedDampTime = 0.1f;

        [Tooltip("Prefabs visuales por hueco de jugador (P1 Rojo, P2 Verde, P3 Violeta, P4 Hueso).")]
        public GameObject[] visualVariants = new GameObject[0];

        [Header("Identidad (por hueco de jugador)")]
        [Tooltip("Color de cada hueco (abrigo, style.md 1.7): nombres y, más adelante, flechas y lobby. " +
                 "P1 Rojo, P2 Verde, P3 Violeta, P4 Hueso.")]
        public Color[] slotColors =
        {
            new Color32(0xC0, 0x39, 0x2B, 0xFF),
            new Color32(0x4F, 0xAE, 0x5A, 0xFF),
            new Color32(0x8E, 0x6A, 0xD6, 0xFF),
            new Color32(0xED, 0xE6, 0xD6, 0xFF),
        };

        [Tooltip("Nombre si el jugador no escribe ninguno. {0} = número de hueco (1–4).")]
        public string defaultNameFormat = "Guardafaro {0}";

        [Header("Aparición")]
        [Tooltip("Holgura (m) sobre el punto de aparición de la cubierta: el jugador aparece apoyado, sin caída.")]
        [Min(0f)] public float spawnClearance = 0.02f;

        [Tooltip("Provisional hasta F1-08 (nadar): por debajo de esta altura el jugador vuelve a su punto del faro.")]
        public float fallResetHeight = -15f;

        [Header("Solo editor (pruebas de red)")]
        [Tooltip("Input automático en círculo (con salto periódico) para probar el movimiento en red sin teclado.")]
        public EditorAutoMoveMode editorAutoMove = EditorAutoMoveMode.Off;

        [Tooltip("Vueltas por segundo del círculo automático.")]
        [Min(0.01f)] public float editorAutoMoveTurnsPerSecond = 0.25f;

        [Tooltip("El input automático mantiene pulsado correr.")]
        public bool editorAutoSprint = false;

        [Tooltip("Cada cuántos segundos salta el input automático (0 = nunca).")]
        [Min(0f)] public float editorAutoJumpInterval = 3f;

        [Tooltip("Cada cuántos segundos se escribe en consola la posición de cada jugador (0 = nunca).")]
        [Min(0f)] public float editorLogPositionsInterval = 0f;

        [Tooltip("Cada cuántos ticks se escribe la posición simulada de cada jugador (0 = nunca). " +
                 "Mismos ticks en host y cliente: sirve para detectar errores de predicción.")]
        [Min(0)] public int editorLogEveryTicks = 0;

        // Color del hueco (se reparte en módulo); blanco si no hay colores.
        public Color GetSlotColor(int slot)
        {
            if (slotColors == null || slotColors.Length == 0)
            {
                return Color.white;
            }
            return slotColors[Mathf.Abs(slot) % slotColors.Length];
        }

        // Nombre por defecto del hueco ("Guardafaro 2").
        public string GetDefaultName(int slot)
        {
            var format = string.IsNullOrEmpty(defaultNameFormat) ? "{0}" : defaultNameFormat;
            return PlayerNameRules.Sanitize(format.Replace("{0}", (Mathf.Abs(slot) + 1).ToString()));
        }
    }
}
