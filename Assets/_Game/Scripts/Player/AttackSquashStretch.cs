using UnityEngine;

namespace FaroALaDeriva.Player
{
    // Rubber Hose (RH-06): aplasta y estira el modelo durante el golpe para dar anticipacion y recuperacion.
    // Solo visual y local, en la raiz del prefab visual (junto al Animator): lee el estado Attack de la capa UpperBody
    // y escala el hijo Model desde los pies (volumen constante). No cambia el clip (0,5 s, impacto al 45 %), ni
    // colisiones, ni la red: el dano lo decide la simulacion (PlayerAnimator.AttackImpactSeconds).
    [DisallowMultipleComponent]
    public class AttackSquashStretch : MonoBehaviour
    {
        [SerializeField] private Transform target;                     // Model (pivote a los pies)
        [SerializeField, Range(0f, 0.15f)] private float amount = 0.06f; // 0,06 = 6 % de alto
        [SerializeField] private string layerName = "UpperBody";
        [SerializeField] private string stateName = "Attack";

        // Tiempos normalizados del clip Guardafaro_Attack
        public const float SquashPeak = 0.32f;   // anticipacion: la herramienta arriba (la mano llega a lo mas alto al 34 %)
        public const float StretchPeak = 0.45f;  // impacto (PlayerAnimator.AttackImpactNormalizedTime)
        public const float ReboundPeak = 0.62f;  // recuperacion: pequeno rebote
        public const float Settle = 0.85f;

        private Animator _animator;
        private int _layer = -2;
        private int _stateHash;
        private Vector3 _baseScale = Vector3.one;
        private bool _ready;

        public Transform Target => target;
        public float Amount => amount;

        private void Awake() => Init();

        private void Init()
        {
            if (_ready) return;
            _animator = GetComponent<Animator>();
            if (target == null) target = transform.Find("Model");
            if (target != null) _baseScale = target.localScale;
            _stateHash = Animator.StringToHash(stateName);
            _ready = true;
        }

        private void OnDisable()
        {
            if (_ready && target != null) target.localScale = _baseScale;
        }

        private void LateUpdate() => Apply();

        // Publica para las herramientas de editor (capturas y verificacion, con el Animator movido a mano)
        public void Apply()
        {
            Init();
            if (target == null || _animator == null || _animator.runtimeAnimatorController == null) return;
            float k = amount * Curve(AttackTime());
            float y = 1f + k;
            float xz = 1f / Mathf.Sqrt(y);
            target.localScale = Vector3.Scale(_baseScale, new Vector3(xz, y, xz));
        }

        // Tiempo normalizado del golpe (0-1) o -1 si la capa no esta en Attack
        private float AttackTime()
        {
            if (_layer == -2) _layer = _animator.GetLayerIndex(layerName);
            if (_layer < 0 || !_animator.isInitialized) return -1f;
            if (_animator.IsInTransition(_layer))
            {
                var next = _animator.GetNextAnimatorStateInfo(_layer);
                if (next.shortNameHash == _stateHash) return Mathf.Clamp01(next.normalizedTime);
            }
            var cur = _animator.GetCurrentAnimatorStateInfo(_layer);
            return cur.shortNameHash == _stateHash ? Mathf.Clamp01(cur.normalizedTime) : -1f;
        }

        // -1 aplasta del todo, +1 estira del todo; 0 fuera del golpe
        public static float Curve(float t)
        {
            if (t <= 0f || t >= Settle) return 0f;
            if (t < SquashPeak) return -Mathf.SmoothStep(0f, 1f, t / SquashPeak);
            if (t < StretchPeak) return Mathf.Lerp(-1f, 1f, Mathf.SmoothStep(0f, 1f, (t - SquashPeak) / (StretchPeak - SquashPeak)));
            if (t < ReboundPeak) return Mathf.Lerp(1f, -0.35f, Mathf.SmoothStep(0f, 1f, (t - StretchPeak) / (ReboundPeak - StretchPeak)));
            return Mathf.Lerp(-0.35f, 0f, Mathf.SmoothStep(0f, 1f, (t - ReboundPeak) / (Settle - ReboundPeak)));
        }
    }
}
