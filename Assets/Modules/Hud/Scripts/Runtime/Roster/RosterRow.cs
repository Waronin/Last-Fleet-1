using System;
using UnityEngine.UIElements;

namespace LastFleet.Hud
{
    /// <summary>
    /// One clickable roster row: an optional fold caret, a name, a short note (alert or activity) and an
    /// optional hull bar. Only builds and updates elements; the roster decides what it shows.
    /// </summary>
    public sealed class RosterRow
    {
        const string SelectedClass = "roster-row--selected";
        const string CriticalTextClass = "roster-note--critical";
        const string WarningTextClass = "roster-note--warning";

        readonly Label _caret;
        readonly Label _name;
        readonly Label _count;
        readonly Label _note;
        readonly VisualElement _hullFill;

        public RosterRow(bool isFolder, Action<ClickEvent> clicked, Action caretClicked)
        {
            Root = new VisualElement();
            Root.AddToClassList("roster-row");
            Root.AddToClassList(isFolder ? "roster-row--folder" : "roster-row--squad");
            Root.RegisterCallback<ClickEvent>(evt => clicked(evt));

            if (isFolder)
            {
                _caret = new Label();
                _caret.AddToClassList("roster-caret");
                _caret.RegisterCallback<ClickEvent>(evt =>
                {
                    // Folding is not a selection.
                    evt.StopPropagation();
                    caretClicked();
                });
                Root.Add(_caret);
            }

            _name = new Label();
            _name.AddToClassList("roster-name");
            Root.Add(_name);
            _count = new Label();
            _count.AddToClassList("roster-count");
            Root.Add(_count);
            _note = new Label();
            _note.AddToClassList("roster-note");
            Root.Add(_note);

            VisualElement spacer = new VisualElement();
            spacer.AddToClassList("hud-spacer");
            Root.Add(spacer);

            if (isFolder)
            {
                VisualElement hullBar = new VisualElement();
                hullBar.AddToClassList("roster-hull");
                _hullFill = new VisualElement();
                _hullFill.AddToClassList("roster-hull__fill");
                hullBar.Add(_hullFill);
                Root.Add(hullBar);
            }
        }

        public VisualElement Root { get; }

        public void SetCaret(bool hasChildren, bool expanded)
        {
            _caret.text = hasChildren ? (expanded ? "▾" : "▸") : string.Empty;
        }

        public void SetName(string name, string count)
        {
            SetText(_name, name);
            SetText(_count, count);
        }

        public void SetNote(string note, RosterAlert alert)
        {
            SetText(_note, note);
            _note.EnableInClassList(CriticalTextClass, alert.IsCritical);
            _note.EnableInClassList(WarningTextClass, alert.Kind == RosterAlertKind.LowTank);
        }

        public void SetHull(float fraction)
        {
            _hullFill.style.width = Length.Percent(Math.Max(0f, Math.Min(1f, fraction)) * 100f);
        }

        public void SetSelected(bool selected)
        {
            Root.EnableInClassList(SelectedClass, selected);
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
