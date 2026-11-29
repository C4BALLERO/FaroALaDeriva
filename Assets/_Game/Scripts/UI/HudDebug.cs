using System.Collections.Concurrent;
using System.Linq;
using System.Text;
using Fusion;
using UnityEngine;
using UnityEngine.UIElements;

namespace FaroALaDeriva.UI
{
    // Herramientas de prueba de la HUD (F2-10), para "script eval" del Unity CLI:
    //   FaroALaDeriva.UI.HudDebug.State()          // lo que muestra la HUD de esta instancia
    //   FaroALaDeriva.UI.HudDebug.Toggle()         // como Tab: abre o cierra el inventario
    //   FaroALaDeriva.UI.HudDebug.Close()          // como Escape
    //   FaroALaDeriva.UI.HudDebug.Drop(4, 8)       // como arrastrar en la ventana abierta (inventario o cofre)
    //   FaroALaDeriva.UI.HudDebug.Click(6, 0)      // clic (0) o clic derecho (1) en una ranura del inventario
    //   FaroALaDeriva.UI.HudDebug.ClickChest(0, 0) // clic en una ranura del cofre (ventana del cofre abierta)
    //   FaroALaDeriva.UI.HudDebug.Craft(2)         // botón "Craftear" de una receta (si está activo)
    //   FaroALaDeriva.UI.HudDebug.SendToClones("State")  // editor MPPM: lo ejecuta cada clon (State, Toggle, Close,
    //                                                    // Drop, Click, ClickChest, Craft, DepositResources)
    //   FaroALaDeriva.UI.HudDebug.ReloadSceneInClones()  // editor MPPM, fuera de Play: el clon reabre Bootstrap
    //   Vela (F3-15): SendToClones("VelaState" | "VelaRestart" | "VelaContinue" | "VelaSkip" | "VelaResetSaved")
    //   Mapa del timón (F4-03): SendToClones("MapState" | "MapToggle" | "MapSelect", índice | "MapSail" | "MapHalt")
    // Llaman a los mismos métodos que el ratón (ISlotHost) y los botones.
    public static class HudDebug
    {
        private static GameHud Hud => GameHud.Instance;

        public static string State()
        {
            var hud = Hud;
            if (hud == null || hud.Root == null)
            {
                return "sin HUD";
            }
            var root = hud.Root;
            var sb = new StringBuilder();
            var inventory = Inventory.PlayerInventory.Local;
            sb.Append($"HUD de {(inventory != null && inventory.IsReady ? inventory.Object.InputAuthority.ToString() : "-")}");
            sb.Append($" visible={!root.ClassListContains("hud-hidden")} ventana={hud.Mode} cursorLibre={Cameras.UiCursor.IsFree}");
            sb.Append($" | vida {root.Q<Label>("healthValue").text} estamina {root.Q<Label>("staminaValue").text}");
            sb.Append($" alma={root.Q("vitals").ClassListContains("vitals--soul")}");
            if (!root.Q("respawnLabel").ClassListContains("hud-hidden"))
            {
                sb.Append($" '{root.Q<Label>("respawnLabel").text}'");
            }
            sb.Append(" | barra:");
            foreach (var slot in root.Q("hotbar").Children().OfType<ItemSlotElement>())
            {
                sb.Append($" {(slot.ClassListContains("item-slot--selected") ? "*" : string.Empty)}" +
                          $"{(slot.Item != null ? $"{slot.Item.DisplayName}x{slot.Stack.Count}" : "-")}");
            }
            sb.Append($" | aviso '{hud.Prompt.CurrentText}' | avisos: {hud.Notices.Describe()}");
            if (hud.Mode == GameHud.WindowMode.Chest && hud.ChestView.Chest != null)
            {
                sb.Append(" | cofre en ventana:");
                var chest = hud.ChestView.Chest;
                for (var i = 0; i < chest.SlotCount; i++)
                {
                    var slot = hud.ChestView.ChestSlot(i);
                    if (slot != null && slot.Item != null)
                    {
                        sb.Append($" {i}:{slot.Item.DisplayName}x{slot.Stack.Count}");
                    }
                }
                sb.Append($" (resultado '{hud.ChestView.ResultText}')");
            }
            if (hud.Mode == GameHud.WindowMode.Inventory)
            {
                sb.Append($" | crafteo: resultado '{hud.Inventory.Crafting.ResultText}'");
            }
            return sb.ToString();
        }

        public static string Toggle()
        {
            Hud?.ToggleInventory();
            return State();
        }

        public static string Close()
        {
            Hud?.CloseWindows();
            return State();
        }

        public static string Drop(int from, int to)
        {
            var hud = Hud;
            if (hud == null || hud.Mode == GameHud.WindowMode.None)
            {
                return "sin ventana abierta";
            }
            var chest = hud.Mode == GameHud.WindowMode.Chest;
            var grid = chest ? hud.ChestView.Grid : hud.Inventory.Grid;
            var host = chest ? (ISlotHost)hud.ChestView : hud.Inventory;
            host.OnSlotDrop(grid[from], grid[to]);
            return $"soltar {from} -> {to}";
        }

        public static string Click(int slot, int button)
        {
            var hud = Hud;
            if (hud == null || hud.Mode == GameHud.WindowMode.None)
            {
                return "sin ventana abierta";
            }
            var chest = hud.Mode == GameHud.WindowMode.Chest;
            var grid = chest ? hud.ChestView.Grid : hud.Inventory.Grid;
            var host = chest ? (ISlotHost)hud.ChestView : hud.Inventory;
            host.OnSlotClick(grid[slot], button);
            return $"clic {button} en ranura {slot}";
        }

