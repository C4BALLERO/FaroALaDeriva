using System.Collections.Generic;
using UnityEngine;

namespace FaroALaDeriva.Lighthouse
{
    // Datos de diseño de la navegación del faro (F4-02): velocidad, anclaje junto a las islas, timón y textos.
    // El estado (rumbo, viaje, timonel) es [Networked] en LighthouseNavigation.
    [CreateAssetMenu(fileName = "LighthouseNavigationConfig", menuName = "Faro a la Deriva/Lighthouse/Navigation Config")]
    public class LighthouseNavigationConfig : ScriptableObject
    {
        [Header("Velocidad")]
        [Tooltip("Velocidad de crucero (m/s). 1,5 m/s: 40 m en unos 33 s y 60 m en unos 46 s (con la aceleración).")]
        [Min(0.05f)] public float cruiseSpeed = 1.5f;
        [Tooltip("Aceleración y frenado (m/s²). 0,25: 6 s y 4,5 m hasta el crucero.")]
        [Min(0.01f)] public float acceleration = 0.25f;
        [Tooltip("Segundos entre fijar el rumbo y empezar a moverse (levar el ancla). Debe superar la latencia: así los " +
                 "clientes reciben el viaje antes de que empiece y no hay correcciones.")]
        [Min(0f)] public float startDelaySeconds = 2f;
        [Tooltip("Segundos entre pedir el ancla y empezar a frenar (mismo motivo que startDelaySeconds).")]
        [Min(0f)] public float haltDelaySeconds = 0.5f;

        [Header("Anclaje junto a las islas")]
        [Tooltip("Distancia (m) del centro del faro al pie de la playa sumergida de una isla (orilla más lejana + playa " +
                 "sumergida del generador) que el faro no invade al navegar ni al anclar. 9 = cubierta (7 m) + 2 m de " +
                 "balanceo: el casco (1,8 m de calado) queda sobre agua de más de 2,6 m. La punta de la rampa (11,6 m, " +
                 "lado SE) puede rozar la arena bajo el agua. El generador usa 14 (lighthouseClearRadius) solo para " +
                 "colocar las islas alrededor del faro al empezar; con 14 se solapan las zonas libres de islas vecinas y salen más destinos Blocked.")]
        [Min(1f)] public float hullClearRadius = 9f;
        [Tooltip("Margen (m) que se suma a la distancia de seguridad al anclar junto a la isla de destino.")]
        [Min(0f)] public float anchorMargin = 1f;
        [Tooltip("Paso (grados) al probar otros lados de la isla si el camino directo está bloqueado.")]
        [Range(1f, 90f)] public float approachAngleStep = 15f;
        [Tooltip("Giro máximo (grados) respecto al lado directo al buscar un lado libre.")]
        [Range(0f, 180f)] public float approachMaxAngle = 120f;
        [Tooltip("Tolerancia (m) al comprobar que el camino no se acerca a otras islas.")]
        [Min(0f)] public float pathTolerance = 0.5f;
        [Tooltip("Si el faro ya está a menos de esto (m) del punto de anclaje, ya está allí.")]
        [Min(0.1f)] public float alreadyThereDistance = 1.5f;

        [Header("Noche")]
        [Tooltip("Se puede navegar en el Amanecer.")]
        public bool sailAtDawn = true;
        [Tooltip("Se puede navegar de Día.")]
        public bool sailAtDay = true;
        [Tooltip("Al empezar una fase sin navegación (Atardecer, Noche) el faro echa el ancla donde esté.")]
        public bool haltWhenNotAllowed = true;

        [Header("Nombres de las islas procedurales (por índice; islas fijas usan su nombre)")]
        public List<string> proceduralNames = new List<string>
        {
            "Islote de la Garza", "Cayo Sereno", "Isla de los Cocos", "Peñón Gris", "Cayo de la Tortuga",
            "Islote Ventoso", "Isla del Junco", "Cayo Brillante"
        };
        [Tooltip("Si faltan nombres: {0} = número de la isla.")]
        public string proceduralNameFormat = "Islote {0}";

        [Header("Timón")]
        [Tooltip("Alcance (m) desde el pecho del jugador a la rueda.")]
        [Min(0.5f)] public float helmRange = 2.2f;
        [Tooltip("Margen (m) que acepta el host al validar el alcance.")]
        [Min(0f)] public float helmRangeTolerance = 0.75f;
        [Tooltip("Inclinación del stick o tecla (0..1) que cuenta como pulsación al llevar el timón.")]
        [Range(0.1f, 1f)] public float stickThreshold = 0.6f;
        [Tooltip("Grados que gira la rueda (visual) por cada isla al cambiar la selección.")]
        public float wheelDegreesPerStep = 45f;
        [Tooltip("Velocidad (grados/s) con la que la rueda llega a su giro (visual).")]
        [Min(1f)] public float wheelTurnSpeed = 240f;
        [Tooltip("Giro lento de la rueda (grados/s) mientras el faro navega (visual).")]
        public float wheelSailingSpin = 20f;

        [Header("Textos (aviso [E])")]
        [Tooltip("Tomar el timón. {0} = estado del rumbo.")]
        public string promptTake = "Tomar el timón · {0}";
        [Tooltip("Con el timón. {0} = isla elegida, {1} = distancia (m), {2} = ETA (s), {3} = estado del rumbo.")]
        public string promptHolding = "Soltar timón · Elegida: {0} ({1:0} m, ~{2:0} s) · A/D cambiar · W zarpar · S ancla · {3}";
        [Tooltip("Otro jugador lleva el timón. {0} = estado del rumbo.")]
        public string promptBusy = "Timón ocupado · {0}";
        public string statusIdle = "Anclado";
        [Tooltip("{0} = destino, {1} = ETA (s).")]
        public string statusSailing = "Rumbo a {0} (~{1:0} s)";
        [Tooltip("{0} = destino.")]
        public string statusArrived = "Anclado junto a {0}";
        public string statusHalted = "Ancla echada";
        public string statusNight = "De noche no se navega";

        [Header("Marcador del destino (visual)")]
        [Tooltip("Altura (m) de la columna de luz sobre la isla elegida.")]
        [Min(1f)] public float markerHeight = 40f;
        [Tooltip("Grosor (m) de la columna.")]
        [Min(0.05f)] public float markerWidth = 0.6f;
        [Tooltip("Escala (0..1) del marcador mientras el timonel elige y aún no se ha fijado el rumbo.")]
        [Range(0.1f, 1f)] public float markerPreviewScale = 0.5f;

        [Header("Registro (consola)")]
        public bool logCourse = true;

        public bool CanSailIn(DayNight.DayNightPhase phase)
        {
            switch (phase)
            {
                case DayNight.DayNightPhase.Dawn: return sailAtDawn;
                case DayNight.DayNightPhase.Day: return sailAtDay;
                default: return false;
            }
        }

        public string ProceduralName(int proceduralOrder, int islandIndex)
        {
            if (proceduralNames != null && proceduralOrder >= 0 && proceduralOrder < proceduralNames.Count
                && !string.IsNullOrEmpty(proceduralNames[proceduralOrder]))
            {
                return proceduralNames[proceduralOrder];
            }
            try
            {
                return string.Format(proceduralNameFormat, islandIndex + 1);
            }
            catch (System.FormatException)
            {
                return proceduralNameFormat;
            }
        }
    }
}
