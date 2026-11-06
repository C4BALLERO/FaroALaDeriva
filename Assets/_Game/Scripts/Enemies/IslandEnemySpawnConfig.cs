using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Enemies
{
    // Datos de diseño de los enemigos que viven en las islas procedurales (provisional hasta las oleadas F3-06).
    // Lo usa EnemyDirector en el host tras generarse las islas.
    [CreateAssetMenu(fileName = "IslandEnemySpawnConfig", menuName = "Faro a la Deriva/Enemies/Island Enemy Spawn Config")]
    public class IslandEnemySpawnConfig : ScriptableObject
    {
        [Header("Qué aparece")]
        [Tooltip("Prefab de red del enemigo (NetworkObject + EnemyBrain).")]
        public NetworkObject enemyPrefab;
        [Tooltip("Desactivado = sin enemigos en las islas.")]
        public bool spawnEnabled = true;

        [Header("Cuántos")]
        [Tooltip("Grupos por isla (cada uno en un marcador EnemySpawn distinto).")]
        [Min(0)] public int groupsPerIsland = 1;
        [Tooltip("Enemigos por grupo (min, max incluidos).")]
        public Vector2Int groupSize = new Vector2Int(2, 4);
        [Tooltip("Radio alrededor del marcador en el que se reparte el grupo.")]
        [Min(0f)] public float groupSpread = 1.5f;
        [Tooltip("Límite global de enemigos activos (GDD: 40).")]
        [Min(1)] public int maxActiveEnemies = 40;

        [Header("Reaparición")]
        [Tooltip("Si mueren todos los de una isla, reaparece su grupo pasado respawnDelay.")]
        public bool respawnEnabled = false;
        [Min(1f)] public float respawnDelay = 180f;

        [Header("NavMesh de las islas (host)")]
        [Tooltip("Altura mínima sobre el nivel medio del mar que se considera tierra (por debajo, agua).")]
        public float minWalkableHeight = 0.3f;
        [Min(0.05f)] public float navAgentRadius = 0.3f;
        [Min(0.1f)] public float navAgentHeight = 0.6f;
        [Min(0f)] public float navAgentClimb = 0.3f;
        [Range(0f, 60f)] public float navAgentSlope = 40f;

        [Header("Solo editor (pruebas)")]
        [Tooltip("Escribe en consola los grupos creados y los cambios de estado.")]
        public bool logSpawns = true;
        public bool logStateChanges = false;
    }
}
