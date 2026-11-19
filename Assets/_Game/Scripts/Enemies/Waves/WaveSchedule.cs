using System.Collections.Generic;
using UnityEngine;

namespace FaroALaDeriva.Enemies.Waves
{
    // Calendario de oleadas (F3-06): qué WaveData toca cada noche y reglas comunes del spawner del host.
    // Asset: Assets/_Game/Data/Enemies/Waves/WaveSchedule.asset (lo referencia NightWaveDirector en Mar).
    // Noches sin asset propio (zonas 2-3 hasta que tengan datos, o el Modo Vigilia F5-09 más allá de la 15):
    // se repite la lista definida en bucle y la cantidad crece growthPerNight por cada noche tras la última definida.
    [CreateAssetMenu(fileName = "WaveSchedule", menuName = "Faro a la Deriva/Enemies/Wave Schedule")]
    public class WaveSchedule : ScriptableObject
    {
        [Tooltip("Oleadas definidas, una por noche (se buscan por WaveData.night).")]
        public List<WaveData> nights = new List<WaveData>();

        [Header("Noches sin asset propio (zonas futuras, Modo Vigilia)")]
        [Tooltip("Si no hay WaveData para la noche, repite las definidas en bucle (la noche N usa la definida N mod cuántas hay).")]
        public bool loopDefinedNights = true;
        [Tooltip("Por cada noche más allá de la última definida, la cantidad sube esta fracción (0,1 = +10 %).")]
        [Min(0f)] public float growthPerNight = 0.1f;
        [Tooltip("Tope del multiplicador de cantidad por crecimiento.")]
        [Min(1f)] public float maxGrowthMultiplier = 3f;

        [Header("Aparición en el agua")]
        [Tooltip("Distancia al centro del faro si la tanda no indica otra.")]
        [Min(8f)] public float defaultSpawnDistance = 26f;
        [Tooltip("Si no hay agua libre hasta el faro (una isla en medio) en ningún rumbo cercano, aparecen a esta distancia " +
                 "(dentro del radio libre de islas, IslandGenConfig.lighthouseClearRadius = 14).")]
        [Min(8f)] public float fallbackSpawnDistance = 13f;
        [Tooltip("Margen alrededor de la orilla de una isla para considerar el camino libre (× radio de la isla + m).")]
        public Vector2 islandClearance = new Vector2(1.25f, 0.5f);
        [Tooltip("Como mucho tantos Runner.Spawn por tick (repartir picos).")]
        [Min(1)] public int maxSpawnsPerTick = 3;

        [Header("Límite de enemigos activos (IslandEnemySpawnConfig.maxActiveEnemies = 40)")]
        [Tooltip("Con el límite lleno: true = los ecos esperan su turno (hasta el amanecer); false = se descartan.")]
        public bool waitWhenFull = true;

        [Header("Amanecer")]
        [Tooltip("Al amanecer los ecos de la oleada que sigan vivos se disuelven (muerte visual, sin botín).")]
        public bool dissolveAtDawn = true;
        [Tooltip("Cuántos se disuelven por tick (escalonado).")]
        [Min(1)] public int dissolvePerTick = 2;
        [Tooltip("Al amanecer reaparece el grupo de cada isla que se quedó sin Chispas. Ver docs/design/Oleadas nocturnas.md.")]
        public bool repopulateIslandsAtDawn = false;

        [Header("Solo editor (pruebas)")]
        public bool logWaves = true;

        // Oleada de la noche y multiplicador de cantidad por crecimiento (1 si la noche tiene asset propio).
        public WaveData GetForNight(int night, out float growthMultiplier)
        {
            growthMultiplier = 1f;
            WaveData last = null;
            var defined = 0;
            foreach (var data in nights)
            {
                if (data == null) continue;
                defined++;
                if (data.night == night) return data;
                if (last == null || data.night > last.night) last = data;
            }
            if (!loopDefinedNights || defined == 0 || last == null)
            {
                return null;
            }
            // Bucle sobre las definidas, ordenadas por número de noche
            var index = (Mathf.Max(1, night) - 1) % defined;
            WaveData template = null;
            var seen = 0;
            for (var n = 1; n <= last.night && template == null; n++)
            {
                foreach (var data in nights)
                {
                    if (data == null || data.night != n) continue;
                    if (seen == index) template = data;
                    seen++;
                    break;
                }
            }
            if (template == null) template = last;
            if (night > last.night)
            {
                growthMultiplier = Mathf.Min(maxGrowthMultiplier, 1f + growthPerNight * (night - last.night));
            }
            return template;
        }
    }
}
