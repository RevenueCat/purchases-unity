#import <Foundation/Foundation.h>
#import <UIKit/UIKit.h>
@import RevenueCat;
@import PurchasesHybridCommonUI;

typedef void (*RCUIPaywallResultCallback)(const char *result);
typedef void (*RCUIPurchaseLogicPurchaseCallback)(const char *requestId, const char *packageJson);
typedef void (*RCUIPurchaseLogicRestoreCallback)(const char *requestId);
typedef void (*RCUIPaywallEventCallback)(const char *eventName, const char *payloadJson);
typedef void (*RCUICustomerCenterDismissedCallback)(void);
typedef void (*RCUICustomerCenterErrorCallback)(void);
typedef void (*RCUICustomerCenterEventCallback)(const char *eventName, const char *payload);
typedef void (*RCUICheckpointPassedCallback)(const char *callId, const char *resultJson);
typedef void (*RCUICheckpointErrorCallback)(const char *callId, const char *code, const char *message);
typedef void (*RCUICheckpointRequestCallback)(const char *callId, const char *requestId, const char *payloadJson);

static NSString *const kRCUIOptionRequiredEntitlementIdentifier = @"requiredEntitlementIdentifier";
static NSString *const kRCUIOptionOfferingIdentifier = @"offeringIdentifier";
static NSString *const kRCUIOptionDisplayCloseButton = @"displayCloseButton";
static NSString *const kRCUIOptionPresentedOfferingContext = @"presentedOfferingContext";
static NSString *const kRCUIOptionCustomVariables = @"customVariables";
static NSString *const kRCUIOptionPresentationMode = @"presentationMode";

static NSString *RCUIStringFromCString(const char *string) {
    if (string == NULL) {
        return nil;
    }
    return [NSString stringWithUTF8String:string];
}

// Returns nil when the object can't be serialized. dataWithJSONObject: raises
// NSInvalidArgumentException (rather than returning an error) for non-JSON-serializable values,
// so validate first.
static NSString *RCUIJSONString(id object) {
    if (![NSJSONSerialization isValidJSONObject:object]) {
        return nil;
    }
    NSError *error = nil;
    NSData *jsonData = [NSJSONSerialization dataWithJSONObject:object options:0 error:&error];
    if (!jsonData || error) {
        return nil;
    }
    return [[NSString alloc] initWithData:jsonData encoding:NSUTF8StringEncoding];
}

static NSString *RCUINormalizedResultToken(NSString *resultName) {
    if (resultName.length == 0) {
        return @"ERROR";
    }

    NSString *token = [resultName uppercaseString];

    if ([token isEqualToString:@"PURCHASED"]) {
        return @"PURCHASED";
    }
    if ([token isEqualToString:@"RESTORED"]) {
        return @"RESTORED";
    }
    if ([token isEqualToString:@"CANCELLED"] || [token isEqualToString:@"USER_CANCELLED"]) {
        return @"CANCELLED";
    }
    if ([token isEqualToString:@"NOT_PRESENTED"]) {
        return @"NOT_PRESENTED";
    }
    if ([token isEqualToString:@"ERROR"] || [token isEqualToString:@"FAILED"]) {
        return @"ERROR";
    }

    return token;
}

static void RCUIInvokeCallback(RCUIPaywallResultCallback callback, NSString *token) {
    if (callback == NULL) {
        return;
    }

    // Capture the NSString, not its UTF8String: the C string is only valid while the NSString is alive.
    NSString *payload = token ?: @"ERROR";

    dispatch_async(dispatch_get_main_queue(), ^{
        callback(payload.UTF8String);
    });
}

static void RCUIInvokeVoidCallback(void (*callback)(void)) {
    if (callback == NULL) {
        return;
    }

    dispatch_async(dispatch_get_main_queue(), ^{
        callback();
    });
}

