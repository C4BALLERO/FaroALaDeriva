using System;
using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Enemies.Waves
{
    // Por dónde llega una tanda (rumbo en el mundo desde el faro: norte = +Z, este = +X).
    public enum WaveSide : byte
    {
        Random = 0,             // un lado al azar (aleatorio del host con la semilla de la partida y la noche)
        North = 1,
        East = 2,
        South = 3,
        West = 4,
        AllAround = 5,          // repartidos alrededor del faro
        OppositeOfPrevious = 6  // el lado contrario a la tanda anterior
    }

    // Un tipo de eco y cuántos.
    [Serializable]
    public class WaveGroup
    {
        [Tooltip("Prefab de red del eco (NetworkObject + EnemyBrain): ChispaGris_Noche, Trepador...")]
        public NetworkObject prefab;
        [Min(0)] public int count = 1;
    }

    // Una tanda: ecos que salen juntos por un lado a una hora de la noche.
    [Serializable]
    public class WaveBatch
    {
        [Tooltip("Solo para leer el asset y los logs.")]
        public string label;
        [Tooltip("Segundos desde que empieza la noche (segundos de ciclo: no dependen de la velocidad de prueba).")]
        [Min(0f)] public float time;
        public WaveSide side = WaveSide.Random;
        [Tooltip("Abanico (grados) en el que se reparten los ecos de la tanda alrededor de su lado.")]
        [Range(0f, 180f)] public float spreadDegrees = 30f;
        [Tooltip("Distancia al centro del faro a la que aparecen en el agua (0 = la de WaveSchedule).")]
        [Min(0f)] public float distance;
        [Tooltip("Segundos entre un eco y el siguiente de la misma tanda.")]
        [Min(0f)] public float memberInterval = 0.5f;
        [Tooltip("Aviso en la HUD al salir el primero (\"Ecos por el lado este\").")]
        public bool announce = true;
        public List<WaveGroup> groups = new List<WaveGroup>();

        public int Count
        {
            get
            {
                var total = 0;
                foreach (var g in groups)
                {
                    if (g != null && g.prefab != null) total += g.count;
                }
                return total;
            }
        }
    }

    // Multiplicador de cantidad para un tipo de eco (humores, F5-06: "Marea alta" = más Ahogados).
    [Serializable]
    public class WavePrefabMultiplier
    {
        [Tooltip("Prefab de red del eco al que se aplica (Ahogado, Chispa...).")]
        public NetworkObject prefab;
        [Tooltip("Multiplica la cantidad de los grupos de ese prefab (se suma al countMultiplier general multiplicando).")]
        [Min(0f)] public float countMultiplier = 1f;
    }

    // Modificador de la noche: lo usarán los humores (F5-06) sin cambiar el formato. Hoy todo a 1.
    [Serializable]
    public class WaveModifier
    {
        [Tooltip("Multiplica la cantidad de cada grupo (redondeo al entero más cercano, mínimo 1 si el grupo tenía alguno).")]
        [Min(0f)] public float countMultiplier = 1f;
        [Tooltip("Multiplica la hora de cada tanda (< 1 = todo antes, más intenso).")]
        [Min(0.1f)] public float timeScale = 1f;
        [Tooltip("Etiqueta libre para el humor (F5-06). Sin efecto hoy.")]
        public string tag;
        [Tooltip("Multiplicadores por tipo de eco (F4-08: gancho para el humor \"Marea alta: más Ahogados\", F5-06). " +
                 "Vacío = nada cambia.")]
        public List<WavePrefabMultiplier> perPrefab = new List<WavePrefabMultiplier>();

        // Multiplicador de cantidad propio de 'prefab' (producto de todas sus entradas; 1 si no tiene).
        public float MultiplierFor(NetworkObject prefab)
        {
            var result = 1f;
            if (perPrefab == null || prefab == null) return result;
            foreach (var entry in perPrefab)
            {
                if (entry != null && entry.prefab == prefab) result *= Mathf.Max(0f, entry.countMultiplier);
            }
            return result;
        }
    }

    // Hueco del jefe de la noche (F3-14: Medusa Madre en la noche 5). Sin lógica: si hay prefab, sale como un eco más.
    [Serializable]
    public class WaveBossSlot
    {
        [Tooltip("Esta noche tiene jefe (aunque aún no haya prefab).")]
        public bool enabled;
        [Tooltip("Prefab de red del jefe (vacío hasta F3-14).")]
        public NetworkObject prefab;
        [Min(0f)] public float time = 120f;
        public WaveSide side = WaveSide.Random;
        [Min(0f)] public float distance;
    }

    // Oleada de una noche (F3-06). Un asset por noche: Assets/_Game/Data/Enemies/Waves/Oleada_Z1_N1.asset...
    // Lo ejecuta NightWaveDirector en el host al empezar la Noche de ese número (lista en WaveSchedule).
    [CreateAssetMenu(fileName = "Oleada", menuName = "Faro a la Deriva/Enemies/Wave Data")]
    public class WaveData : ScriptableObject
    {
        [Min(1)] public int zone = 1;
        [Tooltip("Número de noche de la campaña (1, 2...).")]
        [Min(1)] public int night = 1;
        [Tooltip("Aviso de la HUD al empezar la oleada (la historia de la noche). Vacío = texto por defecto de UiTexts.")]
        public string intro;
        public List<WaveBatch> batches = new List<WaveBatch>();
        public WaveBossSlot boss = new WaveBossSlot();
        public WaveModifier modifier = new WaveModifier();

        public int TotalCount
        {
            get
            {
                var total = 0;
                foreach (var b in batches)
                {
                    if (b != null) total += b.Count;
                }
                return total;
            }
        }

        public int CountOf(NetworkObject prefab)
        {
            var total = 0;
            foreach (var b in batches)
            {
                if (b == null) continue;
                foreach (var g in b.groups)
                {
                    if (g != null && g.prefab == prefab) total += g.count;
                }
            }
            return total;
        }
    }
}
