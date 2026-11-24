using UnityEngine;

namespace FaroALaDeriva.Player
{
    // Asiento que ocupa el jugador (F3-10: bote de remos; F4-02: timón del faro, PlayerHelmsman). Puede haber varios en
    // el jugador: manda el primero que dé pose.
    // Mientras TryGetSeatPose devuelva true, PlayerMovement no camina ni nada: coloca al jugador en esa pose en
    // cada tick de simulación. Debe ser determinista con el estado de red del tick (host y cliente dueño).
    public interface IPlayerSeat
    {
        bool TryGetSeatPose(out Pose pose);
    }
}
