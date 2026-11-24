using UnityEngine;

namespace FaroALaDeriva.Lighthouse
{
    // Solo visual (F4-02): la rueda del timón gira hacia la isla elegida (un paso por isla) y da vueltas lentas mientras
    // el faro navega. Lee LighthouseNavigation; no toca estado de red.
    public class HelmWheelVisual : MonoBehaviour
    {
        [SerializeField] private LighthouseNavigationConfig config;

        [Tooltip("Pieza que gira (rueda). Gira sobre su eje Z local.")]
        [SerializeField] private Transform wheel;

        private float _angle;
        private float _spin;

        private void LateUpdate()
        {
            var navigation = LighthouseNavigation.Instance;
            if (wheel == null || config == null || navigation == null || !navigation.IsReady)
            {
                return;
            }
            if (navigation.IsSailing)
            {
                _spin = Mathf.Repeat(_spin + config.wheelSailingSpin * Time.deltaTime, 360f);
            }
            var target = navigation.SelectedDestination * config.wheelDegreesPerStep + _spin;
            _angle = Mathf.MoveTowardsAngle(_angle, target, config.wheelTurnSpeed * Time.deltaTime);
            wheel.localRotation = Quaternion.Euler(0f, 0f, _angle);
        }

#if UNITY_EDITOR
        // Solo para builders del editor (ArtSource/Gameplay/Lighthouse/FloorsBuilder.cs).
        public void EditorSetup(LighthouseNavigationConfig newConfig, Transform newWheel)
        {
            config = newConfig;
            wheel = newWheel;
        }
#endif
    }
}
