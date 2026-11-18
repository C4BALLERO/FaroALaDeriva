using UnityEngine;
using UnityEngine.UIElements;

namespace FaroALaDeriva.UI
{
    // Quien maneja las ranuras de una ventana (inventario o cofre): decide qué pasa al hacer clic, arrastrar y soltar.
    // La UI no cambia nada por sí misma: estos métodos llaman a las APIs de petición (RequestMove, RequestDeposit...).
    public interface ISlotHost
    {
        bool CanDrag(ItemSlotElement slot);
        // button: 0 izquierdo, 1 derecho.
        void OnSlotClick(ItemSlotElement slot, int button);
        // to = ranura bajo el puntero al soltar (null si no hay ninguna).
        void OnSlotDrop(ItemSlotElement from, ItemSlotElement to);
        void OnSlotHover(ItemSlotElement slot, bool entered);
    }

    // Clic, clic derecho, arrastrar y soltar sobre una ranura. Un solo arrastre a la vez (DragGhost compartido).
    // Pensado para ratón; con mando se añadirá una selección por foco que llame a los mismos métodos de ISlotHost.
    public class SlotPointerManipulator : PointerManipulator
    {
        private readonly ISlotHost _host;
        private readonly DragGhost _ghost;
        private readonly float _threshold;
        private int _pointerId = -1;
        private Vector2 _start;
        private bool _dragging;

        public SlotPointerManipulator(ISlotHost host, DragGhost ghost, float threshold)
        {
            _host = host;
            _ghost = ghost;
            _threshold = threshold;
        }

        private ItemSlotElement Slot => target as ItemSlotElement;

        protected override void RegisterCallbacksOnTarget()
        {
            target.RegisterCallback<PointerDownEvent>(OnPointerDown);
            target.RegisterCallback<PointerMoveEvent>(OnPointerMove);
            target.RegisterCallback<PointerUpEvent>(OnPointerUp);
            target.RegisterCallback<PointerCaptureOutEvent>(OnCaptureOut);
            target.RegisterCallback<PointerEnterEvent>(OnPointerEnter);
            target.RegisterCallback<PointerLeaveEvent>(OnPointerLeave);
        }

        protected override void UnregisterCallbacksFromTarget()
        {
            target.UnregisterCallback<PointerDownEvent>(OnPointerDown);
            target.UnregisterCallback<PointerMoveEvent>(OnPointerMove);
            target.UnregisterCallback<PointerUpEvent>(OnPointerUp);
            target.UnregisterCallback<PointerCaptureOutEvent>(OnCaptureOut);
            target.UnregisterCallback<PointerEnterEvent>(OnPointerEnter);
            target.UnregisterCallback<PointerLeaveEvent>(OnPointerLeave);
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            if (evt.button == 1)
            {
                _host.OnSlotClick(Slot, 1);
                evt.StopPropagation();
                return;
            }
            if (evt.button != 0 || _pointerId >= 0)
            {
                return;
            }
            _pointerId = evt.pointerId;
            _start = evt.position;
            _dragging = false;
            target.CapturePointer(_pointerId);
            evt.StopPropagation();
        }

        private void OnPointerMove(PointerMoveEvent evt)
        {
            if (_pointerId != evt.pointerId || !target.HasPointerCapture(_pointerId))
            {
                return;
            }
            var position = (Vector2)evt.position;
            if (!_dragging && (position - _start).sqrMagnitude > _threshold * _threshold && _host.CanDrag(Slot))
            {
                _dragging = true;
                _ghost.Begin(Slot);
            }
            if (_dragging)
            {
                _ghost.Move(position);
            }
            evt.StopPropagation();
        }

        private void OnPointerUp(PointerUpEvent evt)
        {
            if (_pointerId != evt.pointerId || evt.button != 0)
            {
                return;
            }
            var wasDragging = _dragging;
            var pointerId = _pointerId;
            _pointerId = -1;
            _dragging = false;
            var dropTarget = wasDragging ? ItemVisuals.SlotAt(target.panel, evt.position) : null;
            _ghost.End();
            if (target.HasPointerCapture(pointerId))
            {
                target.ReleasePointer(pointerId);
            }
            if (wasDragging)
            {
                _host.OnSlotDrop(Slot, dropTarget);
            }
            else
            {
                _host.OnSlotClick(Slot, 0);
            }
            evt.StopPropagation();
        }

        // La captura se pierde sin soltar (ventana cerrada, foco perdido): se cancela el arrastre.
        private void OnCaptureOut(PointerCaptureOutEvent evt)
        {
            if (_pointerId < 0)
            {
                return;
            }
            _pointerId = -1;
            _dragging = false;
            _ghost.End();
        }

        private void OnPointerEnter(PointerEnterEvent evt) => _host.OnSlotHover(Slot, true);

        private void OnPointerLeave(PointerLeaveEvent evt) => _host.OnSlotHover(Slot, false);
    }

    // Copia de la ranura que sigue al puntero mientras se arrastra. Marca el origen y la ranura de destino.
    public class DragGhost
    {
        private readonly VisualElement _layer;
        private readonly ItemSlotElement _ghost;
        private ItemSlotElement _source;
        private ItemSlotElement _hover;

        public bool IsDragging => _source != null;
        public ItemSlotElement Source => _source;

        public DragGhost(VisualElement layer)
        {
            _layer = layer;
            _ghost = new ItemSlotElement(SlotZone.Inventory, -1) { pickingMode = PickingMode.Ignore };
            _ghost.AddToClassList("drag-ghost");
            _ghost.AddToClassList("hud-hidden");
            _ghost.usageHints = UsageHints.DynamicTransform;
            layer.Add(_ghost);
        }

        public void Begin(ItemSlotElement source)
        {
            _source = source;
            _ghost.Set(source.Stack, source.Item);
            source.AddToClassList("item-slot--drag-source");
            _ghost.RemoveFromClassList("hud-hidden");
            _ghost.BringToFront();
        }

        public void Move(Vector2 panelPosition)
        {
            if (_source == null)
            {
                return;
            }
            var local = _layer.WorldToLocal(panelPosition);
            var half = new Vector2(_ghost.resolvedStyle.width, _ghost.resolvedStyle.height) * 0.5f;
            if (float.IsNaN(half.x))
            {
                half = new Vector2(38f, 38f);
            }
            _ghost.style.translate = new StyleTranslate(new Translate(local.x - half.x, local.y - half.y));
            SetHover(ItemVisuals.SlotAt(_layer.panel, panelPosition));
        }

        public void End()
        {
            if (_source != null)
            {
                _source.RemoveFromClassList("item-slot--drag-source");
            }
            _source = null;
            SetHover(null);
            _ghost.AddToClassList("hud-hidden");
        }

        private void SetHover(ItemSlotElement slot)
        {
            if (slot == _source)
            {
                slot = null;
            }
            if (_hover == slot)
            {
                return;
            }
            _hover?.RemoveFromClassList("item-slot--drop-target");
            _hover = slot;
            _hover?.AddToClassList("item-slot--drop-target");
        }
    }
}
