using System.Collections.Generic;
using FaroALaDeriva.Crafting;
using FaroALaDeriva.World;
using UnityEngine;

namespace FaroALaDeriva.Boat
{
    // Datos de diseño del bote de remos (F3-10): remo, flotación, choques, asientos, bajada y botadura en el amarre.
    // Asset: Assets/_Game/Data/Boat/BoatConfig.asset (lo crea ArtSource/Gameplay/Boat/BoatBuilder.cs).
    [CreateAssetMenu(fileName = "BoatConfig", menuName = "Faro a la Deriva/Boat/Boat Config")]
    public class BoatConfig : ScriptableObject
    {
        [Header("Remo (input del remero: W/S avanza y retrocede, A/D gira)")]
        [Tooltip("Velocidad máxima hacia delante (m/s). Nadando se va a 2 m/s.")]
        [Min(0f)] public float maxForwardSpeed = 4f;
        [Tooltip("Velocidad máxima marcha atrás (m/s).")]
        [Min(0f)] public float maxReverseSpeed = 1.6f;
        [Tooltip("Aceleración al remar (m/s²).")]
        [Min(0.01f)] public float acceleration = 2f;
        [Tooltip("Frenado por el agua sin remar (m/s²).")]
        [Min(0.01f)] public float drag = 1f;
        [Tooltip("Frenado de la deriva lateral (m/s²): el casco no resbala de lado.")]
        [Min(0.01f)] public float lateralDrag = 4f;
        [Tooltip("Giro máximo (°/s) a toda velocidad.")]
        [Min(0f)] public float maxTurnRate = 60f;
        [Tooltip("Fracción del giro máximo con el bote parado (se puede girar sobre sí mismo, más lento).")]
        [Range(0f, 1f)] public float turnInPlaceFactor = 0.6f;
        [Tooltip("Aceleración del giro (°/s²).")]
        [Min(0.01f)] public float turnAcceleration = 180f;

        [Header("Flotación (misma altura de gameplay que el faro, por tick)")]
        [Tooltip("Distancia del centro a proa y popa donde se mide el mar (m).")]
        [Min(0.1f)] public float floatHalfLength = 1.4f;
        [Tooltip("Distancia del centro a cada costado donde se mide el mar (m).")]
        [Min(0.1f)] public float floatHalfBeam = 0.6f;
        [Tooltip("Altura del pivote (línea de flotación) sobre el agua (m).")]
        public float restHeight = 0f;
        [Range(0f, 1f)] public float heaveResponse = 1f;
        [Range(0f, 1f)] public float tiltResponse = 0.8f;
        [Min(0f)] public float maxTiltDegrees = 10f;

        [Header("Choques (cápsula horizontal en la línea de flotación)")]
        [Tooltip("Radio de la cápsula (media manga, m).")]
        [Min(0.1f)] public float hullRadius = 0.7f;
        [Tooltip("Media eslora de la cápsula, de punta a punta (m).")]
        [Min(0.1f)] public float hullHalfLength = 1.7f;
        [Tooltip("Altura del eje de la cápsula sobre el pivote (m).")]
        public float hullCenterHeight = 0.2f;
        [Tooltip("Capas con las que choca el bote (faro, islas, otros botes). Los jugadores nunca lo frenan.")]
        public LayerMask collisionMask = (1 << 0) | (1 << 2);
        [Tooltip("Pasadas para sacar el casco de lo que pisa en un tick.")]
        [Range(1, 6)] public int depenetrationIterations = 3;
        [Tooltip("Velocidad contra el obstáculo (m/s) a partir de la que cuenta como golpe (evento OnBump, audio).")]
        [Min(0f)] public float bumpSpeed = 1.2f;

        [Header("Asientos y subir")]
        [Tooltip("Alcance (m) desde el pecho del jugador al punto de subida (centro del bote).")]
        [Min(0.5f)] public float boardRange = 3f;
        [Tooltip("Margen (m) que el host añade al alcance al validar (el cliente lo mide con su predicción).")]
        [Min(0f)] public float boardRangeTolerance = 0.75f;
        [Tooltip("Altura del punto de subida sobre el pivote (m).")]
        public float interactHeight = 0.4f;

