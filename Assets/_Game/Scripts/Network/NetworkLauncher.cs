using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Fusion;
using Fusion.Sockets;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FaroALaDeriva.Network
{
    public enum LauncherState
    {
        Idle,       // en el menú, sin conexión
        Connecting, // arrancando el NetworkRunner
        InSession   // conectado (anfitrión o cliente)
    }

    // Arranca y cierra el NetworkRunner (Host / Client) y vuelve al menú al desconectarse.
    // Vive en Bootstrap y persiste entre escenas (DontDestroyOnLoad).
    public class NetworkLauncher : MonoBehaviour, INetworkRunnerCallbacks
    {
        public static NetworkLauncher Instance { get; private set; }

        [SerializeField] private NetworkSessionSettings settings;

        public LauncherState State { get; private set; } = LauncherState.Idle;
        public string SessionCode { get; private set; }
        public string StatusMessage { get; private set; } = string.Empty;
        public bool IsHost => _runner != null && _runner.IsServer;
        public NetworkRunner Runner => _runner;
        public NetworkSessionSettings Settings => settings;

        // Eventos para UI y audio.
        public event Action<LauncherState> OnStateChanged;
        public event Action<string> OnStatusMessageChanged;
        public event Action<string> OnSessionCodeChanged;
        public event Action<PlayerRef> OnPlayerJoinedSession;
        public event Action<PlayerRef> OnPlayerLeftSession;

        private NetworkRunner _runner;
        private bool _isStarting;
        private bool _isShuttingDown;

        private void Awake()
        {
            // Al volver a Bootstrap ya existe el launcher persistente: este sobra.
            if (Instance != null && Instance != this)
            {
                // Se desactiva ya para que su menú no se pinte ni reciba eventos este frame.
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            if (settings == null)
            {
                Debug.LogError("[Launcher] Falta asignar NetworkSessionSettings en el NetworkLauncher. El menú queda desactivado.", this);
                SetStatus("Error de configuración: falta NetworkSessionSettings.");
            }
        }

        private bool HasSettings()
        {
            if (settings != null)
            {
                return true;
            }
            SetStatus("Error de configuración: falta NetworkSessionSettings.");
            return false;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

#if UNITY_EDITOR
        private void Update()
        {
            // Solo editor: partida sin conexión al darle a Play (pruebas de gameplay sin Photon Cloud).
            if (settings != null
                && settings.editorStartOfflineOnPlay
                && State == LauncherState.Idle
                && !_offlineAutoStarted
                && !MppmJoinSessionCommand.IsVirtualInstance)
            {
                _offlineAutoStarted = true;
                StartOfflineTest();
                return;
            }

            // Solo editor: el clon de MPPM se une a la sala que creó el editor principal.
            if (settings != null
                && settings.editorAutoJoinMppmClones
                && State == LauncherState.Idle
                && MppmJoinSessionCommand.IsVirtualInstance
                && MppmJoinSessionCommand.TryConsume(out var code))
            {
                Debug.Log($"[Launcher] Modo prueba MPPM: uniéndose automáticamente a {code}");
                JoinGame(code);
            }
        }
#endif

#if UNITY_EDITOR
        private bool _offlineAutoStarted;

        // Solo editor: partida local sin conexión (GameMode.Single, sin Photon Cloud). Este runner es a la vez
        // servidor y único jugador: sirve para probar la lógica del host. No prueba la red (clientes, predicción).
        public async void StartOfflineTest()
        {
            if (State != LauncherState.Idle || !HasSettings() || !TryGetGameSceneInfo(out var sceneInfo))
            {
                return;
            }
            SetState(LauncherState.Connecting);
            SetStatus("Partida sin conexión (prueba de editor)...");
            var result = await StartRunner(GameMode.Single, OfflineSessionName, sceneInfo);
            if (result.Ok)
            {
                EnterSession(OfflineSessionName);
            }
            else
            {
                FailToMenu(result);
            }
        }

        private const string OfflineSessionName = "OFFLINE";
#endif

        // Crea una partida como anfitrión con un código nuevo y carga la escena de juego.
        public async void CreateGame()
        {
            if (State != LauncherState.Idle || !HasSettings())
            {
                return;
            }

            if (!TryGetGameSceneInfo(out var sceneInfo))
            {
                return;
            }

            SetState(LauncherState.Connecting);

            for (int attempt = 0; attempt < settings.hostCodeAttempts; attempt++)
            {
                var code = SessionCodeGenerator.Generate(settings);
                SetStatus($"Creando partida {code}...");

                var result = await StartRunner(GameMode.Host, code, sceneInfo);
                if (result.Ok)
                {
                    EnterSession(code);
#if UNITY_EDITOR
                    if (settings.editorAutoJoinMppmClones)
                    {
                        MppmJoinSessionCommand.Broadcast(code);
                    }
#endif
                    return;
                }

                // Código repetido: se prueba con otro.
                if (result.Reason != ShutdownReason.GameIdAlreadyExists)
                {
                    FailToMenu(result);
                    return;
                }
            }

            SetState(LauncherState.Idle);
            SetStatus("No se pudo generar un código libre. Inténtalo de nuevo.");
        }

        // Se une como cliente a la sala con ese código.
        public async void JoinGame(string rawCode)
        {
            if (State != LauncherState.Idle || !HasSettings())
            {
                return;
            }

            var code = SessionCodeGenerator.Normalize(rawCode, settings);
            if (code == null)
            {
                SetStatus(SessionCodeGenerator.InvalidCodeMessage(settings));
                return;
            }

            if (!TryGetGameSceneInfo(out var sceneInfo))
            {
                return;
            }

            SetState(LauncherState.Connecting);
            SetStatus($"Conectando a {code}...");

            // El cliente pasa la misma escena; manda la que tenga cargada el anfitrión.
            var result = await StartRunner(GameMode.Client, code, sceneInfo);
            if (result.Ok)
            {
                EnterSession(code);
            }
            else
            {
                FailToMenu(result);
            }
        }

        private bool TryGetGameSceneInfo(out NetworkSceneInfo sceneInfo)
        {
            sceneInfo = new NetworkSceneInfo();
            var gameSceneIndex = SceneUtility.GetBuildIndexByScenePath(settings.gameScenePath);
            if (gameSceneIndex < 0)
            {
                SetStatus($"La escena {settings.gameScenePath} no está en Build Settings.");
                return false;
            }
            sceneInfo.AddSceneRef(SceneRef.FromIndex(gameSceneIndex), LoadSceneMode.Single);
            return true;
        }

        // Sale de la partida; OnShutdown devuelve al menú.
        public void LeaveGame()
        {
            if (_runner == null || _isShuttingDown)
            {
                return;
            }
            _isShuttingDown = true;
            SetStatus("Saliendo de la partida...");
            _ = _runner.Shutdown();
        }

        private async Task<(bool Ok, ShutdownReason Reason)> StartRunner(GameMode mode, string code, NetworkSceneInfo scene)
        {
            // Un NetworkRunner no se reutiliza tras apagarse: se crea uno por sesión.
            var runnerObject = new GameObject($"NetworkRunner ({mode})");
            DontDestroyOnLoad(runnerObject);

            _runner = runnerObject.AddComponent<NetworkRunner>();
            _runner.ProvideInput = true;
            _runner.AddCallbacks(this);

            var sceneManager = runnerObject.AddComponent<NetworkSceneManagerDefault>();
            // Con pool para los prefabs NetworkPoolable (enemigos)
            var objectProvider = runnerObject.AddComponent<PooledNetworkObjectProvider>();

            var args = new StartGameArgs
            {
                GameMode = mode,
                SessionName = code,
                PlayerCount = settings.maxPlayers,
                SceneManager = sceneManager,
                ObjectProvider = objectProvider,
                Scene = scene,
            };

            _isStarting = true;
            _isShuttingDown = false;
            StartGameResult result;
            try
            {
                result = await _runner.StartGame(args);
            }
            catch (Exception exception)
            {
                // Fallo de configuración (p. ej. NetworkProjectConfig): se vuelve al menú en vez de quedar colgado.
                Debug.LogException(exception);
                _isStarting = false;
                if (_runner != null)
                {
                    _ = _runner.Shutdown();
                }
                DisposeRunner();
                return (false, ShutdownReason.Error);
            }
            finally
            {
                _isStarting = false;
            }

            if (!result.Ok)
            {
                Debug.LogWarning($"[Launcher] StartGame {mode} '{code}' falló: {result.ShutdownReason} {result.ErrorMessage}");
                DisposeRunner();
            }
            return (result.Ok, result.ShutdownReason);
        }

        private void EnterSession(string code)
        {
            SessionCode = code;
            OnSessionCodeChanged?.Invoke(code);
            SetState(LauncherState.InSession);
            SetStatus(IsHost ? $"Partida creada. Código: {code}" : $"Conectado a {code}");
            Debug.Log($"[Launcher] En sesión {code} como {(IsHost ? "anfitrión" : "cliente")}. LocalPlayer={_runner.LocalPlayer}");
        }

        private void FailToMenu((bool Ok, ShutdownReason Reason) result)
        {
            SetState(LauncherState.Idle);
            SetStatus(DescribeReason(result.Reason, true));
        }

        private void DisposeRunner()
        {
            if (_runner != null)
            {
                _runner.RemoveCallbacks(this);
                if (_runner.gameObject != null)
                {
                    Destroy(_runner.gameObject);
                }
            }
            _runner = null;
        }

        private void ReturnToMenu(string message)
        {
            DisposeRunner();
            _isShuttingDown = false;
            SessionCode = null;
            OnSessionCodeChanged?.Invoke(null);
            SetState(LauncherState.Idle);
            SetStatus(message);

            var menuIndex = SceneUtility.GetBuildIndexByScenePath(settings.menuScenePath);
            if (menuIndex >= 0 && SceneManager.GetActiveScene().buildIndex != menuIndex)
            {
                SceneManager.LoadScene(menuIndex, LoadSceneMode.Single);
            }
        }

        private static string DescribeReason(ShutdownReason reason, bool whileConnecting)
        {
            switch (reason)
            {
                case ShutdownReason.Ok:
                    return whileConnecting ? "Conexión cancelada." : "Has salido de la partida.";
                case ShutdownReason.GameNotFound:
                    return "Sala no encontrada. Revisa el código.";
                case ShutdownReason.GameIsFull:
                    return "La sala está llena.";
                case ShutdownReason.GameClosed:
                    return "La sala está cerrada.";
                case ShutdownReason.MaxCcuReached:
                    return "Servidor de Photon lleno (límite de CCU). Prueba más tarde.";
                case ShutdownReason.PhotonCloudTimeout:
                case ShutdownReason.ConnectionTimeout:
                case ShutdownReason.OperationTimeout:
                    return "Tiempo de conexión agotado. Revisa tu internet.";
                case ShutdownReason.ConnectionRefused:
                    return "El anfitrión rechazó la conexión.";
                case ShutdownReason.DisconnectedByPluginLogic:
                    return "Desconectado: el anfitrión cerró la partida.";
                default:
                    return $"Desconectado ({reason}).";
            }
        }

        private void SetState(LauncherState state)
        {
            if (State == state)
            {
                return;
            }
            State = state;
            OnStateChanged?.Invoke(state);
        }

        private void SetStatus(string message)
        {
            StatusMessage = message;
            OnStatusMessageChanged?.Invoke(message);
        }

        // ---- INetworkRunnerCallbacks ----

        public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
        {
            var local = player == runner.LocalPlayer ? " (local)" : string.Empty;
            Debug.Log($"[Launcher] OnPlayerJoined {player}{local} en {runner.SessionInfo.Name} " +
                      $"[{(runner.IsServer ? "Host" : "Client")}] jugadores={runner.SessionInfo.PlayerCount}/{runner.SessionInfo.MaxPlayers}");
            OnPlayerJoinedSession?.Invoke(player);
        }

        public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
        {
            Debug.Log($"[Launcher] OnPlayerLeft {player} [{(runner.IsServer ? "Host" : "Client")}]");
            OnPlayerLeftSession?.Invoke(player);
        }

        public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
        {
            Debug.Log($"[Launcher] OnShutdown: {shutdownReason}");
            // Si falla al arrancar, ya lo gestiona CreateGame/JoinGame.
            if (_isStarting || runner != _runner)
            {
                return;
            }
            ReturnToMenu(DescribeReason(shutdownReason, false));
        }

        public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason)
        {
            Debug.Log($"[Launcher] OnDisconnectedFromServer: {reason}");
            if (!_isStarting && runner == _runner && !_isShuttingDown)
            {
                SetStatus("Desconectado del anfitrión.");
            }
        }

        public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason)
        {
            Debug.LogWarning($"[Launcher] OnConnectFailed: {reason}");
        }

        public void OnSceneLoadDone(NetworkRunner runner)
        {
            Debug.Log($"[Launcher] Escena de red cargada: {SceneManager.GetActiveScene().name} [{(runner.IsServer ? "Host" : "Client")}]");
        }

        public void OnConnectedToServer(NetworkRunner runner) { }
        public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
        public void OnInput(NetworkRunner runner, NetworkInput input) { }
        public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
        public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
        public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
#pragma warning disable CS0618 // obligatorio por la interfaz aunque Fusion lo marque obsoleto
        public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
#pragma warning restore CS0618
        public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList) { }
        public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
        public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
        public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ReadOnlySpan<byte> data) { }
        public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
        public void OnSceneLoadStart(NetworkRunner runner) { }
    }
}
