using System;
using System.Collections.Generic;
using LastFleet.Ships;
using LastFleet.Zones;
using UnityEngine;

namespace LastFleet.Mines
{
    /// <summary>
    /// Lays mine fields with a minelayer (designer: one order lays a whole field; the ship still flies
    /// to every spot and drops the mines one by one). With the magazine empty it flies back to its
    /// hangar, where <see cref="MineService"/> reloads it. Any other order cancels the field.
    /// </summary>
    [RequireComponent(typeof(ShipAgent))]
    public sealed class MineLayer : MonoBehaviour, IShipAutomation, IResumableAutomation
    {
        [SerializeField, Min(1)] int _minesPerField = 8;
        [SerializeField, Min(1)] int _fieldsPerMagazine = 3;
        [Tooltip("Radius of the ring the outer mines of a field are dropped on; 1 unit is 100 m.")]
        [SerializeField, Min(1f)] float _ringRadiusUnits = 40f;
        [SerializeField, Min(0.5f)] float _dropToleranceUnits = 3f;

        readonly List<Vector3> _dropPoints = new List<Vector3>();
        ShipAgent _ship;
        MineMagazine _magazine;
        MineFieldPlan _plan;
        bool _isIssuingOrder;

        public ShipAgent Ship => _ship != null ? _ship : _ship = GetComponent<ShipAgent>();
        public MineMagazine Magazine => _magazine ??= new MineMagazine(_minesPerField, _fieldsPerMagazine);
        public float RingRadiusUnits => _ringRadiusUnits;
        public MineLayingState State { get; private set; }
        public bool IsAutomationActive => State != MineLayingState.Inactive;

        /// <summary>Mines dropped of the field being laid, and its size.</summary>
        public int DroppedInField => _plan != null ? _plan.Size - _dropPoints.Count : 0;
        public int FieldSize => _plan != null ? _plan.Size : 0;

        /// <summary>A mine left the ship at a zone-local point, for the field of the plan.</summary>
        public event Action<MineLayer, MineFieldPlan, Vector3> MineDropped;

        public event Action<MineLayer> FieldLaid;
        public event Action<MineLayer> ReturningToReload;

        // Subscribed for the object's whole life: docked ships are inactive but can be tasked.
        void Awake()
        {
            Ship.OrdersReplaced += OnOrdersReplaced;
            Ship.DockedInHangar += OnDocked;
        }

        void OnDestroy()
        {
            Ship.OrdersReplaced -= OnOrdersReplaced;
            Ship.DockedInHangar -= OnDocked;
        }

        /// <summary>Lays a field around a zone-local center, as big as the magazine still allows.</summary>
        public void LayField(ZoneView zone, Vector3 centerLocal)
        {
            if (zone == null)
            {
                throw new ArgumentNullException(nameof(zone));
            }
            if (Magazine.IsEmpty)
            {
                throw new InvalidOperationException($"{name} has no mines left for a field.");
            }

            _plan = new MineFieldPlan(zone, centerLocal, Magazine.NextFieldSize);
            MineFieldLayout.DropPoints(centerLocal, _plan.Size, _ringRadiusUnits, PositionIn(zone), _dropPoints);
            State = MineLayingState.Laying;
            IssueOrder(ShipOrder.MoveTo(zone.Record.PointOfInterestIndex, _dropPoints[0]));
        }

        public void Cancel()
        {
            State = MineLayingState.Inactive;
            _plan = null;
            _dropPoints.Clear();
        }

        public Action Suspend()
        {
            if (State != MineLayingState.Laying)
            {
                Cancel();
                return null;
            }

            MineFieldPlan plan = _plan;
            List<Vector3> remaining = new List<Vector3>(_dropPoints);
            Cancel();
            return () => Resume(plan, remaining);
        }

        void Resume(MineFieldPlan plan, List<Vector3> remaining)
        {
            // The fleet may have left the system meanwhile, or the magazine was reloaded and emptied.
            if (plan.Zone == null || remaining.Count == 0 || Magazine.IsEmpty)
            {
                return;
            }
            _plan = plan;
            _dropPoints.Clear();
            _dropPoints.AddRange(remaining);
            State = MineLayingState.Laying;
            IssueOrder(ShipOrder.MoveTo(plan.Zone.Record.PointOfInterestIndex, _dropPoints[0]));
        }

        void Update()
        {
            if (State != MineLayingState.Laying || !IsWaiting())
            {
                return;
            }
            if (_plan.Zone == null || Ship.IsDerelict)
            {
                Cancel();
                return;
            }
            if (!IsAt(_dropPoints[0]))
            {
                IssueOrder(ShipOrder.MoveTo(_plan.Zone.Record.PointOfInterestIndex, _dropPoints[0]));
                return;
            }

            Vector3 point = _dropPoints[0];
            _dropPoints.RemoveAt(0);
            if (Magazine.TryTake())
            {
                MineDropped?.Invoke(this, _plan, point);
            }
            if (_dropPoints.Count > 0 && !Magazine.IsEmpty)
            {
                IssueOrder(ShipOrder.MoveTo(_plan.Zone.Record.PointOfInterestIndex, _dropPoints[0]));
                return;
            }
            FinishField();
        }

        void FinishField()
        {
            Cancel();
            FieldLaid?.Invoke(this);
            Hangar home = Ship.HomeHangar;
            if (!Magazine.IsEmpty || home == null)
            {
                return;
            }
            State = MineLayingState.Returning;
            IssueOrder(ShipOrder.DockAt(home));
            ReturningToReload?.Invoke(this);
        }

        bool IsWaiting()
        {
            return Ship.Activity == ShipActivity.Idle && Ship.QueuedOrderCount == 0 && !Ship.IsDocked;
        }

        bool IsAt(Vector3 localPoint)
        {
            if (Ship.Zone != _plan.Zone)
            {
                return false;
            }
            Vector3 offset = PositionIn(_plan.Zone) - localPoint;
            offset.y = 0f;
            return offset.magnitude <= _dropToleranceUnits;
        }

        /// <summary>The ship's zone-local position, or the zone center while it is elsewhere.</summary>
        Vector3 PositionIn(ZoneView zone)
        {
            if (Ship.Zone != zone)
            {
                return Vector3.zero;
            }
            Vector3 local = zone.transform.InverseTransformPoint(Ship.WorldPosition);
            local.y = 0f;
            return local;
        }

        void IssueOrder(ShipOrder order)
        {
            _isIssuingOrder = true;
            Ship.Order(order, false);
            _isIssuingOrder = false;
        }

        void OnOrdersReplaced(ShipAgent ship)
        {
            if (!_isIssuingOrder)
            {
                Cancel();
            }
        }

        void OnDocked(ShipAgent ship, Hangar hangar)
        {
            if (State == MineLayingState.Returning)
            {
                Cancel();
            }
        }
    }
}
