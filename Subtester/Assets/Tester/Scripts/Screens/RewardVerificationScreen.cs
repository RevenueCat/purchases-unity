using GoogleMobileAds.Api;
using UnityEngine.UIElements;

namespace RevenueCat.Tester.Screens
{
    // Demonstrates the rewarded-ad reward-verification primitives end to end against a
    // Google test ad unit:
    //   1. Load a rewarded ad and use its response id as the impression id.
    //   2. GenerateRewardVerificationToken -> forward CustomData + AppUserID to AdMob's
    //      server-side verification options.
    //   3. Show the ad; once the user earns it, PollRewardVerification for the granted reward.
    public class RewardVerificationScreen : ScreenBase
    {
        // Google's official test rewarded ad units. Always fill with a test ad and
        // are safe to commit. Swap for your own AdMob unit (with its SSV URL pointed at
        // RevenueCat) to grant a real reward.
#if UNITY_ANDROID
        private const string AdUnitId = "ca-app-pub-3940256099942544/5224354917";
#elif UNITY_IPHONE
        private const string AdUnitId = "ca-app-pub-3940256099942544/1712485313";
#else
        private const string AdUnitId = "unused";
#endif

        private const string Placement = "reward_verification";

        private RewardedAd _rewardedAd;
        private Purchases.RewardVerificationToken _token;
        private TextField _adUnitField;
        private string _loadedAdUnitId;

        private Label _statusLabel;
        private Label _impressionIdLabel;
        private Label _resultLabel;
        private Button _showButton;

        public RewardVerificationScreen(Purchases purchases, LogConsole console, string defaultAdUnitId = null)
            : base(purchases, console)
        {
            if (!string.IsNullOrEmpty(defaultAdUnitId)) _adUnitField.value = defaultAdUnitId;
        }

        protected override void Build()
        {
            BuildConfiguredRewards();

            AddSectionHeader("Rewarded Ad Verification");

            _statusLabel = AddInfoLabel("Initializing Mobile Ads...");
            _impressionIdLabel = AddInfoLabel();
            _resultLabel = AddInfoLabel();

            AddButton("Load Rewarded Ad", LoadAd);
            _showButton = AddButton("Show Ad", ShowAd);
            _showButton.SetEnabled(false);

            MobileAds.Initialize(_ => SetStatus("Mobile Ads ready. Load an ad."));
        }

        private void BuildConfiguredRewards()
        {
            AddSectionHeader("Configured Rewards");
            AddInfoLabel("Enter a rewarded ad-unit ID configured in RevenueCat. " +
                         "This ID is also used when loading an ad below.");
            _adUnitField = AddTextField("Ad Unit ID", "Enter the exact ad-unit ID", AdUnitId);
            var rewardsLabel = AddInfoLabel();
            Button fetchButton = null;
            fetchButton = AddButton("Get Configured Rewards", () =>
            {
                var adUnitId = _adUnitField.value;
                if (string.IsNullOrEmpty(adUnitId))
                {
                    rewardsLabel.text = "Enter an ad-unit ID first.";
                    return;
                }

                fetchButton.SetEnabled(false);
                rewardsLabel.text = $"Loading rewards for {adUnitId}...";
                Log(rewardsLabel.text);
                Purchases.GetAdRewards(adUnitId, (rewards, error) =>
                {
                    fetchButton.SetEnabled(true);
                    if (error != null)
                    {
                        rewardsLabel.text = $"Failed to get rewards for {adUnitId}: {error}";
                        LogError(error);
                        return;
                    }

                    string description;
                    if (rewards == null)
                    {
                        description = "Configuration unavailable or malformed.";
                    }
                    else if (rewards.Reward == null)
                    {
                        description = "No reward configured.";
                    }
                    else
                    {
                        description = $"Primary: {DescribeReward(rewards.Reward)}";
                        for (var i = 0; i < rewards.MoreRewards.Count; i++)
                        {
                            description += $"\nAdditional {i + 1}: {DescribeReward(rewards.MoreRewards[i])}";
                        }
                    }

                    rewardsLabel.text = $"Ad unit: {adUnitId}\n{description}";
                    Log(rewardsLabel.text);
                });
            });
        }

