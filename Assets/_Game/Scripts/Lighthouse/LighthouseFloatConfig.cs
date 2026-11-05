using UnityEngine;

namespace FaroALaDeriva.Lighthouse
{
    // Datos de diseño de la flotación del faro: cuánto sigue al oleaje (subida/bajada y balanceo).
    [CreateAssetMenu(fileName = "LighthouseFloatConfig", menuName = "Faro a la Deriva/Lighthouse/Float Config")]
    public class LighthouseFloatConfig : ScriptableObject
    {
        [Header("Muestreo del mar")]
        [Tooltip("Distancia al centro (m) de los 4 puntos donde se mide el mar (proa, popa, babor, estribor). " +
                 "Un casco ancho promedia y suaviza las olas cortas.")]
        [Min(0.1f)] public float sampleRadius = 5f;

        [Header("Subida y bajada")]
        [Tooltip("Altura del pivote del faro sobre el nivel medio del mar en reposo (m).")]
        public float restHeight = 0f;

        [Tooltip("Fracción de la altura media del mar que sigue el faro (1 = sube y baja igual que el agua).")]
        [Range(0f, 1.5f)] public float heaveResponse = 0.8f;

        [Header("Balanceo (cabeceo y alabeo)")]
        [Tooltip("Fracción de la pendiente del mar que se convierte en inclinación del faro.")]
        [Range(0f, 2f)] public float tiltResponse = 0.6f;

        [Tooltip("Inclinación máxima en cada eje (grados).")]
        [Range(0f, 10f)] public float maxTiltDegrees = 3f;

        [Header("Solo editor (pruebas de red)")]
        [Tooltip("Cada cuántos ticks se escribe en consola la pose del faro (0 = nunca). " +
                 "Se escribe en los mismos ticks en host y cliente para compararlos.")]
        [Min(0)] public int editorLogEveryTicks = 0;
    }
}
