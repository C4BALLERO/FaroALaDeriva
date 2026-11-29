using UnityEngine;

namespace FaroALaDeriva.UI
{
    // Datos de diseño del mapa del timón (F4-03): escala de la carta, colores que se pintan por código (Painter2D) y
    // comportamiento. La maquetación y el resto de colores van en Assets/_Game/UI/NavigationMap.uss; los textos en
    // UiTexts. Asset: Assets/_Game/Data/UI/NavigationMapConfig.asset (lo enlaza HudConfig.navigationMap).
    [CreateAssetMenu(fileName = "NavigationMapConfig", menuName = "Faro a la Deriva/UI/Navigation Map Config")]
    public class NavigationMapConfig : ScriptableObject
    {
        [Header("Escala de la carta")]
        [Tooltip("Medio lado mínimo de la carta (m). La carta se ajusta para que quepan el faro y todas las islas.")]
        [Min(10f)] public float minHalfExtent = 45f;
        [Tooltip("Margen (m) alrededor de la isla o el faro más lejanos.")]
        [Min(0f)] public float padding = 10f;
        [Tooltip("Distancia (m) entre los anillos de distancia alrededor del faro.")]
        [Min(5f)] public float ringSpacing = 20f;
        [Tooltip("Anillos de distancia que se dibujan.")]
        [Range(0, 8)] public int ringCount = 4;
        [Tooltip("Separación (m) de la cuadrícula de fondo.")]
        [Min(5f)] public float gridSpacing = 10f;
        [Tooltip("Islas a más de esta distancia del faro no se ven (0 = todas las de la zona).")]
        [Min(0f)] public float visibleRange = 0f;
        [Tooltip("Diámetro mínimo (px de referencia 1920x1080) de una isla en la carta, para poder hacer clic.")]
        [Min(8f)] public float minIslandPixels = 26f;
        [Tooltip("Radio (m) del faro en la carta (cubierta octogonal de 7 m).")]
        [Min(1f)] public float lighthouseRadius = 7f;

        [Header("Colores pintados (Painter2D)")]
        public Color gridColor = new Color(0.725f, 0.635f, 0.478f, 0.10f);
        public Color ringColor = new Color(0.725f, 0.635f, 0.478f, 0.28f);
        [Tooltip("Tramo ya navegado del viaje.")]
        public Color courseDoneColor = new Color(0.725f, 0.635f, 0.478f, 1f);
        [Tooltip("Tramo que falta del viaje.")]
        public Color courseAheadColor = new Color(0.953f, 0.914f, 0.824f, 0.95f);
        [Tooltip("Línea de la isla elegida antes de zarpar.")]
        public Color previewColor = new Color(0.953f, 0.914f, 0.824f, 0.45f);
        [Tooltip("Haz del faro en la carta: el amarillo de la luz solo para el faro.")]
        public Color lighthouseGlowColor = new Color(1f, 0.827f, 0.302f, 0.22f);
        [Min(1f)] public float courseWidth = 4f;
        [Min(1f)] public float previewWidth = 2f;
        [Min(2f)] public float dashLength = 12f;

        [Header("Comportamiento")]
        [Tooltip("Abrir la carta al tomar el timón.")]
        public bool openOnTakeHelm = true;
        [Tooltip("Cerrar la carta al soltar el timón (si la abrió el timón).")]
        public bool closeOnReleaseHelm = true;
        [Tooltip("Tira de viaje arriba al centro para todos mientras el faro navega.")]
        public bool showVoyageStrip = true;
        [Tooltip("Avisos para todos al zarpar, virar, echar el ancla y llegar.")]
        public bool announceCourseToAll = true;
        [Tooltip("Segundos que se ve en la carta el último resultado del timón.")]
        [Min(0.5f)] public float resultSeconds = 4f;
    }
}
