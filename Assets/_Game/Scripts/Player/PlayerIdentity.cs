using System;
using FaroALaDeriva.Network;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Player
{
    // Quién es este jugador: hueco (color P1–P4 y punto de aparición) y nombre visible.
    // El host asigna el hueco al crearlo y pone el nombre por defecto; el dueño pide su nombre por RPC
    // y el host lo valida (PlayerNameRules) antes de escribirlo.
    public class PlayerIdentity : NetworkBehaviour
    {
        [SerializeField] private PlayerConfig settings;

        // Hueco del jugador (0..3): decide color, modelo y punto de aparición. Lo fija el host al aparecer.
        [Networked] public int SlotIndex { get; set; }

        // Nombre validado por el host (máx. PlayerNameRules.MaxLength caracteres).
        [Networked] public NetworkString<_16> PlayerName { get; private set; }

        // Visual: se lanza en Render cuando cambia el nombre (UI, etiqueta sobre la cabeza).
        public event Action<string> OnNameChanged;

        public string DisplayName => PlayerName.Length > 0 ? PlayerName.Value : DefaultName;
        public Color SlotColor => settings != null ? settings.GetSlotColor(SlotIndex) : Color.white;

        private string DefaultName => settings != null ? settings.GetDefaultName(SlotIndex) : $"{SlotIndex + 1}";

        private ChangeDetector _changes;
        // Solo host: el dueño puede pedir su nombre una vez por aparición (evita spam del RPC).
        private bool _nameRequestHandled;

        public override void Spawned()
        {
            _changes = GetChangeDetector(ChangeDetector.Source.SimulationState);

            if (HasStateAuthority && PlayerName.Length == 0)
            {
                PlayerName = DefaultName;
            }

            if (HasInputAuthority)
            {
                var requested = LocalPlayerProfile.RequestedName;
                if (!string.IsNullOrEmpty(requested))
                {
                    if (HasStateAuthority)
                    {
                        ApplyRequestedName(requested);
                    }
                    else
                    {
                        RPC_RequestName(requested);
                    }
                }
            }
        }

        public override void Render()
        {
            foreach (var change in _changes.DetectChanges(this))
            {
                if (change == nameof(PlayerName))
                {
                    OnNameChanged?.Invoke(DisplayName);
                }
            }
        }

        // Cliente dueño -> host. El host no se fía: limpia, limita y, si queda vacío, deja el nombre por defecto.
        // Solo se acepta la primera petición de cada aparición (el cambio de nombre en partida no existe aún).
        [Rpc(RpcSources.InputAuthority, RpcTargets.StateAuthority)]
        private void RPC_RequestName(string requested)
        {
            ApplyRequestedName(requested);
        }

        private void ApplyRequestedName(string requested)
        {
            if (_nameRequestHandled)
            {
                return;
            }
            _nameRequestHandled = true;

            var clean = PlayerNameRules.Sanitize(requested);
            if (string.IsNullOrEmpty(clean))
            {
                clean = DefaultName;
            }
            if (PlayerName == clean)
            {
                return;
            }
            PlayerName = clean;
            Debug.Log($"[PlayerName] {Object.InputAuthority} (hueco {SlotIndex}) se llama '{clean}'.");
        }
    }
}
