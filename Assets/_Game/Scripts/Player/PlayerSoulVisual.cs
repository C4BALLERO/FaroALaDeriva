using System.Collections.Generic;
using Fusion;
using UnityEngine;
using UnityEngine.Rendering;

namespace FaroALaDeriva.Player
{
    // Solo visual, en todas las instancias: mientras el guardafaros es Alma (PlayerLife) su modelo se ve
    // translúcido y con brillo propio, sin sombra. Usa materiales instanciados en runtime (uno por material
    // del modelo, a partir de PlayerConfig.soulMaterialTemplate) y al reaparecer devuelve los originales.
    [RequireComponent(typeof(PlayerLife), typeof(PlayerVisual))]
    public class PlayerSoulVisual : NetworkBehaviour
    {
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private PlayerConfig settings;

        private struct RendererSlot
        {
            public Renderer Renderer;
            public Material[] Shared;
            public ShadowCastingMode Shadows;
        }

        private PlayerLife _life;
        private PlayerVisual _visual;
        private readonly List<RendererSlot> _slots = new List<RendererSlot>();
        // Material original -> instancia de Alma (se crean una vez y se reutilizan).
        private readonly Dictionary<Material, Material> _soulMaterials = new Dictionary<Material, Material>();
        private GameObject _appliedModel;
        private bool _appliedSoul;
        private bool _synced;

        private void Awake()
        {
            _life = GetComponent<PlayerLife>();
            _visual = GetComponent<PlayerVisual>();
        }

        public override void Spawned()
        {
            _synced = false;
            _life.OnLifeStateChanged += HandleLifeStateChanged;
        }

        public override void Despawned(NetworkRunner runner, bool hasState)
        {
            _life.OnLifeStateChanged -= HandleLifeStateChanged;
            Restore();
            DestroyInstances();
        }

        private void OnDestroy()
        {
            DestroyInstances();
        }

        public override void Render()
        {
            // Primera vez (también al unirse tarde con el jugador ya como Alma) o si cambió el modelo.
            if (!_synced || _appliedModel != _visual.Model)
            {
                _synced = true;
                Apply(_life.IsSoul);
            }
        }

        private void HandleLifeStateChanged(PlayerLifeState state)
        {
            Apply(state == PlayerLifeState.Soul);
        }

        private void Apply(bool soul)
        {
            if (_appliedModel != _visual.Model)
            {
                // El modelo cambió: lo guardado del anterior ya no vale.
                _slots.Clear();
                _appliedSoul = false;
                _appliedModel = _visual.Model;
            }
            if (_appliedModel == null || soul == _appliedSoul)
            {
                return;
            }
            if (soul)
            {
                MakeSoul();
            }
            else
            {
                Restore();
            }
        }

        private void MakeSoul()
        {
            _slots.Clear();
            foreach (var renderer in _appliedModel.GetComponentsInChildren<Renderer>(true))
            {
                var shared = renderer.sharedMaterials;
                _slots.Add(new RendererSlot { Renderer = renderer, Shared = shared, Shadows = renderer.shadowCastingMode });
                var swap = new Material[shared.Length];
                for (var i = 0; i < shared.Length; i++)
                {
                    swap[i] = GetSoulMaterial(shared[i]);
                }
                renderer.sharedMaterials = swap;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            _appliedSoul = true;
        }

        private void Restore()
        {
            foreach (var slot in _slots)
            {
                if (slot.Renderer == null)
                {
                    continue;
                }
                slot.Renderer.sharedMaterials = slot.Shared;
                slot.Renderer.shadowCastingMode = slot.Shadows;
            }
            _slots.Clear();
            _appliedSoul = false;
        }

        private Material GetSoulMaterial(Material source)
        {
            if (source == null)
            {
                return null;
            }
            if (_soulMaterials.TryGetValue(source, out var instance) && instance != null)
            {
                return instance;
            }

            var template = settings.soulMaterialTemplate;
            if (template != null)
            {
                instance = new Material(template);
                if (source.HasProperty(BaseMapId) && instance.HasProperty(BaseMapId))
                {
                    instance.SetTexture(BaseMapId, source.GetTexture(BaseMapId));
                }
            }
            else
            {
                instance = new Material(source);
                ConfigureTransparent(instance);
            }
            instance.name = source.name + " (Alma)";
            if (instance.HasProperty(BaseColorId))
            {
                instance.SetColor(BaseColorId, settings.soulTint);
            }
            if (instance.HasProperty(EmissionColorId))
            {
                instance.EnableKeyword("_EMISSION");
                instance.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                instance.SetColor(EmissionColorId, settings.soulEmission);
            }
            _soulMaterials[source] = instance;
            return instance;
        }

        private void DestroyInstances()
        {
            foreach (var instance in _soulMaterials.Values)
            {
                if (instance != null)
                {
                    Destroy(instance);
                }
            }
            _soulMaterials.Clear();
        }

        // Pasa un material URP (Lit / Simple Lit / Unlit) a transparente con mezcla alfa.
        // Pública para el constructor del prefab (plantilla del Alma).
        public static void ConfigureTransparent(Material material)
        {
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_AlphaClip", 0f);
            material.DisableKeyword("_ALPHATEST_ON");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.SetShaderPassEnabled("DepthOnly", false);
            material.SetShaderPassEnabled("ShadowCaster", false);
        }
    }
}
