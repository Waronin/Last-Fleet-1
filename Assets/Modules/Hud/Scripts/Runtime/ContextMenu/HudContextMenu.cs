using System;
using System.Collections.Generic;
using LastFleet.Inspection;
using LastFleet.Localization;
using LastFleet.ShipControl;
using LastFleet.Shared.Text;
using UnityEngine;
using UnityEngine.UIElements;

namespace LastFleet.Hud
{
    /// <summary>
    /// Context menu at a clicked object (README: context menu), replacing the target panel. The head names
    /// the object and what is known about it; below are its verbs from <see cref="IInspectionTarget"/>.
    /// The verb a right click would trigger is marked, disabled verbs stay visible with their reason. The
    /// menu follows the object on screen and closes after a verb, on Escape, on a click into empty space,
    /// and when the target is gone.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class HudContextMenu : MonoBehaviour
    {
        const float RefreshIntervalSeconds = 0.25f;
        const float EdgeMarginPixels = 8f;
        const float TopBarHeightPixels = 64f;
        const string ClosedClass = "context-menu--closed";
        const string LineClass = "context-menu__line";

        [SerializeField] UIDocument _document;
        [SerializeField] ShipCommandInput _shipInput;

        readonly List<GameText> _lines = new List<GameText>();
        readonly List<InspectionAction> _actions = new List<InspectionAction>();
        readonly List<ContextMenuVerb> _verbs = new List<ContextMenuVerb>();
        readonly List<Label> _lineLabels = new List<Label>();
        VisualElement _menu;
        Label _title;
        VisualElement _lineList;
        VisualElement _verbList;
        Func<Vector3> _worldAnchor;
        Camera _camera;
        float _nextRefreshTime;

        public IInspectionTarget Target { get; private set; }
        public bool IsOpen => Target != null;

        /// <summary>Feedback from an executed verb.</summary>
        public event Action<GameText> Notice;

        void Awake()
        {
            if (_document == null || _shipInput == null)
            {
                Debug.LogError("HudContextMenu needs its UI document and the ship command input for click blocking.", this);
                enabled = false;
            }
        }

        void OnDisable()
        {
            Close();
            _menu = null;
        }

        /// <summary>Opens the menu for a target beside the object at <paramref name="worldAnchor"/>, replacing any open one.</summary>
        public void Show(IInspectionTarget target, Func<Vector3> worldAnchor, Camera camera)
        {
            Target = target ?? throw new ArgumentNullException(nameof(target));
            _worldAnchor = worldAnchor ?? throw new ArgumentNullException(nameof(worldAnchor));
            _camera = camera != null ? camera : throw new ArgumentNullException(nameof(camera));
            _nextRefreshTime = 0f;
        }

        public void Close()
        {
            Target = null;
            _worldAnchor = null;
            _camera = null;
            _menu?.AddToClassList(ClosedClass);
            if (_shipInput != null)
            {
                _shipInput.ClearBlockedScreenArea(this);
            }
        }

        void Update()
        {
            if (_menu == null && !TryBind())
            {
                return;
            }
            if (Target == null)
            {
                return;
            }
            if (!Target.IsValid || _camera == null)
            {
                Close();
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
            if (_menu == null || Target == null)
            {
                return;
            }
            if (!TryPlace())
            {
                _menu.AddToClassList(ClosedClass);
                _shipInput.ClearBlockedScreenArea(this);
                return;
            }
            _menu.RemoveFromClassList(ClosedClass);
            if (PanelScreenArea.TryGet(_menu, out Rect screenArea))
            {
                _shipInput.SetBlockedScreenArea(this, screenArea);
            }
        }

        bool TryBind()
        {
            VisualElement menu = _document.rootVisualElement?.Q("context-menu");
            if (menu == null)
            {
                return false;
            }
            // The document lies above the other HUD documents; only the menu itself may catch the pointer.
            _document.rootVisualElement.pickingMode = PickingMode.Ignore;
            _menu = menu;
            _title = menu.Q<Label>("context-title");
            _lineList = menu.Q("context-lines");
            _verbList = menu.Q("context-verbs");
            _menu.AddToClassList(ClosedClass);
            return true;
        }

        /// <summary>Puts the menu beside its object; false while the object is behind the camera.</summary>
        bool TryPlace()
        {
            Vector3 screenPoint = _camera.WorldToScreenPoint(_worldAnchor());
            IPanel panel = _menu.panel;
            if (screenPoint.z <= 0f || panel == null)
            {
                return false;
            }
            // Screen coordinates start bottom left, panel coordinates top left.
            Vector2 anchor = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screenPoint.x, Screen.height - screenPoint.y));
            Rect root = _document.rootVisualElement.layout;
            Rect bounds = new Rect(EdgeMarginPixels, TopBarHeightPixels, root.width - EdgeMarginPixels * 2f, root.height - TopBarHeightPixels - EdgeMarginPixels);
            Vector2 size = new Vector2(_menu.resolvedStyle.width, _menu.resolvedStyle.height);
            Vector2 corner = ContextMenuPlacement.Place(anchor, size, bounds);
            _menu.style.left = corner.x;
            _menu.style.top = corner.y;
            return true;
        }

        void Refresh()
        {
            IInspectionTarget target = Target;
            target.Describe(_lines);
            target.CollectActions(_actions);

            SetText(_title, GameTextResolver.Resolve(target.Title));
            EnsureCount(_lineLabels, _lines.Count, CreateLineLabel, label => label.RemoveFromHierarchy());
            for (int i = 0; i < _lines.Count; i++)
            {
                SetText(_lineLabels[i], GameTextResolver.Resolve(_lines[i]));
            }

            EnsureCount(_verbs, _actions.Count, CreateVerb, verb => verb.Root.RemoveFromHierarchy());
            string rightClick = GameTextResolver.Resolve(InspectionTexts.RightClickHint.Format());
            for (int i = 0; i < _actions.Count; i++)
            {
                InspectionAction action = _actions[i];
                string label = GameTextResolver.Resolve(action.Label);
                string reason = action.IsEnabled || action.DisabledReason == null ? null : GameTextResolver.Resolve(action.DisabledReason);
                string shortcut = action.IsRightClickCommand ? rightClick
                    : action.ShortcutHint != null ? GameTextResolver.Resolve(action.ShortcutHint) : string.Empty;
                _verbs[i].Set(label, action.IsEnabled, reason, shortcut, action.IsRightClickCommand);
            }
        }

        Label CreateLineLabel()
        {
            Label label = new Label();
            label.AddToClassList(LineClass);
            _lineList.Add(label);
            return label;
        }

        ContextMenuVerb CreateVerb()
        {
            int index = _verbs.Count;
            ContextMenuVerb verb = new ContextMenuVerb(() => Execute(index));
            _verbList.Add(verb.Root);
            return verb;
        }

        void Execute(int index)
        {
            if (Target == null || index >= _actions.Count || !_actions[index].IsEnabled)
            {
                return;
            }
            GameText feedback = _actions[index].Execute();
            Close();
            if (feedback != null)
            {
                Notice?.Invoke(feedback);
            }
        }

        static void EnsureCount<T>(List<T> items, int count, Func<T> create, Action<T> remove)
        {
            while (items.Count < count)
            {
                items.Add(create());
            }
            while (items.Count > count)
            {
                remove(items[items.Count - 1]);
                items.RemoveAt(items.Count - 1);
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
