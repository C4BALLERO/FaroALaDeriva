using FaroALaDeriva.Lighthouse;
using UnityEngine;
using UnityEngine.UIElements;

namespace FaroALaDeriva.UI
{
    // Tira de viaje (F4-03), arriba al centro: la ven todos mientras el faro navega ("Rumbo a Arrecife · ~12 s" y la
    // barra de progreso). Se oculta con el mapa abierto. Va dentro de "topCenter": el indicador del faro (F6-01)
    // puede ir encima en el mismo contenedor.
    public class HudVoyageStrip
    {
        private readonly VisualElement _root;
        private readonly Label _text;
        private readonly VisualElement _fill;
        private readonly UiTexts _texts;
        private readonly NavigationMapConfig _config;

        public HudVoyageStrip(VisualElement hudRoot, UiTexts texts, NavigationMapConfig config)
        {
            _root = hudRoot.Q("voyageStrip");
            _text = _root.Q<Label>("voyageText");
            _fill = _root.Q("voyageFill");
            _root.Q<Label>("voyageKey").text = texts.voyageStripMapKey;
            _texts = texts;
            _config = config;
        }

        public bool IsVisible => !_root.ClassListContains("hud-hidden");
        public string Text => _text.text;

        public void Tick(bool mapOpen)
        {
            var navigation = LighthouseNavigation.Instance;
            var show = _config.showVoyageStrip && !mapOpen && navigation != null && navigation.IsReady && navigation.IsSailing;
            _root.EnableInClassList("hud-hidden", !show);
            if (!show)
            {
                return;
            }
            var halting = (bool)navigation.Halting;
            _root.EnableInClassList("voyage-strip--halting", halting);
            _text.text = halting
                ? _texts.voyageStripHalting
                : UiTexts.Format(_texts.voyageStripFormat, navigation.DestinationName(navigation.Destination), navigation.EtaSeconds);
            _fill.style.width = Length.Percent(Mathf.Clamp01(navigation.Progress01) * 100f);
        }

        public void Hide() => _root.AddToClassList("hud-hidden");
    }
}
