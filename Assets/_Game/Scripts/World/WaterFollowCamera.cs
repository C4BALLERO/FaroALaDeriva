using UnityEngine;

namespace FaroALaDeriva.World
{
    // Mueve la malla del mar con la cámara local en pasos fijos en XZ (las olas se calculan
    // en coordenadas de mundo en Water_Stylized.shader).
    // El paso debe ser múltiplo de 2 quads centrales (2 x 2,5 m): MarBuilder alterna la diagonal
    // de cada quad en damero y un paso impar invierte la paridad (cambian facetas y espuma).
    // Aun así queda un salto pequeño a media distancia porque la malla no es uniforme
    // (quads más grandes hacia el borde): pendiente de @mundo.
    [DefaultExecutionOrder(110)] // después de ThirdPersonCamera (100)
    public class WaterFollowCamera : MonoBehaviour
    {
        [Tooltip("Cámara a seguir. Vacío = Camera.main.")]
        [SerializeField] private Transform followTarget;

        [Tooltip("Paso del ajuste en metros: múltiplo de 2 quads centrales de Mesh_WaterGrid (2 x 2,5 m, MarBuilder).")]
        [Min(0.01f)]
        [SerializeField] private float snapStep = 5f;

        private void LateUpdate()
        {
            var target = followTarget;
            if (target == null)
            {
                var main = UnityEngine.Camera.main;
                if (main == null)
                {
                    return;
                }
                target = main.transform;
            }

            var cameraPosition = target.position;
            var position = transform.position;
            position.x = Mathf.Round(cameraPosition.x / snapStep) * snapStep;
            position.z = Mathf.Round(cameraPosition.z / snapStep) * snapStep;
            transform.position = position;
        }
    }
}
