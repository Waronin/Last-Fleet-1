using System;
using System.Collections.Generic;
using System.Text;
using LastFleet.FleetModules;
using LastFleet.Localization;
using LastFleet.Shared.Text;
using LastFleet.ShipControl;
using UnityEngine;
using UnityEngine.UIElements;

namespace LastFleet.Hud
{
    /// <summary>
    /// The window of the fleet's module slots and the choice for a found module (README: module window),
    /// replacing the IMGUI FleetModuleWindow. The top bar's button or U opens it, U, Escape or its × close it.
    /// The game keeps running while it is open (designer: no pop-up in the middle of a fight). With full slots,
    /// choosing a module asks which installed one it replaces. Contents are rebuilt only when they change.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class HudModuleWindow : MonoBehaviour
    {
        const float RefreshIntervalSeconds = 0.25f;
        const string ClosedClass = "module-window--closed";

        [SerializeField] UIDocument _document;
        [SerializeField] FleetModuleService _modules;
        [SerializeField] ShipCommandInput _shipInput;

        readonly List<FleetModuleKind> _offer = new List<FleetModuleKind>();
        readonly StringBuilder _stateKey = new StringBuilder();
        VisualElement _window;
        Label _title;
        Button _close;
        VisualElement _content;
        bool _isOpen;
        int _replacingOfferIndex = -1;
        string _shownStateKey;
        float _nextRefreshTime;

        public bool IsOpen => _isOpen;

        /// <summary>The top bar button's label: slots in use and how many found modules wait.</summary>
        public GameText HudButtonLabel
        {
            get
            {
                FleetModuleSlots slots = _modules.Slots;
                int waiting = _modules.WaitingModules;
                return waiting > 0
                    ? FleetModuleTexts.HudButtonWaiting.Format(("used", slots.Installed.Count), ("slots", slots.SlotCount), ("count", waiting))
                    : FleetModuleTexts.HudButton.Format(("used", slots.Installed.Count), ("slots", slots.SlotCount));
            }
        }

        /// <summary>Whether found modules wait for a choice, so the top bar button can stand out.</summary>
        public bool HasWaitingModules => _modules.WaitingModules > 0;

        void Awake()
        {
            if (_document == null || _modules == null || _shipInput == null)
            {
                Debug.LogError("HudModuleWindow needs its UI document, the fleet module service and the ship command input to block clicks behind it.", this);
                enabled = false;
            }
        }

        void OnDisable()
        {
            if (_window != null)
            {
                _close.clicked -= Close;
            }
            _window = null;
            if (_shipInput != null)
            {
                _shipInput.ClearBlockedScreenArea(this);
            }
        }

        public void Toggle()
        {
            if (_isOpen)
            {
                Close();
            }
            else
            {
                Open();
            }
        }

        public void Open()
        {
            _isOpen = true;
            _replacingOfferIndex = -1;
            _nextRefreshTime = 0f;
        }

        public void Close()
        {
            _isOpen = false;
            _replacingOfferIndex = -1;
            _nextRefreshTime = 0f;
        }

        void Update()
        {
            if (_window == null && !TryBind())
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
            if (_window != null && _isOpen && PanelScreenArea.TryGet(_window, out Rect screenArea))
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
            VisualElement window = _document.rootVisualElement?.Q("module-window");
            if (window == null)
            {
                return false;
            }
            _document.rootVisualElement.pickingMode = PickingMode.Ignore;
            _window = window;
            _title = window.Q<Label>("module-window-title");
            _close = window.Q<Button>("module-window-close");
            _content = window.Q("module-window-content");
            _close.clicked += Close;
            _shownStateKey = null;
            return true;
        }

        void Refresh()
        {
            _window.EnableInClassList(ClosedClass, !_isOpen);
            if (!_isOpen)
            {
                return;
            }
            FleetModuleSlots slots = _modules.Slots;
            _offer.Clear();
            if (_modules.WaitingModules > 0)
            {
                _offer.AddRange(_modules.Offer);
            }
            if (_replacingOfferIndex >= _offer.Count || slots.HasFreeSlot)
            {
                _replacingOfferIndex = -1;
            }
            SetText(_title, Resolve(FleetModuleTexts.WindowTitle.Format(("used", slots.Installed.Count), ("slots", slots.SlotCount))));

            string key = StateKey(slots);
            if (key == _shownStateKey)
            {
                return;
            }
            _shownStateKey = key;
            _content.Clear();
            if (_replacingOfferIndex >= 0)
            {
                BuildSlotChoice(slots);
            }
            else
            {
                BuildSlots(slots);
                BuildOffer(slots);
            }
        }

        /// <summary>What the window shows, including the language, so it is rebuilt only when that changes.</summary>
        string StateKey(FleetModuleSlots slots)
        {
            _stateKey.Clear();
            _stateKey.Append(Resolve(FleetModuleTexts.EmptySlot)).Append('|');
            foreach (FleetModuleKind kind in slots.Installed)
            {
                _stateKey.Append((int)kind).Append(',');
            }
            _stateKey.Append('/').Append(slots.SlotCount).Append('/').Append(_modules.WaitingModules).Append('/');
            foreach (FleetModuleKind kind in _offer)
            {
                _stateKey.Append((int)kind).Append(',');
            }
            _stateKey.Append('/').Append(_replacingOfferIndex);
            return _stateKey.ToString();
        }

        void BuildSlots(FleetModuleSlots slots)
        {
            for (int i = 0; i < slots.SlotCount; i++)
            {
                if (i < slots.Installed.Count)
                {
                    _content.Add(CreateModule(slots.Installed[i], "module-slot"));
                }
                else
                {
                    Label empty = AddLabel(_content, Resolve(FleetModuleTexts.EmptySlot), "module-slot");
                    empty.AddToClassList("module-slot--empty");
                }
            }
        }

        void BuildOffer(FleetModuleSlots slots)
        {
            int waiting = _modules.WaitingModules;
            if (waiting == 0 || _offer.Count == 0)
            {
                AddLabel(_content, Resolve(FleetModuleTexts.NoModuleWaiting), "module-window__note");
                return;
            }
            AddLabel(_content, Resolve(FleetModuleTexts.OfferHeader.Format(("count", waiting))), "module-window__header");
            GameTextKey buttonText = slots.HasFreeSlot ? FleetModuleTexts.InstallButton : FleetModuleTexts.ReplaceButton;
            for (int i = 0; i < _offer.Count; i++)
            {
                int offerIndex = i;
                VisualElement row = new VisualElement();
                row.AddToClassList("module-offer");
                VisualElement module = CreateModule(_offer[i], "module-offer__module");
                row.Add(module);
                row.Add(CreateButton(Resolve(buttonText), () => Choose(offerIndex), "hud-button--attention"));
                _content.Add(row);
            }
            Button discard = CreateButton(Resolve(FleetModuleTexts.DiscardButton), Discard, "module-window__discard");
            _content.Add(discard);
        }

        void BuildSlotChoice(FleetModuleSlots slots)
        {
            AddLabel(_content, Resolve(FleetModuleTexts.ChooseSlotToReplace.Format(("module", FleetModuleTexts.Names.For(_offer[_replacingOfferIndex])))),
                "module-window__header");
            for (int i = 0; i < slots.Installed.Count; i++)
            {
                int slotIndex = i;
                Button button = CreateButton(string.Empty, () => Replace(slotIndex), "module-slot-choice");
                button.Add(CreateModule(slots.Installed[i], "module-slot-choice__module"));
                _content.Add(button);
            }
            _content.Add(CreateButton(Resolve(FleetModuleTexts.BackButton), Back, "module-window__back"));
        }

        void Choose(int offerIndex)
        {
            if (offerIndex >= _offer.Count)
            {
                return;
            }
            if (_modules.Slots.HasFreeSlot)
            {
                _modules.Install(offerIndex);
            }
            else
            {
                _replacingOfferIndex = offerIndex;
            }
            _nextRefreshTime = 0f;
        }

        void Replace(int slotIndex)
        {
            int offerIndex = _replacingOfferIndex;
            _replacingOfferIndex = -1;
            if (offerIndex >= 0 && offerIndex < _offer.Count)
            {
                _modules.Replace(offerIndex, slotIndex);
            }
            _nextRefreshTime = 0f;
        }

        void Discard()
        {
            if (_modules.WaitingModules > 0)
            {
                _modules.Discard();
            }
            _nextRefreshTime = 0f;
        }

        void Back()
        {
            _replacingOfferIndex = -1;
            _nextRefreshTime = 0f;
        }

        static VisualElement CreateModule(FleetModuleKind kind, string className)
        {
            VisualElement module = new VisualElement { pickingMode = PickingMode.Ignore };
            module.AddToClassList("module");
            module.AddToClassList(className);
            AddLabel(module, Resolve(FleetModuleTexts.Names.For(kind)), "module__name");
            AddLabel(module, Resolve(FleetModuleTexts.Effects.For(kind)), "module__effect");
            return module;
        }

        static Button CreateButton(string text, Action onClicked, string className)
        {
            Button button = new Button(onClicked) { text = text };
            button.AddToClassList("hud-button");
            button.AddToClassList(className);
            return button;
        }

        static Label AddLabel(VisualElement parent, string text, string className)
        {
            Label label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(className);
            parent.Add(label);
            return label;
        }

        static void SetText(TextElement element, string text)
        {
            if (element.text != text)
            {
                element.text = text;
            }
        }

        static string Resolve(GameText text)
        {
            return GameTextResolver.Resolve(text);
        }
    }
}
