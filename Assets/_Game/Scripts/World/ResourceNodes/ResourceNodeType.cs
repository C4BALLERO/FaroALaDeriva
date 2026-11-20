namespace FaroALaDeriva.World.ResourceNodes
{
    // Tipo de nodo de recurso del mundo (F2-05). No cambiar los valores numéricos.
    public enum ResourceNodeType : byte
    {
        Tree = 0,          // árbol de isla: madera
        Rock = 1,          // roca de isla: piedra
        FloatingDebris = 2, // restos flotantes en el mar: madera
        Plant = 3           // planta de fibra en tierra o alga en el agua: fibra (F3-11)
    }
}
