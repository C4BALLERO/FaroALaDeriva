using UnityEngine;

namespace FaroALaDeriva.Interaction
{
    // Datos de diseño de la interacción genérica (F2-08): cómo elige PlayerInteractor el objeto a usar con E.
    // El alcance de cada objeto va en el propio interactuable (p. ej. CraftingStation.interactRange).
    [CreateAssetMenu(fileName = "InteractionConfig", menuName = "Faro a la Deriva/Interaction/Interaction Config")]
    public class InteractionConfig : ScriptableObject
    {
        [Header("Elección del objetivo")]
        [Tooltip("Altura sobre los pies desde la que se mide el alcance al punto de interacción (m).")]
        [Min(0f)] public float reachHeight = 1f;

        [Tooltip("Ángulo máximo (grados) entre el frente del jugador (cuerpo o cámara) y el objeto para usarlo.")]
        [Range(10f, 180f)] public float facingAngle = 75f;

        [Tooltip("Más cerca que esto (m, en el plano) cualquier dirección vale.")]
        [Min(0f)] public float facingFreeDistance = 0.6f;

        [Header("Input")]
        [Tooltip("Ticks mínimos que viaja el bit Interact en el input tras una pulsación: si se pierde el input de un " +
                 "tick, el host sigue viendo el flanco de subida.")]
        [Range(1, 10)] public int minPulseTicks = 3;

        [Header("Registro (consola)")]
        [Tooltip("Escribe en consola cada interacción (host y dueño).")]
        public bool logInteractions = true;

        [Header("Aviso de depuración (OnGUI, no es la HUD)")]
        [Tooltip("Muestra \"[E] Mesa de trabajo\" al jugador local cuando tiene un objeto al alcance. La HUD real es de @ui (F2-10).")]
        public bool showDebugPrompt = true;

        [Tooltip("Texto de la tecla en el aviso.")]
        public string promptKeyLabel = "E";

        [Tooltip("Tamaño de letra del aviso.")]
        [Min(8)] public int promptFontSize = 20;

        [Tooltip("Altura del aviso (fracción de la pantalla desde arriba).")]
        [Range(0f, 1f)] public float promptScreenY = 0.7f;
    }
}
