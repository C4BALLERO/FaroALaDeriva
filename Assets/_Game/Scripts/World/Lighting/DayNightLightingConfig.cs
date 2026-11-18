using FaroALaDeriva.DayNight;
using UnityEngine;

namespace FaroALaDeriva.World.Lighting
{
    // Datos de la luz por fase (F2-12). Asset: Assets/_Game/Data/World/Lighting/DayNightLighting.asset.
    // Un perfil por fase del ciclo + el perfil "Niebla espesa" (solo dato, para los humores de F5-06).
    [CreateAssetMenu(fileName = "DayNightLighting", menuName = "Faro a la Deriva/World/Day Night Lighting")]
    public class DayNightLightingConfig : ScriptableObject
    {
        [Header("Perfiles por fase")]
        public LightingProfile dawn;
        public LightingProfile day;
        public LightingProfile dusk;
        public LightingProfile night;

        [Header("Fuera de partida (sin ciclo)")]
        [Tooltip("Perfil cuando no hay DayNightCycle listo (menú, escena abierta sin sesión). Día.")]
        public LightingProfile fallback;
        [Tooltip("Duraciones de las fases para el recorrido del sol cuando no hay ciclo (vista previa).")]
        public DayNightConfig cycleConfig;

        [Header("Humores de la noche (F5-06, sin lógica todavía)")]
        [Tooltip("Humor \"Niebla espesa\": niebla más clara y más cerca. Solo dato; F5-06 decide cuándo se usa.")]
        public LightingProfile thickFog;

        [Header("Sol y luna")]
        [Tooltip("Grados sobre el horizonte en los que la luz directa pasa de 0 a su intensidad completa. " +
                 "En el cambio sol/luna el astro está en el horizonte: la luz vale 0 y el salto no se ve.")]
        [Range(0.5f, 20f)] public float horizonFadeDegrees = 6f;

        public LightingProfile ForPhase(DayNightPhase phase)
        {
            switch (phase)
            {
                case DayNightPhase.Dawn: return dawn;
                case DayNightPhase.Day: return day;
                case DayNightPhase.Dusk: return dusk;
                default: return night;
            }
        }

        public bool IsComplete => dawn != null && day != null && dusk != null && night != null;
    }
}
