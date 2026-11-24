using UnityEngine;

namespace FaroALaDeriva.UI
{
    // Herramientas de prueba del tutorial de Vela (F3-15), para "script eval" del Unity CLI:
    //   FaroALaDeriva.UI.VelaTutorialDebug.State()      // paso, fase, pasos hechos, bocadillo y Vela de esta instancia
    //   FaroALaDeriva.UI.VelaTutorialDebug.Restart()    // borra la marca guardada y empieza desde el saludo
    //   FaroALaDeriva.UI.VelaTutorialDebug.ResetSaved() // solo borra la marca (la próxima partida tendrá tutorial)
    //   FaroALaDeriva.UI.VelaTutorialDebug.Continue()   // como la tecla de seguir (F)
    //   FaroALaDeriva.UI.VelaTutorialDebug.Skip()       // como pulsar F1 dos veces: salta y lo guarda
    //   FaroALaDeriva.UI.VelaTutorialDebug.Say("Hola", 4) // gancho: Vela dice una línea suelta
    //   FaroALaDeriva.UI.HudDebug.SendToClones("VelaState") // editor MPPM (órdenes: VelaState, VelaRestart,
    //                                                       // VelaContinue, VelaSkip, VelaResetSaved)
    // Las acciones del jugador (andar, recolectar, craftear...) se prueban con las herramientas de cada sistema
    // (BoatDebug.WalkTo, GatherDebug.Press, CraftingDebug.Craft, OilLampDebug.PressInteract, CycleDebug.SetPhase).
    // Reiniciar también desde el menú del editor: Faro a la Deriva > Tutorial > Reiniciar tutorial de Vela.
    public static class VelaTutorialDebug
    {
        private static VelaTutorial Tutorial => GameHud.Instance != null ? GameHud.Instance.Vela : null;

        public static string State()
        {
            var tutorial = Tutorial;
            return tutorial != null ? tutorial.Describe() : "sin tutorial (sin HUD o sin VelaTutorialConfig)";
        }

        public static string Restart()
        {
            var tutorial = Tutorial;
            if (tutorial == null)
            {
                return State();
            }
            ResetSaved();
            if (Inventory.PlayerInventory.Local == null)
            {
                return "marca borrada; sin jugador local: empezará al entrar en partida";
            }
            tutorial.StartTutorial();
            return State();
        }

        public static string ResetSaved()
        {
            var hud = GameHud.Instance;
            var config = FindConfig();
            if (config == null)
            {
                return "sin VelaTutorialConfig";
            }
            VelaTutorial.ResetSaved(config);
            return $"borrada la marca '{config.donePrefsKey}'" + (hud == null ? " (sin HUD)" : string.Empty);
        }

        public static string Continue()
        {
            Tutorial?.Continue();
            return State();
        }

        public static string Skip()
        {
            Tutorial?.Skip(true);
            return State();
        }

        public static string Say(string text, float seconds = 4f)
        {
            Tutorial?.Say(text, seconds);
            return State();
        }

        private static VelaTutorialConfig FindConfig()
        {
            var hud = GameHud.Instance;
            if (hud != null && hud.Config != null && hud.Config.velaTutorial != null)
            {
                return hud.Config.velaTutorial;
            }
            var all = Resources.FindObjectsOfTypeAll<VelaTutorialConfig>();
            return all.Length > 0 ? all[0] : null;
        }
    }
}
