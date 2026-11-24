using UnityEngine;

namespace FaroALaDeriva.UI
{
    // Vela en el mundo (F3-15): mueve la raíz del prefab visual Vela_Visual (local, sin red, sin root motion) y escribe
    // los parámetros de su Animator. La crea VelaGuide en cada instancia del juego con AddComponent sobre la copia del
    // prefab: el prefab de @personajes no lleva scripts y no se toca.
    // Solo visual: Update/LateUpdate, nunca estado de red.
    [DisallowMultipleComponent]
    public class VelaActor : MonoBehaviour
    {
        private static readonly int SpeedId = Animator.StringToHash("Speed");
        private static readonly int TalkingId = Animator.StringToHash("Talking");
        private static readonly int PointId = Animator.StringToHash("Point");
        private static readonly int HappyId = Animator.StringToHash("Happy");
        private static readonly int ScaredId = Animator.StringToHash("Scared");

        private const float GrowSeconds = 0.3f;
        private const float TurnDegreesPerSecond = 360f;

        private VelaTutorialConfig _config;
        private Animator _animator;
        private Light _light;
        private Transform _speechAnchor;
        private float _baseLightRange;
        private float _baseScale = 1f;

        private Transform _home;
        private bool _hasDestination;
        private Vector3 _destination;
        private bool _hasLookTarget;
        private Vector3 _lookTarget;
        private Transform _faceTarget;
        private Transform _follow;
        private float _speed;
        private float _grow;
        private bool _visible = true;

        public Transform SpeechAnchor => _speechAnchor != null ? _speechAnchor : transform;
        public bool IsTalking { get; private set; }
        public bool IsScared { get; private set; }
        public bool IsVisible => _visible;
        public bool IsAtDestination => (transform.position - CurrentTarget).sqrMagnitude <=
                                       _config.arriveDistance * _config.arriveDistance;
        public float CurrentSpeed => _speed;

        public void Setup(VelaTutorialConfig config, Transform home)
        {
            _config = config;
            _home = home;
            _animator = GetComponent<Animator>();
            _light = GetComponentInChildren<Light>(true);
            _speechAnchor = FindDeep(transform, "SpeechAnchor");
            _baseScale = config.scale;
            if (_light != null)
            {
                _baseLightRange = _light.range;
                _light.range = _baseLightRange * _baseScale;
            }
            transform.position = HomePosition();
            transform.localScale = Vector3.one * 0.001f;
            _grow = 0f;
        }

        public void SetHome(Transform home) => _home = home;

        // Vuelve a su sitio junto a la lámpara.
        public void ReturnHome()
        {
            _hasDestination = false;
            _hasLookTarget = false;
            _follow = null;
        }

        // Acompaña al jugador: flota junto a su hombro, a la derecha según la cámara (null = deja de acompañar).
        public void Follow(Transform target)
        {
            if (target != null)
            {
                _hasDestination = false;
            }
            _follow = target;
        }

        public bool HasDestination => _hasDestination;
        public bool IsFollowing => _follow != null && !_hasDestination;

        // Vuela hasta un punto y, al llegar, mira hacia lookAt.
        public void FlyTo(Vector3 destination, Vector3 lookAt)
        {
            _hasDestination = true;
            _destination = destination;
            _hasLookTarget = true;
            _lookTarget = lookAt;
        }

        // Desde donde está, se gira hacia el punto y lo señala.
        public void PointAt(Vector3 worldPoint)
        {
            _hasLookTarget = true;
            _lookTarget = worldPoint;
            FacePoint(worldPoint, true);
            TriggerSafe(PointId);
        }

        // Deja de mirar lo que señalaba (vuelve a mirar al jugador).
        public void ClearLook() => _hasLookTarget = false;

        // Al estar quieta y sin nada que señalar, mira hacia aquí (el jugador local).
        public void SetFaceTarget(Transform target) => _faceTarget = target;

        public void SetTalking(bool talking)
        {
            IsTalking = talking;
            if (_animator != null)
            {
                _animator.SetBool(TalkingId, talking);
            }
        }

        public void Happy() => TriggerSafe(HappyId);

        public void SetScared(bool scared)
        {
            IsScared = scared;
            if (_animator == null)
            {
                return;
            }
            _animator.SetBool(ScaredId, scared);
            if (scared)
            {
                // Asustada, Point y Happy no hacen nada: que no queden cargados (ficha de Vela).
                _animator.ResetTrigger(PointId);
                _animator.ResetTrigger(HappyId);
            }
        }

