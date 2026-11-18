using UnityEngine;
using UnityEngine.InputSystem;

namespace FaroALaDeriva.Storage
{
    // Datos de diseño y de depuración del cofre compartido del faro (F2-09; GDD §4: piso 1 Base).
    [CreateAssetMenu(fileName = "StorageConfig", menuName = "Faro a la Deriva/Storage/Storage Config")]
    public class StorageConfig : ScriptableObject
    {
        [Header("Cofre compartido")]
        [Tooltip("Ranuras del cofre. Máximo SharedChest.MaxSlots (capacidad fija del estado de red). Cada ranura apila " +
                 "hasta la pila máxima del item (ItemData.MaxStack). Cambiarla con partida guardada: las ranuras que " +
                 "sobren dejan de verse.")]
        [Range(1, SharedChest.MaxSlots)] public int chestSlots = 24;

        [Tooltip("Alcance (m) desde el pecho del jugador al punto de interacción del cofre.")]
        [Min(0.5f)] public float interactRange = 2.2f;

        [Tooltip("Margen extra (m) que acepta el host al validar el alcance (latencia, faro balanceándose).")]
        [Min(0f)] public float hostRangeTolerance = 0.75f;

        [Tooltip("La ventana local se cierra sola si el jugador se aleja más que el alcance + este margen (m).")]
        [Min(0f)] public float panelCloseExtraRange = 0.5f;

        [Header("Tapa (visual)")]
        [Tooltip("Ángulo (grados) de la tapa abierta mientras algún jugador tiene el cofre abierto.")]
        [Range(0f, 110f)] public float lidOpenAngle = 70f;

        [Tooltip("Velocidad de apertura y cierre de la tapa (grados por segundo).")]
        [Min(1f)] public float lidSpeed = 240f;

        [Header("Registro (consola)")]
        [Tooltip("El host escribe en consola cada movimiento entre cofre e inventario.")]
        public bool logChanges = true;

        [Tooltip("El host escribe en consola las peticiones rechazadas (lejos, Alma, cofre lleno...).")]
        public bool logRejected = true;

        [Header("Panel de depuración (OnGUI, no es la ventana de @ui, F2-10)")]
        [Tooltip("Al abrir el cofre (E) se ve un panel OnGUI con sus ranuras y las del inventario. Apagado: E abre el " +
                 "cofre (tapa y foco) sin panel; StorageDebug sigue funcionando.")]
        public bool showDebugPanel = true;

        [Tooltip("Tecla que cierra el panel además de E.")]
        public Key debugCloseKey = Key.Escape;

        [Tooltip("Lado de cada ranura del panel (píxeles).")]
        [Min(16f)] public float debugSlotSize = 46f;

        [Tooltip("Segundos que se ve el último resultado en el panel.")]
        [Min(0.2f)] public float resultNoticeSeconds = 3f;
    }
}
