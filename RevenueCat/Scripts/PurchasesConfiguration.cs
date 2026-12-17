using System;

public partial class Purchases
{
    /// <summary>
    /// Class used to configure the SDK programmatically.
    /// Create a configuration builder, set its properties, then call `Build` to obtain the configuration.
    /// Lastly, call Purchases.Configure and with the obtained PurchasesConfiguration object.
    /// </summary>
    ///
    /// <example>
    /// For example:
    /// <code>
    /// Purchases.PurchasesConfiguration.Builder builder = Purchases.PurchasesConfiguration.Builder.Init("api_key");
    /// Purchases.PurchasesConfiguration purchasesConfiguration =
    ///     builder
    ///         .SetAppUserId(appUserId)
    ///         .Build();
    /// purchases.Configure(purchasesConfiguration);
    /// </code>
    /// </example>
    ///
    public class PurchasesConfiguration
    {
        public readonly string ApiKey;
        public readonly string AppUserId;
        public readonly bool ObserverMode;
        public readonly PurchasesAreCompletedBy PurchasesAreCompletedBy;
        public readonly string UserDefaultsSuiteName;
        public readonly bool UseAmazon;
        public readonly DangerousSettings DangerousSettings;
        public readonly StoreKitVersion StoreKitVersion;
        public readonly bool ShouldShowInAppMessagesAutomatically;
        public readonly EntitlementVerificationMode EntitlementVerificationMode;
        public readonly bool PendingTransactionsForPrepaidPlansEnabled;
        public readonly bool DiagnosticsEnabled;
        /// <summary>Whether recording new ad events starts enabled.</summary>
        public readonly bool AdTrackingEnabled;
        [Obsolete("Deprecated, use DeviceIdentifierCollectionMode instead.")]
        public readonly bool AutomaticDeviceIdentifierCollectionEnabled;
        internal readonly bool? ConfiguredAutomaticDeviceIdentifierCollectionEnabled;
        public readonly DeviceIdentifierCollectionMode DeviceIdentifierCollectionMode;
        public readonly string PreferredUILocaleOverride;
        /// <remarks>Experimental: this API is unstable and may change in a future release.</remarks>
        public readonly bool UseExternalPurchaseCustomLinks;
        /// <remarks>Experimental: this API is unstable and may change in a future release.</remarks>
        public readonly bool EnableExternalPurchasesInSimulator;

        private PurchasesConfiguration(string apiKey, string appUserId, PurchasesAreCompletedBy purchasesAreCompletedBy, string userDefaultsSuiteName,
            bool useAmazon, DangerousSettings dangerousSettings, StoreKitVersion storeKitVersion, bool shouldShowInAppMessagesAutomatically,
            EntitlementVerificationMode entitlementVerificationMode, bool pendingTransactionsForPrepaidPlansEnabled, bool diagnosticsEnabled,
            bool? automaticDeviceIdentifierCollectionEnabled, DeviceIdentifierCollectionMode deviceIdentifierCollectionMode,
            string preferredUILocaleOverride, bool useExternalPurchaseCustomLinks, bool enableExternalPurchasesInSimulator,
            bool adTrackingEnabled)
        {
            ApiKey = apiKey;
            AppUserId = appUserId;
            PurchasesAreCompletedBy = purchasesAreCompletedBy;
            UserDefaultsSuiteName = userDefaultsSuiteName;
            UseAmazon = useAmazon;
            DangerousSettings = dangerousSettings;
            StoreKitVersion = storeKitVersion;
            ShouldShowInAppMessagesAutomatically = shouldShowInAppMessagesAutomatically;
            EntitlementVerificationMode = entitlementVerificationMode;
            PendingTransactionsForPrepaidPlansEnabled = pendingTransactionsForPrepaidPlansEnabled;
            DiagnosticsEnabled = diagnosticsEnabled;
            AdTrackingEnabled = adTrackingEnabled;
#pragma warning disable CS0618
            AutomaticDeviceIdentifierCollectionEnabled = deviceIdentifierCollectionMode != null
                ? deviceIdentifierCollectionMode == DeviceIdentifierCollectionMode.Automatic
                : automaticDeviceIdentifierCollectionEnabled ?? true;
#pragma warning restore CS0618
            ConfiguredAutomaticDeviceIdentifierCollectionEnabled = automaticDeviceIdentifierCollectionEnabled;
            DeviceIdentifierCollectionMode = deviceIdentifierCollectionMode;
            PreferredUILocaleOverride = preferredUILocaleOverride;
            UseExternalPurchaseCustomLinks = useExternalPurchaseCustomLinks;
            EnableExternalPurchasesInSimulator = enableExternalPurchasesInSimulator;
        }

