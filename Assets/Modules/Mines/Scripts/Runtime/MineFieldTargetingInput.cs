using System;
using LastFleet.Shared.Blockout;
using LastFleet.Shared.Text;
using LastFleet.ShipControl;
using LastFleet.Ships;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LastFleet.Mines
{
    /// <summary>
    /// Placing a mine field. B (or the ship window's button) starts placing with a selected minelayer
    /// that has mines, docked or in flight; a ring the size of the covered area follows the pointer in
    /// the viewed zone, a left click sends the minelayer there, a right click or B again cancels.
    /// Meanwhile the mouse does not select or order ships.
    /// </summary>
    public sealed class MineFieldTargetingInput : MonoBehaviour
    {
        const int RingSegments = 64;

        [SerializeField] Camera _camera;
        [SerializeField] ShipCommandInput _commandInput;
        [SerializeField] MineService _mines;
        [SerializeField] Material _previewMaterial;
        [SerializeField, Min(0.01f)] float _previewWidthUnits = 1f;

        LineRenderer _preview;
        MineLayer _layer;
        // Kept apart from the layer: a destroyed layer compares equal to null, placing must still end.
        bool _isTargeting;

        public bool IsTargeting => _isTargeting;

        /// <summary>Feedback for the player: how to place, cancelled, or why placing cannot start.</summary>
        public event Action<GameText> Notice;

        void Awake()
        {
            if (_camera == null || _commandInput == null || _mines == null || _previewMaterial == null)
            {
                Debug.LogError("MineFieldTargetingInput needs the camera, the ship command input, the mine service and a preview material.", this);
                enabled = false;
                return;
            }
            _preview = BlockoutPrimitives.CreateLine(transform, _previewMaterial, "Mine Field Preview", _previewWidthUnits);
            BlockoutPrimitives.SetCircle(_preview, Vector3.zero, 1f, RingSegments);
            _preview.enabled = false;
        }

        void OnDisable()
        {
            EndTargeting();
        }

        /// <summary>Starts placing with a selected minelayer that has mines, preferring an idle one; returns feedback.</summary>
        public GameText BeginTargeting()
        {
            if (_commandInput.ActiveZone == null)
            {
                return MineTexts.NoViewedZone;
            }
            MineLayer layer = null;
            MineOrderReadiness reason = MineOrderReadiness.NoMines;
            foreach (ShipAgent ship in _commandInput.Selection.Ships)
            {
                if (!ship.TryGetComponent(out MineLayer candidate))
                {
                    continue;
                }
                MineOrderReadiness readiness = _mines.CheckOrder(candidate);
                if (readiness != MineOrderReadiness.Ready)
                {
                    reason = readiness;
                    continue;
                }
                if (layer == null || (layer.IsAutomationActive && !candidate.IsAutomationActive))
                {
                    layer = candidate;
                }
            }
            if (layer == null)
            {
                return ReasonText(reason);
            }

            _layer = layer;
            _isTargeting = true;
            _commandInput.SuspendMouseCommands(this);
            return MineTexts.TargetingHint;
        }

        public static GameText ReasonText(MineOrderReadiness reason)
        {
            return reason == MineOrderReadiness.NoCrew ? MineTexts.NoCrew : MineTexts.NoMines;
        }

        void Update()
        {
            Mouse mouse = Mouse.current;
            Keyboard keyboard = Keyboard.current;
            if (mouse == null || keyboard == null)
            {
                return;
            }

            if (keyboard.bKey.wasPressedThisFrame)
            {
                if (IsTargeting)
                {
                    Cancel();
                }
                else if (_commandInput.ActiveZone != null && SelectionHasLayer())
                {
                    Notice?.Invoke(BeginTargeting());
                }
                return;
            }
            if (!IsTargeting)
            {
                return;
            }

            // The minelayer was lost or emptied, or the player looks at no zone: placing makes no sense any more.
            if (_layer == null || _mines.CheckOrder(_layer) != MineOrderReadiness.Ready || _commandInput.ActiveZone == null)
            {
                Cancel();
                return;
            }

            Vector2 pointer = mouse.position.ReadValue();
            bool hasPoint = _commandInput.ActiveZone.Zone.TryRaycastPlane(_camera.ScreenPointToRay(pointer), out Vector3 worldPoint);
            bool overUi = _commandInput.IsOverUi(pointer);
            UpdatePreview(hasPoint && !overUi, worldPoint);

            if (mouse.rightButton.wasPressedThisFrame)
            {
                Cancel();
                return;
            }
            if (mouse.leftButton.wasPressedThisFrame && hasPoint && !overUi)
            {
                MineOrderReadiness result = _mines.OrderField(_layer, _commandInput.ActiveZone, worldPoint);
                if (result != MineOrderReadiness.Ready)
                {
                    Notice?.Invoke(ReasonText(result));
                }
                else if (PlayerLaunches.LaunchHeldShipsWithOrders(new[] { _layer.Ship }) > 0)
                {
                    // Laying a field is a launch on purpose, also while the fleet charges its jump.
                    Notice?.Invoke(ShipControlTexts.LaunchDuringJumpCharge.Format(("count", 1)));
                }
                EndTargeting();
            }
        }

        bool SelectionHasLayer()
        {
            foreach (ShipAgent ship in _commandInput.Selection.Ships)
            {
                if (ship.TryGetComponent(out MineLayer _))
                {
                    return true;
                }
            }
            return false;
        }

        void UpdatePreview(bool visible, Vector3 worldPoint)
        {
            _preview.enabled = visible;
            if (!visible)
            {
                return;
            }
            _preview.transform.position = worldPoint;
            _preview.transform.rotation = _commandInput.ActiveZone.transform.rotation;
            _preview.transform.localScale = Vector3.one * _mines.CoverageRadiusUnits(_layer);
        }

        void Cancel()
        {
            EndTargeting();
            Notice?.Invoke(MineTexts.TargetingCancelled);
        }

        void EndTargeting()
        {
            if (_commandInput != null)
            {
                _commandInput.ResumeMouseCommands(this);
            }
            if (_preview != null)
            {
                _preview.enabled = false;
            }
            _layer = null;
            _isTargeting = false;
        }
    }
}