        // Aparece (crece) o se mete en la lámpara (encoge). Sin clip propio todavía: escala de la raíz en 0,3 s.
        public void SetVisible(bool visible) => _visible = visible;

        private void TriggerSafe(int id)
        {
            if (_animator != null && !IsScared)
            {
                _animator.SetTrigger(id);
            }
        }

        private Vector3 HomePosition()
        {
            if (_home == null)
            {
                return transform.position;
            }
            // Solo posición y giro de la lámpara: su escala no debe estirar el desplazamiento.
            return _home.position + _home.rotation * _config.homeOffset;
        }

        private Vector3 CurrentTarget => _hasDestination ? _destination : _follow != null ? FollowPosition() : HomePosition();

        private Vector3 FollowPosition()
        {
            var cam = Camera.main;
            var right = cam != null ? cam.transform.right : _follow.right;
            right.y = 0f;
            right = right.sqrMagnitude > 0.0001f ? right.normalized : Vector3.right;
            return _follow.position + Vector3.up * _config.followHeight + right * _config.followSide;
        }

        private void LateUpdate()
        {
            if (_config == null)
            {
                return;
            }
            var dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            // Moverse (la lámpara flota con el faro: el destino se recalcula cada frame)
            var before = transform.position;
            var target = CurrentTarget;
            var toTarget = target - before;
            var distance = toTarget.magnitude;
            Vector3 next;
            if (distance > 1.5f || _hasDestination)
            {
                // Acompañando no se queda atrás si el jugador corre
                var flySpeed = IsFollowing ? Mathf.Max(_config.flySpeed, distance * 2.5f) : _config.flySpeed;
                next = Vector3.MoveTowards(before, target, flySpeed * dt);
            }
            else
            {
                // En casa sigue a la lámpara sin "volar": el vaivén del faro no debe leerse como vuelo.
                next = Vector3.Lerp(before, target, 1f - Mathf.Exp(-12f * dt));
            }
            transform.position = next;
            var moved = (next - before).magnitude;
            var flying = distance > _config.arriveDistance && (distance > 0.35f || _hasDestination);
            var instant = flying ? moved / dt : 0f;
            _speed = Mathf.Lerp(_speed, instant, 1f - Mathf.Exp(-10f * dt));
            if (_speed < 0.1f && !flying)
            {
                _speed = 0f;
            }
            if (_animator != null)
            {
                _animator.SetFloat(SpeedId, _speed);
            }

            // Girarse: hacia donde va, hacia lo que señala o hacia el jugador
            if (flying && distance > 0.3f)
            {
                FacePoint(target, false);
            }
            else if (_hasLookTarget)
            {
                FacePoint(_lookTarget, false);
            }
            else if (_follow != null && Camera.main != null)
            {
                // Junto al jugador mira a la cámara: se le ven los ojos
                FacePoint(Camera.main.transform.position, false);
            }
            else if (_faceTarget != null)
            {
                FacePoint(_faceTarget.position + Vector3.up * 1.4f, false);
            }

            // Aparecer o esconderse en la lámpara
            _grow = Mathf.MoveTowards(_grow, _visible ? 1f : 0f, dt / GrowSeconds);
            var eased = _grow * _grow * (3f - 2f * _grow);
            transform.localScale = Vector3.one * Mathf.Max(0.001f, eased * _baseScale);

            // Su luz cuenta en el límite de 8: lejos de la cámara (o escondida) se apaga
            if (_light != null)
            {
                var cam = Camera.main;
                var far = cam != null && (cam.transform.position - transform.position).sqrMagnitude >
                    _config.lightCullDistance * _config.lightCullDistance;
                _light.enabled = !far && _grow > 0.05f;
            }
        }

        private void FacePoint(Vector3 point, bool instant)
        {
            var dir = point - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f)
            {
                return;
            }
            var wanted = Quaternion.LookRotation(dir.normalized, Vector3.up);
            transform.rotation = instant
                ? wanted
                : Quaternion.RotateTowards(transform.rotation, wanted, TurnDegreesPerSecond * Time.deltaTime);
        }

        private static Transform FindDeep(Transform parent, string name)
        {
            foreach (var child in parent.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == name)
                {
                    return child;
                }
            }
            return null;
        }
    }
}
