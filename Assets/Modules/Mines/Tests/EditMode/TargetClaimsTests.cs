using LastFleet.Mines;
using NUnit.Framework;

namespace LastFleet.Mines.Tests
{
    public class TargetClaimsTests
    {
        [Test]
        public void ClaimedTarget_CannotBeTakenByAnotherMine()
        {
            TargetClaims<string, object> claims = new TargetClaims<string, object>();
            object first = new object();
            object second = new object();

            Assert.IsTrue(claims.TryClaim("pronin", first));
            Assert.IsFalse(claims.TryClaim("pronin", second));
            Assert.IsTrue(claims.TryClaim("pronin", first), "The holder keeps its own claim.");
        }

        [Test]
        public void NewClaim_ReleasesTheOldTarget()
        {
            TargetClaims<string, object> claims = new TargetClaims<string, object>();
            object mine = new object();
            claims.TryClaim("a", mine);

            claims.TryClaim("b", mine);

            Assert.IsFalse(claims.IsClaimed("a"));
            Assert.IsTrue(claims.IsClaimed("b"));
            Assert.AreEqual(1, claims.Count);
        }

        [Test]
        public void ReleasedTarget_IsFreeForTheNextMine()
        {
            TargetClaims<string, object> claims = new TargetClaims<string, object>();
            object first = new object();
            object second = new object();
            claims.TryClaim("pronin", first);

            claims.Release(first);

            Assert.IsTrue(claims.TryClaim("pronin", second));
        }

        [Test]
        public void ReleaseTarget_FreesItsMine()
        {
            TargetClaims<string, object> claims = new TargetClaims<string, object>();
            object mine = new object();
            claims.TryClaim("pronin", mine);

            claims.ReleaseTarget("pronin");

            Assert.AreEqual(0, claims.Count);
            Assert.IsTrue(claims.TryClaim("other", mine));
        }
    }
}
