using FaroALaDeriva.DayNight;
using UnityEngine;

namespace FaroALaDeriva.Lighthouse
{
    // Datos de diseño del haz giratorio del faro (F3-01; GDD §4 "El Faro" y §5: el haz daña a los ecos que toca y
    // dentro de él reciben el doble de daño). Velocidad, alcance, ángulo y daño son la base de las mejoras de F5-01.
    // Asset: Assets/_Game/Data/Lighthouse/LightBeamConfig.asset (lo crea ArtSource/Gameplay/Lighthouse/BeamBuilder.cs).
    //
    // Exposición de un eco quieto: el haz le pasa por encima coneAngle / rotationSpeed segundos por vuelta
    // (24° / 36°/s = 0,67 s). Daño medio = damagePerSecond × coneAngle / 360 (10 × 24 / 360 = 0,67/s).
    [CreateAssetMenu(fileName = "LightBeamConfig", menuName = "Faro a la Deriva/Lighthouse/Light Beam Config")]
    public class LightBeamConfig : ScriptableObject
    {
        [Header("Giro")]
        [Tooltip("Velocidad de giro inicial (°/s). 36 = una vuelta cada 10 s. Positivo = horario visto desde arriba.")]
        public float rotationSpeed = 36f;

        [Tooltip("Rumbo (°, 0 = +Z del mundo) del haz al empezar la partida.")]
        public float startAngle = 0f;

        [Header("Cono (geometría de juego: 2D en el plano XZ desde el eje de la linterna)")]
        [Tooltip("Ancho total del cono en horizontal (°).")]
        [Range(1f, 120f)] public float coneAngle = 24f;

        [Tooltip("Alcance (m) en horizontal desde el eje de la linterna. Las islas están a 15–35 m del faro.")]
        [Min(1f)] public float range = 40f;

        [Tooltip("Distancia mínima (m) en horizontal: más cerca no cuenta como dentro del haz. 0 = desde el eje.")]
        [Min(0f)] public float minRange = 0f;

        [Tooltip("Multiplicador del alcance con el humor 'Niebla espesa' (F5-06: el haz alcanza la mitad). " +
                 "F5-06 lo aplica con LightBeam.HostSetRangeScale(thickFogRangeMultiplier).")]
        [Range(0.1f, 1f)] public float thickFogRangeMultiplier = 0.5f;

        [Header("Daño a los ecos (solo host)")]
        [Tooltip("Daño por segundo a cada eco dentro del cono. Chispa Gris (30 de vida): 3 s seguidos dentro.")]
        [Min(0f)] public float damagePerSecond = 10f;

        [Tooltip("Cada cuánto (s) se aplica el daño. Cada pulso = damagePerSecond × intervalo (redondeado a ticks). " +
                 "Cada pulso cuenta como un golpe (destello del eco, frenazo de EnemyData.hitStaggerDuration).")]
        [Min(0.02f)] public float damageInterval = 0.2f;

        [Tooltip("Además del daño, aturde a los ecos que toca (EnemyBrain.Stun).")]
        public bool stunOnHit = false;

        [Tooltip("Segundos de aturdido si stunOnHit. <= 0 usa EnemyData.stunDuration.")]
        public float stunSeconds = 0.5f;

        [Header("Cuándo está activo (además, solo con el faro encendido: LighthouseState.IsLit)")]
        public bool activeAtDawn = false;
        public bool activeAtDay = false;
        public bool activeAtDusk = false;
        public bool activeAtNight = true;

        [Header("Visual (local, solo Render)")]
        [Tooltip("Núcleo del haz (style.md 1.4: #FFD34D, emisión 5,5–7,5).")]
        [ColorUsage(false, false)] public Color coreColor = new Color(1f, 0.827f, 0.302f);

        [Range(0f, 10f)] public float coreIntensity = 6.5f;

        [Tooltip("Borde del haz (style.md 1.4: #FFB830, emisión 4–5).")]
        [ColorUsage(false, false)] public Color edgeColor = new Color(1f, 0.722f, 0.188f);

        [Range(0f, 10f)] public float edgeIntensity = 4.5f;

        [Tooltip("Opacidad general del cono aditivo (escala el brillo sin cambiar los valores HDR de style.md).")]
        [Range(0f, 1f)] public float beamOpacity = 0.12f;

        [Tooltip("Inclinación del haz hacia abajo (°): con ~6 m de altura pasa sobre las islas a 35–45 m. Solo visual.")]
        [Range(0f, 30f)] public float visualPitch = 5f;

        [Tooltip("Alto total del cono (°) en vertical. Solo visual.")]
        [Range(0.5f, 30f)] public float visualVerticalAngle = 7f;

        [Tooltip("Ancho del núcleo respecto al cono completo (0–1).")]
        [Range(0.1f, 1f)] public float coreWidth = 0.45f;

        [Tooltip("Brillo con el combustible bajo (LighthouseState.IsFuelLow), fracción del normal.")]
        [Range(0f, 1f)] public float lowFuelBrightness = 0.55f;

        [Tooltip("Parpadeo con el combustible bajo (fracción). 0 = sin parpadeo.")]
        [Range(0f, 0.5f)] public float lowFuelFlicker = 0.2f;

        [Tooltip("Segundos de encendido/apagado del visual.")]
        [Min(0.01f)] public float fadeSeconds = 0.6f;

        [Header("Luz de foco (opcional; sin sombras)")]
        [Tooltip("Añade un foco sin sombras que ilumina islas y ecos (no el mar: su shader solo usa la luz principal).")]
        public bool useSpotLight = true;

        [Min(0f)] public float spotIntensity = 6f;

        [Header("Registro (consola)")]
        [Tooltip("El host escribe en consola cuando el haz se activa/apaga y cada eco que mata.")]
        public bool logChanges = true;

        [Tooltip("El host escribe cada pulso de daño (mucho texto: solo para medir).")]
        public bool logHits = false;

        // Fase en la que el haz gira y daña (con el faro encendido).
        public bool IsActiveIn(DayNightPhase phase)
        {
            switch (phase)
            {
                case DayNightPhase.Dawn: return activeAtDawn;
                case DayNightPhase.Day: return activeAtDay;
                case DayNightPhase.Dusk: return activeAtDusk;
                default: return activeAtNight;
            }
        }
    }
}
