using System.Collections.Generic;
using System.Globalization;
using LastFleet.Localization;
using LastFleet.RunEnd;
using LastFleet.Shared.Text;

namespace LastFleet.Hud
{
    /// <summary>How a line of the account compares with the last run, which decides its color.</summary>
    public enum RunLineTone
    {
        Unchanged,
        Better,
        Worse
    }

    /// <summary>One line of the account as the end screen shows it.</summary>
    public readonly struct RunEndScreenLine
    {
        public RunEndScreenLine(string label, string points, string comparison, RunLineTone tone, bool scores)
        {
            Label = label;
            Points = points;
            Comparison = comparison;
            Tone = tone;
            Scores = scores;
        }

        public string Label { get; }

        /// <summary>Empty for a loss, which is listed without points.</summary>
        public string Points { get; }

        /// <summary>The change since the last run and "Rekord!", or empty without an earlier run.</summary>
        public string Comparison { get; }

        public RunLineTone Tone { get; }
        public bool Scores { get; }
    }

    /// <summary>
    /// The texts of the end screen for one report, resolved once in the current language when the screen opens
    /// (RunEnd README: presentation, comparison, latest runs).
    /// </summary>
    public sealed class RunEndScreenText
    {
        const string DateFormat = "yyyy-MM-dd HH:mm";

        readonly List<RunEndScreenLine> _lines = new List<RunEndScreenLine>();
        readonly List<string> _latestRuns = new List<string>();

        public RunEndScreenText(RunEndReport report, int latestRunsShown)
        {
            RunSummary summary = report.Summary;
            Title = Resolve(RunEndTexts.Titles.For(summary.Outcome));
            Mood = Resolve(RunEndTexts.Moods.For(summary.Outcome));
            Cause = ResolveCause(summary);
            ShipsAndTime = Resolve(RunEndTexts.Ships.Format(("ships", summary.Ships))) + "   ·   " +
                           Resolve(RunEndTexts.Time.Format(("time", ClockFormat.MinutesSeconds(summary.ElapsedSeconds))));
            BestTotal = ResolveBestTotal(report.Comparison);
            HistoryTitle = Resolve(RunEndTexts.HistoryTitle);
            SkipHint = Resolve(RunEndTexts.SkipHint);
            NewRunButton = Resolve(RunEndTexts.NewRunButton);
            foreach (RunEndLine line in summary.Lines)
            {
                RunLineComparison comparison = report.Comparison.For(line.Metric);
                _lines.Add(new RunEndScreenLine(Resolve(line.Label),
                    line.Scores ? Resolve(RunEndTexts.LinePoints.Format(("points", line.Points))) : string.Empty,
                    ResolveComparison(comparison), ToneOf(comparison), line.Scores));
            }
            for (int i = 0; i < report.LatestRuns.Count && i < latestRunsShown; i++)
            {
                _latestRuns.Add(ResolveRun(report.LatestRuns[i]));
            }
        }

        public string Title { get; }
        public string Mood { get; }

        /// <summary>The winning chain or the reason of the defeat; null when there is none.</summary>
        public string Cause { get; }

        public string ShipsAndTime { get; }
        public string BestTotal { get; }
        public string HistoryTitle { get; }
        public string SkipHint { get; }
        public string NewRunButton { get; }
        public IReadOnlyList<RunEndScreenLine> Lines => _lines;

        /// <summary>The latest runs, this one first.</summary>
        public IReadOnlyList<string> LatestRuns => _latestRuns;

        /// <summary>The total as it counts up.</summary>
        public static string Total(int points)
        {
            return Resolve(RunEndTexts.TotalPoints.Format(("points", points)));
        }

        /// <summary>A record or an improvement is better; any other change is worse, since the improvement already accounts for losses.</summary>
        public static RunLineTone ToneOf(RunLineComparison comparison)
        {
            if (comparison.IsImprovement || comparison.IsRecord)
            {
                return RunLineTone.Better;
            }
            return comparison.ChangeSinceLastRun.GetValueOrDefault() != 0 ? RunLineTone.Worse : RunLineTone.Unchanged;
        }

        static string ResolveCause(RunSummary summary)
        {
            if (summary.WinningChainTitle != null)
            {
                return Resolve(RunEndTexts.WinningChain.Format(("chain", summary.WinningChainTitle)));
            }
            return summary.Reason != null ? Resolve(summary.Reason) : null;
        }

        static string ResolveBestTotal(RunComparison comparison)
        {
            if (!comparison.HasEarlierRuns)
            {
                return Resolve(RunEndTexts.FirstRun);
            }
            return comparison.IsNewBestTotal
                ? Resolve(RunEndTexts.NewBestTotal)
                : Resolve(RunEndTexts.BestTotal.Format(("points", comparison.BestEarlierTotal.Value)));
        }

        static string ResolveComparison(RunLineComparison comparison)
        {
            if (!comparison.ChangeSinceLastRun.HasValue)
            {
                return string.Empty;
            }
            int change = comparison.ChangeSinceLastRun.Value;
            GameText text = change > 0
                ? RunEndTexts.ChangeUp.Format(("change", change))
                : change < 0
                    ? RunEndTexts.ChangeDown.Format(("change", -change))
                    : RunEndTexts.ChangeNone.Format();
            string resolved = Resolve(text);
            return comparison.IsRecord ? resolved + "  " + Resolve(RunEndTexts.Record) : resolved;
        }

        static string ResolveRun(RunRecord run)
        {
            string date = run.FinishedAtUtc.ToLocalTime().ToString(DateFormat, CultureInfo.InvariantCulture);
            GameText entry = run.Outcome == RunOutcome.Won
                ? RunEndTexts.HistoryWon.Format(("date", date),
                    ("chain", run.WinningChainTitle ?? GameText.Verbatim(run.WinningChainId ?? "?")), ("points", run.TotalPoints))
                : RunEndTexts.HistoryLost.Format(("date", date), ("points", run.TotalPoints));
            return Resolve(entry);
        }

        static string Resolve(GameText text)
        {
            return GameTextResolver.Resolve(text);
        }
    }
}
