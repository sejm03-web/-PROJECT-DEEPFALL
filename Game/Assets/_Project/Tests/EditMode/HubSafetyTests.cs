using Deepfall.Core;
using Deepfall.Items;
using Deepfall.Net;
using Deepfall.UI;
using NUnit.Framework;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Nothing used by accident in the hub, the nearest server, and armour shown as it is (0.17.16).</summary>
    public sealed class HubSafetyTests
    {
        [TearDown]
        public void Down() => SafeGround.Leave();

        [Test]
        public void NothingIsUsedInTheHubOutsideABout()
        {
            Assert.That(SafeGround.Refuses("no"), Is.False, "below");
            bool bout = false;
            int said = 0;
            SafeGround.Enter(() => bout, _ => said++);
            Assert.That(SafeGround.Refuses("no"), Is.True);
            Assert.That(SafeGround.Refuses("no"), Is.True);
            Assert.That(said, Is.EqualTo(1), "said once, not with every click");
            bout = true;
            Assert.That(SafeGround.Refuses("no"), Is.False);
            bout = false;
            SafeGround.Leave();
            Assert.That(SafeGround.Here, Is.False);
        }

        [Test]
        public void TheQuickestServerIsChosen()
        {
            Assert.That(CoopRegion.Best(new[] { ("us-east4", 90, 0f), ("europe-west2", 14, 0f), ("asia-east1", 210, 0f) }), Is.EqualTo(("europe-west2", 14)));
            Assert.That(CoopRegion.Best(new[] { ("europe-west2", 14, 0.4f), ("europe-west4", 22, 0f) }).id, Is.EqualTo("europe-west4"), "a server that loses messages is worse");
            Assert.That(CoopRegion.Best(new (string, int, float)[0]).id, Is.Null);
        }

        [Test]
        public void WithoutMeasurementsTheTimeZoneDecides()
        {
            string[] ids = { "asia-southeast1", "us-central1", "us-east4", "europe-west4", "europe-west2", "australia-southeast1" };
            Assert.That(CoopRegion.Nearest(ids, 0f), Is.EqualTo("europe-west2"));
            Assert.That(CoopRegion.Nearest(ids, 1f), Is.EqualTo("europe-west4"));
            Assert.That(CoopRegion.Nearest(ids, -5f), Is.EqualTo("us-east4"));
            Assert.That(CoopRegion.Nearest(ids, 12f), Is.EqualTo("australia-southeast1"));
            Assert.That(CoopRegion.Nearest(new string[0], 0f), Is.Null);
        }

        [Test]
        public void TheOthersAreToldTheServer()
        {
            CoopRegion.Hear("europe-west2|20");
            Assert.That(CoopRegion.Words(false, 55), Is.EqualTo("Server: London. The host is 20 ms from it, and you about 35 ms."));
            Assert.That(CoopRegion.Words(true, 0), Is.EqualTo("Server: London. You are 20 ms from it."));
            CoopRegion.Hear(null);
            Assert.That(CoopRegion.Words(false, 55), Is.Null);
        }

        [Test]
        public void TheTooltipShowsTheProtectionYouGet()
        {
            var plate = ScriptableObject.CreateInstance<ItemDefinition>();
            plate.displayName = "Plate";
            plate.protection = 0.2f;
            string Shown(ItemStack stack) => string.Join("|", ItemTooltipText.For(stack, null).Stats);
            Assert.That(Shown(new ItemStack(plate)), Does.Contain("20%"));
            Assert.That(Shown(new ItemStack(plate) { Reinforced = 2 }), Does.Contain("30%"));
            Assert.That(Shown(new ItemStack(plate) { Condition = 0f }), Does.Contain("0%").And.Not.Contain("20%"));
            Object.DestroyImmediate(plate);
        }
    }
}
