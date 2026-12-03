using LastFleet.Localization;
using LastFleet.Shared.Text;
using UnityEngine;
using UnityEngine.UIElements;

namespace LastFleet.Hud
{
    /// <summary>
    /// Event feed of the player HUD (README: feed), replacing the notice list of the developer overlay and the
    /// success toasts. Messages are resolved in the current language when they arrive. The feed only shows:
    /// clicks pass through to the ships behind it. It runs on real time, so time compression does not rush it.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class HudFeed : MonoBehaviour
    {
        const string EntryClass = "feed-entry";
        const string SuccessClass = "feed-entry--success";

        [SerializeField] UIDocument _document;
        [SerializeField, Min(1)] int _maximumVisible = 3;
        [SerializeField, Min(0.5f)] float _displaySeconds = 6f;
        [SerializeField, Min(0f)] float _fadeSeconds = 0.4f;

        FeedTimeline _timeline;
        VisualElement _list;
        int _shownVersion = -1;

        FeedTimeline Timeline => _timeline ??= new FeedTimeline(_maximumVisible, _displaySeconds, _fadeSeconds);

        void Awake()
        {
            if (_document == null)
            {
                Debug.LogError("HudFeed needs its UI document.", this);
                enabled = false;
            }
        }

        void OnDisable()
        {
            _list = null;
            _shownVersion = -1;
        }

        /// <summary>An event for the player, e.g. feedback of a service.</summary>
        public void Show(GameText message)
        {
            Add(message, FeedEntryKind.Info);
        }

        /// <summary>A small win; looks different, stays as long as any other entry.</summary>
        public void ShowSuccess(GameText message)
        {
            Add(message, FeedEntryKind.Success);
        }

        void Add(GameText message, FeedEntryKind kind)
        {
            if (message == null)
            {
                return;
            }
            string text = GameTextResolver.Resolve(message);
            if (!string.IsNullOrEmpty(text))
            {
                Timeline.Add(text, kind);
            }
        }

        void Update()
        {
            Timeline.Advance(Time.unscaledDeltaTime);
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

        bool TryBind()
        {
            VisualElement list = _document.rootVisualElement?.Q("feed");
            if (list == null)
            {
                return false;
            }
            // The feed only shows; the pointer goes to whatever lies behind it.
            _document.rootVisualElement.pickingMode = PickingMode.Ignore;
            _list = list;
            _shownVersion = -1;
            return true;
        }

        void Rebuild()
        {
            _list.Clear();
            foreach (FeedEntry entry in Timeline.Entries)
            {
                Label label = new Label(entry.Message) { pickingMode = PickingMode.Ignore };
                label.AddToClassList(EntryClass);
                label.EnableInClassList(SuccessClass, entry.Kind == FeedEntryKind.Success);
                _list.Add(label);
            }
        }
    }
}
