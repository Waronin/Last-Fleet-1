using System;
using System.Collections.Generic;
using LastFleet.Quests;

namespace LastFleet.Hud
{
    /// <summary>
    /// Notices which quest chains moved on since the last look: a new chain, the next step, a retry, or the chain
    /// finished or failed. The quest panel lets their buttons light up briefly, so a change is seen without
    /// opening the window. Chains no longer in the list (a new run) are forgotten.
    /// </summary>
    public sealed class QuestProgressWatcher
    {
        readonly Dictionary<QuestChain, Progress> _seen = new Dictionary<QuestChain, Progress>();
        readonly List<QuestChain> _gone = new List<QuestChain>();

        /// <summary>Adds every chain that is new or changed since the last call to <paramref name="changed"/>.</summary>
        public void Observe(IReadOnlyList<QuestChain> chains, List<QuestChain> changed)
        {
            if (chains == null || changed == null)
            {
                throw new ArgumentNullException(chains == null ? nameof(chains) : nameof(changed));
            }
            changed.Clear();
            foreach (QuestChain chain in chains)
            {
                Progress now = new Progress(chain.State, chain.StepIndex, chain.Attempt);
                if (!_seen.TryGetValue(chain, out Progress before) || !before.Equals(now))
                {
                    changed.Add(chain);
                }
                _seen[chain] = now;
            }
            ForgetMissing(chains);
        }

        void ForgetMissing(IReadOnlyList<QuestChain> chains)
        {
            if (_seen.Count == chains.Count)
            {
                return;
            }
            _gone.Clear();
            foreach (QuestChain chain in _seen.Keys)
            {
                if (!Contains(chains, chain))
                {
                    _gone.Add(chain);
                }
            }
            foreach (QuestChain chain in _gone)
            {
                _seen.Remove(chain);
            }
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

        readonly struct Progress : IEquatable<Progress>
        {
            readonly QuestChainState _state;
            readonly int _stepIndex;
            readonly int _attempt;

            public Progress(QuestChainState state, int stepIndex, int attempt)
            {
                _state = state;
                _stepIndex = stepIndex;
                _attempt = attempt;
            }

            public bool Equals(Progress other)
            {
                return _state == other._state && _stepIndex == other._stepIndex && _attempt == other._attempt;
            }

            public override bool Equals(object obj)
            {
                return obj is Progress other && Equals(other);
            }

            public override int GetHashCode()
            {
                return HashCode.Combine((int)_state, _stepIndex, _attempt);
            }
        }
    }
}
