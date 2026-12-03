using System;
using NUnit.Framework;

namespace LastFleet.Hud.Tests
{
    public class FeedTimelineTests
    {
        static FeedTimeline Create()
        {
            return new FeedTimeline(3, 6f, 0.5f);
        }

        [Test]
        public void TheNewestEntry_ComesFirst()
        {
            FeedTimeline feed = Create();
            feed.Add("first", FeedEntryKind.Info);
            feed.Add("second", FeedEntryKind.Success);

            Assert.AreEqual("second", feed.Entries[0].Message);
            Assert.AreEqual(FeedEntryKind.Success, feed.Entries[0].Kind);
        }

        [Test]
        public void AFullFeed_PushesOutTheOldestEntry()
        {
            FeedTimeline feed = Create();
            feed.Add("1", FeedEntryKind.Info);
            feed.Add("2", FeedEntryKind.Info);
            feed.Add("3", FeedEntryKind.Info);
            feed.Add("4", FeedEntryKind.Info);

            Assert.AreEqual(3, feed.Entries.Count);
            Assert.AreEqual("2", feed.Entries[2].Message);
        }

        [Test]
        public void AnEntry_LeavesAfterItsDisplayTime()
        {
            FeedTimeline feed = Create();
            feed.Add("old", FeedEntryKind.Info);
            feed.Advance(3f);
            feed.Add("new", FeedEntryKind.Info);
            int version = feed.Version;

            feed.Advance(3f);

            Assert.AreEqual(1, feed.Entries.Count);
            Assert.AreEqual("new", feed.Entries[0].Message);
            Assert.AreNotEqual(version, feed.Version);
        }

        [Test]
        public void AnEntry_FadesInAndOut()
        {
            FeedTimeline feed = Create();
            FeedEntry entry = feed.Add("message", FeedEntryKind.Info);

            Assert.AreEqual(0f, feed.OpacityOf(entry), 0.001f);
            feed.Advance(0.25f);
            Assert.AreEqual(0.5f, feed.OpacityOf(entry), 0.001f);
            feed.Advance(3f);
            Assert.AreEqual(1f, feed.OpacityOf(entry), 0.001f);
            feed.Advance(2.5f);
            Assert.AreEqual(0.5f, feed.OpacityOf(entry), 0.001f);
        }

        [Test]
        public void InvalidSettingsAndMessages_AreRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new FeedTimeline(0, 6f, 0.5f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new FeedTimeline(3, 0.5f, 0.5f));
            Assert.Throws<ArgumentException>(() => Create().Add(string.Empty, FeedEntryKind.Info));
            Assert.Throws<ArgumentException>(() => Create().Add("message", FeedEntryKind.Info, null, () => { }));
        }

        [Test]
        public void AnEntryWithAnAction_KeepsItsButton_AndCanBeTakenOff()
        {
            FeedTimeline feed = Create();
            bool chosen = false;
            FeedEntry plain = feed.Add("plain", FeedEntryKind.Info);
            FeedEntry withAction = feed.Add("revealed", FeedEntryKind.Info, "View", () => chosen = true);
            int version = feed.Version;

            Assert.IsFalse(plain.HasAction);
            Assert.IsTrue(withAction.HasAction);
            Assert.AreEqual("View", withAction.ActionLabel);
            withAction.OnChosen();
            feed.Remove(withAction);

            Assert.IsTrue(chosen);
            CollectionAssert.AreEqual(new[] { plain }, feed.Entries);
            Assert.Greater(feed.Version, version);
        }
    }
}
