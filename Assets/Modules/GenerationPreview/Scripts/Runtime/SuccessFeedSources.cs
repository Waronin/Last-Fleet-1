using LastFleet.AbandonedShips;
using LastFleet.Combat;
using LastFleet.Hud;
using LastFleet.Mining;
using LastFleet.People;
using LastFleet.Provisions;
using LastFleet.Rewards;
using LastFleet.StrandedShips;
using UnityEngine;

namespace LastFleet.GenerationPreview
{
    /// <summary>
    /// Connects the services that report small wins to the HUD feed as success entries. Their matching notices also
    /// reach the feed, as normal entries through the controller. Optional services are skipped when missing.
    /// </summary>
    public sealed class SuccessFeedSources : MonoBehaviour
    {
        [SerializeField] HudFeed _feed;
        [SerializeField] FleetPopulation _population;
        [SerializeField] CombatService _combat;
        [SerializeField] RewardDelivery _rewards;
        [SerializeField] MiningCoordinator _mining;
        [Tooltip("Optional.")]
        [SerializeField] FleetWaterSupply _water;
        [Tooltip("Optional.")]
        [SerializeField] StrandedShipRecovery _strandedShips;
        [Tooltip("Optional.")]
        [SerializeField] CrewTransferService _crewTransfer;

        void Awake()
        {
            if (_feed == null || _population == null || _combat == null || _rewards == null || _mining == null)
            {
                Debug.LogError("SuccessFeedSources needs the HUD feed, the fleet population, combat, reward delivery and mining.", this);
                enabled = false;
            }
        }

        void OnEnable()
        {
            _population.Success += _feed.ShowSuccess;
            _combat.Success += _feed.ShowSuccess;
            _rewards.Success += _feed.ShowSuccess;
            _mining.Success += _feed.ShowSuccess;
            if (_water != null)
            {
                _water.Success += _feed.ShowSuccess;
            }
            if (_strandedShips != null)
            {
                _strandedShips.Success += _feed.ShowSuccess;
            }
            if (_crewTransfer != null)
            {
                _crewTransfer.Success += _feed.ShowSuccess;
            }
        }

        void OnDisable()
        {
            _population.Success -= _feed.ShowSuccess;
            _combat.Success -= _feed.ShowSuccess;
            _rewards.Success -= _feed.ShowSuccess;
            _mining.Success -= _feed.ShowSuccess;
            if (_water != null)
            {
                _water.Success -= _feed.ShowSuccess;
            }
            if (_strandedShips != null)
            {
                _strandedShips.Success -= _feed.ShowSuccess;
            }
            if (_crewTransfer != null)
            {
                _crewTransfer.Success -= _feed.ShowSuccess;
            }
        }
    }
}
