using FaroALaDeriva.Lighthouse;
using UnityEngine;

namespace FaroALaDeriva.Combat
{
    // Visual local de la linterna (F3-08), en todas las instancias: cono aditivo (material del LightWeaponData con
    // el shader del haz, malla de LightBeamVisual.BuildCone) y un foco sin sombras. Solo lee el estado de red de
    // PlayerLightWeapon (IsLit, LitItemId); no cambia nada de la red.
    // - Origen: el hijo "Tip" del modelo en la mano (PlayerWeaponVisual.ShownInstance); si no está, delante del pecho.
    // - Rumbo: el frente del cuerpo (el mismo que usa el host para aturdir), inclinado visualPitch hacia abajo.
    // - Encendido: se funde en fadeSeconds. Apagada, cono y foco quedan desactivados (no cuentan en el presupuesto
    //   de luces de style.md: ≤ 8 a la vez).
    // Crea sus objetos al arrancar (hijo "LinternaLuz" del jugador); no necesita nada montado en el prefab.
    [RequireComponent(typeof(PlayerLightWeapon))]
    public class PlayerLightWeaponVisual : MonoBehaviour
    {
        private const string TipName = "Tip";
        private const float FallbackForward = 0.35f;

        private static readonly int FadeId = Shader.PropertyToID("_Fade");

        private PlayerLightWeapon _light;
        private PlayerWeaponVisual _weaponVisual;
        private Transform _pivot;
        private Transform _cone;
        private MeshFilter _coneFilter;
        private MeshRenderer _coneRenderer;
        private Light _spot;
        private Mesh _mesh;
        private Material _material;
        private Material _materialSource;
        private LightWeaponData _built;
        private float _fade;

        // Encendido visual actual (0-1), para depuración y capturas.
        public float Fade => _fade;
        public Transform Pivot => _pivot;

        private void Awake()
        {
            _light = GetComponent<PlayerLightWeapon>();
            _weaponVisual = GetComponent<PlayerWeaponVisual>();

            _pivot = new GameObject("LinternaLuz").transform;
            _pivot.SetParent(transform, false);

            _cone = new GameObject("Cono").transform;
            _cone.SetParent(_pivot, false);
            _coneFilter = _cone.gameObject.AddComponent<MeshFilter>();
            _coneRenderer = _cone.gameObject.AddComponent<MeshRenderer>();
            _coneRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _coneRenderer.receiveShadows = false;
            _coneRenderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            _coneRenderer.enabled = false;

            _spot = new GameObject("Foco").AddComponent<Light>();
            _spot.transform.SetParent(_pivot, false);
            _spot.type = LightType.Spot;
            _spot.shadows = LightShadows.None;
            _spot.enabled = false;
        }

        private void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
            if (_material != null) Destroy(_material);
        }

        private void LateUpdate()
        {
            var config = _light.Config;
            var weapon = _light.IsReady && config != null ? config.GetLightWeapon(_light.LitItemId) : null;
            var target = weapon != null && _light.IsLit ? 1f : 0f;
            var speed = weapon != null ? 1f / weapon.fadeSeconds : 20f;
            _fade = Mathf.MoveTowards(_fade, target, Time.deltaTime * speed);
            if (weapon == null || _fade <= 0.001f)
            {
                SetVisible(false);
                return;
            }
            Build(weapon);
            Place(weapon);
            SetVisible(true);
            if (_material != null) _material.SetFloat(FadeId, _fade);
            _spot.intensity = weapon.lightIntensity * _fade;
        }

        private void Build(LightWeaponData weapon)
        {
            if (_built == weapon && _mesh != null)
            {
                return;
            }
            _built = weapon;
            if (_mesh == null)
            {
                _mesh = new Mesh { name = "Linterna_Cono (generado)" };
            }
            LightBeamVisual.BuildCone(_mesh, weapon.coneAngle, weapon.visualVerticalAngle, weapon.visualCoreWidth);
            _coneFilter.sharedMesh = _mesh;
            if (_materialSource != weapon.coneMaterial)
            {
                if (_material != null) Destroy(_material);
                _materialSource = weapon.coneMaterial;
                _material = _materialSource != null ? new Material(_materialSource) : null;
                _coneRenderer.sharedMaterial = _material;
            }
            _cone.localScale = Vector3.one * weapon.range;
            _spot.color = weapon.lightColor;
            _spot.range = weapon.range * 1.15f;
            _spot.spotAngle = Mathf.Min(170f, weapon.coneAngle * 1.2f);
            _spot.innerSpotAngle = weapon.coneAngle * 0.5f;
        }

        private void Place(LightWeaponData weapon)
        {
            var forward = transform.forward;
            forward.y = 0f;
            forward = forward.sqrMagnitude > 1e-6f ? forward.normalized : Vector3.forward;
            var origin = transform.position + Vector3.up * weapon.originHeight + forward * FallbackForward;
            if (_weaponVisual != null && _weaponVisual.ShownItem == weapon && _weaponVisual.ShownInstance != null)
            {
                var tip = _weaponVisual.ShownInstance.transform.Find(TipName);
                if (tip != null)
                {
                    origin = tip.position;
                }
            }
            _pivot.SetPositionAndRotation(origin,
                Quaternion.Euler(weapon.visualPitch, Quaternion.LookRotation(forward).eulerAngles.y, 0f));
        }

        private void SetVisible(bool visible)
        {
            var cone = visible && _material != null;
            if (_coneRenderer.enabled != cone) _coneRenderer.enabled = cone;
            if (_spot.enabled != visible) _spot.enabled = visible;
        }
    }
}
