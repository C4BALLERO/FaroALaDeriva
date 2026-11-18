using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Player
{
    // Botones del jugador que viajan en el input de red.
    public enum PlayerButton
    {
        Jump = 0,
        Sprint = 1,
        // F2-06: acción principal (acción Attack, clic izquierdo). El host lo cuenta al pulsar (WasPressed por tick).
        // F3-07: lo lee solo PlayerCombat, que decide si el clic ataca (arma) o recolecta (PlayerGatherer).
        Gather = 2,
        // F2-08: acción Interactuar (E / botón norte del mando). La lee PlayerInteractor (flanco de subida por tick).
        Interact = 3,
    }

    // Input de un tick: lo rellena el jugador local en OnInput y lo lee la simulación con GetInput().
    public struct PlayerInputData : INetworkInput
    {
        public NetworkButtons Buttons;
        public Vector2 Move;     // x = derecha, y = delante (magnitud 0..1)
        public float ViewYaw;    // yaw de la vista (grados): el movimiento es relativo a ella
        // F2-04: ranura de barra rápida pedida en este tick (0 = sin cambio, 1..6 = ranura 0..5).
        // Valor absoluto (no un delta): si el host repite un input perdido, no avanza dos veces.
        public byte HotbarSlot;
    }
}
