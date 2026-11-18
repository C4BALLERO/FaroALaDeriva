using System.Collections.Generic;
using UnityEngine;

namespace FaroALaDeriva.Interaction
{
    // Algo del mundo que el guardafaros usa con la acción Interactuar (E / botón norte del mando): mesa de trabajo
    // (F2-08), cofre (F2-09), lámpara del faro (F2-14)...
    // PlayerInteractor elige el más cercano delante del jugador y dentro de su alcance, y lo llama en la simulación:
    //   - InteractHost: en el host (StateAuthority del jugador). Cambios de estado de red (encender la lámpara...).
    //   - InteractLocal: solo en la instancia del dueño (InputAuthority), una vez por pulsación (tick forward).
    //     Para lo local: abrir o cerrar una ventana. Nunca estado de red.
    // Se registra en InteractableRegistry (OnEnable/OnDisable) para que PlayerInteractor lo encuentre.
    public interface IInteractable
    {
        // Texto del aviso en pantalla ("Mesa de trabajo"). La tecla la pone quien dibuja el aviso.
        string InteractPrompt { get; }

        // Punto (mundo) desde el que se mide el alcance y el frente. Debe ser igual en todas las instancias.
        Vector3 InteractPoint { get; }

        // Alcance (m) desde el pecho del jugador al punto de interacción.
        float InteractRange { get; }

        // ¿Puede este jugador usarlo ahora? (p. ej. el Alma no). Se consulta en host y en local.
        bool CanInteract(PlayerInteractor interactor);

        void InteractHost(PlayerInteractor interactor);

        void InteractLocal(PlayerInteractor interactor);
    }

    // Interactuables vivos en esta instancia. Sin búsquedas por escena ni físicas: lista corta y recorrido lineal.
    public static class InteractableRegistry
    {
        private static readonly List<IInteractable> s_all = new List<IInteractable>();

        public static IReadOnlyList<IInteractable> All => s_all;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => s_all.Clear();

        public static void Register(IInteractable interactable)
        {
            if (interactable != null && !s_all.Contains(interactable))
            {
                s_all.Add(interactable);
            }
        }

        public static void Unregister(IInteractable interactable) => s_all.Remove(interactable);
    }
}
