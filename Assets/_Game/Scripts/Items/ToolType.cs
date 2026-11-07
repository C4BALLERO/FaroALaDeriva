namespace FaroALaDeriva.Items
{
    // Herramienta de recolección (GDD §2: hacha, pico y red). Solo dato: las herramientas en sí son F2-07.
    // None = a mano. No cambiar los valores numéricos: pueden acabar en estado de red o en el guardado.
    public enum ToolType : byte
    {
        None = 0,
        Axe = 1,     // hacha: árboles
        Pickaxe = 2, // pico: rocas
        Net = 3      // red: restos flotantes en el agua
    }
}
