using System;
using System.Collections.Generic;
using FaroALaDeriva.Crafting;
using UnityEngine;

namespace FaroALaDeriva.Lighthouse
{
    // Un piso construible del faro (GDD §4 "Pisos": cada piso cuesta recursos y desbloquea una función).
    [Serializable]
    public class LighthouseFloorDefinition
    {
        [Tooltip("Número del piso (2 = Taller). El 1 (Base) existe siempre y no se construye.")]
        [Min(2)] public int floor = 2;

        [Tooltip("Nombre visible (aviso \"[E] Construir ...\" y avisos de la HUD).")]
        public string displayName = "Taller";

        [Tooltip("Coste que paga quien construye, de su inventario (máx. 4 ingredientes, sin repetir item).")]
        public List<RecipeIngredient> cost = new List<RecipeIngredient>();
    }

    // Datos de diseño de los pisos del faro (F3-12). El estado (pisos construidos) es [Networked] en LighthouseFloors.
    [CreateAssetMenu(fileName = "LighthouseFloorsConfig", menuName = "Faro a la Deriva/Lighthouse/Lighthouse Floors Config")]
    public class LighthouseFloorsConfig : ScriptableObject
    {
        [Header("Pisos construibles (en orden)")]
        [Tooltip("Pisos que se pueden construir, del 2 en adelante. Los pisos 3–4 llegan en F4.")]
        public List<LighthouseFloorDefinition> floors = new List<LighthouseFloorDefinition>();

        [Header("Punto de construcción (E)")]
        [Tooltip("Alcance (m) desde el pecho del jugador al punto de construcción.")]
        [Min(0.5f)] public float interactRange = 2.5f;

        [Tooltip("Margen extra (m) que acepta el host al validar el alcance (latencia, faro balanceándose).")]
        [Min(0f)] public float hostRangeTolerance = 0.75f;

        [Tooltip("Aviso: {0} = nombre del piso, {1} = número, {2} = coste con lo que lleva el jugador local.")]
        public string promptFormat = "Construir piso {1}: {0} ({2})";

        [Tooltip("Una pieza del coste en el aviso: {0} = item, {1} = lo que lleva, {2} = lo que pide.")]
        public string promptCostFormat = "{0} {1}/{2}";

        [Tooltip("Separador entre piezas del coste en el aviso.")]
        public string promptCostSeparator = " · ";

        [Header("Registro (consola)")]
        public bool logChanges = true;

        public int MaxFloor
        {
            get
            {
                var max = 1;
                foreach (var definition in floors)
                {
                    if (definition != null && definition.floor > max)
                    {
                        max = definition.floor;
                    }
                }
                return max;
            }
        }

        // Definición de un piso (null si no es construible).
        public LighthouseFloorDefinition Get(int floor)
        {
            foreach (var definition in floors)
            {
                if (definition != null && definition.floor == floor)
                {
                    return definition;
                }
            }
            return null;
        }
    }
}
