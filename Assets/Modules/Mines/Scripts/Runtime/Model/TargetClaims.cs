using System;
using System.Collections.Generic;

namespace LastFleet.Mines
{
    /// <summary>
    /// Which mine goes after which target (designer: every mine picks its own target). A target is
    /// held by at most one mine, and a mine holds at most one target; claiming a new one releases the
    /// old. A target that survives a hit is free again for the next mine.
    /// </summary>
    public sealed class TargetClaims<TTarget, TClaimant> where TTarget : class where TClaimant : class
    {
        readonly Dictionary<TTarget, TClaimant> _claimantByTarget = new Dictionary<TTarget, TClaimant>();
        readonly Dictionary<TClaimant, TTarget> _targetByClaimant = new Dictionary<TClaimant, TTarget>();

        public int Count => _claimantByTarget.Count;

        public bool IsClaimed(TTarget target)
        {
            return _claimantByTarget.ContainsKey(target);
        }

        public bool TryClaim(TTarget target, TClaimant claimant)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }
            if (claimant == null)
            {
                throw new ArgumentNullException(nameof(claimant));
            }
            if (_claimantByTarget.TryGetValue(target, out TClaimant holder))
            {
                return holder == claimant;
            }
            Release(claimant);
            _claimantByTarget.Add(target, claimant);
            _targetByClaimant.Add(claimant, target);
            return true;
        }

        /// <summary>Frees the claimant's target, if it holds one.</summary>
        public void Release(TClaimant claimant)
        {
            if (claimant != null && _targetByClaimant.TryGetValue(claimant, out TTarget target))
            {
                _targetByClaimant.Remove(claimant);
                _claimantByTarget.Remove(target);
            }
        }

        /// <summary>Frees a target, e.g. when it is destroyed or leaves the zone.</summary>
        public void ReleaseTarget(TTarget target)
        {
            if (target != null && _claimantByTarget.TryGetValue(target, out TClaimant claimant))
            {
                _claimantByTarget.Remove(target);
                _targetByClaimant.Remove(claimant);
            }
        }

        public void Clear()
        {
            _claimantByTarget.Clear();
            _targetByClaimant.Clear();
        }
    }
}
