using UnityEngine;

namespace FaroALaDeriva.World.Islands
{
    // Datos de diseño del generador de islas procedurales (F4-01). Distancias en metros, ángulos en grados.
    // El faro está en el origen. Cambiar valores cambia las islas de TODAS las instancias por igual
    // (el asset va en la build); lo único que viaja por red es la semilla.
    [CreateAssetMenu(fileName = "IslandGenConfig", menuName = "Faro a la Deriva/World/Island Gen Config")]
    public class IslandGenConfig : ScriptableObject
    {
        [Header("Semilla (pruebas)")]
        [Tooltip("Si está activo, el host usa fixedSeed en vez de una semilla aleatoria.")]
        public bool useFixedSeed = false;
        [Tooltip("Semilla fija para pruebas (0 se convierte en 1).")]
        public int fixedSeed = 12345;

        [Header("Número de islas")]
        [Min(0)] public int minIslands = 4;
        [Min(0)] public int maxIslands = 6;
        [Tooltip("Intentos de colocación por isla antes de rendirse (la colocación es por rechazo).")]
        [Min(1)] public int placementAttempts = 300;

        [Header("Colocación alrededor del faro")]
        [Tooltip("Radio del borde del faro desde su centro (cubierta octogonal de 13 m entre caras).")]
        [Min(0f)] public float lighthouseRadius = 7f;
        [Tooltip("Distancia mínima y máxima de la orilla (línea de agua) de cada isla al borde del faro.")]
        public Vector2 shoreDistanceFromLighthouse = new Vector2(15f, 35f);
        [Tooltip("Radio que no puede invadir ninguna isla, ni bajo el agua: faro + rampa (sale hasta ~11,6 m) + balanceo.")]
        [Min(0f)] public float lighthouseClearRadius = 14f;
        [Tooltip("Separación mínima entre las orillas de dos islas.")]
        [Min(0f)] public float minShoreGap = 7f;

        [Header("Alcance nadando")]
        [Tooltip("Pie de la rampa del faro (XZ de mundo con el faro en reposo): de aquí sale el nadador.")]
        public Vector2 rampExit = new Vector2(8.2f, -8.2f);
        [Tooltip("Radio que el nadador tiene que rodear (casco del faro).")]
        [Min(0f)] public float lighthouseSwimAroundRadius = 7.5f;
        [Tooltip("Nado máximo (m) entre orillas. Estamina 100 a 5/s y nado a 2 m/s = 40 m; se deja margen.")]
        [Min(1f)] public float maxSwimDistance = 30f;

        [Header("Tamaño de cada isla (diámetro en la línea de agua)")]
        public Vector2 islandDiameter = new Vector2(8f, 20f);
        [Tooltip("Irregularidad de la orilla (fracción del radio).")]
        [Range(0f, 0.4f)] public float shoreIrregularity = 0.18f;
        [Tooltip("Segmentos angulares del terreno.")]
        [Range(8, 48)] public int terrainSegments = 20;

        [Header("Perfil del terreno (todo con pendiente < 40° para subir desde el agua)")]
        [Tooltip("Altura de la cima respecto al radio (min, max). 0,3 = pendiente ~31° en la orilla.")]
        public Vector2 hillHeightPerRadius = new Vector2(0.2f, 0.3f);
        [Tooltip("Pendiente de la playa sumergida (°). El jugador sale del agua con los pies a < 0,7 m.")]
        [Range(5f, 38f)] public float underwaterSlope = 24f;
        [Tooltip("Hasta dónde baja la playa con esa pendiente (m bajo el nivel medio del mar).")]
        [Min(0.5f)] public float underwaterBeachDepth = 2.6f;
        [Tooltip("Fondo del zócalo (más empinado, nadie lo pisa).")]
        [Min(1f)] public float skirtDepth = 6f;
        [Range(30f, 80f)] public float skirtSlope = 60f;
        [Tooltip("Ruido vertical del terreno sobre el agua (m).")]
        [Min(0f)] public float terrainNoise = 0.12f;
        [Tooltip("Fracción de la altura de la cima a partir de la cual el suelo es vegetación.")]
        [Range(0f, 1f)] public float vegetationHeightFraction = 0.45f;

        [Header("Piezas por isla (escalan con el radio)")]
        [Tooltip("Palmeras por cada metro de radio.")]
        [Min(0f)] public float palmsPerRadius = 0.35f;
        [Min(0f)] public float bushesPerRadius = 0.5f;
        [Min(0f)] public float rocksPerRadius = 0.45f;
        public Vector2 palmHeight = new Vector2(3.5f, 6f);
        public Vector2 bushSize = new Vector2(0.9f, 1.8f);
        public Vector2 rockSize = new Vector2(0.6f, 1.8f);
        [Tooltip("Separación mínima entre piezas y marcadores (m).")]
        [Min(0f)] public float minPropSpacing = 1.6f;

