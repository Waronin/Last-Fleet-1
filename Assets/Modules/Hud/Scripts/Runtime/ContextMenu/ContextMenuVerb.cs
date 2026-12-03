using System;
using UnityEngine.UIElements;

namespace LastFleet.Hud
{
    /// <summary>
    /// One verb of the context menu: its label, a marker when a right click does the same, and the reason
    /// below it while it is disabled. Only builds and updates elements.
    /// </summary>
    public sealed class ContextMenuVerb
    {
        const string RightClickClass = "context-verb--right-click";

        readonly Label _label;
        readonly Label _marker;
        readonly Label _reason;

        public ContextMenuVerb(Action clicked)
        {
            Root = new Button(clicked);
            Root.AddToClassList("context-verb");

            VisualElement row = new VisualElement();
            row.AddToClassList("context-verb__row");
            _label = new Label();
            _label.AddToClassList("context-verb__label");
            row.Add(_label);
            VisualElement spacer = new VisualElement();
            spacer.AddToClassList("hud-spacer");
            row.Add(spacer);
            _marker = new Label();
            _marker.AddToClassList("context-verb__marker");
            row.Add(_marker);
            Root.Add(row);

            _reason = new Label();
            _reason.AddToClassList("context-verb__reason");
            Root.Add(_reason);
        }

        public Button Root { get; }

        /// <param name="disabledReason">Null or empty while the verb is enabled.</param>
        /// <param name="shortcut">Shown on the right: "right click" when a right click does the same, else the verb's own shortcut or empty.</param>
        /// <param name="isRightClick">A right click does the same; the verb is highlighted.</param>
        public void Set(string label, bool isEnabled, string disabledReason, string shortcut, bool isRightClick)
        {
            SetText(_label, label);
            SetText(_marker, shortcut ?? string.Empty);
            SetText(_reason, isEnabled ? string.Empty : disabledReason ?? string.Empty);
            _reason.style.display = isEnabled || string.IsNullOrEmpty(disabledReason) ? DisplayStyle.None : DisplayStyle.Flex;
            Root.EnableInClassList(RightClickClass, isRightClick);
            if (Root.enabledSelf != isEnabled)
            {
                Root.SetEnabled(isEnabled);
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
