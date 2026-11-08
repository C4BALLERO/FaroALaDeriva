using UnityEngine;
using UnityEngine.AI;

namespace FaroALaDeriva.Enemies
{
    // Movimiento por NavMesh sin NavMeshAgent (solo host, llamado desde FixedUpdateNetwork).
    // Calcula rutas con NavMesh.CalculatePath, sigue sus esquinas y se desliza por el borde de la NavMesh
    // con NavMesh.Raycast: nunca sale de la isla (ni al agua) aunque le empujen sus compañeros.
    public sealed class EnemyNavigator
    {
        private const int MaxCorners = 16;
        private const float CornerReach = 0.2f;

        // Se crea al primer uso: Unity no deja crear NavMeshPath en inicializadores de MonoBehaviour
        private NavMeshPath _path;
        private readonly Vector3[] _corners = new Vector3[MaxCorners];
        private int _cornerCount;
        private int _cornerIndex;
        private Vector3 _destination;
        private bool _hasDestination;
        private float _nextRepathTime;

        // Velocidad horizontal actual (m/s).
        public Vector3 Velocity { get; private set; }
        public bool HasDestination => _hasDestination;
        public Vector3 Destination => _destination;

        // Distancia horizontal que queda hasta el destino (por la ruta).
        public float RemainingDistance(Vector3 position)
        {
            if (!_hasDestination || _cornerCount == 0)
            {
                return 0f;
            }
            var total = 0f;
            var from = position;
            for (var i = _cornerIndex; i < _cornerCount; i++)
            {
                total += Flat(_corners[i] - from).magnitude;
                from = _corners[i];
            }
            return total;
        }

        public void Reset()
        {
            Stop();
            Velocity = Vector3.zero;
        }

        public void Stop()
        {
            _hasDestination = false;
            _cornerCount = 0;
            _cornerIndex = 0;
        }

        // Suma velocidad horizontal (empuje de un golpe). Se frena con la aceleración normal en los ticks siguientes
        // y Step lo mantiene sobre la NavMesh.
        public void AddVelocity(Vector3 velocity)
        {
            velocity.y = 0f;
            Velocity += velocity;
        }

        // Pide ir a destination. Si ya hay ruta a un punto parecido, solo recalcula cada repathInterval.
        // Devuelve false si no hay ruta posible (destino fuera de la NavMesh de esta isla).
        public bool SetDestination(Vector3 position, Vector3 destination, float time, float repathInterval, bool force = false)
        {
            if (!force && _hasDestination && time < _nextRepathTime && (destination - _destination).sqrMagnitude < 0.09f)
            {
                return true;
            }
            _nextRepathTime = time + repathInterval;

            if (!IslandNavMesh.Sample(position, 1.5f, out var from) || !IslandNavMesh.Sample(destination, 2f, out var to))
            {
                Stop();
                return false;
            }
            if (_path == null) _path = new NavMeshPath();
            if (!NavMesh.CalculatePath(from, to, IslandNavMesh.Filter, _path) || _path.status == NavMeshPathStatus.PathInvalid)
            {
                Stop();
                return false;
            }
            _cornerCount = _path.GetCornersNonAlloc(_corners);
            _cornerIndex = _cornerCount > 1 ? 1 : 0; // la primera esquina es el origen
            _destination = destination;
            _hasDestination = _cornerCount > 0;
            return _hasDestination;
        }

        // Avanza un tick. push = empuje horizontal extra (separación del grupo). Devuelve la nueva posición
        // (sobre la NavMesh).
        public Vector3 Step(Vector3 position, float speed, float stopDistance, Vector3 push, float acceleration, float dt)
        {
            var desired = Vector3.zero;
            if (_hasDestination)
            {
                while (_cornerIndex < _cornerCount - 1 && Flat(_corners[_cornerIndex] - position).sqrMagnitude < CornerReach * CornerReach)
                {
                    _cornerIndex++;
                }
                var remaining = RemainingDistance(position);
                if (remaining > stopDistance)
                {
                    var toCorner = Flat(_corners[_cornerIndex] - position);
                    if (toCorner.sqrMagnitude > 0.0001f)
                    {
                        // Frena al acercarse al final para no pasarse
                        var brake = Mathf.Clamp01((remaining - stopDistance) / 0.6f);
                        desired = toCorner.normalized * (speed * Mathf.Max(0.25f, brake));
                    }
                }
            }
            desired += Flat(push);
            if (desired.sqrMagnitude > speed * speed && speed > 0f)
            {
                desired = desired.normalized * speed;
            }
            Velocity = Vector3.MoveTowards(Velocity, desired, acceleration * dt);

            var move = Velocity * dt;
            if (move.sqrMagnitude < 1e-8f)
            {
                return position;
            }
            var target = position + move;
            if (NavMesh.Raycast(position, target, out var hit, IslandNavMesh.Filter))
            {
                // Borde de la NavMesh (orilla, roca, palmera): se desliza a lo largo del borde
                var normal = Flat(hit.normal).normalized;
                var slide = move - normal * Vector3.Dot(move, normal);
                Velocity -= normal * Vector3.Dot(Velocity, normal);
                target = position + slide;
                if (NavMesh.Raycast(position, target, out hit, IslandNavMesh.Filter))
                {
                    target = hit.position;
                }
            }
            if (!IslandNavMesh.Sample(target, 0.6f, out var onMesh))
            {
                Velocity = Vector3.zero;
                return position;
            }
            return onMesh;
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
