using FaroALaDeriva.Items;
using UnityEngine;

namespace FaroALaDeriva.UI
{
    // Ajustes del tutorial de Vela (F3-15): prefab, colocación junto a la lámpara, umbrales de cada paso, teclas y
    // dónde se guarda que ya se hizo. Los textos van en UiTexts (cabecera "Vela: tutorial"); el estilo del bocadillo,
    // en Hud.uss. Asset: Assets/_Game/Data/UI/VelaTutorialConfig.asset (lo crea ArtSource/UI/VelaTutorialBuilder.cs y
    // lo enlaza desde HudConfig.velaTutorial).
    [CreateAssetMenu(fileName = "VelaTutorialConfig", menuName = "Faro a la Deriva/UI/Vela Tutorial Config")]
    public class VelaTutorialConfig : ScriptableObject
    {
        [Header("General")]
        [Tooltip("Apagado: ni tutorial ni Vela (para pruebas de otras áreas).")]
        public bool enabledInGame = true;
        [Tooltip("Vela sigue en la lámpara después del tutorial (habla al cambiar de zona y anuncia humores en tareas " +
                 "futuras). Apagado: solo aparece mientras dura el tutorial.")]
        public bool keepVelaAfterTutorial = true;
        [Tooltip("Clave de PlayerPrefs donde se guarda que el tutorial ya se completó o se saltó (1).")]
        public string donePrefsKey = "FaroALaDeriva.Tutorial.VelaDone";

        [Header("Vela (prefab visual local, sin red)")]
        public GameObject velaPrefab;
        [Tooltip("Posición de reposo en el espacio local de la lámpara de aceite (≈ 0,3 m sobre el farolillo).")]
        public Vector3 homeOffset = new Vector3(-0.05f, 1.55f, 0.05f);
        [Tooltip("Escala del prefab (hasta ×1,5 sin romper nada; el rango de la luz se escala a la vez).")]
        [Range(0.5f, 1.5f)] public float scale = 1.3f;
        [Tooltip("Velocidad de vuelo (m/s). El blend tree cubre de 0,5 a 5.")]
        [Range(0.5f, 5f)] public float flySpeed = 3f;
        [Tooltip("Distancia (m) a la que se considera que ha llegado.")]
        [Min(0.01f)] public float arriveDistance = 0.08f;
        [Tooltip("Al señalar la mesa, se coloca a esta altura sobre su punto de uso.")]
        public Vector3 stationOffset = new Vector3(0f, 0.6f, 0f);
        [Tooltip("Durante el tutorial acompaña al jugador mientras esté a menos de esto (m) de la lámpara; más lejos " +
                 "(en una isla) se queda en la lámpara y el bocadillo va fijo.")]
        [Min(0f)] public float followLeash = 28f;
        [Tooltip("Al acompañar: altura sobre los pies del jugador (m).")]
        public float followHeight = 2.1f;
        [Tooltip("Al acompañar: separación a la derecha de la cámara (m).")]
        public float followSide = 0.9f;
        [Tooltip("Más lejos de la cámara que esto, se apaga su luz puntual (cuenta en el límite de 8 luces).")]
        [Min(1f)] public float lightCullDistance = 30f;

        [Header("Bocadillo")]
        [Tooltip("Con Vela en pantalla y más cerca que esto (m), el bocadillo sale de su SpeechAnchor; si no, va fijo " +
                 "a la izquierda de la pantalla.")]
        [Min(1f)] public float anchorMaxDistance = 18f;
        [Tooltip("Separación vertical (px de referencia) entre SpeechAnchor y la punta del bocadillo.")]
        public float anchorGap = 18f;
        [Tooltip("Segundos que se ve la línea de \"paso hecho\" antes del siguiente paso.")]
        [Min(0.5f)] public float doneLineSeconds = 3.2f;
        [Tooltip("Segundos que se ven los consejos sueltos (al nadar, al subir al bote...).")]
        [Min(0.5f)] public float tipSeconds = 5f;
        [Tooltip("Segundos para pulsar otra vez la tecla de saltar y confirmar.")]
        [Min(0.5f)] public float skipConfirmSeconds = 4f;

        [Header("Teclas (rutas del Input System; el mando se puede añadir aquí)")]
        public string[] continueBindings = { "<Keyboard>/f", "<Gamepad>/dpad/up" };
        public string[] skipBindings = { "<Keyboard>/f1", "<Gamepad>/dpad/down" };

        [Header("Paso 2: moverse y mirar")]
        [Tooltip("Metros recorridos (horizontal, acumulado).")]
        [Min(0f)] public float moveDistance = 6f;
        [Tooltip("Grados de giro de cámara (acumulado).")]
        [Min(0f)] public float lookDegrees = 90f;

        [Header("Paso 3: llegar a una isla")]
        [Tooltip("Margen (m) sobre el radio de la isla para contar que se ha llegado.")]
        [Min(0f)] public float islandMargin = 1.5f;

        [Header("Paso 4: recolectar")]
        [Tooltip("Items que cuentan para el paso. Vacío: cualquier recolección.")]
        public ItemData[] gatherItems = new ItemData[0];
    }
}
