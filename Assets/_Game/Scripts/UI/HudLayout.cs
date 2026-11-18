using UnityEngine.UIElements;

namespace FaroALaDeriva.UI
{
    // Pequeñas piezas de maquetación compartidas por las ventanas.
    public static class HudLayout
    {
        // Cuatro remaches de latón en las esquinas de un panel de madera.
        public static void AddRivets(VisualElement panel)
        {
            foreach (var corner in new[] { "rivet--tl", "rivet--tr", "rivet--bl", "rivet--br" })
            {
                var rivet = new VisualElement { pickingMode = PickingMode.Ignore };
                rivet.AddToClassList("rivet");
                rivet.AddToClassList(corner);
                panel.Add(rivet);
            }
        }
    }
}
