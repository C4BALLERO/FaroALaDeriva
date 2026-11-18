namespace FaroALaDeriva.Lighthouse
{
    // Resultado de cargar Aceite de Luz en la lámpara (lo decide el host). No cambiar los valores: viajan por RPC.
    public enum LampLoadResult : byte
    {
        Loaded = 0,   // se cargaron unidades (todas las que cabían o todas las que llevaba)
        NoOil = 1,    // el jugador no lleva Aceite de Luz: sin cambios
        Full = 2,     // el depósito está lleno: sin cambios
        TooFar = 3,   // fuera del alcance de la lámpara (medido en el host)
        Soul = 4,     // el Alma no carga
        NotReady = 5  // el faro o el jugador no están listos (sin LighthouseState, sin inventario)
    }

    // Aviso para el jugador que cargó (HUD, audio). Llega por RPC del host solo a él.
    public readonly struct LampLoadNotice
    {
        public readonly LampLoadResult Result;
        public readonly int Units;      // unidades de Aceite de Luz que salieron del inventario
        public readonly float FuelAdded; // combustible que aceptó el faro
        public readonly float FuelAfter; // combustible tras la carga

        public LampLoadNotice(LampLoadResult result, int units, float fuelAdded, float fuelAfter)
        {
            Result = result;
            Units = units;
            FuelAdded = fuelAdded;
            FuelAfter = fuelAfter;
        }

        public bool Success => Result == LampLoadResult.Loaded;

        public override string ToString() =>
            $"{Result} unidades={Units} combustible=+{FuelAdded:0.##} (queda {FuelAfter:0.##})";
    }
}
