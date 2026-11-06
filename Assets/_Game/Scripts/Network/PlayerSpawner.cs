using FaroALaDeriva.Lighthouse;
using FaroALaDeriva.Player;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Network
{
    // Host: crea el jugador de cada PlayerRef al entrar y lo quita al salir.
    // Vive en la escena de juego (objeto de red de escena). Cada jugador aparece en el punto del faro de su
    // hueco (LighthouseSpawnPoints), con la pose del faro en el tick actual y ya apoyado en la cubierta.
    public class PlayerSpawner : NetworkBehaviour, IPlayerJoined, IPlayerLeft
    {
        [SerializeField] private NetworkObject playerPrefab;

        [Tooltip("Puntos de aparición sobre la cubierta del faro (uno por hueco).")]
        [SerializeField] private LighthouseSpawnPoints spawnPoints;

        [SerializeField] private PlayerConfig settings;

        // Los jugadores que ya estaban al cargar la escena se crean en el primer tick:
        // así el faro (otro objeto de escena) ya ha hecho Spawned y su ancla de red es válida.
        private bool _initialSpawnDone;

        public override void Spawned()
        {
            if (HasStateAuthority && spawnPoints == null)
            {
                Debug.LogError("[Spawner] Falta asignar LighthouseSpawnPoints: los jugadores aparecerán en el spawner.", this);
            }
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority || _initialSpawnDone)
            {
                return;
            }
            _initialSpawnDone = true;
            foreach (var player in Runner.ActivePlayers)
            {
                SpawnPlayer(player);
            }
        }

        public void PlayerJoined(PlayerRef player)
        {
            // Antes del primer tick lo crea FixedUpdateNetwork junto con los demás.
            if (HasStateAuthority && _initialSpawnDone)
            {
                SpawnPlayer(player);
            }
        }

        public void PlayerLeft(PlayerRef player)
        {
            if (!HasStateAuthority)
            {
                return;
            }
            if (Runner.TryGetPlayerObject(player, out var playerObject) && playerObject != null)
            {
                Runner.Despawn(playerObject);
                Debug.Log($"[Spawner] Jugador {player} quitado.");
            }
        }

        private void SpawnPlayer(PlayerRef player)
        {
            if (Runner.TryGetPlayerObject(player, out var existing) && existing != null)
            {
                return;
            }

            var slot = FindFreeSlot(SlotCount);
            var hasPoints = spawnPoints != null;
            // Pose del punto con el faro en este tick: el primer tick del jugador hereda el movimiento desde aquí.
            var pose = hasPoints
                ? spawnPoints.GetSpawnPose(slot, Runner.Tick)
                : new Pose(transform.position, transform.rotation);
            var position = pose.position + Vector3.up * settings.spawnClearance;

            var playerObject = Runner.Spawn(playerPrefab, position, pose.rotation, player, (runner, obj) =>
            {
                obj.GetComponent<PlayerIdentity>().SlotIndex = slot;
                var movement = obj.GetComponent<PlayerMovement>();
                movement.SpawnPosition = position;
                if (!hasPoints)
                {
                    return;
                }
                movement.SpawnPointsId = spawnPoints.Id;
                // Apoyado en la cubierta desde el primer tick: sin caída ni tirón.
                obj.GetComponent<NetworkCharacterController>().Grounded = true;
                obj.GetComponent<PlayerPlatformRider>().SetInitialPlatform(spawnPoints.Floater);
            });
            Runner.SetPlayerObject(player, playerObject);
            Debug.Log($"[Spawner] Jugador {player} creado en hueco {slot} ({position:F2}, yaw {pose.rotation.eulerAngles.y:F0}) " +
                      $"tick={Runner.Tick.Raw}{(hasPoints ? " sobre el faro" : string.Empty)}.");
        }

        // Un hueco (color P1–P4) por variante visual.
        private int SlotCount => Mathf.Max(1, settings.visualVariants.Length);

        // Primer hueco libre entre los jugadores que ya tienen personaje.
        private int FindFreeSlot(int slotCount)
        {
            var used = new bool[slotCount];
            foreach (var other in Runner.ActivePlayers)
            {
                if (Runner.TryGetPlayerObject(other, out var obj) && obj != null
                    && obj.TryGetComponent<PlayerIdentity>(out var identity)
                    && identity.SlotIndex >= 0 && identity.SlotIndex < slotCount)
                {
                    used[identity.SlotIndex] = true;
                }
            }
            for (var i = 0; i < slotCount; i++)
            {
                if (!used[i])
                {
                    return i;
                }
            }
            return 0;
        }
    }
}
