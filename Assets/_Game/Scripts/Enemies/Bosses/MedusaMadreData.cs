using System;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Enemies.Bosses
{
    // Ritmo y fuerza de los ataques en una fase.
    [Serializable]
    public class MedusaPhaseTuning
    {
        [Tooltip("Pausa entre el final de un ataque y el siguiente (min, max), en s. En ella deriva alrededor del faro.")]
        public Vector2 attackGap = new Vector2(3.5f, 4.5f);
        [Tooltip("Velocidad de la deriva alrededor del faro (m/s sobre su círculo).")]
        [Min(0f)] public float driftSpeed = 1.2f;
        [Tooltip("Cuánto cambia de rumbo entre ataques (grados alrededor del faro, min y max).")]
        public Vector2 driftDegrees = new Vector2(15f, 35f);

        [Header("Golpe de tentáculos")]
        [Tooltip("Daño a cada guardafaros dentro de una zona de impacto.")]
        [Min(0f)] public float slamPlayerDamage = 25f;
        [Tooltip("Integridad que quita al faro cada tentáculo que golpea la cubierta.")]
        [Min(0f)] public float slamIntegrityPerTentacle = 1f;
        [Tooltip("Probabilidad de encadenar un segundo golpe tras una deriva rápida de unos 46° (golpe doble).")]
        [Range(0f, 1f)] public float doubleSlamChance = 0f;

        [Header("Invocar Chispas")]
        [Min(0)] public int summonCount = 3;
        [Tooltip("Segundos mínimos entre dos invocaciones.")]
        [Min(0f)] public float summonCooldown = 20f;

        [Header("Lluvia de niebla (0 = no la usa)")]
        [Min(0)] public int rainCount = 0;
        [Min(0f)] public float rainCooldown = 12f;
    }

    // Datos propios de la Medusa Madre (F3-14). Los usa MedusaMadreBehaviour en el host y MedusaMadreVisual para dibujar.
    // Las posiciones de los puntos (…Offset) son las de reposo del prefab visual (espacio de la raíz: pivote a nivel del
    // mar, +Z hacia el faro); BossBuilder las copia de MedusaMadre_Visual en cada ejecución.
    [CreateAssetMenu(fileName = "MedusaMadreData", menuName = "Faro a la Deriva/Enemies/Medusa Madre Data")]
    public class MedusaMadreData : ScriptableObject
    {
        [Header("Posición")]
        [Tooltip("Distancia del centro de la Medusa al del faro. A 13,5 m los SlamTarget caen a 5,2 m del centro, sobre " +
                 "la cubierta, y el borde del núcleo queda a unos 6,5 m del borde transitable (alcance de la linterna: 7 m).")]
        [Min(8f)] public float standDistance = 13.5f;
        [Tooltip("Profundidad de la que sube al aparecer.")]
        [Min(0f)] public float emergeDepth = 10f;
        [Tooltip("Lo que tarda en emerger (no ataca ni recibe daño).")]
        [Min(0.1f)] public float emergeDuration = 4f;
        [Tooltip("Primer ataque tras emerger.")]
        [Min(0f)] public float firstAttackDelay = 2f;

        [Header("Puntos del prefab visual (copiados por BossBuilder)")]
        public Vector3 slamOffsetLeft = new Vector3(-2.05f, 1.2f, 8.76f);
        public Vector3 slamOffsetRight = new Vector3(2.05f, 1.2f, 8.76f);
        public Vector3 bellOffset = new Vector3(0f, 7.5f, 0f);
        public Vector3 weakPointOffset = new Vector3(0f, 5.2f, 0f);
        public Vector3 summonOffset = new Vector3(0f, 3.8f, 1.2f);

        [Header("Golpe de tentáculos (clip Attack: 2,2 s, impacto a 1,0 s)")]
        [Min(0f)] public float slamImpactTime = 1f;
        [Min(0.1f)] public float slamDuration = 2.2f;
        [Tooltip("Radio de cada zona de impacto (cápsula sobre la cubierta).")]
        [Min(0.1f)] public float slamRadius = 1.1f;
        [Tooltip("Largo de la cápsula desde el SlamTarget hacia el centro del faro.")]
        [Min(0f)] public float slamLength = 2f;
        [Tooltip("Tras el impacto los tentáculos quedan sobre la cubierta este tiempo: las armas pueden golpearlos.")]
        [Min(0f)] public float tentacleWindow = 1.4f;
        [Tooltip("Radio de la zona de daño de cada tentáculo caído (centro: mitad de la cápsula, a la altura del pecho).")]
        [Min(0.1f)] public float tentacleHurtRadius = 1.4f;

        [Header("Invocar / lanzar (clip Summon: 2,0 s, suelta a 1,0 s)")]
        [Min(0f)] public float summonReleaseTime = 1f;
        [Min(0.1f)] public float summonDuration = 2f;
        [Tooltip("Prefab de red de las Chispas invocadas (ChispaGris_Noche: nadan y asaltan la cubierta).")]
        public NetworkObject summonPrefab;
        [Tooltip("Invocadas vivas a la vez como mucho (además del límite global de 40).")]
        [Min(0)] public int maxSummonedAlive = 6;
        [Tooltip("Separación lateral entre las Chispas al caer al agua.")]
        [Min(0f)] public float summonSpread = 1.6f;

        [Header("Lluvia de niebla (fase 2: proyectiles que caen sobre la cubierta)")]
        [Tooltip("Vuelo de cada proyectil desde que lo suelta hasta que cae.")]
        [Min(0.1f)] public float rainFlightTime = 1.4f;
        [Min(0.1f)] public float rainRadius = 1.4f;
        [Min(0f)] public float rainPlayerDamage = 15f;
        [Tooltip("Distancia al centro del faro (min, max) de los puntos de caída al azar.")]
        public Vector2 rainDeckRadius = new Vector2(3.3f, 5.4f);
        [Tooltip("Abanico (grados a cada lado del rumbo de la Medusa) de los puntos de caída al azar.")]
        [Range(0f, 180f)] public float rainHalfArc = 80f;

        [Header("Punto débil (núcleo) y campana")]
        [Tooltip("Radio de la esfera del núcleo (WeakPoint).")]
        [Min(0.1f)] public float weakPointRadius = 1.3f;
        [Tooltip("Radio de la esfera de la campana (BeamTarget).")]
        [Min(0.1f)] public float bellRadius = 4.2f;
        [Tooltip("Daño por segundo mientras alguna luz (linterna o haz) toca el núcleo.")]
        [Min(0f)] public float coreLitDps = 10f;
        [Tooltip("Cada cuánto se comprueba la luz sobre el núcleo y se aplica su daño.")]
        [Min(0.05f)] public float corePulseInterval = 0.2f;

        [Header("Fases")]
        public MedusaPhaseTuning phase1 = new MedusaPhaseTuning();
        public MedusaPhaseTuning phase2 = new MedusaPhaseTuning
        {
            attackGap = new Vector2(1.6f, 2.4f),
            driftSpeed = 1.8f,
            driftDegrees = new Vector2(20f, 45f),
            slamPlayerDamage = 30f,
            slamIntegrityPerTentacle = 1f,
            doubleSlamChance = 0.5f,
            summonCount = 4,
            summonCooldown = 24f,
            rainCount = 6,
            rainCooldown = 11f
        };

        public MedusaPhaseTuning Tuning(int phase) => phase >= 1 ? phase2 : phase1;
    }
}
