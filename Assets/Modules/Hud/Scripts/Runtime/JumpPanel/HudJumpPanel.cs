using System.Text;
using LastFleet.FleetJump;
using LastFleet.Localization;
using LastFleet.Quests;
using LastFleet.Shared.Text;
using LastFleet.ShipControl;
using LastFleet.Ships;
using UnityEngine;
using UnityEngine.UIElements;

namespace LastFleet.Hud
{
    /// <summary>
    /// The one place for the fleet jump (README: jump panel), replacing the IMGUI jump dialog. On the galaxy map
    /// it shows the plan for the selected system (cost per capital ship, who cannot pay, which small ships stay
    /// behind, or why no jump can start) and starts the charge. While the drive charges it shows in every view:
    /// progress, jamming, who would stay behind if it fired now, recall and cancel.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class HudJumpPanel : MonoBehaviour
    {
        const float RefreshIntervalSeconds = 0.25f;
        const string HiddenClass = "jump-panel--hidden";
        const string LineClass = "jump-panel__line";
        const string CriticalLineClass = "jump-panel__line--critical";

        [SerializeField] UIDocument _document;
        [SerializeField] FleetJumpService _fleetJump;
        [SerializeField] ShipRegistry _fleet;
        [SerializeField] HangarCommandInput _hangarInput;
        [SerializeField] ShipCommandInput _shipInput;
        [Tooltip("Optional. Names the quest step that waits in the target system.")]
        [SerializeField] QuestDirector _quests;

        readonly LeftBehindGroups _leftBehind = new LeftBehindGroups();
        readonly StringBuilder _listKey = new StringBuilder();
        VisualElement _panel;
        Label _caption;
        Label _target;
        Label _quest;
        Label _meta;
        VisualElement _progress;
        VisualElement _progressFill;
        Label _jammed;
        Label _blocked;
        VisualElement _capitals;
        Label _leftHeader;
        VisualElement _leftList;
        Button _confirm;
        Button _recall;
        Button _cancel;
        Label _allCanPay;
        FleetJumpPlan _plan;
        string _shownListKey;
        int _planTarget = -1;
        float _nextRefreshTime;

        void Awake()
        {
            if (_document == null || _fleetJump == null || _fleet == null || _hangarInput == null || _shipInput == null)
            {
                Debug.LogError("HudJumpPanel needs its UI document, the fleet jump service, the fleet's ship registry, the hangar input for the recall " +
                               "and the ship command input for click blocking.", this);
                enabled = false;
            }
        }

        void OnDisable()
        {
            if (_panel != null)
            {
                _confirm.clicked -= OnConfirm;
                _recall.clicked -= OnRecall;
                _cancel.clicked -= OnCancel;
            }
            _panel = null;
            if (_shipInput != null)
            {
                _shipInput.ClearBlockedScreenArea(this);
            }
        }

        /// <summary>The galaxy map selected a system: the panel shows the plan for a jump there.</summary>
        public void ShowPlan(int systemIndex)
        {
            _planTarget = systemIndex;
            _nextRefreshTime = 0f;
        }

        /// <summary>The galaxy map closed; a running charge still shows.</summary>
        public void HidePlan()
        {
            _planTarget = -1;
            _nextRefreshTime = 0f;
        }

        /// <summary>Where the panel is on screen (Input System coordinates, origin bottom left); false while it is hidden.</summary>
        public bool TryGetScreenArea(out Rect screenArea)
        {
            screenArea = default;
            return _panel != null && !_panel.ClassListContains(HiddenClass) && PanelScreenArea.TryGet(_panel, out screenArea);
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
            if (TryGetScreenArea(out Rect screenArea))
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
            VisualElement panel = _document.rootVisualElement?.Q("jump-panel");
            if (panel == null)
            {
                return false;
            }
            _document.rootVisualElement.pickingMode = PickingMode.Ignore;
            _panel = panel;
            _caption = panel.Q<Label>("jump-caption");
            _target = panel.Q<Label>("jump-target");
            _quest = panel.Q<Label>("jump-quest");
            _meta = panel.Q<Label>("jump-meta");
            _progress = panel.Q("jump-progress");
            _progressFill = panel.Q("jump-progress-fill");
            _jammed = panel.Q<Label>("jump-jammed");
            _blocked = panel.Q<Label>("jump-blocked");
            _capitals = panel.Q("jump-capitals");
            _leftHeader = panel.Q<Label>("jump-left-header");
            _leftList = panel.Q("jump-left-list");
            _confirm = panel.Q<Button>("jump-confirm");
            _recall = panel.Q<Button>("jump-recall");
            _cancel = panel.Q<Button>("jump-cancel");
            _allCanPay = panel.Q<Label>("jump-all-pay");
            _confirm.clicked += OnConfirm;
            _recall.clicked += OnRecall;
            _cancel.clicked += OnCancel;
            _shownListKey = null;
            _nextRefreshTime = 0f;
            return true;
        }

        void Refresh()
        {
            FleetJumpDrive drive = _fleetJump.Drive;
            bool charging = drive != null && drive.State == FleetJumpState.Charging;
            int target = charging ? drive.TargetSystemIndex : _planTarget;
            if (drive == null || target < 0 || target == _fleetJump.CurrentSystemIndex)
            {
                _plan = null;
                _panel.AddToClassList(HiddenClass);
                return;
            }
            _panel.RemoveFromClassList(HiddenClass);
            _plan = _fleetJump.Plan(target);

            ShowHead(drive, charging);
            GameText blocked = charging ? null : _fleetJump.BlockedReason(target);
            SetLabel(_blocked, blocked);
            SetLabel(_jammed, charging && _fleetJump.InterferenceSource != null
                ? FleetJumpTexts.JammedStatus.Format(("source", _fleetJump.InterferenceSource))
                : null);

            _leftBehind.Build(_plan.SmallShipsLeftBehind, _fleet.Squads);
            ShowLists(charging);

            Show(_confirm, !charging);
            _confirm.SetEnabled(blocked == null && _plan.CanJump);
            SetText(_confirm, GameTextResolver.Resolve(FleetJumpTexts.ConfirmButton.Format()));
            Show(_recall, charging && _leftBehind.All.Count > 0);
            SetText(_recall, GameTextResolver.Resolve(HudTexts.JumpPanelRecallAll.Format()));
            Show(_cancel, charging);
            SetText(_cancel, GameTextResolver.Resolve(FleetJumpTexts.CancelButton.Format()));
            SetLabel(_allCanPay, _plan.CanJump && _plan.OutOfFuel.Count == 0 ? HudTexts.JumpPanelAllCanPay.Format() : null);
        }

        void ShowHead(FleetJumpDrive drive, bool charging)
        {
            SetText(_caption, GameTextResolver.Resolve((charging ? HudTexts.JumpPanelChargingCaption : HudTexts.JumpPanelPlanCaption).Format()));
            SetText(_target, _plan.TargetName);
            GameText questMarker = null;
            if (_quests != null && _quests.TryGetMarker(_plan.TargetSystemIndex, out GameText marker))
            {
                questMarker = marker;
            }
            SetLabel(_quest, questMarker);

            Show(_progress, charging);
            if (charging)
            {
                float total = Mathf.Max(drive.ChargeSeconds, 0.01f);
                float elapsed = Mathf.Clamp(total - drive.ChargeRemainingSeconds, 0f, total);
                _progressFill.style.width = Length.Percent(elapsed / total * 100f);
                SetText(_meta, GameTextResolver.Resolve(HudTexts.JumpPanelProgress.Format(("elapsed", Mathf.FloorToInt(elapsed)), ("total", Mathf.RoundToInt(total)))));
                return;
            }
            SetText(_meta, GameTextResolver.Resolve(HudTexts.JumpPanelDistance.Format(("distance", Mathf.RoundToInt(_plan.DistanceLightYears)))));
        }

        /// <summary>
        /// Capital ships (the cost of each only in the plan; while charging only those that cannot pay) and the
        /// small ships left behind. Rebuilt only when the rows change; texts such as fuel refresh in place.
        /// </summary>
        void ShowLists(bool charging)
        {
            _listKey.Clear();
            _listKey.Append(charging ? 'c' : 'p');
            AppendCapitalLines(charging, null);
            foreach (LeftBehindGroups.Group group in _leftBehind.All)
            {
                _listKey.Append('|').Append(GameTextResolver.Resolve(group.Name)).Append(group.Count).Append(PlaceOf(group.First));
            }
            string key = _listKey.ToString();
            if (key == _shownListKey)
            {
                return;
            }
            _shownListKey = key;

            _capitals.Clear();
            AppendCapitalLines(charging, _capitals);
            _leftList.Clear();
            foreach (LeftBehindGroups.Group group in _leftBehind.All)
            {
                _leftList.Add(CreateLeftBehindRow(group));
            }
            SetLabel(_leftHeader, _leftBehind.All.Count > 0 ? HudTexts.JumpPanelLeftBehindHeader.Format() : FleetJumpTexts.DialogNobodyLeftBehind.Format());
        }

        /// <summary>Adds the capital ship lines to the container, or only to the list key while it is null.</summary>
        void AppendCapitalLines(bool charging, VisualElement container)
        {
            if (!charging)
            {
                foreach (FleetJumpPassage passage in _plan.Jumping)
                {
                    AddLine(container, FleetJumpTexts.DialogJumpingLine.Format(("ship", passage.Ship.DisplayName), ("cost", Mathf.CeilToInt(passage.FuelCost)),
                        ("left", Mathf.FloorToInt(passage.FuelAfterJump)), ("jumps", passage.FullRangeJumpsLeftAfter)), false);
                }
            }
            foreach (FleetJumpPassage passage in _plan.OutOfFuel)
            {
                AddLine(container, FleetJumpTexts.DialogOutOfFuelLine.Format(("ship", passage.Ship.DisplayName), ("cost", Mathf.CeilToInt(passage.FuelCost)),
                    ("left", Mathf.FloorToInt(passage.Ship.Fuel.Tank.Amount))), true);
            }
            if (!_plan.CanJump)
            {
                AddLine(container, FleetJumpTexts.DialogNobodyCanJump.Format(), true);
            }
        }

        void AddLine(VisualElement container, GameText text, bool critical)
        {
            string resolved = GameTextResolver.Resolve(text);
            if (container == null)
            {
                _listKey.Append('#').Append(resolved);
                return;
            }
            Label line = new Label(resolved);
            line.AddToClassList(LineClass);
            line.EnableInClassList(CriticalLineClass, critical);
            container.Add(line);
        }

        VisualElement CreateLeftBehindRow(LeftBehindGroups.Group group)
        {
            VisualElement row = new VisualElement();
            row.AddToClassList("jump-left-row");
            row.Add(CreateRowLabel(GameTextResolver.Resolve(group.Name), "jump-left-row__name"));
            row.Add(CreateRowLabel(GameTextResolver.Resolve(HudTexts.JumpPanelShipCount.Format(("count", group.Count))), "jump-left-row__note"));
            VisualElement spacer = new VisualElement();
            spacer.AddToClassList("hud-spacer");
            row.Add(spacer);
            row.Add(CreateRowLabel(PlaceOf(group.First), "jump-left-row__place"));
            return row;
        }

        static Label CreateRowLabel(string text, string className)
        {
            Label label = new Label(text);
            label.AddToClassList(className);
            return label;
        }

        /// <summary>Where the ship is: the hangar of a capital ship that cannot pay, or its zone.</summary>
        static string PlaceOf(ShipAgent ship)
        {
            if (ship.IsDocked)
            {
                return GameTextResolver.Resolve(HudTexts.JumpPanelInHangarOf.Format(("carrier", ship.DockedIn.Carrier.DisplayName)));
            }
            return ship.Zone != null ? ship.Zone.Record.PointOfInterest.Name : string.Empty;
        }

        void OnConfirm()
        {
            if (_plan == null)
            {
                return;
            }
            // The service reports a refusal itself, e.g. a cooldown that is not over.
            _fleetJump.TryStartCharge(_plan.TargetSystemIndex);
            _nextRefreshTime = 0f;
        }

        void OnRecall()
        {
            if (_plan == null)
            {
                return;
            }
            _hangarInput.ReturnToHangar(_plan.SmallShipsLeftBehind);
            _nextRefreshTime = 0f;
        }

        void OnCancel()
        {
            _fleetJump.CancelCharge();
            _nextRefreshTime = 0f;
        }

        static void SetLabel(Label label, GameText text)
        {
            Show(label, text != null);
            SetText(label, text != null ? GameTextResolver.Resolve(text) : string.Empty);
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
