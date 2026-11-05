using UnityEngine;
using UnityEngine.UI;

namespace FaroALaDeriva.Network
{
    // Menú mínimo provisional (uGUI): Crear partida / Unirse con código.
    // Solo pinta el estado del NetworkLauncher; la UI definitiva es de @ui.
    public class MainMenuView : MonoBehaviour
    {
        [SerializeField] private NetworkLauncher launcher;

        [Header("Menú")]
        [SerializeField] private GameObject menuPanel;
        [SerializeField] private Button createButton;
        [SerializeField] private InputField codeInput;
        [SerializeField] private Button joinButton;

        [Header("En partida")]
        [SerializeField] private GameObject sessionPanel;
        [SerializeField] private Text sessionCodeText;
        [SerializeField] private Button leaveButton;

        [Header("Común")]
        [SerializeField] private Text statusText;

        private void OnEnable()
        {
            createButton.onClick.AddListener(OnCreateClicked);
            joinButton.onClick.AddListener(OnJoinClicked);
            leaveButton.onClick.AddListener(OnLeaveClicked);
            codeInput.characterLimit = launcher.Settings.sessionCodeLength;
            codeInput.onValidateInput += FilterCodeChar;
            codeInput.onSubmit.AddListener(_ => OnJoinClicked());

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

            launcher.OnStateChanged -= HandleStateChanged;
            launcher.OnStatusMessageChanged -= HandleStatusChanged;
            launcher.OnSessionCodeChanged -= HandleSessionCodeChanged;
        }

        private void OnCreateClicked() => launcher.CreateGame();

        private void OnJoinClicked() => launcher.JoinGame(codeInput.text);

        private void OnLeaveClicked() => launcher.LeaveGame();

        private void HandleStateChanged(LauncherState state)
        {
            var inSession = state == LauncherState.InSession;
            menuPanel.SetActive(!inSession);
            sessionPanel.SetActive(inSession);

            var idle = state == LauncherState.Idle;
            createButton.interactable = idle;
            joinButton.interactable = idle;
            codeInput.interactable = idle;
        }

        private void HandleStatusChanged(string message)
        {
            statusText.text = message;
        }

        private void HandleSessionCodeChanged(string code)
        {
            sessionCodeText.text = string.IsNullOrEmpty(code) ? string.Empty : $"Sala: {code}";
        }

        // Solo deja escribir caracteres del alfabeto de códigos (en mayúsculas).
        private char FilterCodeChar(string text, int index, char added)
        {
            var upper = char.ToUpperInvariant(added);
            return SessionCodeGenerator.IsAllowedChar(upper, launcher.Settings) ? upper : '\0';
        }
    }
}
