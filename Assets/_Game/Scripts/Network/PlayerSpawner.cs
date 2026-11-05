using FaroALaDeriva.Player;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Network
{
    // Host: crea el jugador de cada PlayerRef al entrar y lo quita al salir.
    // Vive en la escena de juego (objeto de red de escena); el spawn definitivo en el faro es F1-07.
    public class PlayerSpawner : NetworkBehaviour, IPlayerJoined, IPlayerLeft
    {
        [SerializeField] private NetworkObject playerPrefab;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private PlayerConfig settings;

        public override void Spawned()
        {
            if (!HasStateAuthority)
            {
                return;
            }
            // El host ya estaba en la sesión antes de cargar la escena: se crean los que falten.
            foreach (var player in Runner.ActivePlayers)
            {
                SpawnPlayer(player);
            }
        }

        public void PlayerJoined(PlayerRef player)
        {
            if (HasStateAuthority)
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

            var slotCount = SlotCount;
            var slot = FindFreeSlot(slotCount);
            var origin = spawnPoint != null ? spawnPoint.position : transform.position;
            var facing = spawnPoint != null ? spawnPoint.rotation : Quaternion.identity;
            // Reparto en círculo alrededor del punto, un hueco por jugador.
            var offset = Quaternion.Euler(0f, slot * (360f / slotCount), 0f) * Vector3.right * settings.spawnRingRadius;
            var position = origin + offset + Vector3.up * settings.spawnHeight;

            var playerObject = Runner.Spawn(playerPrefab, position, facing, player, (runner, obj) =>
            {
                obj.GetComponent<PlayerVisual>().SlotIndex = slot;
                obj.GetComponent<PlayerMovement>().SpawnPosition = position;
            });
            Runner.SetPlayerObject(player, playerObject);
            Debug.Log($"[Spawner] Jugador {player} creado en hueco {slot} ({position:F1}).");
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
                    && obj.TryGetComponent<PlayerVisual>(out var visual)
                    && visual.SlotIndex >= 0 && visual.SlotIndex < slotCount)
                {
                    used[visual.SlotIndex] = true;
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
