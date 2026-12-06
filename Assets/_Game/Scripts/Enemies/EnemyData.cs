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
        [Tooltip("Daño por golpe: a la vida del jugador (Chispa, mordisco del Bebedor) o a la integridad del faro (Trepador).")]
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

        [Header("Asalto a la cubierta (Chispa de noche, ver DeckRaiderBehaviour; usa también swimSpeed y swimDepth). " +
                "El Ahogado usa deckLeapDuration y deckLeapApex para izarse por el borde")]
        [Tooltip("Duración del salto del agua a la cubierta por encima del borde.")]
        [Min(0.1f)] public float deckLeapDuration = 0.75f;
        [Tooltip("Altura máxima del salto (espacio local del faro). El borde llega a 2,2 m.")]
        public float deckLeapApex = 3f;
        [Tooltip("Con el objetivo a más de esto (m) va directo a él; más cerca ocupa su hueco del anillo.")]
        [Min(0f)] public float deckRingApproach = 3f;

        [Header("Vuelo y robo de luz (Bebedor de Luz, ver LightDrinkerBehaviour)")]
        [Tooltip("Velocidad de vuelo hacia la lámpara (m/s, en 3D).")]
        [Min(0f)] public float flySpeed = 3f;
        [Tooltip("Altura de crucero del pivote (espacio local del faro; la cubierta está a 1,2 m).")]
        public float flyHeight = 4f;
        [Tooltip("Radio (m desde el eje del faro) por el que rodea la torre si llega por el lado contrario a la lámpara.")]
        [Min(1f)] public float orbitRadius = 8f;
        [Tooltip("Con el rumbo a menos de esto (grados) del de la lámpara ya va recto a ella.")]
        [Range(5f, 90f)] public float approachSectorDegrees = 35f;
        [Tooltip("Distancia horizontal a su sitio de beber en la que empieza a bajar desde la altura de crucero.")]
        [Min(0.1f)] public float descendDistance = 3.5f;
        [Tooltip("Distancia a su sitio de beber a la que se engancha a la lámpara.")]
        [Min(0.05f)] public float latchDistance = 0.6f;
        [Tooltip("Tiempo para pasar de volar a estar pegado a la lámpara.")]
        [Min(0.01f)] public float latchDuration = 0.5f;
        [Tooltip("Punto al que acerca la boca, en el espacio local de la lámpara (+Z = frente; boca de carga a 1,1 m).")]
        public Vector3 drinkMouthTarget = new Vector3(0f, 1.15f, 0.3f);
        [Tooltip("Hueso Mouth respecto al pivote durante el clip Drink (medido: 0; 1,16; 1,23).")]
        public Vector3 drinkMouthOffset = new Vector3(0f, 1.16f, 1.23f);
        [Tooltip("Sitios alrededor de la lámpara (1 = delante; 2 y 3 giran este ángulo a cada lado de la boca).")]
        [Range(1, 3)] public int drinkSlots = 3;
        [Range(0f, 80f)] public float drinkSlotDegrees = 40f;
        [Tooltip("Cada cuánto da un trago (el clip Drink hace dos tragos en 1,2 s).")]
        [Min(0.05f)] public float sipInterval = 0.6f;
        [Tooltip("Combustible que quita del faro en cada trago (1 Aceite de Luz = 5).")]
        [Min(0f)] public float fuelPerSip = 1f;
        [Tooltip("Combustible que le cabe: lleno, se va volando con lo robado.")]
        [Min(0.1f)] public float fuelCapacity = 15f;
        [Tooltip("Parte de lo robado que devuelve como Aceite de Luz a quien lo mata (se suma a lootAmount; redondeo hacia abajo).")]
        [Range(0f, 1f)] public float stolenOilReturn = 0.75f;
        [Tooltip("Velocidad al huir lleno (o con el faro apagado).")]
        [Min(0f)] public float fleeSpeed = 2.5f;
        [Tooltip("Al huir, a esta distancia del eje del faro desaparece con lo robado.")]
        [Min(1f)] public float fleeDistance = 42f;
        [Tooltip("Golpeado o aturdido se suelta de la lámpara con este empuje hacia fuera (m/s).")]
        [Min(0f)] public float detachPushSpeed = 2f;
        [Tooltip("Tras soltarse por un golpe, tiempo antes de volver a la lámpara.")]
        [Min(0f)] public float detachRecoverTime = 0.4f;
        [Tooltip("Aturdido o muerto en el aire baja a esta velocidad (m/s) hasta la cubierta o el mar.")]
        [Min(0f)] public float stunSinkSpeed = 0.6f;

        [Header("Salida del agua y golpe de área (Ahogado, ver AhogadoBehaviour)")]
        [Tooltip("Duración del clip Emerge (sube 2,2 m desde bajo el agua). La raíz no se mueve mientras tanto.")]
        [Min(0f)] public float emergeDuration = 2.4f;
        [Tooltip("Desde que empieza a salir hasta que se le puede dañar (antes sigue bajo el agua). Aturdir sí se puede.")]
        [Min(0f)] public float emergeVulnerableAfter = 1.2f;
        [Tooltip("Distancia desde la cara exterior del casco a la que sale del agua.")]
        [Min(0f)] public float emergeHullGap = 1f;
        [Tooltip("Profundidad de los pies bajo el nivel medio del mar al salir (espacio local del faro): sale con el agua a la cintura.")]
        [Min(0f)] public float emergeDepth = 0.9f;
        [Tooltip("Separación mínima (grados alrededor del faro) entre los puntos de salida de dos Ahogados.")]
        [Min(0f)] public float emergeSpacingDegrees = 25f;
        [Tooltip("Ancho del golpe delante de él (grados): daña a todos los guardafaros de la cubierta dentro del arco y del alcance.")]
        [Range(10f, 360f)] public float attackArcDegrees = 120f;
        [Tooltip("Daño a la integridad del faro por golpe cuando no hay guardafaros en la cubierta (golpea la torre).")]
        [Min(0f)] public float structureDamage = 3f;
        [Tooltip("Hueco entre su cuerpo y la pared de la torre al golpearla.")]
        [Min(0f)] public float structureStandoff = 0.4f;

        [Header("Golpes, aturdido y muerte")]
        [Tooltip("Al recibir daño se queda quieto este tiempo (0 = no se frena).")]
        [Min(0f)] public float hitStaggerDuration = 0.15f;
        [Tooltip("Resistencia al empuje de las armas: multiplica cada Knockback. 1 = normal, 0,15 = casi no se mueve (Ahogado).")]
        [Range(0f, 1f)] public float knockbackScale = 1f;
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
