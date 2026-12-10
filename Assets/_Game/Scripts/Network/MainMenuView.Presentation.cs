using UnityEngine;
using UnityEngine.UI;

namespace FaroALaDeriva.Network
{
    public partial class MainMenuView
    {
        private Material skyMaterial;
        private Sprite rounded;
        private Texture2D corners;
        private Text detail;
        private Button sound;
        private Button help;
        private Button motion;
        private CanvasGroup menuFade;
        private float entryTime, seaTime;
        private bool needsInitialFocus = true;
        internal static bool ReducedMotion { get; private set; }
        private const string MotionKey = "faro.menu.reducedMotion";
        private HarborButtonIcon soundIcon;
        private bool controlsOpen;
        private const string SoundKey = "faro.menu.soundMuted";

        private void BuildFrontMenu()
        {
            ReducedMotion = PlayerPrefs.GetInt(MotionKey, 0) != 0;
            menuFade = menuPanel.GetComponent<CanvasGroup>() ?? menuPanel.AddComponent<CanvasGroup>();
            var title = menuPanel.transform.Find("Title").GetComponent<Text>();
            var backdrop = new GameObject("Guardia al atardecer", typeof(RectTransform), typeof(RawImage));
            backdrop.transform.SetParent(menuPanel.transform, false);
            backdrop.transform.SetAsFirstSibling();
            var view = backdrop.GetComponent<RawImage>();
            view.raycastTarget = false;
            view.rectTransform.anchorMin = Vector2.zero;
            view.rectTransform.anchorMax = Vector2.one;
            view.rectTransform.offsetMin = view.rectTransform.offsetMax = Vector2.zero;
            var shader = Resources.Load<Shader>("GuardiaNocturna");
            if (shader != null)
            {
                skyMaterial = new Material(shader);
                view.material = skyMaterial;
            }
            else view.color = new Color32(14, 34, 42, 255);

            corners = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            corners.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color[64 * 64];
            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                var dx = Mathf.Max(Mathf.Abs(x - 31.5f) - 16, 0);
                var dy = Mathf.Max(Mathf.Abs(y - 31.5f) - 16, 0);
                pixels[y * 64 + x] = new Color(1, 1, 1, Mathf.Clamp01(16 - Mathf.Sqrt(dx * dx + dy * dy)));
            }
            corners.SetPixels(pixels);
            corners.Apply();
            rounded = Sprite.Create(corners, new Rect(0, 0, 64, 64), Vector2.one * .5f,
                100, 0, SpriteMeshType.FullRect, Vector4.one * 17);

            Place(title.rectTransform, 0, 234, 660, 110);
            title.fontSize = 74;
            title.fontStyle = FontStyle.BoldAndItalic;
            title.alignment = TextAnchor.MiddleLeft;
            Place(nameInput.GetComponent<RectTransform>(), 0, 119, 520, 68);
            Place(createButton.GetComponent<RectTransform>(), 0, 31, 520, 72);
            Place(codeInput.GetComponent<RectTransform>(), 0, -62, 250, 64);
            Place(joinButton.GetComponent<RectTransform>(), 264, -62, 256, 64);
            foreach (var field in new[] {nameInput, codeInput})
            {
                Round(field.image);
                field.textComponent.fontSize = 28;
                if (field.placeholder is Text hint) hint.fontSize = 26;
            }
            Round(createButton.image);
            Round(joinButton.image);
            sound = ExtraButton("Sonido", 0, -159);
            help = ExtraButton("Controles", 264, -159);
            motion = ExtraButton("Movimiento", 0, -232);
            Place(motion.GetComponent<RectTransform>(), 0, -232, 520, 56);
            UpdateMotionCaption();
            motion.onClick.AddListener(() =>
            {
                ReducedMotion = !ReducedMotion;
                PlayerPrefs.SetInt(MotionKey, ReducedMotion ? 1 : 0);
                PlayerPrefs.Save();
                UpdateMotionCaption();
            });
            detail = Instantiate(title, menuPanel.transform);
            detail.name = "Controles de juego";
            detail.fontSize = 23;
            detail.fontStyle = FontStyle.Normal;
            detail.text = "Moverse   WASD     ·     Interactuar   E\nInventario   Tab     ·     Cerrar   Esc";
            Place(detail.rectTransform, 0, -320, 560, 86);
            detail.gameObject.SetActive(false);
            help.onClick.AddListener(() =>
            {
                controlsOpen = !controlsOpen;
                detail.gameObject.SetActive(controlsOpen);
                Caption(help).text = controlsOpen ? "Cerrar guía" : "Controles";
            });
            AddIcon(createButton, HarborButtonIcon.Symbol.Beacon);
            AddIcon(joinButton, HarborButtonIcon.Symbol.Board);
            soundIcon = AddIcon(sound, HarborButtonIcon.Symbol.Sound);
            AddIcon(help, HarborButtonIcon.Symbol.Controls);
            Link(nameInput, null, createButton, null, null);
            Link(createButton, nameInput, codeInput, null, null);
            Link(codeInput, createButton, sound, null, joinButton);
            Link(joinButton, createButton, help, codeInput, null);
            Link(sound, codeInput, motion, null, help);
            Link(help, joinButton, motion, sound, null);
            Link(motion, sound, null, null, help);
            ApplySound(PlayerPrefs.GetInt(SoundKey, 0) == 1);
            sound.onClick.AddListener(() =>
            {
                bool mute = PlayerPrefs.GetInt(SoundKey, 0) == 0;
                PlayerPrefs.SetInt(SoundKey, mute ? 1 : 0);
                PlayerPrefs.Save();
                ApplySound(mute);
            });
        }

