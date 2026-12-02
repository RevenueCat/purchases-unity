#pragma warning disable CS0618 // Checkpoints are experimental on purpose.
using System;
using System.Linq;
using System.Threading.Tasks;
using RevenueCatUI;

namespace RevenueCat.Tester.Screens
{
    internal class CheckpointPaywallScreen : ScreenBase
    {
        // Let a tab switch finish detaching the screen before the presenter removes its UI.
        private readonly TaskCompletionSource<PaywallPresentationResult> _dismissed =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public CheckpointPaywallScreen(Purchases purchases, LogConsole console) : base(purchases, console) { }

        protected override void Build()
        {
            AddSectionHeader("App-owned checkpoint paywall");
        }

        public Task<PaywallPresentationResult> Present(PaywallPresentationParams parameters, Action detachOwner)
        {
            var offering = parameters.Offering;
            AddInfoLabel($"Checkpoint: {parameters.CheckpointIdentifier} ({parameters.PresentationMode})");
            AddInfoLabel($"Offering: {offering.Identifier}");
            if (parameters.CustomVariables.Count > 0)
                AddInfoLabel(string.Join(", ", parameters.CustomVariables.Select(entry => $"{entry.Key} = {entry.Value}")));
            Log($"Presenting checkpoint offering: {offering.Identifier}");

            foreach (var package in offering.AvailablePackages)
            {
                AddInfoLabel($"{package.Identifier} · {package.StoreProduct.Identifier}");
                AddButton($"Buy package ({package.StoreProduct.PriceString})", () => BuyPackage(package));
            }
            if (offering.AvailablePackages.Count == 0)
                AddInfoLabel("This offering has no packages.");

            var ownerStatus = AddInfoLabel("Owner attached · Presenter task pending");
            var detach = AddSecondaryButton("Detach checkpoint owner", detachOwner);
            detach.clicked += () =>
            {
                detach.SetEnabled(false);
                ownerStatus.text = "Owner detached · Presenter task pending";
                Log(ownerStatus.text);
            };
            AddButtonRow(("Continued", () => Dismiss(PaywallPresentationResult.Continued)),
                ("Closed", () => Dismiss(PaywallPresentationResult.Closed)));
            AddSecondaryButton("NavigatedBack", () => Dismiss(PaywallPresentationResult.NavigatedBack));
            return _dismissed.Task;
        }

        private void BuyPackage(Purchases.Package package)
        {
            Content.SetEnabled(false);
            Log($"Purchasing {package.StoreProduct.Identifier}...");
            try
            {
                Purchases.PurchasePackage(package, result =>
                {
                    if (_dismissed.Task.IsCompleted) return;
                    Content.SetEnabled(true);
                    if (result.UserCancelled)
                        Log("Purchase cancelled");
                    else if (result.Error != null)
                        LogError(result.Error);
                    else
                        LogSuccess($"Purchased {result.ProductIdentifier}. Choose how to dismiss the paywall.");
                });
            }
            catch (Exception error)
            {
                Content.SetEnabled(true);
                LogError(error.Message);
            }
        }

        public void Dismiss(PaywallPresentationResult result) => _dismissed.TrySetResult(result);
    }
}
