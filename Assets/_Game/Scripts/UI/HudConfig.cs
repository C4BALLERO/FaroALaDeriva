using UnityEngine;

namespace FaroALaDeriva.UI
{
    // Ajustes de la HUD y las ventanas (F2-10): tiempos y comportamiento. Los colores y tamaños van en
    // Assets/_Game/UI/Hud.uss; los textos en UiTexts. Asset: Assets/_Game/Data/UI/HudConfig.asset.
    [CreateAssetMenu(fileName = "HudConfig", menuName = "Faro a la Deriva/UI/HUD Config")]
    public class HudConfig : ScriptableObject
    {
        [Header("Avisos breves")]
        [Tooltip("Segundos que se ve cada aviso antes de desvanecerse.")]
        [Min(0.5f)] public float noticeSeconds = 2.6f;
        [Tooltip("Avisos a la vez; el más antiguo se va al llegar uno nuevo.")]
        [Range(1, 10)] public int maxNotices = 5;
        [Tooltip("Avisa también de los golpes de combate (daño a ecos).")]
        public bool showCombatNotices = true;

        [Header("Barra rápida")]
        [Tooltip("Segundos que se ve el nombre del item al cambiar de ranura.")]
        [Min(0f)] public float selectedNameSeconds = 1.8f;

        [Header("Barras")]
        [Tooltip("Segundos que la barra de daño (clara) espera antes de bajar hasta la vida actual.")]
        [Min(0f)] public float healthLagDelay = 0.4f;
        [Tooltip("Velocidad a la que baja la barra de daño (fracción de la barra por segundo).")]
        [Min(0.05f)] public float healthLagSpeed = 0.8f;
        [Tooltip("Segundos del destello de la barra de vida al recibir un golpe.")]
        [Min(0f)] public float damageFlashSeconds = 0.15f;

        [Header("Ventanas")]
        [Tooltip("Píxeles (referencia 1920x1080) que hay que mover el ratón para empezar a arrastrar.")]
        [Min(1f)] public float dragThreshold = 6f;
        [Tooltip("Segundos que una ranura se ve \"pendiente\" esperando la respuesta del host.")]
        [Min(0.1f)] public float pendingTimeout = 1.2f;
        [Tooltip("Segundos que se ve el último resultado (crafteo, cofre) dentro de la ventana.")]
        [Min(0.5f)] public float resultSeconds = 4f;

        [Header("Vela (F3-15)")]
        [Tooltip("Tutorial de Vela y su presencia en la lámpara. Vacío: sin Vela.")]
        public VelaTutorialConfig velaTutorial;

        [Header("Mapa del timón (F4-03)")]
        [Tooltip("Carta de navegación y tira de viaje. Vacío: sin mapa (las teclas A/D/W/S del timón siguen).")]
        public NavigationMapConfig navigationMap;
    }
}
