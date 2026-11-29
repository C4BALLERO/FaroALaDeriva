using UnityEngine;

namespace FaroALaDeriva.Lighthouse
{
    // Estado del rumbo del faro (F4-02). No cambiar los valores: viajan en red.
    public enum NavCourseStatus : byte
    {
        Idle = 0,     // anclado sin destino (inicio de partida)
        Sailing = 1,  // levando ancla o navegando hacia el destino
        Arrived = 2,  // anclado junto al destino
        Halted = 3    // ancla echada a medio camino (timón, atardecer)
    }

    // Tipo de destino. ZoneEdge: el borde de la zona hacia la siguiente (F4-04, índice ZoneDirector.ZoneEdgeIndex).
    public enum NavDestinationKind : byte
    {
        Island = 0,
        ZoneEdge = 1
    }

    // Resultado de una orden del timón (aviso al timonel). No cambiar los valores: viajan en red.
    public enum NavCommandResult : byte
    {
        None = 0,
        CourseSet = 1,      // rumbo fijado: el faro leva el ancla
        Queued = 2,         // navegando: frena y después sale hacia el nuevo destino
        Halted = 3,         // ancla echada
        AlreadyThere = 4,   // ya está anclado junto a ese destino
        Blocked = 5,        // no hay paso libre (otras islas en medio)
        NotDaytime = 6,     // de noche no se navega (atardecer y noche)
        NotReady = 7,       // sin faro, sin islas o destino inválido
        HelmBusy = 8,       // otro jugador lleva el timón
        NotAtHelm = 9,      // el jugador no lleva el timón
        NotMoving = 10      // ancla pedida con el faro ya parado
    }

    // Isla (o punto) al que puede ir el faro. Se calcula en local en todas las instancias a partir del campo de islas
    // (misma semilla = misma lista): no viaja por red, solo su índice.
    public struct NavDestination
    {
        public int Index;               // índice de la isla en IslandField (fijas primero)
        public NavDestinationKind Kind;
        public string Name;             // nombre visible
        public string IslandId;         // id estable (islas fijas; vacío en las procedurales)
        public bool IsFixed;
        public int Zone;
        public Vector2 Center;          // centro en el plano XZ de mundo
        public float MaxShore;          // orilla más lejana del centro (m)
        public float ClearRadius;       // distancia mínima del centro del faro al centro de la isla (m)

        public override string ToString() => $"[{Index}] {Name} ({Center.x:0.#}, {Center.y:0.#})";
    }

    // Aviso para el timonel (y depuración): resultado de su orden y destino.
    public readonly struct NavNotice
    {
        public readonly NavCommandResult Result;
        public readonly int Destination;

        public NavNotice(NavCommandResult result, int destination)
        {
            Result = result;
            Destination = destination;
        }

        public override string ToString() => $"{Result} (destino {Destination})";
    }
}
