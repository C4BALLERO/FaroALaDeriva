using FaroALaDeriva.Items;
using UnityEngine;

namespace FaroALaDeriva.Lighthouse
{
    // Datos de diseño de la lámpara de aceite del faro (F2-14; GDD §4 "El Faro": el faro gasta Aceite de Luz cada
    // noche). La lámpara es el punto de carga: con E pasa el Aceite de Luz del inventario al combustible del faro.
    // Cuánto combustible da cada unidad lo dice LighthouseConfig.fuelPerOilUnit (un solo dato para todo el faro).
    // Asset: Assets/_Game/Data/Lighthouse/OilLampConfig.asset (lo crea ArtSource/Gameplay/Lighthouse/LampBuilder.cs).
    [CreateAssetMenu(fileName = "OilLampConfig", menuName = "Faro a la Deriva/Lighthouse/Oil Lamp Config")]
    public class OilLampConfig : ScriptableObject
    {
        [Header("Carga")]
        [Tooltip("Item que se carga en la lámpara (Aceite de Luz, id 5).")]
        public ItemData oilItem;

        [Tooltip("Alcance (m) desde el pecho del jugador al punto de interacción de la lámpara.")]
        [Min(0.5f)] public float interactRange = 2.2f;

        [Tooltip("Margen extra (m) que acepta el host al validar el alcance (latencia, faro balanceándose).")]
        [Min(0f)] public float hostRangeTolerance = 0.75f;

        [Header("Aviso [E] (texto del objeto; la tecla la pone la HUD)")]
        [Tooltip("{0} = unidades de Aceite de Luz que lleva el jugador.")]
        public string promptFormat = "Cargar Aceite de Luz ({0})";

        [Tooltip("Con el depósito lleno. {0} = unidades que lleva el jugador.")]
        public string promptFullFormat = "Depósito lleno · Aceite de Luz ({0})";

        [Header("Indicador visual (local, solo Render)")]
        [Tooltip("Color del aceite en la mirilla y de la llama (style.md 1.4: Aceite de Luz #FFC93C).")]
        [ColorUsage(false, false)] public Color oilColor = new Color(1f, 0.788f, 0.235f);

        [Tooltip("Intensidad HDR de la emisión con el depósito lleno (style.md 1.4: Aceite de Luz 2,6–2,9).")]
        [Min(0f)] public float emissionFull = 2.8f;

        [Tooltip("Intensidad HDR de la emisión con el depósito casi vacío (aún encendido).")]
        [Min(0f)] public float emissionLow = 0.8f;

        [Tooltip("Parpadeo de la llama (fracción de la intensidad). 0 = fija.")]
        [Range(0f, 0.5f)] public float flickerAmount = 0.12f;

        [Tooltip("Velocidad del parpadeo de la llama.")]
        [Min(0f)] public float flickerSpeed = 7f;

        [Tooltip("Velocidad (fracción por segundo) a la que la mirilla y la llama siguen al combustible.")]
        [Min(0.1f)] public float visualLerpSpeed = 1.5f;

        [Header("Registro (consola)")]
        [Tooltip("El host escribe en consola cada carga y cada carga rechazada.")]
        public bool logLoads = true;
    }
}
