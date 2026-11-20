using System;
using System.Collections.Generic;
using FaroALaDeriva.Inventory;
using Fusion;
using Fusion.Sockets;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FaroALaDeriva.Player
{
    // Recoge el input local (Input System) y se lo entrega a Fusion en OnInput.
    // Solo actúa en el jugador con autoridad de input; la simulación lo lee con GetInput().
    public class PlayerInputProvider : NetworkBehaviour, IBeforeUpdate, INetworkRunnerCallbacks
    {
        [SerializeField] private InputActionAsset actions;
        [SerializeField] private PlayerConfig settings;

        [Tooltip("Mapa de acciones del jugador dentro del asset.")]
        [SerializeField] private string actionMapName = "Player";

        private InputActionMap _map;
        private InputAction _move;
        private InputAction _jump;
        private InputAction _sprint;
        private bool _registered;
        private bool _jumpQueued; // un toque corto entre dos ticks no se pierde

        // F2-06: golpe de recolección (acción Attack). El bit viaja mientras se mantiene una pulsación válida y, como
        // mínimo, MinGatherPulseTicks ticks: si se pierde el input de un tick, el host sigue viendo el flanco de subida.
        private const int MinGatherPulseTicks = 3;
        private InputAction _attack;
        private bool _gatherHeld;      // pulsación válida aún mantenida
        private int _gatherPulseTicks; // ticks que quedan con el bit puesto aunque ya se haya soltado
        private bool _cursorWasLocked; // estado del cursor en el cuadro anterior (filtra el clic que lo re-bloquea)

        // F2-08: Interactuar (E). Mismo esquema que el golpe: el bit viaja mientras se mantiene y, como mínimo,
        // InteractionConfig.minPulseTicks ticks tras pulsar; PlayerInteractor solo cuenta el flanco de subida.
        private InputAction _interact;
        private FaroALaDeriva.Interaction.PlayerInteractor _interactor;
        private bool _interactHeld;
        private int _interactPulseTicks;

        // F2-04: barra rápida (teclas 1–6, rueda, cruceta del mando con Previous/Next)
        private readonly InputAction[] _hotbarKeys = new InputAction[PlayerInventory.HotbarSize];
        private InputAction _hotbarScroll;
        private InputAction _hotbarPrevious;
        private InputAction _hotbarNext;
        private PlayerInventory _inventory;
        private int _hotbarKeyQueued = -1; // última tecla 1–6 pulsada entre dos ticks (-1 = ninguna)
        private int _hotbarStepsQueued;    // pasos de rueda / cruceta acumulados entre dos ticks

#if UNITY_EDITOR
        private float _nextAutoJumpTime;
        private int _waypointIndex;
        private float _waypointWaitUntil = -1f;
#endif

        public override void Spawned()
        {
            if (!HasInputAuthority)
            {
                return;
            }

            if (actions == null)
            {
                Debug.LogError("[PlayerInput] Falta asignar el InputActionAsset en PlayerInputProvider.", this);
                return;
            }

            _map = actions.FindActionMap(actionMapName, true);
            _move = _map.FindAction("Move", true);
            _jump = _map.FindAction("Jump", true);
            _sprint = _map.FindAction("Sprint", true);
            _attack = _map.FindAction("Attack", true);
            _interact = _map.FindAction("Interact", true);
            _interactor = GetComponent<FaroALaDeriva.Interaction.PlayerInteractor>();
            for (var i = 0; i < _hotbarKeys.Length; i++)
            {
                _hotbarKeys[i] = _map.FindAction($"Hotbar{i + 1}", true);
            }
            _hotbarScroll = _map.FindAction("HotbarScroll", true);
            _hotbarPrevious = _map.FindAction("Previous", true);
            _hotbarNext = _map.FindAction("Next", true);
            _inventory = GetComponent<PlayerInventory>();
            // Rueda por evento: cada muesca llega como "performed" aunque el valor se reinicie antes de Update
            _hotbarScroll.performed += OnHotbarScroll;
            _map.Enable();

            Runner.AddCallbacks(this);
            _registered = true;
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (!_registered)
            {
                return;
            }
            runner.RemoveCallbacks(this);
            _hotbarScroll.performed -= OnHotbarScroll;
            _map.Disable();
            _registered = false;
        }

        void IBeforeUpdate.BeforeUpdate()
        {
            if (!_registered)
            {
                return;
            }
            if (_jump.WasPressedThisFrame())
            {
                _jumpQueued = true;
            }
            QueueGatherInput();
            QueueInteractInput();
            QueueHotbarInput();
        }

        private void QueueInteractInput()
        {
            if (_interact.WasPressedThisFrame())
            {
                _interactHeld = true;
                _interactPulseTicks = InteractPulseTicks;
            }
            if (!_interact.IsPressed())
            {
                _interactHeld = false;
            }
        }

        private int InteractPulseTicks =>
            _interactor != null && _interactor.Config != null ? _interactor.Config.minPulseTicks : MinGatherPulseTicks;

        private bool ConsumeInteract()
        {
            var set = _interactHeld || _interactPulseTicks > 0;
            if (_interactPulseTicks > 0)
            {
                _interactPulseTicks--;
            }
            return set;
        }

        // Solo depuración (CraftingDebug.PressInteract): una pulsación de Interactuar por el input de red real.
        public void DebugQueueInteract()
        {
            _interactPulseTicks = InteractPulseTicks;
        }

        // Un clic de ratón solo golpea si el cursor ya estaba bloqueado en este cuadro y en el anterior: el clic que
        // re-bloquea el cursor tras Escape (ThirdPersonCamera, en Update antes o después de esto) no cuenta.
        // Mando y teclado (Enter) golpean siempre.
        private void QueueGatherInput()
        {
            var locked = Cursor.lockState == CursorLockMode.Locked;
            // F2-08: con una ventana abierta (UiCursor) ningún clic ni botón golpea
            if (FaroALaDeriva.Cameras.UiCursor.IsFree)
            {
                _gatherHeld = false;
                _cursorWasLocked = false;
                return;
            }
            if (_attack.WasPressedThisFrame())
            {
                var mouse = _attack.activeControl != null && _attack.activeControl.device is Mouse;
                if (!mouse || (locked && _cursorWasLocked))
                {
                    _gatherHeld = true;
                    _gatherPulseTicks = MinGatherPulseTicks;
                }
            }
            if (!_attack.IsPressed())
            {
                _gatherHeld = false;
            }
            _cursorWasLocked = locked;
        }

        // Bit Gather de este tick. Mantener pulsado no repite golpes: el host solo cuenta el flanco de subida.
        private bool ConsumeGather()
        {
            var set = _gatherHeld || _gatherPulseTicks > 0 || _debugGatherHeld;
            if (_gatherPulseTicks > 0)
            {
                _gatherPulseTicks--;
            }
            return set;
        }

        // Solo depuración (GatherDebug.Press): un golpe como si se hubiera pulsado y soltado Attack.
        public void DebugQueueGather()
        {
            _gatherPulseTicks = MinGatherPulseTicks;
        }

        // Solo depuración (CombatDebug.Hold, F3-08): mantiene Attack pulsado hasta que se suelte (linterna).
        private bool _debugGatherHeld;

        public void DebugHoldGather(bool held)
        {
            _debugGatherHeld = held;
        }

        // Solo depuración (BoatDebug, F3-10): sustituye el movimiento del teclado o mando (null = vuelve a ellos).
        private Vector2? _debugMove;

        public void DebugSetMove(Vector2? move)
        {
            _debugMove = move;
        }

        // Teclas 1–6 eligen ranura; rueda y cruceta avanzan o retroceden un paso por evento.
        private void QueueHotbarInput()
        {
            for (var i = 0; i < _hotbarKeys.Length; i++)
            {
                if (_hotbarKeys[i].WasPressedThisFrame())
                {
                    _hotbarKeyQueued = i;
                    _hotbarStepsQueued = 0;
                }
            }
            if (_hotbarNext.WasPressedThisFrame())
            {
                _hotbarStepsQueued++;
            }
            if (_hotbarPrevious.WasPressedThisFrame())
            {
                _hotbarStepsQueued--;
            }
        }

        // Rueda abajo (negativa) = siguiente ranura, salvo que la config lo invierta.
        private void OnHotbarScroll(InputAction.CallbackContext context)
        {
            var scroll = context.ReadValue<float>();
            if (scroll == 0f)
            {
                return;
            }
            var step = scroll < 0f ? 1 : -1;
            var config = _inventory != null ? _inventory.Config : null;
            _hotbarStepsQueued += config != null && config.invertScroll ? -step : step;
        }

        // Ranura pedida en este tick como valor absoluto (0 = sin cambio, 1..6 = ranura 0..5).
        // Los pasos de rueda se aplican sobre la ranura actual (predicha en este cliente).
        private byte ConsumeHotbarSlot()
        {
            var slot = _hotbarKeyQueued;
            if (_hotbarStepsQueued != 0 && _inventory != null && _inventory.IsReady)
            {
                var size = PlayerInventory.HotbarSize;
                var from = slot >= 0 ? slot : _inventory.SelectedSlot;
                slot = ((from + _hotbarStepsQueued) % size + size) % size;
            }
            _hotbarKeyQueued = -1;
            _hotbarStepsQueued = 0;
            return slot >= 0 ? (byte)(slot + 1) : (byte)0;
        }

        public void OnInput(NetworkRunner runner, NetworkInput input)
        {
            if (!_registered)
            {
                return;
            }

            var data = new PlayerInputData();

#if UNITY_EDITOR
            if (IsEditorAutoMoveActive())
            {
                FillEditorAutoMove(ref data);
                data.HotbarSlot = ConsumeHotbarSlot();
                data.Buttons.Set(PlayerButton.Gather, ConsumeGather());
                data.Buttons.Set(PlayerButton.Interact, ConsumeInteract());
                input.Set(data);
                return;
            }
#endif

            data.Move = Vector2.ClampMagnitude(_debugMove ?? _move.ReadValue<Vector2>(), 1f);
            data.ViewYaw = GetViewYaw();
            data.Buttons.Set(PlayerButton.Jump, _jumpQueued || _jump.IsPressed());
            data.Buttons.Set(PlayerButton.Sprint, _sprint.IsPressed());
            data.HotbarSlot = ConsumeHotbarSlot();
            data.Buttons.Set(PlayerButton.Gather, ConsumeGather());
            data.Buttons.Set(PlayerButton.Interact, ConsumeInteract());
            _jumpQueued = false;

            input.Set(data);
        }

        // Yaw de la cámara de seguimiento local; viaja en el input, así la predicción y el host
        // resimulan con el mismo yaw que vio el jugador en ese tick.
        private static float GetViewYaw()
        {
            var follow = FaroALaDeriva.Cameras.ThirdPersonCamera.Active;
            if (follow != null)
            {
                return follow.Yaw;
            }
            var cam = Camera.main;
            return cam != null ? cam.transform.eulerAngles.y : 0f;
        }

#if UNITY_EDITOR
        private bool IsEditorAutoMoveActive()
        {
            if (settings == null)
            {
                return false;
            }
            switch (settings.editorAutoMove)
            {
                case EditorAutoMoveMode.AllInstances:
                    return true;
                case EditorAutoMoveMode.MppmClonesOnly:
                    return FaroALaDeriva.Network.MppmJoinSessionCommand.IsVirtualInstance;
                default:
                    return false;
            }
        }

        private void FillEditorAutoMove(ref PlayerInputData data)
        {
            if (settings.editorAutoMovePattern == EditorAutoMovePattern.Waypoints)
            {
                FillEditorWaypoints(ref data);
                return;
            }
            FillEditorCircle(ref data);
        }

        // Recorre la ruta en bucle (relativa al mundo); al llegar a cada punto espera su tiempo.
        private void FillEditorWaypoints(ref PlayerInputData data)
        {
            const float arriveDistance = 0.6f;
            data.ViewYaw = 0f;
            var route = settings.editorAutoWaypoints;
            if (route == null || route.Length == 0)
            {
                return;
            }
            _waypointIndex %= route.Length;
            var waypoint = route[_waypointIndex];
            var position = transform.position;
            var toTarget = waypoint.position - new Vector2(position.x, position.z);
            if (toTarget.magnitude > arriveDistance && _waypointWaitUntil < 0f)
            {
                data.Move = toTarget.normalized;
                return;
            }
            if (_waypointWaitUntil < 0f)
            {
                _waypointWaitUntil = Time.time + waypoint.waitSeconds;
                Debug.Log($"[PlayerInput] Ruta de prueba: llega al punto {_waypointIndex} {waypoint.position} " +
                          $"(espera {waypoint.waitSeconds:F0} s).");
            }
            if (Time.time >= _waypointWaitUntil)
            {
                _waypointWaitUntil = -1f;
                _waypointIndex = (_waypointIndex + 1) % route.Length;
            }
        }

        // Camina en círculo (relativo al mundo) y salta cada cierto tiempo.
        private void FillEditorCircle(ref PlayerInputData data)
        {
            var angle = Time.time * settings.editorAutoMoveTurnsPerSecond * 2f * Mathf.PI;
            data.Move = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
            data.ViewYaw = 0f;

            var jump = false;
            if (settings.editorAutoJumpInterval > 0f && Time.time >= _nextAutoJumpTime)
            {
                jump = _nextAutoJumpTime > 0f;
                _nextAutoJumpTime = Time.time + settings.editorAutoJumpInterval;
            }
            data.Buttons.Set(PlayerButton.Jump, jump);
            data.Buttons.Set(PlayerButton.Sprint, settings.editorAutoSprint);
        }
#endif

        // ---- INetworkRunnerCallbacks (solo se usa OnInput) ----
        public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
        public void OnPlayerJoined(NetworkRunner runner, PlayerRef player) { }
        public void OnPlayerLeft(NetworkRunner runner, PlayerRef player) { }
        public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason) { }
        public void OnConnectedToServer(NetworkRunner runner) { }
        public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason) { }
        public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }
        public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason) { }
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
        public void OnSceneLoadDone(NetworkRunner runner) { }
        public void OnSceneLoadStart(NetworkRunner runner) { }
    }
}
