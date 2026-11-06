using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Player
{
    // Elige y crea el modelo visual del guardafaros según el hueco del jugador (color P1–P4).
    // El modelo es solo local (no es objeto de red); el hueco lo asigna el host al aparecer (PlayerIdentity).
    [RequireComponent(typeof(PlayerIdentity))]
    public class PlayerVisual : NetworkBehaviour
    {
        [SerializeField] private PlayerConfig settings;

        [Tooltip("Hijo donde se coloca el modelo visual.")]
        [SerializeField] private Transform visualRoot;

        public Animator Animator { get; private set; }
        public GameObject Model { get; private set; }

        public override void Spawned()
        {
            var variants = settings.visualVariants;
            if (variants == null || variants.Length == 0)
            {
                Debug.LogError("[PlayerVisual] PlayerConfig no tiene variantes visuales.", this);
                return;
            }

            var slot = GetComponent<PlayerIdentity>().SlotIndex;
            var prefab = variants[Mathf.Abs(slot) % variants.Length];
            Model = Instantiate(prefab, visualRoot, false);
            Model.name = prefab.name;
            Animator = Model.GetComponentInChildren<Animator>();
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            if (Model != null)
            {
                Destroy(Model);
            }
            Model = null;
            Animator = null;
        }
    }
}
