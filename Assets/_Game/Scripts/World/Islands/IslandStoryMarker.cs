using UnityEngine;

namespace FaroALaDeriva.World.Islands
{
    // Marcador VACÍO del sitio de la historia de una isla especial fija (F3-11): aquí irán la bitácora y la receta
    // clave de la isla (GDD: "con historia y una receta clave"). Sin lógica ni red: lo rellena F5-10.
    // F5-10: buscarlo con FixedIsland.Story (o FindObjectsByType) y colgar aquí el objeto de la bitácora
    // (IInteractable) y la receta que desbloquea. La posición ya está elegida en un sitio visible de la isla.
    public class IslandStoryMarker : MonoBehaviour
    {
        [Tooltip("Id estable del sitio (lo usará la bitácora de F5-10). P. ej. Z1_PlayaTropical_Historia.")]
        [SerializeField] private string storyId = "Z1_Historia";
        [Tooltip("Nota de diseño para F5-10: qué cuenta este sitio. No se muestra en el juego.")]
        [TextArea(2, 5)] [SerializeField] private string designNote = "";
        [Tooltip("Receta clave que desbloqueará la bitácora (vacío hasta F5-10).")]
        [SerializeField] private string keyRecipeId = "";

        public string StoryId => storyId;
        public string DesignNote => designNote;
        public string KeyRecipeId => keyRecipeId;

#if UNITY_EDITOR
        public void EditorSetup(string id, string note)
        {
            storyId = id;
            designNote = note;
        }

        private void OnDrawGizmos()
        {
            var p = transform.position;
            Gizmos.color = new Color(0.95f, 0.85f, 0.3f);
            Gizmos.DrawWireCube(p + Vector3.up * 0.6f, new Vector3(0.6f, 1.2f, 0.6f));
            Gizmos.DrawLine(p, p + transform.forward * 1.2f);
        }
#endif
    }
}
