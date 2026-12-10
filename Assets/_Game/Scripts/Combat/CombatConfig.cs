using System.Collections.Generic;
using FaroALaDeriva.Items;
using UnityEngine;

namespace FaroALaDeriva.Combat
{
    // Datos de diseño y de depuración del combate cuerpo a cuerpo del guardafaros (F3-07).
    // Los números de cada arma están en su WeaponData; aquí van las reglas comunes, el arma inicial y los avisos.
    [CreateAssetMenu(fileName = "CombatConfig", menuName = "Faro a la Deriva/Combat/Combat Config")]
    public class CombatConfig : ScriptableObject
    {
        [Header("Armas")]
        [Tooltip("Todas las armas cuerpo a cuerpo. Un item de inventario es un arma si su id está aquí.")]
        public WeaponData[] weapons = new WeaponData[0];

        [Tooltip("Armas de luz que se mantienen encendidas (F3-08: linterna). Un item es arma de luz si su id está aquí.")]
        public LightWeaponData[] lightWeapons = new LightWeaponData[0];

        [Tooltip("F4-10: bengalas que se lanzan con el clic (consumibles). Un item es bengala si su id está aquí.")]
        public FlareData[] flares = new FlareData[0];

        [Tooltip("F4-10: ballestas que disparan virotes de luz con el clic. Un item es ballesta si su id está aquí.")]
        public CrossbowData[] crossbows = new CrossbowData[0];

        [Tooltip("F4-10: bengalas lanzadas a la vez en toda la partida (presupuesto de luces de style.md: ≤ 8 en total).")]
        [Range(1, 8)] public int maxActiveFlares = 4;

        [Header("Forma del golpe (común)")]
        [Tooltip("Diferencia de altura máxima (m) entre el pecho del guardafaros y el centro del eco para alcanzarlo.")]
        [Min(0.1f)] public float verticalReach = 1.4f;

        [Tooltip("Altura del pecho sobre los pies (m): desde aquí se mide la diferencia de altura.")]
        [Min(0f)] public float chestHeight = 1f;

        [Header("Arma en mano y recolección")]
        [Tooltip("Con un arma que recolecta a mano (WeaponData.gathersByHand): si hay un eco vivo a menos de " +
                 "alcance del arma + este margen (m) y dentro de su arco + threatArcMargin, el clic ataca aunque haya un nodo delante.")]
        [Min(0f)] public float threatRangeMargin = 1.5f;

        [Tooltip("Grados extra (total) sobre el arco del arma para decidir que hay un eco delante.")]
        [Range(0f, 180f)] public float threatArcMargin = 40f;

        [Header("Arma inicial provisional (hasta el crafteo, F2-08)")]
        [Tooltip("Cada jugador aparece con starterWeapon en starterSlot (solo la primera vez; al reaparecer conserva el inventario).")]
        public bool giveStarterWeapon = true;

        public WeaponData starterWeapon;

        [Tooltip("Ranura de la barra rápida (0–5; 0 = tecla 1).")]
        [Range(0, 5)] public int starterSlot = 0;

        [Tooltip("Solo pruebas: además da un arpón en testHarpoonSlot.")]
        public bool giveTestHarpoon = false;

        public WeaponData testHarpoon;

        [Range(0, 5)] public int testHarpoonSlot = 1;

        [Tooltip("Solo pruebas (F3-08): además da una linterna y testFlashlightOil de Aceite de Luz.")]
        public bool giveTestFlashlight = false;

        public LightWeaponData testFlashlight;

        [Range(0, 5)] public int testFlashlightSlot = 2;

        [Min(0)] public int testFlashlightOil = 5;

        [Header("Visual (local)")]
        [Tooltip("Nombre del hueso/objeto del modelo del que se cuelga el arma.")]
        public string handSocketName = "Hand_R_Socket";

        [Tooltip("Oculta el arma mientras el guardafaros es Alma.")]
        public bool hideWeaponAsSoul = true;

        [Header("Registro (consola)")]
        [Tooltip("El host escribe en consola cada golpe (arma, ecos alcanzados, daño, abatidos).")]
        public bool logAttacks = true;

