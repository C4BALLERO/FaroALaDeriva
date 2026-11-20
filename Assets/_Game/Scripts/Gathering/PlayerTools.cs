using System;
using FaroALaDeriva.Inventory;
using FaroALaDeriva.Items;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Gathering
{
    // Herramientas del guardafaros (F2-07): hacha, pico y red.
    // La herramienta equipada es el item de la ranura seleccionada de la barra rápida (PlayerInventory, en red) si
    // es una herramienta (GatheringConfig.tools). No hay estado propio de "equipado": todas las instancias leen lo mismo.
    // PlayerGatherer la consulta en el host en cada golpe (IGatherToolProvider): con la herramienta del tipo del nodo
    // y nivel suficiente da ResourceNodeData.AmountPerHit; con otra o con nivel bajo, como a mano.
    // Una herramienta no es un arma: PlayerCombat no la conoce y manda su clic a la recolección (no daña a los ecos).
    // Herramientas iniciales provisionales (hasta F2-08): las da el host una sola vez por jugador (StarterToolsGiven).
    [RequireComponent(typeof(PlayerInventory))]
    public class PlayerTools : NetworkBehaviour, IGatherToolProvider
    {
        [SerializeField] private GatheringConfig config;

        // Herramientas iniciales ya entregadas (no se repite al reaparecer). Independiente del arma inicial de PlayerCombat.
        [Networked] private NetworkBool StarterToolsGiven { get; set; }

        // Visual/HUD/audio, en todas las instancias (Render): cambia la herramienta seleccionada (null = ninguna).
        public event Action<ToolData> OnSelectedToolChanged;

        public GatheringConfig Config => config;

        // Herramienta de la ranura seleccionada (todas las instancias). null = mano, recurso o arma.
        public ToolData SelectedTool => config != null && _inventory != null && _inventory.IsReady
            ? config.GetTool(_inventory.SelectedStack.ItemId)
            : null;

        private PlayerInventory _inventory;
        private ToolData _lastSelected;

        private void Awake()
        {
            _inventory = GetComponent<PlayerInventory>();
        }

        public override void Spawned()
        {
            _lastSelected = null;
            if (config == null)
            {
                Debug.LogError("[Recolección] PlayerTools sin GatheringConfig.", this);
            }
        }

        // IGatherToolProvider: lo llama PlayerGatherer en el host.
        public void GetEquippedTool(out ToolType tool, out int tier)
        {
            var selected = SelectedTool;
            tool = selected != null ? selected.toolType : ToolType.None;
            tier = selected != null ? selected.tier : 0;
        }

        // IGatherToolProvider: mejora del nivel de la herramienta seleccionada (F3-12).
        public void GetEquippedToolBonus(out int bonusPerHit, out float cooldownMultiplier)
        {
            var selected = SelectedTool;
            bonusPerHit = selected != null ? selected.bonusPerHit : 0;
            cooldownMultiplier = selected != null ? Mathf.Clamp(selected.hitCooldownMultiplier, 0.25f, 1f) : 1f;
        }

        // ---------- Host ----------

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || config == null || StarterToolsGiven || !_inventory.IsReady)
            {
                return;
            }
            StarterToolsGiven = true;
            if (!config.giveStarterTools || config.starterTools == null)
            {
                return;
            }
            for (var i = 0; i < config.starterTools.Length; i++)
            {
                GiveTool(config.starterTools[i], config.starterToolsFirstSlot + i);
            }
        }

        // Host: da la herramienta si el jugador no la tiene ya; en la ranura pedida o, si está ocupada, donde quepa.
        public bool GiveTool(ToolData tool, int slot)
        {
            if (!HasStateAuthority || tool == null || tool.ItemId == ItemStack.EmptyId)
            {
                return false;
            }
            if (_inventory.Count(tool.ItemId) > 0)
            {
                return false;
            }
            var given = _inventory.TryAddToSlot(slot, tool.ItemId, 1) || _inventory.TryAdd(tool.ItemId, 1, out _);
            if (config == null || config.logHits)
            {
                Debug.Log($"[Recolección][Host] {Object.InputAuthority} recibe {tool.DisplayName}: " +
                          $"{(given ? "sí" : "no cabe en el inventario")}.");
            }
            return given;
        }

        // ---------- Visual ----------

        public override void Render()
        {
            var selected = SelectedTool;
            if (selected == _lastSelected)
            {
                return;
            }
            _lastSelected = selected;
            OnSelectedToolChanged?.Invoke(selected);
        }
    }
}
