using System;
using LastFleet.Localization;
using LastFleet.Shared.Text;
using LastFleet.ShipControl;
using UnityEngine;
using UnityEngine.UIElements;

namespace LastFleet.Hud
{
    /// <summary>
    /// Event feed of the player HUD (README: feed), replacing the notice list of the developer overlay and the
    /// success toasts. Messages are resolved in the current language when they arrive. Plain entries only show:
    /// clicks pass through to the ships behind them. An entry with an action (e.g. "View" for a revealed zone)
    /// has a button, blocks clicks behind it and holds the feed while the pointer rests on it. The feed runs on
    /// real time, so time compression does not rush it.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class HudFeed : MonoBehaviour
    {
        const string EntryClass = "feed-entry";
        const string SuccessClass = "feed-entry--success";
        const string ActionEntryClass = "feed-entry--action";

        [SerializeField] UIDocument _document;
        [SerializeField] ShipCommandInput _shipInput;
        [SerializeField, Min(1)] int _maximumVisible = 3;
        [SerializeField, Min(0.5f)] float _displaySeconds = 6f;
        [SerializeField, Min(0f)] float _fadeSeconds = 0.4f;

        FeedTimeline _timeline;
        VisualElement _list;
        int _shownVersion = -1;
        bool _isPointerOnAction;

        FeedTimeline Timeline => _timeline ??= new FeedTimeline(_maximumVisible, _displaySeconds, _fadeSeconds);

        void Awake()
        {
            if (_document == null || _shipInput == null)
            {
                Debug.LogError("HudFeed needs its UI document and the ship command input to block clicks behind entries with a button.", this);
                enabled = false;
            }
        }

        void OnDisable()
        {
            _list = null;
            _shownVersion = -1;
            _isPointerOnAction = false;
            if (_shipInput != null)
            {
                _shipInput.ClearBlockedScreenArea(this);
            }
        }

        /// <summary>An event for the player, e.g. feedback of a service.</summary>
        public void Show(GameText message)
        {
            Add(message, FeedEntryKind.Info, null, null);
        }

        /// <summary>An event with a button that acts on it, e.g. "View" to show a revealed zone.</summary>
        public void Show(GameText message, GameText actionLabel, Action onChosen)
        {
            if (actionLabel == null || onChosen == null)
            {
                throw new ArgumentNullException(actionLabel == null ? nameof(actionLabel) : nameof(onChosen));
            }
            Add(message, FeedEntryKind.Info, GameTextResolver.Resolve(actionLabel), onChosen);
        }

        /// <summary>A small win; looks different, stays as long as any other entry.</summary>
        public void ShowSuccess(GameText message)
        {
            Add(message, FeedEntryKind.Success, null, null);
        }

        void Add(GameText message, FeedEntryKind kind, string actionLabel, Action onChosen)
        {
            if (message == null)
            {
                return;
            }
            string text = GameTextResolver.Resolve(message);
            if (!string.IsNullOrEmpty(text))
            {
                Timeline.Add(text, kind, actionLabel, onChosen);
            }
        }

        void Update()
        {
            // Resting on an entry's button holds the feed, so the entry cannot fade away under the pointer.
            Timeline.Advance(_isPointerOnAction ? 0f : Time.unscaledDeltaTime);
            if (_list == null && !TryBind())
            {
                return;
            }
            if (_shownVersion != Timeline.Version)
            {
                _shownVersion = Timeline.Version;
                Rebuild();
            }
            for (int i = 0; i < Timeline.Entries.Count; i++)
            {
                _list[i].style.opacity = Timeline.OpacityOf(Timeline.Entries[i]);
            }
        }

        void LateUpdate()
        {
            if (_list != null && HasActionEntry() && PanelScreenArea.TryGet(_list, out Rect screenArea))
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
            VisualElement list = _document.rootVisualElement?.Q("feed");
            if (list == null)
            {
                return false;
            }
            // Plain entries only show; the pointer goes to whatever lies behind them.
            _document.rootVisualElement.pickingMode = PickingMode.Ignore;
            list.pickingMode = PickingMode.Ignore;
            _list = list;
            _shownVersion = -1;
            return true;
        }

        void Rebuild()
        {
            _list.Clear();
            _isPointerOnAction = false;
            foreach (FeedEntry entry in Timeline.Entries)
            {
                _list.Add(entry.HasAction ? CreateActionEntry(entry) : CreatePlainEntry(entry));
            }
        }

        static VisualElement CreatePlainEntry(FeedEntry entry)
        {
            Label label = new Label(entry.Message) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(EntryClass);
            label.EnableInClassList(SuccessClass, entry.Kind == FeedEntryKind.Success);
            return label;
        }

        VisualElement CreateActionEntry(FeedEntry entry)
        {
            VisualElement row = new VisualElement();
            row.AddToClassList(EntryClass);
            row.AddToClassList(ActionEntryClass);
            row.EnableInClassList(SuccessClass, entry.Kind == FeedEntryKind.Success);
            Label message = new Label(entry.Message) { pickingMode = PickingMode.Ignore };
            message.AddToClassList("feed-entry__message");
            row.Add(message);
            Button button = new Button(() => Choose(entry)) { text = entry.ActionLabel };
            button.AddToClassList("hud-button");
            button.AddToClassList("feed-entry__button");
            row.Add(button);
            row.RegisterCallback<PointerEnterEvent>(evt => _isPointerOnAction = true);
            row.RegisterCallback<PointerLeaveEvent>(evt => _isPointerOnAction = false);
            return row;
        }

        void Choose(FeedEntry entry)
        {
            Timeline.Remove(entry);
            entry.OnChosen();
        }

        bool HasActionEntry()
        {
            foreach (FeedEntry entry in Timeline.Entries)
            {
                if (entry.HasAction)
                {
                    return true;
                }
            }
            return false;
        }
    }
}
