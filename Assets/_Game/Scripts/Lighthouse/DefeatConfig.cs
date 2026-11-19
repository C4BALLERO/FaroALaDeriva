using UnityEngine;

namespace FaroALaDeriva.Lighthouse
{
    // Datos de diseño de la derrota (F3-09; GDD §4 "El Faro" y "Ciclo de juego").
    // Asset: Assets/_Game/Data/Lighthouse/DefeatConfig.asset (lo crea ArtSource/Gameplay/Lighthouse/DefeatBuilder.cs).
    // - Combustible a 0: la Bruma inunda el faro y daña a los jugadores cercanos (BrumaFlood).
    // - Integridad a 0: se pierde la noche y se repite desde el amanecer del mismo día (NightRetry).
    [CreateAssetMenu(fileName = "DefeatConfig", menuName = "Faro a la Deriva/Lighthouse/Defeat Config")]
    public class DefeatConfig : ScriptableObject
    {
        [Header("Bruma (combustible a 0)")]
        [Tooltip("Daño por segundo a cada jugador vivo dentro del radio mientras el faro está apagado. " +
                 "Con 4 y 100 de vida, un jugador cae como Alma en 25 s.")]
        [Min(0f)] public float brumaDamagePerSecond = 4f;

        [Tooltip("Cada cuánto llega un golpe de Bruma (s). Debe ser mayor que PlayerConfig.damageInvulnerability (0,5 s): " +
                 "si no, parte del daño se pierde. Daño por golpe = daño/s × intervalo.")]
        [Min(0.05f)] public float brumaPulseSeconds = 1f;

        [Tooltip("Radio horizontal (m) desde el centro del faro. Cubre la cubierta (apotema 6,5 m), la torre a cualquier " +
                 "altura y el agua pegada al casco. Quien nada más lejos no recibe daño.")]
        [Min(0f)] public float brumaRadius = 12f;

        [Tooltip("La Bruma solo inunda de noche (de día el sol la mantiene lejos). El combustible solo se gasta de noche: " +
                 "si se acaba, la Bruma para al amanecer y vuelve al anochecer si nadie recarga.")]
        public bool brumaOnlyAtNight = true;

        [Header("Bruma: efecto local (provisional, @mundo/@audio)")]
        [Tooltip("Tinte a pantalla completa del jugador local dentro de la Bruma (alfa = intensidad máxima).")]
        public Color brumaTint = new Color(0.32f, 0.3f, 0.42f, 0.35f);

        [Tooltip("Segundos para que el tinte aparezca o desaparezca.")]
        [Min(0.01f)] public float brumaTintFadeSeconds = 1.2f;

        [Tooltip("Dibuja el tinte (OnGUI). Apagar cuando @mundo o @audio tengan su efecto propio.")]
        public bool showBrumaTint = true;

        [Header("Derrumbe (integridad a 0)")]
        [Tooltip("Pausa (s reales) entre el derrumbe y la vuelta al amanecer. Los ecos de la oleada se disuelven al empezar.")]
        [Min(0f)] public float collapsePauseSeconds = 4f;

        [Tooltip("Al repetir la noche, los jugadores vivos también recuperan vida y estamina (los Almas siempre reviven).")]
        public bool restoreAliveOnRetry = true;

        [Header("Registro")]
        [Tooltip("Escribe en consola los cambios de la Bruma, el derrumbe y la instantánea del amanecer.")]
        public bool logChanges = true;
    }
}