static void RCUIEmitPaywallEvent(RCUIPaywallEventCallback callback, const char *eventName, NSDictionary *payload) {
    if (callback == NULL) {
        return;
    }

    NSString *jsonString = nil;
    if (payload != nil) {
        jsonString = RCUIJSONString(payload);
        if (jsonString == nil) {
            NSLog(@"[RevenueCatUI] Skipping paywall event %s: payload is not JSON-serializable", eventName);
            return;
        }
    }

    // Same queue as RCUIInvokeCallback so events keep FIFO ordering with the final result.
    dispatch_async(dispatch_get_main_queue(), ^{
        callback(eventName, jsonString != nil ? jsonString.UTF8String : "");
    });
}

static BOOL RCUIEnsureReady(RCUIPaywallResultCallback callback) {
    if (!RCPurchases.isConfigured) {
        RCUIInvokeCallback(callback, @"ERROR");
        return NO;
    }

    return YES;
}

static id RCUIJSONObjectFromJSONString(NSString *jsonString) {
    if (jsonString.length == 0) {
        return nil;
    }
    NSData *data = [jsonString dataUsingEncoding:NSUTF8StringEncoding];
    if (!data) { return nil; }
    NSError *error = nil;
    id obj = [NSJSONSerialization JSONObjectWithData:data options:0 error:&error];
    if (error) { return nil; }
    return obj;
}

static NSMutableDictionary *RCUICreateOptionsDictionary(NSString *offeringIdentifier, NSString *presentedOfferingContextJson, BOOL displayCloseButton, BOOL useFullScreenPresentation, NSString *presentationMode, NSString *customVariablesJson) {
    NSMutableDictionary *options = [NSMutableDictionary new];
    options[kRCUIOptionDisplayCloseButton] = @(displayCloseButton);
    // Legacy boolean, kept for backwards compatibility with PurchasesHybridCommon versions
    // that predate `presentationMode`. When both are present, `presentationMode` takes precedence.
    options[@"useFullScreenPresentation"] = @(useFullScreenPresentation);

    // Preferred presentation control. Ignored by older PurchasesHybridCommon versions.
    if (presentationMode.length > 0) {
        options[kRCUIOptionPresentationMode] = presentationMode;
    }

    if (offeringIdentifier.length > 0) {
        options[kRCUIOptionOfferingIdentifier] = offeringIdentifier;
    }

    if (presentedOfferingContextJson.length > 0) {
        id presentedOfferingContext = RCUIJSONObjectFromJSONString(presentedOfferingContextJson);
        if (presentedOfferingContext) {
            options[kRCUIOptionPresentedOfferingContext] = presentedOfferingContext;
        }
    }

    if (customVariablesJson.length > 0) {
        id customVariables = RCUIJSONObjectFromJSONString(customVariablesJson);
        if (customVariables) {
            options[kRCUIOptionCustomVariables] = customVariables;
        }
    }

    return options;
}

static BOOL RCUICustomerCenterEnsureReady(RCUICustomerCenterErrorCallback errorCallback) {
    if (!RCPurchases.isConfigured) {
        RCUIInvokeVoidCallback(errorCallback);
        return NO;
    }

    return YES;
}

// Strongly retained by the presentation functions for the duration of a presentation,
// since PaywallProxy.delegate is weak.
@interface RCUIPaywallDelegate : NSObject <RCPaywallViewControllerDelegateWrapper>
@property (nonatomic, assign, nullable) RCUIPaywallEventCallback eventCallback;
@end

@implementation RCUIPaywallDelegate

- (void)paywallViewController:(RCPaywallViewController *)controller
  didStartPurchaseWithPackage:(NSDictionary<NSString *, id> *)packageDictionary API_AVAILABLE(ios(15.0)) {
    RCUIEmitPaywallEvent(self.eventCallback, "onPurchaseStarted", @{@"package": packageDictionary ?: @{}});
}

