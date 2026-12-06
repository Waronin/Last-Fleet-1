using System;
using System.Collections.Generic;
using LastFleet.RunEnd;
using LastFleet.ShipControl;
using UnityEngine;
using UnityEngine.UIElements;

namespace LastFleet.Hud
{
    /// <summary>
    /// The end screen of a run (RunEnd README: presentation), replacing the IMGUI RunEndWindow: a golden title and
    /// the winning chain for a victory, a red title and the reason for a defeat, and the account building up line
    /// by line before the total counts up. Each line shows its change since the last run and marks records; the
    /// latest runs follow. A click skips the build-up. A dark veil covers the whole screen and every click; the
    /// only way on is a new run. Whoever owns the run shows it, stops the game behind it and starts the new run,
    /// so the build-up runs on real time.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class HudRunEndWindow : MonoBehaviour
    {
        const string ClosedClass = "run-end--closed";
        const string WonClass = "run-end--won";

        [SerializeField] UIDocument _document;
        [SerializeField] ShipCommandInput _shipInput;
        [SerializeField, Min(0.05f)] float _secondsPerLine = 0.35f;
        [SerializeField, Min(0.05f)] float _countUpSeconds = 1.2f;
        [SerializeField, Min(1)] int _latestRunsShown = 5;

        readonly List<VisualElement> _lineRows = new List<VisualElement>();
        VisualElement _veil;
        Label _title;
        Label _mood;
        Label _cause;
        VisualElement _lines;
        Label _total;
        Label _bestTotal;
        Label _shipsAndTime;
        VisualElement _history;
        Label _skipHint;
        Button _newRun;
        RunEndReveal _reveal;
        RunEndScreenText _text;
        int _shownTotal;
        bool _isShowingEnd;

        /// <summary>The report shown, or null while the run goes on.</summary>
        public RunEndReport Report { get; private set; }

        public RunSummary Summary => Report?.Summary;

        public bool IsOpen => Report != null;

        /// <summary>The player asked for a new run.</summary>
        public event Action NewRunRequested;

        void Awake()
        {
            if (_document == null || _shipInput == null)
            {
                Debug.LogError("HudRunEndWindow needs its UI document and the ship command input to block clicks behind it.", this);
                enabled = false;
            }
        }

        void OnDisable()
        {
            if (_veil != null)
            {
                _veil.UnregisterCallback<PointerDownEvent>(OnVeilPointerDown);
                _newRun.clicked -= OnNewRunClicked;
            }
            _veil = null;
            if (_shipInput != null)
            {
                _shipInput.ClearBlockedScreenArea(this);
            }
        }

        /// <summary>Opens the end screen; texts are resolved once in the current language.</summary>
        public void Show(RunEndReport report)
        {
            Report = report ?? throw new ArgumentNullException(nameof(report));
            _reveal = new RunEndReveal(report.Summary.Lines.Count, _secondsPerLine, _countUpSeconds);
            _text = new RunEndScreenText(report, _latestRunsShown);
            if (_veil != null || TryBind())
            {
                Build();
            }
        }

        public void Close()
        {
            Report = null;
            _reveal = null;
            _text = null;
            if (_veil != null)
            {
                _veil.AddToClassList(ClosedClass);
            }
            _shipInput.ClearBlockedScreenArea(this);
        }

        void Update()
        {
            if (_veil == null)
            {
                if (!TryBind())
                {
                    return;
                }
                if (Report != null)
                {
                    Build();
                }
            }
            if (_reveal == null)
            {
                return;
            }
            _reveal.Advance(Time.unscaledDeltaTime);
            ShowProgress();
        }

        void LateUpdate()
        {
            if (Report != null)
            {
                _shipInput.SetBlockedScreenArea(this, new Rect(0f, 0f, Screen.width, Screen.height));
            }
        }

        bool TryBind()
        {
            VisualElement veil = _document.rootVisualElement?.Q("run-end");
            if (veil == null)
            {
                return false;
            }
            _document.rootVisualElement.pickingMode = PickingMode.Ignore;
            _veil = veil;
            _title = veil.Q<Label>("run-end-title");
            _mood = veil.Q<Label>("run-end-mood");
            _cause = veil.Q<Label>("run-end-cause");
            _lines = veil.Q("run-end-lines");
            _total = veil.Q<Label>("run-end-total");
            _bestTotal = veil.Q<Label>("run-end-best");
            _shipsAndTime = veil.Q<Label>("run-end-ships-time");
            _history = veil.Q("run-end-history");
            _skipHint = veil.Q<Label>("run-end-skip");
            _newRun = veil.Q<Button>("run-end-new-run");
            // A click anywhere skips the build-up; the veil takes every click so none reaches the world.
            _veil.RegisterCallback<PointerDownEvent>(OnVeilPointerDown);
            _newRun.clicked += OnNewRunClicked;
            if (Report == null)
            {
                _veil.AddToClassList(ClosedClass);
            }
            return true;
        }

        void Build()
        {
            _veil.RemoveFromClassList(ClosedClass);
            _veil.EnableInClassList(WonClass, Summary.Outcome == RunOutcome.Won);
            _title.text = _text.Title;
            _mood.text = _text.Mood;
            _cause.text = _text.Cause ?? string.Empty;
            SetDisplay(_cause, _text.Cause != null);
            _shipsAndTime.text = _text.ShipsAndTime;
            _bestTotal.text = _text.BestTotal;
            _bestTotal.EnableInClassList("run-end__best--record", Report.Comparison.IsNewBestTotal);
            _skipHint.text = _text.SkipHint;
            _newRun.text = _text.NewRunButton;
            BuildLines();
            BuildHistory();
            _shownTotal = -1;
            _isShowingEnd = false;
            SetVisible(_total, false);
            SetVisible(_bestTotal, false);
            SetDisplay(_history, false);
            SetDisplay(_newRun, false);
            SetDisplay(_skipHint, true);
            ShowProgress();
        }

        /// <summary>All lines take their place from the start, so the screen does not grow while they appear.</summary>
        void BuildLines()
        {
            _lines.Clear();
            _lineRows.Clear();
            foreach (RunEndScreenLine line in _text.Lines)
            {
                VisualElement row = new VisualElement { pickingMode = PickingMode.Ignore };
                row.AddToClassList("run-end__line");
                Label label = AddLabel(row, line.Label, "run-end__line-label");
                label.EnableInClassList("run-end__line-label--fact", !line.Scores);
                AddLabel(row, line.Points, "run-end__line-points");
                Label comparison = AddLabel(row, line.Comparison, "run-end__line-compare");
                comparison.AddToClassList(line.Tone == RunLineTone.Better
                    ? "run-end__line-compare--better"
                    : line.Tone == RunLineTone.Worse ? "run-end__line-compare--worse" : "run-end__line-compare--same");
                SetVisible(row, false);
                _lineRows.Add(row);
                _lines.Add(row);
            }
        }

        /// <summary>The first entry is this run.</summary>
        void BuildHistory()
        {
            _history.Clear();
            if (_text.LatestRuns.Count == 0)
            {
                return;
            }
            AddLabel(_history, _text.HistoryTitle, "run-end__history-title");
            for (int i = 0; i < _text.LatestRuns.Count; i++)
            {
                AddLabel(_history, _text.LatestRuns[i], i == 0 ? "run-end__history-run--current" : "run-end__history-run");
            }
        }

        void ShowProgress()
        {
            for (int i = 0; i < _lineRows.Count; i++)
            {
                SetVisible(_lineRows[i], i < _reveal.VisibleLineCount);
            }
            SetVisible(_total, _reveal.IsTotalVisible);
            int total = _reveal.DisplayedTotal(Summary.TotalPoints);
            if (total != _shownTotal)
            {
                _shownTotal = total;
                _total.text = RunEndScreenText.Total(total);
            }
            if (_reveal.IsComplete && !_isShowingEnd)
            {
                _isShowingEnd = true;
                SetVisible(_bestTotal, true);
                SetDisplay(_history, _text.LatestRuns.Count > 0);
                SetDisplay(_skipHint, false);
                SetDisplay(_newRun, true);
            }
        }

        void OnVeilPointerDown(PointerDownEvent pointerDown)
        {
            if (_reveal != null && !_reveal.IsComplete)
            {
                _reveal.Skip();
                ShowProgress();
            }
        }

        void OnNewRunClicked()
        {
            if (_reveal != null && _reveal.IsComplete)
            {
                NewRunRequested?.Invoke();
            }
        }

        static Label AddLabel(VisualElement parent, string text, string className)
        {
            Label label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(className);
            parent.Add(label);
            return label;
        }

        static void SetVisible(VisualElement element, bool visible)
        {
            Visibility visibility = visible ? Visibility.Visible : Visibility.Hidden;
            if (element.style.visibility != visibility)
            {
                element.style.visibility = visibility;
            }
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
