using UnityEngine;

namespace FaroALaDeriva.Cameras
{
    // Datos de diseño de la cámara en 3ª persona del jugador local.
    [CreateAssetMenu(fileName = "CameraConfig", menuName = "Faro a la Deriva/Camera/Camera Config")]
    public class CameraConfig : ScriptableObject
    {
        [Header("Encuadre")]
        [Tooltip("Punto que mira la cámara, relativo a los pies del jugador (altura del hombro).")]
        public Vector3 pivotOffset = new Vector3(0f, 1.6f, 0f);

        [Tooltip("Desplazamiento lateral del encuadre (m, + = hombro derecho).")]
        public float shoulderOffset = 0.4f;

        [Tooltip("Distancia de la cámara al punto de mira (m).")]
        [Min(0.5f)] public float distance = 5.5f;

        [Tooltip("Inclinación inicial al engancharse al jugador (grados, + = mira hacia abajo).")]
        public float initialPitch = 15f;

        [Header("Órbita (grados)")]
        [Tooltip("Inclinación mínima (mirando hacia arriba).")]
        [Range(-89f, 0f)] public float minPitch = -30f;

        [Tooltip("Inclinación máxima (mirando hacia abajo).")]
        [Range(0f, 89f)] public float maxPitch = 70f;

        [Tooltip("Grados por píxel de movimiento del ratón.")]
        [Min(0f)] public float mouseSensitivity = 0.12f;

        [Tooltip("Grados por segundo con el stick derecho a fondo.")]
        [Min(0f)] public float gamepadSensitivity = 180f;

        [Tooltip("Invierte el eje vertical de la vista.")]
        public bool invertY = false;

        [Header("Suavizado")]
        [Tooltip("Tiempo de suavizado al seguir al jugador (s). 0 = sin suavizado.")]
        [Min(0f)] public float followSmoothTime = 0.06f;

        [Tooltip("Velocidad a la que la cámara recupera su distancia tras una colisión (m/s).")]
        [Min(0f)] public float distanceRecoverSpeed = 6f;

        [Header("Colisión")]
        [Tooltip("Radio de la esfera que se lanza para no atravesar la geometría (m).")]
        [Min(0.01f)] public float collisionRadius = 0.25f;

        [Tooltip("Separación extra respecto a la superficie golpeada (m).")]
        [Min(0f)] public float collisionPadding = 0.1f;

        [Tooltip("Distancia mínima al punto de mira aunque la esfera choque (m), salvo que un rayo fino también choque " +
                 "antes de esa distancia + el radio de colisión (muro delgado justo detrás): entonces manda la colisión para no meter la cámara en el muro.")]
        [Min(0f)] public float minDistance = 0.6f;

        [Tooltip("Capas con las que choca la cámara.")]
        public LayerMask collisionMask = ~0;

        [Tooltip("Altura mínima de la cámara en el mundo (m): no baja de la superficie del mar.")]
        public float minWorldHeight = 0.8f;

        [Tooltip("Altura mínima de la cámara sobre la ola que tiene debajo (m), con el mar en tiempo de red. " +
                 "Nadando, la cámara no se mete bajo la superficie aunque la ola suba.")]
        [Min(0f)] public float minHeightAboveSea = 0.6f;
    }
}
