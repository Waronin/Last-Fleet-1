using System;
using System.Collections.Generic;
using LastFleet.Combat;
using LastFleet.Mining;
using LastFleet.Shared.Text;
using LastFleet.Ships;
using LastFleet.Zones;
using UnityEngine;

namespace LastFleet.Mines
{
    /// <summary>
    /// The fleet's mines: places the mines its minelayers drop, lets every mine pick its own Pronin ship
    /// in reach and fall onto it (<see cref="MineAttraction"/>, <see cref="TargetClaims{TTarget,TClaimant}"/>),
    /// deals the hit and reloads minelayers in the hangar from the fleet's metal. Only Pronin ships set
    /// mines off; the fleet's own ships and neutral ones never do.
    /// </summary>
    public sealed class MineService : MonoBehaviour
    {
        [SerializeField] ShipRegistry _fleet;
        [SerializeField] ShipRegistry _pronin;
        [SerializeField] CombatService _combat;
        [SerializeField] Mine _minePrefab;
        [SerializeField] MineField _fieldPrefab;
        [Tooltip("Optional. Played where a mine goes off.")]
        [SerializeField] ExplosionEffect _explosionPrefab;
        [SerializeField, Min(0.1f)] float _explosionSize = 0.8f;
        [SerializeField] MineAttraction _attraction = new MineAttraction();
        [Tooltip("Two mines destroy a Pronin fighter (40 shield + 50 hull).")]
        [SerializeField, Min(0f)] float _damagePerMine = 50f;
        [Tooltip("A mine goes off this close to its target's hull.")]
        [SerializeField, Min(0.1f)] float _detonationDistanceUnits = 1.5f;
        [SerializeField, Min(0f)] float _metalPerMine = 10f;

        readonly List<MineLayer> _layers = new List<MineLayer>();
        readonly List<Mine> _mines = new List<Mine>();
        readonly List<ShipAgent> _proninInZone = new List<ShipAgent>();
        readonly TargetClaims<ShipAgent, Mine> _claims = new TargetClaims<ShipAgent, Mine>();
        FleetSupplies _supplies;

        /// <summary>Short feedback for the player: fields laid, minelayers returning and reloading.</summary>
        public event Action<GameText> Notice;

        public float MetalPerMine => _metalPerMine;
        FleetSupplies Supplies => _supplies ??= new FleetSupplies(_fleet);

        void Awake()
        {
            if (_fleet == null || _pronin == null || _combat == null || _minePrefab == null || _fieldPrefab == null)
            {
                Debug.LogError("MineService needs both ship registries, the combat service and the mine and field prefabs.", this);
                enabled = false;
            }
        }

        void OnEnable()
        {
            _fleet.ShipSpawned += Register;
            _fleet.ShipRemoved += Unregister;
            foreach (ShipAgent ship in _fleet.Ships)
            {
                Register(ship);
            }
        }

        void OnDisable()
        {
            _fleet.ShipSpawned -= Register;
            _fleet.ShipRemoved -= Unregister;
            for (int i = _layers.Count - 1; i >= 0; i--)
            {
                Unsubscribe(_layers[i]);
            }
            _layers.Clear();
        }

        /// <summary>Radius of the area a field of this minelayer covers: its ring plus the mines' reach.</summary>
        public float CoverageRadiusUnits(MineLayer layer)
        {
            return layer.RingRadiusUnits + _attraction.ReachUnits;
        }

        public MineOrderReadiness CheckOrder(MineLayer layer)
        {
            if (layer.Ship.IsDerelict)
            {
                return MineOrderReadiness.NoCrew;
            }
            return layer.Magazine.IsEmpty ? MineOrderReadiness.NoMines : MineOrderReadiness.Ready;
        }

        /// <summary>Sends a minelayer to lay a field around a point of a zone; returns why not otherwise.</summary>
        public MineOrderReadiness OrderField(MineLayer layer, ZoneView zone, Vector3 worldPoint)
        {
            MineOrderReadiness readiness = CheckOrder(layer);
            if (readiness != MineOrderReadiness.Ready)
            {
                return readiness;
            }
            Vector3 center = zone.transform.InverseTransformPoint(worldPoint);
            center.y = 0f;
            layer.LayField(zone, center);
            Notice?.Invoke(MineTexts.FieldOrdered.Format(("ship", layer.Ship.DisplayName), ("mines", layer.FieldSize)));
            return readiness;
        }

        void Update()
        {
            float deltaTime = Time.deltaTime;
            for (int i = _mines.Count - 1; i >= 0; i--)
            {
                Mine mine = _mines[i];
                // Mines live in their zone and are gone with it when the fleet leaves the system.
                if (mine == null || mine.Field == null)
                {
                    _claims.Release(mine);
                    _mines.RemoveAt(i);
                    continue;
                }
                StepMine(mine, deltaTime);
            }
        }

        void StepMine(Mine mine, float deltaTime)
        {
            ZoneView zone = mine.Field.Plan.Zone;
            if (mine.IsHoming && !IsTargetable(mine.Target, zone))
            {
                Release(mine);
            }
            if (!mine.IsHoming)
            {
                ShipAgent target = FindTarget(mine, zone);
                if (target != null && _claims.TryClaim(target, mine))
                {
                    mine.Home(target);
                }
            }

            ShipAgent homingOn = mine.Target;
            Vector3 targetLocal = homingOn != null ? LocalPosition(zone, homingOn) : Vector3.zero;
            float remaining = mine.Step(_attraction, targetLocal, deltaTime);
            if (homingOn == null)
            {
                return;
            }
            if (remaining <= _detonationDistanceUnits + homingOn.ObstacleRadiusUnits)
            {
                Detonate(mine, homingOn);
            }
            else if (!_attraction.IsInChaseRange(remaining))
            {
                // The target got away for good: the mine brakes and stays armed where it stops.
                Release(mine);
            }
        }

