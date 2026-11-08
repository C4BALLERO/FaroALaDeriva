namespace FaroALaDeriva.Player
{
    // Marca el componente que decide qué hace la acción principal (clic izquierdo, PlayerButton.Gather) de este
    // jugador: atacar con el arma o recolectar. Si el objeto tiene uno (PlayerCombat), PlayerGatherer no lee
    // el botón y solo golpea cuando el router se lo pide: así un clic nunca hace dos golpes ni dos animaciones.
    public interface IPrimaryActionRouter
    {
    }
}
