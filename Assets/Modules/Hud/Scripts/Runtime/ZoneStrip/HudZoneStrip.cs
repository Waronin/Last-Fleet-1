using System;
using System.Collections.Generic;
using System.Text;
using LastFleet.Localization;
using LastFleet.Quests;
using LastFleet.ShipControl;
using LastFleet.Ships;
using LastFleet.Zones;
using UnityEngine;
using UnityEngine.UIElements;

namespace LastFleet.Hud
{
    /// <summary>
    /// The zone strip below the top bar (README: zone strip, wireframe ②): one tab per revealed zone of the
    /// current system, in the system's order, with the own ships there ("1·7": capital · small), enemies in red,
    /// a quest mark and "new" for a zone not viewed yet. The viewed zone is highlighted; a click on a tab asks to
    /// view that zone. It replaces the zone list of the developer overlay. Shown on the system map and in a zone.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class HudZoneStrip : MonoBehaviour
    {
        const float RefreshIntervalSeconds = 0.25f;
        const string HiddenClass = "zone-strip--hidden";

        [SerializeField] UIDocument _document;
        [SerializeField] ShipRegistry _fleet;
        [SerializeField] ShipRegistry _enemies;
        [SerializeField] ShipCommandInput _shipInput;
        [Tooltip("Optional. Marks the zones a quest step points to.")]
        [SerializeField] QuestDirector _quests;

        readonly ZoneShipTally _tally = new ZoneShipTally();
        readonly ZoneNewness _newness = new ZoneNewness();
        readonly List<int> _revealed = new List<int>();
        readonly List<int> _questZones = new List<int>();
        readonly List<ZoneTab> _tabs = new List<ZoneTab>();
        readonly StringBuilder _layoutKey = new StringBuilder();
        VisualElement _strip;
        SystemZones _system;
        int _currentZoneIndex = -1;
        string _shownLayoutKey;
        float _nextRefreshTime;

        /// <summary>The player chose a zone's tab; the index is the zone's point of interest in the current system.</summary>
        public event Action<int> ZoneChosen;

        void Awake()
        {
            if (_document == null || _fleet == null || _enemies == null || _shipInput == null)
            {
                Debug.LogError("HudZoneStrip needs its UI document, both ship registries and the ship command input to block clicks behind it.", this);
                enabled = false;
            }
        }

        void OnDisable()
        {
            _strip = null;
            _tabs.Clear();
            if (_shipInput != null)
            {
                _shipInput.ClearBlockedScreenArea(this);
            }
        }

        /// <summary>Shows the strip for a system; <paramref name="currentZoneIndex"/> is the viewed zone, or -1 on the system map.</summary>
        public void Show(SystemZones system, int currentZoneIndex)
        {
            _system = system ?? throw new ArgumentNullException(nameof(system));
            _currentZoneIndex = currentZoneIndex;
            _nextRefreshTime = 0f;
        }

        public void Hide()
        {
            _system = null;
            _currentZoneIndex = -1;
            _nextRefreshTime = 0f;
        }

        void Update()
        {
            if (_strip == null && !TryBind())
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
            if (_strip != null && !_strip.ClassListContains(HiddenClass) && _tabs.Count > 0 && PanelScreenArea.TryGet(_strip, out Rect screenArea))
            {
                _shipInput.SetBlockedScreenArea(this, screenArea);
            }
            else if (_shipInput != null)
            {
                _shipInput.ClearBlockedScreenArea(this);
            }
        }

        bool TryBind()
        {
            VisualElement strip = _document.rootVisualElement?.Q("zone-strip");
            if (strip == null)
            {
                return false;
            }
            _document.rootVisualElement.pickingMode = PickingMode.Ignore;
            strip.pickingMode = PickingMode.Ignore;
            _strip = strip;
            _strip.Clear();
            _tabs.Clear();
            _shownLayoutKey = null;
            return true;
        }

        void Refresh()
        {
            if (_system == null)
            {
                _strip.AddToClassList(HiddenClass);
                return;
            }
            CollectRevealed();
            RebuildTabsIfNeeded();
            _strip.EnableInClassList(HiddenClass, _tabs.Count == 0);
            if (_tabs.Count == 0)
            {
                return;
            }
            CountShips();
            if (_quests != null)
            {
                _quests.CollectMarkedZones(_system.SystemIndex, _questZones);
            }
            else
            {
                _questZones.Clear();
            }
            string newText = GameTextResolver.Resolve(HudTexts.ZoneStripNew);
            foreach (ZoneTab tab in _tabs)
            {
                int zone = tab.ZoneIndex;
                int enemies = _tally.EnemiesIn(zone);
                tab.Show(_tally.OwnTextOf(zone), enemies > 0 ? enemies.ToString() : string.Empty, _questZones.Contains(zone),
                    _newness.IsNew(zone) ? newText : string.Empty, zone == _currentZoneIndex);
            }
        }

        void CollectRevealed()
        {
            _revealed.Clear();
            _newness.BeginSystem(_system.SystemIndex);
            foreach (ZoneRecord zone in _system.Zones)
            {
                if (zone.IsRevealed && zone.IsKnown)
                {
                    _revealed.Add(zone.PointOfInterestIndex);
                    _newness.SeeRevealed(zone.PointOfInterestIndex);
                }
            }
            _newness.EndLook();
            if (_currentZoneIndex >= 0)
            {
                _newness.MarkViewed(_currentZoneIndex);
            }
        }

        void RebuildTabsIfNeeded()
        {
            _layoutKey.Clear();
            _layoutKey.Append(_system.SystemIndex).Append(':');
            foreach (int zone in _revealed)
            {
                _layoutKey.Append(zone).Append(',');
            }
            string key = _layoutKey.ToString();
            if (key == _shownLayoutKey)
            {
                return;
            }
            _shownLayoutKey = key;
            _strip.Clear();
            _tabs.Clear();
            string systemName = _system.Layout.Name;
            foreach (int zone in _revealed)
            {
                int chosen = zone;
                ZoneTab tab = new ZoneTab(zone, ZoneTabName.Of(_system.Zones[zone].PointOfInterest, systemName), () => ZoneChosen?.Invoke(chosen));
                _tabs.Add(tab);
                _strip.Add(tab.Root);
            }
        }

        void CountShips()
        {
            _tally.Clear();
            foreach (ShipAgent ship in _fleet.Ships)
            {
                if (TryGetZoneIndex(ship, out int zone))
                {
                    _tally.AddOwn(zone, ship.IsCapital);
                }
            }
            foreach (ShipAgent ship in _enemies.Ships)
            {
                if (TryGetZoneIndex(ship, out int zone))
                {
                    _tally.AddEnemy(zone);
                }
            }
        }

        /// <summary>The ship's zone in the current system; ships left behind in another system have none here.</summary>
        bool TryGetZoneIndex(ShipAgent ship, out int zoneIndex)
        {
            zoneIndex = -1;
            if (ship == null)
            {
                return false;
            }
            ZoneView view = ship.Zone;
            if (view == null || view.Record == null)
            {
                return false;
            }
            int index = view.Record.PointOfInterestIndex;
            if (index < 0 || index >= _system.Zones.Count || _system.Zones[index] != view.Record)
            {
                return false;
            }
            zoneIndex = index;
            return true;
        }

        /// <summary>One tab: the zone's name, own ships, enemies, the quest mark and "new".</summary>
        sealed class ZoneTab
        {
            readonly Label _own;
            readonly Label _enemies;
            readonly Label _quest;
            readonly Label _new;

            public ZoneTab(int zoneIndex, string name, Action onClicked)
            {
                ZoneIndex = zoneIndex;
                Root = new Button(onClicked);
                Root.AddToClassList("zone-tab");
                Label nameLabel = new Label(name) { pickingMode = PickingMode.Ignore };
                nameLabel.AddToClassList("zone-tab__name");
                Root.Add(nameLabel);
                _own = AddLabel("zone-tab__own");
                _enemies = AddLabel("zone-tab__enemies");
                _quest = AddLabel("zone-tab__quest");
                _quest.text = "◆";
                _new = AddLabel("zone-tab__new");
            }

            public int ZoneIndex { get; }
            public Button Root { get; }

            public void Show(string own, string enemies, bool hasQuest, string newText, bool isCurrent)
            {
                SetText(_own, own);
                SetText(_enemies, enemies);
                SetText(_new, newText);
                SetDisplay(_quest, hasQuest);
                Root.EnableInClassList("zone-tab--current", isCurrent);
                Root.EnableInClassList("zone-tab--hot", enemies.Length > 0);
            }

            Label AddLabel(string className)
            {
                Label label = new Label { pickingMode = PickingMode.Ignore };
                label.AddToClassList(className);
                Root.Add(label);
                return label;
            }

            static void SetText(Label label, string text)
            {
                if (label.text != text)
                {
                    label.text = text;
                }
                SetDisplay(label, text.Length > 0);
            }

            static void SetDisplay(VisualElement element, bool visible)
            {
                DisplayStyle display = visible ? DisplayStyle.Flex : DisplayStyle.None;
                if (element.style.display != display)
                {
                    element.style.display = display;
                }
            }
        }
    }
}
