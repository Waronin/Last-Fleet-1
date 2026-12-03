using System;
using System.Collections.Generic;
using LastFleet.Localization;
using LastFleet.Ships;
using LastFleet.Shared.Text;
using UnityEngine;
using UnityEngine.UIElements;

namespace LastFleet.Hud
{
    /// <summary>
    /// Dragging a squad in the roster onto another capital ship's folder makes that ship its home dock
    /// (README: home dock reassignment). While dragging, a label at the pointer says what the drop would do
    /// or why the dock refuses; the folder under the pointer is marked. The rules live in
    /// <see cref="HomeDockTransfer"/>; this class only handles the pointer and the preview.
    /// </summary>
    public sealed class RosterDrag
    {
        const float StartDistancePixels = 6f;
        const string FolderClass = "roster-folder";
        const string DropClass = "roster-folder--drop";
        const string RefusedClass = "roster-folder--drop-refused";
        const string DraggedRowClass = "roster-row--dragged";

        readonly ShipRegistry _fleet;
        readonly VisualElement _root;
        readonly VisualElement _columnOf;
        readonly VisualElement _ghost;
        readonly Label _ghostTitle;
        readonly Label _ghostDetail;

        VisualElement _source;
        IReadOnlyList<ShipAgent> _ships;
        GameText _squadName;
        int _pointerId = PointerId.invalidPointerId;
        Vector2 _pressPosition;
        bool _dragging;
        bool _suppressClick;
        VisualElement _targetFolder;
        ShipAgent _targetCarrier;
        Hangar _targetHangar;

        /// <param name="root">Where the drag label is added: the document's root.</param>
        /// <param name="columnOf">The roster panel, whose column the drag label keeps to.</param>
        public RosterDrag(ShipRegistry fleet, VisualElement root, VisualElement columnOf)
        {
            _fleet = fleet ?? throw new ArgumentNullException(nameof(fleet));
            _root = root ?? throw new ArgumentNullException(nameof(root));
            _columnOf = columnOf ?? throw new ArgumentNullException(nameof(columnOf));

            _ghost = new VisualElement { pickingMode = PickingMode.Ignore };
            _ghost.AddToClassList("roster-drag");
            _ghostTitle = new Label { pickingMode = PickingMode.Ignore };
            _ghostTitle.AddToClassList("roster-drag__title");
            _ghostDetail = new Label { pickingMode = PickingMode.Ignore };
            _ghostDetail.AddToClassList("roster-drag__detail");
            _ghost.Add(_ghostTitle);
            _ghost.Add(_ghostDetail);
        }

        /// <summary>The result of a drop, for the notice feed.</summary>
        public event Action<GameText> Notice;

        /// <summary>A drag is running; the roster must not rebuild its rows under it.</summary>
        public bool IsDragging => _dragging;

        /// <summary>Lets the player drag a row; whichever row of a squad is dragged, the whole squad moves.</summary>
        public void MakeDraggable(VisualElement row, IReadOnlyList<ShipAgent> ships, GameText squadName)
        {
            row.RegisterCallback<PointerDownEvent>(evt => OnPointerDown(row, ships, squadName, evt));
            row.RegisterCallback<PointerMoveEvent>(OnPointerMove);
            row.RegisterCallback<PointerUpEvent>(OnPointerUp);
            row.RegisterCallback<PointerCaptureOutEvent>(evt => Cancel());
        }

        /// <summary>True once for the click that ends a drag, which must not select.</summary>
        public bool ConsumeClick()
        {
            bool suppressed = _suppressClick;
            _suppressClick = false;
            return suppressed;
        }

        public void Cancel()
        {
            // Cleared first: releasing the capture sends a capture-out event that cancels again.
            VisualElement source = _source;
            int pointerId = _pointerId;
            _source = null;
            _ships = null;
            _pointerId = PointerId.invalidPointerId;
            _dragging = false;
            SetTarget(null, null);
            _ghost.RemoveFromHierarchy();
            if (source == null)
            {
                return;
            }
            source.RemoveFromClassList(DraggedRowClass);
            if (source.HasPointerCapture(pointerId))
            {
                source.ReleasePointer(pointerId);
            }
        }

        void OnPointerDown(VisualElement row, IReadOnlyList<ShipAgent> ships, GameText squadName, PointerDownEvent evt)
        {
            _suppressClick = false;
            if (evt.button != 0 || ships.Count == 0)
            {
                return;
            }
            _source = row;
            _ships = ships;
            _squadName = squadName;
            _pointerId = evt.pointerId;
            _pressPosition = evt.position;
            _dragging = false;
            row.CapturePointer(evt.pointerId);
        }

