using System.Collections.Generic;
using NUnit.Framework;

namespace LastFleet.Hud.Tests
{
    public class SquadAgreementTests
    {
        static readonly object Belt = new object();
        static readonly object Moon = new object();

        [Test]
        public void ASquadActingAsOne_StaysTogether()
        {
            List<SquadMemberState> members = new List<SquadMemberState>
            {
                new SquadMemberState(Belt, 2, RosterAlertKind.None),
                new SquadMemberState(Belt, 2, RosterAlertKind.None)
            };

            Assert.IsFalse(SquadAgreement.IsSplit(members));
        }

        [Test]
        public void AnotherPlace_AnotherTask_OrAnAlert_SplitsTheSquad()
        {
            Assert.IsTrue(SquadAgreement.IsSplit(new List<SquadMemberState>
            {
                new SquadMemberState(Belt, 2, RosterAlertKind.None),
                new SquadMemberState(Moon, 2, RosterAlertKind.None)
            }), "place");
            Assert.IsTrue(SquadAgreement.IsSplit(new List<SquadMemberState>
            {
                new SquadMemberState(Belt, 2, RosterAlertKind.None),
                new SquadMemberState(Belt, 3, RosterAlertKind.None)
            }), "task");
            Assert.IsTrue(SquadAgreement.IsSplit(new List<SquadMemberState>
            {
                new SquadMemberState(Belt, 2, RosterAlertKind.None),
                new SquadMemberState(Belt, 2, RosterAlertKind.UnderAttack)
            }), "alert");
        }

        [Test]
        public void ASingleShipWithAnAlert_CountsAsSplit_SoItsRowNamesTheShip()
        {
            Assert.IsTrue(SquadAgreement.IsSplit(new List<SquadMemberState> { new SquadMemberState(Belt, 2, RosterAlertKind.LowTank) }));
        }

        [Test]
        public void AnEmptySquad_IsNotSplit()
        {
            Assert.IsFalse(SquadAgreement.IsSplit(new List<SquadMemberState>()));
        }
    }
}