        [Header("Marcadores por isla")]
        [Tooltip("Marcadores Resource por isla (min, max). Cada uno es un nodo de recurso (F2-05): árbol o roca.")]
        public Vector2Int resourcesPerIsland = new Vector2Int(3, 6);
        [Tooltip("Radio libre alrededor de cada marcador Resource (m): sitio para la copa del árbol o la roca.")]
        [Min(0.3f)] public float resourceMarkerRadius = 1.1f;
        [Tooltip("Probabilidad de cofre en islas pequeñas; las de radio >= chestAlwaysRadius siempre tienen uno.")]
        [Range(0f, 1f)] public float chestChance = 0.5f;
        [Min(0f)] public float chestAlwaysRadius = 6f;
        public Vector2Int enemySpawnsPerIsland = new Vector2Int(2, 4);

        [Header("Islas especiales fijas (F3-11)")]
        [Tooltip("Islas fijas de la zona: se instancian siempre en el mismo sitio (índices 0..N-1) y las procedurales " +
                 "las esquivan (separación minShoreGap) y pueden usarlas para el alcance a nado.")]
        public FixedIslandSlot[] fixedIslands = new FixedIslandSlot[0];

        [Header("Materiales (Simple Lit, colores planos de style.md)")]
        public Material sand;
        public Material vegetation;
        public Material rock;
        public Material palmTrunk;
        public Material palmLeaves;

        [Header("Biomas (F4-04). Vacío = Tropical (Zona 1, sin cambios)")]
        [Tooltip("Biomas posibles de las procedurales con su peso. Cada isla elige uno con su propio stream.")]
        public IslandBiomeWeight[] biomes = new IslandBiomeWeight[0];
        [Tooltip("Piezas de ruina o de naufragio por cada metro de radio.")]
        [Min(0f)] public float landmarksPerRadius = 0.45f;
        [Tooltip("Factor de palmeras, rocas y arbustos en los biomas que no son Tropical (0 = sin palmeras, etc.).")]
        [Range(0f, 1f)] public float biomePalmFactor = 0f;
        [Range(0f, 1f)] public float biomeRockFactor = 0.6f;
        [Range(0f, 1f)] public float biomeBushFactor = 0.5f;
        [Tooltip("Ladrillo de los muros (#A0563F).")]
        public Material ruinBrick;
        [Tooltip("Piedra de columnas y losas.")]
        public Material ruinStone;
        [Tooltip("Madera podrida de los cascos y mástiles (#5B4636).")]
        public Material wreckWood;
        [Tooltip("Metal oxidado de cañones y calderas (#7A6A5E).")]
        public Material wreckMetal;

        // Bioma de una isla procedural (Tropical si no hay lista). Solo gasta aleatorios si hay lista.
        public IslandBiome PickBiome(IslandRandom rng)
        {
            if (biomes == null || biomes.Length == 0)
            {
                return IslandBiome.Tropical;
            }
            var total = 0f;
            foreach (var b in biomes) total += Mathf.Max(0f, b.weight);
            var roll = rng.Value() * total;
            foreach (var b in biomes)
            {
                roll -= Mathf.Max(0f, b.weight);
                if (roll < 0f) return b.biome;
            }
            return biomes[biomes.Length - 1].biome;
        }

        [Header("Solo editor (pruebas de red)")]
        [Tooltip("Escribe en consola la semilla y el hash de las islas generadas (para comparar host y cliente).")]
        public bool logGeneration = true;
    }

    // Bioma de una isla procedural (F4-04). No cambiar los valores (entran en el hash).
    public enum IslandBiome : byte
    {
        Tropical = 0,      // Zona 1: palmeras, rocas, arbustos
        SunkenRuins = 1,   // Zona 2: ruinas de ciudad (muros de ladrillo, columnas, losas)
        ShipGraveyard = 2  // Zona 2: cementerio de barcos (cascos, mástiles, costillares, cañones)
    }

    [System.Serializable]
    public struct IslandBiomeWeight
    {
        public IslandBiome biome;
        [Min(0f)] public float weight;
    }

    // Sitio fijo de una isla especial: centro en el plano XZ de mundo (faro en el origen) y giro.
    [System.Serializable]
    public struct FixedIslandSlot
    {
        public FixedIsland prefab;
        public Vector2 position;
        [Tooltip("Giro en Y (grados).")]
        public float yaw;
    }
}
