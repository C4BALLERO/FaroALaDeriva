using System;
using System.Collections.Generic;
using FaroALaDeriva.Gathering;
using FaroALaDeriva.Inventory;
using FaroALaDeriva.Items;
using FaroALaDeriva.Player;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Combat
{
    // Solo visual, en todas las instancias: cuelga del Hand_R_Socket del modelo lo que haya en la ranura seleccionada
    // si es equipable (EquippableData): un arma (CombatConfig.weapons, F3-07), un arma de luz (CombatConfig.lightWeapons,
    // F3-08), una bengala o una ballesta (CombatConfig.flares/crossbows, F4-10) o una herramienta (GatheringConfig.tools, F2-07). Inventario y SelectedSlot están en red, así que todos ven lo mismo.
    // Lo oculta como Alma (CombatConfig.hideWeaponAsSoul). Una instancia por equipable, creada al primer uso y
    // reutilizada (se activa/desactiva).
    // Los modelos no tienen lógica ni colliders: el daño lo decide PlayerCombat y la recolección PlayerGatherer, en el host.
    [RequireComponent(typeof(PlayerInventory), typeof(PlayerVisual))]
    public class PlayerWeaponVisual : NetworkBehaviour
    {
        [SerializeField] private CombatConfig config;
        [Tooltip("Lista de herramientas (F2-07). Sin él solo se ven las armas.")]
        [SerializeField] private GatheringConfig gathering;

        // Cambia lo que se ve en la mano: arma, herramienta o null (nada). Para audio (desenfundar) o HUD.
        public event Action<EquippableData> OnShownItemChanged;
        // Igual, solo armas: null cuando se ve una herramienta o nada.
        public event Action<WeaponData> OnShownWeaponChanged;

        public EquippableData ShownItem => _shown;
        public WeaponData ShownWeapon => _shown as WeaponData;
        public ToolData ShownTool => _shown as ToolData;
        public Transform Socket => _socket;
        // Modelo que se ve ahora en la mano (null si nada). F3-08: la luz de la linterna sale de su hijo "Tip".
        public GameObject ShownInstance => _shownInstance;

        private PlayerInventory _inventory;
        private PlayerVisual _visual;
        private PlayerLife _life;
        private GameObject _model;
        private Transform _socket;
        private bool _socketWarned;
        private EquippableData _shown;
        private GameObject _shownInstance;
        private readonly Dictionary<EquippableData, GameObject> _instances = new Dictionary<EquippableData, GameObject>();

        private void Awake()
        {
            _inventory = GetComponent<PlayerInventory>();
            _visual = GetComponent<PlayerVisual>();
            _life = GetComponent<PlayerLife>();
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            DestroyInstances();
            _model = null;
            _socket = null;
        }

        private void OnDestroy()
        {
            DestroyInstances();
        }

        public override void Render()
        {
            if (config == null)
            {
                return;
            }
            if (_model != _visual.Model)
            {
                // Modelo nuevo (o destruido): las instancias colgaban del socket anterior
                DestroyInstances();
                _model = _visual.Model;
                _socket = _model != null ? FindDeep(_model.transform, config.handSocketName) : null;
                if (_model != null && _socket == null && !_socketWarned)
                {
                    _socketWarned = true;
                    Debug.LogWarning($"[Combate] {_model.name} no tiene '{config.handSocketName}': el arma no se verá.", this);
                }
            }

            EquippableData wanted = null;
            var hidden = config.hideWeaponAsSoul && _life != null && _life.IsSoul;
            if (_socket != null && _inventory.IsReady && !hidden)
            {
                wanted = FindEquippable(_inventory.SelectedStack.ItemId);
            }
            if (wanted == _shown && (_shown == null || _shownInstance != null))
            {
                return;
            }
            var previousWeapon = ShownWeapon;
            if (_shownInstance != null)
            {
                _shownInstance.SetActive(false);
            }
            _shown = wanted;
            _shownInstance = wanted != null ? GetInstance(wanted) : null;
            if (_shownInstance != null)
            {
                _shownInstance.SetActive(true);
            }
            OnShownItemChanged?.Invoke(_shown);
            if (ShownWeapon != previousWeapon)
            {
                OnShownWeaponChanged?.Invoke(ShownWeapon);
            }
        }

        // Arma o herramienta del item (null si no es equipable).
        private EquippableData FindEquippable(ushort itemId)
        {
            if (config.TryGetWeapon(itemId, out var weapon))
            {
                return weapon;
            }
            if (config.TryGetLightWeapon(itemId, out var lightWeapon))
            {
                return lightWeapon;
            }
            // F4-10: bengala (la siguiente de la pila) y ballesta de cristal
            var flare = config.GetFlare(itemId);
            if (flare != null)
            {
                return flare;
            }
            var crossbow = config.GetCrossbow(itemId);
            if (crossbow != null)
            {
                return crossbow;
            }
            if (gathering != null && gathering.TryGetTool(itemId, out var tool))
            {
                return tool;
            }
            return null;
        }

        private GameObject GetInstance(EquippableData equippable)
        {
            if (_instances.TryGetValue(equippable, out var instance) && instance != null)
            {
                return instance;
            }
            if (equippable.visualPrefab == null)
            {
                return null;
            }
            instance = Instantiate(equippable.visualPrefab, _socket, false);
            instance.name = equippable.visualPrefab.name;
            instance.transform.localPosition = equippable.holdPosition;
            instance.transform.localRotation = Quaternion.Euler(equippable.holdEuler);
            // Solo visual: sin colisiones aunque el placeholder trajera alguna
            foreach (var collider in instance.GetComponentsInChildren<Collider>(true))
            {
                collider.enabled = false;
            }
            _instances[equippable] = instance;
            return instance;
        }

        private void DestroyInstances()
        {
            foreach (var instance in _instances.Values)
            {
                if (instance != null)
                {
                    Destroy(instance);
                }
            }
            _instances.Clear();
            _shown = null;
            _shownInstance = null;
        }

        private static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name)
            {
                return root;
            }
            for (var i = 0; i < root.childCount; i++)
            {
                var found = FindDeep(root.GetChild(i), name);
                if (found != null)
                {
                    return found;
                }
            }
            return null;
        }
    }
}
