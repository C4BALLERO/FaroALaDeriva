#if UNITY_EDITOR
using System;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Network
{
    // Solo editor: el editor principal de Multiplayer Play Mode envía el código de sala
    // a los clones para que se unan solos (no hace falta escribir en el campo del Player 2).
    [Serializable]
    public class MppmJoinSessionCommand : FusionMppmCommand
    {
        public string SessionCode;

        private static readonly object Lock = new object();
        private static string _pendingCode;

        public override void Execute()
        {
            lock (Lock)
            {
                _pendingCode = SessionCode;
            }
            Debug.Log($"[MPPM] Código de sala recibido del editor principal: {SessionCode}");
        }

        // Devuelve y limpia el código pendiente, si lo hay.
        public static bool TryConsume(out string code)
        {
            lock (Lock)
            {
                code = _pendingCode;
                _pendingCode = null;
            }
            return !string.IsNullOrEmpty(code);
        }

        public static bool IsVirtualInstance => FusionMppm.Status == FusionMppmStatus.VirtualInstance;

        public static void Broadcast(string sessionCode)
        {
            if (FusionMppm.Status != FusionMppmStatus.MainInstance || FusionMppm.MainEditor == null)
            {
                return;
            }
            FusionMppm.MainEditor.Send(new MppmJoinSessionCommand { SessionCode = sessionCode });
            Debug.Log($"[MPPM] Código de sala enviado a los clones: {sessionCode}");
        }
    }
}
#endif