// Only the transaction variant is implemented: PaywallProxy forwards both
// didFinishPurchasingWith variants, so implementing both would fire the event twice.
- (void)paywallViewController:(RCPaywallViewController *)controller
didFinishPurchasingWithCustomerInfoDictionary:(NSDictionary<NSString *, id> *)customerInfoDictionary
        transactionDictionary:(NSDictionary<NSString *, id> *)transactionDictionary API_AVAILABLE(ios(15.0)) {
    NSMutableDictionary *payload = [NSMutableDictionary new];
    payload[@"customerInfo"] = customerInfoDictionary ?: @{};
    if (transactionDictionary != nil) {
        payload[@"storeTransaction"] = transactionDictionary;
    }
    RCUIEmitPaywallEvent(self.eventCallback, "onPurchaseCompleted", payload);
}

- (void)paywallViewControllerDidCancelPurchase:(RCPaywallViewController *)controller API_AVAILABLE(ios(15.0)) {
    RCUIEmitPaywallEvent(self.eventCallback, "onPurchaseCancelled", nil);
}

- (void)paywallViewController:(RCPaywallViewController *)controller
didFailPurchasingWithErrorDictionary:(NSDictionary<NSString *, id> *)errorDictionary API_AVAILABLE(ios(15.0)) {
    RCUIEmitPaywallEvent(self.eventCallback, "onPurchaseError", @{@"error": errorDictionary ?: @{}});
}

- (void)paywallViewControllerDidStartRestore:(RCPaywallViewController *)controller API_AVAILABLE(ios(15.0)) {
    RCUIEmitPaywallEvent(self.eventCallback, "onRestoreStarted", nil);
}

- (void)paywallViewControllerDidOpenWebCheckout:(RCPaywallViewController *)controller API_AVAILABLE(ios(15.0)) {
    RCUIEmitPaywallEvent(self.eventCallback, "onWebCheckoutOpened", nil);
}

- (void)paywallViewController:(RCPaywallViewController *)controller
                   didOpenURL:(NSString *)url API_AVAILABLE(ios(15.0)) {
    RCUIEmitPaywallEvent(self.eventCallback, "onUrlOpened", @{@"url": url ?: @""});
}

- (void)paywallViewController:(RCPaywallViewController *)controller
          didTrackInteraction:(NSDictionary<NSString *, id> *)eventDictionary API_AVAILABLE(ios(15.0)) {
    RCUIEmitPaywallEvent(self.eventCallback, "onInteraction", eventDictionary ?: @{});
}

- (void)paywallViewController:(RCPaywallViewController *)controller
didFinishRestoringWithCustomerInfoDictionary:(NSDictionary<NSString *, id> *)customerInfoDictionary API_AVAILABLE(ios(15.0)) {
    RCUIEmitPaywallEvent(self.eventCallback, "onRestoreCompleted", @{@"customerInfo": customerInfoDictionary ?: @{}});
}

- (void)paywallViewController:(RCPaywallViewController *)controller
didFailRestoringWithErrorDictionary:(NSDictionary<NSString *, id> *)errorDictionary API_AVAILABLE(ios(15.0)) {
    RCUIEmitPaywallEvent(self.eventCallback, "onRestoreError", @{@"error": errorDictionary ?: @{}});
}

@end

static NSString *RCUISerializePackageEventData(NSDictionary *eventData) API_AVAILABLE(ios(15.0)) {
    id packageDict = eventData[HybridPurchaseLogicBridge.eventKeyPackageBeingPurchased];
    if (!packageDict) {
        return @"{}";
    }
    return RCUIJSONString(packageDict) ?: @"{}";
}

static HybridPurchaseLogicBridge *RCUICreatePurchaseLogicBridge(
    RCUIPurchaseLogicPurchaseCallback purchaseCallback,
    RCUIPurchaseLogicRestoreCallback restoreCallback
) API_AVAILABLE(ios(15.0)) {
    return [[HybridPurchaseLogicBridge alloc]
        initOnPerformPurchase:^(NSDictionary<NSString *, id> * _Nonnull eventData) {
            NSString *requestId = eventData[HybridPurchaseLogicBridge.eventKeyRequestId];
            NSString *packageJson = RCUISerializePackageEventData(eventData);
            if (purchaseCallback != NULL && requestId != nil) {
                purchaseCallback(requestId.UTF8String, packageJson.UTF8String);
            }
        }
        onPerformRestore:^(NSDictionary<NSString *, id> * _Nonnull eventData) {
            NSString *requestId = eventData[HybridPurchaseLogicBridge.eventKeyRequestId];
            if (restoreCallback != NULL && requestId != nil) {
                restoreCallback(requestId.UTF8String);
            }
        }];
}

