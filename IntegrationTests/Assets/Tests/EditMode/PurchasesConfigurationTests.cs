using NUnit.Framework;

namespace RevenueCat.Tests
{
    public class PurchasesConfigurationTests
    {
        [Test]
        public void BuildUsesBuilderDefaults()
        {
            var configuration = Purchases.PurchasesConfiguration.Builder
                .Init("test_api_key")
                .Build();

            Assert.That(configuration.ApiKey, Is.EqualTo("test_api_key"));
            Assert.That(configuration.AppUserId, Is.Null);
            Assert.That(configuration.PurchasesAreCompletedBy, Is.EqualTo(Purchases.PurchasesAreCompletedBy.RevenueCat));
            Assert.That(configuration.UserDefaultsSuiteName, Is.Null);
            Assert.That(configuration.UseAmazon, Is.False);
            Assert.That(configuration.DangerousSettings.AutoSyncPurchases, Is.True);
            Assert.That(configuration.StoreKitVersion, Is.EqualTo(Purchases.StoreKitVersion.Default));
            Assert.That(configuration.ShouldShowInAppMessagesAutomatically, Is.True);
            Assert.That(configuration.EntitlementVerificationMode,
                Is.EqualTo(Purchases.EntitlementVerificationMode.Informational));
            Assert.That(configuration.PendingTransactionsForPrepaidPlansEnabled, Is.False);
            Assert.That(configuration.DiagnosticsEnabled, Is.False);
            Assert.That(configuration.AdTrackingEnabled, Is.True);
            Assert.That(configuration.AutomaticDeviceIdentifierCollectionEnabled, Is.True);
            Assert.That(configuration.ConfiguredAutomaticDeviceIdentifierCollectionEnabled, Is.Null);
            Assert.That(configuration.DeviceIdentifierCollectionMode, Is.Null);
            Assert.That(configuration.PreferredUILocaleOverride, Is.Null);
            Assert.That(configuration.UseExternalPurchaseCustomLinks, Is.False);
            Assert.That(configuration.EnableExternalPurchasesInSimulator, Is.True);
        }

        [Test]
        public void BuildUsesConfiguredValues()
        {
            var dangerousSettings = new Purchases.DangerousSettings(false);

            var configuration = Purchases.PurchasesConfiguration.Builder
                .Init("test_api_key")
                .SetAppUserId("app_user_id")
                .SetPurchasesAreCompletedBy(Purchases.PurchasesAreCompletedBy.MyApp, Purchases.StoreKitVersion.StoreKit2)
                .SetUserDefaultsSuiteName("suite_name")
                .SetUseAmazon(true)
                .SetDangerousSettings(dangerousSettings)
                .SetShouldShowInAppMessagesAutomatically(true)
                .SetEntitlementVerificationMode(Purchases.EntitlementVerificationMode.Informational)
                .SetPendingTransactionsForPrepaidPlansEnabled(true)
                .SetDiagnosticsEnabled(true)
                .SetAdTrackingEnabled(false)
                .SetAutomaticDeviceIdentifierCollectionEnabled(false)
                .SetDeviceIdentifierCollectionMode(Purchases.DeviceIdentifierCollectionMode.ManualOnly)
                .SetPreferredUILocaleOverride("de_DE")
                .SetUseExternalPurchaseCustomLinks(true)
                .SetEnableExternalPurchasesInSimulator(false)
                .Build();

            Assert.That(configuration.AppUserId, Is.EqualTo("app_user_id"));
            Assert.That(configuration.PurchasesAreCompletedBy, Is.EqualTo(Purchases.PurchasesAreCompletedBy.MyApp));
            Assert.That(configuration.StoreKitVersion, Is.EqualTo(Purchases.StoreKitVersion.StoreKit2));
            Assert.That(configuration.UserDefaultsSuiteName, Is.EqualTo("suite_name"));
            Assert.That(configuration.UseAmazon, Is.True);
            Assert.That(configuration.DangerousSettings, Is.SameAs(dangerousSettings));
            Assert.That(configuration.ShouldShowInAppMessagesAutomatically, Is.True);
            Assert.That(configuration.EntitlementVerificationMode, Is.EqualTo(Purchases.EntitlementVerificationMode.Informational));
            Assert.That(configuration.PendingTransactionsForPrepaidPlansEnabled, Is.True);
            Assert.That(configuration.DiagnosticsEnabled, Is.True);
            Assert.That(configuration.AdTrackingEnabled, Is.False);
            Assert.That(configuration.AutomaticDeviceIdentifierCollectionEnabled, Is.False);
            Assert.That(configuration.ConfiguredAutomaticDeviceIdentifierCollectionEnabled, Is.False);
            Assert.That(configuration.DeviceIdentifierCollectionMode,
                Is.SameAs(Purchases.DeviceIdentifierCollectionMode.ManualOnly));
            Assert.That(configuration.PreferredUILocaleOverride, Is.EqualTo("de_DE"));
            Assert.That(configuration.UseExternalPurchaseCustomLinks, Is.True);
            Assert.That(configuration.EnableExternalPurchasesInSimulator, Is.False);
        }

        [Test]
        public void AutomaticDeviceIdentifierCollectionEnabledFollowsDeviceIdentifierCollectionMode()
        {
            var functional = Purchases.PurchasesConfiguration.Builder.Init("test_api_key")
                .SetDeviceIdentifierCollectionMode(Purchases.DeviceIdentifierCollectionMode.Functional)
                .Build();
            var automatic = Purchases.PurchasesConfiguration.Builder.Init("test_api_key")
                .SetAutomaticDeviceIdentifierCollectionEnabled(false)
                .SetDeviceIdentifierCollectionMode(Purchases.DeviceIdentifierCollectionMode.Automatic)
                .Build();

            Assert.That(functional.AutomaticDeviceIdentifierCollectionEnabled, Is.False);
            Assert.That(automatic.AutomaticDeviceIdentifierCollectionEnabled, Is.True);
        }

        [Test]
        public void DeviceIdentifierCollectionModesCarryWireNames()
        {
            Assert.That(Purchases.DeviceIdentifierCollectionMode.Automatic.Value, Is.EqualTo("AUTOMATIC"));
            Assert.That(Purchases.DeviceIdentifierCollectionMode.Functional.Value, Is.EqualTo("FUNCTIONAL"));
            Assert.That(Purchases.DeviceIdentifierCollectionMode.ManualOnly.Value, Is.EqualTo("MANUAL_ONLY"));
        }

        [Test]
        public void BuildRestoresDefaultDangerousSettingsWhenSetToNull()
        {
            var configuration = Purchases.PurchasesConfiguration.Builder
                .Init("test_api_key")
                .SetDangerousSettings(null)
                .Build();

            Assert.That(configuration.DangerousSettings, Is.Not.Null);
            Assert.That(configuration.DangerousSettings.AutoSyncPurchases, Is.True);
        }
    }
}
