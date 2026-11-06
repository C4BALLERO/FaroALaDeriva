using UnityEngine;

namespace FaroALaDeriva.Player
{
    // Fachada de las estadísticas del guardafaros (GDD §1: Vida 100, Estamina 100).
    // No guarda estado: la vida (PlayerHealth) y la estamina (PlayerStamina) son componentes hermanos
    // con su propio estado de red. Sirve a HUD, IA y otros sistemas para encontrar ambas en un solo sitio.
    [RequireComponent(typeof(PlayerHealth), typeof(PlayerStamina))]
    public class PlayerStats : MonoBehaviour
    {
        public PlayerHealth Health { get; private set; }
        public PlayerStamina Stamina { get; private set; }

        // Valores de red: solo válidos con el objeto de red ya creado (tras Spawned).
        public float CurrentHealth => Health.Health;
        public float MaxHealth => Health.MaxHealth;
        public float HealthNormalized => Health.Normalized;
        public float CurrentStamina => Stamina.Stamina;
        public float MaxStamina => Stamina.MaxStamina;
        public float StaminaNormalized => Stamina.Normalized;

        private void Awake()
        {
            Health = GetComponent<PlayerHealth>();
            Stamina = GetComponent<PlayerStamina>();
        }
    }
}
