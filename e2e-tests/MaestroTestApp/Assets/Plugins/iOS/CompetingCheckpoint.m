#import <Foundation/Foundation.h>
@import PurchasesHybridCommonUI;

extern void UnitySendMessage(const char *, const char *, const char *);

// The iOS SDK silently finishes a blocked call. When it releases the callback captures,
// the probe can report whether a presenter, error handler or passed callback actually ran.
@interface MaestroCompetingCheckpoint : NSObject
@property(nonatomic, copy) NSString *callId;
@property(nonatomic, copy) NSString *outcome;
@end

@implementation MaestroCompetingCheckpoint
- (void)dealloc {
    NSString *callId = self.callId;
    NSString *outcome = self.outcome ?: @"blocked";
    dispatch_async(dispatch_get_main_queue(), ^{
        if (@available(iOS 15.0, *)) {
            [CheckpointProxy detachCheckpointWithCallId:callId activePaywallRequestId:nil];
        }
        UnitySendMessage("Purchases", "OnCompetingCheckpointFinished", outcome.UTF8String);
    });
}
@end

void StartCompetingCheckpoint(const char *identifier) {
    if (@available(iOS 15.0, *)) {
        MaestroCompetingCheckpoint *probe = [MaestroCompetingCheckpoint new];
        probe.callId = NSUUID.UUID.UUIDString;
        [CheckpointProxy presentWithIdentifier:[NSString stringWithUTF8String:identifier]
                                        callId:probe.callId
                               customVariables:nil
                              presentationMode:nil
                                      onPassed:^(NSDictionary *result) { probe.outcome = @"passed"; }
                                       onError:^(NSString *code, NSString *message) { probe.outcome = @"error"; }
                onPaywallPresentationRequested:^(NSString *requestId, NSDictionary *params) {
                    probe.outcome = @"presented";
                    [CheckpointProxy completePaywallPresentationWithRequestId:requestId result:@"NAVIGATED_BACK"];
                }
                        onErrorDialogRequested:^(NSString *requestId, NSDictionary *error) {
                    probe.outcome = @"error";
                    [CheckpointProxy resolveErrorDialogWithRequestId:requestId outcome:@{@"type": @"suppress"}];
                }];
    }
}
