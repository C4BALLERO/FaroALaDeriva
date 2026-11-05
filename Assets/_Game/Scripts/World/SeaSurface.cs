using Fusion;
using UnityEngine;

namespace FaroALaDeriva.World
{
    // En la malla del mar (Mar_Agua): registra sus olas para la altura de gameplay (SeaWaves) y,
    // mientras hay una sesión de red, alimenta _SeaTime con el tiempo de render local de Fusion
    // (el mismo con el que se dibuja el faro), así el agua va en fase en host y clientes.
    // Solo visual: no toca la simulación.
    [DefaultExecutionOrder(-50)]
    public class SeaSurface : MonoBehaviour
    {
        [Tooltip("Renderer con el material Water_Stylized. Vacío = el de este objeto.")]
        [SerializeField] private Renderer waterRenderer;

        // Cada cuánto (s) se vuelve a buscar el runner mientras no hay sesión.
        private const float RunnerLookupInterval = 0.5f;

        private NetworkRunner _runner;
        private bool _publishing;
        private float _nextRunnerLookup;

        private void Awake()
        {
            if (waterRenderer == null)
            {
                waterRenderer = GetComponentInChildren<Renderer>();
            }
            SeaWaves.Configure(waterRenderer != null ? waterRenderer.sharedMaterial : null);
            if (!SeaWaves.IsConfigured)
            {
                Debug.LogWarning("[Sea] El material del agua no tiene olas (_WaveA): el mar de gameplay será plano.", this);
            }
        }

        private void OnDisable()
        {
            SeaWaves.ReleaseShaderTime();
            _publishing = false;
            _runner = null;
        }

        private void OnDestroy()
        {
            SeaWaves.Clear();
        }

        private void LateUpdate()
        {
            if (_runner != null && _runner.IsRunning)
            {
                SeaWaves.PublishShaderTime(_runner.LocalRenderTime);
                _publishing = true;
                return;
            }

            // Sin sesión: se suelta el reloj una sola vez y se busca el runner solo de vez en cuando.
            if (_publishing)
            {
                SeaWaves.ReleaseShaderTime();
                _publishing = false;
            }
            _runner = null;
            if (Time.unscaledTime >= _nextRunnerLookup)
            {
                _nextRunnerLookup = Time.unscaledTime + RunnerLookupInterval;
                _runner = NetworkRunner.GetRunnerForGameObject(gameObject);
            }
        }
    }
}
