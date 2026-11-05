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

        [SerializeField] private PlayerConfig settings;

        private PlayerMovement _movement;
        private PlayerVisual _visual;
        private bool _wasGrounded = true;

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

            var grounded = _movement.IsGrounded;
            animator.SetFloat(SpeedId, _movement.HorizontalSpeed, settings.animatorSpeedDampTime, Time.deltaTime);
            animator.SetBool(IsGroundedId, grounded);

            // Al aterrizar se limpia el trigger para que no quede cargado (ver ficha del Guardafaro).
            if (grounded && !_wasGrounded)
            {
                animator.ResetTrigger(JumpId);
            }
            _wasGrounded = grounded;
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
