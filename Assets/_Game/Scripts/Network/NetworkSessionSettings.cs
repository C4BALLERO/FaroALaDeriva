using FaroALaDeriva.Items;
using UnityEngine;

namespace FaroALaDeriva.Network
{
    // Datos de diseño de la conexión: jugadores, código de sala y escenas.
    [CreateAssetMenu(fileName = "NetworkSessionSettings", menuName = "Faro a la Deriva/Network/Session Settings")]
    public class NetworkSessionSettings : ScriptableObject
    {
        [Header("Sala")]
        [Tooltip("Máximo de jugadores por partida (anfitrión incluido).")]
        [Min(1)] public int maxPlayers = 4;

        [Tooltip("Longitud del código de sala que se muestra y se escribe para unirse.")]
        [Min(3)] public int sessionCodeLength = 5;

        [Tooltip("Caracteres permitidos en el código. Sin 0/O ni 1/I para evitar confusiones.")]
        public string sessionCodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

        [Tooltip("Reintentos con un código nuevo si el generado ya existe.")]
        [Min(1)] public int hostCodeAttempts = 3;

        [Header("Escenas (deben estar en Build Settings)")]
        [Tooltip("Escena del menú a la que se vuelve al desconectarse.")]
        public string menuScenePath = "Assets/_Game/Scenes/Bootstrap.unity";

        [Tooltip("Escena de juego que el anfitrión carga como escena de red.")]
        public string gameScenePath = "Assets/_Game/Scenes/Mar.unity";

        [Header("Datos de juego")]
        [Tooltip("Catálogo de items (id -> ItemData). Acceso global: NetworkLauncher.Instance.Settings.itemDatabase.")]
        public ItemDatabase itemDatabase;

        [Tooltip("Catálogo de recetas (id -> RecipeData, F2-08). Acceso global: NetworkLauncher.Instance.Settings.recipeDatabase.")]
        public FaroALaDeriva.Crafting.RecipeDatabase recipeDatabase;

        [Header("Solo editor (pruebas)")]
        [Tooltip("Con Multiplayer Play Mode: los clones se unen solos a la sala que cree el editor principal.")]
        public bool editorAutoJoinMppmClones = true;

        [Tooltip("Al darle a Play en el editor principal se arranca una partida sin conexión (GameMode.Single), " +
                 "sin pasar por el menú. Para probar gameplay sin internet; no prueba la red.")]
        public bool editorStartOfflineOnPlay = false;
    }
}
