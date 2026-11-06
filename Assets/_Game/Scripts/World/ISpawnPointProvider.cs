using UnityEngine;

namespace FaroALaDeriva.World
{
    // Puntos de aparición que pueden moverse con la simulación de red (faro, en el futuro botes):
    // su pose en el mundo depende del tick y se calcula igual en host y clientes.
    public interface ISpawnPointProvider
    {
        // Número de puntos (uno por hueco de jugador).
        int SpawnPointCount { get; }

        // Pose en el mundo del punto 'index' (se reparte en módulo) en el tick 'tick'.
        // La rotación solo lleva yaw: la cápsula del jugador va siempre vertical.
        Pose GetSpawnPose(int index, int tick);
    }
}
