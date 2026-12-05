using System;
using System.Collections.Generic;
using LastFleet.Localization;
using LastFleet.Quests;
using LastFleet.ShipControl;
using UnityEngine;
using UnityEngine.UIElements;

namespace LastFleet.Hud
{
    /// <summary>
    /// The quests of the run on the right below the feed (README: quest panel), replacing the IMGUI quest log.
    /// Each chain is a button with its name and step; a finished chain gets a green check, a failed one a red
    /// cross. A click opens the quest window beside the buttons with the details; another button switches it,
    /// the same button, its X or Escape close it. A button lights up briefly when its chain moves on. Accepted
    /// station deliveries share one more button. The game keeps running while the window is open.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class HudQuestPanel : MonoBehaviour
    {
        const float RefreshIntervalSeconds = 0.25f;
        const float ChangedHighlightSeconds = 1.5f;
        const string HiddenClass = "quest-panel--hidden";
        const string DetailClosedClass = "quest-detail--closed";

        [SerializeField] UIDocument _document;
        [SerializeField] QuestDirector _quests;
        [SerializeField] ShipCommandInput _shipInput;
        [Tooltip("Optional. Adds a button for the accepted delivery requests of stations.")]
        [SerializeField] StationRequestBoard _requests;

        // The window blocks clicks apart from the buttons, so it needs an owner of its own.
        readonly object _detailAreaOwner = new object();
        readonly QuestProgressWatcher _watcher = new QuestProgressWatcher();
        readonly List<QuestChain> _changed = new List<QuestChain>();
        readonly List<QuestButton> _buttons = new List<QuestButton>();
        readonly List<string> _lines = new List<string>();
        QuestDetailLines _detailLines;
        VisualElement _panel;
        VisualElement _list;
        VisualElement _detail;
        VisualElement _detailLineContainer;
        Label _detailTitle;
        Button _detailClose;
        QuestChain _openChain;
        bool _requestsOpen;
        float _nextRefreshTime;

        public bool IsDetailOpen => _openChain != null || _requestsOpen;

        void Awake()
        {
            if (_document == null || _quests == null || _shipInput == null)
            {
                Debug.LogError("HudQuestPanel needs its UI document, the quest director and the ship command input to block clicks behind it.", this);
                enabled = false;
                return;
            }
            _detailLines = new QuestDetailLines(_quests, _requests);
        }

        void OnDisable()
        {
            if (_panel != null)
            {
                _detailClose.clicked -= CloseDetail;
            }
            _panel = null;
            _buttons.Clear();
            if (_shipInput != null)
            {
                _shipInput.ClearBlockedScreenArea(this);
                _shipInput.ClearBlockedScreenArea(_detailAreaOwner);
            }
        }

        public void CloseDetail()
        {
            _openChain = null;
            _requestsOpen = false;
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
            Block(this, _list, !_panel.ClassListContains(HiddenClass));
            Block(_detailAreaOwner, _detail, !_panel.ClassListContains(HiddenClass) && !_detail.ClassListContains(DetailClosedClass));
        }

        void Block(object owner, VisualElement element, bool shown)
        {
            if (shown && PanelScreenArea.TryGet(element, out Rect screenArea))
            {
                _shipInput.SetBlockedScreenArea(owner, screenArea);
            }
            else
            {
                _shipInput.ClearBlockedScreenArea(owner);
            }
        }

        bool TryBind()
        {
            VisualElement panel = _document.rootVisualElement?.Q("quest-panel");
            if (panel == null)
            {
                return false;
            }
            // Only the buttons and the window take the pointer; the gaps around them pass it on.
            _document.rootVisualElement.pickingMode = PickingMode.Ignore;
            panel.pickingMode = PickingMode.Ignore;
            _panel = panel;
            _list = panel.Q("quest-list");
            _detail = panel.Q("quest-detail");
            _detailTitle = panel.Q<Label>("quest-detail-title");
            _detailLineContainer = panel.Q("quest-detail-lines");
            _detailClose = panel.Q<Button>("quest-detail-close");
            _detailClose.clicked += CloseDetail;
            _buttons.Clear();
            _list.Clear();
            return true;
        }

        void Refresh()
        {
            IReadOnlyList<QuestChain> chains = _quests.Chains;
            int requestCount = _requests != null ? _requests.Accepted.Count : 0;
            if ((_openChain != null && !Contains(chains, _openChain)) || (_requestsOpen && requestCount == 0))
            {
                CloseDetail();
            }
            RebuildButtonsIfNeeded(chains, requestCount > 0);
            bool hasEntries = _buttons.Count > 0;
            _panel.EnableInClassList(HiddenClass, !hasEntries);
            if (!hasEntries)
            {
                return;
            }

            _watcher.Observe(chains, _changed);
            foreach (QuestButton button in _buttons)
            {
                if (button.Chain != null && _changed.Contains(button.Chain))
                {
                    button.HighlightUntil = Time.unscaledTime + ChangedHighlightSeconds;
                }
                UpdateButton(button, requestCount);
            }
            RefreshDetail();
        }

        void RebuildButtonsIfNeeded(IReadOnlyList<QuestChain> chains, bool hasRequests)
        {
            int wanted = chains.Count + (hasRequests ? 1 : 0);
            bool same = _buttons.Count == wanted;
            for (int i = 0; same && i < chains.Count; i++)
            {
                same = _buttons[i].Chain == chains[i];
            }
            if (same)
            {
                return;
            }
            _buttons.Clear();
            _list.Clear();
            foreach (QuestChain chain in chains)
            {
                AddButton(new QuestButton(chain, () => Toggle(chain)));
            }
            if (hasRequests)
            {
                AddButton(new QuestButton(null, ToggleRequests));
            }
        }

        void AddButton(QuestButton button)
        {
            _buttons.Add(button);
            _list.Add(button.Root);
        }

        void UpdateButton(QuestButton button, int requestCount)
        {
            QuestChain chain = button.Chain;
            if (chain == null)
            {
                button.Show(GameTextResolver.Resolve(HudTexts.QuestRequests), requestCount.ToString(), QuestChainState.Active, _requestsOpen);
            }
            else
            {
                string step = chain.IsActive ? chain.StepNumber + "/" + chain.StepCount : string.Empty;
                button.Show(GameTextResolver.Resolve(chain.Definition.Title), step, chain.State, _openChain == chain);
            }
            button.Root.EnableInClassList("quest-button--changed", Time.unscaledTime < button.HighlightUntil);
        }

        void RefreshDetail()
        {
            _detail.EnableInClassList(DetailClosedClass, !IsDetailOpen);
            if (!IsDetailOpen)
            {
                return;
            }
            if (_openChain != null)
            {
                SetText(_detailTitle, GameTextResolver.Resolve(_openChain.Definition.Title));
                _detailLines.DescribeChain(_openChain, _lines);
            }
            else
            {
                SetText(_detailTitle, GameTextResolver.Resolve(HudTexts.QuestRequests));
                _detailLines.DescribeRequests(_lines);
            }
            while (_detailLineContainer.childCount > _lines.Count)
            {
                _detailLineContainer.RemoveAt(_detailLineContainer.childCount - 1);
            }
            for (int i = 0; i < _lines.Count; i++)
            {
                if (i >= _detailLineContainer.childCount)
                {
                    Label line = new Label();
                    line.AddToClassList("quest-detail__line");
                    _detailLineContainer.Add(line);
                }
                SetText((Label)_detailLineContainer[i], _lines[i]);
            }
        }

        void Toggle(QuestChain chain)
        {
            bool wasOpen = _openChain == chain;
            CloseDetail();
            _openChain = wasOpen ? null : chain;
        }

        void ToggleRequests()
        {
            bool wasOpen = _requestsOpen;
            CloseDetail();
            _requestsOpen = !wasOpen;
        }

        static bool Contains(IReadOnlyList<QuestChain> chains, QuestChain chain)
        {
            foreach (QuestChain candidate in chains)
            {
                if (candidate == chain)
                {
                    return true;
                }
            }
            return false;
        }

        static void SetText(TextElement element, string text)
        {
            if (element.text != text)
            {
                element.text = text;
            }
        }

        /// <summary>One button of the list: a mark for a finished or failed chain, the name and the step.</summary>
        sealed class QuestButton
        {
            readonly VisualElement _check;
            readonly Label _cross;
            readonly Label _name;
            readonly Label _step;

            public QuestButton(QuestChain chain, Action onClicked)
            {
                Chain = chain;
                Root = new Button(onClicked);
                Root.AddToClassList("hud-button");
                Root.AddToClassList("quest-button");
                _check = new VisualElement { pickingMode = PickingMode.Ignore };
                _check.AddToClassList("quest-button__check");
                _cross = new Label("×") { pickingMode = PickingMode.Ignore };
                _cross.AddToClassList("quest-button__cross");
                _name = new Label { pickingMode = PickingMode.Ignore };
                _name.AddToClassList("quest-button__name");
                _step = new Label { pickingMode = PickingMode.Ignore };
                _step.AddToClassList("quest-button__step");
                Root.Add(_check);
                Root.Add(_cross);
                Root.Add(_name);
                Root.Add(_step);
            }

            /// <summary>The chain, or null for the station deliveries.</summary>
            public QuestChain Chain { get; }

            public Button Root { get; }
            public float HighlightUntil { get; set; }

            public void Show(string name, string step, QuestChainState state, bool isOpen)
            {
                SetText(_name, name);
                SetText(_step, step);
                SetDisplay(_check, state == QuestChainState.Completed);
                SetDisplay(_cross, state == QuestChainState.Failed);
                SetDisplay(_step, step.Length > 0);
                Root.EnableInClassList("quest-button--open", isOpen);
                Root.EnableInClassList("quest-button--done", state != QuestChainState.Active);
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
