using FaroALaDeriva.World;
using UnityEngine;

namespace FaroALaDeriva.Boat
{
    // Dónde queda un jugador al bajar del bote (F3-10). Solo host, en la simulación (pose del tick).
    // 1) Tierra o cubierta: prueba puntos en anillos alrededor del asiento (de cerca a lejos; primero los costados)
    //    con un rayo hacia abajo. Vale si el suelo está por encima del mar, no es muy inclinado y la cápsula del
    //    jugador cabe (no choca con paredes, la torre ni la barrera invisible del faro).
    // 2) Si no hay tierra cerca: al agua junto al costado, a la profundidad de flotación (queda nadando).
    public static class BoatExitFinder
    {
        public readonly struct Result
        {
            public readonly Vector3 Position;
            public readonly float Yaw;
            public readonly bool OnGround;

            public Result(Vector3 position, float yaw, bool onGround)
            {
                Position = position;
                Yaw = yaw;
                OnGround = onGround;
            }
        }

        // Separación sobre el suelo al aparecer (como PlayerConfig.spawnClearance) y holgura de la cápsula.
        private const float GroundClearance = 0.03f;
        private const float CapsuleSkin = 0.02f;
        private const int MaxOverlaps = 16;
        private static readonly Collider[] s_overlaps = new Collider[MaxOverlaps];

        public static Result Find(RowBoat boat, Pose seat, BoatConfig c, PhysicsScene scene, double seaTime,
                                  float playerRadius, float playerHeight, float swimFloatDepth,
                                  Collider self)
        {
            var boatYaw = boat.transform.eulerAngles.y;
            var directions = Mathf.Max(4, c.exitDirections);
            var step = 360f / directions;
            var probeLength = c.exitProbeHeight + c.exitProbeDepth;

            if (c.exitDistances != null)
            {
                foreach (var distance in c.exitDistances)
                {
                    for (var k = 0; k < directions; k++)
                    {
                        // Orden: estribor y babor; después se abre hacia popa y proa a pasos de 'step'.
                        var j = k / 2;
                        var offset = j == 0 ? 0f : ((j + 1) / 2) * step * (j % 2 == 1 ? 1f : -1f);
                        var angle = boatYaw + (k % 2 == 0 ? 90f : -90f) + offset;
                        var direction = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                        var candidate = seat.position + direction * distance;
                        var origin = new Vector3(candidate.x, seat.position.y + c.exitProbeHeight, candidate.z);
                        if (!scene.Raycast(origin, Vector3.down, out var hit, probeLength, c.exitGroundMask,
                                QueryTriggerInteraction.Ignore))
                        {
                            continue;
                        }
                        if (hit.collider is CharacterController || hit.collider.GetComponentInParent<RowBoat>() != null)
                        {
                            continue;
                        }
                        if (hit.normal.y < c.exitMinNormalY)
                        {
                            continue;
                        }
                        var sea = SeaWaves.Height(hit.point.x, hit.point.z, seaTime);
                        if (hit.point.y < sea + c.exitMinAboveSea)
                        {
                            continue;
                        }
                        var foot = hit.point + Vector3.up * GroundClearance;
                        if (!CapsuleFree(scene, foot, playerRadius, playerHeight, self))
                        {
                            continue;
                        }
                        // Mira hacia fuera del bote (hacia donde baja).
                        return new Result(foot, Quaternion.LookRotation(direction).eulerAngles.y, true);
                    }
                }
            }

            // Agua: costado de estribor, babor, popa y proa.
            Result fallback = default;
            for (var k = 0; k < 4; k++)
            {
                var angle = boatYaw + (k == 0 ? 90f : k == 1 ? -90f : k == 2 ? 180f : 0f);
                var direction = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                var point = seat.position + direction * c.waterExitDistance;
                point.y = SeaWaves.Height(point.x, point.z, seaTime) - swimFloatDepth;
                var result = new Result(point, Quaternion.LookRotation(direction).eulerAngles.y, false);
                if (k == 0)
                {
                    fallback = result;
                }
                if (CapsuleFree(scene, point, playerRadius, playerHeight, self))
                {
                    return result;
                }
            }
            return fallback;
        }

        // ¿Cabe la cápsula del jugador con los pies en 'foot'? Ignora su propio collider y los botes; cuenta todas las
        // capas sólidas (también la barrera invisible del faro) y a los demás jugadores, para no bajar encima de un
        // compañero que acaba de bajar.
        private static bool CapsuleFree(PhysicsScene scene, Vector3 foot, float radius, float height, Collider self)
        {
            var r = Mathf.Max(0.05f, radius - CapsuleSkin);
            var bottom = foot + Vector3.up * (radius + CapsuleSkin);
            var top = foot + Vector3.up * Mathf.Max(radius + CapsuleSkin, height - radius);
            var count = scene.OverlapCapsule(bottom, top, r, s_overlaps, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
            {
                var other = s_overlaps[i];
                if (other == self || other.GetComponentInParent<RowBoat>() != null)
                {
                    continue;
                }
                return false;
            }
            return true;
        }
    }
}
