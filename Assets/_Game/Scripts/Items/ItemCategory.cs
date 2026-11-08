namespace FaroALaDeriva.Items
{
    // Tipo de item. Los valores se guardan en los assets: no cambiar ni reordenar los existentes.
    public enum ItemCategory
    {
        Resource = 0,   // recursos de recolección (F2-03)
        Tool = 1,       // reservado: herramientas (F2-07), sin lógica todavía
        Consumable = 2, // reservado: vendas, bombas de luz (crafteo), sin lógica todavía
        Weapon = 3,     // armas cuerpo a cuerpo (F3-07): sus datos de combate están en WeaponData
    }
}
