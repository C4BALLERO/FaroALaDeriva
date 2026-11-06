using System;
using System.Collections.Generic;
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
            _map.Disable();
            _registered = false;
        }

        void IBeforeUpdate.BeforeUpdate()
        {
            if (_registered && _jump.WasPressedThisFrame())
            {
                _jumpQueued = true;
            }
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
                input.Set(data);
                return;
            }
#endif

            data.Move = Vector2.ClampMagnitude(_move.ReadValue<Vector2>(), 1f);
            data.ViewYaw = GetViewYaw();
            data.Buttons.Set(PlayerButton.Jump, _jumpQueued || _jump.IsPressed());
            data.Buttons.Set(PlayerButton.Sprint, _sprint.IsPressed());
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
