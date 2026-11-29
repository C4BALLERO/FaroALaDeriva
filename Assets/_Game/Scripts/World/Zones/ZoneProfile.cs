using FaroALaDeriva.Enemies.Bosses;
using FaroALaDeriva.Enemies.Waves;
using FaroALaDeriva.World.Islands;
using FaroALaDeriva.World.Lighting;
using FaroALaDeriva.World.ResourceNodes;
using UnityEngine;

namespace FaroALaDeriva.World.Zones
{
    // Datos de una zona del mar (F4-04; GDD "Contenido" → Zonas). Un asset por zona en Assets/_Game/Data/World/Zones/.
    // Todo lo que cambia al pasar de zona sale de aquí: islas procedurales (bioma), nodos de recurso, luz y niebla por
    // fase, oleadas de sus noches, el jefe que abre la zona siguiente y los textos. Solo datos: lo usa ZoneDirector.
    [CreateAssetMenu(fileName = "Zona", menuName = "Faro a la Deriva/World/Zone Profile")]
    public class ZoneProfile : ScriptableObject
    {
        [Header("Identidad")]
        [Min(1)] public int zone = 1;
        public string displayName = "Aguas Tranquilas";
        [Tooltip("Primera y última noche de la campaña en esta zona (la última es la del jefe).")]
        public Vector2Int nights = new Vector2Int(1, 5);

        [Header("Islas y recursos")]
        [Tooltip("Generador de las islas procedurales de la zona (bioma, piezas, islas fijas).")]
        public IslandGenConfig islands;
        [Tooltip("Nodos de recurso sobre las islas de la zona (vacío = el de ResourceNodeField).")]
        public ResourceNodeLayout resources;
        [Tooltip("Sal de la semilla de la zona: semilla de islas = mezcla(semilla base, zona, sal). La Zona 1 usa la base tal cual.")]
        public int seedSalt;
        [Tooltip("Nombres de las islas procedurales de la zona en el timón (vacío = los de LighthouseNavigationConfig).")]
        public string[] islandNames = new string[0];

        [Header("Luz, niebla y mar por fase")]
        [Tooltip("Perfiles por fase de la zona (vacío = DayNightLighting de la escena).")]
        public DayNightLightingConfig lighting;

        [Header("Oleadas")]
        [Tooltip("Calendario de oleadas de la zona (vacío = el de NightWaveDirector).")]
        public WaveSchedule waves;

        [Header("Paso a la zona siguiente")]
        [Tooltip("Jefe que, derrotado, desbloquea la zona siguiente (Medusa Madre en la Zona 1).")]
        public BossData gateBoss;
        [Tooltip("Nombre del jefe en la carta (la Medusa Madre).")]
        public string gateBossName;
        [Tooltip("Mientras el jefe no caiga, las noches de más en la zona repiten la del jefe (sin bloquear la campaña).")]
        public bool repeatBossNightUntilDefeated = true;
        [Tooltip("Rumbo (grados, 0 = norte/+Z) desde el centro de la zona hacia la siguiente (hacia el Tunari).")]
        [Range(0f, 360f)] public float exitBearing = 20f;
        [Tooltip("Distancia del centro de la zona al punto del borde que marca la carta (m). El faro navega hacia él hasta " +
                 "donde lo dejan las islas; la zona siguiente empieza donde se pare, dentro de la Bruma.")]
        [Min(10f)] public float exitDistance = 70f;

        [Header("Textos")]
        [Tooltip("Aviso al entrar (todas las pantallas).")]
        public string enterNotice = "Entráis en las Aguas Tranquilas";
        [Tooltip("Lo que dice Vela al entrar (vacío = nada).")]
        [TextArea] public string velaEnterLine;
        [Tooltip("Aviso al desbloquear la zona (cuando cae el jefe de la anterior).")]
        public string unlockNotice;
        [Tooltip("Lo que dice Vela al desbloquear la zona (vacío = nada).")]
        [TextArea] public string velaUnlockLine;
        [Tooltip("Nombre del destino del borde en el timón (\"Rumbo al Archipiélago Hundido\").")]
        public string edgeDestinationName;
    }
}
