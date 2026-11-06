using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Player
{
    // Alimenta el Animator del guardafaros en Render() desde el estado de red,
    // así anima igual el jugador local y los proxies remotos.
    [RequireComponent(typeof(PlayerMovement), typeof(PlayerVisual))]
    public class PlayerAnimator : NetworkBehaviour
    {
        private static readonly int SpeedId = Animator.StringToHash("Speed");
        private static readonly int IsGroundedId = Animator.StringToHash("IsGrounded");
        private static readonly int JumpId = Animator.StringToHash("Jump");
        // Opcional: solo se usa si el controller lo tiene (aún no hay estado Swim, pendiente de @personajes).
        private static readonly int IsSwimmingId = Animator.StringToHash("IsSwimming");

        [SerializeField] private PlayerConfig settings;

        private PlayerMovement _movement;
        private PlayerVisual _visual;
        private bool _wasGrounded = true;
        private Animator _paramsCheckedFor;
        private bool _hasSwimParam;

        private void Awake()
        {
            _movement = GetComponent<PlayerMovement>();
            _visual = GetComponent<PlayerVisual>();
        }

        public override void Spawned()
        {
            _movement.OnJumped += HandleJumped;
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            _movement.OnJumped -= HandleJumped;
        }

        public override void Render()
        {
            var animator = _visual.Animator;
            if (animator == null)
            {
                return;
            }

            if (animator != _paramsCheckedFor)
            {
                _paramsCheckedFor = animator;
                _hasSwimParam = HasParameter(animator, IsSwimmingId, AnimatorControllerParameterType.Bool);
            }

            // Nadando cuenta como apoyado: sin clip de nado, se queda en Locomotion (lenta) en vez de Fall.
            var swimming = _movement.IsSwimming;
            var grounded = _movement.IsGrounded || swimming;
            if (_hasSwimParam)
            {
                animator.SetBool(IsSwimmingId, swimming);
            }
            animator.SetFloat(SpeedId, _movement.HorizontalSpeed, settings.animatorSpeedDampTime, Time.deltaTime);
            animator.SetBool(IsGroundedId, grounded);

            // Al aterrizar se limpia el trigger para que no quede cargado (ver ficha del Guardafaro).
            if (grounded && !_wasGrounded)
            {
                animator.ResetTrigger(JumpId);
            }
            _wasGrounded = grounded;
        }

        private static bool HasParameter(Animator animator, int id, AnimatorControllerParameterType type)
        {
            foreach (var parameter in animator.parameters)
            {
                if (parameter.nameHash == id && parameter.type == type)
                {
                    return true;
                }
            }
            return false;
        }

        private void HandleJumped()
        {
            var animator = _visual.Animator;
            if (animator != null)
            {
                animator.SetTrigger(JumpId);
            }
        }
    }
}