static void RCUIPresentPaywall(NSString *requiredEntitlementIdentifier,
                               NSMutableDictionary *options,
                               BOOL usePurchaseLogic,
                               RCUIPurchaseLogicPurchaseCallback purchaseCallback,
                               RCUIPurchaseLogicRestoreCallback restoreCallback,
                               BOOL hasPaywallListener,
                               RCUIPaywallEventCallback eventCallback,
                               RCUIPaywallResultCallback callback) {
    // An empty entitlement presents unconditionally.
    BOOL presentIfNeeded = requiredEntitlementIdentifier.length > 0;
    dispatch_async(dispatch_get_main_queue(), ^{
        if (@available(iOS 15.0, *)) {
            __block PaywallProxy *proxy = [[PaywallProxy alloc] init];
            __block HybridPurchaseLogicBridge *bridge = usePurchaseLogic ? RCUICreatePurchaseLogicBridge(purchaseCallback, restoreCallback) : nil;
            // Retained via __block for the duration of the presentation; PaywallProxy.delegate is weak.
            __block RCUIPaywallDelegate *paywallDelegate = nil;
            if (hasPaywallListener && eventCallback != NULL) {
                paywallDelegate = [[RCUIPaywallDelegate alloc] init];
                paywallDelegate.eventCallback = eventCallback;
                proxy.delegate = paywallDelegate;
            }

            void (^resultHandler)(NSString *) = ^(NSString * _Nonnull resultName) {
                NSString *token = RCUINormalizedResultToken(resultName);
                RCUIInvokeCallback(callback, token);
                proxy.delegate = nil;
                paywallDelegate = nil;
                proxy = nil;
                bridge = nil;
            };

            if (presentIfNeeded) {
                options[kRCUIOptionRequiredEntitlementIdentifier] = requiredEntitlementIdentifier;
                [proxy presentPaywallIfNeededWithOptions:options
                                    purchaseLogicBridge:bridge
                                    paywallResultHandler:resultHandler];
            } else {
                [proxy presentPaywallWithOptions:options
                            purchaseLogicBridge:bridge
                            paywallResultHandler:resultHandler];
            }
        } else {
            RCUIInvokeCallback(callback, @"NOT_PRESENTED");
        }
    });
}

void rcui_presentPaywall(const char *offeringIdentifier, const char *presentedOfferingContextJson, bool displayCloseButton, bool useFullScreenPresentation, const char *presentationMode, const char *customVariablesJson, bool hasPaywallListener, RCUIPaywallEventCallback eventCallback, RCUIPaywallResultCallback callback) {
    if (!RCUIEnsureReady(callback)) {
        return;
    }

    NSString *offering = RCUIStringFromCString(offeringIdentifier);
    NSString *contextJson = RCUIStringFromCString(presentedOfferingContextJson);
    NSString *presentationModeString = RCUIStringFromCString(presentationMode);
    NSString *customVarsJson = RCUIStringFromCString(customVariablesJson);
    NSMutableDictionary *options = RCUICreateOptionsDictionary(offering, contextJson, displayCloseButton ? YES : NO, useFullScreenPresentation ? YES : NO, presentationModeString, customVarsJson);
    RCUIPresentPaywall(nil, options, NO, NULL, NULL, hasPaywallListener ? YES : NO, eventCallback, callback);
}