        [Header("Bajar")]
        [Tooltip("Distancias (m) desde el asiento donde se busca suelo para bajar, de cerca a lejos.")]
        public float[] exitDistances = { 1.4f, 2.2f, 3f, 4f, 5f };
        [Tooltip("Direcciones probadas alrededor del bote en cada distancia.")]
        [Range(4, 16)] public int exitDirections = 8;
        [Tooltip("Desde qué altura sobre el asiento se lanza el rayo hacia abajo (m).")]
        [Min(0.5f)] public float exitProbeHeight = 2.6f;
        [Tooltip("Longitud del rayo hacia abajo (m).")]
        [Min(0.5f)] public float exitProbeDepth = 5f;
        [Tooltip("El suelo debe quedar al menos esto por encima del mar para bajar a tierra (m).")]
        public float exitMinAboveSea = 0.1f;
        [Tooltip("Inclinación máxima del suelo para bajar (normal.y mínima).")]
        [Range(0f, 1f)] public float exitMinNormalY = 0.6f;
        [Tooltip("Sin tierra cerca: distancia lateral del asiento al punto de agua donde queda nadando (m).")]
        [Min(0.5f)] public float waterExitDistance = 1.5f;
        [Tooltip("Capas que cuentan como suelo para bajar (faro, islas). La del bote (Ignore Raycast) no.")]
        public LayerMask exitGroundMask = 1 << 0;

        [Header("Amarre y botadura (reponer el bote)")]
        [Tooltip("Coste de botar un bote nuevo en el amarre del faro.")]
        public List<RecipeIngredient> buildCost = new List<RecipeIngredient>();
        [Tooltip("Botes como máximo en el mar. Al botar uno de más se pierde el más lejano sin nadie dentro.")]
        [Min(1)] public int maxBoats = 2;
        [Tooltip("Si hay un bote a menos de esto (m) del amarre, no se puede botar otro.")]
        [Min(0f)] public float dockFreeRadius = 6f;
        [Tooltip("Alcance (m) desde el pecho al punto del amarre en la cubierta.")]
        [Min(0.5f)] public float dockInteractRange = 2.5f;

        [Header("Amarrado al faro navegando (F4-02)")]
        [Tooltip("Un bote vacío a menos de esto (m, en el plano) del punto de amarre va atado: sigue al faro cuando navega. " +
                 "Con alguien dentro o más lejos, no (se queda donde está). 0 = nunca.")]
        [Min(0f)] public float mooringFollowRadius = 4f;
        [Tooltip("Velocidad (m/s) con la que un bote atado vuelve a su sitio exacto junto al casco.")]
        [Min(0f)] public float mooringPullSpeed = 0.6f;
        [Tooltip("Giro (°/s) con el que un bote atado se pone paralelo al casco.")]
        [Min(0f)] public float mooringTurnSpeed = 15f;

        [Header("Textos del aviso [E]")]
        public string promptBoardRower = "Subir al bote (remar)";
        public string promptBoardPassenger = "Subir al bote";
        public string promptLeave = "Bajar del bote";
        [Tooltip("{0} = coste (\"10 Madera\").")]
        public string promptBuildFormat = "Botar un bote nuevo ({0})";

        [Header("Depuración")]
        public bool logBoat = true;

        // Parámetros de flotación para SeaFloat.
        public SeaFloat.Hull GetHull() => new SeaFloat.Hull
        {
            HalfLength = floatHalfLength,
            HalfBeam = floatHalfBeam,
            RestHeight = restHeight,
            HeaveResponse = heaveResponse,
            TiltResponse = tiltResponse,
            MaxTiltDegrees = maxTiltDegrees
        };

        private void OnValidate()
        {
            if (exitDistances == null || exitDistances.Length == 0)
            {
                exitDistances = new[] { 1.4f, 2.2f, 3f, 4f, 5f };
            }
        }
    }
}
