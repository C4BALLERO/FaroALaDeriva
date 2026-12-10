using System;
using UnityEngine;

namespace FaroALaDeriva.Combat
{
    // Solo visual y local (F4-10): virote de luz que vuela en línea recta de la ballesta al punto de impacto y desaparece.
    // Lo crea PlayerCombat al recibir el RPC del disparo (el daño ya lo aplicó el host al disparar). No es un objeto de
    // red ni tiene colliders: se crea con Instantiate y se destruye solo.
    public class CrossbowBoltVisual : MonoBehaviour
    {
        [Tooltip("Segundos que se queda clavado (o apagándose en el aire) tras llegar.")]
        [SerializeField] private float stickSeconds = 0.25f;
        [Tooltip("Hijo con el destello del impacto (se activa al llegar si hubo impacto).")]
        [SerializeField] private GameObject impactFlash;

        // Todas las instancias: un virote dibujado llega a su punto (impacto = dio a un eco). Para @audio y VFX.
        public static event Action<Vector3, bool> OnBoltArrived;

        private Vector3 _from;
        private Vector3 _to;
        private float _duration;
        private float _elapsed;
        private bool _hit;
        private bool _arrived;
        private float _stickLeft;

        // Crea el virote en esta instancia.
        public static void Play(GameObject prefab, Vector3 from, Vector3 to, float speed, bool hit)
        {
            if (prefab == null)
            {
                return;
            }
            var direction = to - from;
            var rotation = direction.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(direction) : Quaternion.identity;
            var go = Instantiate(prefab, from, rotation);
            var bolt = go.GetComponent<CrossbowBoltVisual>();
            if (bolt == null)
            {
                bolt = go.AddComponent<CrossbowBoltVisual>();
            }
            bolt.Init(from, to, speed, hit);
        }

        private void Init(Vector3 from, Vector3 to, float speed, bool hit)
        {
            _from = from;
            _to = to;
            _hit = hit;
            _duration = Mathf.Max(0.02f, Vector3.Distance(from, to) / Mathf.Max(1f, speed));
            if (impactFlash != null)
            {
                impactFlash.SetActive(false);
            }
        }

        private void Update()
        {
            if (_arrived)
            {
                _stickLeft -= Time.deltaTime;
                if (_stickLeft <= 0f)
                {
                    Destroy(gameObject);
                }
                return;
            }
            _elapsed += Time.deltaTime;
            var t = Mathf.Clamp01(_elapsed / _duration);
            transform.position = Vector3.Lerp(_from, _to, t);
            if (t < 1f)
            {
                return;
            }
            _arrived = true;
            _stickLeft = stickSeconds;
            if (impactFlash != null && _hit)
            {
                impactFlash.SetActive(true);
            }
            OnBoltArrived?.Invoke(_to, _hit);
        }

#if UNITY_EDITOR
        // Solo para builders del editor (ArtSource/Gameplay/Combat/RangedWeaponsBuilder.cs).
        public void EditorSetup(GameObject newImpactFlash, float newStickSeconds)
        {
            impactFlash = newImpactFlash;
            stickSeconds = newStickSeconds;
        }
#endif
    }
}
