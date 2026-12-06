using System;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Enemies
{
    // Parte visual local del Ahogado (F4-08). EnemyVisual, al aparecer, pone el Animator en Idle; aquí, en el primer
    // Render de cada aparición, se pone el clip Emerge en el punto que toque según el temporizador [Networked] que el
    // host arranca al aparecer (un cliente que entra tarde lo ve a medio salir o, si ya salió, de pie en Idle).
    // El clip baja el modelo 2,2 m y lo sube solo: la raíz no se mueve mientras tanto (AhogadoBehaviour).
    // Evento C# local (todas las instancias, en Render) para @audio / @audio-vfx: OnEmergeStarted (chapoteo, espuma).
    [RequireComponent(typeof(EnemyBrain))]
    [RequireComponent(typeof(EnemyVisual))]
    public class AhogadoVisual : NetworkBehaviour
    {
        private static readonly int EmergeState = Animator.StringToHash("Emerge");

        // Host: arranca al aparecer y dura EnemyData.emergeDuration.
        [Networked] public TickTimer EmergeTimer { get; private set; }

        // Todas las instancias: empieza a salir del agua (no se lanza a quien entra con el clip ya terminado).
        public static event Action<AhogadoVisual> OnEmergeStarted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            OnEmergeStarted = null;
        }

        private EnemyBrain _brain;
        private Animator _animator;
        private bool _synced;

        public bool IsEmerging => Object != null && Object.IsValid && !EmergeTimer.ExpiredOrNotRunning(Runner);

        private void Awake()
        {
            _brain = GetComponent<EnemyBrain>();
            _animator = GetComponentInChildren<Animator>(true);
        }

        public override void Spawned()
        {
            if (HasStateAuthority)
            {
                var duration = _brain.Data != null ? _brain.Data.emergeDuration : 2.4f;
                EmergeTimer = duration > 0f ? TickTimer.CreateFromSeconds(Runner, duration) : default;
            }
            _synced = false;
        }

        public override void Render()
        {
            if (_synced)
            {
                return;
            }
            _synced = true;
            var duration = _brain.Data != null ? _brain.Data.emergeDuration : 2.4f;
            var remaining = EmergeTimer.RemainingTime(Runner) ?? 0f;
            if (_animator == null || duration <= 0f || remaining <= 0.05f || _brain.IsDead)
            {
                return;
            }
            var normalized = Mathf.Clamp01(1f - remaining / duration);
            _animator.Play(EmergeState, 0, normalized);
            OnEmergeStarted?.Invoke(this);
        }
    }
}
