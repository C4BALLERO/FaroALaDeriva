using UnityEngine;

namespace FaroALaDeriva.Lighthouse
{
    // Datos de diseño del estado del faro (F2-13; GDD §4 "El Faro"): combustible e integridad.
    // Asset: Assets/_Game/Data/Lighthouse/LighthouseConfig.asset (lo crea ArtSource/Gameplay/Lighthouse/LighthouseStateBuilder.cs).
    //
    // Consumo: continuo durante la Noche (solo en el host, por ticks). Se define "por noche": una noche completa gasta
    // fuelPerNight × multiplicadores, repartido entre sus ticks, sea cual sea la duración de la noche
    // (DayNightConfig.nightSeconds) o la velocidad de prueba del ciclo. De día, al amanecer y al atardecer no gasta.
    [CreateAssetMenu(fileName = "LighthouseConfig", menuName = "Faro a la Deriva/Lighthouse/Lighthouse Config")]
    public class LighthouseConfig : ScriptableObject
    {
        [Header("Combustible")]
        [Tooltip("Combustible máximo del depósito de la lámpara.")]
        [Min(1f)] public float fuelMax = 100f;

        [Tooltip("Combustible al empezar una partida nueva.")]
        [Min(0f)] public float fuelInitial = 100f;

        [Tooltip("Combustible que gasta una noche completa (zona 1, noche normal). Se gasta poco a poco durante la Noche. " +
                 "Con 100 inicial y 50 por noche, el depósito lleno aguanta 2 noches sin recargar.")]
        [Min(0f)] public float fuelPerNight = 50f;

        [Tooltip("Combustible que aporta 1 unidad de Aceite de Luz (item id 5) al cargarla en la lámpara (F2-14). " +
                 "Con 5: una noche = 10 unidades, el depósito lleno = 20.")]
        [Min(0.01f)] public float fuelPerOilUnit = 5f;

        [Tooltip("Umbral de \"combustible bajo\" como fracción del máximo (0,25 = 25). Al cruzarlo hacia abajo se avisa una vez.")]
        [Range(0f, 1f)] public float lowFuelFraction = 0.25f;

        [Header("Consumo por zona y jefe (datos)")]
        [Tooltip("Multiplicador del consumo por zona (índice 0 = zona 1). Si falta la zona se usa el último.")]
        public float[] zoneFuelMultiplier = { 1f, 1.2f, 1.4f };

        [Tooltip("Multiplicador extra del consumo en la noche del jefe (última de cada zona).")]
        [Min(0f)] public float bossNightFuelMultiplier = 1.25f;

        [Header("Integridad")]
        [Tooltip("Integridad máxima de la estructura.")]
        [Min(1f)] public float integrityMax = 100f;

        [Tooltip("Integridad al empezar una partida nueva.")]
        [Min(0f)] public float integrityInitial = 100f;

        [Header("Registro y depuración")]
        [Tooltip("El host escribe en consola los cambios de combustible e integridad que no son el consumo de cada tick " +
                 "(recargas, daño, reparación, apagado) y el resumen de cada noche.")]
        public bool logChanges = true;

        [Tooltip("Lectura OnGUI pequeña bajo el reloj de depuración del ciclo (hasta el indicador real de la HUD, F6-01).")]
        public bool showDebugReadout = true;

        public float LowFuelThreshold => fuelMax * lowFuelFraction;

        public float ZoneMultiplier(int zone)
        {
            if (zoneFuelMultiplier == null || zoneFuelMultiplier.Length == 0)
            {
                return 1f;
            }
            var index = Mathf.Clamp(zone - 1, 0, zoneFuelMultiplier.Length - 1);
            return Mathf.Max(0f, zoneFuelMultiplier[index]);
        }

        // Combustible que gasta una noche completa de esa zona (con o sin jefe).
        public float FuelForNight(int zone, bool bossNight) =>
            fuelPerNight * ZoneMultiplier(zone) * (bossNight ? bossNightFuelMultiplier : 1f);

        private void OnValidate()
        {
            fuelInitial = Mathf.Min(fuelInitial, fuelMax);
            integrityInitial = Mathf.Min(integrityInitial, integrityMax);
        }
    }
}