        [Header("Aviso de depuración (OnGUI, no es la HUD)")]
        [Tooltip("Muestra al jugador local el daño hecho por su último golpe. La HUD real es de @ui (F2-10).")]
        public bool showDebugNotice = true;

        [Min(0.2f)] public float noticeSeconds = 1.2f;

        [Min(8)] public int noticeFontSize = 20;

        [Header("Registro de armas de luz (consola)")]
        [Tooltip("El host escribe en consola al encender y apagar la linterna, cada Aceite gastado y los ecos aturdidos.")]
        public bool logLightWeapons = true;

        [Tooltip("F4-10: el host escribe en consola cada bengala (lanzada, encendida, ecos) y cada virote.")]
        public bool logRangedWeapons = true;

        [Header("Trampas (F4-09)")]
        [Tooltip("Trampas de la cubierta (Assets/_Game/Data/Traps/TrapConfig.asset). Con una trampa seleccionada en la " +
                 "barra rápida, el clic la coloca (PlayerCombat) en vez de atacar o recolectar.")]
        public FaroALaDeriva.Traps.TrapConfig traps;

        private Dictionary<ushort, WeaponData> _byItemId;
        private Dictionary<ushort, LightWeaponData> _lightByItemId;
        private Dictionary<ushort, FlareData> _flareByItemId;
        private Dictionary<ushort, CrossbowData> _crossbowByItemId;

        private void OnEnable()
        {
            ClearCaches();
        }

        private void ClearCaches()
        {
            _byItemId = null;
            _lightByItemId = null;
            _flareByItemId = null;
            _crossbowByItemId = null;
        }

        // F4-10: bengala del item (null si no lo es).
        public FlareData GetFlare(ushort itemId) => Lookup(flares, ref _flareByItemId, itemId);

        // F4-10: ballesta del item (null si no lo es).
        public CrossbowData GetCrossbow(ushort itemId) => Lookup(crossbows, ref _crossbowByItemId, itemId);

        private static T Lookup<T>(T[] list, ref Dictionary<ushort, T> cache, ushort itemId) where T : EquippableData
        {
            if (itemId == ItemStack.EmptyId || list == null)
            {
                return null;
            }
            if (cache == null)
            {
                cache = new Dictionary<ushort, T>();
                foreach (var entry in list)
                {
                    if (entry != null && entry.ItemId != ItemStack.EmptyId && !cache.ContainsKey(entry.ItemId))
                    {
                        cache.Add(entry.ItemId, entry);
                    }
                }
            }
            return cache.TryGetValue(itemId, out var found) ? found : null;
        }

        // Arma de luz del item (null si el item no es un arma de luz).
        public bool TryGetLightWeapon(ushort itemId, out LightWeaponData weapon)
        {
            weapon = null;
            if (itemId == ItemStack.EmptyId)
            {
                return false;
            }
            if (_lightByItemId == null)
            {
                _lightByItemId = new Dictionary<ushort, LightWeaponData>();
                foreach (var w in lightWeapons)
                {
                    if (w != null && w.ItemId != ItemStack.EmptyId && !_lightByItemId.ContainsKey(w.ItemId))
                    {
                        _lightByItemId.Add(w.ItemId, w);
                    }
                }
            }
            return _lightByItemId.TryGetValue(itemId, out weapon);
        }

        public LightWeaponData GetLightWeapon(ushort itemId) => TryGetLightWeapon(itemId, out var weapon) ? weapon : null;

        // Arma del item (null si el item no es un arma).
        public bool TryGetWeapon(ushort itemId, out WeaponData weapon)
        {
            weapon = null;
            if (itemId == ItemStack.EmptyId)
            {
                return false;
            }
            if (_byItemId == null)
            {
                _byItemId = new Dictionary<ushort, WeaponData>();
                foreach (var w in weapons)
                {
                    if (w != null && w.ItemId != ItemStack.EmptyId && !_byItemId.ContainsKey(w.ItemId))
                    {
                        _byItemId.Add(w.ItemId, w);
                    }
                }
            }
            return _byItemId.TryGetValue(itemId, out weapon);
        }

        public WeaponData GetWeapon(ushort itemId) => TryGetWeapon(itemId, out var weapon) ? weapon : null;

#if UNITY_EDITOR
        private void OnValidate()
        {
            ClearCaches();
        }
#endif
    }
}
