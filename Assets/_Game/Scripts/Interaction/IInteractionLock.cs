namespace FaroALaDeriva.Interaction
{
    // Componente del jugador que, mientras está activo, fija a qué interactuable va la acción Interactuar
    // (p. ej. sentado en un bote: E siempre es "Bajar del bote", aunque haya una mesa o un cofre más cerca).
    // PlayerInteractor lo consulta en host y en local. null = sin bloqueo (búsqueda normal).
    public interface IInteractionLock
    {
        IInteractable LockedTarget { get; }
    }
}
