using UnityEngine;

namespace FaroALaDeriva.Traps
{
    // Visual local de una trampa (F4-09), sin lógica de juego. DeckTrap le pasa el desgaste y los disparos en Render.
    // Desgaste legible: las piezas (púas o cuerdas de la red) desaparecen una a una según los usos gastados (en un orden
    // fijo), las que quedan se tiñen de wornTint y el anillo de la base se apaga. Al dispararse, las piezas dan un salto
    // corto (púas: suben; red: se encoge). Rota: se hunde y se encoge antes de desaparecer.
    public class DeckTrapVisual : MonoBehaviour
    {
        [Tooltip("Piezas que se pierden con el desgaste (púas o cuerdas), en el orden en que se rompen.")]
        [SerializeField] private Transform[] pieces = new Transform[0];

        [Tooltip("Renderers que se tiñen con el desgaste (piezas y base).")]
        [SerializeField] private Renderer[] tinted = new Renderer[0];

        [Tooltip("Marco de la base (emisivo, legible de noche).")]
        [SerializeField] private Renderer[] rings = new Renderer[0];

        [Tooltip("Grupo que se anima al dispararse (púas: sube; red: se encoge).")]
        [SerializeField] private Transform animated;

        [Tooltip("true = púas (el disparo sube las piezas); false = red (el disparo la encoge).")]
        [SerializeField] private bool popUp = true;

        [Tooltip("Color que toman las piezas gastadas (óxido, cuerda vieja).")]
        [SerializeField] private Color wornTint = new Color(0.45f, 0.3f, 0.22f);

        [Tooltip("Color del anillo (nueva). Gastada se apaga hacia negro.")]
        [SerializeField] private Color ringColor = new Color(0.8f, 0.35f, 0.2f);

        [Tooltip("Intensidad de emisión del anillo nuevo.")]
        [Min(0f)] [SerializeField] private float ringEmission = 1.2f;

        [Tooltip("Segundos del salto al dispararse.")]
        [Min(0.05f)] [SerializeField] private float triggerSeconds = 0.25f;

        [Tooltip("Segundos de la animación de rotura.")]
        [Min(0.05f)] [SerializeField] private float breakSeconds = 0.6f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        private MaterialPropertyBlock _block;
        private Color[] _baseColors;
        private Vector3 _animatedScale = Vector3.one;
        private Vector3 _animatedPosition;
        private float _triggerT = -1f;
        private float _breakT = -1f;

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            _baseColors = new Color[tinted.Length];
            for (var i = 0; i < tinted.Length; i++)
            {
                var material = tinted[i] != null ? tinted[i].sharedMaterial : null;
                _baseColors[i] = material != null && material.HasProperty(BaseColorId) ? material.GetColor(BaseColorId) : Color.white;
            }
            if (animated != null)
            {
                _animatedScale = animated.localScale;
                _animatedPosition = animated.localPosition;
            }
        }

        public void ResetVisual(float wear01)
        {
            _triggerT = -1f;
            _breakT = -1f;
            if (animated != null)
            {
                animated.localScale = _animatedScale;
                animated.localPosition = _animatedPosition;
            }
            SetWear(wear01);
        }

        // 0 = nueva, 1 = gastada.
        public void SetWear(float wear01)
        {
            wear01 = Mathf.Clamp01(wear01);
            // Quedan visibles las piezas proporcionales a los usos (al menos una mientras no esté gastada del todo)
            var visible = Mathf.CeilToInt(pieces.Length * (1f - wear01) - 1e-3f);
            if (wear01 < 1f) visible = Mathf.Max(1, visible);
            for (var i = 0; i < pieces.Length; i++)
            {
                if (pieces[i] != null) pieces[i].gameObject.SetActive(i < visible);
            }
            if (_block == null) Awake();
            for (var i = 0; i < tinted.Length; i++)
            {
                if (tinted[i] == null) continue;
                tinted[i].GetPropertyBlock(_block);
                _block.SetColor(BaseColorId, Color.Lerp(_baseColors[i], wornTint, wear01 * 0.85f));
                tinted[i].SetPropertyBlock(_block);
            }
            var ringTint = Color.Lerp(ringColor, ringColor * 0.25f, wear01);
            var ringGlow = ringTint * Mathf.Lerp(ringEmission, ringEmission * 0.2f, wear01);
            foreach (var ring in rings)
            {
                if (ring == null) continue;
                ring.GetPropertyBlock(_block);
                _block.SetColor(BaseColorId, ringTint);
                _block.SetColor(EmissionId, ringGlow);
                ring.SetPropertyBlock(_block);
            }
        }

        public void PlayTrigger()
        {
            if (_breakT < 0f) _triggerT = 0f;
        }

        public void PlayBreak()
        {
            _breakT = 0f;
            _triggerT = -1f;
        }

        private void Update()
        {
            if (animated == null)
            {
                return;
            }
            if (_breakT >= 0f)
            {
                _breakT += Time.deltaTime / breakSeconds;
                var t = Mathf.Clamp01(_breakT);
                animated.localScale = Vector3.Scale(_animatedScale, new Vector3(1f + 0.2f * t, Mathf.Lerp(1f, 0.15f, t), 1f + 0.2f * t));
                animated.localPosition = _animatedPosition + Vector3.down * (0.05f * t);
                return;
            }
            if (_triggerT < 0f)
            {
                return;
            }
            _triggerT += Time.deltaTime / triggerSeconds;
            var k = Mathf.Sin(Mathf.Clamp01(_triggerT) * Mathf.PI);
            animated.localScale = popUp
                ? Vector3.Scale(_animatedScale, new Vector3(1f, 1f + 0.45f * k, 1f))
                : Vector3.Scale(_animatedScale, new Vector3(1f - 0.15f * k, 1f + 0.6f * k, 1f - 0.15f * k));
            if (_triggerT >= 1f)
            {
                _triggerT = -1f;
                animated.localScale = _animatedScale;
            }
        }

#if UNITY_EDITOR
        // Solo para builders del editor (ArtSource/Gameplay/Traps/TrapsBuilder.cs).
        public void EditorSetup(Transform[] newPieces, Renderer[] newTinted, Renderer[] newRings, Transform newAnimated,
                                bool newPopUp, Color newRingColor, Color newWornTint)
        {
            pieces = newPieces;
            tinted = newTinted;
            rings = newRings;
            animated = newAnimated;
            popUp = newPopUp;
            ringColor = newRingColor;
            wornTint = newWornTint;
        }
#endif
    }
}
