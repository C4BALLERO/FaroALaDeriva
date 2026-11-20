using UnityEngine;

namespace FaroALaDeriva.Boat
{
    // Solo visual y local: balancea los remos placeholder mientras el remero rema (RowBoat.Oars).
    // Sin red propia: lee el estado del bote en esta instancia. El modelo y la animación definitivos son de @personajes.
    [RequireComponent(typeof(RowBoat))]
    public class RowBoatVisual : MonoBehaviour
    {
        [Tooltip("Pivotes de los remos (babor y estribor), hijos del bote. Giran en su eje Y local.")]
        [SerializeField] private Transform leftOar;
        [SerializeField] private Transform rightOar;
        [Tooltip("Paladas por segundo a todo remo.")]
        [SerializeField] private float strokesPerSecond = 0.9f;
        [Tooltip("Amplitud de la palada (°).")]
        [SerializeField] private float strokeDegrees = 28f;

        private RowBoat _boat;
        private Quaternion _leftRest;
        private Quaternion _rightRest;
        private float _phaseLeft;
        private float _phaseRight;

        private void Awake()
        {
            _boat = GetComponent<RowBoat>();
            if (leftOar != null)
            {
                _leftRest = leftOar.localRotation;
            }
            if (rightOar != null)
            {
                _rightRest = rightOar.localRotation;
            }
        }

        private void LateUpdate()
        {
            if (_boat == null || !_boat.IsReady)
            {
                return;
            }
            // Avance: los dos remos; giro: rema más el del lado contrario al giro.
            var oars = _boat.Oars;
            var left = Mathf.Clamp(oars.y + oars.x, -1f, 1f);
            var right = Mathf.Clamp(oars.y - oars.x, -1f, 1f);
            Swing(leftOar, _leftRest, ref _phaseLeft, left, 1f);
            Swing(rightOar, _rightRest, ref _phaseRight, right, -1f);
        }

        private void Swing(Transform oar, Quaternion rest, ref float phase, float amount, float side)
        {
            if (oar == null)
            {
                return;
            }
            var magnitude = Mathf.Abs(amount);
            if (magnitude > 0.05f)
            {
                phase = Mathf.Repeat(phase + Time.deltaTime * strokesPerSecond * Mathf.Sign(amount) * 2f * Mathf.PI,
                    2f * Mathf.PI);
            }
            else
            {
                // Sin remar vuelve despacio a la posición de reposo.
                phase = Mathf.MoveTowardsAngle(phase * Mathf.Rad2Deg, 0f, 180f * Time.deltaTime) * Mathf.Deg2Rad;
            }
            var angle = Mathf.Sin(phase) * strokeDegrees * side;
            oar.localRotation = rest * Quaternion.Euler(0f, angle, 0f);
        }

#if UNITY_EDITOR
        // Solo para builders del editor (ArtSource/Gameplay/Boat/BoatBuilder.cs).
        public void EditorSetup(Transform newLeftOar, Transform newRightOar)
        {
            leftOar = newLeftOar;
            rightOar = newRightOar;
        }
#endif
    }
}
