using System;
using Fusion;
using UnityEngine;

namespace FaroALaDeriva.Enemies
{
    // Estado [Networked] y parte visual local del Bebedor de Luz (F4-07). Lo escribe LightDrinkerBehaviour en el host;
    // todas las instancias lo leen en Render:
    //   - Drinking: bool "Drinking" del Animator (pegado a la lámpara, bebe en bucle). Golpe, aturdido y muerte lo
    //     despegan (el host lo pone a false; muerto o aturdido no se escribe aunque llegue tarde).
    //   - FuelStolen: combustible que lleva robado. Desde el primer trago la bolsa pasa a Bebedor_Lleno (amarillo):
    //     EnemyVisual.SetBaseMaterial, así los destellos y la disolución no lo devuelven al cian. Al salir del pool,
    //     EnemyVisual repone el material del prefab y aquí se vuelve a aplicar si hace falta.
    // Eventos C# locales (todas las instancias, en Render) para @audio / @ui: OnDrinkingChanged, OnSip, OnBecameFull.
    // Quien entra tarde ve el estado actual sin eventos.
    [RequireComponent(typeof(EnemyBrain))]
    [RequireComponent(typeof(EnemyVisual))]
    public class LightDrinkerVisual : NetworkBehaviour
    {
        private static readonly int DrinkingParam = Animator.StringToHash("Drinking");

        [Tooltip("Material de la bolsa llena (Bebedor_Lleno.mat).")]
        [SerializeField] private Material fullMaterial;
        [Tooltip("Hueso Mouth (punto del chorro de luz). Vacío = se busca por nombre.")]
        [SerializeField] private Transform mouth;

        // Pegado a la lámpara bebiendo.
        [Networked] public NetworkBool Drinking { get; private set; }
        // Combustible robado (unidades del faro: 1 Aceite de Luz = 5).
        [Networked] public float FuelStolen { get; private set; }

        // Todas las instancias, en local: empieza / deja de beber (sonido del sorbo en bucle, aviso de la HUD).
        public static event Action<LightDrinkerVisual, bool> OnDrinkingChanged;
        // Todas las instancias: un trago (combustible quitado en ese trago). Para el chorro de luz y el sonido.
        public static event Action<LightDrinkerVisual, float> OnSip;
        // Todas las instancias: primer trago, la bolsa se vuelve amarilla.
        public static event Action<LightDrinkerVisual> OnBecameFull;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            OnDrinkingChanged = null;
            OnSip = null;
            OnBecameFull = null;
        }

        private EnemyBrain _brain;
        private EnemyVisual _visual;
        private Animator _animator;
        private bool _hasDrinkingParam;
        private bool _seenDrinking;
        private float _seenStolen;
        private bool _fullApplied;

        public Transform Mouth => mouth != null ? mouth : transform;
        public bool IsFull => FuelStolen > 0f;

        private void Awake()
        {
            _brain = GetComponent<EnemyBrain>();
            _visual = GetComponent<EnemyVisual>();
            _animator = GetComponentInChildren<Animator>(true);
            if (_animator != null && _animator.runtimeAnimatorController != null)
            {
                foreach (var parameter in _animator.parameters)
                {
                    if (parameter.nameHash == DrinkingParam && parameter.type == AnimatorControllerParameterType.Bool)
                    {
                        _hasDrinkingParam = true;
                    }
                }
            }
            if (mouth == null)
            {
                foreach (var t in GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == "Mouth")
                    {
                        mouth = t;
                        break;
                    }
                }
            }
        }

        public override void Spawned()
        {
            if (HasStateAuthority)
            {
                Drinking = false;
                FuelStolen = 0f;
            }
            // Del pool: EnemyVisual ya repuso el material del prefab; el lleno se aplica en Render si toca
            _fullApplied = false;
            _seenDrinking = Drinking;
            _seenStolen = FuelStolen;
        }

        // ---------- Host (LightDrinkerBehaviour) ----------

        public void HostSetDrinking(bool drinking)
        {
            if (HasStateAuthority && Drinking != drinking)
            {
                Drinking = drinking;
            }
        }

        public void HostAddStolen(float amount)
        {
            if (HasStateAuthority && amount > 0f)
            {
                FuelStolen += amount;
            }
        }

        // ---------- Visual (todas las instancias) ----------

        public override void Render()
        {
            var drinking = Drinking && !_brain.IsDead && !_brain.IsStunned;
            if (_hasDrinkingParam && _animator != null)
            {
                _animator.SetBool(DrinkingParam, drinking);
            }
            if (drinking != _seenDrinking)
            {
                _seenDrinking = drinking;
                OnDrinkingChanged?.Invoke(this, drinking);
            }

            var stolen = FuelStolen;
            if (stolen > _seenStolen + 1e-4f)
            {
                var sip = stolen - _seenStolen;
                var first = _seenStolen <= 0f;
                _seenStolen = stolen;
                OnSip?.Invoke(this, sip);
                if (first) OnBecameFull?.Invoke(this);
            }
            else if (stolen < _seenStolen)
            {
                _seenStolen = stolen;
            }

            if (stolen > 0f && !_fullApplied && fullMaterial != null && _visual != null)
            {
                _visual.SetBaseMaterial(fullMaterial);
                _fullApplied = true;
            }
        }

        public void EditorSetup(Material full, Transform mouthBone)
        {
            fullMaterial = full;
            mouth = mouthBone;
        }
    }
}
