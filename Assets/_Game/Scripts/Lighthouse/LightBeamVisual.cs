using UnityEngine;

namespace FaroALaDeriva.Lighthouse
{
    // Visual local del haz (F3-01): cono aditivo (shader "FaroALaDeriva/Haz de Luz"), la lente de la linterna y un
    // foco opcional sin sombras. Solo lee el estado de red de LightBeam y LighthouseState; no cambia nada de la red.
    // - Rumbo: LightBeam.RenderAngle (mismo cálculo en host y clientes), en el mundo, inclinado visualPitch hacia abajo.
    // - Encendido: se funde en fadeSeconds con LightBeam.IsActive; más tenue y con parpadeo si IsFuelLow.
    // - Malla: cono elíptico de largo 1 generado aquí (ancho = coneAngle, alto = visualVerticalAngle) con un núcleo
    //   interior; se escala con LightBeam.Range y se rehace si cambian los ángulos.
    // Va en el mismo objeto que LightBeam; también reparte las órdenes MPPM de BeamDebug en cada clon.
    [RequireComponent(typeof(LightBeam))]
    public class LightBeamVisual : MonoBehaviour
    {
        private const int Segments = 24;

        private static readonly int FadeId = Shader.PropertyToID("_Fade");
        private static readonly int CoreColorId = Shader.PropertyToID("_CoreColor");
        private static readonly int CoreIntensityId = Shader.PropertyToID("_CoreIntensity");
        private static readonly int EdgeColorId = Shader.PropertyToID("_EdgeColor");
        private static readonly int EdgeIntensityId = Shader.PropertyToID("_EdgeIntensity");
        private static readonly int OpacityId = Shader.PropertyToID("_Opacity");

        [Tooltip("Pivote del haz (centro de la lente). Gira en el mundo; el cono y el foco son hijos.")]
        [SerializeField] private Transform pivot;
        [SerializeField] private MeshFilter coneFilter;
        [SerializeField] private MeshRenderer coneRenderer;
        [Tooltip("Lente de la linterna (brilla con el haz).")]
        [SerializeField] private Renderer lensRenderer;
        [SerializeField] private Light spotLight;

        private LightBeam _beam;
        private Mesh _mesh;
        private Material _coneMaterial;
        private Material _lensMaterial;
        private float _fade;
        private float _builtCone = -1f, _builtVertical = -1f, _builtCore = -1f;

        // Encendido visual actual (0-1), para depuración y capturas.
        public float Fade => _fade;
        public Transform Pivot => pivot;

        private void Awake()
        {
            _beam = GetComponent<LightBeam>();
            if (coneRenderer != null)
            {
                _coneMaterial = new Material(coneRenderer.sharedMaterial);
                coneRenderer.sharedMaterial = _coneMaterial;
                coneRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                coneRenderer.receiveShadows = false;
            }
            if (lensRenderer != null)
            {
                _lensMaterial = new Material(lensRenderer.sharedMaterial);
                lensRenderer.sharedMaterial = _lensMaterial;
                lensRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            if (spotLight != null)
            {
                spotLight.shadows = LightShadows.None;
            }
            ApplyFade(0f);
        }

        private void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
            if (_coneMaterial != null) Destroy(_coneMaterial);
            if (_lensMaterial != null) Destroy(_lensMaterial);
        }

#if UNITY_EDITOR
        private void Update()
        {
            BeamDebug.PumpMppmCommands();
        }
#endif

        private void LateUpdate()
        {
            var config = _beam != null ? _beam.Config : null;
            if (config == null || !_beam.IsReady || pivot == null)
            {
                ApplyFade(0f);
                return;
            }
            EnsureMesh(config);

            var target = _beam.IsActive ? 1f : 0f;
            _fade = Mathf.MoveTowards(_fade, target, Time.deltaTime / config.fadeSeconds);

            var brightness = 1f;
            var state = LighthouseState.Instance;
            if (state != null && state.IsFuelLow)
            {
                // Parpadeo irregular (dos senos) alrededor del brillo de combustible bajo
                var t = Time.time;
                var flicker = 0.5f + 0.25f * (Mathf.Sin(t * 13.1f) + Mathf.Sin(t * 7.3f + 1.7f));
                brightness = config.lowFuelBrightness * (1f - config.lowFuelFlicker * flicker);
            }

            pivot.rotation = Quaternion.Euler(config.visualPitch, _beam.RenderAngle, 0f);
            var range = _beam.Range;
            if (coneFilter != null)
            {
                coneFilter.transform.localScale = new Vector3(range, range, range);
            }
            if (spotLight != null)
            {
                spotLight.range = range * 1.1f;
                spotLight.spotAngle = config.coneAngle;
                spotLight.innerSpotAngle = config.coneAngle * config.coreWidth;
                spotLight.color = config.coreColor;
            }
            ApplyColors(config);
            ApplyFade(_fade * brightness);
        }

