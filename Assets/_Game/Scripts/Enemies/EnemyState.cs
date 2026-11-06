namespace FaroALaDeriva.Enemies
{
    // Estados de EnemyBrain (sincronizado: los clientes animan con él).
    // "Buscar" no es un estado propio: Idle, Patrol y Return buscan objetivo cada senseInterval.
    public enum EnemyState : byte
    {
        Idle,    // quieto en su punto de patrulla (busca)
        Patrol,  // camina a un punto cerca de su aparición (busca)
        Chase,   // persigue al objetivo
        Attack,  // ataque en curso (quieto)
        Stunned, // aturdido (haz, linterna)
        Dead,    // muriendo: Despawn al terminar deathDuration
        Return   // vuelve a su punto de aparición tras perder el objetivo (busca)
    }
}
