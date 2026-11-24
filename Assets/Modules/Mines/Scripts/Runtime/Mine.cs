using LastFleet.Ships;
using UnityEngine;

namespace LastFleet.Mines
{
    /// <summary>
    /// An unmanned mine in a zone. It lies still until <see cref="MineService"/> hands it a Pronin ship
    /// in reach; then it falls onto it like a magnet (<see cref="MineAttraction"/>). Losing the target
    /// it brakes and stays armed where it stops. It lives in its zone and is gone with it.
    /// </summary>
    public sealed class Mine : MonoBehaviour
    {
        float _speedUnitsPerSecond;

        public ShipAgent Target { get; private set; }
        public MineField Field { get; private set; }
        public bool IsHoming => Target != null;

        /// <summary>Planar position in its zone's local space.</summary>
        public Vector3 LocalPosition => transform.localPosition;

        public void Arm(MineField field)
        {
            Field = field;
        }

        public void Home(ShipAgent target)
        {
            Target = target;
        }

        public void LoseTarget()
        {
            Target = null;
        }

        /// <summary>
        /// Moves the mine for one frame towards its target's zone-local position, or brakes without one.
        /// Returns the remaining distance to the target, or infinity without one.
        /// </summary>
        public float Step(MineAttraction attraction, Vector3 targetLocalPosition, float deltaSeconds)
        {
            Vector3 position = transform.localPosition;
            if (!IsHoming)
            {
                _speedUnitsPerSecond = attraction.Brake(_speedUnitsPerSecond, deltaSeconds);
                if (_speedUnitsPerSecond > 0f)
                {
                    transform.localPosition = position + transform.localRotation * Vector3.forward * (_speedUnitsPerSecond * deltaSeconds);
                }
                return float.PositiveInfinity;
            }

            Vector3 offset = targetLocalPosition - position;
            offset.y = 0f;
            float distance = offset.magnitude;
            _speedUnitsPerSecond = attraction.Accelerate(_speedUnitsPerSecond, distance, deltaSeconds);
            float travel = Mathf.Min(_speedUnitsPerSecond * deltaSeconds, distance);
            if (distance > 1e-4f)
            {
                Vector3 direction = offset / distance;
                transform.localRotation = Quaternion.LookRotation(direction, Vector3.up);
                transform.localPosition = position + direction * travel;
            }
            return distance - travel;
        }
    }
}
