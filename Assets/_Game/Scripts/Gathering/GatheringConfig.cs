using UnityEngine;

namespace FaroALaDeriva.Gathering
{
    // Datos de diseño y de depuración de la recolección en red (F2-06).
    // Lo que da cada nodo (item, golpes, herramienta, regeneración, alcance) está en ResourceNodeData.
    [CreateAssetMenu(fileName = "GatheringConfig", menuName = "Faro a la Deriva/Gathering/Gathering Config")]
    public class GatheringConfig : ScriptableObject
    {
        [Header("Golpe")]
        [Tooltip("Segundos mínimos entre dos golpes del mismo jugador (también si el golpe no da nada).")]
        [Min(0.05f)] public float hitCooldown = 0.5f;

        [Tooltip("Altura sobre los pies desde la que se mide el alcance al punto de golpe del nodo (m).")]
        [Min(0f)] public float reachHeight = 1f;

        [Tooltip("Ángulo máximo (grados) entre el frente del jugador (cuerpo o cámara) y el nodo para golpearlo.")]
        [Range(10f, 180f)] public float facingAngle = 80f;

        [Tooltip("Nadando solo se golpean restos flotantes. Actívalo para dejar golpear también árboles y rocas desde el agua.")]
        public bool landNodesWhileSwimming = false;

        [Header("Registro (consola)")]
        [Tooltip("El host escribe en consola cada golpe válido (nodo, jugador, cantidad, golpes restantes).")]
        public bool logHits = true;

        [Tooltip("El host escribe en consola los golpes rechazados (sin herramienta, inventario lleno, Alma...).")]
        public bool logRejected = true;

        [Tooltip("El host escribe en consola los agotados y las regeneraciones.")]
        public bool logStateChanges = true;

        [Header("Aviso de depuración (OnGUI, no es la HUD)")]
        [Tooltip("Muestra al jugador local un aviso breve (\"+1 Madera\", \"Necesitas pico\"). La HUD real es de @ui (F2-10).")]
        public bool showDebugNotice = true;

        [Tooltip("Segundos que dura el aviso en pantalla.")]
        [Min(0.2f)] public float noticeSeconds = 1.6f;

        [Tooltip("Tamaño de letra del aviso.")]
        [Min(8)] public int noticeFontSize = 22;

        [Header("Efecto de golpe en el nodo (local)")]
        [Tooltip("Sacude el nodo en todas las instancias cuando recibe un golpe válido.")]
        public bool hitShake = true;

        [Tooltip("Duración de la sacudida (s).")]
        [Min(0.05f)] public float shakeDuration = 0.3f;

        [Tooltip("Aumento máximo de escala en la sacudida (0,08 = +8 %).")]
        [Range(0f, 0.5f)] public float shakeScale = 0.08f;

        [Tooltip("Inclinación máxima en la sacudida (grados).")]
        [Range(0f, 30f)] public float shakeAngle = 5f;

        [Tooltip("Oscilaciones por segundo de la sacudida.")]
        [Min(1f)] public float shakeFrequency = 18f;
    }
}
