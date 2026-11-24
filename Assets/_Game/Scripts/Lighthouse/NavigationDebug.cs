using System.Collections.Concurrent;
using System.Text;
using FaroALaDeriva.Boat;
using FaroALaDeriva.Gathering;
using FaroALaDeriva.Interaction;
using FaroALaDeriva.Inventory;
using FaroALaDeriva.Player;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Lighthouse
{
    // Herramientas de prueba de la navegación del faro (F4-02). Para "script eval" del Unity CLI, p. ej.:
    //   FaroALaDeriva.Lighthouse.NavigationDebug.Dump()               // cualquiera: rumbo, ancla, timón, botes
    //   FaroALaDeriva.Lighthouse.NavigationDebug.Destinations()       // cualquiera: islas con distancia y ETA
    //   FaroALaDeriva.Lighthouse.NavigationDebug.SetCourse(1)         // host: rumbo a la isla 1 (sin timonel)
    //   FaroALaDeriva.Lighthouse.NavigationDebug.Halt()               // host: echa el ancla
    //   FaroALaDeriva.Lighthouse.NavigationDebug.GoToHelm(2)          // host: jugador 2 delante del timón
    //   FaroALaDeriva.Lighthouse.NavigationDebug.GoToDeck(2, 270)     // host: jugador 2 en la cubierta, en ese rumbo
    //   FaroALaDeriva.Lighthouse.NavigationDebug.PressInteract()      // dueño: E por el input de red real
    //   FaroALaDeriva.Lighthouse.NavigationDebug.HelmKey("D")         // dueño: pulsa A, D, W o S por el input de red
    //   FaroALaDeriva.Lighthouse.NavigationDebug.Where()              // dueño: dónde está el jugador respecto al faro
    //   FaroALaDeriva.Lighthouse.NavigationDebug.Climb3()             // dueño: sube la escalera del piso 3 (input real)
    //   FaroALaDeriva.Lighthouse.NavigationDebug.SendToClones("HelmKey", 1) // editor MPPM (órdenes: Dump, Where,
    //     PressInteract, HelmKey con A = 0 A, 1 D, 2 W, 3 S, Climb, Climb3, ClimbStatus, Leave). En un clon las órdenes de host
    //     deben rechazarse.
    // playerId = PlayerRef.PlayerId del dueño; -1 = jugador local de esta instancia.
    public static class NavigationDebug
    {
        public static string Dump()
        {
            var navigation = LighthouseNavigation.Instance;
            if (navigation == null || !navigation.IsReady) return "no hay navegación lista";
            var sb = new StringBuilder($"[{Peer(navigation)}] tick {navigation.Runner.Tick.Raw} · {navigation.Describe()}");
            sb.Append($" · estado \"{navigation.DescribeStatus()}\"");
            var floater = navigation.Floater;
            if (floater != null)
            {
                var p = floater.transform.position;
                sb.Append($" · faro dibujado ({p.x:F2},{p.y:F2},{p.z:F2})");
            }
            var helm = LighthouseHelm.Instance;
            sb.Append($" · timón {(helm != null ? "activo" : "sin piso 3")}");
            var local = PlayerHelmsman.Local;
            if (local != null)
            {
                sb.Append($" · local al timón={(bool)local.AtHelm}");
            }
            var interactor = PlayerInteractor.Local;
            if (interactor != null)
            {
                var target = interactor.LocalTarget;
                sb.Append($" · aviso \"{(target != null ? target.InteractPrompt : "-")}\"");
            }
            foreach (var boat in RowBoat.All)
            {
                if (boat != null && boat.IsReady) sb.Append($" · {boat.Describe()}");
            }
            sb.Append($" · último aviso {(LighthouseNavigation.HasLocalNotice ? LighthouseNavigation.LastLocalNotice.ToString() : "-")}");
            return sb.ToString();
        }

        public static string Destinations()
        {
            var navigation = LighthouseNavigation.Instance;
            if (navigation == null || !navigation.IsReady) return "no hay navegación lista";
            var sb = new StringBuilder($"[{Peer(navigation)}] {navigation.Destinations.Count} destinos:");
            foreach (var d in navigation.Destinations)
            {
                navigation.EstimateTrip(d.Index, out var distance, out var seconds);
                sb.Append($" · {d} libre {d.ClearRadius:F1} m, viaje {distance:F1} m ~{seconds:F0} s");
            }
            return sb.ToString();
        }

        public static string Where()
        {
            var interactor = PlayerInteractor.Local;
            var navigation = LighthouseNavigation.Instance;
            if (interactor == null || navigation == null) return "no hay jugador local o navegación";
            var faro = navigation.transform;
            var local = faro.InverseTransformPoint(interactor.transform.position);
            var rider = interactor.GetComponent<PlayerPlatformRider>();
            var movement = interactor.GetComponent<PlayerMovement>();
            var helmsman = interactor.GetComponent<PlayerHelmsman>();
            var w = interactor.transform.position;
            return $"[{Peer(interactor)}] {interactor.Object.InputAuthority} mundo ({w.x:F2},{w.y:F2},{w.z:F2}) " +
                   $"local ({local.x:F2},{local.y:F2},{local.z:F2}) plataforma={(rider != null && rider.CurrentPlatform != null ? "faro" : "-")} " +
                   $"nadando={(movement != null && movement.IsSwimming)} timón={(helmsman != null && helmsman.AtHelm)}";
        }

        // ---------- Host ----------

        public static string SetCourse(int index)
        {
            var navigation = LighthouseNavigation.Instance;
            if (navigation == null || !navigation.IsReady) return "no hay navegación lista";
            if (!navigation.HasStateAuthority) return $"[{Peer(navigation)}] rechazado: solo el host";
            var result = navigation.HostSetCourse(index, PlayerRef.None);
            return $"{result} · {navigation.Describe()}";
        }

        public static string Halt()
        {
            var navigation = LighthouseNavigation.Instance;
            if (navigation == null || !navigation.IsReady) return "no hay navegación lista";
            if (!navigation.HasStateAuthority) return $"[{Peer(navigation)}] rechazado: solo el host";
            var result = navigation.HostHalt(PlayerRef.None);
            return $"{result} · {navigation.Describe()}";
        }

        public static string PlaceAt(float x, float z)
        {
            var navigation = LighthouseNavigation.Instance;
            if (navigation == null || !navigation.IsReady) return "no hay navegación lista";
            return navigation.HostPlaceAt(new Vector2(x, z)) ? navigation.Describe() : $"[{Peer(navigation)}] rechazado: solo el host";
        }

        // Delante del timón (en el punto del timonel, mirando a la rueda).
        public static string GoToHelm(int playerId = -1)
        {
            var helm = LighthouseHelm.Instance;
            if (helm == null) return "no hay timón (¿piso 3 sin construir?)";
            var pose = helm.StandPose;
            var forward = pose.rotation * Vector3.forward;
            forward.y = 0f;
            return Teleport(playerId, pose.position + Vector3.up * 0.1f, Quaternion.LookRotation(forward.normalized), "en el timón");
        }

        // En la cubierta del piso 1 (1,2 m), en el rumbo local dado, a 'apothem' m del eje.
        public static string GoToDeck(int playerId = -1, float bearing = 270f, float apothem = 4.2f)
        {
            var navigation = LighthouseNavigation.Instance;
            if (navigation == null) return "no hay navegación";
            var faro = navigation.transform;
            var rad = bearing * Mathf.Deg2Rad;
            var local = new Vector3(Mathf.Sin(rad) * apothem, 1.3f, Mathf.Cos(rad) * apothem);
            var outward = faro.TransformDirection(new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad)));
            outward.y = 0f;
            return Teleport(playerId, faro.TransformPoint(local), Quaternion.LookRotation(outward.normalized), $"en la cubierta a {bearing:0}°");
        }

        // ---------- Dueño: input de red ----------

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

        // Pulsa una tecla de movimiento (A, D, W, S) durante unos ticks por el input de red real.
        public static string HelmKey(string key)
        {
            var interactor = PlayerInteractor.Local;
            if (interactor == null) return "no hay jugador local";
            var input = interactor.GetComponent<PlayerInputProvider>();
            if (input == null) return "sin PlayerInputProvider";
            Vector2 move;
            switch ((key ?? string.Empty).ToUpperInvariant())
            {
                case "A": move = Vector2.left; break;
                case "D": move = Vector2.right; break;
                case "W": move = Vector2.up; break;
                case "S": move = Vector2.down; break;
                default: return "tecla desconocida (A, D, W, S)";
            }
            KeyPulse.Start(input, move);
            return $"[{Peer(interactor)}] {key} pulsada";
        }

        // Dueño: sube la escalera del piso 3 con el input de red (DebugSetMove) desde la galería hasta el timón.
        // Empezar en la galería junto al pie de la escalera (p. ej. FloorsDebug.GoToSite con el piso 2 construido, o
        // FloorsDebug.Climb para llegar a la galería).
        public static string Climb3()
        {
            var interactor = PlayerInteractor.Local;
            var navigation = LighthouseNavigation.Instance;
            if (interactor == null || navigation == null) return "no hay jugador local o navegación";
            var points = new System.Collections.Generic.List<Vector3>();
            for (var b = Stair3StartBearing - 10f; b <= Stair3EndBearing + 0.1f; b += 7.5f)
            {
                points.Add(FloorsDebug.DeckPoint(b, Stair3CenterApothem, 0f));
            }
            for (var b = Stair3EndBearing + 15f; b <= 360f + 75f; b += 15f)
            {
                points.Add(FloorsDebug.DeckPoint(b, Stair3CenterApothem, 0f));
            }
            PathDriver.Start(interactor, navigation.transform, points.ToArray());
            return $"[{Peer(interactor)}] subiendo al piso 3 · {Where()}";
        }

        public static string ClimbStatus() => PathDriver.Status;

        // Escalera del piso 3 (mismas medidas que ArtSource/Gameplay/Lighthouse/FloorsBuilder.cs).
        public const float Stair3StartBearing = 175f;
        public const float Stair3EndBearing = 345f;
        public const float Stair3CenterApothem = 2.1f;

        // ---------- Utilidades ----------

        private static string Teleport(int playerId, Vector3 feet, Quaternion rotation, string what)
        {
            var inventory = InventoryDebug.Find(playerId);
            if (inventory == null) return playerId < 0 ? "no hay jugador local" : $"no hay jugador {playerId}";
            if (!inventory.HasStateAuthority) return "teletransporte solo en el host";
            var gatherer = inventory.GetComponent<PlayerGatherer>();
            if (gatherer == null) return "sin PlayerGatherer (teletransporte)";
            gatherer.DebugTeleport(feet, rotation);
            return $"{inventory.Object.InputAuthority} -> pies ({feet.x:F2},{feet.y:F2},{feet.z:F2}) {what}";
        }

        private static string Peer(NetworkBehaviour behaviour) =>
            behaviour.Runner != null ? (behaviour.Runner.IsServer ? "Host" : "Client") : "-";

        // Conduce al jugador local por puntos locales del faro con PlayerInputProvider.DebugSetMove (input de red real).
        private sealed class PathDriver : MonoBehaviour
        {
            private const float Arrive = 0.45f;
            private const float TimeoutSeconds = 30f;
            private static PathDriver s_instance;
            public static string Status { get; private set; } = "sin subida";

            private PlayerInteractor _interactor;
            private PlayerInputProvider _input;
            private Transform _faro;
            private Vector3[] _path;
            private int _index;
            private float _start;
            private float _maxHeight;

            public static void Start(PlayerInteractor interactor, Transform faro, Vector3[] path)
            {
                if (s_instance == null)
                {
                    var go = new GameObject("NavigationDebug_PathDriver") { hideFlags = HideFlags.HideAndDontSave };
                    s_instance = go.AddComponent<PathDriver>();
                }
                s_instance._interactor = interactor;
                s_instance._input = interactor.GetComponent<PlayerInputProvider>();
                s_instance._faro = faro;
                s_instance._path = path;
                s_instance._index = 0;
                s_instance._start = Time.time;
                s_instance._maxHeight = float.MinValue;
                s_instance.enabled = true;
                Status = "subiendo";
            }

            private void End(string reason)
            {
                if (_input != null) _input.DebugSetMove(null);
                Status = $"{reason}: punto {_index}/{(_path != null ? _path.Length : 0)}, altura máxima local {_maxHeight:F2} m " +
                         $"en {Time.time - _start:F1} s · {Where()}";
                Debug.Log($"[NavigationDebug] {Status}");
                enabled = false;
            }

            private void Update()
            {
                if (_interactor == null || _input == null || _faro == null || _path == null)
                {
                    End("sin jugador");
                    return;
                }
                if (Time.time - _start > TimeoutSeconds)
                {
                    End("tiempo agotado");
                    return;
                }
                var local = _faro.InverseTransformPoint(_interactor.transform.position);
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
                var world = _faro.TransformDirection(new Vector3(flat.x, 0f, flat.y));
                world.y = 0f;
                world.Normalize();
                var camera = Cameras.ThirdPersonCamera.Active;
                var viewYaw = camera != null ? camera.Yaw : (Camera.main != null ? Camera.main.transform.eulerAngles.y : 0f);
                var relative = Quaternion.Euler(0f, -viewYaw, 0f) * world;
                _input.DebugSetMove(new Vector2(relative.x, relative.z));
                Status = $"subiendo: punto {_index}/{_path.Length}, altura local {local.y:F2} m";
            }
        }

        // Mantiene un movimiento en el input durante unos frames y lo suelta (una pulsación). Solo depuración.
        private sealed class KeyPulse : MonoBehaviour
        {
            private const float HoldSeconds = 0.25f;
            private static KeyPulse s_instance;
            private PlayerInputProvider _input;
            private float _until;

            public static void Start(PlayerInputProvider input, Vector2 move)
            {
                if (s_instance == null)
                {
                    var go = new GameObject("NavigationDebug_KeyPulse") { hideFlags = HideFlags.HideAndDontSave };
                    s_instance = go.AddComponent<KeyPulse>();
                }
                s_instance._input = input;
                s_instance._until = Time.unscaledTime + HoldSeconds;
                input.DebugSetMove(move);
                s_instance.enabled = true;
            }

            private void Update()
            {
                if (Time.unscaledTime < _until)
                {
                    return;
                }
                if (_input != null)
                {
                    _input.DebugSetMove(null);
                }
                enabled = false;
            }
        }

