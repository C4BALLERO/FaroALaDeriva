using UnityEngine;
using UnityEngine.InputSystem;

namespace FaroALaDeriva.Player
{
    // Modo de prueba solo editor: input automático en círculo para probar la red sin teclado.
    public enum EditorAutoMoveMode
    {
        Off,            // input real (teclado / mando)
        MppmClonesOnly, // solo los clones de Multiplayer Play Mode se mueven solos
        AllInstances    // todas las instancias del editor se mueven solas
    }

    // Qué hace el input automático de prueba.
    public enum EditorAutoMovePattern
    {
        Circle,   // círculo con salto periódico
        Waypoints // recorre editorAutoWaypoints en bucle
    }

    // Punto de la ruta automática de prueba: posición XZ de mundo y espera al llegar.
    [System.Serializable]
    public struct EditorWaypoint
    {
        public Vector2 position;
        [Min(0f)] public float waitSeconds;

        public EditorWaypoint(float x, float z, float wait)
        {
            position = new Vector2(x, z);
            waitSeconds = wait;
        }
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

        [Tooltip("Red de seguridad: por debajo de esta altura el jugador vuelve a su punto del faro " +
                 "(normalmente el agua lo recoge antes, ver Nado).")]
        public float fallResetHeight = -15f;

        [Header("Nado (profundidad = altura del mar - pies, m)")]
        [Tooltip("Velocidad nadando (no se puede correr).")]
        [Min(0f)] public float swimSpeed = 2f;

        [Tooltip("Aceleración horizontal nadando (m/s²).")]
        [Min(0f)] public float swimAcceleration = 8f;

        [Tooltip("Frenado nadando al soltar el movimiento (factor por segundo).")]
        [Min(0f)] public float swimBraking = 3f;

        [Tooltip("Profundidad de los pies a la que empieza a nadar.")]
        [Min(0f)] public float swimEnterDepth = 1f;

        [Tooltip("Profundidad de los pies por debajo de la cual deja de nadar (menor que la de entrada: histéresis).")]
        [Min(0f)] public float swimExitDepth = 0.7f;

        [Tooltip("Profundidad de los pies al flotar: con la cápsula de 1,8 m deja cabeza y hombros fuera del agua.")]
        [Min(0f)] public float swimFloatDepth = 1.3f;

        [Tooltip("Rigidez de la flotación (1/s): velocidad vertical = error de profundidad × rigidez.")]
        [Min(0f)] public float buoyancyStiffness = 4f;

        [Tooltip("Velocidad vertical máxima de la flotación (m/s): ni se hunde ni sale disparado.")]
        [Min(0f)] public float buoyancyMaxSpeed = 2f;

        [Tooltip("Aceleración vertical en el agua (m/s²): frena la caída al entrar y suaviza las olas.")]
        [Min(0f)] public float buoyancyAcceleration = 25f;

        [Header("Estamina")]
        [Tooltip("Estamina máxima (GDD: 100).")]
        [Min(1f)] public float maxStamina = 100f;

        [Tooltip("Estamina que gasta nadar por segundo.")]
        [Min(0f)] public float swimStaminaDrain = 5f;

        [Tooltip("Fracción del gasto al flotar quieto (sin input de movimiento).")]
        [Range(0f, 1f)] public float swimIdleDrainFactor = 0.5f;

        [Tooltip("Estamina que se recupera por segundo fuera del agua.")]
        [Min(0f)] public float staminaRegen = 15f;

        [Tooltip("Segundos sin gastar antes de empezar a recuperar.")]
        [Min(0f)] public float staminaRegenDelay = 1f;

        [Header("Agotado nadando (estamina a 0)")]
        [Tooltip("Velocidad nadando sin estamina.")]
        [Min(0f)] public float exhaustedSwimSpeed = 1f;

        [Tooltip("Velocidad (m/s) a la que se hunde sin estamina.")]
        [Min(0f)] public float exhaustedSinkSpeed = 0.4f;

        [Tooltip("Segundos a 0 de estamina en el agua antes de volver a su punto del faro.")]
        [Min(0f)] public float exhaustedReturnDelay = 4f;

        [Tooltip("Profundidad de los pies a la que, agotado, vuelve a su punto del faro aunque no haya pasado el tiempo.")]
        [Min(0f)] public float exhaustedReturnDepth = 2.6f;

