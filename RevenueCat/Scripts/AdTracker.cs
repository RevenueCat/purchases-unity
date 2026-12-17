namespace RevenueCat
{
    public class AdTracker
    {
        public class MediatorName
        {
            public string Value { get; }

            public MediatorName(string value)
            {
                Value = value;
            }

            public static readonly MediatorName AdMob = new MediatorName("AdMob");
            public static readonly MediatorName AppLovin = new MediatorName("AppLovin");

            public override bool Equals(object obj) => obj is MediatorName other && other.Value == Value;
            public override int GetHashCode() => Value?.GetHashCode() ?? 0;
            public static bool operator ==(MediatorName a, MediatorName b) => Equals(a, b);
            public static bool operator !=(MediatorName a, MediatorName b) => !Equals(a, b);
        }

        public class Format
        {
            public string Value { get; }

            public Format(string value)
            {
                Value = value;
            }

            public static readonly Format Banner = new Format("banner");
            public static readonly Format Interstitial = new Format("interstitial");
            public static readonly Format Rewarded = new Format("rewarded");
            public static readonly Format RewardedInterstitial = new Format("rewarded_interstitial");
            public static readonly Format Native = new Format("native");
            public static readonly Format AppOpen = new Format("app_open");
            public static readonly Format Other = new Format("other");

            public override bool Equals(object obj) => obj is Format other && other.Value == Value;
            public override int GetHashCode() => Value?.GetHashCode() ?? 0;
            public static bool operator ==(Format a, Format b) => Equals(a, b);
            public static bool operator !=(Format a, Format b) => !Equals(a, b);
        }

        public class Precision
        {
            public string Value { get; }

            public Precision(string value)
            {
                Value = value;
            }

            public static readonly Precision Exact = new Precision("exact");
            public static readonly Precision PublisherDefined = new Precision("publisher_defined");
            public static readonly Precision Estimated = new Precision("estimated");
            public static readonly Precision Unknown = new Precision("unknown");

            public override bool Equals(object obj) => obj is Precision other && other.Value == Value;
            public override int GetHashCode() => Value?.GetHashCode() ?? 0;
            public static bool operator ==(Precision a, Precision b) => Equals(a, b);
            public static bool operator !=(Precision a, Precision b) => !Equals(a, b);
        }

        /// <summary>
        /// Identifies how an ad event was captured.
        /// Official RevenueCat ad-network adapters set this value automatically.
        /// When creating and tracking ad event data directly, leave it unset.
        /// </summary>
        internal sealed class CaptureMethod
        {
            internal string Value { get; }

            private CaptureMethod(string value)
            {
                Value = value;
            }

            internal static readonly CaptureMethod UnityAdMobAdapter = new CaptureMethod("unity_admob_adapter");

            public override bool Equals(object obj) => obj is CaptureMethod other && other.Value == Value;
            public override int GetHashCode() => Value?.GetHashCode() ?? 0;
            public static bool operator ==(CaptureMethod a, CaptureMethod b) => Equals(a, b);
            public static bool operator !=(CaptureMethod a, CaptureMethod b) => !Equals(a, b);
        }

        private readonly IPurchasesWrapper _wrapper;

        internal AdTracker(IPurchasesWrapper wrapper)
        {
            _wrapper = wrapper;
        }

        /// <summary>
        /// Whether the SDK records new ad events. Requires Purchases to be configured on native platforms.
        /// On iOS versions earlier than 15, reads return false and writes have no effect.
        /// </summary>
        /// <exception cref="System.InvalidOperationException">Purchases has not been configured on a native platform.</exception>
        public bool IsEnabled
        {
            get => (_wrapper as IAdTrackingWrapper)?.IsAdTrackingEnabled ?? false;
            set
            {
                if (_wrapper is IAdTrackingWrapper wrapper)
                {
                    wrapper.IsAdTrackingEnabled = value;
                }
            }
        }

        public void TrackAdDisplayed(AdDisplayedData data) => _wrapper.TrackAdDisplayed(data);
        public void TrackAdOpened(AdOpenedData data) => _wrapper.TrackAdOpened(data);
        public void TrackAdRevenue(AdRevenueData data) => _wrapper.TrackAdRevenue(data);
        public void TrackAdLoaded(AdLoadedData data) => _wrapper.TrackAdLoaded(data);
        public void TrackAdFailedToLoad(AdFailedToLoadData data) => _wrapper.TrackAdFailedToLoad(data);
        public void TrackAdRewardEarnedUnverified(AdRewardEarnedUnverifiedData data) => _wrapper.TrackAdRewardEarnedUnverified(data);
        public void TrackRewardedAdPromptShown(AdRewardPromptShownData data) => _wrapper.TrackRewardedAdPromptShown(data);
        public void TrackRewardedAdPromptAccepted(AdRewardPromptAcceptedData data) => _wrapper.TrackRewardedAdPromptAccepted(data);
    }
}
