using System;
using System.Collections.Generic;
using FaroALaDeriva.Items;
using UnityEngine;

namespace FaroALaDeriva.Enemies.Bosses
{
    // Unidades de un item que recibe cada jugador al derrotar al jefe.
    [Serializable]
    public class BossLoot
    {
        public ItemData item;
        [Min(1)] public int amount = 1;
    }

    // Datos comunes de un jefe (F3-14): fases por porcentaje de vida, vida según jugadores, botín y avisos.
    // Lo lee BossPhases (en el host las fases; en todas las instancias los textos). El resto del jefe es su EnemyData
    // (vida base, cuerpo, muerte) y su comportamiento propio (ataques: p. ej. MedusaMadreData).
    [CreateAssetMenu(fileName = "BossData", menuName = "Faro a la Deriva/Enemies/Boss Data")]
    public class BossData : ScriptableObject
    {
        [Header("Vida (base = EnemyData.maxHealth)")]
        [Tooltip("Jugadores para los que vale la vida base. Con más, la vida sube extraHealthPerPlayer por cada uno.")]
        [Min(1)] public int basePlayers = 2;
        [Tooltip("Fracción de la vida base que suma cada jugador por encima de basePlayers (0,35 = +35 %).")]
        [Min(0f)] public float extraHealthPerPlayer = 0.35f;

        [Header("Fases")]
        [Tooltip("Vida (fracción 0-1) por debajo de la cual empieza cada fase siguiente, de mayor a menor. " +
                 "{0,5} = dos fases: la 2 empieza al 50 %.")]
        public List<float> phaseThresholds = new List<float> { 0.5f };
        [Tooltip("Segundos del cambio de fase (animación PhaseChange): no ataca ni recibe daño.")]
        [Min(0f)] public float phaseChangeDuration = 2.6f;

        [Header("Botín (a cada jugador de la partida si lo derrotan; nada si se retira al amanecer)")]
        public List<BossLoot> loot = new List<BossLoot>();

        [Header("Avisos de la HUD")]
        public string emergeNotice = "La Medusa Madre emerge de la Bruma";
        [Tooltip("Uno por fase nueva (índice 0 = al entrar en la fase 2).")]
        public List<string> phaseNotices = new List<string> { "La Medusa Madre se enfurece" };
        public string defeatedNotice = "¡La Medusa Madre se disuelve en la Bruma!";
        public string retreatNotice = "La Medusa Madre se hunde con el alba";

        public int PhaseCount => phaseThresholds.Count + 1;

        // Multiplicador de la vida base con 'players' jugadores conectados.
        public float HealthScale(int players)
        {
            return 1f + Mathf.Max(0, players - basePlayers) * extraHealthPerPlayer;
        }

        public string PhaseNotice(int phaseIndex)
        {
            var i = phaseIndex - 1;
            return i >= 0 && i < phaseNotices.Count ? phaseNotices[i] : null;
        }
    }
}