        private void ApplyColors(LightBeamConfig config)
        {
            if (_coneMaterial == null) return;
            _coneMaterial.SetColor(CoreColorId, config.coreColor);
            _coneMaterial.SetFloat(CoreIntensityId, config.coreIntensity);
            _coneMaterial.SetColor(EdgeColorId, config.edgeColor);
            _coneMaterial.SetFloat(EdgeIntensityId, config.edgeIntensity);
            _coneMaterial.SetFloat(OpacityId, config.beamOpacity);
        }

        private void ApplyFade(float fade)
        {
            var on = fade > 0.001f;
            if (_coneMaterial != null) _coneMaterial.SetFloat(FadeId, fade);
            if (_lensMaterial != null) _lensMaterial.SetFloat(FadeId, fade);
            if (coneRenderer != null && coneRenderer.enabled != on) coneRenderer.enabled = on;
            if (lensRenderer != null && lensRenderer.enabled != on) lensRenderer.enabled = on;
            if (spotLight != null)
            {
                var config = _beam != null ? _beam.Config : null;
                var useSpot = on && config != null && config.useSpotLight;
                if (spotLight.enabled != useSpot) spotLight.enabled = useSpot;
                if (useSpot) spotLight.intensity = config.spotIntensity * fade;
            }
        }

        // ---------- Malla del cono ----------

        private void EnsureMesh(LightBeamConfig config)
        {
            if (coneFilter == null) return;
            if (Mathf.Approximately(_builtCone, config.coneAngle) && Mathf.Approximately(_builtVertical, config.visualVerticalAngle)
                && Mathf.Approximately(_builtCore, config.coreWidth) && _mesh != null)
            {
                return;
            }
            _builtCone = config.coneAngle;
            _builtVertical = config.visualVerticalAngle;
            _builtCore = config.coreWidth;
            if (_mesh == null)
            {
                _mesh = new Mesh { name = "Haz_Cono (generado)" };
                _mesh.MarkDynamic();
            }
            BuildCone(_mesh, config.coneAngle, config.visualVerticalAngle, config.coreWidth);
            coneFilter.sharedMesh = _mesh;
        }

        // Cono elíptico abierto de largo 1 por +Z con el vértice en el origen: capa exterior (borde) y núcleo interior
        // (color de vértice R = 1). Vértices del ápice duplicados por segmento para que las normales sean correctas.
        public static void BuildCone(Mesh mesh, float coneAngle, float verticalAngle, float coreWidth)
        {
            var vertices = new Vector3[Segments * 2 * 2 + 4];
            var normals = new Vector3[vertices.Length];
            var uvs = new Vector2[vertices.Length];
            var colors = new Color[vertices.Length];
            var triangles = new int[Segments * 3 * 2];

            var v = 0;
            var t = 0;
            for (var layer = 0; layer < 2; layer++)
            {
                var scale = layer == 0 ? 1f : coreWidth;
                var a = Mathf.Tan(coneAngle * 0.5f * scale * Mathf.Deg2Rad);
                var b = Mathf.Tan(verticalAngle * 0.5f * scale * Mathf.Deg2Rad);
                var color = layer == 0 ? new Color(0f, 0f, 0f, 1f) : new Color(1f, 0f, 0f, 1f);
                var start = v;
                // Ápice (uno por segmento) y anillo final (Segments + 1, el último repite el primero)
                for (var i = 0; i < Segments; i++)
                {
                    var mid = (i + 0.5f) / Segments * Mathf.PI * 2f;
                    vertices[v] = Vector3.zero;
                    normals[v] = ConeNormal(Mathf.Cos(mid) * a, Mathf.Sin(mid) * b, a, b);
                    uvs[v] = new Vector2((i + 0.5f) / Segments, 0f);
                    colors[v] = color;
                    v++;
                }
                var ringStart = v;
                for (var i = 0; i <= Segments; i++)
                {
                    var angle = (float)i / Segments * Mathf.PI * 2f;
                    var x = Mathf.Cos(angle) * a;
                    var y = Mathf.Sin(angle) * b;
                    vertices[v] = new Vector3(x, y, 1f);
                    normals[v] = ConeNormal(x, y, a, b);
                    uvs[v] = new Vector2((float)i / Segments, 1f);
                    colors[v] = color;
                    v++;
                }
                for (var i = 0; i < Segments; i++)
                {
                    triangles[t++] = start + i;
                    triangles[t++] = ringStart + i + 1;
                    triangles[t++] = ringStart + i;
                }
            }
            System.Array.Resize(ref vertices, v);
            System.Array.Resize(ref normals, v);
            System.Array.Resize(ref uvs, v);
            System.Array.Resize(ref colors, v);

            mesh.Clear();
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uvs;
            mesh.colors = colors;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
        }

        // Normal del cono elíptico x²/a² + y²/b² = z² en el punto (x, y, 1).
        private static Vector3 ConeNormal(float x, float y, float a, float b)
        {
            return new Vector3(x / (a * a), y / (b * b), -1f).normalized;
        }
    }
}
