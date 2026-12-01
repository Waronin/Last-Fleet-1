using LastFleet.Ships;
using LastFleet.Zones;
using UnityEngine;

namespace LastFleet.Combat
{
    /// <summary>
    /// Something in flight that point-defense guns can shoot down, e.g. a Pronin plasma torpedo. It is no
    /// ship: it is never selected, hunted or counted, and only weapons marked as point defense fire at it.
    /// It registers itself with <see cref="CombatService.RegisterInterceptable"/> while it flies.
    /// </summary>
    public interface IInterceptable
    {
        Allegiance Allegiance { get; }

        /// <summary>The zone it flies in; null once it is gone.</summary>
        ZoneView Zone { get; }

        Vector3 WorldPosition { get; }

        /// <summary>Whether it is gone: shot down, detonated or fizzled out. Hits still in flight are then lost.</summary>
        bool IsGone { get; }

        void TakeInterceptHit(float damage);
    }
}
