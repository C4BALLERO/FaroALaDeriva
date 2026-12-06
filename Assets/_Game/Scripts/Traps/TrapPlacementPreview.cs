using System;
using FaroALaDeriva.Lighthouse;
using UnityEngine;

namespace FaroALaDeriva.Traps
{
    // Previsualización local de la trampa que el jugador lleva en la mano (F4-09). Solo en el jugador local: la añade
    // PlayerCombat en Spawned. Cada cuadro (LateUpdate) calcula la casilla apuntada (TrapPlacement.AimCell: delante de
    // los pies en la dirección de la cámara) y dibuja el modelo de la trampa en ella, translúcido en verde (válida) o
    // rojo (no válida), colgado del faro. No cambia estado de red: el clic lo envía PlayerCombat y lo valida el host.
    public class TrapPlacementPreview : MonoBehaviour
    {
        private TrapConfig _config;
        private Func<TrapData> _selectedTrap;
        private Func<bool> _canAct;

        private TrapData _shownTrap;
        private GameObject _ghost;
        private Renderer[] _ghostRenderers = new Renderer[0];
        private bool _ghostValid;

        // Casilla apuntada en este cuadro y si vale (para el clic y la HUD).
        public bool HasCell { get; private set; }
        public Vector2Int Cell { get; private set; }
        public TrapPlaceResult Status { get; private set; } = TrapPlaceResult.NotHolding;
        public TrapData Trap => _shownTrap;

        // Local: cambia lo que se previsualiza (para la HUD: "[Clic] Colocar púas" o el motivo de no poder).
        public event Action<TrapPlacementPreview> OnPreviewChanged;

        public void Init(TrapConfig config, Func<TrapData> selectedTrap, Func<bool> canAct)
        {
            _config = config;
            _selectedTrap = selectedTrap;
            _canAct = canAct;
        }

        private void LateUpdate()
        {
#if UNITY_EDITOR
            TrapDebug.PumpMppmCommands();
#endif
            var previousStatus = Status;
            var previousCell = Cell;
            var previousHas = HasCell;
            var trap = _config != null && _selectedTrap != null ? _selectedTrap() : null;
            Evaluate(trap);
            if (previousStatus != Status || previousCell != Cell || previousHas != HasCell || trap != _shownTrap)
            {
                ShowGhost(trap);
                OnPreviewChanged?.Invoke(this);
            }
            else if (_ghost != null && HasCell)
            {
                PlaceGhost();
            }
        }

        private void Evaluate(TrapData trap)
        {
            HasCell = false;
            if (trap == null)
            {
                Status = TrapPlaceResult.NotHolding;
                return;
            }
            if (_canAct != null && !_canAct())
            {
                Status = TrapPlaceResult.CannotAct;
                return;
            }
            var lighthouse = TrapContacts.Lighthouse;
            if (lighthouse == null || _config.deck == null)
            {
                Status = TrapPlaceResult.NoLighthouse;
                return;
            }
            var faro = lighthouse.transform;
            var pose = new Pose(faro.position, faro.rotation);
            var feet = transform.position;
            var localFeet = Quaternion.Inverse(pose.rotation) * (feet - pose.position);
            if (!TrapPlacement.IsOnDeck(_config, localFeet))
            {
                Status = TrapPlaceResult.NotOnDeck;
                return;
            }
            var follow = FaroALaDeriva.Cameras.ThirdPersonCamera.Active;
            var yaw = follow != null ? follow.Yaw : transform.eulerAngles.y;
            Cell = TrapPlacement.AimCell(_config, pose, feet, yaw);
            HasCell = true;
            Status = TrapPlacement.CheckCell(_config, Cell, LighthouseFloors.CurrentFloors);
            if (Status == TrapPlaceResult.Ok && TrapPlacement.PlanarDistance(_config, localFeet, Cell) > _config.placeReach)
            {
                Status = TrapPlaceResult.TooFar;
            }
            // Fuera de la cubierta no se dibuja nada (la casilla no existe)
            if (Status == TrapPlaceResult.OutsideDeck)
            {
                HasCell = false;
            }
        }

        private void ShowGhost(TrapData trap)
        {
            if (trap != _shownTrap)
            {
                DestroyGhost();
                _shownTrap = trap;
                if (trap != null && trap.visualPrefab != null)
                {
                    _ghost = Instantiate(trap.visualPrefab);
                    _ghost.name = "TrapPreview_" + trap.name;
                    foreach (var c in _ghost.GetComponentsInChildren<Collider>(true)) Destroy(c);
                    _ghostRenderers = _ghost.GetComponentsInChildren<Renderer>(true);
                    foreach (var r in _ghostRenderers)
                    {
                        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                        r.receiveShadows = false;
                    }
                    _ghostValid = !(Status == TrapPlaceResult.Ok); // fuerza el primer cambio de material
                }
            }
            if (_ghost == null)
            {
                return;
            }
            _ghost.SetActive(HasCell);
            if (!HasCell)
            {
                return;
            }
            var valid = Status == TrapPlaceResult.Ok;
            if (valid != _ghostValid)
            {
                _ghostValid = valid;
                var material = valid ? _config.previewValid : _config.previewInvalid;
                if (material != null)
                {
                    foreach (var r in _ghostRenderers)
                    {
                        if (r == null) continue;
                        var mats = r.sharedMaterials;
                        for (var i = 0; i < mats.Length; i++) mats[i] = material;
                        r.sharedMaterials = mats;
                    }
                }
            }
            PlaceGhost();
        }

        private void PlaceGhost()
        {
            var lighthouse = TrapContacts.Lighthouse;
            if (lighthouse == null || _ghost == null)
            {
                return;
            }
            if (_ghost.transform.parent != lighthouse.transform)
            {
                _ghost.transform.SetParent(lighthouse.transform, false);
            }
            _ghost.transform.localPosition = TrapPlacement.CellToLocal(_config, Cell) + Vector3.up * 0.01f;
            _ghost.transform.localRotation = TrapPlacement.CellRotation(_config, Cell);
        }

        private void DestroyGhost()
        {
            if (_ghost != null)
            {
                Destroy(_ghost);
            }
            _ghost = null;
            _ghostRenderers = new Renderer[0];
        }

        private void OnDisable()
        {
            DestroyGhost();
            _shownTrap = null;
            HasCell = false;
            Status = TrapPlaceResult.NotHolding;
        }

        private void OnDestroy()
        {
            DestroyGhost();
        }
    }
}