        [Header("Vida")]
        [Tooltip("Vida máxima (GDD: 100).")]
        [Min(1f)] public float maxHealth = 100f;

        [Tooltip("Segundos sin recibir más daño tras un golpe (varios golpes del mismo tick no se suman). 0 = sin invulnerabilidad.")]
        [Min(0f)] public float damageInvulnerability = 0.5f;

        [Tooltip("Regeneración lenta de vida (el GDD no la define: desactivable).")]
        public bool healthRegenEnabled = true;

        [Tooltip("Vida que se recupera por segundo.")]
        [Min(0f)] public float healthRegenPerSecond = 2f;

        [Tooltip("Segundos sin recibir daño antes de empezar a regenerar.")]
        [Min(0f)] public float healthRegenDelay = 5f;

        [Header("Muerte: estado Alma (F2-02)")]
        [Tooltip("Segundos como Alma antes de reaparecer en su punto del faro (GDD: 15).")]
        [Min(0f)] public float soulRespawnDelay = 15f;

        [Tooltip("Velocidad del Alma (m/s): se mueve despacio, sin correr ni saltar; en el agua flota sin gastar estamina.")]
        [Min(0f)] public float soulMoveSpeed = 1.5f;

        [Tooltip("Segundos sin recibir daño tras reaparecer (margen frente a ecos cerca del faro).")]
        [Min(0f)] public float respawnInvulnerability = 2f;

        [Tooltip("Material de plantilla del Alma (transparente). Se instancia en runtime por jugador y toma la " +
                 "textura del modelo. Vacío = se copia el material del modelo y se hace transparente en runtime.")]
        public Material soulMaterialTemplate;

        [Tooltip("Color del Alma (multiplica la textura). La transparencia es el alfa.")]
        public Color soulTint = new Color(0.62f, 0.86f, 1f, 0.35f);

        [Tooltip("Brillo propio del Alma (emisión): se ve de noche.")]
        [ColorUsage(false, true)] public Color soulEmission = new Color(0.18f, 0.38f, 0.5f, 1f);

        [Tooltip("Texto provisional (OnGUI) con la cuenta atrás del jugador local hasta que exista la HUD (@ui).")]
        public bool showRespawnCountdown = true;

        [Tooltip("Formato del texto de cuenta atrás. {0} = segundos que faltan (redondeado hacia arriba).")]
        public string respawnCountdownFormat = "Reapareces en {0} s";

        [Header("Solo editor (pruebas de red)")]
        [Tooltip("Barra de estamina de depuración (OnGUI) del jugador local. No es la HUD.")]
        public bool editorShowStaminaBar = true;

        [Tooltip("Barra de vida de depuración (OnGUI) del jugador local, sobre la de estamina. No es la HUD.")]
        public bool editorShowHealthBar = true;

        [Tooltip("Tecla de depuración que daña al jugador local (pasa por el host). None = desactivada.")]
        public Key editorDebugDamageKey = Key.F9;

        [Tooltip("Daño que hace la tecla de depuración.")]
        [Min(0f)] public float editorDebugDamageAmount = 25f;

        [Tooltip("Input automático (círculo o ruta) para probar el movimiento en red sin teclado.")]
        public EditorAutoMoveMode editorAutoMove = EditorAutoMoveMode.Off;

        [Tooltip("Qué hace el input automático: círculo con saltos o recorrer la ruta de abajo.")]
        public EditorAutoMovePattern editorAutoMovePattern = EditorAutoMovePattern.Circle;

        [Tooltip("Ruta del input automático (XZ de mundo; el faro está en el origen). Por defecto, prueba de nado: " +
                 "rodea la torre, baja por la rampa (cara a 135°), nada, vuelve a cubierta a recuperar y después " +
                 "se queda en el mar hasta agotarse.")]
        public EditorWaypoint[] editorAutoWaypoints =
        {
            new EditorWaypoint(-3.54f, 3.54f, 0f),
            new EditorWaypoint(3.54f, 3.54f, 0f),
            new EditorWaypoint(3.54f, -3.54f, 0f),
            new EditorWaypoint(11.31f, -11.31f, 5f),
            new EditorWaypoint(7.07f, -7.07f, 0f),
            new EditorWaypoint(3.54f, -3.54f, 10f),
            new EditorWaypoint(11.31f, -11.31f, 60f),
        };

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
