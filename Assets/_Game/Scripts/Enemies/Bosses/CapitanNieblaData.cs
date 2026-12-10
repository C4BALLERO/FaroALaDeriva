using System;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Enemies.Bosses
{
    // Ritmo y fuerza de los ataques en una fase del Capitán de Niebla (F4-11).
    [Serializable]
    public class CapitanPhaseTuning
    {
        [Tooltip("Pausa entre el final de un ataque y el siguiente (min, max), en s.")]
        public Vector2 attackGap = new Vector2(3f, 4f);
        [Tooltip("Velocidad de deriva alrededor del faro (m/s sobre su círculo).")]
        [Min(0f)] public float driftSpeed = 1.4f;
        [Tooltip("Cuánto cambia de rumbo entre ataques (grados alrededor del faro, min y max).")]
        public Vector2 driftDegrees = new Vector2(20f, 40f);

        [Header("Tajo (ataque cuerpo a cuerpo con espada de niebla)")]
        [Tooltip("Daño a cada guardafaros dentro de la zona del tajo.")]
        [Min(0f)] public float slashDamage = 30f;
        [Tooltip("Desde el inicio del tajo hasta el impacto (clip Attack: impacto a 0,88 s).")]
        [Min(0f)] public float slashImpactTime = 0.88f;
        [Tooltip("Duración del tajo (el Capitán no se mueve).")]
        [Min(0f)] public float slashDuration = 1.6f;
        [Tooltip("Radio del área del tajo (cápsula sobre la cubierta).")]
        [Min(0.1f)] public float slashRadius = 1.6f;
        [Tooltip("Largo de la cápsula del tajo desde el punto de partida hacia el centro del faro.")]
        [Min(0f)] public float slashLength = 3f;
        [Tooltip("Integridad que quita al faro por cada tajo que golpea la cubierta.")]
        [Min(0f)] public float slashIntegrity = 1f;

        [Tooltip("Probabilidad de encadenar un segundo tajo tras una deriva rápida de unos 46° (golpe doble).")]
        [Range(0f, 1f)] public float doubleSlashChance = 0f;

        [Header("Invocación de niebla (invoca ecos de la Zona 2)")]
        [Min(0)] public int summonCount = 2;
        [Tooltip("Segundos mínimos entre dos invocaciones.")]
        [Min(0f)] public float summonCooldown = 16f;
        [Tooltip("Invocadas vivas a la vez como mucho (además del límite global de 40).")]
        [Min(0)] public int maxSummonedAlive = 4;
    }

    // Datos propios del Capitán de Niebla (F4-11). Los usa CapitanNieblaBehaviour en el host y
    // CapitanNieblaVisual para dibujar. Las posiciones de los puntos (…Offset) son las de reposo
    // del prefab visual Capitán de Niebla_Visual (espacio de la raíz: pivote a nivel del mar, +Z hacia el faro).
    [CreateAssetMenu(fileName = "CapitanNieblaData", menuName = "Faro a la Deriva/Enemies/Capitán de Niebla Data")]
    public class CapitanNieblaData : ScriptableObject
    {
        [Header("Posición")]
        [Tooltip("Distancia del centro del Capitán al del faro. A 14 m los tajos alcanzan la cubierta.")]
        [Min(8f)] public float standDistance = 14f;
        [Tooltip("Profundidad de la que aparece al emerger (no hay clip de entrada: se materializa en su sitio).")]
        [Min(0f)] public float emergeDepth = 2.2f;
        [Tooltip("Lo que tarda en aparecer (inmune mientras tanto).")]
        [Min(0.1f)] public float emergeDuration = 2.4f;
        [Tooltip("Primer ataque tras aparecer.")]
        [Min(0f)] public float firstAttackDelay = 1.5f;

        [Header("Puntos del prefab visual (copiados por el builder)")]
        public Vector3 slashStart = new Vector3(2.2f, 1.4f, 8.2f);
        public Vector3 bellOffset = new Vector3(0f, 6f, 0f);
        public float bellRadius = 2.2f;
        public Vector3 summonOrigin = new Vector3(0f, 3f, 1.5f);

        [Header("Invocación (clip Summon: suelta entre 0,6 y 1,4 s)")]
        [Min(0f)] public float summonReleaseTime = 1f;
        [Min(0.1f)] public float summonDuration = 2f;
        [Tooltip("Prefab de red de los ecos invocados (Bebedor de Luz o Trepador de la Zona 2).")]
        public NetworkObject summonPrefab;
        [Min(0)] public int maxSummonedAlive = 4;

        [Header("Fases")]
        public CapitanPhaseTuning phase1 = new CapitanPhaseTuning();
        public CapitanPhaseTuning phase2 = new CapitanPhaseTuning
        {
            attackGap = new Vector2(1.8f, 2.6f),
            driftSpeed = 2f,
            driftDegrees = new Vector2(25f, 50f),
            slashDamage = 35f,
            slashImpactTime = 0.8f,
            slashDuration = 1.4f,
            slashRadius = 1.9f,
            slashLength = 3.5f,
            slashIntegrity = 1f,
            summonCount = 3,
            summonCooldown = 14f,
        };

        public CapitanPhaseTuning Tuning(int phase) => phase >= 1 ? phase2 : phase1;
    }
}
