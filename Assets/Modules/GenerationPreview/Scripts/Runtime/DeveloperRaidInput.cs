using LastFleet.Shared.Text;
using LastFleet.Ships;
using LastFleet.Zones;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LastFleet.GenerationPreview
{
    /// <summary>
    /// Developer stand-in for enemy waves until attacks are scheduled: P drops a squad of Pronin
    /// fighters at the edge of the viewed zone, which then hunt on their own; O drops a single Pronin
    /// bomber, which goes for the nearest capital ship; I drops a Pronin jump jammer, which parks among
    /// the capital ships and holds the fleet jump.
    /// </summary>
    public sealed class DeveloperRaidInput : MonoBehaviour
    {
        const float ArrivalDistanceFraction = 0.6f;

        [SerializeField] GenerationPreviewController _controller;
        [SerializeField] ShipRegistry _pronin;
        [SerializeField] ShipAgent _proninFighterPrefab;
        [SerializeField] ShipAgent _proninBomberPrefab;
        [SerializeField] ShipAgent _proninJammerPrefab;
        [SerializeField, Min(1)] int _fightersPerRaid = 3;

        void Awake()
        {
            if (_controller == null || _pronin == null || _proninFighterPrefab == null || _proninBomberPrefab == null || _proninJammerPrefab == null)
            {
                Debug.LogError("DeveloperRaidInput needs the preview controller, the Pronin registry and the Pronin fighter, bomber and jammer prefabs.", this);
                enabled = false;
            }
        }

        void Update()
        {
            Keyboard keyboard = Keyboard.current;
            ZoneView zone = _controller.CurrentZone;
            if (keyboard == null || zone == null)
            {
                return;
            }
            if (keyboard.pKey.wasPressedThisFrame)
            {
                Drop(zone, _proninFighterPrefab, _fightersPerRaid, $"{_fightersPerRaid} Pronin fighters");
            }
            else if (keyboard.oKey.wasPressedThisFrame)
            {
                Drop(zone, _proninBomberPrefab, 1, "A Pronin bomber");
            }
            else if (keyboard.iKey.wasPressedThisFrame)
            {
                Drop(zone, _proninJammerPrefab, 1, "A Pronin jump jammer");
            }
        }

        void Drop(ZoneView zone, ShipAgent prefab, int count, string what)
        {
            // A random point towards the zone's edge, facing the center.
            Vector2 direction = Random.insideUnitCircle.normalized;
            Vector3 position = new Vector3(direction.x, 0f, direction.y) * (zone.Zone.RadiusUnits * ArrivalDistanceFraction);
            float headingDegrees = ShipMotion.DirectionToHeading(-direction);
            _pronin.SpawnSquad(prefab, zone, position, headingDegrees, count);
            _controller.ShowNotice(GameText.Verbatim($"{what} jumped into {zone.Record.PointOfInterest.Name}."));
        }
    }
}
