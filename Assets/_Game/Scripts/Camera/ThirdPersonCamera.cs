using FaroALaDeriva.Player;
using FaroALaDeriva.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FaroALaDeriva.Cameras
{
    // Cámara en 3ª persona, solo local y solo visual: sigue al jugador propio (PlayerCameraTarget.Local),
    // orbita con ratón / stick derecho y no atraviesa la geometría. Nunca toca la simulación de red:
    // el yaw que expone lo lee PlayerInputProvider para enviarlo como input.
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(UnityEngine.Camera))]
    public class ThirdPersonCamera : MonoBehaviour
    {
        [SerializeField] private CameraConfig config;
        [SerializeField] private InputActionAsset actions;

        [Tooltip("Mapa de acciones del jugador dentro del asset.")]
        [SerializeField] private string actionMapName = "Player";

        [Tooltip("Acción de mirar (ratón y stick derecho).")]
        [SerializeField] private string lookActionName = "Look";

        // Cámara de seguimiento activa en esta instancia (una por escena de juego).
        public static ThirdPersonCamera Active { get; private set; }

        // Yaw de la vista en grados: el movimiento del jugador es relativo a él.
        public float Yaw => _yaw;
        public Transform Target => _target != null ? _target.transform : null;

        private const int MaxHits = 16;
        private readonly RaycastHit[] _hits = new RaycastHit[MaxHits];

        private InputAction _look;
        private PlayerCameraTarget _target;
        private float _yaw;
        private float _pitch;
        private float _currentDistance;
        private Vector3 _smoothedPivot;
        private Vector3 _pivotVelocity;
        private bool _cursorReleased;
        private bool _uiHeldCursor; // una ventana (UiCursor) tenía el cursor libre en el cuadro anterior

        private void OnEnable()
        {
            if (Active != null && Active != this)
            {
                Debug.LogWarning("[Camera] Hay más de una ThirdPersonCamera activa; se usa la última.", this);
            }
            Active = this;

            // Antes del spawn se conserva la vista colocada en la escena.
            var euler = transform.eulerAngles;
            _yaw = euler.y;
            _pitch = NormalizeAngle(euler.x);

            if (actions != null)
            {
                _look = actions.FindActionMap(actionMapName, true).FindAction(lookActionName, false);
                _look?.Enable();
            }
            if (_look == null)
            {
                Debug.LogWarning($"[Camera] No se encontró la acción '{lookActionName}': la cámara no orbitará.", this);
            }
        }

        private void OnDisable()
        {
            if (Active == this)
            {
                Active = null;
            }
            // Al reactivarse vuelve a engancharse (y a bloquear el cursor).
            _target = null;
            SetCursorLocked(false);
        }

        private void Update()
        {
            HandleCursor();
        }

        private void LateUpdate()
        {
            var local = PlayerCameraTarget.Local;
            if (local != _target)
            {
                Attach(local);
            }
            if (_target == null || config == null)
            {
                return;
            }

            ReadLook();
            UpdateTransform(Time.deltaTime, false);
        }

        private void Attach(PlayerCameraTarget target)
        {
            _target = target;
            if (target == null)
            {
                Debug.Log("[Camera] Sin jugador local: la cámara se queda quieta.");
                SetCursorLocked(false);
                return;
            }

            // Detrás del jugador, con la inclinación inicial y sin suavizado en el primer cuadro.
            _yaw = target.transform.eulerAngles.y;
            _pitch = config != null ? config.initialPitch : _pitch;
            _currentDistance = config != null ? config.distance : 0f;
            _pivotVelocity = Vector3.zero;
            _cursorReleased = false;
            UpdateTransform(0f, true);
            SetCursorLocked(true);

            var visual = target.GetComponent<PlayerVisual>();
            var model = visual != null && visual.Model != null ? visual.Model.name : "-";
            Debug.Log($"[Camera] Siguiendo al jugador local {target.Object.InputAuthority} ({model}).");
        }

        // Escape libera el cursor; un clic en el juego lo vuelve a bloquear.
        // F2-08: mientras una ventana pida el cursor libre (UiCursor) se deja libre y el clic no lo bloquea;
        // al cerrarse la última ventana se vuelve a bloquear.
        private void HandleCursor()
        {
            if (_target == null)
            {
                return;
            }
            if (UiCursor.IsFree)
            {
                if (Cursor.lockState != CursorLockMode.None)
                {
                    SetCursorLocked(false);
                }
                _uiHeldCursor = true;
                return;
            }
            if (_uiHeldCursor)
            {
                _uiHeldCursor = false;
                _cursorReleased = false;
                SetCursorLocked(true);
                return;
            }
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                _cursorReleased = true;
                SetCursorLocked(false);
            }
            else if (_cursorReleased && mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                _cursorReleased = false;
                SetCursorLocked(true);
            }
        }

        private static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private void ReadLook()
        {
            if (_look == null)
            {
                return;
            }
            var delta = _look.ReadValue<Vector2>();
            if (delta == Vector2.zero)
            {
                return;
            }

            var device = _look.activeControl?.device;
            if (device is Gamepad || device is Joystick)
            {
                // Stick: velocidad angular.
                delta *= config.gamepadSensitivity * Time.deltaTime;
            }
            else
            {
                // Ratón: solo con el cursor bloqueado (si no, se está usando para otra cosa).
                if (Cursor.lockState != CursorLockMode.Locked)
                {
                    return;
                }
                delta *= config.mouseSensitivity;
            }

            _yaw = Mathf.Repeat(_yaw + delta.x, 360f);
            var vertical = config.invertY ? delta.y : -delta.y;
            _pitch = Mathf.Clamp(_pitch + vertical, config.minPitch, config.maxPitch);
        }

        private void UpdateTransform(float deltaTime, bool snap)
        {
            var rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            var pivotGoal = _target.transform.position + config.pivotOffset;

            if (snap || config.followSmoothTime <= 0f)
            {
                _smoothedPivot = pivotGoal;
                _pivotVelocity = Vector3.zero;
            }
            else
            {
                _smoothedPivot = Vector3.SmoothDamp(_smoothedPivot, pivotGoal, ref _pivotVelocity, config.followSmoothTime, Mathf.Infinity, deltaTime);
            }

            // Hombro: primero de lado (sin meterse en una pared), luego hacia atrás.
            var right = rotation * Vector3.right;
            var lookPoint = _smoothedPivot + right * CastLimit(_smoothedPivot, right, config.shoulderOffset);

            // Posición deseada detrás del hombro, sin bajar del mar; la colisión se comprueba
            // ya con esa altura para no meter la cámara en geometría de arriba.
            var back = -(rotation * Vector3.forward);
            var desired = lookPoint + back * config.distance;
            var minHeight = MinHeightAt(desired);
            if (desired.y < minHeight)
            {
                desired.y = minHeight;
            }
            var offset = desired - lookPoint;
            var maxDistance = offset.magnitude;
            var direction = maxDistance > 0.0001f ? offset / maxDistance : back;

            var allowed = CastLimit(lookPoint, direction, maxDistance);
            // Distancia mínima (no meterse en la cabeza) solo si un rayo fino llega hasta ahí: si no, con la
            // espalda contra un muro delgado (torre del faro, F1-06) la cámara acababa dentro del muro.
            var minimum = Mathf.Min(config.minDistance, maxDistance);
            if (allowed < minimum && RayIsClear(lookPoint, direction, minimum + config.collisionRadius))
            {
                allowed = minimum;
            }

            // Acercarse es inmediato (no atravesar); alejarse, suave.
            if (snap || allowed < _currentDistance)
            {
                _currentDistance = allowed;
            }
            else
            {
                _currentDistance = Mathf.MoveTowards(_currentDistance, allowed, config.distanceRecoverSpeed * deltaTime);
            }

            var position = lookPoint + direction * _currentDistance;
            transform.SetPositionAndRotation(position, rotation);
        }

        // Altura mínima de la cámara en un punto: sobre el mar fijo y sobre la ola que se dibuja ahí.
        private float MinHeightAt(Vector3 point)
        {
            var min = config.minWorldHeight;
            if (SeaWaves.HasShaderTime)
            {
                min = Mathf.Max(min, SeaWaves.Height(point.x, point.z, SeaWaves.ShaderTime) + config.minHeightAboveSea);
            }
            return min;
        }

        // Distancia libre en una dirección (spherecast), ignorando al propio jugador, a otros jugadores y triggers.
        private float CastLimit(Vector3 origin, Vector3 direction, float maxDistance)
        {
            var sign = maxDistance < 0f ? -1f : 1f;
            var length = Mathf.Abs(maxDistance);
            if (length <= 0f)
            {
                return 0f;
            }

            var count = Physics.SphereCastNonAlloc(origin, config.collisionRadius, direction * sign, _hits,
                length + config.collisionPadding, config.collisionMask, QueryTriggerInteraction.Ignore);

            var free = length;
            for (var i = 0; i < count; i++)
            {
                var hit = _hits[i];
                // distance 0 = ya solapaba al empezar (p. ej. la cápsula del jugador): se ignora.
                if (hit.distance <= 0f || IsIgnored(hit.collider))
                {
                    continue;
                }
                free = Mathf.Min(free, Mathf.Max(0f, hit.distance - config.collisionPadding));
            }
            return free * sign;
        }

        // Rayo sin grosor con los mismos filtros que CastLimit.
        private bool RayIsClear(Vector3 origin, Vector3 direction, float distance)
        {
            var count = Physics.RaycastNonAlloc(origin, direction, _hits, distance, config.collisionMask,
                QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
            {
                if (!IsIgnored(_hits[i].collider))
                {
                    return false;
                }
            }
            return true;
        }

        private bool IsIgnored(Collider collider)
        {
            return collider is CharacterController || collider.transform.IsChildOf(_target.transform);
        }

        private static float NormalizeAngle(float angle)
        {
            angle = Mathf.Repeat(angle, 360f);
            return angle > 180f ? angle - 360f : angle;
        }
    }
}
