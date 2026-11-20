using UnityEngine;
using UnityEngine.InputSystem;

namespace FaroALaDeriva.Crafting
{
    // Datos de diseño y de depuración del crafteo (F2-08). Las recetas van en RecipeData / RecipeDatabase.
    [CreateAssetMenu(fileName = "CraftingConfig", menuName = "Faro a la Deriva/Crafting/Crafting Config")]
    public class CraftingConfig : ScriptableObject
    {
        [Header("Mesas")]
        [Tooltip("Alcance (m) desde el pecho del jugador al punto de interacción de una mesa.")]
        [Min(0.5f)] public float stationInteractRange = 2.5f;

        [Tooltip("Margen extra (m) que acepta el host al validar el alcance: el jugador vio la mesa al alcance en su " +
                 "pantalla un poco antes de que el host reciba la petición (latencia, faro balanceándose).")]
        [Min(0f)] public float hostRangeTolerance = 0.75f;

        [Tooltip("El panel local se cierra solo si el jugador se aleja más que el alcance + este margen (m).")]
        [Min(0f)] public float panelCloseExtraRange = 0.5f;

        [Header("Desbloqueo")]
        [Tooltip("Solo de reserva: el piso desbloqueado sale del faro (LighthouseFloors.Floors, F3-12). Este valor se " +
                 "usa únicamente si no hay faro en la escena. Las recetas con requiredFloor mayor salen bloqueadas.")]
        [Min(1)] public int unlockedFloor = 1;

        [Tooltip("Zona mínima desbloqueada. La zona real es la mayor entre esta y la del ciclo (DayNightCycle.Zone) " +
                 "hasta el paso de zona (F4). Las recetas con unlockZone mayor salen bloqueadas (Locked).")]
        [Min(1)] public int unlockedZone = 1;

        [Header("Registro (consola)")]
        [Tooltip("El host escribe en consola cada crafteo hecho.")]
        public bool logCrafts = true;

        [Tooltip("El host escribe en consola las peticiones rechazadas (faltan ingredientes, lejos de la mesa...).")]
        public bool logRejected = true;

        [Header("Panel de depuración (OnGUI, no es la ventana de crafteo de @ui, F2-10)")]
        [Tooltip("Al usar una mesa (E) se abre un panel OnGUI con sus recetas. Apagado: E no muestra nada " +
                 "(CraftingDebug sigue funcionando).")]
        public bool showDebugPanel = true;

        [Tooltip("Tecla que cierra el panel además de E.")]
        public Key debugCloseKey = Key.Escape;

        [Tooltip("Ancho del panel (píxeles).")]
        [Min(200f)] public float debugPanelWidth = 380f;

        [Tooltip("Segundos que se ve el último resultado en el panel.")]
        [Min(0.2f)] public float resultNoticeSeconds = 3f;
    }
}
