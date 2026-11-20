namespace FaroALaDeriva.Lighthouse
{
    // Resultado de construir un piso del faro (lo decide el host). No cambiar los valores: viajan por RPC.
    public enum FloorBuildResult : byte
    {
        Built = 0,         // piso construido (se cobró el coste)
        NoMaterials = 1,   // falta material: sin cambios
        AlreadyBuilt = 2,  // ese piso ya está construido
        NotNext = 3,       // falta el piso de debajo
        TooFar = 4,        // fuera del alcance del punto de construcción (medido en el host)
        Soul = 5,          // el Alma no construye
        NotReady = 6       // faltan datos (config, faro, inventario)
    }

    // Aviso para el jugador que intentó construir (HUD, audio). Llega por RPC del host solo a él.
    public readonly struct FloorBuildNotice
    {
        public readonly FloorBuildResult Result;
        public readonly int Floor;

        public FloorBuildNotice(FloorBuildResult result, int floor)
        {
            Result = result;
            Floor = floor;
        }

        public bool Success => Result == FloorBuildResult.Built;

        public override string ToString() => $"{Result} (piso {Floor})";
    }
}