        private static string DescribeReward(Purchases.AdRewardConfiguration reward)
        {
            switch (reward)
            {
                case Purchases.AdRewardConfiguration.VirtualCurrency virtualCurrency:
                    return $"{virtualCurrency.Amount} {virtualCurrency.Code}";
                case Purchases.AdRewardConfiguration.Entitlement entitlement:
                    return $"entitlement \"{entitlement.Identifier}\" for {entitlement.Duration}";
                default:
                    return "unsupported reward";
            }
        }

        private void LoadAd()
        {
            var adUnitId = _adUnitField.value;
            if (string.IsNullOrEmpty(adUnitId))
            {
                SetStatus("Enter an ad-unit ID first.");
                return;
            }

            _rewardedAd?.Destroy();
            _rewardedAd = null;
            _showButton.SetEnabled(false);
            _resultLabel.text = "";
            _impressionIdLabel.text = "";
            SetStatus("Loading ad...");

            RewardedAd.Load(adUnitId, new AdRequest(), (ad, error) =>
            {
                if (error != null || ad == null)
                {
                    SetStatus($"Failed to load ad: {error?.GetMessage()}");
                    return;
                }

                // 1. Use the loaded ad's response id as the impression id, then generate a
                //    verification token for it.
                var impressionId = ad.GetResponseInfo().GetResponseId();
                _impressionIdLabel.text = $"impressionId: {impressionId}";

                Purchases.GenerateRewardVerificationToken(impressionId, (token, tokenError) =>
                {
                    if (tokenError != null)
                    {
                        LogError(tokenError);
                        SetStatus("Failed to generate verification token.");
                        return;
                    }

                    _token = token;
                    _rewardedAd = ad;
                    _loadedAdUnitId = adUnitId;

                    // 2. Wire RevenueCat verification into AdMob's server-side verification.
                    ad.SetServerSideVerificationOptions(new ServerSideVerificationOptions
                    {
                        CustomData = token.CustomData,
                        UserId = token.AppUserID
                    });

                    ad.OnAdFullScreenContentClosed += LoadAd;

                    _showButton.SetEnabled(true);
                    SetStatus("Ad ready.");
                    Purchases.AdTracker.TrackRewardedAdPromptShown(
                        new AdRewardPromptShownData(AdTracker.MediatorName.AdMob, adUnitId, Placement));
                });
            });
        }

        private void ShowAd()
        {
            var ad = _rewardedAd;
            var token = _token;
            if (ad == null || token == null || !ad.CanShowAd()) return;

            _rewardedAd = null;
            _showButton.SetEnabled(false);
            Purchases.AdTracker.TrackRewardedAdPromptAccepted(
                new AdRewardPromptAcceptedData(AdTracker.MediatorName.AdMob, _loadedAdUnitId, Placement));

            ad.Show(_ =>
            {
                // 3. The ad was watched. AdMob fires its SSV callback to RevenueCat; poll until
                //    verification reaches a terminal state.
                SetStatus("Verifying reward...");
                Purchases.PollRewardVerification(token.ClientTransactionId, (result, error) =>
                {
                    if (error != null)
                    {
                        LogError(error);
                        SetStatus("Polling failed.");
                        return;
                    }

                    SetStatus("Done.");
                    Log(result.ToString());
                    if (result.Failed || result.Reward == null)
                    {
                        _resultLabel.text = "❌ verification failed";
                        return;
                    }

                    var more = result.MoreRewards.Count == 0 ? "" : $" (+{result.MoreRewards.Count} more)";
                    _resultLabel.text = $"✅ {DescribeReward(result.Reward)}{more}";
                });
            });
        }

        private static string DescribeReward(Purchases.VerifiedReward reward)
        {
            switch (reward)
            {
                case Purchases.VerifiedReward.VirtualCurrency virtualCurrency:
                    return $"+{virtualCurrency.Amount} {virtualCurrency.Code}";
                case Purchases.VerifiedReward.Entitlement entitlement:
                    return $"entitlement \"{entitlement.Identifier}\"";
                case Purchases.VerifiedReward.NoReward _:
                    return "no reward";
                default:
                    return "unsupported reward";
            }
        }

        private void SetStatus(string message)
        {
            _statusLabel.text = message;
            Log(message);
        }
    }
}
