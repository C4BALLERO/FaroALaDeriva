using System;
using System.Collections.Generic;
using UnityEngine;

namespace FaroALaDeriva.Cameras
{
    // Peticiones locales de "cursor libre" para ventanas (panel de crafteo de depuración F2-08, más adelante la
    // UI de @ui). Mientras haya alguna, ThirdPersonCamera deja el cursor libre y visible, no lo bloquea al hacer
    // clic, y PlayerInputProvider no convierte clics en golpes. Al quitar la última, la cámara lo vuelve a bloquear.
    // Solo visual/local: nunca viaja por la red.
    public static class UiCursor
    {
        private static readonly HashSet<object> s_owners = new HashSet<object>();

        public static bool IsFree => s_owners.Count > 0;
        public static event Action<bool> OnChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            s_owners.Clear();
            OnChanged = null;
        }

        // owner pide (free = true) o suelta (free = false) el cursor libre.
        public static void Request(object owner, bool free)
        {
            if (owner == null)
            {
                return;
            }
            var before = IsFree;
            if (free)
            {
                s_owners.Add(owner);
            }
            else
            {
                s_owners.Remove(owner);
            }
            if (before != IsFree)
            {
                OnChanged?.Invoke(IsFree);
            }
        }
    }
}
