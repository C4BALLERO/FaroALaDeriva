using System;
using FaroALaDeriva.Combat;
using FaroALaDeriva.Gathering;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Player
{
    // Alimenta el Animator del guardafaros en Render() desde el estado de red,
    // así anima igual el jugador local y los proxies remotos.
    // Nado: IsSwimming viene de PlayerMovement ([Networked]). Golpe: PlayAttack(), que disparan
    // PlayerGatherer.OnSwing (SwingCount en red; velocidad 1 a mano o ToolData.attackSpeed con herramienta,
    // F2-07) y PlayerCombat.OnAttack (AttackCount en red,
    // velocidad WeaponData.attackSpeed). Cada clic sube solo uno de los dos contadores (PlayerCombat decide).
    [RequireComponent(typeof(PlayerMovement), typeof(PlayerVisual))]
    public class PlayerAnimator : NetworkBehaviour
    {
        // Clip Guardafaro_Attack (capa UpperBody): duración a velocidad 1 y momento de impacto.
        // El combate debe aplicar el daño en la simulación (p. ej. un TickTimer de AttackImpactSeconds),
        // no desde el evento de animación, que es solo visual.
        public const float AttackClipLength = 0.5f;
        public const float AttackImpactNormalizedTime = 0.45f;
        public const float AttackImpactSeconds = AttackClipLength * AttackImpactNormalizedTime;

        private static readonly int SpeedId = Animator.StringToHash("Speed");
        private static readonly int IsGroundedId = Animator.StringToHash("IsGrounded");
        private static readonly int JumpId = Animator.StringToHash("Jump");
        private static readonly int IsSwimmingId = Animator.StringToHash("IsSwimming");
        private static readonly int AttackId = Animator.StringToHash("Attack");
        private static readonly int AttackSpeedId = Animator.StringToHash("AttackSpeed");

        [SerializeField] private PlayerConfig settings;

        // Impacto del golpe en esta instancia (evento del clip; solo para sonido y efectos locales).
        public event Action OnAttackImpact;

        private PlayerMovement _movement;
        private PlayerVisual _visual;
        private PlayerGatherer _gatherer;
        private PlayerCombat _combat;
        private PlayerTools _tools;
        private bool _wasGrounded = true;
        private Animator _paramsCheckedFor;
        private bool _hasSwimParam;
        private bool _hasAttackSpeedParam;
        private CharacterAnimationEvents _events;

        private void Awake()
        {
            _movement = GetComponent<PlayerMovement>();
            _visual = GetComponent<PlayerVisual>();
            _gatherer = GetComponent<PlayerGatherer>();
            _combat = GetComponent<PlayerCombat>();
            _tools = GetComponent<PlayerTools>();
        }

        public override void Spawned()
        {
            _movement.OnJumped += HandleJumped;
            if (_gatherer != null)
            {
                _gatherer.OnSwing += HandleSwing;
            }
            if (_combat != null)
            {
                _combat.OnAttack += HandleWeaponAttack;
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            _movement.OnJumped -= HandleJumped;
            if (_gatherer != null)
            {
                _gatherer.OnSwing -= HandleSwing;
            }
            if (_combat != null)
            {
                _combat.OnAttack -= HandleWeaponAttack;
            }
            BindEvents(null);
            _paramsCheckedFor = null;
        }

        public override void Render()
        {
            var animator = _visual.Animator;
            if (animator == null)
            {
                return;
            }

            CheckAnimator(animator);

            // Nadando cuenta como apoyado: así no pasa a Fall al salir del agua por la rampa.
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

        // Golpe visual en esta instancia (capa UpperBody: se puede golpear caminando).
        // speedMultiplier escala el clip (parámetro AttackSpeed): para armas más rápidas o lentas.
        // Llamarlo desde Render o un evento visual en TODAS las instancias (p. ej. al subir un contador [Networked]).
        public void PlayAttack(float speedMultiplier = 1f)
        {
            var animator = _visual != null ? _visual.Animator : null;
            if (animator == null)
            {
                return;
            }
            CheckAnimator(animator);
            if (_hasAttackSpeedParam)
            {
                animator.SetFloat(AttackSpeedId, Mathf.Max(0.1f, speedMultiplier));
            }
            animator.SetTrigger(AttackId);
        }

        // Cachea los parámetros opcionales y engancha los eventos del modelo si cambió.
        private void CheckAnimator(Animator animator)
        {
            if (animator == _paramsCheckedFor)
            {
                return;
            }
            _paramsCheckedFor = animator;
            _hasSwimParam = HasParameter(animator, IsSwimmingId, AnimatorControllerParameterType.Bool);
            _hasAttackSpeedParam = HasParameter(animator, AttackSpeedId, AnimatorControllerParameterType.Float);
            BindEvents(animator.GetComponent<CharacterAnimationEvents>());
        }

        private void BindEvents(CharacterAnimationEvents events)
        {
            if (_events == events)
            {
                return;
            }
            if (_events != null)
            {
                _events.OnAttackImpact -= HandleAttackImpact;
            }
            _events = events;
            if (_events != null)
            {
                _events.OnAttackImpact += HandleAttackImpact;
            }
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

        private void HandleSwing()
        {
            // Con herramienta en la mano, a la velocidad de su ToolData; a mano (o con arma que recolecta), 1.
            var tool = _tools != null ? _tools.SelectedTool : null;
            PlayAttack(tool != null ? tool.attackSpeed : 1f);
        }

        private void HandleWeaponAttack(WeaponData weapon)
        {
            PlayAttack(weapon != null ? weapon.attackSpeed : 1f);
        }

        private void HandleAttackImpact()
        {
            OnAttackImpact?.Invoke();
        }
    }
}
