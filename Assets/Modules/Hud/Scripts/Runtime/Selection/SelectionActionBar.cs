using System;
using System.Collections.Generic;
using System.Text;
using LastFleet.Inspection;
using LastFleet.Localization;
using LastFleet.Shared.Text;
using UnityEngine.UIElements;

namespace LastFleet.Hud
{
    /// <summary>
    /// The commands of the selection as buttons with their shortcut. A command that cannot run stays visible
    /// but grey; hovering it names the reason in one line below the buttons (designer decision 2026-12-03),
    /// since UI Toolkit shows no tooltips at runtime. Buttons are rebuilt only when the commands change.
    /// </summary>
    public sealed class SelectionActionBar
    {
        const string BlockedClass = "selection-action--blocked";

        readonly VisualElement _container;
        readonly Label _reason;
        readonly List<InspectionAction> _actions = new List<InspectionAction>();
        readonly List<Button> _buttons = new List<Button>();
        readonly StringBuilder _key = new StringBuilder();
        string _shownKey;
        int _hoveredIndex = -1;

        public SelectionActionBar(VisualElement container, Label reason)
        {
            _container = container;
            _reason = reason;
        }

        /// <summary>Feedback from an executed command.</summary>
        public event Action<GameText> Notice;

        public void Refresh(IInspectionTarget target)
        {
            target.CollectActions(_actions);
            _key.Clear();
            foreach (InspectionAction action in _actions)
            {
                _key.Append(GameTextResolver.Resolve(action.Label)).Append(action.IsEnabled ? '+' : '-').Append('|');
            }
            string key = _key.ToString();
            if (key != _shownKey)
            {
                _shownKey = key;
                Rebuild();
            }
            ShowReason();
        }

        public void Reset()
        {
            _shownKey = null;
            _hoveredIndex = -1;
            _actions.Clear();
            _buttons.Clear();
            _container.Clear();
            ShowReason();
        }

        void Rebuild()
        {
            _container.Clear();
            _buttons.Clear();
            for (int i = 0; i < _actions.Count; i++)
            {
                _buttons.Add(CreateButton(_actions[i], i));
                _container.Add(_buttons[i]);
            }
            if (_hoveredIndex >= _actions.Count)
            {
                _hoveredIndex = -1;
            }
        }

        Button CreateButton(InspectionAction action, int index)
        {
            Button button = new Button(() => Execute(index));
            button.AddToClassList("hud-button");
            button.AddToClassList("selection-action");
            button.EnableInClassList(BlockedClass, !action.IsEnabled);
            Label label = new Label(GameTextResolver.Resolve(action.Label));
            label.AddToClassList("selection-action__label");
            button.Add(label);
            if (action.ShortcutHint != null)
            {
                Label key = new Label(GameTextResolver.Resolve(action.ShortcutHint));
                key.AddToClassList("selection-action__key");
                button.Add(key);
            }
            button.RegisterCallback<PointerEnterEvent>(evt => Hover(index));
            button.RegisterCallback<PointerLeaveEvent>(evt => Hover(-1));
            return button;
        }

        void Execute(int index)
        {
            // The list holds the latest collected commands, so a click acts on the current selection.
            if (index >= _actions.Count || !_actions[index].IsEnabled)
            {
                return;
            }
            GameText feedback = _actions[index].Execute();
            if (feedback != null)
            {
                Notice?.Invoke(feedback);
            }
        }

        void Hover(int index)
        {
            _hoveredIndex = index;
            ShowReason();
        }

        void ShowReason()
        {
            GameText reason = _hoveredIndex >= 0 && _hoveredIndex < _actions.Count && !_actions[_hoveredIndex].IsEnabled
                ? _actions[_hoveredIndex].DisabledReason
                : null;
            string text = reason != null ? GameTextResolver.Resolve(reason) : string.Empty;
            if (_reason.text != text)
            {
                _reason.text = text;
            }
        }
    }
}
