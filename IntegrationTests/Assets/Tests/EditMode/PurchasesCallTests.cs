using NUnit.Framework;
using RevenueCat.SimpleJSON;
using UnityEngine;

namespace RevenueCat.Tests
{
    public class PurchasesCallTests
    {
        private GameObject _gameObject;
        private Purchases _purchases;
        private PurchasesWrapperSpy _wrapper;

        [SetUp]
        public void SetUp()
        {
            _gameObject = new GameObject("RevenueCatTests");
            _purchases = _gameObject.AddComponent<Purchases>();
            _wrapper = new PurchasesWrapperSpy();
            _purchases.SetWrapper(_wrapper);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_gameObject);
        }

        [Test]
        public void ConfigureForwardsEveryConfigurationValue()
        {
            var configuration = Purchases.PurchasesConfiguration.Builder
                .Init("test_api_key")
                .SetAppUserId("app_user_id")
                .SetPurchasesAreCompletedBy(Purchases.PurchasesAreCompletedBy.MyApp,
                    Purchases.StoreKitVersion.StoreKit2)
                .SetUserDefaultsSuiteName("suite_name")
                .SetUseAmazon(true)
                .SetDangerousSettings(new Purchases.DangerousSettings(false))
                .SetShouldShowInAppMessagesAutomatically(true)
                .SetEntitlementVerificationMode(Purchases.EntitlementVerificationMode.Informational)
                .SetPendingTransactionsForPrepaidPlansEnabled(true)
                .SetDiagnosticsEnabled(true)
                .SetAutomaticDeviceIdentifierCollectionEnabled(false)
                .SetDeviceIdentifierCollectionMode(Purchases.DeviceIdentifierCollectionMode.Functional)
                .SetPreferredUILocaleOverride("de_DE")
                .SetUseExternalPurchaseCustomLinks(true)
                .SetEnableExternalPurchasesInSimulator(false)
                .Build();

            _purchases.Configure(configuration);

            var invocation = AssertOnlyInvocation(nameof(IPurchasesWrapper.Setup), 17);
            Assert.That(invocation.Arguments[0], Is.EqualTo(_gameObject.name));
            Assert.That(invocation.Arguments[1], Is.EqualTo("test_api_key"));
            Assert.That(invocation.Arguments[2], Is.EqualTo("app_user_id"));
            Assert.That(invocation.Arguments[3], Is.EqualTo(Purchases.PurchasesAreCompletedBy.MyApp));
            Assert.That(invocation.Arguments[4], Is.EqualTo(Purchases.StoreKitVersion.StoreKit2));
            Assert.That(invocation.Arguments[5], Is.EqualTo("suite_name"));
            Assert.That(invocation.Arguments[6], Is.True);
            var dangerousSettings = JSONNode.Parse((string)invocation.Arguments[7]);
            Assert.That(dangerousSettings["AutoSyncPurchases"].AsBool, Is.False);
            Assert.That(dangerousSettings.HasKey("UseWorkflows"), Is.False);
            Assert.That(invocation.Arguments[8], Is.True);
            Assert.That(invocation.Arguments[9], Is.EqualTo(Purchases.EntitlementVerificationMode.Informational));
            Assert.That(invocation.Arguments[10], Is.True);
            Assert.That(invocation.Arguments[11], Is.True);
            Assert.That(invocation.Arguments[12], Is.False);
            Assert.That(invocation.Arguments[13], Is.EqualTo("de_DE"));
            Assert.That(invocation.Arguments[14], Is.True);
            Assert.That(invocation.Arguments[15], Is.False);
            Assert.That(invocation.Arguments[16], Is.SameAs(Purchases.DeviceIdentifierCollectionMode.Functional));
        }

        [Test]
        public void InspectorConfigureForwardsPendingTransactionsForPrepaidPlansEnabled()
        {
            _purchases.pendingTransactionsForPrepaidPlansEnabled = true;

            _purchases.Configure((string)null);

            var invocation = AssertOnlyInvocation(nameof(IPurchasesWrapper.Setup), 17);
            Assert.That(invocation.Arguments[10], Is.True);
        }

        [Test]
        public void ConfigureForwardsRuntimeSetupDefaults()
        {
            var configuration = Purchases.PurchasesConfiguration.Builder
                .Init("test_api_key")
                .Build();

            _purchases.Configure(configuration);

            var invocation = AssertOnlyInvocation(nameof(IPurchasesWrapper.Setup), 17);
            Assert.That(invocation.Arguments[0], Is.EqualTo(_gameObject.name));
            Assert.That(invocation.Arguments[1], Is.EqualTo("test_api_key"));
            Assert.That(invocation.Arguments[2], Is.Null);
            Assert.That(invocation.Arguments[3], Is.EqualTo(Purchases.PurchasesAreCompletedBy.RevenueCat));
            Assert.That(invocation.Arguments[4], Is.EqualTo(Purchases.StoreKitVersion.Default));
            Assert.That(invocation.Arguments[5], Is.Null);
            Assert.That(invocation.Arguments[6], Is.False);
            var dangerousSettings = JSONNode.Parse((string)invocation.Arguments[7]);
            Assert.That(dangerousSettings["AutoSyncPurchases"].AsBool, Is.True);
            Assert.That(dangerousSettings.HasKey("UseWorkflows"), Is.False);
            Assert.That(invocation.Arguments[8], Is.True);
            Assert.That(invocation.Arguments[9],
                Is.EqualTo(Purchases.EntitlementVerificationMode.Informational));
            Assert.That(invocation.Arguments[10], Is.False);
            Assert.That(invocation.Arguments[11], Is.False);
            Assert.That(invocation.Arguments[12], Is.Null);
            Assert.That(invocation.Arguments[13], Is.Null);
            Assert.That(invocation.Arguments[14], Is.False);
            Assert.That(invocation.Arguments[15], Is.True);
            Assert.That(invocation.Arguments[16], Is.Null);
        }

        private PurchasesWrapperSpy.Invocation AssertOnlyInvocation(string method, int argumentCount)
        {
            Assert.That(_wrapper.Invocations, Has.Count.EqualTo(1));

            var invocation = _wrapper.Invocations[0];
            Assert.That(invocation.Method, Is.EqualTo(method));
            Assert.That(invocation.Arguments, Has.Length.EqualTo(argumentCount));
            return invocation;
        }
    }
}
