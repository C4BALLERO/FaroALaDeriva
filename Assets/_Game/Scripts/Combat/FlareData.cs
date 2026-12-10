using FaroALaDeriva.Items;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Combat
{
    // Datos de diseño de una bengala (F4-10; GDD §5 "Armas de luz: bengalas (área)"). Consumible que se lanza con el
    // clic (PlayerCombat): el item es la munición (pila) y cada lanzamiento gasta una unidad. El Aceite de Luz se paga
    // en la receta. CombatConfig.flares lista las que existen. Item y modelo en la mano vienen de EquippableData.
    // Vuelo: arco balístico simple calculado por el host (sin predicción) y dibujado con la misma fórmula en todas las
    // instancias (ThrownFlare). Al caer, o al acabarse la mecha en el aire, se enciende: ilumina un cilindro (radio,
    // media altura) durante burnSeconds, quema a los ecos dentro, los aturde una vez y cuenta como luz (LightBeamQuery).
    [CreateAssetMenu(fileName = "FlareData", menuName = "Faro a la Deriva/Combat/Flare Data")]
    public class FlareData : EquippableData
    {
        [Header("Objeto lanzado")]
        [Tooltip("Prefab de red de la bengala lanzada (NetworkObject + ThrownFlare + ThrownFlareVisual).")]
        public NetworkObject projectilePrefab;

        [Header("Lanzamiento (arco)")]
        [Tooltip("Velocidad de salida (m/s).")]
        [Min(1f)] public float throwSpeed = 11f;

        [Tooltip("Ángulo de salida sobre la horizontal (grados), hacia donde mira la cámara (ViewYaw del input).")]
        [Range(0f, 80f)] public float throwPitch = 35f;

        [Tooltip("Gravedad del arco (m/s²).")]
        [Min(0.1f)] public float gravity = 9.81f;

        [Tooltip("Altura de salida sobre los pies (m).")]
        [Min(0f)] public float releaseHeight = 1.5f;

        [Tooltip("Distancia de salida delante del cuerpo (m).")]
        [Min(0f)] public float releaseForward = 0.4f;

        [Tooltip("Segundos entre dos lanzamientos (cadencia compartida con los golpes).")]
        [Min(0.1f)] public float throwCooldown = 0.8f;

        [Tooltip("Mecha: si en estos segundos de vuelo no ha caído, se enciende en el aire (y sigue cayendo).")]
        [Min(0.1f)] public float fuseSeconds = 1.6f;

        [Tooltip("Vuelo máximo (s): pasado este tiempo se da por caída en el mar bajo ella.")]
        [Min(0.5f)] public float maxFlightSeconds = 4f;

        [Header("Área encendida")]
        [Tooltip("Segundos que arde encendida.")]
        [Min(0.5f)] public float burnSeconds = 8f;

        [Tooltip("Radio horizontal del área (m) desde la bengala hasta el borde del eco.")]
        [Min(0.5f)] public float radius = 4.5f;

        [Tooltip("Media altura del área (m): cuenta un eco hasta esta distancia vertical (Bebedor en vuelo, Trepador en la pared).")]
        [Min(0.5f)] public float halfHeight = 4f;

        [Tooltip("Daño al encenderse a cada eco dentro.")]
        [Min(0f)] public float igniteDamage = 12f;

        [Tooltip("Aturdido (s) la primera vez que un eco está dentro (al encenderse o al entrar). Se escala con " +
                 "EnemyData.stunDurationScale (Ahogado ×0,5; jefes inmunes).")]
        [Min(0f)] public float stunSeconds = 1.5f;

        [Tooltip("Daño por pulso de quemadura a cada eco dentro mientras arde.")]
        [Min(0f)] public float burnDamage = 4f;

        [Tooltip("Segundos entre pulsos de quemadura.")]
        [Min(0.1f)] public float burnPulseSeconds = 0.5f;

        [Tooltip("Cuenta como 'dentro de una luz' (LightBeamQuery): ×2 de las armas, núcleo de la Medusa, púas.")]
        public bool countsAsLight = true;

        [Header("Visual (local)")]
        [Tooltip("Color de la llama y de la luz (style.md: armas de luz #FFD34D).")]
        public Color lightColor = new Color(1f, 0.827f, 0.302f, 1f);

        [Tooltip("Intensidad de la luz encendida (style.md: armas de luz 3–3,5).")]
        [Range(0f, 8f)] public float lightIntensity = 3.25f;

        [Tooltip("Alcance de la luz puntual (m). Un poco más que el radio de juego para que el área se lea.")]
        [Min(0.5f)] public float lightRange = 7f;

        [Tooltip("Segundos del fogonazo al encenderse y del fundido al apagarse.")]
        [Min(0.05f)] public float fadeSeconds = 0.6f;

        [Tooltip("Segundos que sigue la bengala (apagada, humeando) antes de que el host la quite.")]
        [Min(0f)] public float linger = 0.8f;

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (item != null && item.Category != ItemCategory.Consumable)
            {
                Debug.LogWarning($"[Combat] {name}: el item '{item.name}' no es de categoría Consumable.", this);
            }
        }
#endif
    }
}
