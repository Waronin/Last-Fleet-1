using System.Collections.Generic;
using LastFleet.Localization;
using LastFleet.Quests;
using LastFleet.Shared.Text;
using UnityEngine;

namespace LastFleet.Hud
{
    /// <summary>
    /// What the quest window says about the chosen entry: for a chain its current step, what to do, where, and
    /// the live status such as a countdown; for the station deliveries every accepted request. Texts are resolved
    /// in the current language, one string per line.
    /// </summary>
    public sealed class QuestDetailLines
    {
        readonly QuestDirector _quests;
        readonly StationRequestBoard _requests;

        public QuestDetailLines(QuestDirector quests, StationRequestBoard requests)
        {
            _quests = quests;
            _requests = requests;
        }

        public void DescribeChain(QuestChain chain, List<string> lines)
        {
            lines.Clear();
            if (chain.State == QuestChainState.Completed)
            {
                lines.Add(Resolve(QuestTexts.LogCompleted.Format(("chain", chain.Definition.Title))));
                return;
            }
            if (chain.State == QuestChainState.Failed)
            {
                lines.Add(Resolve(QuestTexts.LogFailed.Format(("chain", chain.Definition.Title))));
                return;
            }

            QuestStepDefinition step = chain.CurrentStep;
            lines.Add(Resolve(HudTexts.QuestDetailStep.Format(("step", chain.StepNumber), ("count", chain.StepCount), ("title", step.Title))));
            lines.Add(Resolve(step.Objective));
            if (chain.IsPlaced)
            {
                lines.Add(Resolve(_quests.IsFleetIn(chain.StepSystemIndex)
                    ? QuestTexts.LogHere
                    : QuestTexts.LogSystem.Format(("system", GameText.Verbatim(_quests.SystemName(chain.StepSystemIndex))))));
            }
            string zone = _quests.MarkedZoneName(chain);
            if (zone != null)
            {
                lines.Add(Resolve(QuestTexts.LogZone.Format(("zone", GameText.Verbatim(zone)))));
            }
            if (!step.IsPlayable)
            {
                lines.Add(Resolve(QuestTexts.LogNotPlayable));
                return;
            }
            GameText status = _quests.StatusOf(chain);
            if (status != null)
            {
                lines.Add(Resolve(status));
            }
        }

        /// <summary>Accepted deliveries: which station, what it wants against what the fleet has, and what it pays.</summary>
        public void DescribeRequests(List<string> lines)
        {
            lines.Clear();
            if (_requests == null)
            {
                return;
            }
            foreach (StationRequestEntry entry in _requests.Accepted)
            {
                SupplyRequest request = entry.Request;
                lines.Add(Resolve(QuestTexts.LogRequest.Format(("station", entry.Station.Name),
                    ("wanted", SupplyRequestContact.WantedText(request)), ("reward", SupplyRequestContact.RewardText(request)),
                    ("stock", Mathf.FloorToInt(_requests.StockOf(request.Wanted))))));
            }
        }

        static string Resolve(GameText text)
        {
            return GameTextResolver.Resolve(text);
        }
    }
}
