using System;
using System.Collections.Generic;

namespace LastFleet.Hud
{
    /// <summary>What a feed entry reports; only its look differs, every entry is shown equally long.</summary>
    public enum FeedEntryKind
    {
        Info,
        Success
    }

    /// <summary>One message in the event feed and how long it has been shown.</summary>
    public sealed class FeedEntry
    {
        internal FeedEntry(string message, FeedEntryKind kind)
        {
            Message = message;
            Kind = kind;
        }

        public string Message { get; }
        public FeedEntryKind Kind { get; }
        public float AgeSeconds { get; internal set; }
    }

    /// <summary>
    /// Timing of the event feed (README: feed): a few entries at once, each for a fixed time with a short fade in
    /// and out. A new entry pushes out the oldest when the feed is full, so the feed never lags behind events.
    /// Runs on plain seconds; the view decides that time compression does not apply.
    /// </summary>
    public sealed class FeedTimeline
    {
        readonly int _maximumVisible;
        readonly float _displaySeconds;
        readonly float _fadeSeconds;
        readonly List<FeedEntry> _entries = new List<FeedEntry>();

        public FeedTimeline(int maximumVisible, float displaySeconds, float fadeSeconds)
        {
            if (maximumVisible < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maximumVisible), "At least one entry must fit in the feed.");
            }
            if (displaySeconds <= 0f || fadeSeconds < 0f || fadeSeconds * 2f > displaySeconds)
            {
                throw new ArgumentOutOfRangeException(nameof(fadeSeconds), "An entry needs a positive display time that holds its fade in and out.");
            }
            _maximumVisible = maximumVisible;
            _displaySeconds = displaySeconds;
            _fadeSeconds = fadeSeconds;
        }

        /// <summary>The entries on screen, newest first.</summary>
        public IReadOnlyList<FeedEntry> Entries => _entries;

        /// <summary>Changes whenever entries come or go, so the view knows when to rebuild.</summary>
        public int Version { get; private set; }

        public FeedEntry Add(string message, FeedEntryKind kind)
        {
            if (string.IsNullOrEmpty(message))
            {
                throw new ArgumentException("A feed entry needs a message.", nameof(message));
            }
            FeedEntry entry = new FeedEntry(message, kind);
            _entries.Insert(0, entry);
            if (_entries.Count > _maximumVisible)
            {
                _entries.RemoveAt(_entries.Count - 1);
            }
            Version++;
            return entry;
        }

        public void Advance(float deltaSeconds)
        {
            if (deltaSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), "Time only moves forward.");
            }
            for (int i = _entries.Count - 1; i >= 0; i--)
            {
                FeedEntry entry = _entries[i];
                entry.AgeSeconds += deltaSeconds;
                if (entry.AgeSeconds >= _displaySeconds)
                {
                    _entries.RemoveAt(i);
                    Version++;
                }
            }
        }

        /// <summary>0 to 1: fades in after arriving and out before leaving.</summary>
        public float OpacityOf(FeedEntry entry)
        {
            if (entry == null)
            {
                throw new ArgumentNullException(nameof(entry));
            }
            if (_fadeSeconds <= 0f)
            {
                return 1f;
            }
            float fadeIn = entry.AgeSeconds / _fadeSeconds;
            float fadeOut = (_displaySeconds - entry.AgeSeconds) / _fadeSeconds;
            return Math.Max(0f, Math.Min(1f, Math.Min(fadeIn, fadeOut)));
        }
    }
}
