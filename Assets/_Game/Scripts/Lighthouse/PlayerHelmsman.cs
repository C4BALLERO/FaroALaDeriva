using System;
using FaroALaDeriva.Interaction;
using FaroALaDeriva.Player;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Lighthouse
{
    // El jugador al timón del faro (F4-02). Va en el prefab del jugador (como PlayerBoatPassenger).
    // Estado [Networked] (solo lo cambia el host): AtHelm.
    // - IPlayerSeat: al timón no camina; PlayerMovement lo coloca cada tick en el punto del timonel (hijo del faro, ya en
    //   la pose del tick por LighthouseFloat.BeforeTick), así va con el faro aunque navegue.
    // - IInteractionLock: al timón, E siempre va al timón ("Soltar timón").
    // - Input (solo en el host, ticks forward): con el timón, A/D cambian la isla elegida, W o Espacio fijan el rumbo
    //   y S echa el ancla. Se leen los flancos del input de red (PlayerInputData.Move y botones), nunca el teclado.
    // - Visual (LateUpdate): la raíz se pega al punto del timonel tal como se dibuja el faro en esta instancia.
    [DefaultExecutionOrder(50)] // ThirdPersonCamera va en 100
    public class PlayerHelmsman : NetworkBehaviour, IPlayerSeat, IInteractionLock
    {
        [Networked] public NetworkBool AtHelm { get; private set; }

        public static PlayerHelmsman Local { get; private set; }

        // Local (Render, todas las instancias): toma o suelta el timón.
        public event Action<bool> OnHelmChanged;

        public bool IsReady => Object != null && Object.IsValid;
        public IInteractable LockedTarget => IsReady && AtHelm ? LighthouseHelm.Instance : null;

        private PlayerLife _life;
        private ChangeDetector _changes;
        private bool _spawned;
        // Flancos del input (solo host, que nunca re-simula).
        private int _previousX;
        private int _previousY;
        private NetworkButtons _previousButtons;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Local = null;

        private void Awake()
        {
            _life = GetComponent<PlayerLife>();
        }

        public override void Spawned()
        {
            _spawned = true;
            _changes = GetChangeDetector(ChangeDetector.Source.SimulationState);
            if (HasInputAuthority)
            {
                Local = this;
            }
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            _spawned = false;
            if (Local == this)
            {
                Local = null;
            }
        }

        // ---------- Simulación ----------

        public bool TryGetSeatPose(out Pose pose)
        {
            var helm = LighthouseHelm.Instance;
            if (!IsReady || !AtHelm || helm == null)
            {
                pose = default;
                return false;
            }
            pose = helm.StandPose;
            return true;
        }

        public override void FixedUpdateNetwork()
        {
            if (!HasStateAuthority)
            {
                return;
            }
            var navigation = LighthouseNavigation.Instance;
            if (AtHelm && !CanStayAtHelm(navigation))
            {
                if (navigation != null)
                {
                    navigation.HostReleaseHelm(this, "ya no puede llevarlo");
                }
                else
                {
                    AtHelm = false;
                }
            }
            if (!AtHelm || navigation == null)
            {
                _previousX = 0;
                _previousY = 0;
                return;
            }
            if (!GetInput(out PlayerInputData input))
            {
                return;
            }
            var threshold = navigation.Config != null ? navigation.Config.stickThreshold : 0.6f;
            var x = Axis(input.Move.x, threshold);
            var y = Axis(input.Move.y, threshold);
            var pressed = input.Buttons.GetPressed(_previousButtons);
            _previousButtons = input.Buttons;
            var who = Object.InputAuthority;

            if (x != 0 && x != _previousX)
            {
                navigation.HostSelect(x);
            }
            if ((y > 0 && _previousY <= 0) || pressed.IsSet(PlayerButton.Jump))
            {
                navigation.HostSetCourse(navigation.SelectedDestination, who);
            }
            else if (y < 0 && _previousY >= 0)
            {
                navigation.HostHalt(who);
            }
            _previousX = x;
            _previousY = y;
        }

        // Host (lo llaman LighthouseNavigation y el timón).
        internal void HostSetAtHelm(bool atHelm)
        {
            if (AtHelm == atHelm)
            {
                return;
            }
            AtHelm = atHelm;
            _previousX = 0;
            _previousY = 0;
            if (GetInput(out PlayerInputData input))
            {
                _previousButtons = input.Buttons;
            }
        }

        private bool CanStayAtHelm(LighthouseNavigation navigation)
        {
            return navigation != null && navigation.IsReady && navigation.Helmsman == Object.InputAuthority
                   && LighthouseHelm.Instance != null && (_life == null || _life.CanAct);
        }

        private static int Axis(float value, float threshold) => value >= threshold ? 1 : value <= -threshold ? -1 : 0;

        // ---------- Visual ----------

        public override void Render()
        {
            foreach (var change in _changes.DetectChanges(this))
            {
                if (change == nameof(AtHelm))
                {
                    OnHelmChanged?.Invoke(AtHelm);
                }
            }
        }

        private void LateUpdate()
        {
            if (!_spawned || !IsReady || !AtHelm)
            {
                return;
            }
            var helm = LighthouseHelm.Instance;
            if (helm == null)
            {
                return;
            }
            var pose = helm.StandPose;
            transform.SetPositionAndRotation(pose.position, Quaternion.Euler(0f, pose.rotation.eulerAngles.y, 0f));
        }
    }
}
