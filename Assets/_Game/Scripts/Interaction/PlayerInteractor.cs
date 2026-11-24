using System;
using FaroALaDeriva.Player;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Interaction
{
    // Interacción genérica del guardafaros (F2-08): la acción Interactuar (E / botón norte del mando) viaja en el
    // input de red (PlayerButton.Interact) y cuenta solo al pulsar (flanco de subida por tick).
    // Al pulsar se elige el IInteractable más cercano delante del jugador y dentro de su alcance:
    //   - host (StateAuthority): InteractHost (estado de red; lo valida y aplica el host).
    //   - dueño (InputAuthority), solo en ticks forward (sin repetir al resimular): InteractLocal (ventanas locales).
    //     Si hay un objeto "en uso" en local (LocalFocus, p. ej. la mesa con su panel abierto), la pulsación va a
    //     él aunque ya no esté delante: así E siempre cierra lo que abrió.
    // El aviso "[E] ..." (LocalTarget) se calcula en Render solo en el dueño, con el yaw de la cámara local.
    public class PlayerInteractor : NetworkBehaviour
    {
        [SerializeField] private InteractionConfig config;

        [Networked] private NetworkButtons PreviousButtons { get; set; }

        // Solo en el dueño (visual): objeto al que apunta ahora (aviso) y objeto en uso (ventana abierta).
        public IInteractable LocalTarget { get; private set; }
        public IInteractable LocalFocus { get; private set; }
        public event Action<IInteractable> OnLocalTargetChanged;
        public event Action<IInteractable> OnLocalFocusChanged;

        public static PlayerInteractor Local { get; private set; }

        public InteractionConfig Config => config;
        public bool IsReady => Object != null && Object.IsValid;
        // El Alma no usa objetos (PlayerLife.CanAct). Sin PlayerLife, siempre puede.
        public bool CanAct => _life == null || _life.CanAct;
        public Vector3 ReachOrigin => transform.position + Vector3.up * (config != null ? config.reachHeight : 1f);

        private PlayerLife _life;
        // F3-10 bote, F4-02 timón: el primer bloqueo activo manda.
        private IInteractionLock[] _locks = new IInteractionLock[0];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Local = null;

        private void Awake()
        {
            _life = GetComponent<PlayerLife>();
            _locks = GetComponents<IInteractionLock>();
        }

        public override void Spawned()
        {
            if (HasInputAuthority)
            {
                Local = this;
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            SetLocalTarget(null);
            LocalFocus = null;
            if (Local == this)
            {
                Local = null;
            }
        }

        // ---------- Simulación ----------

        public override void FixedUpdateNetwork()
        {
            if (!GetInput(out PlayerInputData input))
            {
                return;
            }
            var pressed = input.Buttons.GetPressed(PreviousButtons);
            PreviousButtons = input.Buttons;
            if (!pressed.IsSet(PlayerButton.Interact))
            {
                return;
            }

            if (HasStateAuthority)
            {
                var target = FindTarget(input.ViewYaw);
                if (target != null)
                {
                    Log($"[Host] usa {target.InteractPrompt}");
                    target.InteractHost(this);
                }
            }
            if (HasInputAuthority && Runner.IsForward)
            {
                var target = LocalFocus ?? FindTarget(input.ViewYaw);
                if (target != null)
                {
                    Log($"[Local] usa {target.InteractPrompt}");
                    target.InteractLocal(this);
                }
            }
        }

        // Interactuable más cercano al alcance y delante del cuerpo o de la vista. null si no hay.
        public IInteractable FindTarget(float viewYaw)
        {
            if (!CanAct)
            {
                return null;
            }
            // F3-10: con un bloqueo activo (sentado en un bote) la acción va siempre a ese objeto.
            var locked = LockedTarget();
            if (locked != null)
            {
                return locked.CanInteract(this) ? locked : null;
            }
            var origin = ReachOrigin;
            var body = Flat(transform.forward);
            var view = Quaternion.Euler(0f, viewYaw, 0f) * Vector3.forward;
            var minDot = Mathf.Cos((config != null ? config.facingAngle : 75f) * Mathf.Deg2Rad);
            var free = config != null ? config.facingFreeDistance : 0.6f;

            IInteractable best = null;
            var bestDistance = float.MaxValue;
            var all = InteractableRegistry.All;
            for (var i = 0; i < all.Count; i++)
            {
                var candidate = all[i];
                if (candidate == null || !candidate.CanInteract(this))
                {
                    continue;
                }
                var point = candidate.InteractPoint;
                var distance = Vector3.Distance(origin, point);
                if (distance > candidate.InteractRange || distance >= bestDistance)
                {
                    continue;
                }
                var to = point - origin;
                to.y = 0f;
                if (to.magnitude > free)
                {
                    to.Normalize();
                    if (Vector3.Dot(to, body) < minDot && Vector3.Dot(to, view) < minDot)
                    {
                        continue;
                    }
                }
                best = candidate;
                bestDistance = distance;
            }
            return best;
        }

        private IInteractable LockedTarget()
        {
            for (var i = 0; i < _locks.Length; i++)
            {
                var target = _locks[i] != null ? _locks[i].LockedTarget : null;
                if (target != null)
                {
                    return target;
                }
            }
            return null;
        }

        // Distancia del pecho del jugador a un interactuable (sin comprobar el frente). Para validar en el host.
        public float DistanceTo(IInteractable interactable) =>
            interactable != null ? Vector3.Distance(ReachOrigin, interactable.InteractPoint) : float.MaxValue;

        // ---------- Local (dueño) ----------

        // Lo llama el interactuable al abrir su ventana local; null o ClearLocalFocus al cerrarla.
        public void SetLocalFocus(IInteractable focus)
        {
            if (LocalFocus == focus)
            {
                return;
            }
            LocalFocus = focus;
            OnLocalFocusChanged?.Invoke(focus);
        }

        public void ClearLocalFocus(IInteractable focus)
        {
            if (LocalFocus == focus)
            {
                SetLocalFocus(null);
            }
        }

        public override void Render()
        {
            if (!HasInputAuthority)
            {
                return;
            }
            var camera = Cameras.ThirdPersonCamera.Active;
            var yaw = camera != null ? camera.Yaw : transform.eulerAngles.y;
            SetLocalTarget(FindTarget(yaw));
        }

        private void SetLocalTarget(IInteractable target)
        {
            if (LocalTarget == target)
            {
                return;
            }
            LocalTarget = target;
            OnLocalTargetChanged?.Invoke(target);
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward;
        }

        private void Log(string what)
        {
            if (config == null || config.logInteractions)
            {
                Debug.Log($"[Interacción]{what} ({Object.InputAuthority}, tick {Runner.Tick.Raw}).", this);
            }
        }
    }
}
