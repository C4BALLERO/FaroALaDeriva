using UnityEngine;

namespace FaroALaDeriva.World
{
    // Pose de un casco que flota en el mar de gameplay (faro, botes): función pura de la posición en el plano,
    // el rumbo y el instante de red. Sin estado: host y clientes calculan lo mismo en el mismo tick.
    // El casco promedia el mar en 5 puntos (centro, proa, popa, estribor, babor): sube y baja con la media y se
    // inclina con la pendiente.
    public static class SeaFloat
    {
        // Parámetros de flotación de un casco.
        public struct Hull
        {
            public float HalfLength;       // distancia del centro a proa/popa donde se mide el mar (m)
            public float HalfBeam;         // distancia del centro a cada costado donde se mide el mar (m)
            public float RestHeight;       // altura del pivote sobre el nivel del agua (m)
            public float HeaveResponse;    // cuánto sigue la subida/bajada del mar (0..1)
            public float TiltResponse;     // cuánto sigue la pendiente del mar (0..1)
            public float MaxTiltDegrees;   // límite de cabeceo y balanceo
        }

        // anchor: punto de reposo (su Y es el nivel de referencia). yawDegrees: rumbo. time: s de red.
        public static Pose Evaluate(Vector3 anchor, float yawDegrees, in Hull hull, double time)
        {
            var yaw = Quaternion.Euler(0f, yawDegrees, 0f);
            var lengthR = Mathf.Max(0.01f, hull.HalfLength);
            var beamR = Mathf.Max(0.01f, hull.HalfBeam);
            var forward = yaw * Vector3.forward * lengthR;
            var right = yaw * Vector3.right * beamR;
            var center = SeaWaves.Height(anchor.x, anchor.z, time);
            var front = SeaWaves.Height(anchor.x + forward.x, anchor.z + forward.z, time);
            var back = SeaWaves.Height(anchor.x - forward.x, anchor.z - forward.z, time);
            var starboard = SeaWaves.Height(anchor.x + right.x, anchor.z + right.z, time);
            var port = SeaWaves.Height(anchor.x - right.x, anchor.z - right.z, time);

            var heave = (center + front + back + starboard + port) * 0.2f * hull.HeaveResponse;
            var pitch = -Mathf.Atan2(front - back, 2f * lengthR) * Mathf.Rad2Deg * hull.TiltResponse;
            var roll = Mathf.Atan2(starboard - port, 2f * beamR) * Mathf.Rad2Deg * hull.TiltResponse;
            pitch = Mathf.Clamp(pitch, -hull.MaxTiltDegrees, hull.MaxTiltDegrees);
            roll = Mathf.Clamp(roll, -hull.MaxTiltDegrees, hull.MaxTiltDegrees);

            var position = anchor + Vector3.up * (hull.RestHeight + heave);
            var rotation = yaw * Quaternion.AngleAxis(pitch, Vector3.right) * Quaternion.AngleAxis(roll, Vector3.forward);
            return new Pose(position, rotation);
        }
    }
}