void rcui_presentPaywallIfNeeded(const char *requiredEntitlementIdentifier,
                                 const char *offeringIdentifier,
                                 const char *presentedOfferingContextJson,
                                 bool displayCloseButton,
                                 bool useFullScreenPresentation,
                                 const char *presentationMode,
                                 const char *customVariablesJson,
                                 bool hasPaywallListener,
                                 RCUIPaywallEventCallback eventCallback,
                                 RCUIPaywallResultCallback callback) {
    if (!RCUIEnsureReady(callback)) {
        return;
    }

    NSString *entitlement = RCUIStringFromCString(requiredEntitlementIdentifier);
    NSString *offering = RCUIStringFromCString(offeringIdentifier);
    NSString *contextJson = RCUIStringFromCString(presentedOfferingContextJson);
    NSString *presentationModeString = RCUIStringFromCString(presentationMode);
    NSString *customVarsJson = RCUIStringFromCString(customVariablesJson);
    NSMutableDictionary *options = RCUICreateOptionsDictionary(offering, contextJson, displayCloseButton ? YES : NO, useFullScreenPresentation ? YES : NO, presentationModeString, customVarsJson);
    RCUIPresentPaywall(entitlement, options, NO, NULL, NULL, hasPaywallListener ? YES : NO, eventCallback, callback);
}

// MARK: - Purchase Logic Support

void rcui_presentPaywallWithPurchaseLogic(const char *offeringIdentifier,
                                          const char *presentedOfferingContextJson,
                                          bool displayCloseButton,
                                          bool useFullScreenPresentation,
                                          const char *presentationMode,
                                          const char *customVariablesJson,
                                          RCUIPurchaseLogicPurchaseCallback purchaseCallback,
                                          RCUIPurchaseLogicRestoreCallback restoreCallback,
                                          bool hasPaywallListener,
                                          RCUIPaywallEventCallback eventCallback,
                                          RCUIPaywallResultCallback resultCallback) {
    if (!RCUIEnsureReady(resultCallback)) {
        return;
    }

    NSString *offering = RCUIStringFromCString(offeringIdentifier);
    NSString *contextJson = RCUIStringFromCString(presentedOfferingContextJson);
    NSString *presentationModeString = RCUIStringFromCString(presentationMode);
    NSString *customVarsJson = RCUIStringFromCString(customVariablesJson);
    NSMutableDictionary *options = RCUICreateOptionsDictionary(offering, contextJson, displayCloseButton ? YES : NO, useFullScreenPresentation ? YES : NO, presentationModeString, customVarsJson);
    RCUIPresentPaywall(nil, options, YES, purchaseCallback, restoreCallback, hasPaywallListener ? YES : NO, eventCallback, resultCallback);
}

void rcui_presentPaywallIfNeededWithPurchaseLogic(const char *requiredEntitlementIdentifier,
                                                   const char *offeringIdentifier,
                                                   const char *presentedOfferingContextJson,
                                                   bool displayCloseButton,
                                                   bool useFullScreenPresentation,
                                                   const char *presentationMode,
                                                   const char *customVariablesJson,
                                                   RCUIPurchaseLogicPurchaseCallback purchaseCallback,
                                                   RCUIPurchaseLogicRestoreCallback restoreCallback,
                                                   bool hasPaywallListener,
                                                   RCUIPaywallEventCallback eventCallback,
                                                   RCUIPaywallResultCallback resultCallback) {
    if (!RCUIEnsureReady(resultCallback)) {
        return;
    }

    NSString *entitlement = RCUIStringFromCString(requiredEntitlementIdentifier);
    NSString *offering = RCUIStringFromCString(offeringIdentifier);
    NSString *contextJson = RCUIStringFromCString(presentedOfferingContextJson);
    NSString *presentationModeString = RCUIStringFromCString(presentationMode);
    NSString *customVarsJson = RCUIStringFromCString(customVariablesJson);
    NSMutableDictionary *options = RCUICreateOptionsDictionary(offering, contextJson, displayCloseButton ? YES : NO, useFullScreenPresentation ? YES : NO, presentationModeString, customVarsJson);
    RCUIPresentPaywall(entitlement, options, YES, purchaseCallback, restoreCallback, hasPaywallListener ? YES : NO, eventCallback, resultCallback);
}

