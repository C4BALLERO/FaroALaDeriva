using FaroALaDeriva.Items;
using UnityEngine;

namespace FaroALaDeriva.Enemies
{
    // Datos de diseño de un tipo de eco. EnemyBrain los lee en el host; EnemyVisual solo los tiempos visuales.
    // Distancias en metros, tiempos en segundos, velocidades en m/s.
    [CreateAssetMenu(fileName = "EnemyData", menuName = "Faro a la Deriva/Enemies/Enemy Data")]
    public class EnemyData : ScriptableObject
    {
        [Header("General")]
        public string displayName = "Eco";
        [Tooltip("Prefab visual (Animator + modelo). Lo anida el builder dentro del prefab de red.")]
        public GameObject visualPrefab;

        [Header("Vida")]
        [Min(1f)] public float maxHealth = 30f;

        [Header("Cuerpo")]
        [Tooltip("Radio de la esfera de colisión / navegación.")]
        [Min(0.05f)] public float bodyRadius = 0.3f;
        [Tooltip("Altura del centro del cuerpo sobre los pies.")]
        [Min(0f)] public float bodyCenterHeight = 0.3f;
        [Tooltip("Radio de la hurtbox (trigger) para armas futuras: algo mayor que el cuerpo para que las púas cuenten.")]
        [Min(0.05f)] public float hurtboxRadius = 0.35f;

        [Header("Movimiento")]
        [Tooltip("Velocidad al perseguir.")]
        [Min(0f)] public float chaseSpeed = 5.5f;
        [Tooltip("Velocidad al patrullar.")]
        [Min(0f)] public float patrolSpeed = 2f;
        [Tooltip("Aceleración horizontal.")]
        [Min(0.1f)] public float acceleration = 30f;
        [Tooltip("Giro máximo (grados/s).")]
        [Min(1f)] public float turnSpeed = 720f;
        [Tooltip("Cada cuánto se recalcula la ruta al perseguir.")]
        [Min(0.05f)] public float repathInterval = 0.25f;

        [Header("Patrulla (alrededor de su punto de aparición)")]
        [Min(0f)] public float patrolRadius = 4f;
        [Tooltip("Espera en cada punto de patrulla (min, max).")]
        public Vector2 patrolWait = new Vector2(1f, 3f);

        [Header("Detección")]
        [Tooltip("Distancia a la que detecta a un jugador.")]
        [Min(0f)] public float detectionRadius = 10f;
        [Tooltip("Distancia a la que deja de perseguir.")]
        [Min(0f)] public float loseTargetRadius = 16f;
        [Tooltip("Pide línea de visión para detectar.")]
        public bool requireLineOfSight = true;
        [Tooltip("Altura de los ojos para la línea de visión.")]
        [Min(0f)] public float eyeHeight = 0.35f;
        [Tooltip("Cada cuánto busca objetivo (escalonado entre enemigos).")]
        [Min(0.05f)] public float senseInterval = 0.2f;
        [Tooltip("Tiempo sin ver al objetivo antes de rendirse.")]
        [Min(0f)] public float lostSightMemory = 3f;
        [Tooltip("Tiempo con el objetivo fuera de su isla (nadando, en el faro) antes de volver a patrullar.")]
        [Min(0f)] public float unreachableGiveUp = 0.75f;

        [Header("Ataque")]
        [Tooltip("Distancia centro a centro para empezar un ataque.")]
        [Min(0f)] public float attackRange = 1f;
        [Tooltip("Margen extra en el impacto: si el objetivo se alejó más que attackRange + esto, el golpe falla.")]
        [Min(0f)] public float attackReach = 0.4f;
        [Tooltip("Daño por golpe: a la vida del jugador (Chispa) o a la integridad del faro (Trepador).")]
        [Min(0f)] public float attackDamage = 8f;
        [Tooltip("Desde el inicio del ataque hasta el impacto (el salto del clip llega al frente a los 0,26 s).")]
        [Min(0f)] public float attackImpactTime = 0.26f;
        [Tooltip("Duración del ataque (el enemigo no se mueve). El clip dura 0,5 s.")]
        [Min(0f)] public float attackDuration = 0.5f;
        [Tooltip("Tiempo entre el inicio de dos ataques del mismo enemigo (>= attackDuration).")]
        [Min(0f)] public float attackCooldown = 1.3f;
        [Tooltip("Variación aleatoria añadida a cada cadencia (0..x).")]
        [Min(0f)] public float attackCooldownJitter = 0.5f;

        [Header("Grupo (enjambre)")]
        [Tooltip("Radio del anillo alrededor del objetivo en el que se reparten.")]
        [Min(0f)] public float groupRingRadius = 0.9f;
        [Tooltip("Cuántos del grupo pueden estar atacando al mismo objetivo a la vez.")]
        [Min(1)] public int groupMaxSimultaneousAttackers = 2;
        [Tooltip("Separación mínima entre el inicio de dos ataques del grupo al mismo objetivo.")]
        [Min(0f)] public float groupAttackStagger = 0.4f;
        [Tooltip("Distancia a la que se empujan entre ellos para no amontonarse.")]
        [Min(0f)] public float separationRadius = 0.8f;
        [Min(0f)] public float separationStrength = 3f;

