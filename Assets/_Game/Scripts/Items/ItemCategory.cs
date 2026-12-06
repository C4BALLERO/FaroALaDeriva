namespace FaroALaDeriva.Items
{
    // Tipo de item. Los valores se guardan en los assets: no cambiar ni reordenar los existentes.
    public enum ItemCategory
    {
        Resource = 0,   // recursos de recolección (F2-03)
        Tool = 1,       // herramientas de recolección (F2-07): tipo y nivel están en ToolData
        Consumable = 2, // reservado: vendas, bombas de luz (crafteo), sin lógica todavía
        Weapon = 3,     // armas cuerpo a cuerpo (F3-07): sus datos de combate están en WeaponData
        Trap = 4,       // trampas de la cubierta del faro (F4-09): sus datos están en TrapData
    }
}
