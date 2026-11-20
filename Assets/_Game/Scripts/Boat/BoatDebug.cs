using System.Collections.Concurrent;
using System.Text;
using FaroALaDeriva.Interaction;
using FaroALaDeriva.Inventory;
using FaroALaDeriva.Player;
using FaroALaDeriva.World;
using FaroALaDeriva.World.Islands;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Boat
{
    // Herramientas de prueba del bote (F3-10). Pensadas para "script eval" del Unity CLI, p. ej.:
    //   FaroALaDeriva.Boat.BoatDebug.Dump()               // cualquiera: botes, ocupantes, jugador local, amarre
    //   FaroALaDeriva.Boat.BoatDebug.Press()              // cualquiera: pulsa E por el input de red real
    //   FaroALaDeriva.Boat.BoatDebug.WalkToBoat()         // cualquiera: camina (input real) hasta el bote más cercano
    //   FaroALaDeriva.Boat.BoatDebug.WalkTo(x, z)         // cualquiera: camina o nada hasta un punto del mundo
    //   FaroALaDeriva.Boat.BoatDebug.RowToIsland(0)       // remero: rema hasta la orilla de la isla N (0 = la más cercana)
    //   FaroALaDeriva.Boat.BoatDebug.RowHome()            // remero: rema hasta el amarre del faro
    //   FaroALaDeriva.Boat.BoatDebug.RowTo(x, z)          // remero: rema hasta un punto
    //   FaroALaDeriva.Boat.BoatDebug.Row(1, 0)            // remero: input fijo (avance, giro) hasta Stop
    //   FaroALaDeriva.Boat.BoatDebug.Stop()               // suelta el input de prueba
    //   FaroALaDeriva.Boat.BoatDebug.Islands()            // islas por distancia al faro
    //   FaroALaDeriva.Boat.BoatDebug.SendToClones("Dump") // editor MPPM: lo ejecuta cada clon
    //     (órdenes: Dump, Press, WalkToBoat, WalkTo, RowToIsland, RowHome, RowTo, Row, Stop)
    // El piloto de prueba solo mueve el input local (PlayerInputProvider.DebugSetMove): la red es la real.
    public static class BoatDebug
    {
        public static string Dump()
        {
            var sb = new StringBuilder();
            var local = PlayerBoatPassenger.Local;
            var runner = local != null ? local.Runner : null;
            sb.Append($"[{(runner != null ? (runner.IsServer ? "Host" : "Client") : "-")}] tick {(runner != null ? runner.Tick.Raw : -1)} · {RowBoat.All.Count} botes");
            foreach (var boat in RowBoat.All)
            {
                sb.Append("\n  ").Append(boat.Describe());
            }
            if (local != null && local.IsReady)
            {
                var p = local.transform.position;
                var movement = local.GetComponent<PlayerMovement>();
                var sea = SeaWaves.Height(p.x, p.z, local.Runner.Tick * (double)local.Runner.DeltaTime);
                var interactor = PlayerInteractor.Local;
                var target = interactor != null ? interactor.LocalTarget : null;
                sb.Append($"\n  Jugador local {local.Object.InputAuthority}: {p:F2} (mar {sea:F2}), " +
                          $"sentado {local.IsSeated} ({local.Seat}), nadando {(movement != null && movement.IsSwimming)}, " +
                          $"suelo {(movement != null && movement.IsGrounded)}, aviso \"{(target != null ? target.InteractPrompt : "-")}\"");
                var inventory = PlayerInventory.Local;
                var dock = BoatDock.Instance;
                if (inventory != null && dock != null && dock.Config != null)
                {
                    foreach (var cost in dock.Config.buildCost)
                    {
                        if (cost.item != null)
                        {
                            sb.Append($", lleva {inventory.Count(cost.item)} {cost.item.DisplayName}");
                        }
                    }
                }
            }
            var d = BoatDock.Instance;
            if (d != null && d.IsReady)
            {
                sb.Append($"\n  Amarre: inicial {d.InitialBoatSpawned}, botados {d.BuildCount}, bote junto al amarre {d.IsBoatAtMooring()}, " +
                          $"aviso \"{d.InteractPrompt}\"");
            }
            sb.Append($"\n  Piloto: {BoatDebugDriver.Describe()}");
            return sb.ToString();
        }

        public static string Press()
        {
            var input = LocalInput();
            if (input == null) return "sin jugador local";
            input.DebugQueueInteract();
            return "E pulsada";
        }

        public static string WalkTo(float x, float z) => BoatDebugDriver.Start(BoatDebugDriver.Mode.Walk, new Vector3(x, 0f, z), 0.5f);

        public static string WalkToBoat()
        {
            var local = PlayerBoatPassenger.Local;
            if (local == null) return "sin jugador local";
            RowBoat best = null;
            var bestDistance = float.MaxValue;
            foreach (var boat in RowBoat.All)
            {
                var d = Vector3.Distance(boat.transform.position, local.transform.position);
                if (d < bestDistance)
                {
                    best = boat;
                    bestDistance = d;
                }
            }
            if (best == null) return "no hay botes";
            return BoatDebugDriver.Start(BoatDebugDriver.Mode.WalkToBoat, best.transform.position,
                best.Config != null ? best.Config.boardRange * 0.75f : 2f);
        }

        public static string RowTo(float x, float z) => BoatDebugDriver.Start(BoatDebugDriver.Mode.Row, new Vector3(x, 0f, z), 2.5f);

        // Rema hacia la isla N (por distancia al faro) y para a 'clearance' m de su orilla.
        public static string RowToIsland(int n, float clearance = 1.5f)
        {
            var island = IslandByDistance(n);
            if (island == null) return "sin islas";
            var faro = BoatDock.Instance != null ? BoatDock.Instance.transform.position : Vector3.zero;
            var c = island.transform.position;
            var toFaro = faro - c;
            toFaro.y = 0f;
            var shore = c + toFaro.normalized * (island.Radius + clearance);
            return $"isla {island.Index} (radio {island.Radius:0.0}) -> " +
                   BoatDebugDriver.Start(BoatDebugDriver.Mode.Row, shore, 1.2f);
        }

        public static string RowHome()
        {
            var dock = BoatDock.Instance;
            if (dock == null || !dock.IsReady) return "sin amarre";
            var pose = dock.MooringPoseAtTick(dock.Runner.Tick);
            return BoatDebugDriver.Start(BoatDebugDriver.Mode.Row, pose.position, 1.2f);
        }

        public static string Row(float thrust, float steer) => BoatDebugDriver.StartFixed(new Vector2(steer, thrust));

        public static string Stop() => BoatDebugDriver.Stop("orden Stop");

        public static string Islands()
        {
            var field = IslandField.Instance;
            if (field == null || !field.IsGenerated) return "sin islas";
            var sb = new StringBuilder();
            for (var i = 0; ; i++)
            {
                var island = IslandByDistance(i);
                if (island == null) break;
                var p = island.transform.position;
                sb.Append($"{i}: isla {island.Index} en ({p.x:0.0}, {p.z:0.0}) radio {island.Radius:0.0} a {new Vector2(p.x, p.z).magnitude:0.0} m\n");
            }
            return sb.ToString();
        }

        private static ProceduralIsland IslandByDistance(int n)
        {
            var field = IslandField.Instance;
            if (field == null || !field.IsGenerated || n < 0 || n >= field.Islands.Count) return null;
            var list = new System.Collections.Generic.List<ProceduralIsland>(field.Islands);
            var faro = BoatDock.Instance != null ? BoatDock.Instance.transform.position : Vector3.zero;
            list.Sort((a, b) => ((a.transform.position - faro).sqrMagnitude - a.Radius * a.Radius)
                .CompareTo((b.transform.position - faro).sqrMagnitude - b.Radius * b.Radius));
            return list[n];
        }

        internal static PlayerInputProvider LocalInput()
        {
            var local = PlayerBoatPassenger.Local;
            return local != null ? local.GetComponent<PlayerInputProvider>() : null;
        }

#if UNITY_EDITOR
        // ---------- MPPM: órdenes del editor principal a los clones ----------

        private static readonly ConcurrentQueue<BoatDebugMppmCommand> s_mppmQueue = new ConcurrentQueue<BoatDebugMppmCommand>();

        public static string SendToClones(string command, float a = 0f, float b = 0f)
        {
            if (FusionMppm.Status != FusionMppmStatus.MainInstance || FusionMppm.MainEditor == null)
            {
                return "solo desde el editor principal con MPPM";
            }
            FusionMppm.MainEditor.Send(new BoatDebugMppmCommand { Command = command, A = a, B = b });
            BoatDebugDriver.EnsureExists();
            return $"enviado a los clones: {command}({a}, {b})";
        }

        internal static void Enqueue(BoatDebugMppmCommand command)
        {
            s_mppmQueue.Enqueue(command);
        }

        // Lo llama BoatDebugDriver (Update) en el hilo principal.
        internal static void PumpMppmCommands()
        {
            while (s_mppmQueue.TryDequeue(out var command))
            {
                string result;
                switch (command.Command)
                {
                    case "Dump": result = Dump(); break;
                    case "Press": result = Press(); break;
                    case "WalkToBoat": result = WalkToBoat(); break;
                    case "WalkTo": result = WalkTo(command.A, command.B); break;
                    case "RowToIsland": result = RowToIsland((int)command.A); break;
                    case "RowHome": result = RowHome(); break;
                    case "RowTo": result = RowTo(command.A, command.B); break;
                    case "Row": result = Row(command.A, command.B); break;
                    case "Stop": result = Stop(); break;
                    default: result = "orden desconocida"; break;
                }
                Debug.Log($"[BoatDebug][MPPM] {command.Command} -> {result}");
            }
        }
#endif
    }

    // Piloto de prueba (solo local): cada cuadro calcula el input de movimiento hacia un objetivo y lo inyecta en
    // PlayerInputProvider. Caminar y nadar: relativo a la vista. Remar: avance + giro hacia el objetivo.
    public class BoatDebugDriver : MonoBehaviour
    {
        public enum Mode
        {
            None,
            Walk,
            WalkToBoat,
            Row,
            Fixed
        }

        private static BoatDebugDriver s_instance;
        private Mode _mode;
        private Vector3 _target;
        private float _arrive;
        private Vector2 _fixed;
        private string _last = "parado";
        private float _startTime;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => s_instance = null;

#if UNITY_EDITOR
        // En el editor existe desde el principio: los clones de MPPM reciben órdenes antes de pedir nada.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void CreateInEditor() => EnsureExists();
#endif

        internal static void EnsureExists()
        {
            if (s_instance != null)
            {
                return;
            }
            var go = new GameObject("BoatDebugDriver") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            s_instance = go.AddComponent<BoatDebugDriver>();
        }

        public static string Describe() => s_instance == null ? "sin piloto" : $"{s_instance._mode} {s_instance._last}";

        public static string Start(Mode mode, Vector3 target, float arrive)
        {
            EnsureExists();
            s_instance._mode = mode;
            s_instance._target = target;
            s_instance._arrive = arrive;
            s_instance._startTime = Time.time;
            s_instance._last = $"hacia ({target.x:0.0}, {target.z:0.0})";
            return $"piloto {mode} hacia ({target.x:0.0}, {target.z:0.0})";
        }

        public static string StartFixed(Vector2 move)
        {
            EnsureExists();
            s_instance._mode = Mode.Fixed;
            s_instance._fixed = move;
            s_instance._last = $"input fijo {move}";
            return s_instance._last;
        }

        public static string Stop(string why)
        {
            if (s_instance == null)
            {
                return "sin piloto";
            }
            s_instance._mode = Mode.None;
            s_instance._last = $"parado ({why})";
            var input = BoatDebug.LocalInput();
            if (input != null)
            {
                input.DebugSetMove(null);
            }
            return s_instance._last;
        }

        private void Update()
        {
#if UNITY_EDITOR
            BoatDebug.PumpMppmCommands();
#endif
            if (_mode == Mode.None)
            {
                return;
            }
            var input = BoatDebug.LocalInput();
            var local = PlayerBoatPassenger.Local;
            if (input == null || local == null || !local.IsReady)
            {
                return;
            }
            if (_mode == Mode.Fixed)
            {
                input.DebugSetMove(_fixed);
                return;
            }

            if (local.IsSeated && (_mode == Mode.Walk || _mode == Mode.WalkToBoat))
            {
                // Ya sentado: caminar no tiene sentido (el input remaría).
                Stop("ya va sentado");
                return;
            }
            var self = local.IsSeated && local.Boat != null ? local.Boat.transform : local.transform;
            var to = _target - self.position;
            to.y = 0f;
            var distance = to.magnitude;
            if (distance <= _arrive)
            {
                Debug.Log($"[BoatDebug] piloto {_mode}: llega a {self.position:F2} ({distance:0.00} m del objetivo, {Time.time - _startTime:0.0} s).");
                Stop($"llegó en {Time.time - _startTime:0.0} s a {distance:0.00} m");
                return;
            }

            if (_mode == Mode.Row)
            {
                if (!local.IsSeated || local.Seat != BoatSeat.Rower)
                {
                    input.DebugSetMove(Vector2.zero);
                    _last = "esperando a ser remero";
                    return;
                }
                // Giro proporcional al error de rumbo; avanza cuando apunta y frena al acercarse.
                var heading = Vector3.SignedAngle(Flat(self.forward), to.normalized, Vector3.up);
                var steer = Mathf.Clamp(heading / 35f, -1f, 1f);
                var thrust = Mathf.Abs(heading) < 60f ? Mathf.Clamp(distance / 6f, 0.35f, 1f) : 0.15f;
                input.DebugSetMove(new Vector2(steer, thrust));
                _last = $"rema a {distance:0.0} m, rumbo {heading:0}°";
                return;
            }

            // Caminar/nadar: el movimiento es relativo al yaw de la vista que viaja en el input.
            var camera = Cameras.ThirdPersonCamera.Active;
            var viewYaw = camera != null ? camera.Yaw : 0f;
            var local2 = Quaternion.Euler(0f, -viewYaw, 0f) * to.normalized;
            input.DebugSetMove(new Vector2(local2.x, local2.z));
            _last = $"camina a {distance:0.0} m";
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward;
        }
    }

#if UNITY_EDITOR
    // Solo editor: orden de depuración del bote enviada a los clones de Multiplayer Play Mode.
    [System.Serializable]
    public class BoatDebugMppmCommand : FusionMppmCommand
    {
        public string Command;
        public float A;
        public float B;

        public override void Execute()
        {
            Debug.Log($"[BoatDebug][MPPM] recibido {Command}");
            BoatDebug.Enqueue(this);
        }
    }
#endif
}
