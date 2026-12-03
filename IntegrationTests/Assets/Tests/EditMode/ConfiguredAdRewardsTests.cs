using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using RevenueCat.SimpleJSON;
using UnityEngine;

namespace RevenueCat.Tests
{
    public class ConfiguredAdRewardsTests
    {
        [Test]
        public void MapsPrimaryAndOrderedAdditionalRewardsFromHybridCommon()
        {
            // Matches the Hybrid Common 20.11.0 mapper using Android 11.4.1's
            // ConfiguredAdRewards(rewards) constructor and its derived primary/extras.
            var result = LoadReleasedFixture("configured-ad-rewards.json");

            var currency = (Purchases.AdRewardConfiguration.VirtualCurrency)result.Reward;
            Assert.That(currency.Code, Is.EqualTo("coins"));
            Assert.That(currency.Amount, Is.EqualTo(10));
            Assert.That(result.MoreRewards, Has.Count.EqualTo(3));
            var entitlement = (Purchases.AdRewardConfiguration.Entitlement)result.MoreRewards[0];
            Assert.That(entitlement.Identifier, Is.EqualTo("pro"));
            Assert.That(entitlement.Duration, Is.EqualTo(TimeSpan.FromMinutes(30)));
            Assert.That(result.MoreRewards[1], Is.SameAs(Purchases.AdRewardConfiguration.Unsupported.Instance));
            Assert.That(result.MoreRewards[2], Is.TypeOf<Purchases.AdRewardConfiguration.VirtualCurrency>());
        }

        [Test]
        public void EmptyNativeRewardsListMapsToResolvedAbsence()
        {
            var result = LoadReleasedFixture("configured-ad-rewards-none.json");

            Assert.That(result, Is.SameAs(Purchases.ConfiguredAdRewards.NoConfiguredReward));
            Assert.That(result.Reward, Is.Null);
            Assert.That(result.MoreRewards, Is.Empty);
        }

        [Test]
        public void NullNativeResultRemainsUnavailable()
        {
            Assert.That(Map("null"), Is.Null);
            Assert.That(Purchases.ConfiguredAdRewards.FromJson(null), Is.Null);
        }

        [Test]
        public void FutureRewardTypesRemainUnsupported()
        {
            var result = Purchases.AdRewardConfiguration.FromJson(
                JSONNode.Parse("{\"type\":\"future_reward\",\"newField\":true}"));

            Assert.That(result, Is.SameAs(Purchases.AdRewardConfiguration.Unsupported.Instance));
        }

        [Test]
        public void CurrencyAmountHandlesUnitysIntBoundary()
        {
            var reward = new JSONObject();
            reward["type"] = "virtual_currency";
            reward["code"] = "coins";
            reward["amount"] = new JSONNumber(int.MaxValue);

            var supported = Purchases.AdRewardConfiguration.FromJson(reward);
            Assert.That(((Purchases.AdRewardConfiguration.VirtualCurrency)supported).Amount, Is.EqualTo(int.MaxValue));

            reward["amount"] = new JSONNumber(2147483648d);
            Assert.That(Purchases.AdRewardConfiguration.FromJson(reward),
                Is.SameAs(Purchases.AdRewardConfiguration.Unsupported.Instance));
        }

        [TestCase(1.5d, 15000000L)]
        [TestCase(0.00025d, 2500L)]
        [TestCase(922337203680d, 9223372036800000000L)]
        public void EntitlementDurationRetainsTickPrecision(double seconds, long expectedTicks)
        {
            var result = Purchases.AdRewardConfiguration.FromJson(EntitlementPayload(seconds));

            Assert.That(((Purchases.AdRewardConfiguration.Entitlement)result).Duration.Ticks,
                Is.EqualTo(expectedTicks));
        }

        [Test]
        public void NativeEntitlementDurationOutsideTimeSpanRangeRemainsUnsupported()
        {
            var result = Purchases.AdRewardConfiguration.FromJson(EntitlementPayload(922337203686d));

            Assert.That(result, Is.SameAs(Purchases.AdRewardConfiguration.Unsupported.Instance));
        }

        [Test]
        public void AdditionalRewardsCannotBeMutated()
        {
            var result = Purchases.ConfiguredAdRewards.NoConfiguredReward;

            Assert.Throws<NotSupportedException>(() =>
                ((IList<Purchases.AdRewardConfiguration>)result.MoreRewards)
                .Add(Purchases.AdRewardConfiguration.Unsupported.Instance));
            Assert.That(result.MoreRewards, Is.Empty);
        }

        private static Purchases.ConfiguredAdRewards Map(string json) =>
            Purchases.ConfiguredAdRewards.FromJson(JSONNode.Parse(json));

        private static JSONNode EntitlementPayload(double seconds)
        {
            var reward = new JSONObject();
            reward["type"] = "entitlement";
            reward["identifier"] = "pro";
            reward["durationSeconds"] = new JSONNumber(seconds);
            return reward;
        }

        private static Purchases.ConfiguredAdRewards LoadReleasedFixture(string filename) =>
            Map(File.ReadAllText(Path.Combine(Application.dataPath, "Tests", "EditMode", "JsonModelFixtures", filename)));
    }
}
