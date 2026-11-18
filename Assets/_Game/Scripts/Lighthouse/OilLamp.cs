using System;
using System.Collections.Generic;
using FaroALaDeriva.Interaction;
using FaroALaDeriva.Inventory;
using FaroALaDeriva.Items;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Lighthouse
{
    // Lámpara de aceite del faro (F2-14; GDD §4 "El Faro": el faro gasta Aceite de Luz cada noche, "la luz es vida").
    // Punto de carga en la base de la torre: con E (PlayerInteractor) el jugador pasa TODO el Aceite de Luz que cabe de
    // su inventario al combustible del faro (LighthouseState).
    //
    // Vive en un hijo de Faro_Placeholder, dentro del NetworkObject de escena del faro (como SharedChest y
    // CraftingStation): se mueve con el faro y no hace falta spawnearla. Lo coloca ArtSource/Gameplay/Lighthouse/LampBuilder.cs.
    //
    // Autoridad: la pulsación de E viaja en el input de red del jugador; PlayerInteractor llama a InteractHost en el
    // host (StateAuthority del jugador) en ese mismo tick. El host valida (Alma, distancia con margen, que lleva
    // aceite, que cabe) y aplica en el mismo tick: TryRemove del inventario + LighthouseState.HostAddFuel. Sin estados
    // intermedios en red. Dos jugadores que cargan en el mismo tick se aplican uno detrás de otro: el segundo ve el
    // combustible ya subido y no pasa del máximo ni pierde aceite.
    // Unidades: n = min(aceite del jugador, LighthouseState.OilUnitsToFill). La última unidad puede sobrar en parte
    // (decisión de F2-13): se gasta entera. Si el faro aceptara menos unidades enteras de las quitadas (no debería),
    // las sobrantes vuelven al inventario.
    //
    // Eventos:
    // - OnLocalLoadResult(aviso): solo en la instancia del jugador que cargó (RPC dirigida del host). HUD, audio local.
    // - OnOilLoaded(lámpara, unidades): en todas las instancias, en Render (ChangeDetector). Audio/VFX del vertido.
    // - El "El faro vuelve a brillar" global ya lo da LighthouseState.OnLitChanged.
    // Indicador visual mínimo (local, Render): mirilla con el nivel de aceite (Fuel01) y llama que brilla con IsLit.
    // El haz y la luz de escena son F3-01.
    [DisallowMultipleComponent]
    public class OilLamp : NetworkBehaviour, IInteractable
    {
        private const float DefaultRange = 2.2f;
        private const float DefaultTolerance = 0.75f;
        // Margen para no devolver una unidad por restos de coma flotante al medir lo aceptado.
        private const float UnitEpsilon = 0.001f;

        [SerializeField] private OilLampConfig config;

        [Tooltip("Punto desde el que se mide el alcance (delante de la boca de carga). Sin asignar: el propio objeto.")]
        [SerializeField] private Transform interactPoint;

        [Tooltip("Llama de la lámpara (emisión según IsLit y Fuel01). Opcional.")]
        [SerializeField] private Renderer flame;

        [Tooltip("Pivote del nivel de aceite de la mirilla (escala Y = Fuel01, pivote abajo). Opcional.")]
        [SerializeField] private Transform oilLevel;

        // Contador de cargas y unidades de la última: solo para el evento local OnOilLoaded en todas las instancias.
        [Networked] private int LoadCount { get; set; }
        [Networked] private byte LastLoadUnits { get; set; }

        public static event Action<LampLoadNotice> OnLocalLoadResult;
        public static event Action<OilLamp, int> OnOilLoaded;

        private static readonly List<OilLamp> s_all = new List<OilLamp>();
        public static IReadOnlyList<OilLamp> All => s_all;
        public static OilLamp Main => s_all.Count > 0 ? s_all[0] : null;

        // Último aviso recibido por el jugador local (depuración).
        public static bool HasLocalNotice { get; private set; }
        public static LampLoadNotice LastLocalNotice { get; private set; }

        public OilLampConfig Config => config;
        public bool IsReady => Object != null && Object.IsValid;
        public ushort OilItemId => config != null && config.oilItem != null ? config.oilItem.Id : ItemStack.EmptyId;
        public float HostRange => InteractRange + (config != null ? config.hostRangeTolerance : DefaultTolerance);

        // ---------- IInteractable ----------

        public Vector3 InteractPoint => interactPoint != null ? interactPoint.position : transform.position;
        public float InteractRange => config != null ? config.interactRange : DefaultRange;

        // "Cargar Aceite de Luz (N)" con N = aceite del jugador local. Se rehace solo si cambia N o el lleno.
        public string InteractPrompt
        {
            get
            {
                var count = LocalOilCount();
                var state = LighthouseState.Instance;
                var full = state != null && state.IsReady && state.OilUnitsToFill <= 0;
                if (_prompt == null || count != _promptCount || full != _promptFull)
                {
                    _promptCount = count;
                    _promptFull = full;
                    var format = config == null ? "Cargar Aceite de Luz ({0})"
                        : full ? config.promptFullFormat : config.promptFormat;
                    _prompt = SafeFormat(format, count);
                }
                return _prompt;
            }
        }

        public bool CanInteract(PlayerInteractor interactor) => IsReady && interactor != null && interactor.CanAct;

        public void InteractHost(PlayerInteractor interactor) => HostLoad(interactor);

        // Nada local: el resultado llega del host (OnLocalLoadResult).
        public void InteractLocal(PlayerInteractor interactor)
        {
        }

        private ChangeDetector _changes;
        private string _prompt;
        private int _promptCount = -1;
        private bool _promptFull;
        private Material _flameMaterial;
        private Vector3 _oilLevelScale = Vector3.one;
        private float _shownFuel01 = -1f;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_all.Clear();
            OnLocalLoadResult = null;
            OnOilLoaded = null;
            HasLocalNotice = false;
            LastLocalNotice = default;
        }

        private void Awake()
        {
            if (oilLevel != null)
            {
                _oilLevelScale = oilLevel.localScale;
            }
        }

        public override void Spawned()
        {
            if (config == null || config.oilItem == null)
            {
                Debug.LogError("[Lámpara] Falta OilLampConfig u oilItem (ejecuta ArtSource/Gameplay/Lighthouse/LampBuilder.cs).", this);
            }
            _changes = GetChangeDetector(ChangeDetector.Source.SimulationState);
            if (!s_all.Contains(this))
            {
                s_all.Add(this);
            }
            InteractableRegistry.Register(this);
            if (flame != null && _flameMaterial == null)
            {
                // Copia propia (una sola lámpara): sin MaterialPropertyBlock para no romper el SRP Batcher (style.md 2.3).
                _flameMaterial = flame.material;
                _flameMaterial.EnableKeyword("_EMISSION");
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            s_all.Remove(this);
            InteractableRegistry.Unregister(this);
        }

        private void OnDisable()
        {
            // Por si se desactiva sin Despawned (descarga de escena)
            s_all.Remove(this);
            InteractableRegistry.Unregister(this);
        }

        private void OnDestroy()
        {
            if (_flameMaterial != null)
            {
                Destroy(_flameMaterial);
            }
        }

        // ---------- Host ----------

        // Carga en el faro todo el aceite que cabe del inventario de este jugador. Validado y atómico en este tick.
        // La llaman InteractHost (E) y OilLampDebug. Devuelve el resultado (también se manda al jugador por RPC).
        internal LampLoadResult HostLoad(PlayerInteractor player)
        {
            if (!IsReady || !HasStateAuthority || player == null || !player.IsReady)
            {
                return LampLoadResult.NotReady;
            }
            var inventory = player.GetComponent<PlayerInventory>();
            var state = LighthouseState.Instance;
            var oilId = OilItemId;
            if (inventory == null || !inventory.IsReady || state == null || !state.IsReady
                || oilId == ItemStack.EmptyId)
            {
                return Finish(player, LampLoadResult.NotReady, 0, 0f, state);
            }
            if (!player.CanAct)
            {
                return Finish(player, LampLoadResult.Soul, 0, 0f, state);
            }
            var distance = player.DistanceTo(this);
            if (distance > HostRange)
            {
                return Finish(player, LampLoadResult.TooFar, 0, 0f, state, distance);
            }
            var have = inventory.Count(oilId);
            if (have <= 0)
            {
                return Finish(player, LampLoadResult.NoOil, 0, 0f, state, distance);
            }
            var fit = state.OilUnitsToFill;
            if (fit <= 0)
            {
                return Finish(player, LampLoadResult.Full, 0, 0f, state, distance);
            }

            var units = Math.Min(have, fit);
            if (!inventory.TryRemove(oilId, units))
            {
                return Finish(player, LampLoadResult.NoOil, 0, 0f, state, distance);
            }
            var perUnit = state.FuelPerOilUnit;
            var accepted = state.HostAddFuel(units * perUnit);
            // Unidades enteras que el faro no aceptó: vuelven al inventario (no debería pasar: el hueco se midió ahora)
            var used = Mathf.Clamp(Mathf.CeilToInt(accepted / perUnit - UnitEpsilon), 0, units);
            if (used < units)
            {
                inventory.TryAdd(oilId, units - used, out var lost);
                Log($"devueltas {units - used - lost} unidades no aceptadas" + (lost > 0 ? $" (perdidas {lost})" : ""));
                units = used;
            }
            if (units <= 0)
            {
                return Finish(player, LampLoadResult.Full, 0, 0f, state, distance);
            }
            LoadCount++;
            LastLoadUnits = (byte)Math.Min(units, byte.MaxValue);
            return Finish(player, LampLoadResult.Loaded, units, accepted, state, distance);
        }

        private LampLoadResult Finish(PlayerInteractor player, LampLoadResult result, int units, float added,
                                      LighthouseState state, float distance = -1f)
        {
            var fuel = state != null && state.IsReady ? state.Fuel : 0f;
            var who = player.Object.InputAuthority;
            var where = distance >= 0f ? $", a {distance:F2} m" : string.Empty;
            Log(result == LampLoadResult.Loaded
                ? $"{who} carga {units} Aceite de Luz: +{added:0.##} combustible{where}"
                : $"{who} carga rechazada: {result}{where}");
            RPC_LoadResult(who, (byte)result, (byte)Math.Min(units, byte.MaxValue), added, fuel);
            return result;
        }

        // Aviso solo al jugador que cargó (en el host, si es él, se ejecuta en local).
        [Rpc(RpcSources.StateAuthority, RpcTargets.All, Channel = RpcChannel.Reliable)]
        private void RPC_LoadResult([RpcTarget] PlayerRef player, byte result, byte units, float added, float fuelAfter)
        {
            var notice = new LampLoadNotice((LampLoadResult)result, units, added, fuelAfter);
            HasLocalNotice = true;
            LastLocalNotice = notice;
            Debug.Log($"[Lámpara][Local] resultado: {notice}");
            OnLocalLoadResult?.Invoke(notice);
        }

        // ---------- Visual (todas las instancias) ----------

        public override void Render()
        {
            if (_changes != null)
            {
                foreach (var change in _changes.DetectChanges(this))
                {
                    if (change == nameof(LoadCount))
                    {
                        OnOilLoaded?.Invoke(this, LastLoadUnits);
                        break;
                    }
                }
            }
            UpdateVisual();
        }

        private void UpdateVisual()
        {
            var state = LighthouseState.Instance;
            if (state == null || !state.IsReady)
            {
                return;
            }
            var target = state.Fuel01;
            var speed = config != null ? config.visualLerpSpeed : 1.5f;
            _shownFuel01 = _shownFuel01 < 0f ? target : Mathf.MoveTowards(_shownFuel01, target, speed * Time.deltaTime);

            if (oilLevel != null)
            {
                var y = Mathf.Max(_shownFuel01, 0.001f);
                oilLevel.localScale = new Vector3(_oilLevelScale.x, _oilLevelScale.y * y, _oilLevelScale.z);
                oilLevel.gameObject.SetActive(_shownFuel01 > 0.001f);
            }

            if (flame != null && _flameMaterial != null)
            {
                var lit = state.IsLit;
                if (flame.enabled != lit)
                {
                    flame.enabled = lit;
                }
                if (lit)
                {
                    var low = config != null ? config.emissionLow : 0.8f;
                    var full = config != null ? config.emissionFull : 2.8f;
                    var amount = config != null ? config.flickerAmount : 0.12f;
                    var flickerSpeed = config != null ? config.flickerSpeed : 7f;
                    var flicker = 1f + amount * (Mathf.PerlinNoise(Time.time * flickerSpeed, 0.37f) * 2f - 1f);
                    var intensity = Mathf.Lerp(low, full, _shownFuel01) * flicker;
                    var color = config != null ? config.oilColor : new Color(1f, 0.788f, 0.235f);
                    _flameMaterial.SetColor(EmissionColorId, color.linear * intensity);
                }
            }
        }

        // ---------- Utilidades ----------

        private int LocalOilCount()
        {
            var inventory = PlayerInventory.Local;
            var oilId = OilItemId;
            return inventory != null && inventory.IsReady && oilId != ItemStack.EmptyId ? inventory.Count(oilId) : 0;
        }

        private static string SafeFormat(string format, int count)
        {
            if (string.IsNullOrEmpty(format))
            {
                return string.Empty;
            }
            try
            {
                return string.Format(format, count);
            }
            catch (FormatException)
            {
                return format;
            }
        }

        private void Log(string what)
        {
            if (config == null || config.logLoads)
            {
                var tick = Runner != null ? Runner.Tick.Raw : -1;
                var state = LighthouseState.Instance;
                Debug.Log($"[Lámpara][Host] {what} (tick {tick}). {(state != null ? state.Describe() : "")}", this);
            }
        }

        // Resumen para depuración.
        public string Describe()
        {
            var state = LighthouseState.Instance;
            return $"{name} cargas={(IsReady ? LoadCount : 0)} aviso=\"{InteractPrompt}\" " +
                   $"aceite para llenar={(state != null ? state.OilUnitsToFill : 0)} " +
                   $"llama={(flame != null && flame.enabled ? "encendida" : "apagada")} nivel={_shownFuel01:0.00}";
        }

#if UNITY_EDITOR
        // Solo para builders del editor (ArtSource/Gameplay/Lighthouse/LampBuilder.cs).
        public void EditorSetup(OilLampConfig newConfig, Transform newInteractPoint, Renderer newFlame, Transform newOilLevel)
        {
            config = newConfig;
            interactPoint = newInteractPoint;
            flame = newFlame;
            oilLevel = newOilLevel;
        }

        private void Update()
        {
            OilLampDebug.PumpMppmCommands();
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.79f, 0.24f, 0.5f);
            Gizmos.DrawWireSphere(InteractPoint, InteractRange);
        }
#endif
    }
}
