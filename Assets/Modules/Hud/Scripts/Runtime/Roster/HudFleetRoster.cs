using System;
using System.Collections.Generic;
using System.Text;
using LastFleet.Localization;
using LastFleet.ShipControl;
using LastFleet.Ships;
using LastFleet.Shared.Text;
using UnityEngine;
using UnityEngine.UIElements;

namespace LastFleet.Hud
{
    /// <summary>
    /// Fleet roster of the player HUD (README: fleet roster): capital ships are folders, their home-dock
    /// squads the contents. Rows show only deviations; a squad is one row while it acts as one and splits
    /// into single ships otherwise. Folders are closed unless the player opens them or a ship inside has a
    /// critical alert, then only the affected ships show. The order follows the fleet and never sorts
    /// itself. Click selects, Shift adds, double click shows the ship. Dragging a squad onto another
    /// capital ship makes it the squad's home dock (<see cref="RosterDrag"/>).
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class HudFleetRoster : MonoBehaviour
    {
        const float RefreshIntervalSeconds = 0.25f;
        const float UnderAttackSeconds = 5f;
        const string ShipRowClass = "roster-row--ship";
        const string SquadHeaderClass = "roster-row--squad-header";

        [SerializeField] UIDocument _document;
        [SerializeField] ShipRegistry _fleet;
        [SerializeField] ShipCommandInput _shipInput;

        readonly RosterGroups _groups = new RosterGroups();
        readonly HashSet<ShipAgent> _openedByPlayer = new HashSet<ShipAgent>();
        readonly Dictionary<ShipAgent, RosterRow> _shipRows = new Dictionary<ShipAgent, RosterRow>();
        readonly Dictionary<ShipAgent, ShipAgent[]> _singleSelections = new Dictionary<ShipAgent, ShipAgent[]>();
        readonly List<ShipAgent> _visibleShips = new List<ShipAgent>();
        readonly StringBuilder _layoutKey = new StringBuilder();
        RosterShipStatus _status;
        RosterDrag _drag;
        string _shownLayoutKey;
        VisualElement _panel;
        VisualElement _list;
        Label _outside;
        float _nextRefreshTime;

        /// <summary>The player double-clicked a row: whoever owns the camera shows the ship.</summary>
        public event Action<ShipAgent> FocusRequested;

        /// <summary>A home dock change by drag succeeded or was refused, for the notice feed.</summary>
        public event Action<GameText> Notice;

        void Awake()
        {
            if (_document == null || _fleet == null || _shipInput == null)
            {
                Debug.LogError("HudFleetRoster needs its UI document, the fleet's ship registry and the ship command input for selection and click blocking.", this);
                enabled = false;
                return;
            }
            _status = new RosterShipStatus(_fleet, UnderAttackSeconds);
        }

        void OnEnable()
        {
            _status.Attach();
            _fleet.ShipRemoved += ForgetShip;
        }

        void OnDisable()
        {
            _status.Detach();
            _fleet.ShipRemoved -= ForgetShip;
            if (_drag != null)
            {
                _drag.Cancel();
                _drag.Notice -= OnDragNotice;
                _drag = null;
            }
            _panel = null;
            _shownLayoutKey = null;
            _shipInput.ClearBlockedScreenArea(this);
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
            if (_panel != null && PanelScreenArea.TryGet(_panel, out Rect screenArea))
            {
                _shipInput.SetBlockedScreenArea(this, screenArea);
            }
        }

        bool TryBind()
        {
            VisualElement panel = _document.rootVisualElement?.Q("roster");
            if (panel == null)
            {
                return false;
            }
            _panel = panel;
            _list = panel.Q("roster-list");
            _outside = panel.Q<Label>("roster-outside");
            panel.Q<Label>("roster-title").text = GameTextResolver.Resolve(HudTexts.RosterTitle.Format());
            _drag = new RosterDrag(_fleet, _document.rootVisualElement, panel);
            _drag.Notice += OnDragNotice;
            _nextRefreshTime = 0f;
            return true;
        }

        void ForgetShip(ShipAgent ship)
        {
            _openedByPlayer.Remove(ship);
            _singleSelections.Remove(ship);
        }

        void Refresh()
        {
            _groups.Build(_fleet);
            int outside = CountSmallShipsOutside();
            _outside.text = outside > 0 ? GameTextResolver.Resolve(HudTexts.RosterOutside.Format(("count", outside))) : string.Empty;

            string layoutKey = LayoutKeyOf();
            // Rows stay put while a squad is dragged; the drop rebuilds them.
            if (layoutKey != _shownLayoutKey && !_drag.IsDragging)
            {
                _shownLayoutKey = layoutKey;
                Rebuild();
            }
            UpdateRows();
        }

        int CountSmallShipsOutside()
        {
            int outside = 0;
            foreach (ShipAgent ship in _fleet.Ships)
            {
                if (!ship.IsCapital && !ship.IsDocked)
                {
                    outside++;
                }
            }
            return outside;
        }

        bool IsOpened(RosterGroups.Group group)
        {
            return group.Carrier == null || _openedByPlayer.Contains(group.Carrier);
        }

        bool IsSplit(RosterGroups.Member member)
        {
            return member.Ships.Count > 1 && _status.IsSplit(member.Ships);
        }

        /// <summary>Which rows are visible in which order; the list is rebuilt only when this changes.</summary>
        string LayoutKeyOf()
        {
            _layoutKey.Clear();
            foreach (RosterGroups.Group group in _groups.All)
            {
                _layoutKey.Append(group.Key).Append('[');
                bool opened = IsOpened(group);
                foreach (RosterGroups.Member member in group.Members)
                {
                    if (!IsVisible(member, opened))
                    {
                        continue;
                    }
                    _layoutKey.Append(member.Key);
                    if (IsSplit(member))
                    {
                        _layoutKey.Append('(');
                        CollectVisibleShips(member, opened);
                        foreach (ShipAgent ship in _visibleShips)
                        {
                            _layoutKey.Append(ship.GetHashCode()).Append(' ');
                        }
                        _layoutKey.Append(')');
                    }
                    _layoutKey.Append(',');
                }
                _layoutKey.Append(']');
            }
            return _layoutKey.ToString();
        }

        bool IsVisible(RosterGroups.Member member, bool folderOpened)
        {
            return folderOpened || _status.AlertOf(member.Ships).IsCritical;
        }

        /// <summary>The ships of a split squad that get rows: all in an opened folder, else only the critical ones.</summary>
        void CollectVisibleShips(RosterGroups.Member member, bool folderOpened)
        {
            _visibleShips.Clear();
            foreach (ShipAgent ship in member.Ships)
            {
                if (ship != null && (folderOpened || _status.AlertOf(ship).IsCritical))
                {
                    _visibleShips.Add(ship);
                }
            }
        }

        void Rebuild()
        {
            _list.Clear();
            _shipRows.Clear();
            foreach (RosterGroups.Group group in _groups.All)
            {
                VisualElement folder = new VisualElement();
                folder.AddToClassList("roster-folder");
                // The drop target of a drag: null for the folder without a home dock.
                folder.userData = group.Carrier;
                RosterGroups.Group capturedGroup = group;
                group.Row = new RosterRow(true, evt => OnRowClicked(capturedGroup.Ships, evt), () => ToggleFolder(capturedGroup.Carrier));
                folder.Add(group.Row.Root);
                group.Folder = folder;

                VisualElement kids = new VisualElement();
                kids.AddToClassList("roster-kids");
                bool opened = IsOpened(group);
                foreach (RosterGroups.Member member in group.Members)
                {
                    // Hidden members have no row until the folder opens.
                    member.Row = null;
                    if (!IsVisible(member, opened))
                    {
                        continue;
                    }
                    RosterGroups.Member capturedMember = member;
                    member.Row = new RosterRow(false, evt => OnRowClicked(capturedMember.Ships, evt), null);
                    _drag.MakeDraggable(member.Row.Root, member.Ships, member.Name);
                    kids.Add(member.Row.Root);
                    if (IsSplit(member))
                    {
                        member.Row.Root.AddToClassList(SquadHeaderClass);
                        AddShipRows(kids, member, opened);
                    }
                }
                folder.Add(kids);
                _list.Add(folder);
            }
        }

        void AddShipRows(VisualElement kids, RosterGroups.Member member, bool folderOpened)
        {
            CollectVisibleShips(member, folderOpened);
            foreach (ShipAgent ship in _visibleShips)
            {
                ShipAgent[] selection = SingleSelectionOf(ship);
                RosterRow row = new RosterRow(false, evt => OnRowClicked(selection, evt), null);
                row.Root.AddToClassList(ShipRowClass);
                _drag.MakeDraggable(row.Root, member.Ships, member.Name);
                kids.Add(row.Root);
                _shipRows[ship] = row;
            }
        }

        ShipAgent[] SingleSelectionOf(ShipAgent ship)
        {
            if (!_singleSelections.TryGetValue(ship, out ShipAgent[] selection))
            {
                selection = new[] { ship };
                _singleSelections.Add(ship, selection);
            }
            return selection;
        }

        void UpdateRows()
        {
            ShipSelection selection = _shipInput.Selection;
            foreach (RosterGroups.Group group in _groups.All)
            {
                if (group.Row == null)
                {
                    continue;
                }
                RosterAlert ownAlert = _status.AlertOf(group.Ships);
                RosterAlert folderAlert = ownAlert;
                bool hasVisibleMember = false;
                foreach (RosterGroups.Member member in group.Members)
                {
                    RosterAlert memberAlert = _status.AlertOf(member.Ships);
                    folderAlert = RosterAlert.MoreUrgent(folderAlert, memberAlert);
                    if (member.Row != null)
                    {
                        hasVisibleMember = true;
                        UpdateMemberRows(member, memberAlert, selection);
                    }
                }

                group.Row.SetCaret(group.Members.Count > 0, IsOpened(group) || hasVisibleMember);
                group.Row.SetName(GameTextResolver.Resolve(group.Name), string.Empty);
                group.Row.SetNote(ownAlert.Kind == RosterAlertKind.None ? string.Empty : NoteOf(ownAlert, null), ownAlert);
                group.Row.SetHull(group.Carrier != null ? _status.HullFractionOf(group.Carrier) : 1f);
                group.Row.SetSelected(group.Carrier != null && selection.Contains(group.Carrier));
                group.Folder.EnableInClassList("roster-folder--critical", folderAlert.IsCritical);
            }
        }

        void UpdateMemberRows(RosterGroups.Member member, RosterAlert memberAlert, ShipSelection selection)
        {
            string size = member.Ships.Count > 1 ? GameTextResolver.Resolve(HudTexts.RosterSquadSize.Format(("count", member.Ships.Count))) : string.Empty;
            member.Row.SetName(GameTextResolver.Resolve(member.Name), size);
            member.Row.SetSelected(IsSelected(selection, member.Ships));
            if (!member.Row.Root.ClassListContains(SquadHeaderClass))
            {
                ShipAgent first = member.Ships.Count > 0 ? member.Ships[0] : null;
                member.Row.SetNote(NoteOf(memberAlert, first != null ? _status.TaskOf(first) : null), memberAlert);
                return;
            }

            // A split squad: the header only names it, each ship row says what that ship does and where.
            member.Row.SetNote(string.Empty, default);
            bool spread = _status.AreSpread(member.Ships);
            foreach (ShipAgent ship in member.Ships)
            {
                if (ship == null || !_shipRows.TryGetValue(ship, out RosterRow row))
                {
                    continue;
                }
                RosterAlert alert = _status.AlertOf(ship);
                string note = NoteOf(alert, _status.TaskOf(ship));
                string place = spread ? _status.PlaceNameOf(ship) : null;
                row.SetName(GameTextResolver.Resolve(ship.DisplayName), string.Empty);
                row.SetNote(place != null ? note + " · " + place : note, alert);
                row.SetSelected(selection.Contains(ship));
            }
        }

        /// <summary>The alert as text, or the task while there is none.</summary>
        internal static string NoteOf(RosterAlert alert, GameText task)
        {
            int percent = Mathf.RoundToInt(alert.Fraction * 100f);
            return alert.Kind switch
            {
                RosterAlertKind.UnderAttack => GameTextResolver.Resolve(HudTexts.RosterUnderAttack.Format()),
                RosterAlertKind.LowHull => GameTextResolver.Resolve(HudTexts.RosterLowHull.Format(("percent", percent))),
                RosterAlertKind.LowTank => GameTextResolver.Resolve(HudTexts.RosterLowTank.Format(("percent", percent))),
                _ => task != null ? GameTextResolver.Resolve(task) : string.Empty
            };
        }

        static bool IsSelected(ShipSelection selection, IReadOnlyList<ShipAgent> ships)
        {
            foreach (ShipAgent ship in ships)
            {
                if (selection.Contains(ship))
                {
                    return true;
                }
            }
            return false;
        }

        void ToggleFolder(ShipAgent carrier)
        {
            if (carrier == null)
            {
                return;
            }
            if (!_openedByPlayer.Remove(carrier))
            {
                _openedByPlayer.Add(carrier);
            }
            _nextRefreshTime = 0f;
        }

        void OnDragNotice(GameText message)
        {
            _nextRefreshTime = 0f;
            Notice?.Invoke(message);
        }

        void OnRowClicked(IReadOnlyList<ShipAgent> ships, ClickEvent evt)
        {
            if (_drag.ConsumeClick() || ships.Count == 0)
            {
                return;
            }
            _shipInput.Selection.Select(ships, evt.shiftKey);
            if (evt.clickCount >= 2)
            {
                FocusRequested?.Invoke(ships[0]);
            }
            _nextRefreshTime = 0f;
        }
    }
}
