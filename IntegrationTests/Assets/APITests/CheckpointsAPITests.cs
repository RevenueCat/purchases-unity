using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using RevenueCatUI;
using UnityEngine;

namespace DefaultNamespace
{
    public class CheckpointsAPITests : MonoBehaviour
    {
        private void CheckpointAPI()
        {
            var parameters = new CheckpointParams(
                customVariables: new Dictionary<string, CustomVariableValue> { { "source", CustomVariableValue.String("unity") } },
                presentationMode: FlowPresentationMode.ModalSheet);
            Dictionary<string, CustomVariableValue> variables = parameters.CustomVariables;
            FlowPresentationMode mode = parameters.PresentationMode;
            Action detach = Checkpoints.Checkpoint("upgrade", result =>
            {
                Purchases.CustomerInfo customer = result.Customer;
                bool hasEntitlement = result.HasEntitlement("premium");
                FlowResult flow = result.Flow;
                if (flow == null) return;
                IReadOnlyList<ObtainedEntitlement> entitlements = flow.ObtainedEntitlements;
                IReadOnlyList<ObtainedProduct> products = flow.ObtainedProducts;
                foreach (var entitlement in entitlements) { Purchases.EntitlementInfo info = entitlement.EntitlementInfo; }
                foreach (var product in products) { Purchases.StoreProduct info = product.Product; }
            }, parameters);
            detach();
            Action detachDefault = Checkpoints.Checkpoint("upgrade", result => { });
            detachDefault();

            CheckpointPaywallPresenter presenter = presentation =>
            {
                string identifier = presentation.CheckpointIdentifier;
                IReadOnlyDictionary<string, CustomVariableValue> customVariables = presentation.CustomVariables;
                FlowPresentationMode presentationMode = presentation.PresentationMode;
                Purchases.Offering offering = presentation.Offering;
                return Task.FromResult(PaywallPresentationResult.Continued);
            };
            Checkpoints.SetPaywallPresenter(presenter);
            Checkpoints.SetPaywallPresenter(null);
            var presenterParameters = new CheckpointParams(paywallPresenter: presenter);
            CheckpointPaywallPresenter paywallPresenter = presenterParameters.PaywallPresenter;

            CheckpointErrorDialogFactory factory = async (CheckpointError error) =>
            {
                CheckpointErrorKind kind = error.Kind;
                switch (kind)
                {
                    case CheckpointErrorKind.Unknown:
                    case CheckpointErrorKind.FlowCouldNotBeShown:
                    case CheckpointErrorKind.FlowActionFailed:
                    case CheckpointErrorKind.FlowResultSyncFailed:
                        break;
                }
                int code = error.Code;
                string message = error.Message;
                var dialog = new CheckpointErrorDialog(message: "Try again", primaryButtonTitle: "OK");
                string dialogMessage = dialog.Message;
                string primaryButtonTitle = dialog.PrimaryButtonTitle;
                await Task.Yield();
                CheckpointErrorDialogOutcome useDefault = CheckpointErrorDialogOutcome.UseDefault();
                CheckpointErrorDialogOutcome suppress = CheckpointErrorDialogOutcome.Suppress();
                return CheckpointErrorDialogOutcome.Show(dialog);
            };
            Checkpoints.SetErrorDialogFactory(factory);
            Checkpoints.SetErrorDialogFactory(null);
            var factoryParameters = new CheckpointParams(errorDialogFactory: factory);
            CheckpointErrorDialogFactory errorDialogFactory = factoryParameters.ErrorDialogFactory;
        }
    }
}
