using UnityEngine;

namespace FaroALaDeriva.World
{
    // Superficie que se mueve con la simulación de red (faro, botes) y cuyo movimiento entre dos instantes
    // se puede calcular de forma determinista. Los jugadores que estén encima heredan ese movimiento.
    public interface IMovingPlatform
    {
        // Dónde acaba un punto del mundo pegado a la plataforma si esta pasa del tick 'fromTick' al 'toTick'
        // (simulación).
        Vector3 MovePoint(Vector3 worldPoint, int fromTick, int toTick);

        // Igual, entre dos instantes de red en segundos (visual: p. ej. de RemoteRenderTime a LocalRenderTime).
        Vector3 MovePointAtTime(Vector3 worldPoint, double fromTime, double toTime);
    }
}
