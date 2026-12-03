using System;
using System.Collections.Generic;
using System.Text;
using LastFleet.Inspection;
using LastFleet.Localization;
using LastFleet.Shared.Text;
using LastFleet.ShipControl;
using LastFleet.Ships;
using UnityEngine;
using UnityEngine.UIElements;

namespace LastFleet.Hud
{
    /// <summary>
    /// The ship window of the selection, bottom right (README: selection panel), replacing the IMGUI ship
    /// window. Selected ships that are the same share one row as in the roster and split apart when they differ
    /// (<see cref="SelectionGroups"/>); a click on a row selects just its ships. One selected ship can unfold
    /// its details. Below are the commands of the selection (<see cref="SelectionActionBar"/>).
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class HudSelectionPanel : MonoBehaviour
    {
        const float RefreshIntervalSeconds = 0.25f;
        const float UnderAttackSeconds = 5f;
        const string HiddenClass = "selection-panel--hidden";

        [SerializeField] UIDocument _document;
        [SerializeField] ShipRegistry _fleet;
        [SerializeField] ShipCommandInput _shipInput;

        readonly SelectionGroups _groups = new SelectionGroups();
        readonly List<RosterRow> _rows = new List<RosterRow>();
        readonly List<GameText> _detailLines = new List<GameText>();
        readonly StringBuilder _layoutKey = new StringBuilder();
        Func<ShipAgent, SelectionShipKey> _keyOf;
        RosterShipStatus _status;
        SelectionActionBar _actions;
        VisualElement _panel;
        Label _title;
        Button _detailsToggle;
        VisualElement _rowContainer;
        VisualElement _details;
        IInspectionTarget _target;
        string _shownLayoutKey;
        bool _detailsOpen;
        float _nextRefreshTime;

        /// <summary>Feedback from an executed command, for the notice feed.</summary>
        public event Action<GameText> Notice;

        void Awake()
        {
            if (_document == null || _fleet == null || _shipInput == null)
            {
                Debug.LogError("HudSelectionPanel needs its UI document, the fleet's ship registry and the ship command input for the selection and click blocking.", this);
                enabled = false;
                return;
            }
            _status = new RosterShipStatus(_fleet, UnderAttackSeconds);
            _keyOf = ship => new SelectionShipKey(ship.ClassName, RosterShipStatus.PlaceOf(ship), _status.TaskCodeOf(ship), _status.AlertOf(ship).Kind);
        }

        void OnEnable()
        {
            _status.Attach();
        }

        void OnDisable()
        {
            if (_status != null)
            {
                _status.Detach();
            }
            if (_panel != null)
            {
                _detailsToggle.clicked -= ToggleDetails;
                _actions.Notice -= RaiseNotice;
            }
            _panel = null;
            if (_shipInput != null)
            {
                _shipInput.ClearBlockedScreenArea(this);
            }
        }

        /// <summary>Shows the selection's ship window; it hides itself once the target is no longer valid.</summary>
        public void Show(IInspectionTarget target)
        {
            _target = target;
            _nextRefreshTime = 0f;
        }

        public void Clear()
        {
            _target = null;
            _nextRefreshTime = 0f;
        }

        void Update()
        {
            if (_panel == null && !TryBind())
            {
                return;
            }
            if (Time.unscaledTime >= _nextRefreshTime)
            {
                _nextRefreshTime = Time.unscaledTime + RefreshIntervalSeconds;
                Refresh();
            }
        }

        void LateUpdate()
        {
            if (_panel == null)
            {
                return;
            }
            if (!_panel.ClassListContains(HiddenClass) && PanelScreenArea.TryGet(_panel, out Rect screenArea))
            {
                _shipInput.SetBlockedScreenArea(this, screenArea);
            }
            else
            {
                _shipInput.ClearBlockedScreenArea(this);
            }
        }

        bool TryBind()
        {
            VisualElement panel = _document.rootVisualElement?.Q("selection-panel");
            if (panel == null)
            {
                return false;
            }
            _document.rootVisualElement.pickingMode = PickingMode.Ignore;
            _panel = panel;
            _title = panel.Q<Label>("selection-title");
            _detailsToggle = panel.Q<Button>("selection-details-toggle");
            _rowContainer = panel.Q("selection-rows");
            _details = panel.Q("selection-details");
            _actions = new SelectionActionBar(panel.Q("selection-actions"), panel.Q<Label>("selection-reason"));
            _detailsToggle.clicked += ToggleDetails;
            _actions.Notice += RaiseNotice;
            _shownLayoutKey = null;
            _rows.Clear();
            _rowContainer.Clear();
            return true;
        }

        void Refresh()
        {
            ShipSelection selection = _shipInput.Selection;
            if (_target == null || !_target.IsValid || selection.Count == 0)
            {
                if (!_panel.ClassListContains(HiddenClass))
                {
                    _panel.AddToClassList(HiddenClass);
                    _actions.Reset();
                }
                return;
            }
            _panel.RemoveFromClassList(HiddenClass);
            SetText(_title, GameTextResolver.Resolve(_target.Title));

            _groups.Build(selection.Ships, _keyOf);
            RebuildRowsIfNeeded();
            for (int i = 0; i < _rows.Count; i++)
            {
                UpdateRow(_rows[i], _groups.All[i]);
            }
            ShowDetails(selection.Count == 1);
            _actions.Refresh(_target);
        }

        void RebuildRowsIfNeeded()
        {
            _layoutKey.Clear();
            foreach (SelectionGroups.Group group in _groups.All)
            {
                _layoutKey.Append(group.First.GetEntityId().ToString()).Append('x').Append(group.Ships.Count).Append('|');
            }
            string key = _layoutKey.ToString();
            if (key == _shownLayoutKey)
            {
                return;
            }
            _shownLayoutKey = key;
            _rowContainer.Clear();
            _rows.Clear();
            foreach (SelectionGroups.Group group in _groups.All)
            {
                // A copy: the group's list is reused by the next build.
                ShipAgent[] ships = new ShipAgent[group.Ships.Count];
                for (int i = 0; i < ships.Length; i++)
                {
                    ships[i] = group.Ships[i];
                }
                RosterRow row = new RosterRow(true, evt => _shipInput.Selection.Select(ships, false), () => { });
                row.SetCaret(false, false);
                _rows.Add(row);
                _rowContainer.Add(row.Root);
            }
        }

        void UpdateRow(RosterRow row, SelectionGroups.Group group)
        {
            ShipAgent first = group.First;
            int count = group.Ships.Count;
            string name = GameTextResolver.Resolve(count == 1 ? first.DisplayName : first.ClassDisplayName);
            string size = count == 1 ? string.Empty : GameTextResolver.Resolve(HudTexts.RosterSquadSize.Format(("count", count)));
            row.SetName(name, size);

            RosterAlert alert = _status.AlertOf(group.Ships);
            string place = ShipPlaceText.Of(first);
            // A docked ship's task ("in the hangar") would only repeat its place.
            string note = HudFleetRoster.NoteOf(alert, first.IsDocked ? null : _status.TaskOf(first));
            if (note.Length == 0)
            {
                row.SetNote(place, alert);
            }
            else
            {
                row.SetNote(place.Length > 0 ? note + " · " + place : note, alert);
            }

            float lowestHull = 1f;
            foreach (ShipAgent ship in group.Ships)
            {
                lowestHull = Mathf.Min(lowestHull, _status.HullFractionOf(ship));
            }
            row.SetHull(lowestHull);
            row.SetSelected(false);
        }

        /// <summary>One selected ship can unfold every detail line; a group has its rows instead.</summary>
        void ShowDetails(bool singleShip)
        {
            Show(_detailsToggle, singleShip);
            bool open = singleShip && _detailsOpen;
            Show(_details, open);
            if (!singleShip)
            {
                return;
            }
            SetText(_detailsToggle, GameTextResolver.Resolve(HudTexts.SelectionDetails.Format()) + (_detailsOpen ? " ▴" : " ▾"));
            if (!open)
            {
                return;
            }
            _target.Describe(_detailLines);
            while (_details.childCount > _detailLines.Count)
            {
                _details.RemoveAt(_details.childCount - 1);
            }
            for (int i = 0; i < _detailLines.Count; i++)
            {
                if (i >= _details.childCount)
                {
                    Label line = new Label();
                    line.AddToClassList("selection-panel__line");
                    _details.Add(line);
                }
                SetText((Label)_details[i], GameTextResolver.Resolve(_detailLines[i]));
            }
        }

        void ToggleDetails()
        {
            _detailsOpen = !_detailsOpen;
            _nextRefreshTime = 0f;
        }

        void RaiseNotice(GameText feedback)
        {
            _nextRefreshTime = 0f;
            Notice?.Invoke(feedback);
        }

        static void Show(VisualElement element, bool visible)
        {
            DisplayStyle display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (element.style.display != display)
            {
                element.style.display = display;
            }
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
