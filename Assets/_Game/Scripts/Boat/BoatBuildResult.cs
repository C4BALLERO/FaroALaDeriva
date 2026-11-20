namespace FaroALaDeriva.Boat
{
    // Resultado de botar un bote nuevo en el amarre del faro (lo decide el host). No cambiar los valores: viajan por RPC.
    public enum BoatBuildResult : byte
    {
        Built = 0,        // bote nuevo atado al faro (se gastó el coste)
        NoMaterials = 1,  // falta material: sin cambios
        Blocked = 2,      // ya hay un bote junto al amarre
        AllInUse = 3,     // ya hay el máximo de botes y todos llevan a alguien
        TooFar = 4,       // fuera del alcance del amarre (medido en el host)
        Soul = 5,         // el Alma no construye
        NotReady = 6      // faltan datos (config, prefab, inventario)
    }

    // Aviso para el jugador que intentó botar (HUD, audio). Llega por RPC del host solo a él.
    public readonly struct BoatBuildNotice
    {
        public readonly BoatBuildResult Result;
        // Botes que se perdieron para dejar sitio al nuevo (0 o 1).
        public readonly int Replaced;

        public BoatBuildNotice(BoatBuildResult result, int replaced)
        {
            Result = result;
            Replaced = replaced;
        }

        public bool Success => Result == BoatBuildResult.Built;

        public override string ToString() => $"{Result} (reemplazados {Replaced})";
    }
}
