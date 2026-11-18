namespace FaroALaDeriva.DayNight
{
    // Fases del ciclo, en orden (GDD "Ciclo de juego"). Tras Night vuelve Dawn y sube el día.
    public enum DayNightPhase : byte
    {
        Dawn = 0,
        Day = 1,
        Dusk = 2,
        Night = 3
    }
}
