using LastFleet.RunEnd;
using NUnit.Framework;

namespace LastFleet.Hud.Tests
{
    public sealed class RunEndScreenTextTests
    {
        [Test]
        public void ImprovementOrRecord_IsBetter()
        {
            Assert.That(RunEndScreenText.ToneOf(new RunLineComparison(3, true, false)), Is.EqualTo(RunLineTone.Better));
            Assert.That(RunEndScreenText.ToneOf(new RunLineComparison(-2, true, false)), Is.EqualTo(RunLineTone.Better),
                "Fewer losses are an improvement");
            Assert.That(RunEndScreenText.ToneOf(new RunLineComparison(0, false, true)), Is.EqualTo(RunLineTone.Better));
        }

        [Test]
        public void ChangeWithoutImprovement_IsWorse()
        {
            Assert.That(RunEndScreenText.ToneOf(new RunLineComparison(-4, false, false)), Is.EqualTo(RunLineTone.Worse));
            Assert.That(RunEndScreenText.ToneOf(new RunLineComparison(2, false, false)), Is.EqualTo(RunLineTone.Worse),
                "More losses are worse");
        }

        [Test]
        public void NoChangeOrNoEarlierRun_IsUnchanged()
        {
            Assert.That(RunEndScreenText.ToneOf(new RunLineComparison(0, false, false)), Is.EqualTo(RunLineTone.Unchanged));
            Assert.That(RunEndScreenText.ToneOf(new RunLineComparison(null, false, false)), Is.EqualTo(RunLineTone.Unchanged));
        }
    }
}
