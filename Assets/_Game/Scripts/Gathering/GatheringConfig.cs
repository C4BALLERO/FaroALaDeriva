using System.Collections.Generic;
using FaroALaDeriva.Items;
using UnityEngine;

namespace FaroALaDeriva.Gathering
{
    // Datos de diseño y de depuración de la recolección en red (F2-06) y lista de herramientas (F2-07).
    // Lo que da cada nodo (item, golpes, herramienta, regeneración, alcance) está en ResourceNodeData.
    // Tipo y nivel de cada herramienta, en su ToolData.
    [CreateAssetMenu(fileName = "GatheringConfig", menuName = "Faro a la Deriva/Gathering/Gathering Config")]
    public class GatheringConfig : ScriptableObject
    {
        [Header("Herramientas (F2-07)")]
        [Tooltip("Todas las herramientas de recolección. Un item de inventario es una herramienta si su id está aquí.")]
        public ToolData[] tools = new ToolData[0];

        [Header("Herramientas iniciales provisionales (hasta el crafteo, F2-08)")]
        [Tooltip("Cada jugador aparece con starterTools en la barra rápida (solo la primera vez; al reaparecer conserva el inventario).")]
        public bool giveStarterTools = true;

        [Tooltip("En orden: la primera va a starterToolsFirstSlot, la segunda a la ranura siguiente, etc. " +
                 "Si la ranura está ocupada, a la primera libre.")]
        public ToolData[] starterTools = new ToolData[0];

        [Tooltip("Ranura de la barra rápida de la primera herramienta inicial (0–5; 1 = tecla 2). La 0 es del arma inicial.")]
        [Range(0, 5)] public int starterToolsFirstSlot = 1;

        [Header("Golpe")]
        [Tooltip("Segundos mínimos entre dos golpes del mismo jugador (también si el golpe no da nada).")]
        [Min(0.05f)] public float hitCooldown = 0.5f;

        [Tooltip("Altura sobre los pies desde la que se mide el alcance al punto de golpe del nodo (m).")]
        [Min(0f)] public float reachHeight = 1f;

        [Tooltip("Ángulo máximo (grados) entre el frente del jugador (cuerpo o cámara) y el nodo para golpearlo.")]
        [Range(10f, 180f)] public float facingAngle = 80f;

        [Tooltip("Nadando solo se golpean restos flotantes. Actívalo para dejar golpear también árboles y rocas desde el agua.")]
        public bool landNodesWhileSwimming = false;

        [Header("Registro (consola)")]
        [Tooltip("El host escribe en consola cada golpe válido (nodo, jugador, cantidad, golpes restantes).")]
        public bool logHits = true;

        [Tooltip("El host escribe en consola los golpes rechazados (sin herramienta, inventario lleno, Alma...).")]
        public bool logRejected = true;

        [Tooltip("El host escribe en consola los agotados y las regeneraciones.")]
        public bool logStateChanges = true;

        [Header("Aviso de depuración (OnGUI, no es la HUD)")]
        [Tooltip("Muestra al jugador local un aviso breve (\"+1 Madera\", \"Necesitas pico\"). La HUD real es de @ui (F2-10).")]
        public bool showDebugNotice = true;

        [Tooltip("Segundos que dura el aviso en pantalla.")]
        [Min(0.2f)] public float noticeSeconds = 1.6f;

        [Tooltip("Tamaño de letra del aviso.")]
        [Min(8)] public int noticeFontSize = 22;

        [Header("Efecto de golpe en el nodo (local)")]
        [Tooltip("Sacude el nodo en todas las instancias cuando recibe un golpe válido.")]
        public bool hitShake = true;

        [Tooltip("Duración de la sacudida (s).")]
        [Min(0.05f)] public float shakeDuration = 0.3f;

        [Tooltip("Aumento máximo de escala en la sacudida (0,08 = +8 %).")]
        [Range(0f, 0.5f)] public float shakeScale = 0.08f;

        [Tooltip("Inclinación máxima en la sacudida (grados).")]
        [Range(0f, 30f)] public float shakeAngle = 5f;

        [Tooltip("Oscilaciones por segundo de la sacudida.")]
        [Min(1f)] public float shakeFrequency = 18f;

        private Dictionary<ushort, ToolData> _byItemId;

        private void OnEnable() => _byItemId = null;

        // Herramienta del item (false si el item no es una herramienta).
        public bool TryGetTool(ushort itemId, out ToolData tool)
        {
            tool = null;
            if (itemId == ItemStack.EmptyId)
            {
                return false;
            }
            if (_byItemId == null)
            {
                _byItemId = new Dictionary<ushort, ToolData>();
                foreach (var t in tools)
                {
                    if (t != null && t.ItemId != ItemStack.EmptyId && !_byItemId.ContainsKey(t.ItemId))
                    {
                        _byItemId.Add(t.ItemId, t);
                    }
                }
            }
            return _byItemId.TryGetValue(itemId, out tool);
        }

        public ToolData GetTool(ushort itemId) => TryGetTool(itemId, out var tool) ? tool : null;

        // La herramienta de menor nivel de ese tipo que cumple el nivel mínimo (la que pide un nodo). null si no existe.
        public ToolData FindTool(ToolType type, int minTier)
        {
            ToolData best = null;
            foreach (var t in tools)
            {
                if (t != null && t.toolType == type && t.tier >= minTier && (best == null || t.tier < best.tier))
                {
                    best = t;
                }
            }
            return best;
        }

        // Nombre visible de la herramienta que pide un nodo ("Pico de madera"); si aún no existe, el del tipo ("pico").
        public string RequiredToolName(ToolType type, int minTier)
        {
            var tool = type != ToolType.None ? FindTool(type, minTier) : null;
            return tool != null ? tool.DisplayName : TypeName(type);
        }

        // Nombre genérico del tipo de herramienta, en minúscula.
        public static string TypeName(ToolType type)
        {
            switch (type)
            {
                case ToolType.Axe: return "hacha";
                case ToolType.Pickaxe: return "pico";
                case ToolType.Net: return "red";
                default: return "herramienta";
            }
        }

#if UNITY_EDITOR
        private void OnValidate() => _byItemId = null;
#endif
    }
}