        void OnPointerMove(PointerMoveEvent evt)
        {
            if (_source == null || evt.pointerId != _pointerId)
            {
                return;
            }
            Vector2 position = evt.position;
            if (!_dragging)
            {
                if (Vector2.Distance(position, _pressPosition) < StartDistancePixels)
                {
                    return;
                }
                _dragging = true;
                _source.AddToClassList(DraggedRowClass);
                _root.Add(_ghost);
            }
            UpdateTarget(position);
            // The label follows the pointer down the roster but stays in the roster's column: right of it
            // the IMGUI developer overlay would draw over it.
            Rect column = _root.WorldToLocal(_columnOf.worldBound);
            Vector2 local = _root.WorldToLocal(position);
            _ghost.style.left = column.xMin + 8f;
            _ghost.style.width = Mathf.Max(0f, column.width - 16f);
            _ghost.style.top = local.y + 14f;
        }

        void OnPointerUp(PointerUpEvent evt)
        {
            if (_source == null || evt.pointerId != _pointerId)
            {
                return;
            }
            bool wasDragging = _dragging;
            IReadOnlyList<ShipAgent> ships = _ships;
            GameText squadName = _squadName;
            ShipAgent carrier = _targetCarrier;
            Hangar hangar = _targetHangar;
            Cancel();
            if (!wasDragging)
            {
                return;
            }
            _suppressClick = true;
            if (carrier == null)
            {
                return;
            }
            if (hangar == null)
            {
                Notice?.Invoke(HudTexts.RosterDockRefused.Format(("carrier", carrier.DisplayName), ("squad", squadName), ("reason", HudTexts.RosterDockNoHangar.Format())));
                return;
            }
            Drop(ships, squadName, carrier, hangar);
        }

        void Drop(IReadOnlyList<ShipAgent> ships, GameText squadName, ShipAgent carrier, Hangar hangar)
        {
            HomeDockPlan plan = HomeDockTransfer.Apply(ships, hangar, _fleet.Ships);
            if (plan.IsPossible)
            {
                Notice?.Invoke(HudTexts.RosterDockChanged.Format(("squad", squadName), ("carrier", carrier.DisplayName)));
                return;
            }
            if (plan.Refusal != HomeDockRefusal.AlreadyHome)
            {
                Notice?.Invoke(HudTexts.RosterDockRefused.Format(("carrier", carrier.DisplayName), ("squad", squadName), ("reason", ReasonOf(plan))));
            }
        }

        void UpdateTarget(Vector2 position)
        {
            VisualElement folder = FolderAt(position);
            ShipAgent carrier = folder?.userData as ShipAgent;
            if (folder != _targetFolder || carrier != _targetCarrier)
            {
                SetTarget(carrier != null ? folder : null, carrier);
            }

            GameText title = _squadName;
            GameText detail = HudTexts.RosterDockHint.Format();
            if (_targetCarrier != null)
            {
                title = HudTexts.RosterDockTarget.Format(("squad", _squadName), ("carrier", _targetCarrier.DisplayName));
                bool possible = false;
                if (_targetHangar == null)
                {
                    detail = HudTexts.RosterDockNoHangar.Format();
                }
                else
                {
                    HomeDockPlan plan = HomeDockTransfer.Plan(_ships, _targetHangar, _fleet.Ships);
                    possible = plan.IsPossible;
                    detail = possible ? ConsequenceOf(plan) : ReasonOf(plan);
                }
                _targetFolder.EnableInClassList(DropClass, possible);
                _targetFolder.EnableInClassList(RefusedClass, !possible);
            }
            SetText(_ghostTitle, GameTextResolver.Resolve(title));
            SetText(_ghostDetail, GameTextResolver.Resolve(detail));
        }

        void SetTarget(VisualElement folder, ShipAgent carrier)
        {
            _targetFolder?.RemoveFromClassList(DropClass);
            _targetFolder?.RemoveFromClassList(RefusedClass);
            _targetFolder = folder;
            _targetCarrier = carrier;
            _targetHangar = null;
            if (carrier != null && carrier.TryGetComponent(out Hangar hangar))
            {
                _targetHangar = hangar;
            }
        }

        VisualElement FolderAt(Vector2 position)
        {
            VisualElement element = _root.panel?.Pick(position);
            while (element != null && !element.ClassListContains(FolderClass))
            {
                element = element.parent;
            }
            return element;
        }

        static GameText ConsequenceOf(HomeDockPlan plan)
        {
            return plan.Launching > 0
                ? HudTexts.RosterDockLaunches.Format(("count", plan.Launching))
                : HudTexts.RosterDockKeepsTask.Format();
        }

        static GameText ReasonOf(HomeDockPlan plan)
        {
            return plan.Refusal switch
            {
                HomeDockRefusal.AlreadyHome => HudTexts.RosterDockAlreadyHome.Format(),
                HomeDockRefusal.JumpCharging => HudTexts.RosterDockJumpCharging.Format(),
                HomeDockRefusal.NotEnoughRoom => HudTexts.RosterDockNoRoom.Format(("free", Math.Max(0, plan.Capacity - plan.Assigned)), ("needed", plan.Moving)),
                _ => throw new ArgumentOutOfRangeException(nameof(plan), plan.Refusal, "A possible plan has no refusal reason.")
            };
        }

        static void SetText(TextElement element, string text)
        {
            if (element.text != text)
            {
                element.text = text;
            }
        }
    }
}