        public static string ClickChest(int slot, int button)
        {
            var hud = Hud;
            if (hud == null || hud.Mode != GameHud.WindowMode.Chest)
            {
                return "sin ventana del cofre";
            }
            ((ISlotHost)hud.ChestView).OnSlotClick(hud.ChestView.ChestSlot(slot), button);
            return $"clic {button} en ranura {slot} del cofre";
        }

        public static string DepositResources()
        {
            var hud = Hud;
            return hud != null && hud.Mode == GameHud.WindowMode.Chest && hud.ChestView.DepositResources()
                ? "Guardar recursos pedido"
                : "sin ventana del cofre";
        }

        public static string Craft(int recipeId)
        {
            var hud = Hud;
            return hud != null && hud.Mode == GameHud.WindowMode.Inventory && hud.Inventory.Crafting.CraftById((ushort)recipeId)
                ? $"crafteo {recipeId} pedido"
                : $"receta {recipeId}: botón inactivo o ventana cerrada";
        }

#if UNITY_EDITOR
        private static readonly ConcurrentQueue<HudDebugMppmCommand> s_mppmQueue = new ConcurrentQueue<HudDebugMppmCommand>();

        // Editor principal: manda una orden a la HUD de cada clon.
        public static string SendToClones(string command, int a = 0, int b = 0)
        {
            if (FusionMppm.Status != FusionMppmStatus.MainInstance || FusionMppm.MainEditor == null)
            {
                return "solo desde el editor principal con MPPM";
            }
            FusionMppm.MainEditor.Send(new HudDebugMppmCommand { Command = command, A = a, B = b });
            return $"enviado a los clones: {command}({a}, {b})";
        }

        internal static void Enqueue(HudDebugMppmCommand command) => s_mppmQueue.Enqueue(command);

        // Editor principal, fuera de Play: cada clon vuelve a abrir la escena (por defecto Bootstrap). Los clones de MPPM
        // no recargan la escena que tienen abierta cuando cambia en disco (p. ej. tras HudBuilder): sin esto entran en
        // Play con la versión vieja de Bootstrap (sin GameHud).
        public static string ReloadSceneInClones(string scenePath = "Assets/_Game/Scenes/Bootstrap.unity")
        {
            if (FusionMppm.Status != FusionMppmStatus.MainInstance || FusionMppm.MainEditor == null)
            {
                return "solo desde el editor principal con MPPM";
            }
            FusionMppm.MainEditor.Send(new HudReloadSceneMppmCommand { ScenePath = scenePath });
            return $"enviado a los clones: abrir {scenePath}";
        }

        private static readonly ConcurrentQueue<string> s_sceneQueue = new ConcurrentQueue<string>();

        internal static void EnqueueSceneReload(string scenePath) => s_sceneQueue.Enqueue(scenePath);

        [UnityEditor.InitializeOnLoadMethod]
        private static void HookEditorUpdate()
        {
            UnityEditor.EditorApplication.update -= PumpSceneReloads;
            UnityEditor.EditorApplication.update += PumpSceneReloads;
        }

        // Hilo principal del editor del clon, solo fuera de Play.
        private static void PumpSceneReloads()
        {
            if (s_sceneQueue.IsEmpty || UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }
            while (s_sceneQueue.TryDequeue(out var path))
            {
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene(path, UnityEditor.SceneManagement.OpenSceneMode.Single);
                Debug.Log($"[HudDebug][MPPM] escena recargada en el clon: {path}");
            }
        }

        // Lo llama GameHud.Update en el hilo principal.
        internal static void PumpMppmCommands()
        {
            while (s_mppmQueue.TryDequeue(out var command))
            {
                string result;
                switch (command.Command)
                {
                    case "State": result = State(); break;
                    case "Toggle": result = Toggle(); break;
                    case "Close": result = Close(); break;
                    case "Drop": result = Drop(command.A, command.B); break;
                    case "Click": result = Click(command.A, command.B); break;
                    case "ClickChest": result = ClickChest(command.A, command.B); break;
                    case "Craft": result = Craft(command.A); break;
                    case "DepositResources": result = DepositResources(); break;
                    case "VelaState": result = VelaTutorialDebug.State(); break;
                    case "VelaRestart": result = VelaTutorialDebug.Restart(); break;
                    case "VelaContinue": result = VelaTutorialDebug.Continue(); break;
                    case "VelaSkip": result = VelaTutorialDebug.Skip(); break;
                    case "VelaResetSaved": result = VelaTutorialDebug.ResetSaved(); break;
                    case "MapState": result = NavigationMapDebug.State(); break;
                    case "MapToggle": result = NavigationMapDebug.Toggle(); break;
                    case "MapSelect": result = NavigationMapDebug.Select(command.A); break;
                    case "MapSail": result = NavigationMapDebug.Sail(); break;
                    case "MapHalt": result = NavigationMapDebug.Halt(); break;
                    default: result = "orden desconocida"; break;
                }
                Debug.Log($"[HudDebug][MPPM] {command.Command}({command.A}, {command.B}) -> {result}");
            }
        }
#endif
    }

#if UNITY_EDITOR
    // Solo editor: orden de depuración de la HUD enviada a los clones de Multiplayer Play Mode.
    [System.Serializable]
    public class HudDebugMppmCommand : FusionMppmCommand
    {
        public string Command;
        public int A, B;

        public override void Execute()
        {
            Debug.Log($"[HudDebug][MPPM] recibido {Command}({A}, {B})");
            HudDebug.Enqueue(this);
        }
    }

    // Solo editor: pide a cada clon que vuelva a abrir una escena (ver HudDebug.ReloadSceneInClones).
    [System.Serializable]
    public class HudReloadSceneMppmCommand : FusionMppmCommand
    {
        public string ScenePath;

        public override void Execute() => HudDebug.EnqueueSceneReload(ScenePath);
    }
#endif
}
