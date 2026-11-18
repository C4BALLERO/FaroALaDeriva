using UnityEngine;

namespace FaroALaDeriva.World.Lighting
{
    // Qué astro es la luz direccional en una fase. Al pasar de uno a otro, la luz baja hasta el horizonte
    // (intensidad 0) y el otro sale desde ahí: así el cambio no se ve (ver DayNightLighting).
    public enum CelestialBody : byte
    {
        Sun = 0,
        Moon = 1
    }

    // Perfil de luz, cielo, niebla, agua y post-procesado de una fase del ciclo (F2-12).
    // Assets en Assets/_Game/Data/World/Lighting/ (LP_*.asset), valores de docs/design/style.md §1.
    // Colores en sRGB, como los HEX de la guía. Lo mezcla DayNightLighting según el ciclo; no tiene lógica.
    [CreateAssetMenu(fileName = "LP_Fase", menuName = "Faro a la Deriva/World/Lighting Profile")]
    public class LightingProfile : ScriptableObject
    {
        [Header("Mezcla")]
        [Tooltip("Progreso de la fase (0-1) desde el que empieza a mezclarse con el perfil de la fase siguiente. " +
                 "0 = toda la fase va hacia la siguiente; 0,8 = se mantiene hasta el 80 % y luego mezcla.")]
        [Range(0f, 0.99f)] public float blendToNextFrom;

        [Header("Sol / luna (luz direccional)")]
        public CelestialBody body = CelestialBody.Sun;
        public Color lightColor = Color.white;
        [Min(0f)] public float lightIntensity = 1f;
        [Range(0f, 1f)] public float shadowStrength = 0.8f;
        [Tooltip("Altura del astro (grados sobre el horizonte) a mitad de la fase.")]
        [Range(0f, 89f)] public float elevation = 45f;
        [Tooltip("Rumbo hacia el que apunta la luz (grados, Y de la rotación) a mitad de la fase.")]
        [Range(0f, 360f)] public float azimuth = 215f;

        [Header("Luz ambiente (gradiente: cielo, ecuador, suelo)")]
        public Color ambientSky = Color.gray;
        public Color ambientEquator = Color.gray;
        public Color ambientGround = Color.gray;
        [Tooltip("Multiplicador de los tres colores de ambiente.")]
        [Min(0f)] public float ambientIntensity = 1f;

        [Header("Niebla (lineal de URP)")]
        public Color fogColor = Color.gray;
        [Min(0f)] public float fogStart = 40f;
        [Min(0.1f)] public float fogEnd = 250f;

        [Header("Cielo (Skybox Gradient)")]
        public Color skyZenith = Color.blue;
        [Tooltip("Color del material. Puede ir compensado para que tras el tonemapping se vea el HEX de la guía.")]
        public Color skyHorizon = Color.white;
        [Tooltip("Disco y halo del astro en el cielo.")]
        public Color skyDiscColor = Color.white;
        [Range(0.0005f, 0.05f)] public float skyDiscSize = 0.006f;
        [Range(0f, 1f)] public float skyDiscGlow = 0.35f;

        [Header("Agua (Water Stylized)")]
        public Color waterShallow = Color.cyan;
        public Color waterDeep = Color.blue;
        public Color waterFoam = Color.white;
        [Range(0f, 1f)] public float waterSpecular = 0.25f;

        [Header("Post-procesado (Color Adjustments del Global Volume)")]
        [Tooltip("Exposición posterior (EV). Igual en todas las fases: mantiene la jerarquía de brillo (style.md §1.9).")]
        public float postExposure = 0.4f;
        public Color colorFilter = Color.white;
        [Range(-100f, 100f)] public float saturation;
    }
}
