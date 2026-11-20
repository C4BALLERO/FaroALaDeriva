using System.Collections.Concurrent;
using System.Text;
using FaroALaDeriva.Cameras;
using FaroALaDeriva.Gathering;
using FaroALaDeriva.Interaction;
using FaroALaDeriva.Inventory;
using FaroALaDeriva.Player;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Lighthouse
{
    // Herramientas de prueba de los pisos del faro (F3-12). Pensadas para "script eval" del Unity CLI, p. ej.:
    //   FaroALaDeriva.Lighthouse.FloorsDebug.Dump()              // cualquiera: pisos, linterna, jugador local
    //   FaroALaDeriva.Lighthouse.FloorsDebug.GiveCost()          // host: da al jugador local el coste del piso siguiente
    //   FaroALaDeriva.Lighthouse.FloorsDebug.TakeCost(2)         // host: quita al jugador 2 todo el material del coste
    //   FaroALaDeriva.Lighthouse.FloorsDebug.GoToSite(2, 0.8f)   // host: jugador 2 delante del punto de construcción
    //   FaroALaDeriva.Lighthouse.FloorsDebug.BuildAsPlayer(2)    // host: construye como si el jugador 2 pulsara E
    //   FaroALaDeriva.Lighthouse.FloorsDebug.SetFloors(1)        // host: fija los pisos sin coste
    //   FaroALaDeriva.Lighthouse.FloorsDebug.GoToRamp(2)         // host: jugador 2 al pie de la escalera
    //   FaroALaDeriva.Lighthouse.FloorsDebug.GoToTaller(2)       // host: jugador 2 delante de la mesa del Taller
    //   FaroALaDeriva.Lighthouse.FloorsDebug.Climb()             // jugador local: sube la escalera con el input de red
    //   FaroALaDeriva.Lighthouse.FloorsDebug.ClimbStatus()       // jugador local: estado de la subida
    //   FaroALaDeriva.Lighthouse.FloorsDebug.PressInteract()     // jugador local: E por el input de red real
    //   FaroALaDeriva.Lighthouse.FloorsDebug.SendToClones("Climb") // editor MPPM: lo ejecuta cada clon
    //     (órdenes: Dump, Last, PressInteract, Climb, ClimbStatus, StopClimb). En un clon las órdenes de host
    //     deben rechazarse.
    // playerId = PlayerRef.PlayerId del dueño; -1 = jugador local de esta instancia.
    public static class FloorsDebug
    {
        // Escalera del piso 2 (mismas medidas que ArtSource/Gameplay/Lighthouse/FloorsBuilder.cs): rumbos locales del
        // faro (0 = +Z) y apotema del centro del paso.
        public const float RampStartBearing = 210f;
        public const float RampEndBearing = 345f;
        public const float RampCenterApothem = 3.2f;

        public static string Dump()
        {
            var floors = LighthouseFloors.Instance;
            if (floors == null || !floors.IsReady) return "no hay pisos listos";
            var sb = new StringBuilder($"[{Peer(floors)}] tick {floors.Runner.Tick.Raw} · {floors.Describe()} · ");
            foreach (var level in floors.Levels)
            {
                sb.Append($"piso {level.floor}: {(level.root != null && level.root.activeInHierarchy ? "visible" : "oculto")}, " +
                          $"obra {(level.buildSite != null && level.buildSite.activeInHierarchy ? "visible" : "oculta")} · ");
            }
            var beam = LightBeam.Instance;
            if (beam != null && beam.IsReady)
            {
                var local = floors.transform.InverseTransformPoint(beam.Origin);
                sb.Append($"haz origen local ({local.x:F2},{local.y:F2},{local.z:F2}) activo={beam.IsActive} alcance {beam.Range:0.#} · ");
            }
            var interactor = PlayerInteractor.Local;
            if (interactor != null)
            {
                sb.Append(Where(interactor, floors));
                var target = interactor.LocalTarget;
                sb.Append($" · aviso \"{(target != null ? target.InteractPrompt : "-")}\"");
            }
            sb.Append($" · último aviso {(LighthouseFloors.HasLocalNotice ? LighthouseFloors.LastLocalNotice.ToString() : "-")}");
            return sb.ToString();
        }

        public static string Last() =>
            LighthouseFloors.HasLocalNotice ? $"último aviso: {LighthouseFloors.LastLocalNotice}" : "sin avisos de pisos";

        // Jugador local: una pulsación de E por el input de red (la valida el host como una pulsación real).
        public static string PressInteract()
        {
            var interactor = PlayerInteractor.Local;
            if (interactor == null) return "no hay jugador local";
            var input = interactor.GetComponent<PlayerInputProvider>();
            if (input == null) return "sin PlayerInputProvider";
            input.DebugQueueInteract();
            return $"[{Peer(interactor)}] E encolada (objetivo ahora: " +
                   $"{(interactor.LocalTarget != null ? interactor.LocalTarget.InteractPrompt : "-")})";
        }

        // ---------- Host ----------

        // Da 'times' veces el coste del piso siguiente.
        public static string GiveCost(int playerId = -1, int times = 1)
        {
            var floors = LighthouseFloors.Instance;
            if (floors == null || !floors.IsReady) return "no hay pisos listos";
            var inventory = InventoryDebug.Find(playerId);
            if (inventory == null) return NotFound(playerId);
            if (!inventory.HasStateAuthority) return "GiveCost solo en el host";
            var definition = floors.Config.Get(floors.Floors + 1);
            if (definition == null) return $"no hay piso {floors.Floors + 1} construible";
            foreach (var cost in definition.cost)
            {
                if (cost.item != null) inventory.TryAdd(cost.item, cost.amount * Mathf.Max(1, times), out _);
            }
            return $"{inventory.Object.InputAuthority}: {inventory.Describe()}";
        }

        // Quita todo el material del coste del piso siguiente.
        public static string TakeCost(int playerId = -1)
        {
            var floors = LighthouseFloors.Instance;
            if (floors == null || !floors.IsReady) return "no hay pisos listos";
            var inventory = InventoryDebug.Find(playerId);
            if (inventory == null) return NotFound(playerId);
            if (!inventory.HasStateAuthority) return "TakeCost solo en el host";
            var definition = floors.Config.Get(floors.Floors + 1) ?? floors.Config.Get(floors.Floors);
            if (definition == null) return "sin coste";
            foreach (var cost in definition.cost)
            {
                if (cost.item != null) inventory.TryRemove(cost.item, inventory.Count(cost.item));
            }
            return $"{inventory.Object.InputAuthority}: {inventory.Describe()}";
        }

        public static string BuildAsPlayer(int playerId = -1)
        {
            var floors = LighthouseFloors.Instance;
            if (floors == null || !floors.IsReady) return "no hay pisos listos";
            if (!floors.HasStateAuthority) return $"[{Peer(floors)}] rechazado: solo el host construye";
            var interactor = FindInteractor(playerId);
            if (interactor == null) return NotFound(playerId);
            var site = FindSite(floors.Floors + 1) ?? FindSite(floors.Floors);
            if (site == null) return "no hay punto de construcción";
            var result = floors.HostTryBuild(interactor, site);
            return $"{interactor.Object.InputAuthority} -> {result} · {floors.Describe()} · " +
                   $"{interactor.GetComponent<PlayerInventory>().Describe()}";
        }

        public static string SetFloors(int value)
        {
            var floors = LighthouseFloors.Instance;
            if (floors == null || !floors.IsReady) return "no hay pisos listos";
            return floors.HostSetFloors(value) ? floors.Describe() : $"[{Peer(floors)}] rechazado: solo el host";
        }

        // Pone al jugador delante del punto de construcción, mirándolo, a 'distance' m (en el plano).
        public static string GoToSite(int playerId = -1, float distance = 0.8f)
        {
            var floors = LighthouseFloors.Instance;
            if (floors == null || !floors.IsReady) return "no hay pisos listos";
            var site = FindSite(floors.Floors + 1);
            if (site == null) return "no hay punto de construcción visible";
            var point = site.InteractPoint;
            var outward = point - floors.transform.position;
            outward.y = 0f;
            outward.Normalize();
            var feet = new Vector3(point.x, site.transform.position.y + 0.1f, point.z) + outward * distance;
            return Teleport(playerId, feet, Quaternion.LookRotation(-outward), "delante del punto de construcción");
        }

        // Al pie de la escalera (cubierta), mirando hacia donde sube.
        public static string GoToRamp(int playerId = -1)
        {
            var floors = LighthouseFloors.Instance;
            if (floors == null || !floors.IsReady) return "no hay pisos listos";
            var faro = floors.transform;
            var local = DeckPoint(RampStartBearing - 12f, RampCenterApothem + 0.3f, 1.3f);
            var next = DeckPoint(RampStartBearing + 10f, RampCenterApothem, 1.3f);
            var forward = faro.TransformDirection(next - local);
            forward.y = 0f;
            return Teleport(playerId, faro.TransformPoint(local), Quaternion.LookRotation(forward.normalized),
                "al pie de la escalera");
        }

        // Delante de la mesa del Taller (piso 2), mirándola.
        public static string GoToTaller(int playerId = -1, float distance = 0.5f)
        {
            Crafting.CraftingStation taller = null;
            foreach (var station in Crafting.CraftingStation.All)
            {
                if (station != null && station.Floor >= 2)
                {
                    taller = station;
                    break;
                }
            }
            if (taller == null) return "no hay mesa del Taller activa (¿piso 2 sin construir?)";
            var front = taller.transform.forward;
            front.y = 0f;
            front.Normalize();
            var point = taller.InteractPoint;
            var feet = new Vector3(point.x, taller.transform.position.y + 0.1f, point.z) + front * distance;
            return Teleport(playerId, feet, Quaternion.LookRotation(-front), $"delante de {taller.DisplayName}");
        }

        // ---------- Jugador local: subir la escalera con el input de red ----------

        public static string Climb()
        {
            var interactor = PlayerInteractor.Local;
            if (interactor == null) return "no hay jugador local";
            var floors = LighthouseFloors.Instance;
            if (floors == null || !floors.IsReady) return "no hay pisos listos";
            ClimbDriver.Start(interactor, floors);
            return $"[{Peer(interactor)}] subiendo · {Where(interactor, floors)}";
        }

        public static string ClimbStatus() => ClimbDriver.Status();

        public static string StopClimb()
        {
            ClimbDriver.Stop("parado a mano");
            return ClimbDriver.Status();
        }

        // ---------- Utilidades ----------

        // Punto local del faro sobre el octógono de apotema 'apothem' en el rumbo dado, a la altura 'y'.
        public static Vector3 DeckPoint(float bearing, float apothem, float y)
        {
            var step = 45f;
            var delta = Mathf.Repeat(bearing + step * 0.5f, step) - step * 0.5f;
            var radius = apothem / Mathf.Cos(delta * Mathf.Deg2Rad);
            var rad = bearing * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(rad) * radius, y, Mathf.Cos(rad) * radius);
        }

        internal static string Where(PlayerInteractor interactor, LighthouseFloors floors)
        {
            var local = floors.transform.InverseTransformPoint(interactor.transform.position);
            var bearing = Mathf.Repeat(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, 360f);
            var rider = interactor.GetComponent<PlayerPlatformRider>();
            var movement = interactor.GetComponent<PlayerMovement>();
            return $"jugador {interactor.Object.InputAuthority} local ({local.x:F2},{local.y:F2},{local.z:F2}) " +
                   $"rumbo {bearing:F0}° r {new Vector2(local.x, local.z).magnitude:F2} " +
                   $"plataforma={(rider != null && rider.CurrentPlatform != null ? "faro" : "-")} " +
                   $"nadando={(movement != null && movement.IsSwimming)}";
        }

        private static string Teleport(int playerId, Vector3 feet, Quaternion rotation, string what)
        {
            var interactor = FindInteractor(playerId);
            if (interactor == null) return NotFound(playerId);
            if (!interactor.HasStateAuthority) return "teletransporte solo en el host";
            var gatherer = interactor.GetComponent<PlayerGatherer>();
            if (gatherer == null) return "sin PlayerGatherer (teletransporte)";
            gatherer.DebugTeleport(feet, rotation);
            return $"{interactor.Object.InputAuthority} -> pies ({feet.x:F2},{feet.y:F2},{feet.z:F2}) {what}";
        }

        private static FloorBuildSite FindSite(int floor)
        {
            var all = InteractableRegistry.All;
            for (var i = 0; i < all.Count; i++)
            {
                if (all[i] is FloorBuildSite site && site.TargetFloor == floor)
                {
                    return site;
                }
            }
            return null;
        }

        private static PlayerInteractor FindInteractor(int playerId)
        {
            var inventory = InventoryDebug.Find(playerId);
            return inventory != null ? inventory.GetComponent<PlayerInteractor>() : null;
        }

        private static string Peer(NetworkBehaviour behaviour) =>
            behaviour.Runner != null ? (behaviour.Runner.IsServer ? "Host" : "Client") : "-";

        private static string NotFound(int playerId) =>
            playerId < 0 ? "no hay jugador local" : $"no hay jugador {playerId}";

        // Conduce al jugador local por el centro de la escalera con PlayerInputProvider.DebugSetMove (input de red
        // real: el host simula el movimiento como si fuera el teclado). Solo depuración.
        private sealed class ClimbDriver : MonoBehaviour
        {
            private const float Arrive = 0.45f;
            private const float TimeoutSeconds = 25f;

            private static ClimbDriver s_instance;
            private static string s_status = "sin subida";

            private PlayerInteractor _interactor;
            private PlayerInputProvider _input;
            private LighthouseFloors _floors;
            private Vector3[] _path;
            private int _index;
            private float _startTime;
            private float _maxHeight;

            public static void Start(PlayerInteractor interactor, LighthouseFloors floors)
            {
                if (s_instance == null)
                {
                    var go = new GameObject("FloorsDebug_ClimbDriver") { hideFlags = HideFlags.HideAndDontSave };
                    s_instance = go.AddComponent<ClimbDriver>();
                }
                s_instance.Begin(interactor, floors);
            }

            public static void Stop(string reason)
            {
                if (s_instance != null)
                {
                    s_instance.End(reason);
                }
            }

            public static string Status() => s_status;

            private void Begin(PlayerInteractor interactor, LighthouseFloors floors)
            {
                _interactor = interactor;
                _input = interactor.GetComponent<PlayerInputProvider>();
                _floors = floors;
                // Centro del paso: del pie (rumbo 210°) a lo alto (345°) y luego sobre la galería hasta el Taller
                var points = new System.Collections.Generic.List<Vector3>();
                for (var b = RampStartBearing - 5f; b <= RampEndBearing + 0.1f; b += 7.5f)
                {
                    points.Add(DeckPoint(b, RampCenterApothem, 0f));
                }
                for (var b = RampEndBearing + 15f; b <= RampEndBearing + 150f; b += 15f)
                {
                    points.Add(DeckPoint(b, 3.0f, 0f));
                }
                _path = points.ToArray();
                _index = 0;
                _startTime = Time.time;
                _maxHeight = float.MinValue;
                s_status = "subiendo";
                enabled = true;
            }

            private void End(string reason)
            {
                if (_input != null)
                {
                    _input.DebugSetMove(null);
                }
                var where = _interactor != null && _floors != null ? Where(_interactor, _floors) : "-";
                s_status = $"{reason}: punto {_index}/{(_path != null ? _path.Length : 0)}, altura máxima local " +
                           $"{_maxHeight:F2} m en {Time.time - _startTime:F1} s · {where}";
                Debug.Log($"[FloorsDebug] subida {s_status}");
                enabled = false;
            }

            private void Update()
            {
                if (_interactor == null || _input == null || _floors == null || _path == null)
                {
                    End("sin jugador");
                    return;
                }
                if (Time.time - _startTime > TimeoutSeconds)
                {
                    End("tiempo agotado");
                    return;
                }
                var faro = _floors.transform;
                var local = faro.InverseTransformPoint(_interactor.transform.position);
                _maxHeight = Mathf.Max(_maxHeight, local.y);
                var target = _path[_index];
                var flat = new Vector2(target.x - local.x, target.z - local.z);
                if (flat.magnitude < Arrive)
                {
                    _index++;
                    if (_index >= _path.Length)
                    {
                        End("llegó");
                        return;
                    }
                    target = _path[_index];
                    flat = new Vector2(target.x - local.x, target.z - local.z);
                }
                // Dirección en el mundo -> relativa al yaw de la vista que viaja en el input
                var world = faro.TransformDirection(new Vector3(flat.x, 0f, flat.y));
                world.y = 0f;
                world.Normalize();
                var camera = ThirdPersonCamera.Active;
                var viewYaw = camera != null ? camera.Yaw : (Camera.main != null ? Camera.main.transform.eulerAngles.y : 0f);
                var relative = Quaternion.Euler(0f, -viewYaw, 0f) * world;
                _input.DebugSetMove(new Vector2(relative.x, relative.z));
                s_status = $"subiendo: punto {_index}/{_path.Length}, altura local {local.y:F2} m";
            }
        }

#if UNITY_EDITOR
        // ---------- MPPM: órdenes del editor principal a los clones ----------

        private static readonly ConcurrentQueue<FloorsDebugMppmCommand> s_mppmQueue =
            new ConcurrentQueue<FloorsDebugMppmCommand>();

        public static string SendToClones(string command, float a = -1f, float b = -1f)
        {
            if (FusionMppm.Status != FusionMppmStatus.MainInstance || FusionMppm.MainEditor == null)
            {
                return "solo desde el editor principal con MPPM";
            }
            FusionMppm.MainEditor.Send(new FloorsDebugMppmCommand { Command = command, A = a, B = b });
            return $"enviado a los clones: {command}({a}, {b})";
        }

        internal static void Enqueue(FloorsDebugMppmCommand command) => s_mppmQueue.Enqueue(command);

        // Lo llama LighthouseFloors (Update, solo editor) en el hilo principal.
        internal static void PumpMppmCommands()
        {
            while (s_mppmQueue.TryDequeue(out var command))
            {
                string result;
                switch (command.Command)
                {
                    case "Dump": result = Dump(); break;
                    case "Last": result = Last(); break;
                    case "PressInteract": result = PressInteract(); break;
                    case "Climb": result = Climb(); break;
                    case "ClimbStatus": result = ClimbStatus(); break;
                    case "StopClimb": result = StopClimb(); break;
                    case "SetFloors": result = SetFloors(Mathf.RoundToInt(command.A)); break;
                    default: result = "orden desconocida"; break;
                }
                Debug.Log($"[FloorsDebug][MPPM] {command.Command}({command.A}, {command.B}) -> {result}");
            }
        }
#endif
    }

#if UNITY_EDITOR
    // Solo editor: orden de depuración de los pisos enviada a los clones de Multiplayer Play Mode.
    [System.Serializable]
    public class FloorsDebugMppmCommand : FusionMppmCommand
    {
        public string Command;
        public float A, B;

        public override void Execute()
        {
            Debug.Log($"[FloorsDebug][MPPM] recibido {Command}({A}, {B})");
            FloorsDebug.Enqueue(this);
        }
    }
#endif
}
