using UnityEngine;
using UnityEngine.InputSystem;

namespace FaroALaDeriva.Inventory
{
    // Datos de diseño y de pruebas del inventario del guardafaros (F2-04).
    // El tamaño (6 + 16 ranuras) es constante de PlayerInventory: el estado de red necesita una capacidad fija.
    // La pila máxima de cada item sale de ItemData.MaxStack (ItemDatabase.GetMaxStack).
    [CreateAssetMenu(fileName = "InventoryConfig", menuName = "Faro a la Deriva/Inventory/Inventory Config")]
    public class InventoryConfig : ScriptableObject
    {
        [Header("Barra rápida")]
        [Tooltip("Rueda hacia abajo = ranura siguiente. Activa para invertirlo.")]
        public bool invertScroll = false;

        [Header("Registro (consola)")]
        [Tooltip("El host escribe en consola cada cambio del inventario (añadir, quitar, mover, partir).")]
        public bool logChanges = true;

        [Tooltip("El host escribe en consola las peticiones de jugador rechazadas (ranura inválida, Alma, etc.).")]
        public bool logRejected = true;

        [Header("Vista de depuración (OnGUI, no es la HUD)")]
        [Tooltip("Muestra las 22 ranuras del jugador local en la esquina superior derecha. La HUD real es de @ui (F2-10).")]
        public bool showDebugView = true;

        [Tooltip("Tecla que muestra u oculta la vista de depuración. None = sin tecla.")]
        public Key debugToggleKey = Key.F7;

        [Tooltip("Lado de cada ranura de la vista de depuración (píxeles).")]
        [Min(16f)] public float debugSlotSize = 52f;

        [Tooltip("Color del borde de la ranura seleccionada de la barra rápida.")]
        public Color debugSelectedColor = new Color(1f, 0.85f, 0.3f, 1f);
    }
}
