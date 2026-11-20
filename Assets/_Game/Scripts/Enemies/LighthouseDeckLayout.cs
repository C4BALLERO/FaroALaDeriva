using System;
using System.Collections.Generic;
using UnityEngine;

namespace FaroALaDeriva.Enemies
{
    // Obstáculo circular sobre la cubierta (espacio local del faro): torre, lámpara, mesa, cofre, escalera del piso 2.
    [Serializable]
    public struct DeckObstacle
    {
        public string name;
        [Tooltip("Rumbo desde el centro del faro (grados, 0 = +Z local, 90 = +X local).")]
        public float bearing;
        [Tooltip("Distancia del centro del obstáculo al centro del faro.")]
        [Min(0f)] public float distance;
        [Tooltip("Radio del círculo que lo envuelve (sin contar el cuerpo del eco).")]
        [Min(0f)] public float radius;
        [Tooltip("Solo cuenta si el faro tiene al menos estos pisos (LighthouseFloors, F3-12). 0 o 1 = siempre. " +
                 "Ej.: la escalera del piso 2.")]
        [Min(0)] public int minFloor;

        public bool IsActive(int floors) => minFloor <= 1 || floors >= minFloor;

        public Vector2 Center
        {
            get
            {
                var rad = bearing * Mathf.Deg2Rad;
                return new Vector2(Mathf.Sin(rad), Mathf.Cos(rad)) * distance;
            }
        }
    }

    // Geometría de la cubierta del faro para los ecos que suben a ella (DeckRaiderBehaviour, F3-06).
    // Todo en el espacio local del faro (el pivote está en el nivel medio del mar). Los valores salen de las
    // constantes de LighthouseBuilder, CraftingBuilder, StorageBuilder y LampBuilder: si cambian, hay que
    // actualizar este asset (Assets/_Game/Data/Enemies/LighthouseDeckLayout.asset).
    // Sin NavMesh: la cubierta se mueve con el faro, los ecos se mueven en 2D local con obstáculos circulares.
    [CreateAssetMenu(fileName = "LighthouseDeckLayout", menuName = "Faro a la Deriva/Enemies/Lighthouse Deck Layout")]
    public class LighthouseDeckLayout : ScriptableObject
    {
        public const int Sides = 8;

        [Header("Cubierta (octógono, cara 0 hacia +Z local)")]
        [Tooltip("Altura local de la cubierta (LighthouseBuilder.DeckTop).")]
        public float deckHeight = 1.2f;
        [Tooltip("Apotema de la cara exterior del casco (LighthouseBuilder.DeckApothem).")]
        [Min(1f)] public float hullApothem = 6.5f;
        [Tooltip("Apotema máxima del centro de un eco sobre la cubierta: cara interior de la barrera (6,1) menos el cuerpo.")]
        [Min(1f)] public float walkApothem = 5.75f;
        [Tooltip("Altura local de lo alto del borde (DeckTop + RailHeight). El salto la supera.")]
        public float railTop = 2.2f;

        [Header("Rampa (los ecos no saltan por encima de ella)")]
        [Tooltip("Rumbo local de la cara de la rampa (RampSide 3 × 45°).")]
        public float rampBearing = 135f;
        [Tooltip("Medio ángulo alrededor de la rampa que se evita al elegir por dónde subir.")]
        [Range(0f, 45f)] public float rampHalfAngle = 14f;

        [Header("Subida a la cubierta")]
        [Tooltip("Distancia fuera del casco a la que deja de nadar y salta.")]
        [Min(0f)] public float leapStartGap = 0.6f;
        [Tooltip("Cuánto dentro de walkApothem aterriza.")]
        [Min(0f)] public float landingInset = 0.4f;
        [Tooltip("Separación mínima (grados) entre los puntos de subida de dos ecos que nadan a la vez.")]
        [Min(0f)] public float entrySpacingDegrees = 5f;

        [Header("Obstáculos (círculos)")]
        public List<DeckObstacle> obstacles = new List<DeckObstacle>();

        [Header("Paseo sin objetivo")]
        [Tooltip("Radio mínimo y máximo (desde el centro) de los puntos de paseo cuando no hay nadie en la cubierta.")]
        public Vector2 wanderRadius = new Vector2(3.6f, 5.3f);

        // Distancia del centro al borde del octógono de apotema 'apothem' en el rumbo dado (grados locales).
        public static float OctagonRadius(float apothem, float bearingDegrees)
        {
            var step = 360f / Sides;
            var delta = Mathf.Repeat(bearingDegrees + step * 0.5f, step) - step * 0.5f;
            return apothem / Mathf.Cos(delta * Mathf.Deg2Rad);
        }

        // Mete un punto (XZ local) dentro del octógono de apotema 'apothem'.
        public static Vector2 ClampInsideOctagon(Vector2 p, float apothem)
        {
            for (var k = 0; k < Sides; k++)
            {
                var rad = k * (360f / Sides) * Mathf.Deg2Rad;
                var n = new Vector2(Mathf.Sin(rad), Mathf.Cos(rad));
                var over = Vector2.Dot(p, n) - apothem;
                if (over > 0f)
                {
                    p -= n * over;
                }
            }
            return p;
        }

        public static bool InsideOctagon(Vector2 p, float apothem)
        {
            for (var k = 0; k < Sides; k++)
            {
                var rad = k * (360f / Sides) * Mathf.Deg2Rad;
                if (Vector2.Dot(p, new Vector2(Mathf.Sin(rad), Mathf.Cos(rad))) > apothem)
                {
                    return false;
                }
            }
            return true;
        }

        public static Vector2 BearingDirection(float bearingDegrees)
        {
            var rad = bearingDegrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(rad), Mathf.Cos(rad));
        }

        public static float BearingOf(Vector2 p)
        {
            return Mathf.Repeat(Mathf.Atan2(p.x, p.y) * Mathf.Rad2Deg, 360f);
        }
    }
}
