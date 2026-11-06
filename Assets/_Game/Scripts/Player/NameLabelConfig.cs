using UnityEngine;

namespace FaroALaDeriva.Player
{
    // Datos de diseño de la etiqueta de nombre sobre la cabeza (versión mínima; la HUD de compañeros es de @ui).
    [CreateAssetMenu(fileName = "NameLabelConfig", menuName = "Faro a la Deriva/Player/Name Label Config")]
    public class NameLabelConfig : ScriptableObject
    {
        [Header("Posición")]
        [Tooltip("Altura de la etiqueta sobre los pies (m). La cápsula mide 1,8 m y el guardafaros ~1,85 m con sombrero.")]
        [Min(0f)] public float heightAboveFeet = 2.25f;

        [Header("Texto")]
        [Tooltip("Tamaño de la fuente en píxeles (nitidez del texto; el tamaño en pantalla lo decide la escala).")]
        [Range(8, 128)] public int fontSize = 48;

        [Tooltip("Color del contorno (oscuro para que el color del jugador se lea sobre cielo, mar o madera).")]
        public Color outlineColor = new Color(0.08f, 0.067f, 0.06f, 0.9f);

        [Tooltip("Grosor del contorno en píxeles de la fuente.")]
        [Min(0f)] public float outlineDistance = 3f;

        [Tooltip("Dibuja la etiqueta por encima de la geometría (se ve aunque el compañero esté tras la torre).")]
        public bool drawOnTop = true;

        [Header("Tamaño en pantalla")]
        [Tooltip("Escala de la etiqueta por metro de distancia a la cámara: mantiene el tamaño en pantalla constante.")]
        [Min(0f)] public float scalePerMeter = 0.0007f;

        [Tooltip("Por debajo de esta distancia (m) la etiqueta no se encoge más.")]
        [Min(0f)] public float minScaleDistance = 2f;

        [Tooltip("Por encima de esta distancia (m) la etiqueta deja de crecer y se ve más pequeña con la lejanía.")]
        [Min(0f)] public float maxScaleDistance = 40f;

        [Header("Jugador propio")]
        [Tooltip("Oculta la etiqueta del jugador propio: la cámara va detrás y taparía la vista; su nombre irá en la HUD.")]
        public bool hideOwnLabel = true;
    }
}
