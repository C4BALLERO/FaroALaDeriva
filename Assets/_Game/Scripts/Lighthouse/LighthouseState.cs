using System;
using FaroALaDeriva.Combat;
using FaroALaDeriva.DayNight;
using FaroALaDeriva.Player;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Lighthouse
{
    // Estado en red del faro (F2-13; GDD §4 "El Faro" y §Multijugador: "LighthouseState", autoridad del host).
    // Vive en Faro_Placeholder, dentro de su NetworkObject de escena (como SharedChest): quien entra tarde recibe el
    // estado con el resto del faro. Lo añade ArtSource/Gameplay/Lighthouse/LighthouseStateBuilder.cs.
    //
    // Estado [Networked]: combustible, integridad y encendido (Lit = hay combustible; a 0 la luz se apaga).
    // Consumo: solo el host, en FixedUpdateNetwork, cada tick de Noche (DayNightCycle.IsNight) mientras está encendido.
    // Por tick gasta FuelForNight / nightSeconds × velocidad del ciclo × DeltaTime: una noche completa gasta
    // LighthouseConfig.FuelForNight(zona, jefe) a cualquier velocidad de prueba.
    //
    // Daño: implementa IDamageable para que los ecos (F3-05) puedan golpearlo como a un jugador, pero solo acepta daño
    // de enemigos, del entorno y de depuración. Rechaza DamageKind.Melee y cualquier golpe cuyo atacante sea un
    // guardafaros (PlayerHealth): el remo de los jugadores no daña el faro.
    //
    // Eventos:
    // - Locales (todas las instancias, en Render con ChangeDetector; para UI, audio y visuales):
    //   OnFuelChanged(old, new), OnIntegrityChanged(old, new), OnFuelLow(fuel) (una vez al cruzar el umbral hacia abajo),
    //   OnLitChanged(lit), OnFuelEmpty() (la luz se apaga), OnIntegrityZero(), OnReady.
    //   OnFuelChanged llega casi cada frame durante la noche (el combustible baja cada tick).
    // - Host, en el momento exacto del cambio (para lógica de juego, F3-09): OnHostFuelEmpty(), OnHostRelit(),
    //   OnHostIntegrityZero(fuente).
    [DisallowMultipleComponent]
    public class LighthouseState : NetworkBehaviour, IDamageable
    {
        // Por debajo de esto el combustible cuenta como 0 (restos de coma flotante del consumo por tick).
        private const float FuelEpsilon = 0.0001f;

        [SerializeField] private LighthouseConfig config;

        [Networked] public float Fuel { get; private set; }
        // Día positivo: bendición del Tío. Día negativo: robo en la mina.
        [Networked] public int TioPactDay { get; private set; }

        internal void HostRecordTioPact(int night, bool theft)
        {
            if (!HasStateAuthority || Mathf.Abs(TioPactDay) == night) return;
            TioPactDay = theft ? -night : night;
            RPC_TioPactConfirmed(theft);
        }
        public static event Action<bool> OnTioPactConfirmed;

        [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
        private void RPC_TioPactConfirmed(bool theft) => OnTioPactConfirmed?.Invoke(theft);
        [Networked] public float Integrity { get; private set; }
        // Luz encendida (hay combustible). Se apaga al llegar a 0 y se vuelve a encender al recargar.
        [Networked] public NetworkBool Lit { get; private set; }
        // 0 = sin preparar; el host lo pone a 1 al empezar la partida.
        [Networked] private int Initialized { get; set; }

        public static LighthouseState Instance { get; private set; }

        public static event Action<LighthouseState> OnReady;
        public static event Action<float, float> OnFuelChanged;
        public static event Action<float, float> OnIntegrityChanged;
        public static event Action<float> OnFuelLow;
        public static event Action<bool> OnLitChanged;
        public static event Action OnFuelEmpty;
        public static event Action OnIntegrityZero;
        // Solo en el host, en la llamada que provoca el cambio (consumo en FixedUpdateNetwork, daño, recarga).
        public static event Action OnHostFuelEmpty;
        public static event Action OnHostRelit;
        public static event Action<DamageSource> OnHostIntegrityZero;

        public LighthouseConfig Config => config;
        public bool IsReady => Object != null && Object.IsValid && Initialized != 0 && config != null;

        public float FuelMax => config != null ? config.fuelMax : 0f;
        public float Fuel01 => FuelMax > 0f ? Mathf.Clamp01(Fuel / FuelMax) : 0f;
        public float IntegrityMax => config != null ? config.integrityMax : 0f;
        public float Integrity01 => IntegrityMax > 0f ? Mathf.Clamp01(Integrity / IntegrityMax) : 0f;
        public bool IsLit => IsReady && Lit;
        public bool IsFuelLow => IsReady && Fuel <= config.LowFuelThreshold;
        public bool IsCollapsed => IsReady && Integrity <= 0f;
        public float FuelPerOilUnit => config != null ? config.fuelPerOilUnit : 1f;
        // Unidades de Aceite de Luz que caben hasta llenar el depósito (la última puede sobrar en parte).
        // Margen de 0,01 unidades para que los restos de coma flotante del consumo no pidan una de más.
        public int OilUnitsToFill => IsReady ? Mathf.CeilToInt(Mathf.Max(0f, FuelMax - Fuel) / FuelPerOilUnit - 0.01f) : 0;

        // Gasta ahora mismo (noche y encendido).
        public bool IsConsuming
        {
            get
            {
                var cycle = DayNightCycle.Instance;
                return IsLit && cycle != null && cycle.IsReady && cycle.IsNight;
            }
        }

        // Combustible que gasta la noche actual (o la próxima, de día) completa, según zona y jefe.
        public float FuelPerNight
        {
            get
            {
                if (config == null) return 0f;
                var cycle = DayNightCycle.Instance;
                // F4-04: la zona es la del mar en la que está el faro (sin ZoneDirector, la del ciclo)
                if (cycle == null || !cycle.IsReady) return config.fuelPerNight;
                var fuel = config.FuelForNight(World.Zones.ZoneDirector.CurrentZoneOr(cycle.Zone), cycle.IsBossNight);
                if (TioPactDay == cycle.NightNumber) return fuel * 0.75f;
                if (TioPactDay == -cycle.NightNumber) return fuel * 1.25f;
                return fuel;
            }
        }

        // Combustible por segundo de ciclo de noche (a x1, segundos reales).
        public float FuelPerNightSecond
        {
            get
            {
                var cycle = DayNightCycle.Instance;
                var nightSeconds = cycle != null && cycle.Config != null ? cycle.Config.nightSeconds : 300f;
                return nightSeconds > 0f ? FuelPerNight / nightSeconds : 0f;
            }
        }

        // Estimación: noches completas que aguanta el combustible actual al consumo de la noche actual/próxima.
        public float NightsOfFuelLeft => FuelPerNight > 0f ? Fuel / FuelPerNight : float.PositiveInfinity;

        // Segundos de noche (de ciclo) que aguanta el combustible actual al ritmo de la noche actual/próxima.
        // Solo baja mientras IsConsuming.
        public float FuelSecondsLeft => FuelPerNightSecond > 0f ? Fuel / FuelPerNightSecond : float.PositiveInfinity;

        // ---------- IDamageable ----------

        public bool CanReceiveDamage => IsReady && Integrity > 0f;

        private ChangeDetector _changes;
        private PropertyReader<float> _fuelReader;
        private PropertyReader<float> _integrityReader;
        private PropertyReader<NetworkBool> _litReader;
        private bool _lowWarned;

        // Host: medida del consumo de la noche en curso (registro y LighthouseDebug).
        private bool _nightTracking;
        private int _nightNumber;
        private int _nightTicks;
        private float _nightBurned;
        private float _nightStartFuel;
        public string LastNightReport { get; private set; } = "(ninguna noche terminada)";
        public string CurrentNightReport => _nightTracking
            ? $"noche {_nightNumber}: {_nightTicks} ticks, gastado {_nightBurned:0.###} (empezó con {_nightStartFuel:0.##})"
            : "(no es de noche o no es el host)";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            OnReady = null;
            OnFuelChanged = null;
            OnIntegrityChanged = null;
            OnFuelLow = null;
            OnLitChanged = null;
            OnFuelEmpty = null;
            OnIntegrityZero = null;
            OnHostFuelEmpty = null;
            OnHostRelit = null;
            OnHostIntegrityZero = null;
        }

        public override void Spawned()
        {
            Instance = this;
            if (config == null)
            {
                Debug.LogError("[Faro] Falta LighthouseConfig en LighthouseState (ejecuta ArtSource/Gameplay/Lighthouse/LighthouseStateBuilder.cs).", this);
            }
            if (HasStateAuthority && Initialized == 0 && config != null)
            {
                ApplyNewGame();
                Log("partida nueva");
            }
            if (HasStateAuthority)
            {
                DayNightCycle.OnHostPhaseChanged += HandleHostPhaseChanged;
                var cycle = DayNightCycle.Instance;
                if (cycle != null && cycle.IsReady && cycle.IsNight)
                {
                    BeginNightTracking(cycle);
                }
            }
            _changes = GetChangeDetector(ChangeDetector.Source.SimulationState);
            _fuelReader = GetPropertyReader<float>(nameof(Fuel));
            _integrityReader = GetPropertyReader<float>(nameof(Integrity));
            _litReader = GetPropertyReader<NetworkBool>(nameof(Lit));
            // Quien entra tarde con el combustible ya bajo no recibe el aviso de golpe.
            _lowWarned = IsFuelLow;
            OnReady?.Invoke(this);
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            DayNightCycle.OnHostPhaseChanged -= HandleHostPhaseChanged;
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // ---------- Host: consumo nocturno ----------

        public override void FixedUpdateNetwork()
        {
            // El cliente también simula el faro (LighthouseFloat lo marca como simulado): solo el host escribe.
            if (!HasStateAuthority || !IsReady || !Lit)
            {
                return;
            }
            var cycle = DayNightCycle.Instance;
            if (cycle == null || !cycle.IsReady || !cycle.IsNight)
            {
                return;
            }
            var speed = cycle.Speed > 0f ? cycle.Speed : 1f;
            var burned = ConsumeInternal(FuelPerNightSecond * speed * Runner.DeltaTime);
            if (_nightTracking)
            {
                _nightTicks++;
                _nightBurned += burned;
            }
        }

        private void HandleHostPhaseChanged(DayNightPhase oldPhase, DayNightPhase newPhase)
        {
            var cycle = DayNightCycle.Instance;
            if (oldPhase == DayNightPhase.Night && _nightTracking)
            {
                EndNightTracking();
            }
            if (newPhase == DayNightPhase.Night && cycle != null)
            {
                BeginNightTracking(cycle);
            }
        }

        private void BeginNightTracking(DayNightCycle cycle)
        {
            _nightTracking = true;
            _nightNumber = cycle.NightNumber;
            _nightTicks = 0;
            _nightBurned = 0f;
            _nightStartFuel = Fuel;
            Log($"empieza la noche {_nightNumber}: consumo {FuelPerNight:0.##}/noche (zona {World.Zones.ZoneDirector.CurrentZoneOr(cycle.Zone)}" +
                $"{(cycle.IsBossNight ? ", jefe" : "")}), {FuelPerNightSecond:0.####}/s de ciclo, x{cycle.Speed:0.##}");
        }

        private void EndNightTracking()
        {
            _nightTracking = false;
            var units = config != null && config.fuelPerOilUnit > 0f ? _nightBurned / config.fuelPerOilUnit : 0f;
            LastNightReport = $"noche {_nightNumber}: {_nightTicks} ticks, gastado {_nightBurned:0.###} " +
                              $"(= {units:0.##} Aceite de Luz), {_nightStartFuel:0.##} -> {Fuel:0.##}";
            Log("termina la " + LastNightReport);
        }

        // ---------- API de host ----------

        // Añade combustible hasta el máximo. Devuelve lo aceptado (0 en un cliente). Lo usará F2-14 (cargar aceite).
        public float HostAddFuel(float amount)
        {
            if (!CheckHost(nameof(HostAddFuel)) || amount <= 0f)
            {
                return 0f;
            }
            var old = Fuel;
            WriteFuel(Fuel + amount);
            var accepted = Fuel - old;
            Log($"+{accepted:0.##} combustible (pedido {amount:0.##})");
            return accepted;
        }

        // Quita combustible (Bebedor de Luz, eventos). Devuelve lo gastado de verdad.
        public float HostConsumeFuel(float amount)
        {
            if (!CheckHost(nameof(HostConsumeFuel)) || amount <= 0f)
            {
                return 0f;
            }
            var burned = ConsumeInternal(amount);
            Log($"-{burned:0.##} combustible (pedido {amount:0.##})");
            return burned;
        }

        // Fija el combustible (depuración, cargar partida F4-13).
        public bool HostSetFuel(float value)
        {
            if (!CheckHost(nameof(HostSetFuel)))
            {
                return false;
            }
            WriteFuel(value);
            Log($"combustible fijado a {Fuel:0.##}");
            return true;
        }

        // Daña la estructura. Devuelve el daño aplicado (0 si no es el host, ya está a 0 o la fuente no vale).
        public float HostDamageIntegrity(float amount, DamageSource source)
        {
            if (!CheckHost(nameof(HostDamageIntegrity)) || amount <= 0f || Integrity <= 0f)
            {
                return 0f;
            }
            if (!AcceptsDamageFrom(source))
            {
                Log($"daño rechazado de {source} (los guardafaros no dañan el faro)");
                return 0f;
            }
            var old = Integrity;
            WriteIntegrity(Integrity - amount, source);
            var applied = old - Integrity;
            Log($"-{applied:0.##} integridad por {source}");
            return applied;
        }

        // Repara hasta el máximo (sin coste ni interacción: F3 decide quién y cuándo). Devuelve lo reparado.
        public float HostRepair(float amount)
        {
            if (!CheckHost(nameof(HostRepair)) || amount <= 0f)
            {
                return 0f;
            }
            var old = Integrity;
            WriteIntegrity(Integrity + amount, default);
            var repaired = Integrity - old;
            Log($"+{repaired:0.##} integridad (reparación, pedido {amount:0.##})");
            return repaired;
        }

        // Fija la integridad (depuración, cargar partida F4-13).
        public bool HostSetIntegrity(float value)
        {
            if (!CheckHost(nameof(HostSetIntegrity)))
            {
                return false;
            }
            WriteIntegrity(value, new DamageSource(DamageKind.Debug));
            Log($"integridad fijada a {Integrity:0.##}");
            return true;
        }

        // Vuelve a los valores iniciales de la config (partida nueva).
        public bool HostResetForNewGame()
        {
            if (!(Object != null && Object.IsValid && HasStateAuthority && config != null))
            {
                Debug.LogWarning("[Faro] HostResetForNewGame solo se puede llamar en el host (StateAuthority).", this);
                return false;
            }
            ApplyNewGame();
            Log("reiniciado (partida nueva)");
            return true;
        }

        bool IDamageable.ApplyDamage(float amount, DamageSource source) => HostDamageIntegrity(amount, source) > 0f;

        // Ecos, entorno y depuración sí; armas de jugador y golpes de un guardafaros, no.
        public static bool AcceptsDamageFrom(DamageSource source)
        {
            if (source.Kind == DamageKind.Melee)
            {
                return false;
            }
            if (source.Attacker != null && source.Attacker.GetComponent<PlayerHealth>() != null)
            {
                return false;
            }
            return source.Kind == DamageKind.Enemy || source.Kind == DamageKind.Environment || source.Kind == DamageKind.Debug;
        }

        private void ApplyNewGame()
        {
            TioPactDay = 0;
            Initialized = 1;
            Fuel = Mathf.Clamp(config.fuelInitial, 0f, config.fuelMax);
            Integrity = Mathf.Clamp(config.integrityInitial, 0f, config.integrityMax);
            Lit = Fuel > 0f;
        }

        private float ConsumeInternal(float amount)
        {
            var old = Fuel;
            WriteFuel(Fuel - amount);
            return old - Fuel;
        }

        // Único punto que escribe el combustible: tope 0..máximo y encendido/apagado.
        private void WriteFuel(float value)
        {
            var fuel = Mathf.Clamp(value, 0f, FuelMax);
            if (fuel < FuelEpsilon)
            {
                fuel = 0f;
            }
            Fuel = fuel;
            if (Lit && fuel <= 0f)
            {
                Lit = false;
                Log("sin combustible: la luz se apaga");
                OnHostFuelEmpty?.Invoke();
            }
            else if (!Lit && fuel > 0f)
            {
                Lit = true;
                Log("la luz vuelve a encenderse");
                OnHostRelit?.Invoke();
            }
        }

        private void WriteIntegrity(float value, DamageSource source)
        {
            var old = Integrity;
            Integrity = Mathf.Clamp(value, 0f, IntegrityMax);
            if (old > 0f && Integrity <= 0f)
            {
                Log($"integridad a 0 por {source}: el faro se derrumba");
                OnHostIntegrityZero?.Invoke(source);
            }
        }

        private bool CheckHost(string operation)
        {
            if (IsReady && HasStateAuthority)
            {
                return true;
            }
            Debug.LogWarning($"[Faro] {operation} solo se puede llamar en el host (StateAuthority).", this);
            return false;
        }

        // ---------- Todas las instancias: eventos locales ----------

        public override void Render()
        {
            if (_changes == null || !IsReady)
            {
                return;
            }
            foreach (var change in _changes.DetectChanges(this, out var previous, out var current))
            {
                switch (change)
                {
                    case nameof(Fuel):
                    {
                        var (oldFuel, newFuel) = _fuelReader.Read(previous, current);
                        OnFuelChanged?.Invoke(oldFuel, newFuel);
                        break;
                    }
                    case nameof(Integrity):
                    {
                        var (oldIntegrity, newIntegrity) = _integrityReader.Read(previous, current);
                        OnIntegrityChanged?.Invoke(oldIntegrity, newIntegrity);
                        if (oldIntegrity > 0f && newIntegrity <= 0f)
                        {
                            Debug.Log($"[Faro][{Peer}] integridad a 0: el faro se derrumba");
                            OnIntegrityZero?.Invoke();
                        }
                        break;
                    }
                    case nameof(Lit):
                    {
                        var (oldLit, newLit) = _litReader.Read(previous, current);
                        if ((bool)oldLit == (bool)newLit)
                        {
                            break;
                        }
                        Debug.Log($"[Faro][{Peer}] luz {(newLit ? "encendida" : "apagada")} (combustible {Fuel:0.##})");
                        OnLitChanged?.Invoke(newLit);
                        if (!newLit)
                        {
                            OnFuelEmpty?.Invoke();
                        }
                        break;
                    }
                }
            }

            var low = IsFuelLow;
            if (low && !_lowWarned)
            {
                _lowWarned = true;
                Debug.Log($"[Faro][{Peer}] combustible bajo ({Fuel:0.##}/{FuelMax:0})");
                OnFuelLow?.Invoke(Fuel);
            }
            else if (!low)
            {
                _lowWarned = false;
            }
        }

        // ---------- Utilidades ----------

        private void Log(string what)
        {
            if (config == null || config.logChanges)
            {
                var tick = Runner != null ? Runner.Tick.Raw : -1;
                Debug.Log($"[Faro][Host] {what} (tick {tick}). {Describe()}", this);
            }
        }

        public string Describe() => IsReady
            ? $"Combustible {Fuel:0.##}/{FuelMax:0} · Integridad {Integrity:0.##}/{IntegrityMax:0} · {(Lit ? "encendido" : "apagado")}"
            : "(sin preparar)";

        private string Peer => Runner != null && Runner.IsServer ? "Host" : "Client";

#if UNITY_EDITOR
        // Solo para builders del editor (ArtSource/Gameplay/Lighthouse/LighthouseStateBuilder.cs).
        public void EditorSetup(LighthouseConfig newConfig)
        {
            config = newConfig;
        }
#endif
    }
}
