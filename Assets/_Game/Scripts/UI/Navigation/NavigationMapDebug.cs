using System.Linq;
using System.Text;
using FaroALaDeriva.Lighthouse;
using UnityEngine;

namespace FaroALaDeriva.UI
{
    // Pruebas del mapa del timón (F4-03), para "script eval" del Unity CLI:
    //   FaroALaDeriva.UI.NavigationMapDebug.State()     // qué muestra la carta y la tira de viaje en esta instancia
    //   FaroALaDeriva.UI.NavigationMapDebug.Toggle()    // como M
    //   FaroALaDeriva.UI.NavigationMapDebug.Select(2)   // clic en la isla 2 de la carta
    //   FaroALaDeriva.UI.NavigationMapDebug.Sail()      // botón "Zarpar"
    //   FaroALaDeriva.UI.NavigationMapDebug.SailTo(2)   // doble clic en la isla 2
    //   FaroALaDeriva.UI.NavigationMapDebug.Halt()      // botón "Echar el ancla"
    //   En los clones: HudDebug.SendToClones("MapState" | "MapToggle" | "MapSelect", i | "MapSail" | "MapHalt")
    // Llaman a los mismos métodos que el ratón y los botones de la ventana.
    public static class NavigationMapDebug
    {
        private static GameHud Hud => GameHud.Instance;

        public static string State()
        {
            var hud = Hud;
            if (hud == null || hud.Map == null)
            {
                return "sin HUD o sin NavigationMapConfig";
            }
            var map = hud.Map;
            var sb = new StringBuilder();
            sb.Append($"ventana={hud.Mode} carta={(map.IsOpen ? "abierta" : "cerrada")} timonel={map.CanCommand} " +
                      $"cursorLibre={Cameras.UiCursor.IsFree}");
            if (map.IsOpen)
            {
                sb.Append($" | estado '{map.StatusText}' elegida '{map.SelectedText}' zarpar={map.SailEnabled} " +
                          $"ancla={map.HaltEnabled} aviso '{map.WarningText}' resultado '{map.ResultText}'");
                sb.Append($" | islas en la carta: {map.Chart.MarkerCount} [{string.Join(",", map.Chart.MarkerIndices)}] " +
                          $"medio lado {map.Chart.HalfExtent:0} m");
            }
            if (hud.Voyage != null)
            {
                sb.Append($" | tira {(hud.Voyage.IsVisible ? $"'{hud.Voyage.Text}'" : "oculta")}");
            }
            var nav = LighthouseNavigation.Instance;
            if (nav != null && nav.IsReady)
            {
                sb.Append($" | nav {nav.Status} destino={nav.DestinationName(nav.Destination)} " +
                          $"elegida={nav.DestinationName(nav.SelectedDestination)} {nav.Progress01 * 100f:0}% ETA {nav.EtaSeconds:0.0} s");
            }
            sb.Append($" | avisos: {hud.Notices.Describe()}");
            return sb.ToString();
        }

        public static string Toggle()
        {
            Hud?.ToggleMap();
            return State();
        }

        public static string Select(int index) => Run(m => m.Select(index), $"Select({index})");
        public static string SailTo(int index) => Run(m => m.SailTo(index), $"SailTo({index})");
        public static string Sail() => Run(m => m.Sail(), "Sail");
        public static string Halt() => Run(m => m.Halt(), "Halt");

        // Islas de la carta con su índice (para elegir en las pruebas).
        public static string Islands()
        {
            var nav = LighthouseNavigation.Instance;
            if (nav == null || !nav.IsReady)
            {
                return "sin navegación";
            }
            return string.Join(" · ", nav.Destinations.Select(d =>
            {
                nav.EstimateTrip(d.Index, out var m, out var s);
                return $"[{d.Index}] {d.Name} {m:0} m ~{s:0} s";
            }));
        }

        private static string Run(System.Func<NavigationMapWindow, bool> action, string what)
        {
            var hud = Hud;
            if (hud == null || hud.Map == null)
            {
                return "sin mapa";
            }
            var ok = action(hud.Map);
            Debug.Log($"[MapaTimón] {what} -> {(ok ? "enviado" : "rechazado en local")}");
            return $"{what}: {(ok ? "enviado" : "rechazado (no llevas el timón)")}";
        }
    }
}
