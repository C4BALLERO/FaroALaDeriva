namespace FaroALaDeriva.Combat
{
    // Algo que puede recibir daño (jugadores; más adelante el faro y otros objetivos de los ecos).
    // El daño solo se aplica en la StateAuthority (host): fuera de ella las llamadas se ignoran.
    public interface IDamageable
    {
        // Si ahora mismo aceptaría daño (vivo y sin invulnerabilidad). Útil para elegir objetivo.
        bool CanReceiveDamage { get; }

        // Aplica daño (> 0). Devuelve true si se aplicó; false si se ignoró (no es host, invulnerable, sin vida, cantidad no válida).
        bool ApplyDamage(float amount, DamageSource source);
    }
}
