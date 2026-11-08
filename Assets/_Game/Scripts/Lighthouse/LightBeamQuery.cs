using System.Collections.Generic;
using UnityEngine;

namespace FaroALaDeriva.Lighthouse
{
    // Algo que ilumina una zona y debilita a los ecos dentro (haz del faro F3-01; más adelante linterna, bengalas).
    // Contains se consulta en la simulación del host: debe ser determinista con el estado de red del tick.
    public interface ILightBeam
    {
        bool Contains(Vector3 point);
    }

    // Consulta "¿este punto está dentro de alguna luz?" para el combate (ecos: daño doble dentro del haz, GDD §5).
    // Hoy no hay haz (F3-01): sin luces registradas siempre devuelve false. El haz se registra en Spawned
    // (Register) y se quita en Despawned (Unregister); el combate no necesita cambiar.
    public static class LightBeamQuery
    {
        private static readonly List<ILightBeam> Beams = new List<ILightBeam>();

        // Solo depuración (CombatDebug.SetForceBeam): todo punto cuenta como iluminado.
        public static bool DebugForceInBeam;

        public static int Count => Beams.Count;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Beams.Clear();
            DebugForceInBeam = false;
        }

        public static void Register(ILightBeam beam)
        {
            if (beam != null && !Beams.Contains(beam))
            {
                Beams.Add(beam);
            }
        }

        public static void Unregister(ILightBeam beam)
        {
            Beams.Remove(beam);
        }

        public static bool IsInBeam(Vector3 point)
        {
            if (DebugForceInBeam)
            {
                return true;
            }
            for (var i = 0; i < Beams.Count; i++)
            {
                if (Beams[i] != null && Beams[i].Contains(point))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
