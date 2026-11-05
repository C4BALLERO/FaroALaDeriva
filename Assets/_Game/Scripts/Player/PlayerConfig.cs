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

        [Header("Aparición")]
        [Tooltip("Distancia al punto de aparición en la que se reparte a cada jugador.")]
        [Min(0f)] public float spawnRingRadius = 1.5f;

        [Tooltip("Altura sobre el punto de aparición a la que se crea al jugador (cae al suelo).")]
        [Min(0f)] public float spawnHeight = 1.5f;

        [Tooltip("Provisional hasta F1-08 (nadar): por debajo de esta altura el jugador vuelve a su punto de aparición.")]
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
    }
}