        ShipAgent FindTarget(Mine mine, ZoneView zone)
        {
            _pronin.CollectShipsInZone(zone, _proninInZone);
            ShipAgent nearest = null;
            float nearestDistance = float.PositiveInfinity;
            foreach (ShipAgent ship in _proninInZone)
            {
                if (!IsTargetable(ship, zone) || _claims.IsClaimed(ship))
                {
                    continue;
                }
                Vector3 offset = LocalPosition(zone, ship) - mine.LocalPosition;
                offset.y = 0f;
                float distance = offset.magnitude;
                if (_attraction.IsInReach(distance) && distance < nearestDistance)
                {
                    nearest = ship;
                    nearestDistance = distance;
                }
            }
            return nearest;
        }

        static bool IsTargetable(ShipAgent ship, ZoneView zone)
        {
            return ship != null && !ship.IsDocked && ship.Zone == zone;
        }

        static Vector3 LocalPosition(ZoneView zone, ShipAgent ship)
        {
            Vector3 local = zone.transform.InverseTransformPoint(ship.WorldPosition);
            local.y = 0f;
            return local;
        }

        void Release(Mine mine)
        {
            _claims.Release(mine);
            mine.LoseTarget();
        }

        void Detonate(Mine mine, ShipAgent target)
        {
            _claims.Release(mine);
            _mines.Remove(mine);
            MineField field = mine.Field;
            field.Remove(mine);
            if (_explosionPrefab != null)
            {
                ExplosionEffect effect = Instantiate(_explosionPrefab, mine.transform.position, Quaternion.identity, field.transform.parent);
                effect.Play(_explosionSize);
            }
            Destroy(mine.gameObject);
            if (field.MineCount == 0)
            {
                Destroy(field.gameObject);
            }
            _combat.DealHit(target, _damagePerMine, MineTexts.MineCause.Format());
        }

        void PlaceMine(MineLayer layer, MineFieldPlan plan, Vector3 localPoint)
        {
            if (plan.Zone == null)
            {
                return;
            }
            Transform zoneTransform = plan.Zone.transform;
            if (plan.Field == null)
            {
                plan.Field = Instantiate(_fieldPrefab, zoneTransform);
                plan.Field.transform.localPosition = plan.CenterLocal;
                plan.Field.transform.localRotation = Quaternion.identity;
                plan.Field.Show(plan, CoverageRadiusUnits(layer));
            }
            Mine mine = Instantiate(_minePrefab, zoneTransform);
            mine.transform.localPosition = localPoint;
            mine.transform.localRotation = Quaternion.identity;
            mine.Arm(plan.Field);
            plan.Field.Add(mine);
            _mines.Add(mine);
        }

        void Reload(MineLayer layer)
        {
            MineMagazine magazine = layer.Magazine;
            int missing = magazine.Missing;
            if (missing == 0)
            {
                return;
            }
            int affordable = _metalPerMine > 0f ? Mathf.FloorToInt(Supplies.AmountOf(Supply.Metal) / _metalPerMine) : missing;
            int loaded = Mathf.Min(missing, affordable);
            if (loaded > 0)
            {
                Supplies.Take(Supply.Metal, loaded * _metalPerMine);
                magazine.Refill(loaded);
            }
            GameTextKey text = loaded < missing ? MineTexts.ReloadShort : MineTexts.Reloaded;
            Notice?.Invoke(text.Format(("ship", layer.Ship.DisplayName), ("mines", loaded), ("metal", loaded * _metalPerMine)));
        }

        void Register(ShipAgent ship)
        {
            if (ship == null || !ship.TryGetComponent(out MineLayer layer) || _layers.Contains(layer))
            {
                return;
            }
            _layers.Add(layer);
            layer.MineDropped += PlaceMine;
            layer.FieldLaid += OnFieldLaid;
            layer.ReturningToReload += OnReturning;
            ship.DockedInHangar += OnDocked;
        }

        void Unregister(ShipAgent ship)
        {
            if (ship != null && ship.TryGetComponent(out MineLayer layer) && _layers.Remove(layer))
            {
                Unsubscribe(layer);
            }
        }

        void Unsubscribe(MineLayer layer)
        {
            if (layer == null)
            {
                return;
            }
            layer.MineDropped -= PlaceMine;
            layer.FieldLaid -= OnFieldLaid;
            layer.ReturningToReload -= OnReturning;
            layer.Ship.DockedInHangar -= OnDocked;
        }

        void OnFieldLaid(MineLayer layer)
        {
            Notice?.Invoke(MineTexts.FieldLaid.Format(("ship", layer.Ship.DisplayName)));
        }

        void OnReturning(MineLayer layer)
        {
            Notice?.Invoke(MineTexts.ReturningToReload.Format(("ship", layer.Ship.DisplayName)));
        }

        void OnDocked(ShipAgent ship, Hangar hangar)
        {
            if (ship.TryGetComponent(out MineLayer layer))
            {
                Reload(layer);
            }
        }
    }
}
