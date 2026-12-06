using System;
using System.Collections.Generic;
using FaroALaDeriva.Combat;
using FaroALaDeriva.Lighthouse;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Traps
{
    // Trampa colocada en la cubierta del faro (F4-09): púas o red. Objeto de red (Runner.Spawn del host, sin
    // NetworkTransform): su sitio es una casilla de la rejilla en el espacio local del faro ([Networked] Cell), así que
    // sigue al faro cuando flota o navega en todas las instancias y quien entra tarde la ve en su sitio.
    // - Visual: el hijo "Visual" (sin lógica ni colliders) se cuelga del faro (LighthouseFloat) en cada instancia y se
    //   coloca en la casilla; se mueve con el faro sin tirones. Al quitarla vuelve bajo este objeto y se destruye con él.
    // - Host (FixedUpdateNetwork): mira qué ecos pisan la trampa (TrapContacts) y aplica el efecto:
    //     púas: ApplyDamage(DamageKind.Trap) a cada eco encima, cada pulseSeconds; un uso por eco dañado.
    //     red:  Stun(stunSeconds) a los ecos encima que no estén ya aturdidos; un uso por cada vez que atrapa; se rearma.
    //   Sin usos: se rompe (Broken), se ve rota breakSeconds y el host hace Runner.Despawn.
    // - No toca a los jugadores. Las muertes por trampa no dan botín (el atacante es la trampa, no un jugador).
    // Guardado (F4-13): CaptureSave / HostRestore guardan tipo (item), casilla y usos.
    public class DeckTrap : NetworkBehaviour
    {
        [SerializeField] private TrapData data;
        [SerializeField] private TrapConfig config;
        [Tooltip("Hijo con el modelo (sin colliders). Se cuelga del faro en todas las instancias.")]
        [SerializeField] private Transform visualRoot;

        [Networked] public short CellX { get; private set; }
        [Networked] public short CellZ { get; private set; }
        [Networked] public int UsesLeft { get; private set; }
        // Veces que se ha disparado (pinchazo o red): efecto visual y sonido en todas las instancias.
        [Networked] public int TriggerCount { get; private set; }
        [Networked] public NetworkBool Broken { get; private set; }
        // Host: cadencia de las púas / rearme de la red.
        [Networked] private TickTimer Cooldown { get; set; }
        // Host: desaparece al acabar (rota).
        [Networked] private TickTimer BreakTimer { get; set; }

        private static readonly List<DeckTrap> s_all = new List<DeckTrap>();

        // Trampas en esta instancia (host y clientes).
        public static IReadOnlyList<DeckTrap> All => s_all;

        // Trampas que cuentan para el límite (las rotas ya no).
        public static int ActiveCount
        {
            get
            {
                var count = 0;
                foreach (var trap in s_all)
                {
                    if (trap != null && trap.IsReady && !trap.Broken) count++;
                }
                return count;
            }
        }

        // Todas las instancias: aparece una trampa (también al entrar tarde) / se dispara / se rompe. Para audio y VFX.
        public static event Action<DeckTrap> OnTrapPlaced;
        public static event Action<DeckTrap> OnTrapTriggered;
        public static event Action<DeckTrap> OnTrapBroken;
        // Todas las instancias: cambian los usos que le quedan (desgaste).
        public static event Action<DeckTrap, int> OnUsesChanged;

        // Host: medidas desde el último ResetHostStats (TrapDebug).
        public static int HostSpikeHits { get; private set; }
        public static float HostSpikeDamage { get; private set; }
        public static int HostSpikeKills { get; private set; }
        public static int HostNetCatches { get; private set; }
        public static int HostBroken { get; private set; }

        public TrapData Data => data;
        public TrapConfig Config => config;
        public bool IsReady => Object != null && Object.IsValid;
        public Vector2Int Cell => new Vector2Int(CellX, CellZ);
        // El modelo ya cuelga del faro en esta instancia.
        public bool VisualOnLighthouse => _attachedTo != null;
        public Vector3 LocalPosition => config != null ? TrapPlacement.CellToLocal(config, Cell) : Vector3.zero;
        public int UsesMax => data != null ? Mathf.Max(1, data.uses) : 1;
        // 0 = nueva, 1 = gastada.
        public float Wear01 => IsReady ? 1f - Mathf.Clamp01(UsesLeft / (float)UsesMax) : 0f;

        private ChangeDetector _changes;
        private DeckTrapVisual _visual;
        private Transform _attachedTo;
        private Vector2Int _attachedCell;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_all.Clear();
            OnTrapPlaced = null;
            OnTrapTriggered = null;
            OnTrapBroken = null;
            OnUsesChanged = null;
            ResetHostStats();
        }

        public static void ResetHostStats()
        {
            HostSpikeHits = 0;
            HostSpikeDamage = 0f;
            HostSpikeKills = 0;
            HostNetCatches = 0;
            HostBroken = 0;
        }

        private void Awake()
        {
            _visual = GetComponent<DeckTrapVisual>();
        }

        // Host, en el onBeforeSpawned de Runner.Spawn: casilla y usos (usos <= 0 = nueva).
        public void HostInit(Vector2Int cell, int uses)
        {
            CellX = (short)cell.x;
            CellZ = (short)cell.y;
            UsesLeft = uses > 0 ? Mathf.Min(uses, UsesMax) : UsesMax;
            TriggerCount = 0;
            Broken = false;
            Cooldown = default;
            BreakTimer = default;
        }

        public override void Spawned()
        {
            _changes = GetChangeDetector(ChangeDetector.Source.SimulationState);
            if (data == null || config == null)
            {
                Debug.LogError($"[Trampas] {name} sin TrapData o TrapConfig.", this);
            }
            if (!s_all.Contains(this))
            {
                s_all.Add(this);
            }
            TryAttachVisual();
            if (_visual != null)
            {
                _visual.ResetVisual(Wear01);
            }
            if (config != null && config.logTraps)
            {
                Debug.Log($"[Trampas][{(Runner.IsServer ? "Host" : "Cliente")}] {DisplayName} en la casilla {Cell} " +
                          $"(local {LocalPosition}), usos {UsesLeft}/{UsesMax}.");
            }
            OnTrapPlaced?.Invoke(this);
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            s_all.Remove(this);
            DetachVisual();
        }

        // ---------- Host ----------

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || data == null || config == null)
            {
                return;
            }
            if (Broken)
            {
                if (BreakTimer.ExpiredOrNotRunning(Runner))
                {
                    Runner.Despawn(Object);
                }
                return;
            }
            if (!Cooldown.ExpiredOrNotRunning(Runner))
            {
                return;
            }
            var contacts = TrapContacts.Get(config, Runner.Tick);
            if (contacts.Count == 0)
            {
                return;
            }
            if (data.IsSpikes)
            {
                TickSpikes(contacts);
            }
            else
            {
                TickNet(contacts);
            }
            if (UsesLeft <= 0)
            {
                Break();
            }
        }

        private bool Touches(in TrapContacts.Contact contact)
        {
            var center = TrapPlacement.CellCenter(config, Cell);
            var reach = data.triggerRadius + contact.BodyRadius;
            return (contact.Local - center).sqrMagnitude <= reach * reach;
        }

        // Púas: pinchan a todos los que están encima; un uso por eco dañado.
        private void TickSpikes(IReadOnlyList<TrapContacts.Contact> contacts)
        {
            var hits = 0;
            for (var i = 0; i < contacts.Count && UsesLeft > 0; i++)
            {
                var contact = contacts[i];
                if (contact.OnWall && !data.hitsClimbers)
                {
                    continue;
                }
                if (!Touches(contact) || !contact.Brain.CanReceiveDamage)
                {
                    continue;
                }
                var damage = data.damage * (LightBeamQuery.IsInBeam(contact.World) ? data.beamDamageMultiplier : 1f);
                if (!contact.Brain.ApplyDamage(damage, new DamageSource(DamageKind.Trap, Object, contact.World)))
                {
                    continue;
                }
                hits++;
                UsesLeft--;
                HostSpikeHits++;
                HostSpikeDamage += damage;
                if (contact.Brain.IsDead) HostSpikeKills++;
                if (config.logTraps)
                {
                    Debug.Log($"[Trampas][Host] {DisplayName} {Cell} pincha a {contact.Brain.name}: {damage:F0} de daño" +
                              $"{(contact.OnWall ? " (en la pared)" : string.Empty)}{(contact.Brain.IsDead ? ", abatido" : string.Empty)}. " +
                              $"Usos {UsesLeft}/{UsesMax}.");
                }
            }
            if (hits > 0)
            {
                TriggerCount++;
                Cooldown = TickTimer.CreateFromSeconds(Runner, data.pulseSeconds);
            }
        }

        // Red: atrapa (aturde) a los que están encima y no estaban ya aturdidos; un uso por disparo.
        private void TickNet(IReadOnlyList<TrapContacts.Contact> contacts)
        {
            var caught = 0;
            for (var i = 0; i < contacts.Count; i++)
            {
                var contact = contacts[i];
                // La red está en el suelo: los Trepadores de la pared no la tocan
                if (contact.OnWall || contact.Brain.IsStunned || !Touches(contact))
                {
                    continue;
                }
                // Stun devuelve false con los inmunes (jefes)
                if (contact.Brain.Stun(data.stunSeconds))
                {
                    caught++;
                    if (config.logTraps)
                    {
                        Debug.Log($"[Trampas][Host] {DisplayName} {Cell} atrapa a {contact.Brain.name} ({data.stunSeconds:F1} s base).");
                    }
                }
            }
            if (caught > 0)
            {
                UsesLeft--;
                TriggerCount++;
                HostNetCatches += caught;
                Cooldown = TickTimer.CreateFromSeconds(Runner, data.rearmSeconds);
                if (config.logTraps)
                {
                    Debug.Log($"[Trampas][Host] {DisplayName} {Cell}: {caught} eco(s) atrapado(s). Usos {UsesLeft}/{UsesMax}.");
                }
            }
        }

        private void Break()
        {
            Broken = true;
            HostBroken++;
            BreakTimer = TickTimer.CreateFromSeconds(Runner, Mathf.Max(0.05f, data.breakSeconds));
            if (config.logTraps)
            {
                Debug.Log($"[Trampas][Host] {DisplayName} {Cell} se rompe.");
            }
        }

        // Host: la quita ya (depuración, cargar partida).
        public void HostRemove()
        {
            if (HasStateAuthority && IsReady)
            {
                Runner.Despawn(Object);
            }
        }

        // ---------- Visual ----------

        public override void Render()
        {
            TryAttachVisual();
            foreach (var change in _changes.DetectChanges(this, out _, out _))
            {
                switch (change)
                {
                    case nameof(TriggerCount):
                        if (_visual != null) _visual.PlayTrigger();
                        OnTrapTriggered?.Invoke(this);
                        break;
                    case nameof(UsesLeft):
                        if (_visual != null) _visual.SetWear(Wear01);
                        OnUsesChanged?.Invoke(this, UsesLeft);
                        break;
                    case nameof(Broken):
                        if (Broken)
                        {
                            if (_visual != null) _visual.PlayBreak();
                            OnTrapBroken?.Invoke(this);
                        }
                        break;
                    case nameof(CellX):
                    case nameof(CellZ):
                        _attachedTo = null; // vuelve a colocar el modelo
                        TryAttachVisual();
                        break;
                }
            }
        }

        // Cuelga el modelo del faro y lo pone en su casilla (cuando el faro ya existe en esta instancia).
        private void TryAttachVisual()
        {
            if (visualRoot == null || config == null)
            {
                return;
            }
            var lighthouse = TrapContacts.Lighthouse;
            if (lighthouse == null)
            {
                return;
            }
            var parent = lighthouse.transform;
            if (_attachedTo == parent && _attachedCell == Cell)
            {
                return;
            }
            visualRoot.SetParent(parent, false);
            visualRoot.localPosition = LocalPosition;
            visualRoot.localRotation = TrapPlacement.CellRotation(config, Cell);
            visualRoot.gameObject.SetActive(true);
            _attachedTo = parent;
            _attachedCell = Cell;
        }

        private void DetachVisual()
        {
            if (visualRoot != null)
            {
                visualRoot.SetParent(transform, false);
            }
            _attachedTo = null;
        }

        private string DisplayName => data != null ? data.DisplayName : name;

        // ---------- Guardado (F4-13) ----------

        // Cualquier instancia: añade las trampas que siguen en pie (las rotas no).
        public static void CaptureSave(List<TrapSaveEntry> into)
        {
            if (into == null)
            {
                return;
            }
            foreach (var trap in s_all)
            {
                if (trap == null || !trap.IsReady || trap.Broken || trap.data == null)
                {
                    continue;
                }
                into.Add(new TrapSaveEntry(trap.data.ItemId, trap.Cell, trap.UsesLeft, trap.LocalPosition));
            }
        }

        // Host: quita las trampas que haya y crea las guardadas (casillas no válidas o tipos desconocidos se saltan).
        public static int HostRestore(NetworkRunner runner, TrapConfig config, IReadOnlyList<TrapSaveEntry> entries)
        {
            if (runner == null || !runner.IsServer || config == null || entries == null)
            {
                return 0;
            }
            foreach (var trap in s_all.ToArray())
            {
                if (trap != null) trap.HostRemove();
            }
            var restored = 0;
            foreach (var entry in entries)
            {
                var trapData = config.GetTrap(entry.ItemId);
                if (trapData == null)
                {
                    Debug.LogWarning($"[Trampas] Guardado: item {entry.ItemId} no es una trampa; se salta.");
                    continue;
                }
                if (HostSpawn(runner, config, trapData, entry.Cell, entry.UsesLeft) != null) restored++;
            }
            return restored;
        }

        // Host: crea una trampa en una casilla (sin comprobar la casilla: eso lo hace quien llama).
        public static DeckTrap HostSpawn(NetworkRunner runner, TrapConfig config, TrapData trapData, Vector2Int cell, int uses = 0)
        {
            if (runner == null || !runner.IsServer || config == null || trapData == null || trapData.prefab == null)
            {
                return null;
            }
            var lighthouse = TrapContacts.Lighthouse;
            var pose = lighthouse != null ? lighthouse.EvaluatePoseAtTick(runner.Tick) : new Pose(Vector3.zero, Quaternion.identity);
            var position = pose.position + pose.rotation * TrapPlacement.CellToLocal(config, cell);
            var spawned = runner.Spawn(trapData.prefab, position, pose.rotation, PlayerRef.None,
                (r, obj) =>
                {
                    var trap = obj.GetComponent<DeckTrap>();
                    if (trap != null) trap.HostInit(cell, uses);
                });
            return spawned != null ? spawned.GetComponent<DeckTrap>() : null;
        }

#if UNITY_EDITOR
        // Solo para builders del editor (ArtSource/Gameplay/Traps/TrapsBuilder.cs).
        public void EditorSetup(TrapData newData, TrapConfig newConfig, Transform newVisualRoot)
        {
            data = newData;
            config = newConfig;
            visualRoot = newVisualRoot;
        }
#endif
    }

    // Una trampa guardada (F4-13): tipo (id del item), casilla de la rejilla, usos y posición local (informativa).
    [Serializable]
    public struct TrapSaveEntry
    {
        public ushort ItemId;
        public short CellX;
        public short CellZ;
        public int UsesLeft;
        public Vector3 LocalPosition;

        public TrapSaveEntry(ushort itemId, Vector2Int cell, int usesLeft, Vector3 localPosition)
        {
            ItemId = itemId;
            CellX = (short)cell.x;
            CellZ = (short)cell.y;
            UsesLeft = usesLeft;
            LocalPosition = localPosition;
        }

        public Vector2Int Cell => new Vector2Int(CellX, CellZ);

        public override string ToString() => $"item {ItemId} casilla ({CellX},{CellZ}) usos {UsesLeft}";
    }
}
