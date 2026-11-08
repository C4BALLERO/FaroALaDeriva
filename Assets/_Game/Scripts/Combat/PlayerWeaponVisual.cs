using System;
using System.Collections.Generic;
using FaroALaDeriva.Inventory;
using FaroALaDeriva.Player;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Combat
{
    // Solo visual, en todas las instancias: cuelga del Hand_R_Socket del modelo el arma de la ranura seleccionada
    // (inventario y SelectedSlot están en red, así que todos ven lo mismo). Oculta el arma como Alma
    // (CombatConfig.hideWeaponAsSoul). Una instancia por arma, creada al primer uso y reutilizada (se activa/desactiva).
    // Los modelos de arma no tienen lógica ni colliders: el daño lo decide PlayerCombat en el host.
    [RequireComponent(typeof(PlayerInventory), typeof(PlayerVisual))]
    public class PlayerWeaponVisual : NetworkBehaviour
    {
        [SerializeField] private CombatConfig config;

        // Cambia el arma visible (null = ninguna). Para audio (desenfundar) o HUD.
        public event Action<WeaponData> OnShownWeaponChanged;

        public WeaponData ShownWeapon => _shown;
        public Transform Socket => _socket;

        private PlayerInventory _inventory;
        private PlayerVisual _visual;
        private PlayerLife _life;
        private GameObject _model;
        private Transform _socket;
        private bool _socketWarned;
        private WeaponData _shown;
        private GameObject _shownInstance;
        private readonly Dictionary<WeaponData, GameObject> _instances = new Dictionary<WeaponData, GameObject>();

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

            WeaponData wanted = null;
            var hidden = config.hideWeaponAsSoul && _life != null && _life.IsSoul;
            if (_socket != null && _inventory.IsReady && !hidden)
            {
                config.TryGetWeapon(_inventory.SelectedStack.ItemId, out wanted);
            }
            if (wanted == _shown && (_shown == null || _shownInstance != null))
            {
                return;
            }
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
            OnShownWeaponChanged?.Invoke(_shown);
        }

        private GameObject GetInstance(WeaponData weapon)
        {
            if (_instances.TryGetValue(weapon, out var instance) && instance != null)
            {
                return instance;
            }
            if (weapon.visualPrefab == null)
            {
                return null;
            }
            instance = Instantiate(weapon.visualPrefab, _socket, false);
            instance.name = weapon.visualPrefab.name;
            instance.transform.localPosition = weapon.holdPosition;
            instance.transform.localRotation = Quaternion.Euler(weapon.holdEuler);
            // Solo visual: sin colisiones aunque el placeholder trajera alguna
            foreach (var collider in instance.GetComponentsInChildren<Collider>(true))
            {
                collider.enabled = false;
            }
            _instances[weapon] = instance;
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