        /// <summary>
        /// Use this object to create a PurchasesConfiguration object that can be used to configure
        /// the SDK programmatically.
        /// Create a configuration builder, set its properties, then call `Build` to obtain the configuration.
        /// Lastly, call Purchases.Configure and with the obtained PurchasesConfiguration object.
        /// </summary>
        ///
        /// <example>
        /// For example:
        /// <code>
        /// Purchases.PurchasesConfiguration.Builder builder = Purchases.PurchasesConfiguration.Builder.Init("api_key");
        /// Purchases.PurchasesConfiguration purchasesConfiguration =
        ///     builder
        ///         .SetAppUserId(appUserId)
        ///         .Build();
        /// purchases.Configure(purchasesConfiguration);
        /// </code>
        /// </example>
        ///
        public class Builder
        {
            private readonly string _apiKey;
            private string _appUserId;
            private PurchasesAreCompletedBy _purchasesAreCompletedBy;
            private string _userDefaultsSuiteName;
            private bool _useAmazon;
            private DangerousSettings _dangerousSettings;
            private StoreKitVersion _storeKitVersion = StoreKitVersion.Default;
            private bool _shouldShowInAppMessagesAutomatically = true;
            private EntitlementVerificationMode _entitlementVerificationMode = EntitlementVerificationMode.Informational;
            private bool _pendingTransactionsForPrepaidPlansEnabled;
            private bool _diagnosticsEnabled;
            private bool _adTrackingEnabled = true;
            private bool? _automaticDeviceIdentifierCollectionEnabled;
            private DeviceIdentifierCollectionMode _deviceIdentifierCollectionMode;
            private string _preferredUILocaleOverride;
            private bool _useExternalPurchaseCustomLinks;
            private bool _enableExternalPurchasesInSimulator = true;

            private Builder(string apiKey)
            {
                _apiKey = apiKey;
            }

            public static Builder Init(string apiKey)
            {
                return new Builder(apiKey);
            }

            public PurchasesConfiguration Build()
            {
                _dangerousSettings = _dangerousSettings ?? new DangerousSettings(true);
                return new PurchasesConfiguration(_apiKey, _appUserId, _purchasesAreCompletedBy, _userDefaultsSuiteName,
                    _useAmazon, _dangerousSettings, _storeKitVersion, _shouldShowInAppMessagesAutomatically,
                    _entitlementVerificationMode, _pendingTransactionsForPrepaidPlansEnabled, _diagnosticsEnabled,
                    _automaticDeviceIdentifierCollectionEnabled, _deviceIdentifierCollectionMode, _preferredUILocaleOverride,
                    _useExternalPurchaseCustomLinks, _enableExternalPurchasesInSimulator, _adTrackingEnabled);
            }

            /// <summary>
            /// Sets whether recording new ad events starts enabled. Defaults to true.
            /// Use <see cref="RevenueCat.AdTracker.IsEnabled"/> to change it after configuration.
            /// </summary>
            public Builder SetAdTrackingEnabled(bool adTrackingEnabled)
            {
                _adTrackingEnabled = adTrackingEnabled;
                return this;
            }

            public Builder SetAppUserId(string appUserId)
            {
                _appUserId = appUserId;
                return this;
            }

            public Builder SetPurchasesAreCompletedBy(PurchasesAreCompletedBy purchasesAreCompletedBy, StoreKitVersion storeKitVersion)
            {
                _purchasesAreCompletedBy = purchasesAreCompletedBy;
                _storeKitVersion = storeKitVersion;
                return this;
            }

            public Builder SetUserDefaultsSuiteName(string userDefaultsSuiteName)
            {
                _userDefaultsSuiteName = userDefaultsSuiteName;
                return this;
            }

            public Builder SetUseAmazon(bool useAmazon)
            {
                _useAmazon = useAmazon;
                return this;
            }

            public Builder SetDangerousSettings(DangerousSettings dangerousSettings)
            {
                _dangerousSettings = dangerousSettings;
                return this;
            }

            public Builder SetStoreKitVersion(StoreKitVersion storeKitVersion)
            {
                _storeKitVersion = storeKitVersion;
                return this;
            }

            public Builder SetShouldShowInAppMessagesAutomatically(bool shouldShowInAppMessagesAutomatically)
            {
                _shouldShowInAppMessagesAutomatically = shouldShowInAppMessagesAutomatically;
                return this;
            }

            public Builder SetEntitlementVerificationMode(EntitlementVerificationMode entitlementVerificationMode)
            {
                _entitlementVerificationMode = entitlementVerificationMode;
                return this;
            }

            public Builder SetPendingTransactionsForPrepaidPlansEnabled(bool pendingTransactionsForPrepaidPlansEnabled)
            {
                _pendingTransactionsForPrepaidPlansEnabled = pendingTransactionsForPrepaidPlansEnabled;
                return this;
            }

            /// <summary>
            /// Enabling diagnostics will send some performance and debugging information from the SDK to RevenueCat servers.
            /// No personal identifiable information is collected. Disabled by default.
            /// </summary>
            public Builder SetDiagnosticsEnabled(bool diagnosticsEnabled)
            {
                _diagnosticsEnabled = diagnosticsEnabled;
                return this;
            }

