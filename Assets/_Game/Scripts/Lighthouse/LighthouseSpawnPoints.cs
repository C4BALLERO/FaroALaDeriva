using FaroALaDeriva.World;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Lighthouse
{
    // Puntos de aparición de los jugadores sobre la cubierta del faro (uno por hueco P1–P4).
    // Los puntos son hijos del faro: su pose se obtiene de la pose del faro en un tick (LighthouseFloat),
    // así el spawn y el reset por caída caen sobre la cubierta aunque el faro suba, baje y se balancee.
    // Sin estado de red propio: es NetworkBehaviour para que los jugadores lo guarden como NetworkBehaviourId.
    [RequireComponent(typeof(LighthouseFloat))]
    public class LighthouseSpawnPoints : NetworkBehaviour, ISpawnPointProvider
    {
        [Tooltip("Puntos sobre la cubierta, hijos del faro, en orden de hueco (P1 Rojo, P2 Verde, P3 Violeta, P4 Hueso). " +
                 "Su eje Z (azul) marca hacia dónde mira el jugador al aparecer.")]
        [SerializeField] private Transform[] points = new Transform[0];

        private LighthouseFloat _floater;
        private Pose[] _localPoses;

        // Plataforma móvil sobre la que están los puntos.
        public LighthouseFloat Floater => _floater;

        public int SpawnPointCount => _localPoses != null ? _localPoses.Length : 0;

        private void Awake()
        {
            _floater = GetComponent<LighthouseFloat>();
            CacheLocalPoses();
        }

        // Pose de cada punto relativa al faro (relación rígida: vale con el faro en cualquier pose).
        private void CacheLocalPoses()
        {
            var count = 0;
            foreach (var point in points)
            {
                if (point != null)
                {
                    count++;
                }
            }
            if (count == 0)
            {
                Debug.LogWarning("[SpawnPoints] El faro no tiene puntos de aparición: se usa el centro del faro.", this);
                _localPoses = new[] { new Pose(Vector3.zero, Quaternion.identity) };
                return;
            }

            _localPoses = new Pose[count];
            var inverse = Quaternion.Inverse(transform.rotation);
            var i = 0;
            foreach (var point in points)
            {
                if (point == null)
                {
                    continue;
                }
                _localPoses[i++] = new Pose(transform.InverseTransformPoint(point.position), inverse * point.rotation);
            }
        }

        public Pose GetSpawnPose(int index, int tick)
        {
            var local = _localPoses[Mathf.Abs(index) % _localPoses.Length];
            var faro = _floater.EvaluatePoseAtTick(tick);
            var position = faro.position + faro.rotation * local.position;
            var yaw = (faro.rotation * local.rotation).eulerAngles.y;
            return new Pose(position, Quaternion.Euler(0f, yaw, 0f));
        }
    }
}