void rcui_resolvePurchaseLogicResult(const char *requestId, const char *resultString, const char *errorMessage) {
    if (@available(iOS 15.0, *)) {
        NSString *reqId = RCUIStringFromCString(requestId);
        NSString *result = RCUIStringFromCString(resultString);
        NSString *error = RCUIStringFromCString(errorMessage);

        if (reqId == nil || result == nil) {
            return;
        }

        [HybridPurchaseLogicBridge resolveResultWithRequestId:reqId resultString:result errorMessage:error];
    }
}

@interface RCUICustomerCenterDelegate : NSObject <RCCustomerCenterViewControllerDelegateWrapper>
@property (nonatomic, assign, nullable) RCUICustomerCenterEventCallback eventCallback;
@end

@implementation RCUICustomerCenterDelegate

- (void)emitEvent:(const char *)eventName string:(NSString *)value {
    if (self.eventCallback) {
        dispatch_async(dispatch_get_main_queue(), ^{
            self.eventCallback(eventName, value.UTF8String ?: "");
        });
    }
}

// Events whose payload can't be serialized are dropped.
- (void)emitEvent:(const char *)eventName json:(NSDictionary *)payload {
    if (self.eventCallback) {
        NSString *jsonString = RCUIJSONString(payload);
        if (jsonString != nil) {
            [self emitEvent:eventName string:jsonString];
        }
    }
}

- (void)customerCenterViewControllerWasDismissed:(CustomerCenterUIViewController *)controller API_AVAILABLE(ios(15.0)) {

}

- (void)customerCenterViewControllerDidStartRestore:(CustomerCenterUIViewController *)controller API_AVAILABLE(ios(15.0)) {
    [self emitEvent:"onRestoreStarted" string:@""];
}

- (void)customerCenterViewController:(CustomerCenterUIViewController *)controller
didFinishRestoringWithCustomerInfoDictionary:(NSDictionary<NSString *, id> *)customerInfoDictionary API_AVAILABLE(ios(15.0)) {
    [self emitEvent:"onRestoreCompleted" json:customerInfoDictionary];
}

- (void)customerCenterViewController:(CustomerCenterUIViewController *)controller
 didFailRestoringWithErrorDictionary:(NSDictionary<NSString *, id> *)errorDictionary API_AVAILABLE(ios(15.0)) {
    [self emitEvent:"onRestoreFailed" json:errorDictionary];
}

- (void)customerCenterViewControllerDidShowManageSubscriptions:(CustomerCenterUIViewController *)controller API_AVAILABLE(ios(15.0)) {
    [self emitEvent:"onShowingManageSubscriptions" string:@""];
}

- (void)customerCenterViewController:(CustomerCenterUIViewController *)controller
didStartRefundRequestForProductWithID:(NSString *)productID API_AVAILABLE(ios(15.0)) {
    [self emitEvent:"onRefundRequestStarted" string:productID];
}

- (void)customerCenterViewController:(CustomerCenterUIViewController *)controller
didCompleteRefundRequestForProductWithID:(NSString *)productID
                          withStatus:(NSString *)status API_AVAILABLE(ios(15.0)) {
    [self emitEvent:"onRefundRequestCompleted" json:@{
        @"productIdentifier": productID ?: @"",
        @"refundRequestStatus": status ?: @""
    }];
}

- (void)customerCenterViewController:(CustomerCenterUIViewController *)controller
didCompleteFeedbackSurveyWithOptionID:(NSString *)optionID API_AVAILABLE(ios(15.0)) {
    [self emitEvent:"onFeedbackSurveyCompleted" string:optionID];
}

- (void)customerCenterViewController:(CustomerCenterUIViewController *)controller
didSelectCustomerCenterManagementOption:(NSString *)optionID
                             withURL:(NSString *)url API_AVAILABLE(ios(15.0)) {
    [self emitEvent:"onManagementOptionSelected" json:@{
        @"option": optionID ?: @"",
        @"url": url ?: [NSNull null]
    }];
}

