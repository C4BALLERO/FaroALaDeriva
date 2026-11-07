using UnityEngine;

namespace FaroALaDeriva.World.ResourceNodes
{
    // Solo visual y local: los restos flotantes suben, bajan y se inclinan con las olas (SeaWaves.Height)
    // alrededor de su posición de colocación. Sin física ni red: el host valida con RestHitPosition.
    [DisallowMultipleComponent]
    public class FloatingDebrisMotion : MonoBehaviour
    {
        [Tooltip("Cuánto se hunde el pivote bajo la superficie (m).")]
        [SerializeField] private float draft = 0.04f;
        [Tooltip("Separación de las muestras para la inclinación (m).")]
        [SerializeField] private float sampleSpacing = 0.8f;
        [Tooltip("Fracción de la pendiente del agua que sigue (0 = siempre horizontal).")]
        [Range(0f, 1f)] [SerializeField] private float tiltFollow = 0.8f;
        [Tooltip("Deriva lenta en círculo alrededor del punto de colocación (m).")]
        [SerializeField] private float driftRadius = 0.25f;
        [Tooltip("Vueltas por segundo de la deriva.")]
        [SerializeField] private float driftSpeed = 0.03f;
        [Tooltip("Vaivén de giro (grados).")]
        [SerializeField] private float yawSway = 6f;
        [Tooltip("Más lejos que esto de la cámara no se actualiza (m).")]
        [SerializeField] private float updateDistance = 90f;

        private Vector3 _restPosition;
        private Quaternion _restRotation;
        private float _phase;
        private bool _hasRest;

        // Toma la pose actual como reposo; phase desfasa unos restos de otros (determinista por NodeId).
        public void SetRest(float phase)
        {
            _restPosition = transform.position;
            _restRotation = transform.rotation;
            _phase = phase;
            _hasRest = true;
            Apply(SeaTime());
        }

        private void LateUpdate()
        {
            if (!_hasRest)
            {
                SetRest(0f);
            }
            var cam = Camera.main;
            if (cam != null && (cam.transform.position - _restPosition).sqrMagnitude > updateDistance * updateDistance)
            {
                return;
            }
            Apply(SeaTime());
        }

        // El mismo reloj con el que se dibuja el agua (tiempo de red si hay sesión; si no, _Time.y del shader).
        private static double SeaTime()
        {
            return SeaWaves.HasShaderTime ? SeaWaves.ShaderTime : Time.timeSinceLevelLoad;
        }

        private void Apply(double seaTime)
        {
            var t = (float)seaTime;
            var angle = (t * driftSpeed + _phase) * Mathf.PI * 2f;
            var p = _restPosition + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * driftRadius;
            var s = sampleSpacing;
            var h = SeaWaves.Height(p.x, p.z, seaTime);
            var hx = SeaWaves.Height(p.x + s, p.z, seaTime) - SeaWaves.Height(p.x - s, p.z, seaTime);
            var hz = SeaWaves.Height(p.x, p.z + s, seaTime) - SeaWaves.Height(p.x, p.z - s, seaTime);
            var normal = new Vector3(-hx * tiltFollow, 2f * s, -hz * tiltFollow).normalized;
            var yaw = Quaternion.Euler(0f, Mathf.Sin(angle * 1.7f) * yawSway, 0f);
            transform.SetPositionAndRotation(new Vector3(p.x, h - draft, p.z),
                Quaternion.FromToRotation(Vector3.up, normal) * yaw * _restRotation);
        }
    }
}