        private static void Link(Selectable item, Selectable up, Selectable down, Selectable left, Selectable right)
        {
            item.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = up,
                selectOnDown = down, selectOnLeft = left, selectOnRight = right };
        }

        private void UpdateMotionCaption() => Caption(motion).text =
            ReducedMotion ? "Movimiento reducido" : "Movimiento completo";

        private void Update()
        {
            if (!menuPanel.activeInHierarchy) { entryTime = 0; needsInitialFocus = true; return; }
            entryTime += Time.unscaledDeltaTime;
            menuFade.alpha = ReducedMotion ? 1 : Mathf.SmoothStep(.2f, 1, entryTime / .22f);
            if (!ReducedMotion) seaTime += Time.unscaledDeltaTime;
            if (skyMaterial != null) skyMaterial.SetFloat("_SeaTime", seaTime);
            var events = UnityEngine.EventSystems.EventSystem.current;
            if (events != null && (needsInitialFocus || events.currentSelectedGameObject == null) && createButton.IsInteractable())
            {
                createButton.Select();
                needsInitialFocus = false;
            }
        }

        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(.075f, .5f);
            rect.pivot = new Vector2(0, .5f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x, y);
        }

        private void Round(Image image)
        {
            image.sprite = rounded;
            image.type = Image.Type.Sliced;
            var ink = image.GetComponent<Outline>() ?? image.gameObject.AddComponent<Outline>();
            ink.effectColor = new Color32(31, 22, 32, 255);
            ink.effectDistance = new Vector2(3, -4);
        }

        private Button ExtraButton(string label, float x, float y)
        {
            var button = Instantiate(joinButton, menuPanel.transform);
            button.name = label;
            Caption(button).text = label;
            Caption(button).fontSize = 26;
            Place(button.GetComponent<RectTransform>(), x, y, 256, 58);
            return button;
        }

        private static Text Caption(Button button) => button.GetComponentInChildren<Text>();

        private static HarborButtonIcon AddIcon(Button button, HarborButtonIcon.Symbol symbol)
        {
            var caption = Caption(button);
            caption.rectTransform.offsetMin += new Vector2(42, 0);
            caption.resizeTextForBestFit = true;
            caption.resizeTextMinSize = 17;
            caption.resizeTextMaxSize = caption.fontSize;
            var icon = new GameObject("Pictograma", typeof(RectTransform), typeof(HarborButtonIcon)).GetComponent<HarborButtonIcon>();
            icon.transform.SetParent(button.transform, false);
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0, .5f);
            icon.rectTransform.anchoredPosition = new Vector2(29, 0);
            icon.rectTransform.sizeDelta = new Vector2(32, 32);
            icon.raycastTarget = false;
            icon.SetSymbol(symbol);
            button.gameObject.AddComponent<HarborButtonMotion>().Bind(icon, caption);
            return icon;
        }

        private void ApplySound(bool mute)
        {
            AudioListener.volume = mute ? 0f : 1f;
            Caption(sound).text = mute ? "Sonido apagado" : "Sonido activo";
            soundIcon.SetSymbol(mute ? HarborButtonIcon.Symbol.Mute : HarborButtonIcon.Symbol.Sound);
        }

        private void OnDestroy()
        {
            if (skyMaterial != null) Destroy(skyMaterial);
            if (rounded != null) Destroy(rounded);
            if (corners != null) Destroy(corners);
        }
    }
}
