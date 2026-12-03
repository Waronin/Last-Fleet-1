using System;
using System.Collections.Generic;
using LastFleet.FleetJump;
using LastFleet.FleetModules;
using LastFleet.Localization;
using LastFleet.Mining;
using LastFleet.People;
using LastFleet.Provisions;
using LastFleet.Pursuit;
using LastFleet.ShipControl;
using LastFleet.Ships;
using LastFleet.Shared.Text;
using UnityEngine;
using UnityEngine.UIElements;

namespace LastFleet.Hud
{
    /// <summary>
    /// Top bar of the player HUD in UI Toolkit (README: target information architecture): the Pronin
    /// countdown and the jump cooldown on one time axis, the supplies as their consequence (exact amounts on
    /// hover), the module button and the jump button. It turns red once the Pronin are in the system.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class HudTopBar : MonoBehaviour
    {
        const float RefreshIntervalSeconds = 0.2f;
        const string WarningClass = "top-bar--warning";
        const string CrisisClass = "top-bar--crisis";
        const string AttentionClass = "hud-button--attention";

        [SerializeField] UIDocument _document;
        [SerializeField] PursuitClock _pursuit;
        [SerializeField] FleetJumpService _fleetJump;
        [SerializeField] MiningCoordinator _mining;
        [SerializeField] FleetWaterSupply _water;
        [SerializeField] FleetPopulation _population;
        [SerializeField] ShipCommandInput _shipInput;
        [Tooltip("Optional. Without it the top bar shows no module button.")]
        [SerializeField] FleetModuleWindow _moduleWindow;

        VisualElement _bar;
        Label _pursuitLabel;
        Label _pursuitTime;
        Label _jumpStatus;
        VisualElement _timeline;
        VisualElement _timelineElapsed;
        VisualElement _timelineCooldown;
        VisualElement _timelineNow;
        SupplyField _people;
        SupplyField _waterField;
        SupplyField _fuel;
        SupplyField _metal;
        Button _moduleButton;
        Button _jumpButton;
        float _nextRefreshTime;
        float _lastSupplyRefreshTime = -1f;

        /// <summary>The player pressed the ready jump button: whoever owns the views opens the star map.</summary>
        public event Action JumpMapRequested;

        void Awake()
        {
            if (_document == null || _pursuit == null || _fleetJump == null || _mining == null || _water == null ||
                _population == null || _shipInput == null)
            {
                Debug.LogError("HudTopBar needs its UI document, the pursuit clock, the fleet jump service, the mining coordinator, " +
                    "the water supply, the fleet population and the ship command input to block clicks behind it.", this);
                enabled = false;
            }
        }

        void OnDisable()
        {
            Unbind();
            if (_shipInput != null)
            {
                _shipInput.ClearBlockedScreenArea(this);
            }
        }

        void Update()
        {
            // The document builds its tree in its own OnEnable, whose order relative to ours is not fixed.
            if (_bar == null && !TryBind())
            {
                return;
            }
            if (Time.unscaledTime >= _nextRefreshTime)
            {
                _nextRefreshTime = Time.unscaledTime + RefreshIntervalSeconds;
                Refresh();
            }
            _people.AnimateGains(Time.unscaledDeltaTime);
            _waterField.AnimateGains(Time.unscaledDeltaTime);
            _fuel.AnimateGains(Time.unscaledDeltaTime);
            _metal.AnimateGains(Time.unscaledDeltaTime);
        }

        void LateUpdate()
        {
            if (_bar != null && PanelScreenArea.TryGet(_bar, out Rect screenArea))
            {
                _shipInput.SetBlockedScreenArea(this, screenArea);
            }
        }

        bool TryBind()
        {
            VisualElement root = _document.rootVisualElement;
            VisualElement bar = root?.Q("top-bar");
            if (bar == null)
            {
                return false;
            }

            _bar = bar;
            _pursuitLabel = bar.Q<Label>("pursuit-label");
            _pursuitTime = bar.Q<Label>("pursuit-time");
            _jumpStatus = bar.Q<Label>("jump-status");
            _timeline = bar.Q("timeline");
            _timelineElapsed = bar.Q("timeline-elapsed");
            _timelineCooldown = bar.Q("timeline-cooldown");
            _timelineNow = bar.Q("timeline-now");
            _people = new SupplyField(bar.Q("supply-people"));
            _waterField = new SupplyField(bar.Q("supply-water"));
            _fuel = new SupplyField(bar.Q("supply-fuel"));
            _metal = new SupplyField(bar.Q("supply-metal"));
            _moduleButton = bar.Q<Button>("module-button");
            _jumpButton = bar.Q<Button>("jump-button");

            _moduleButton.style.display = _moduleWindow != null ? DisplayStyle.Flex : DisplayStyle.None;
            _moduleButton.clicked += OnModuleButton;
            _jumpButton.clicked += OnJumpButton;
            _people.SetCaption(GameTextResolver.Resolve(HudTexts.PeopleLabel.Format()));
            _waterField.SetCaption(GameTextResolver.Resolve(HudTexts.WaterLabel.Format()));
            _fuel.SetCaption(GameTextResolver.Resolve(HudTexts.FuelLabel.Format()));
            _metal.SetCaption(GameTextResolver.Resolve(HudTexts.MetalLabel.Format()));
            _mining.Supplies.Stored += OnSupplyStored;
            _nextRefreshTime = 0f;
            return true;
        }

        void OnSupplyStored(Supply supply, float amount)
        {
            SupplyField field = supply switch
            {
                Supply.Water => _waterField,
                Supply.Fuel => _fuel,
                Supply.Metal => _metal,
                _ => null
            };
            field?.AddGain(amount);
        }

        void Unbind()
        {
            if (_bar == null)
            {
                return;
            }
            _mining.Supplies.Stored -= OnSupplyStored;
            _moduleButton.clicked -= OnModuleButton;
            _jumpButton.clicked -= OnJumpButton;
            _bar = null;
        }

        void OnModuleButton()
        {
            _moduleWindow.Toggle();
        }

        void OnJumpButton()
        {
            FleetJumpDrive drive = _fleetJump.Drive;
            if (drive == null)
            {
                return;
            }
            if (drive.State == FleetJumpState.Ready)
            {
                JumpMapRequested?.Invoke();
            }
            else if (drive.State == FleetJumpState.Charging)
            {
                _fleetJump.CancelCharge();
            }
        }

        void Refresh()
        {
            PursuitCountdown countdown = _pursuit.Countdown;
            FleetJumpDrive drive = _fleetJump.Drive;
            _bar.style.display = countdown != null ? DisplayStyle.Flex : DisplayStyle.None;
            if (countdown == null)
            {
                _shipInput.ClearBlockedScreenArea(this);
                return;
            }

            RefreshPursuit(countdown, drive);
            RefreshSupplies();
            RefreshButtons(drive);
        }

        void RefreshPursuit(PursuitCountdown countdown, FleetJumpDrive drive)
        {
            bool arrived = countdown.Phase == PursuitPhase.Arrived;
            _bar.EnableInClassList(WarningClass, countdown.Phase == PursuitPhase.Warning);
            _bar.EnableInClassList(CrisisClass, arrived);
            if (arrived)
            {
                SetText(_pursuitLabel, GameTextResolver.Resolve(HudTexts.PursuitArrived.Format()));
                SetText(_pursuitTime, "+" + ClockFormat.MinutesSeconds(countdown.ElapsedSeconds - countdown.ArrivalSeconds));
            }
            else
            {
                SetText(_pursuitLabel, GameTextResolver.Resolve(HudTexts.PursuitLabel.Format()));
                SetText(_pursuitTime, ClockFormat.MinutesSeconds(countdown.SecondsUntilArrival));
            }
            SetText(_jumpStatus, drive != null ? JumpStatusOf(drive) : string.Empty);

            // After the arrival the axis has nothing left to count down to.
            _timeline.style.display = arrived ? DisplayStyle.None : DisplayStyle.Flex;
            float cooldown = drive != null && drive.State == FleetJumpState.CoolingDown ? drive.CooldownRemainingSeconds : 0f;
            PursuitTimeline timeline = PursuitTimeline.Of(countdown.ElapsedSeconds, countdown.ArrivalSeconds, cooldown);
            _timelineElapsed.style.width = Length.Percent(timeline.NowFraction * 100f);
            _timelineCooldown.style.left = Length.Percent(timeline.NowFraction * 100f);
            _timelineCooldown.style.width = Length.Percent((timeline.CooldownEndFraction - timeline.NowFraction) * 100f);
            _timelineNow.style.left = Length.Percent(timeline.NowFraction * 100f);
        }

        string JumpStatusOf(FleetJumpDrive drive)
        {
            switch (drive.State)
            {
                case FleetJumpState.CoolingDown:
                    return StatusPart(HudTexts.JumpCoolingDown.Format(("remaining", ClockFormat.MinutesSeconds(drive.CooldownRemainingSeconds))));
                case FleetJumpState.Charging:
                    // Jamming and the ships left behind are shown by the jump panel.
                    return StatusPart(HudTexts.JumpCharging.Format(("remaining", ClockFormat.MinutesSeconds(drive.ChargeRemainingSeconds))));
                default:
                    return StatusPart(HudTexts.JumpReady.Format());
            }
        }

        static string StatusPart(GameText text)
        {
            return " · " + GameTextResolver.Resolve(text);
        }

        void RefreshSupplies()
        {
            float now = Time.unscaledTime;
            float elapsed = _lastSupplyRefreshTime < 0f ? 0f : now - _lastSupplyRefreshTime;
            _lastSupplyRefreshTime = now;
            FleetSupplies supplies = _mining.Supplies;
            _people.ObserveAmount(_population.TotalPeople, elapsed);
            _people.SetValue(CountOf(_population.TotalPeople), GameTextResolver.Resolve(HudTexts.PeopleDetail.Format(
                ("passengers", _population.TotalPassengers), ("crew", _population.TotalCrew), ("capacity", _population.TotalCapacity))));

            // Water and fuel show the stock; what it means (minutes, jumps) is the hover detail.
            float waterMinutes = _water.MinutesLeft;
            GameText waterOutlook = float.IsInfinity(waterMinutes)
                ? HudTexts.WaterStable.Format()
                : HudTexts.WaterMinutes.Format(("minutes", Mathf.FloorToInt(waterMinutes)));
            _waterField.CollectGains(elapsed);
            _waterField.SetValue(StockValueOf(supplies, Supply.Water), StockDetailOf(supplies, Supply.Water) + StatusPart(waterOutlook));

            string fuelDetail = StockDetailOf(supplies, Supply.Fuel);
            if (_fleetJump.TryGetWeakestCapital(out ShipAgent weakest, out int jumpsLeft))
            {
                fuelDetail += StatusPart(HudTexts.FuelDetail.Format(("ship", weakest.DisplayName), ("jumps", jumpsLeft)));
            }
            _fuel.CollectGains(elapsed);
            _fuel.SetValue(StockValueOf(supplies, Supply.Fuel), fuelDetail);

            _metal.CollectGains(elapsed);
            _metal.SetValue(StockValueOf(supplies, Supply.Metal), StockDetailOf(supplies, Supply.Metal));
        }

        static string CountOf(int count)
        {
            return GameTextResolver.Resolve(HudTexts.Count.Format(("count", count)));
        }

        static string StockValueOf(FleetSupplies supplies, Supply supply)
        {
            return CountOf(Mathf.FloorToInt(supplies.AmountOf(supply)));
        }

        static string StockDetailOf(FleetSupplies supplies, Supply supply)
        {
            return GameTextResolver.Resolve(HudTexts.StockDetail.Format(
                ("amount", Mathf.FloorToInt(supplies.AmountOf(supply))), ("capacity", Mathf.FloorToInt(supplies.CapacityOf(supply)))));
        }

        void RefreshButtons(FleetJumpDrive drive)
        {
            if (_moduleWindow != null)
            {
                SetText(_moduleButton, GameTextResolver.Resolve(_moduleWindow.HudButtonLabel));
                _moduleButton.EnableInClassList(AttentionClass, _moduleWindow.HasWaitingModules);
            }

            _jumpButton.style.display = drive != null ? DisplayStyle.Flex : DisplayStyle.None;
            if (drive == null)
            {
                return;
            }
            GameText label = drive.State switch
            {
                FleetJumpState.CoolingDown => HudTexts.JumpButtonCoolingDown.Format(("remaining", ClockFormat.MinutesSeconds(drive.CooldownRemainingSeconds))),
                FleetJumpState.Charging => FleetJumpTexts.CancelButton.Format(),
                _ => HudTexts.JumpButton.Format()
            };
            SetText(_jumpButton, GameTextResolver.Resolve(label));
            _jumpButton.SetEnabled(drive.State != FleetJumpState.CoolingDown);
            _jumpButton.EnableInClassList(AttentionClass, drive.State == FleetJumpState.Ready);
        }

        static void SetText(TextElement element, string text)
        {
            // Assigning an unchanged text would still dirty the layout.
            if (element.text != text)
            {
                element.text = text;
            }
        }

        /// <summary>
        /// One supply in the bar: caption, consequence value and the exact amounts shown on hover. When the supply
        /// grows, a small "+N" rises above the value and fades out (USS transition).
        /// </summary>
        sealed class SupplyField
        {
            const float GainWindowSeconds = 1f;
            const float GainLifetimeSeconds = 1.3f;
            const float GainRisePixels = 10f;
            const string GainClass = "supply__gain";

            readonly VisualElement _root;
            readonly Label _caption;
            readonly Label _value;
            readonly Label _detail;
            readonly SupplyGainTracker _gains = new SupplyGainTracker(GainWindowSeconds);
            readonly List<Label> _gainLabels = new List<Label>();
            readonly List<float> _gainAges = new List<float>();

            public SupplyField(VisualElement root)
            {
                _root = root;
                _caption = root.Q<Label>(className: "supply__caption");
                _value = root.Q<Label>(className: "supply__value");
                _detail = root.Q<Label>(className: "supply__detail");
            }

            public void SetCaption(string caption)
            {
                SetText(_caption, caption);
            }

            public void SetValue(string value, string detail)
            {
                SetText(_value, value);
                SetText(_detail, detail);
            }

            /// <summary>For a count without a store event (people): gains come from the change of the amount.</summary>
            public void ObserveAmount(float amount, float elapsedSeconds)
            {
                ShowGain(_gains.Observe(amount, elapsedSeconds));
            }

            /// <summary>An amount stored into the fleet; exact even while the stock is used at the same time.</summary>
            public void AddGain(float amount)
            {
                _gains.AddGain(amount);
            }

            public void CollectGains(float elapsedSeconds)
            {
                ShowGain(_gains.Collect(elapsedSeconds));
            }

            /// <summary>Moves the rising gains on; every frame, since a USS transition would not start reliably here.</summary>
            public void AnimateGains(float deltaSeconds)
            {
                for (int i = _gainLabels.Count - 1; i >= 0; i--)
                {
                    float age = _gainAges[i] + deltaSeconds;
                    Label gain = _gainLabels[i];
                    if (age >= GainLifetimeSeconds)
                    {
                        gain.RemoveFromHierarchy();
                        _gainLabels.RemoveAt(i);
                        _gainAges.RemoveAt(i);
                        continue;
                    }
                    _gainAges[i] = age;
                    float progress = age / GainLifetimeSeconds;
                    float easedOut = 1f - (1f - progress) * (1f - progress);
                    gain.style.translate = new Translate(0f, -GainRisePixels * easedOut);
                    // Fully visible for the first half, then fading out.
                    gain.style.opacity = Mathf.Clamp01(2f - 2f * progress);
                }
            }

            void ShowGain(int amount)
            {
                if (amount <= 0)
                {
                    return;
                }
                Label gain = new Label("+" + CountOf(amount)) { pickingMode = PickingMode.Ignore };
                gain.AddToClassList(GainClass);
                // A sibling of the value, not its child: a label with children lays its own text out differently.
                gain.style.left = _value.layout.x;
                _root.Add(gain);
                _gainLabels.Add(gain);
                _gainAges.Add(0f);
            }
        }
    }
}