            /// <summary>
            /// Allows collection of device identifiers when setting an attribution network ID (e.g. SetAdjustID),
            /// as required by some attribution networks. Identifiers are only collected if the user has not limited
            /// ad tracking on their device. Enabled by default.
            /// </summary>
            [Obsolete("Deprecated, use SetDeviceIdentifierCollectionMode instead.")]
            public Builder SetAutomaticDeviceIdentifierCollectionEnabled(bool automaticDeviceIdentifierCollectionEnabled)
            {
                _automaticDeviceIdentifierCollectionEnabled = automaticDeviceIdentifierCollectionEnabled;
                return this;
            }

            /// <summary>
            /// Sets which device identifiers the SDK collects and sends on its own. Takes precedence over
            /// <see cref="SetAutomaticDeviceIdentifierCollectionEnabled"/>. Defaults to
            /// <see cref="Purchases.DeviceIdentifierCollectionMode.Automatic"/>.
            /// </summary>
            public Builder SetDeviceIdentifierCollectionMode(DeviceIdentifierCollectionMode deviceIdentifierCollectionMode)
            {
                _deviceIdentifierCollectionMode = deviceIdentifierCollectionMode;
                return this;
            }

            /// <summary>
            /// Sets a preferred UI locale override (e.g. "de_DE") used by RevenueCat UI components like Paywalls,
            /// instead of the device locale.
            /// </summary>
            public Builder SetPreferredUILocaleOverride(string preferredUILocaleOverride)
            {
                _preferredUILocaleOverride = preferredUILocaleOverride;
                return this;
            }

            /// <summary>
            /// iOS-only, will be ignored for Android.
            /// Whether a web purchase button that opens its link in the external browser goes through Apple's
            /// external purchase custom link flow: the customer is shown Apple's disclosure notice, and the
            /// purchase is reported to Apple.
            /// Disabled by default. Enabling it requires the app to carry Apple's external purchase link
            /// entitlement, otherwise no purchase can be made outside the App Store.
            /// </summary>
            /// <remarks>Experimental: this API is unstable and may change in a future release.</remarks>
            public Builder SetUseExternalPurchaseCustomLinks(bool useExternalPurchaseCustomLinks)
            {
                _useExternalPurchaseCustomLinks = useExternalPurchaseCustomLinks;
                return this;
            }

            /// <summary>
            /// iOS-only, will be ignored for Android.
            /// Whether the simulator offers external purchases in any storefront. When disabled, the simulator
            /// behaves as a device does for a customer who is not eligible.
            /// Enabled by default. Has no effect on a physical device, nor while
            /// <see cref="SetUseExternalPurchaseCustomLinks"/> is disabled.
            /// </summary>
            /// <remarks>Experimental: this API is unstable and may change in a future release.</remarks>
            public Builder SetEnableExternalPurchasesInSimulator(bool enableExternalPurchasesInSimulator)
            {
                _enableExternalPurchasesInSimulator = enableExternalPurchasesInSimulator;
                return this;
            }

        }

#pragma warning disable CS0618
        public override string ToString()
        {
            return
                $"{nameof(ApiKey)}: {ApiKey}\n" +
                $"{nameof(AppUserId)}: {AppUserId}\n" +
                $"{nameof(PurchasesAreCompletedBy)}: {PurchasesAreCompletedBy}\n" +
                $"{nameof(UserDefaultsSuiteName)}: {UserDefaultsSuiteName}\n" +
                $"{nameof(UseAmazon)}: {UseAmazon}\n" +
                $"{nameof(DangerousSettings)}: {DangerousSettings}\n" +
                $"{nameof(StoreKitVersion)}: {StoreKitVersion}\n" +
                $"{nameof(ShouldShowInAppMessagesAutomatically)}: {ShouldShowInAppMessagesAutomatically}\n" +
                $"{nameof(EntitlementVerificationMode)}: {EntitlementVerificationMode}\n" +
                $"{nameof(PendingTransactionsForPrepaidPlansEnabled)}: {PendingTransactionsForPrepaidPlansEnabled}\n" +
                $"{nameof(DiagnosticsEnabled)}: {DiagnosticsEnabled}\n" +
                $"{nameof(AutomaticDeviceIdentifierCollectionEnabled)}: {AutomaticDeviceIdentifierCollectionEnabled}\n" +
                $"{nameof(DeviceIdentifierCollectionMode)}: {DeviceIdentifierCollectionMode}\n" +
                $"{nameof(PreferredUILocaleOverride)}: {PreferredUILocaleOverride}\n" +
                $"{nameof(UseExternalPurchaseCustomLinks)}: {UseExternalPurchaseCustomLinks}\n" +
                $"{nameof(EnableExternalPurchasesInSimulator)}: {EnableExternalPurchasesInSimulator}\n";
        }
#pragma warning restore CS0618
    }
}
