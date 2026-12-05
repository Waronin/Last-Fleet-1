using System.Collections.Generic;
using LastFleet.Quests;
using LastFleet.Shared.Text;
using NUnit.Framework;

namespace LastFleet.Hud.Tests
{
    public sealed class QuestProgressWatcherTests
    {
        static readonly GameTextKey Text = new GameTextKey("Test", "text");

        readonly List<QuestChain> _changed = new List<QuestChain>();

        [Test]
        public void ANewChainCountsAsChangedOnce()
        {
            QuestProgressWatcher watcher = new QuestProgressWatcher();
            QuestChain chain = PlacedChain(QuestFailure.RetryStep, QuestFailure.RetryStep);

            watcher.Observe(new[] { chain }, _changed);
            Assert.That(_changed, Is.EqualTo(new[] { chain }));

            watcher.Observe(new[] { chain }, _changed);
            Assert.That(_changed, Is.Empty);
        }

        [Test]
        public void TheNextStepARetryAndTheEndAreChanges()
        {
            QuestProgressWatcher watcher = new QuestProgressWatcher();
            QuestChain chain = PlacedChain(QuestFailure.RetryStep, QuestFailure.RetryStep);
            QuestChain[] chains = { chain };
            watcher.Observe(chains, _changed);

            chain.FailStep();
            watcher.Observe(chains, _changed);
            Assert.That(_changed, Is.EqualTo(chains), "A retry");

            chain.CompleteStep();
            chain.PlaceCurrentStep(3);
            watcher.Observe(chains, _changed);
            Assert.That(_changed, Is.EqualTo(chains), "The next step");

            chain.CompleteStep();
            watcher.Observe(chains, _changed);
            Assert.That(chain.State, Is.EqualTo(QuestChainState.Completed));
            Assert.That(_changed, Is.EqualTo(chains), "The chain finished");
        }

        [Test]
        public void OnlyTheChainThatMovedIsReported()
        {
            QuestProgressWatcher watcher = new QuestProgressWatcher();
            QuestChain still = PlacedChain(QuestFailure.RetryStep);
            QuestChain moving = PlacedChain(QuestFailure.EndsChain);
            QuestChain[] chains = { still, moving };
            watcher.Observe(chains, _changed);

            moving.FailStep();
            watcher.Observe(chains, _changed);

            Assert.That(_changed, Is.EqualTo(new[] { moving }));
        }

        [Test]
        public void AChainOfANewRunIsNewEvenAfterTheOldOnesAreGone()
        {
            QuestProgressWatcher watcher = new QuestProgressWatcher();
            QuestChain old = PlacedChain(QuestFailure.RetryStep);
            watcher.Observe(new[] { old }, _changed);

            watcher.Observe(new QuestChain[0], _changed);
            Assert.That(_changed, Is.Empty);

            watcher.Observe(new[] { old }, _changed);
            Assert.That(_changed, Is.EqualTo(new[] { old }), "A forgotten chain counts as new again.");
        }

        static QuestChain PlacedChain(params QuestFailure[] failures)
        {
            QuestStepDefinition[] steps = new QuestStepDefinition[failures.Length];
            for (int i = 0; i < failures.Length; i++)
            {
                steps[i] = new QuestStepDefinition(Text, Text, failures[i], null);
            }
            QuestChain chain = new QuestChain(new QuestChainDefinition("test", Text, steps));
            chain.PlaceCurrentStep(0);
            return chain;
        }
    }
}