#if UNITY_EDITOR
        // ---------- MPPM: órdenes del editor principal a los clones ----------

        private static readonly ConcurrentQueue<NavigationDebugMppmCommand> s_mppmQueue =
            new ConcurrentQueue<NavigationDebugMppmCommand>();

        private static readonly string[] Keys = { "A", "D", "W", "S" };

        public static string SendToClones(string command, float a = -1f, float b = -1f)
        {
            if (FusionMppm.Status != FusionMppmStatus.MainInstance || FusionMppm.MainEditor == null)
            {
                return "solo desde el editor principal con MPPM";
            }
            FusionMppm.MainEditor.Send(new NavigationDebugMppmCommand { Command = command, A = a, B = b });
            return $"enviado a los clones: {command}({a}, {b})";
        }

        internal static void Enqueue(NavigationDebugMppmCommand command) => s_mppmQueue.Enqueue(command);

        // Lo llama LighthouseNavigation (Update, solo editor) en el hilo principal.
        internal static void PumpMppmCommands()
        {
            while (s_mppmQueue.TryDequeue(out var command))
            {
                string result;
                switch (command.Command)
                {
                    case "Dump": result = Dump(); break;
                    case "Destinations": result = Destinations(); break;
                    case "Where": result = Where(); break;
                    case "PressInteract": result = PressInteract(); break;
                    case "HelmKey": result = HelmKey(Keys[Mathf.Clamp(Mathf.RoundToInt(command.A), 0, Keys.Length - 1)]); break;
                    case "SetCourse": result = SetCourse(Mathf.RoundToInt(command.A)); break;
                    case "Climb": result = FloorsDebug.Climb(); break;
                    case "Climb3": result = Climb3(); break;
                    case "Leave":
                        // Entrada tardía: el clon sale y el editor principal vuelve a enviar el código
                        // (FaroALaDeriva.Network.MppmJoinSessionCommand.Broadcast(código)).
                        if (Network.NetworkLauncher.Instance != null) Network.NetworkLauncher.Instance.LeaveGame();
                        result = "sale de la partida";
                        break;
                    case "ClimbStatus": result = ClimbStatus() + " | " + FloorsDebug.ClimbStatus(); break;
                    default: result = "orden desconocida"; break;
                }
                Debug.Log($"[NavigationDebug][MPPM] {command.Command}({command.A}, {command.B}) -> {result}");
            }
        }
#endif
    }

#if UNITY_EDITOR
    // Solo editor: orden de depuración de la navegación enviada a los clones de Multiplayer Play Mode.
    [System.Serializable]
    public class NavigationDebugMppmCommand : FusionMppmCommand
    {
        public string Command;
        public float A, B;

        public override void Execute()
        {
            Debug.Log($"[NavigationDebug][MPPM] recibido {Command}({A}, {B})");
            NavigationDebug.Enqueue(this);
        }
    }
#endif
}
