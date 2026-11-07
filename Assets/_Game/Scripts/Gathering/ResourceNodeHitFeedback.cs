using FaroALaDeriva.World.ResourceNodes;
using UnityEngine;

namespace FaroALaDeriva.Gathering
{
    // Solo visual y local: sacude el visual lleno de un nodo cuando recibe un golpe válido (F2-06).
    // Lo dispara ResourceNodeNetState en cada instancia al ver subir HitCount. Mueve el hijo Visual_Lleno,
    // no la raíz: la raíz de los restos flotantes la mueve FloatingDebrisMotion. Partículas y sonido: @audio.
    [DisallowMultipleComponent]
    public class ResourceNodeHitFeedback : MonoBehaviour
    {
        private Transform _target;
        private Vector3 _baseScale;
        private Quaternion _baseRotation;
        private float _elapsed;
        private float _duration;
        private float _scale;
        private float _angle;
        private float _frequency;

        // Añade el componente al nodo la primera vez y arranca la sacudida.
        public static void Play(ResourceNodeView node, GatheringConfig config)
        {
            if (node == null || node.FullVisual == null)
            {
                return;
            }
            if (!node.TryGetComponent<ResourceNodeHitFeedback>(out var feedback))
            {
                feedback = node.gameObject.AddComponent<ResourceNodeHitFeedback>();
                feedback.Bind(node.FullVisual.transform);
            }
            feedback.Restart(config);
        }

        private void Bind(Transform target)
        {
            _target = target;
            _baseScale = target.localScale;
            _baseRotation = target.localRotation;
            enabled = false;
        }

        private void Restart(GatheringConfig config)
        {
            _duration = config != null ? config.shakeDuration : 0.3f;
            _scale = config != null ? config.shakeScale : 0.08f;
            _angle = config != null ? config.shakeAngle : 5f;
            _frequency = config != null ? config.shakeFrequency : 18f;
            _elapsed = 0f;
            enabled = true;
        }

        private void Update()
        {
            if (_target == null)
            {
                enabled = false;
                return;
            }
            _elapsed += Time.deltaTime;
            var t = Mathf.Clamp01(_elapsed / _duration);
            if (t >= 1f)
            {
                Restore();
                return;
            }
            var fade = 1f - t;
            var punch = Mathf.Sin(t * Mathf.PI) * _scale;
            var wobble = Mathf.Sin(_elapsed * _frequency * 2f * Mathf.PI) * _angle * fade;
            _target.localScale = _baseScale * (1f + punch);
            _target.localRotation = _baseRotation * Quaternion.Euler(wobble, 0f, wobble * 0.6f);
        }

        private void Restore()
        {
            if (_target != null)
            {
                _target.localScale = _baseScale;
                _target.localRotation = _baseRotation;
            }
            enabled = false;
        }

        private void OnDisable()
        {
            if (_target != null)
            {
                _target.localScale = _baseScale;
                _target.localRotation = _baseRotation;
            }
        }
    }
}