        [Header("Escalada (Trepador, ver TrepadorBehaviour)")]
        [Tooltip("Velocidad nadando hacia el faro.")]
        [Min(0f)] public float swimSpeed = 2f;
        [Tooltip("Velocidad trepando por la pared del faro.")]
        [Min(0f)] public float climbSpeed = 1.5f;
        [Tooltip("El pivote (los pies) va esto por debajo de la superficie del mar al nadar.")]
        [Min(0f)] public float swimDepth = 0.3f;
        [Tooltip("Distancia a la pared a la que deja de nadar y se agarra.")]
        [Min(0f)] public float grabDistance = 0.5f;
        [Tooltip("Tiempo para pasar de nadar a estar pegado a la pared (gira la raíz 90°).")]
        [Min(0.01f)] public float grabDuration = 0.35f;
        [Tooltip("Altura del pivote sobre el nivel medio del mar (espacio local del faro) a la que se para y ataca. " +
                 "Cubierta a 1,2 m y borde hasta 2,2 m: a 1,8 m asoma la cabeza y las garras por encima del borde.")]
        public float wallAttackHeight = 1.8f;
        [Tooltip("Altura (local del faro) del rayo que busca la pared al elegir dónde trepar (bajo la cubierta).")]
        public float wallProbeHeight = 0.5f;
        [Tooltip("Si el rayo no encuentra pared, radio de reserva del casco (apotema del octógono).")]
        [Min(0.5f)] public float wallFallbackRadius = 6.5f;
        [Tooltip("Separación mínima (grados alrededor del faro) entre los puntos de dos Trepadores.")]
        [Min(0f)] public float wallSpacingDegrees = 12f;
        [Tooltip("Aturdido en la pared (haz con aturdido, linterna) = se suelta y cae al agua; luego vuelve a nadar.")]
        public bool fallOnStun = true;
        [Tooltip("Velocidad hacia fuera de la pared al soltarse.")]
        [Min(0f)] public float fallOutwardSpeed = 1.5f;
        [Tooltip("Mínimo de segundos entre dos avisos en la HUD del mismo Trepador (si cae y vuelve a subir).")]
        [Min(0f)] public float climbNoticeCooldown = 15f;

        [Header("Asalto a la cubierta (Chispa de noche, ver DeckRaiderBehaviour; usa también swimSpeed y swimDepth)")]
        [Tooltip("Duración del salto del agua a la cubierta por encima del borde.")]
        [Min(0.1f)] public float deckLeapDuration = 0.75f;
        [Tooltip("Altura máxima del salto (espacio local del faro). El borde llega a 2,2 m.")]
        public float deckLeapApex = 3f;
        [Tooltip("Con el objetivo a más de esto (m) va directo a él; más cerca ocupa su hueco del anillo.")]
        [Min(0f)] public float deckRingApproach = 3f;

        [Header("Golpes, aturdido y muerte")]
        [Tooltip("Al recibir daño se queda quieto este tiempo (0 = no se frena).")]
        [Min(0f)] public float hitStaggerDuration = 0.15f;
        [Tooltip("Aturdido por defecto si Stun() no indica duración.")]
        [Min(0f)] public float stunDuration = 2f;
        [Tooltip("Resistencia al aturdido (haz, linterna, armas): multiplica cada aturdido. 1 = normal, 0,5 = la mitad, " +
                 "0 = inmune (jefes, F3-14).")]
        [Range(0f, 1f)] public float stunDurationScale = 1f;
        [Tooltip("Daño mínimo de un golpe para animar Hit y el destello (0 = siempre). Los jefes no reaccionan a los " +
                 "pulsos pequeños del haz.")]
        [Min(0f)] public float hitReactMinDamage = 0f;
        [Tooltip("Desde la muerte hasta el Despawn (lo que dura la animación y la disolución).")]
        [Min(0f)] public float deathDuration = 0.8f;

        [Header("Botín (al morir por el golpe de un jugador)")]
        [Tooltip("Item que recibe en el inventario quien da el golpe final (vacío = no suelta nada). Ver EnemyLoot.")]
        public ItemData lootItem;
        [Tooltip("Unidades (min, max incluidos), al azar con el aleatorio del host de cada eco. Lo que no cabe se pierde.")]
        public Vector2Int lootAmount = new Vector2Int(1, 2);

        [Header("Visual (local)")]
        [Tooltip("Duración del destello _HitFlash de 1 a 0.")]
        [Min(0.01f)] public float hitFlashDuration = 0.18f;
        [Tooltip("Suavizado del parámetro Speed del Animator.")]
        [Min(0f)] public float animatorSpeedDamping = 0.08f;
    }
}
