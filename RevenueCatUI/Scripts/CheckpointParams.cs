using RevenueCatUI.Internal;
using System.Collections.Generic;

namespace RevenueCatUI
{
    /// <summary>Experimental, invite-only. How the SDK presents the flow selected by a checkpoint.</summary>
    [System.Obsolete(CheckpointsApi.ExperimentalMessage)]
    public enum FlowPresentationMode
    {
        Default,
        ModalFullScreen,
        ModalSheet
    }

    /// <summary>Per-call options for the experimental, invite-only checkpoints API. It may change or be removed in any release.</summary>
    [System.Obsolete(CheckpointsApi.ExperimentalMessage)]
    public class CheckpointParams
    {
        /// <summary>Values used in targeting rules and in the presented paywall.</summary>
        public Dictionary<string, CustomVariableValue> CustomVariables { get; }

        /// <summary>How the SDK presents the selected flow.</summary>
        public FlowPresentationMode PresentationMode { get; }

        /// <summary>
        /// Presents the selected offering with app-owned UI. Null uses the presenter set with
        /// <see cref="Checkpoints.SetPaywallPresenter"/> when the checkpoint is called. If neither is set, the SDK presents the paywall.
        /// </summary>
        public CheckpointPaywallPresenter PaywallPresenter { get; }

        // Preserve the constructor signature used by precompiled Unity plugins.
        public CheckpointParams(Dictionary<string, CustomVariableValue> customVariables,
            FlowPresentationMode presentationMode) : this(customVariables, presentationMode, null) { }

        public CheckpointParams(Dictionary<string, CustomVariableValue> customVariables = null,
            FlowPresentationMode presentationMode = FlowPresentationMode.Default,
            CheckpointPaywallPresenter paywallPresenter = null)
        {
            CustomVariables = customVariables;
            PresentationMode = presentationMode;
            PaywallPresenter = paywallPresenter;
        }

        internal string CustomVariablesToJsonString() =>
            new PaywallOptions(customVariables: CustomVariables).CustomVariablesToJsonString();

        internal string NativePresentationMode
        {
            get
            {
                switch (PresentationMode)
                {
                    case FlowPresentationMode.ModalFullScreen: return "MODAL_FULL_SCREEN";
                    case FlowPresentationMode.ModalSheet: return "MODAL_SHEET";
                    default: return "DEFAULT";
                }
            }
        }
    }
}
