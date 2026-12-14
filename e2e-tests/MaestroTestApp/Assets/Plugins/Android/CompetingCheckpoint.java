package com.revenuecat.accessibility;

import com.revenuecat.purchases.Purchases;
import com.revenuecat.purchases.ui.revenuecatui.checkpoints.CheckpointParams;
import com.revenuecat.purchases.ui.revenuecatui.checkpoints.CheckpointRun;
import com.revenuecat.purchases.ui.revenuecatui.checkpoints.CheckpointsExtensionsKt;
import com.revenuecat.purchases.ui.revenuecatui.checkpoints.CheckpointsManager;
import com.revenuecat.purchases.ui.revenuecatui.checkpoints.ErrorDialogFactory;
import com.revenuecat.purchases.ui.revenuecatui.checkpoints.PaywallPresenter;
import com.unity3d.player.UnityPlayer;

import kotlin.ResultKt;
import kotlin.coroutines.Continuation;
import kotlin.coroutines.CoroutineContext;
import kotlin.coroutines.EmptyCoroutineContext;
import kotlin.coroutines.intrinsics.IntrinsicsKt;

// The public callback is silent on contention. The test player uses the native manager's
// completed run to distinguish a blocked call from a presenter that hasn't been invoked yet.
public final class CompetingCheckpoint implements Continuation<CheckpointRun> {
    private boolean presented;

    public static void start(String identifier) {
        UnityPlayer.currentActivity.runOnUiThread(() -> new CompetingCheckpoint().run(identifier));
    }

    private void run(String identifier) {
        Purchases purchases = Purchases.getSharedInstance();
        CheckpointParams params = new CheckpointParams.Builder()
            .setPaywallPresenter((presentation, completion) -> {
                presented = true;
                completion.complete(PaywallPresenter.Completion.Result.NavigatedBack.INSTANCE);
            })
            .setErrorDialogFactory((error, completion) ->
                completion.complete(ErrorDialogFactory.Outcome.Suppress.INSTANCE))
            .build();
        CheckpointsManager manager = CheckpointsExtensionsKt.getCheckpointsManager(purchases);
        Object result = manager.runCheckpoint(purchases, identifier, params, manager.new Invocation(null), this);
        if (result != IntrinsicsKt.getCOROUTINE_SUSPENDED()) resumeWith(result);
    }

    @Override public CoroutineContext getContext() {
        return EmptyCoroutineContext.INSTANCE;
    }

    @Override public void resumeWith(Object result) {
        String outcome = "error";
        try {
            ResultKt.throwOnFailure(result);
            CheckpointRun run = (CheckpointRun) result;
            if (run.getBlockedByPresentedFlow()) outcome = "blocked";
            else if (presented) outcome = "presented";
            run.getFinishPresentation().invoke();
        } finally {
            UnityPlayer.UnitySendMessage("Purchases", "OnCompetingCheckpointFinished", outcome);
        }
    }
}
