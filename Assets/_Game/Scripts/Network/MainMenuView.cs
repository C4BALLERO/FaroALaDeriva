using FaroALaDeriva.Player;
using UnityEngine;
using UnityEngine.UI;

namespace FaroALaDeriva.Network
{
    // Menú mínimo provisional (uGUI): Nombre (opcional), Crear partida / Unirse con código.
    // Solo pinta el estado del NetworkLauncher; la UI definitiva es de @ui.
    public partial class MainMenuView : MonoBehaviour
    {
        [SerializeField] private NetworkLauncher launcher;

        [Header("Menú")]
        [SerializeField] private GameObject menuPanel;
        [Tooltip("Opcional: nombre visible sobre el jugador. Vacío = \"Guardafaro N\" según el hueco.")]
        [SerializeField] private InputField nameInput;
        [SerializeField] private Button createButton;
        [SerializeField] private InputField codeInput;
        [SerializeField] private Button joinButton;

        [Header("En partida")]
        [SerializeField] private GameObject sessionPanel;
        [SerializeField] private Text sessionCodeText;
        [SerializeField] private Button leaveButton;

        [Header("Común")]
        [SerializeField] private Text statusText;

        private void Awake()
        {
            foreach (var field in new[] { nameInput, codeInput })
            {
                if (field != null && field.placeholder != null)
                    field.placeholder.color = new Color32(75, 83, 79, 255);
            }

            foreach (var button in new[] { createButton, joinButton, leaveButton })
            {
                if (button == null) continue;
                if (button.targetGraphic != null)
                    button.targetGraphic.color = Color.white;
                var colors = button.colors;
                colors.normalColor = new Color32(80, 42, 56, 255);
                colors.highlightedColor = colors.selectedColor = new Color32(138, 63, 46, 255);
                colors.pressedColor = new Color32(45, 28, 41, 255);
                colors.fadeDuration = 0.12f;
                button.colors = colors;
                var caption = button.GetComponentInChildren<Text>(true);
                if (caption != null) caption.color = new Color32(246, 240, 220, 255);
            }
            BuildFrontMenu();
        }

        private void OnEnable()
        {
            createButton.onClick.AddListener(OnCreateClicked);
            joinButton.onClick.AddListener(OnJoinClicked);
            leaveButton.onClick.AddListener(OnLeaveClicked);
            codeInput.characterLimit = launcher.Settings.sessionCodeLength;
            codeInput.onValidateInput += FilterCodeChar;
            codeInput.onSubmit.AddListener(_ => OnJoinClicked());

            if (nameInput != null)
            {
                nameInput.characterLimit = PlayerNameRules.MaxLength;
                nameInput.text = LocalPlayerProfile.RequestedName;
                nameInput.onValidateInput += FilterNameChar;
                nameInput.onEndEdit.AddListener(SaveName);
            }

            launcher.OnStateChanged += HandleStateChanged;
            launcher.OnStatusMessageChanged += HandleStatusChanged;
            launcher.OnSessionCodeChanged += HandleSessionCodeChanged;

            HandleStateChanged(launcher.State);
            HandleStatusChanged(launcher.StatusMessage);
            HandleSessionCodeChanged(launcher.SessionCode);
        }

        private void OnDisable()
        {
            createButton.onClick.RemoveListener(OnCreateClicked);
            joinButton.onClick.RemoveListener(OnJoinClicked);
            leaveButton.onClick.RemoveListener(OnLeaveClicked);
            codeInput.onValidateInput -= FilterCodeChar;
            codeInput.onSubmit.RemoveAllListeners();

            if (nameInput != null)
            {
                nameInput.onValidateInput -= FilterNameChar;
                nameInput.onEndEdit.RemoveListener(SaveName);
            }

            launcher.OnStateChanged -= HandleStateChanged;
            launcher.OnStatusMessageChanged -= HandleStatusChanged;
            launcher.OnSessionCodeChanged -= HandleSessionCodeChanged;
        }

        private void OnCreateClicked()
        {
            SaveCurrentName();
            launcher.CreateGame();
        }

        private void OnJoinClicked()
        {
            SaveCurrentName();
            launcher.JoinGame(codeInput.text);
        }

        private void SaveCurrentName()
        {
            if (nameInput != null)
            {
                SaveName(nameInput.text);
            }
        }

        // Guarda el nombre en PlayerPrefs (ya limpio); el host lo vuelve a validar al recibirlo.
        private void SaveName(string value)
        {
            LocalPlayerProfile.RequestedName = value;
            var clean = LocalPlayerProfile.RequestedName;
            if (nameInput != null && nameInput.text != clean)
            {
                nameInput.SetTextWithoutNotify(clean);
            }
        }

        private void OnLeaveClicked() => launcher.LeaveGame();

        private void HandleStateChanged(LauncherState state)
        {
            var inSession = state == LauncherState.InSession;
            menuPanel.SetActive(!inSession);
            sessionPanel.SetActive(inSession);
            // F2-10: en partida el estado tapaba la barra rápida de la HUD (abajo al centro); solo se ve en el menú.
            statusText.gameObject.SetActive(!inSession);

            var idle = state == LauncherState.Idle;
            createButton.interactable = idle;
            joinButton.interactable = idle;
            codeInput.interactable = idle;
            if (nameInput != null)
            {
                nameInput.interactable = idle;
            }
        }

        private void HandleStatusChanged(string message)
        {
            statusText.text = message;
        }

        private void HandleSessionCodeChanged(string code)
        {
            sessionCodeText.text = string.IsNullOrEmpty(code) ? string.Empty : $"Sala: {code}";
        }

        // Nombre: solo caracteres que el host acepta (PlayerNameRules).
        private static char FilterNameChar(string text, int index, char added)
        {
            return PlayerNameRules.IsAllowedChar(added) ? added : '\0';
        }

        // Solo deja escribir caracteres del alfabeto de códigos (en mayúsculas).
        private char FilterCodeChar(string text, int index, char added)
        {
            var upper = char.ToUpperInvariant(added);
            return SessionCodeGenerator.IsAllowedChar(upper, launcher.Settings) ? upper : '\0';
        }
    }
}
