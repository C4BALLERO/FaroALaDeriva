// Faro a la Deriva - F1-07. Ajustes del menú provisional de Bootstrap (F1-01).
// Genera o actualiza en su sitio:
//   Assets/_Game/Scenes/Bootstrap.unity:
//     - MenuCanvas/MenuPanel/NameInput: campo "Nombre" opcional (copia del estilo de CodeInput), encima de Crear partida.
//     - CreateButton baja un poco para dejarle sitio.
//     - MainMenuView.nameInput asignado.
// La UI definitiva del menú es de @ui: esto es la versión mínima.
// Idempotente. Vive fuera de Assets/: Unity no lo compila; se ejecuta en memoria contra el Editor abierto:
//   unity command "script run" --file "C:/Games/FaroALaDeriva/ArtSource/Gameplay/Network/BootstrapBuilder.cs" --entry "BootstrapBuilder.Run" --project-path "C:/Games/FaroALaDeriva" --caller plugin --skill unity-cli --timeout 180
// La escena abierta no debe tener cambios sin guardar. Al terminar deja Bootstrap abierta.

using FaroALaDeriva.Network;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class BootstrapBuilder
{
    const string BootstrapPath = "Assets/_Game/Scenes/Bootstrap.unity";
    const string NameInputName = "NameInput";
    const string Placeholder = "Tu nombre (opcional)";

    // Posiciones en el panel (referencia 1920x1080): Título y=300, Nombre y=205, Crear y=100, Código/Unirse y=-40
    static readonly Vector2 NamePosition = new Vector2(-5f, 205f);
    static readonly Vector2 NameSize = new Vector2(630f, 70f); // mismo ancho que Código + Unirse
    static readonly Vector2 CreatePosition = new Vector2(0f, 100f);

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        var active = EditorSceneManager.GetActiveScene();
        if (active.isDirty)
            return "ABORT: la escena abierta tiene cambios sin guardar";

        var scene = active.path == BootstrapPath ? active : EditorSceneManager.OpenScene(BootstrapPath, OpenSceneMode.Single);
        var view = Object.FindAnyObjectByType<MainMenuView>(FindObjectsInactive.Include);
        if (view == null)
            return "ABORT: no hay MainMenuView en Bootstrap";

        var viewSo = new SerializedObject(view);
        var menuPanel = (GameObject)viewSo.FindProperty("menuPanel").objectReferenceValue;
        var codeInput = (InputField)viewSo.FindProperty("codeInput").objectReferenceValue;
        var createButton = (Button)viewSo.FindProperty("createButton").objectReferenceValue;
        if (menuPanel == null || codeInput == null || createButton == null)
            return "ABORT: MainMenuView sin menuPanel/codeInput/createButton";

        var existing = menuPanel.transform.Find(NameInputName);
        GameObject nameGo;
        if (existing != null)
        {
            nameGo = existing.gameObject;
            log.AppendLine(NameInputName + " ya existía: se actualiza");
        }
        else
        {
            // Copia de CodeInput: mismo fondo, fuente y tamaños (las referencias internas se reasignan solas)
            nameGo = Object.Instantiate(codeInput.gameObject, menuPanel.transform, false);
            nameGo.name = NameInputName;
            log.AppendLine(NameInputName + " creado a partir de " + codeInput.name);
        }

        var rect = (RectTransform)nameGo.transform;
        rect.anchoredPosition = NamePosition;
        rect.sizeDelta = NameSize;
        rect.SetSiblingIndex(createButton.transform.GetSiblingIndex()); // antes de Crear: orden de tabulación natural

        var input = nameGo.GetComponent<InputField>();
        input.text = string.Empty;
        input.contentType = InputField.ContentType.Standard;
        input.lineType = InputField.LineType.SingleLine;
        input.characterValidation = InputField.CharacterValidation.None;
        input.characterLimit = FaroALaDeriva.Player.PlayerNameRules.MaxLength;
        input.onEndEdit.RemoveAllListeners();
        input.onValueChanged.RemoveAllListeners();
        input.onSubmit.RemoveAllListeners();
        if (input.placeholder is Text placeholder)
            placeholder.text = Placeholder;
        if (input.textComponent != null)
            input.textComponent.text = string.Empty;

        ((RectTransform)createButton.transform).anchoredPosition = CreatePosition;

        viewSo.FindProperty("nameInput").objectReferenceValue = input;
        viewSo.ApplyModifiedPropertiesWithoutUndo();
        log.AppendLine("MainMenuView.nameInput asignado; CreateButton en " + CreatePosition);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        log.AppendLine("Bootstrap.unity guardada");
        return log.ToString();
    }
}
