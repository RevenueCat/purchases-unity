using System;
using RevenueCatUI.Internal;

namespace RevenueCatUI
{
    /// <summary>Checkpoints configured in the RevenueCat dashboard.</summary>
    /// <remarks>Experimental: this API is unstable and may change in a future release.</remarks>
    public static class Checkpoints
    {
        /// <summary>
        /// Calls onPassed once, on the Unity main thread, only when the app can continue past
        /// the checkpoint. It is not called when the user backs out, a blocking error occurs,
        /// or another checkpoint owns presentation. By default, the SDK shows its native error dialog.
        /// Customize error handling with <see cref="SetErrorDialogFactory"/> or
        /// <see cref="CheckpointParams.ErrorDialogFactory"/>.
        /// A checkpoint that cannot start (for example, Purchases is not configured or iOS is older
        /// than 15) logs an error and does not call onPassed.
        /// When the checkpoint presents a paywall, the SDK calls onPassed only after the presentation ends
        /// and the native SDK synchronizes purchases. A purchase alone does not pass the checkpoint.
        /// Must be called from the Unity main thread. Requires iOS 15+ or Android, outside the Editor.
        /// </summary>
        /// <remarks>Experimental: this API is unstable and may change in a future release.</remarks>
        /// <example>
        /// <code>
        /// private Action detachCheckpoint;
        ///
        /// void Upgrade()
        /// {
        ///     detachCheckpoint?.Invoke();
        ///     detachCheckpoint = Checkpoints.Checkpoint("upgrade", result =>
        ///     {
        ///         // Continue the app here. result.Customer has the latest customer info.
        ///         // result.Flow, when present, has ObtainedEntitlements and ObtainedProducts.
        ///     }, new CheckpointParams(
        ///         customVariables: new Dictionary&lt;string, CustomVariableValue&gt;
        ///         {
        ///             { "level", CustomVariableValue.Number(42) }
        ///         },
        ///         presentationMode: FlowPresentationMode.ModalSheet));
        /// }
        ///
        /// void OnDestroy() => detachCheckpoint?.Invoke();
        /// </code>
        /// </example>
        /// <returns>
        /// A function that detaches the callback. Call it when its owning screen is destroyed,
        /// including calls that never pass. Detaching does not dismiss a flow already on screen:
        /// an app-owned paywall that is already presented must still be dismissed and completed.
        /// </returns>
        public static Action Checkpoint(string identifier, Action<CheckpointResult> onPassed,
            CheckpointParams parameters = null)
        {
            if (string.IsNullOrEmpty(identifier)) throw new ArgumentException("A checkpoint identifier is required.", nameof(identifier));
            if (onPassed == null) throw new ArgumentNullException(nameof(onPassed));

#if (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
            return CheckpointBridge.Start(identifier, onPassed, parameters ?? new CheckpointParams());
#else
            throw new PlatformNotSupportedException("Checkpoints require a native iOS or Android build.");
#endif
        }

        /// <summary>
        /// Sets the presenter used by later checkpoint calls that don't set
        /// <see cref="CheckpointParams.PaywallPresenter"/>. Each call captures the presenter set when it starts.
        /// Pass null to go back to the SDK's presenter.
        /// </summary>
        /// <remarks>Experimental: this API is unstable and may change in a future release.</remarks>
        /// <example>
        /// <code>
        /// Checkpoints.SetPaywallPresenter(async parameters =>
        /// {
        ///     var result = await paywallScreen.ShowAsync(parameters.Offering);
        ///     await paywallScreen.DismissAsync();
        ///     return result;
        /// });
        /// </code>
        /// </example>
        public static void SetPaywallPresenter(CheckpointPaywallPresenter presenter)
        {
            CheckpointBridge.PaywallPresenter = presenter;
        }

        /// <summary>
        /// Registers or replaces the app-wide factory for future explicit checkpoint calls.
        /// Pass null to clear it. Each call captures its selected factory when it starts.
        /// A per-call <see cref="CheckpointParams.ErrorDialogFactory"/> takes precedence.
        /// Call from the Unity main thread.
        /// </summary>
        /// <remarks>Experimental: this API is unstable and may change in a future release.</remarks>
        public static void SetErrorDialogFactory(CheckpointErrorDialogFactory factory)
        {
            CheckpointBridge.ErrorDialogFactory = factory;
        }
    }
}