- (void)customerCenterViewController:(CustomerCenterUIViewController *)controller
               didSelectCustomAction:(NSString *)actionID
              withPurchaseIdentifier:(NSString *)purchaseIdentifier API_AVAILABLE(ios(15.0)) {
    [self emitEvent:"onCustomActionSelected" json:@{
        @"actionId": actionID ?: @"",
        @"purchaseIdentifier": purchaseIdentifier ?: [NSNull null]
    }];
}

- (void)customerCenterViewController:(CustomerCenterUIViewController *)controller
       didSucceedWithPromotionalOffer:(NSString *)offerId
               customerInfoDictionary:(NSDictionary<NSString *, id> *)customerInfoDictionary
               transactionDictionary:(NSDictionary<NSString *, id> *)transactionDictionary API_AVAILABLE(ios(15.0)) {
    [self emitEvent:"onPromotionalOfferSucceeded" json:@{
        @"customerInfo": customerInfoDictionary ?: [NSNull null],
        @"transaction": transactionDictionary ?: [NSNull null],
        @"offerId": offerId ?: @""
    }];
}

@end

void rcui_presentCustomerCenter(RCUICustomerCenterDismissedCallback dismissedCallback,
                                RCUICustomerCenterErrorCallback errorCallback,
                                RCUICustomerCenterEventCallback eventCallback) {
    if (!RCUICustomerCenterEnsureReady(errorCallback)) {
        return;
    }

    dispatch_async(dispatch_get_main_queue(), ^{
        if (@available(iOS 15.0, *)) {
            __block CustomerCenterProxy *proxy = [[CustomerCenterProxy alloc] init];
            __block RCUICustomerCenterDelegate *delegate = [[RCUICustomerCenterDelegate alloc] init];
            delegate.eventCallback = eventCallback;

            proxy.shouldShowCloseButton = YES;
            [proxy setDelegate:delegate];

            [proxy presentWithResultHandler:^{
                RCUIInvokeVoidCallback(dismissedCallback);
                [proxy setDelegate:nil];
                proxy = nil;
                delegate = nil;
            }];
        } else {
            RCUIInvokeVoidCallback(errorCallback);
        }
    });
}

