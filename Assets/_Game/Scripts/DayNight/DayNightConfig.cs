using UnityEngine;

namespace FaroALaDeriva.DayNight
{
    // Datos del ciclo día/noche (F2-11). Asset: Assets/_Game/Data/Cycle/DayNightConfig.asset.
    // Los segundos son "segundos de ciclo": a velocidad x1 son segundos reales.
    [CreateAssetMenu(fileName = "DayNightConfig", menuName = "Faro a la Deriva/Cycle/Day Night Config")]
    public class DayNightConfig : ScriptableObject
    {
        public const int PhaseCount = 4;

        [Header("Duración de cada fase (s)")]
        [Tooltip("Amanecer: recompensas de la noche, construir pisos, mejorar.")]
        [Min(1f)] public float dawnSeconds = 60f;
        [Tooltip("Día: salir a las islas, recolectar, explorar.")]
        [Min(1f)] public float daySeconds = 480f;
        [Tooltip("Atardecer: volver al faro, cargar aceite, trampas, reparar.")]
        [Min(1f)] public float duskSeconds = 60f;
        [Tooltip("Noche: defender la luz.")]
        [Min(1f)] public float nightSeconds = 300f;

        [Header("Partida nueva")]
        [Tooltip("Fase con la que empieza una partida nueva (día 1). Amanecer: cada ciclo empieza y se repite desde el amanecer.")]
        public DayNightPhase startPhase = DayNightPhase.Dawn;

        [Header("Campaña (datos, sin lógica de zonas)")]
        [Tooltip("Noches por zona; la última noche de cada zona es la del jefe.")]
        [Min(1)] public int nightsPerZone = 5;
        [Tooltip("Zonas de la campaña (la zona se queda en la última al pasarse).")]
        [Min(1)] public int zoneCount = 3;

        [Header("Avisos")]
        [Tooltip("Segundos de ciclo antes de la noche en que se lanza OnNightApproaching.")]
        [Min(0f)] public float nightWarningSeconds = 30f;

        [Header("Pruebas")]
        [Tooltip("Multiplicador de velocidad del ciclo al empezar la partida (1 = normal). Solo para pruebas.")]
        [Min(0.01f)] public float speedMultiplier = 1f;
        [Tooltip("Reloj de depuración OnGUI arriba al centro (hasta que exista el indicador real de la HUD, F6-01).")]
        public bool showDebugClock = true;

        public float PhaseSeconds(DayNightPhase phase)
        {
            switch (phase)
            {
                case DayNightPhase.Dawn: return dawnSeconds;
                case DayNightPhase.Day: return daySeconds;
                case DayNightPhase.Dusk: return duskSeconds;
                default: return nightSeconds;
            }
        }

        public float CycleSeconds => dawnSeconds + daySeconds + duskSeconds + nightSeconds;

        // Segundos de ciclo desde el inicio del ciclo (amanecer) hasta el inicio de la fase.
        public float SecondsBefore(DayNightPhase phase)
        {
            var total = 0f;
            for (var p = DayNightPhase.Dawn; p < phase; p++)
            {
                total += PhaseSeconds(p);
            }
            return total;
        }

        public static DayNightPhase Next(DayNightPhase phase) => (DayNightPhase)(((int)phase + 1) % PhaseCount);
    }
}
