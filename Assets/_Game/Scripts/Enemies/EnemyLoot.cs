using System;
using FaroALaDeriva.Combat;
using FaroALaDeriva.Inventory;
using UnityEngine;

namespace FaroALaDeriva.Enemies
{
    // Botín de los ecos (adelantado a F2-14, ver docs/decisiones/Aceite de Luz de las Chispas.md).
    // Regla mínima: al morir un eco por un golpe de un jugador (DamageSource.Attacker con PlayerInventory), el host
    // mete EnemyData.lootItem directamente en el inventario de quien dio el golpe final. No hay objetos en el suelo:
    // lo que no cabe se pierde. Muertes sin jugador atacante (Debug, Environment, despawn) no dan nada.
    // Sin tablas de probabilidad: un item y una cantidad (min, max). Si más adelante hace falta un sistema general
    // (varios items, probabilidades, objetos de suelo), sustituye a esta clase sin tocar EnemyBrain.
    public static class EnemyLoot
    {
        // Solo en la instancia del jugador que recibe el botín (por RPC dirigido). Para la HUD.
        public static event Action<EnemyLootNotice> OnLocalLootReceived;

        // En todas las instancias, cuando un eco muere soltando botín (Render de EnemyVisual). Para VFX/audio:
        // posición de la muerte, item y unidades soltadas (aunque se perdieran por inventario lleno).
        public static event Action<Vector3, ushort, int> OnEnemyLootDropped;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            OnLocalLootReceived = null;
            OnEnemyLootDropped = null;
        }

        // Host: inventario del jugador que dio el golpe (null si no fue un jugador).
        public static PlayerInventory Receiver(DamageSource source)
        {
            if (source.Kind == DamageKind.Enemy || source.Attacker == null || !source.Attacker.IsValid)
            {
                return null;
            }
            var inventory = source.Attacker.GetComponent<PlayerInventory>();
            return inventory != null && inventory.IsReady ? inventory : null;
        }

        // Unidades a soltar con un aleatorio 0..1 (el del host de cada eco). 0 si el eco no suelta nada.
        public static int RollAmount(EnemyData data, float random01)
        {
            if (data == null || data.lootItem == null)
            {
                return 0;
            }
            var min = Mathf.Max(0, data.lootAmount.x);
            var max = Mathf.Max(min, data.lootAmount.y);
            return Mathf.Min(max, min + Mathf.FloorToInt(random01 * (max - min + 1)));
        }

        internal static void RaiseLocalLoot(EnemyLootNotice notice) => OnLocalLootReceived?.Invoke(notice);

        internal static void RaiseLootDropped(Vector3 position, ushort itemId, int amount) =>
            OnEnemyLootDropped?.Invoke(position, itemId, amount);
    }

    // Aviso al dueño: unidades que entraron y las que se perdieron por inventario lleno.
    public readonly struct EnemyLootNotice
    {
        public readonly ushort ItemId;
        public readonly int Given;
        public readonly int Lost;

        public EnemyLootNotice(ushort itemId, int given, int lost)
        {
            ItemId = itemId;
            Given = given;
            Lost = lost;
        }

        public override string ToString() => $"item {ItemId}: +{Given}, perdidos {Lost}";
    }
}