// Experimental. Available by invitation only.
// The checkpoint can finish after this function returns, so the function copies its input strings.
//
// If useCustomPaywallPresenter is set, call rcui_checkpoint_complete_paywall_presentation
// when the paywall presentation ends.
// If hasErrorDialogFactory is set, call rcui_checkpoint_resolve_error_dialog
// with the outcome for each error dialog request.
void rcui_checkpoint(const char *identifier,
                     const char *customVariablesJson,
                     const char *presentationMode,
                     const char *callId,
                     bool useCustomPaywallPresenter,
                     bool hasErrorDialogFactory,
                     RCUICheckpointPassedCallback passedCallback,
                     RCUICheckpointErrorCallback errorCallback,
                     RCUICheckpointRequestCallback paywallPresentationCallback,
                     RCUICheckpointRequestCallback errorDialogCallback) {
    NSString *checkpointIdentifier = RCUIStringFromCString(identifier);
    NSString *invocationId = RCUIStringFromCString(callId);
    NSString *mode = RCUIStringFromCString(presentationMode);
    NSDictionary *variables = RCUIJSONObjectFromJSONString(RCUIStringFromCString(customVariablesJson));
    if (![variables isKindOfClass:[NSDictionary class]]) {
        variables = nil;
    }

    void (^presentPaywall)(NSString *, NSDictionary<NSString *, id> *) = nil;
    if (useCustomPaywallPresenter && paywallPresentationCallback != NULL) {
        presentPaywall = ^(NSString *requestId, NSDictionary<NSString *, id> *params) {
            NSString *json = RCUIJSONString(params);
            if (json == nil) {
                NSLog(@"[RevenueCatUI] Failed to serialize checkpoint paywall parameters.");
                [CheckpointProxy completePaywallPresentationWithRequestId:requestId result:@"NAVIGATED_BACK"];
                return;
            }
            paywallPresentationCallback(invocationId.UTF8String, requestId.UTF8String, json.UTF8String);
        };
    }
    void (^errorDialog)(NSString *, NSDictionary<NSString *, id> *) = nil;
    if (hasErrorDialogFactory && errorDialogCallback != NULL) {
        errorDialog = ^(NSString *requestId, NSDictionary<NSString *, id> *error) {
            NSString *json = RCUIJSONString(error);
            if (json == nil) {
                NSLog(@"[RevenueCatUI] Failed to serialize checkpoint error.");
                [CheckpointProxy resolveErrorDialogWithRequestId:requestId outcome:nil];
                return;
            }
            errorDialogCallback(invocationId.UTF8String, requestId.UTF8String, json.UTF8String);
        };
    }

    dispatch_async(dispatch_get_main_queue(), ^{
        [CheckpointProxy presentWithIdentifier:checkpointIdentifier
                                        callId:invocationId
                               customVariables:variables
                              presentationMode:mode
                                      onPassed:^(NSDictionary<NSString *, id> * _Nonnull result) {
            NSString *json = RCUIJSONString(result);
            if (json == nil) {
                NSLog(@"[RevenueCatUI] Failed to serialize checkpoint result.");
                return;
            }
            if (passedCallback != NULL) {
                passedCallback(invocationId.UTF8String, json.UTF8String);
            }
        }
                                       onError:^(NSString * _Nonnull code, NSString * _Nonnull message) {
            if (errorCallback != NULL) {
                errorCallback(invocationId.UTF8String, code.UTF8String, message.UTF8String);
            }
        }
                onPaywallPresentationRequested:presentPaywall
                        onErrorDialogRequested:errorDialog];
    });
}

// Reports how an app-owned checkpoint paywall ended: CONTINUED, CLOSED, or NAVIGATED_BACK.
void rcui_checkpoint_complete_paywall_presentation(const char *requestId, const char *result) {
    NSString *request = RCUIStringFromCString(requestId);
    NSString *outcome = RCUIStringFromCString(result);
    if (request == nil) {
        return;
    }
    dispatch_async(dispatch_get_main_queue(), ^{
        [CheckpointProxy completePaywallPresentationWithRequestId:request result:outcome ?: @"NAVIGATED_BACK"];
    });
}

// Resolves an error-dialog request. Missing or invalid outcomes use the SDK's default dialog.
void rcui_checkpoint_resolve_error_dialog(const char *requestId, const char *outcomeJson) {
    NSString *request = RCUIStringFromCString(requestId);
    NSDictionary *outcome = RCUIJSONObjectFromJSONString(RCUIStringFromCString(outcomeJson));
    if (![outcome isKindOfClass:[NSDictionary class]]) {
        outcome = nil;
    }
    if (request == nil) {
        return;
    }
    dispatch_async(dispatch_get_main_queue(), ^{
        [CheckpointProxy resolveErrorDialogWithRequestId:request outcome:outcome];
    });
}

// Stops delivering callbacks for a call. A paywall whose presenter already ran stays open until it completes.
void rcui_checkpoint_detach(const char *callId, const char *activePaywallRequestId) {
    NSString *invocationId = RCUIStringFromCString(callId);
    NSString *activeRequest = RCUIStringFromCString(activePaywallRequestId);
    if (invocationId == nil) {
        return;
    }
    dispatch_async(dispatch_get_main_queue(), ^{
        [CheckpointProxy detachCheckpointWithCallId:invocationId activePaywallRequestId:activeRequest];
    });
}

// Backs out pending paywalls and defaults pending dialogs from a previous Unity runtime.
void rcui_checkpoint_invalidate(void) {
    dispatch_async(dispatch_get_main_queue(), ^{
        [CheckpointProxy invalidateCheckpointPresentations];
    });
}
