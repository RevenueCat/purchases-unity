using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NUnit.Framework;
using RevenueCat.SimpleJSON;
using RevenueCatUI;
using RevenueCatUI.Internal;
using UnityEngine;

namespace RevenueCat.Tests
{
    public class CheckpointTests
    {
        [TestCase(typeof(Checkpoints))]
        [TestCase(typeof(CheckpointParams))]
        [TestCase(typeof(FlowPresentationMode))]
        [TestCase(typeof(CheckpointResult))]
        [TestCase(typeof(FlowResult))]
        [TestCase(typeof(ObtainedEntitlement))]
        [TestCase(typeof(ObtainedProduct))]
        [TestCase(typeof(CheckpointPaywallPresenter))]
        [TestCase(typeof(PaywallPresentationParams))]
        [TestCase(typeof(PaywallPresentationResult))]
        [TestCase(typeof(CheckpointErrorDialogFactory))]
        [TestCase(typeof(CheckpointErrorKind))]
        [TestCase(typeof(CheckpointError))]
        [TestCase(typeof(CheckpointErrorDialog))]
        [TestCase(typeof(CheckpointErrorDialogOutcome))]
        public void ExperimentalAPIsAreNotDeprecated(Type type)
        {
            Assert.That(Attribute.IsDefined(type, typeof(ObsoleteAttribute)), Is.False);
            foreach (var member in type.GetMembers(System.Reflection.BindingFlags.Public |
                         System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static |
                         System.Reflection.BindingFlags.DeclaredOnly))
            {
                Assert.That(Attribute.IsDefined(member, typeof(ObsoleteAttribute)), Is.False, member.Name);
            }
        }

        private sealed class QueuedContext : SynchronizationContext
        {
            private readonly Queue<Action> _queue = new Queue<Action>();
            public override void Post(SendOrPostCallback callback, object state) => _queue.Enqueue(() => callback(state));
            internal void Drain() { while (_queue.Count > 0) _queue.Dequeue()(); }
        }

        private readonly List<string> _native = new List<string>();
        private Action<string, string, string> _previousSendToNative;
        private SynchronizationContext _previousContext;
        private QueuedContext _context;

        private readonly List<string> _starts = new List<string>();
        private Action<string, CheckpointParams, string, bool, bool> _previousStartNative;
        private string _lastCallId;
        private bool _lastHasErrorDialogFactory;

        private const string Error = "{\"kind\":\"flowResultSyncFailed\",\"code\":10,\"message\":\"Offline\"}";

        private string StartWithFactory(CheckpointErrorDialogFactory factory)
        {
            return StartWithParams(new CheckpointParams(errorDialogFactory: factory));
        }

        private string StartWithParams(CheckpointParams parameters)
        {
            _detachers.Add(CheckpointBridge.Start("upgrade", _ => { }, parameters));
            return _lastCallId;
        }

        private readonly List<Action> _detachers = new List<Action>();

        private const string PaywallParams = "{\"checkpointIdentifier\":\"upgrade\"," +
            "\"customVariables\":{\"name\":\"Taylor\",\"level\":12,\"premium\":true}," +
            "\"presentationMode\":\"MODAL_SHEET\"," +
            "\"offering\":{\"identifier\":\"pro\",\"serverDescription\":\"Pro\",\"metadata\":{},\"availablePackages\":[]}}";

        private Action Start(CheckpointPaywallPresenter presenter = null)
        {
            return CheckpointBridge.Start("upgrade", _ => { },
                new CheckpointParams(paywallPresenter: presenter));
        }

        [SetUp]
        public void SetUp()
        {
            _native.Clear();
            _starts.Clear();
            _previousSendToNative = CheckpointBridge.SendToNative;
            CheckpointBridge.SendToNative = (method, first, second) => _native.Add($"{method}({first}, {second ?? "null"})");
            _previousStartNative = CheckpointBridge.StartNative;
            CheckpointBridge.StartNative = (identifier, parameters, callId, custom, factory) =>
            {
                _lastCallId = callId;
                _lastHasErrorDialogFactory = factory;
                _starts.Add($"{identifier}, custom presenter: {custom}");
            };
            _previousContext = SynchronizationContext.Current;
            _context = new QueuedContext();
            SynchronizationContext.SetSynchronizationContext(_context);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var detach in _detachers) detach();
            _detachers.Clear();
            Checkpoints.SetPaywallPresenter(null);
            Checkpoints.SetErrorDialogFactory(null);
            CheckpointBridge.StartNative = _previousStartNative;
            CheckpointBridge.SendToNative = _previousSendToNative;
            SynchronizationContext.SetSynchronizationContext(_previousContext);
        }

        private static JSONNode Result(bool withFlow = false)
        {
            var root = Path.Combine(Application.dataPath, "Tests", "EditMode", "JsonModelFixtures");
            var customer = JSON.Parse(File.ReadAllText(Path.Combine(root, "customer-info-full.json")));
            var result = new JSONObject();
            result["customer"] = customer;
            result["flow"] = JSONNull.CreateOrGet();
            if (withFlow)
            {
                var flow = new JSONObject();
                var entitlements = new JSONArray();
                var entitlement = new JSONObject();
                entitlement["entitlementInfo"] = customer["entitlements"]["all"]["premium"];
                entitlements.Add(entitlement);
                flow["obtainedEntitlements"] = entitlements;
                var products = new JSONArray();
                var product = new JSONObject();
                product["product"] = JSON.Parse(File.ReadAllText(Path.Combine(root, "store-product-known-category.json")));
                products.Add(product);
                flow["obtainedProducts"] = products;
                result["flow"] = flow;
            }
            return result;
        }

        [Test]
        public void PassWithoutFlowIncludesCustomer()
        {
            var result = new CheckpointResult(Result());
            Assert.That(result.Flow, Is.Null);
            Assert.That(result.Customer.OriginalAppUserId, Is.Not.Empty);
        }

        [Test]
        public void FlowParsesObtainedEntitlementsAndProducts()
        {
            var result = new CheckpointResult(Result(true));
            Assert.That(result.Flow.ObtainedEntitlements.Count, Is.EqualTo(1));
            Assert.That(result.Flow.ObtainedEntitlements[0].EntitlementInfo.Identifier, Is.EqualTo("premium"));
            Assert.That(result.Flow.ObtainedProducts.Count, Is.EqualTo(1));
            Assert.That(result.Flow.ObtainedProducts[0].Product.Identifier, Is.Not.Empty);
        }

        private CheckpointResult PassResult(JSONNode payload)
        {
            CheckpointResult delivered = null;
            var calls = 0;
            _detachers.Add(CheckpointBridge.Start("upgrade", result =>
            {
                delivered = result;
                calls++;
            }, new CheckpointParams()));
            var json = payload.ToString();
            CheckpointBridge.OnPassed(_lastCallId, json);
            CheckpointBridge.OnPassed(_lastCallId, json);
            Assert.That(delivered, Is.Null);
            _context.Drain();
            Assert.That(calls, Is.EqualTo(1));
            Assert.That(delivered, Is.Not.Null);
            return delivered;
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PassedResultHasPreExistingEntitlementWithoutObtainingIt(bool withFlow)
        {
            var payload = Result(withFlow);
            if (withFlow) payload["flow"]["obtainedEntitlements"] = new JSONArray();

            var result = PassResult(payload);

            Assert.That(result.HasEntitlement("premium"), Is.True);
            if (withFlow)
            {
                Assert.That(result.Flow.ObtainedEntitlements, Is.Empty);
                Assert.That(result.Flow.ObtainedProducts.Count, Is.EqualTo(1));
            }
            else
            {
                Assert.That(result.Flow, Is.Null);
            }
        }

        [Test]
        public void PassedResultHasNewlyActiveEntitlement()
        {
            var result = PassResult(Result(true));

            Assert.That(result.HasEntitlement("premium"), Is.True);
            Assert.That(result.Flow.ObtainedEntitlements[0].EntitlementInfo.Identifier, Is.EqualTo("premium"));
            Assert.That(result.Flow.ObtainedProducts.Count, Is.EqualTo(1));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PassedResultDoesNotHaveInactiveEntitlementEvenIfObtained(bool withFlow)
        {
            var payload = Result(withFlow);
            payload["customer"]["entitlements"]["active"] = new JSONObject();
            payload["customer"]["entitlements"]["all"]["premium"]["isActive"] = false;

            var result = PassResult(payload);

            Assert.That(result.Customer.Entitlements.All.ContainsKey("premium"), Is.True);
            Assert.That(result.HasEntitlement("premium"), Is.False);
            Assert.That(result.HasEntitlement("missing"), Is.False);
        }

        [TestCase("premium", true)]
        [TestCase("Premium", false)]
        [TestCase("PREMIUM", false)]
        [TestCase("prem", false)]
        [TestCase("premium ", false)]
        [TestCase("monthly", false)]
        [TestCase("missing", false)]
        [TestCase("", false)]
        public void PassedResultMatchesExactEntitlementIdentifier(string identifier, bool expected)
        {
            var result = PassResult(Result());

            Assert.That(result.HasEntitlement(identifier), Is.EqualTo(expected));
        }

        [Test]
        public void ParametersPreserveNativeVariableTypesAndPresentationMode()
        {
            var parameters = new CheckpointParams(new Dictionary<string, CustomVariableValue>
            {
                { "source", CustomVariableValue.String("unity") },
                { "level", CustomVariableValue.Number(42) },
                { "premium", CustomVariableValue.Boolean(true) }
            }, FlowPresentationMode.ModalFullScreen);
            var json = JSON.Parse(parameters.CustomVariablesToJsonString());
            Assert.That(json["source"].IsString, Is.True);
            Assert.That(json["level"].AsDouble, Is.EqualTo(42));
            Assert.That(json["premium"].IsBoolean, Is.True);
            Assert.That(parameters.NativePresentationMode, Is.EqualTo("MODAL_FULL_SCREEN"));
            Assert.That(new CheckpointParams(presentationMode: FlowPresentationMode.ModalSheet).NativePresentationMode, Is.EqualTo("MODAL_SHEET"));
            Assert.That(new CheckpointParams().NativePresentationMode, Is.EqualTo("DEFAULT"));
        }

        [Test]
        public void CallbacksAreQueuedRoutedAndInvokedOnlyOnce()
        {
            var previous = SynchronizationContext.Current;
            var context = new QueuedContext();
            SynchronizationContext.SetSynchronizationContext(context);
            var calls = 0;
            var first = Guid.NewGuid().ToString();
            var second = Guid.NewGuid().ToString();
            var removeFirst = CheckpointBridge.Register(first, _ => calls++);
            var removeSecond = CheckpointBridge.Register(second, _ => calls += 100);
            try
            {
                var json = Result().ToString();
                CheckpointBridge.OnPassed(first, json);
                CheckpointBridge.OnPassed(first, json);
                CheckpointBridge.OnPassed("unknown", json);
                Assert.That(calls, Is.Zero);
                context.Drain();
                Assert.That(calls, Is.EqualTo(1));
            }
            finally
            {
                removeFirst();
                removeSecond();
                SynchronizationContext.SetSynchronizationContext(previous);
            }
        }

        [Test]
        public void DetachSuppressesResultsAlreadyQueuedForTheMainThread()
        {
            var previous = SynchronizationContext.Current;
            var context = new QueuedContext();
            SynchronizationContext.SetSynchronizationContext(context);
            var calls = 0;
            var callId = Guid.NewGuid().ToString();
            var remove = CheckpointBridge.Register(callId, _ => calls++);
            try
            {
                CheckpointBridge.OnPassed(callId, Result().ToString());
                remove();
                remove();
                context.Drain();
                CheckpointBridge.OnPassed(callId, Result().ToString());
                context.Drain();
                Assert.That(calls, Is.Zero);
            }
            finally
            {
                remove();
                SynchronizationContext.SetSynchronizationContext(previous);
            }
        }

        [Test]
        public void NativeErrorLogsAndDetachesWithoutPassing()
        {
            var previous = SynchronizationContext.Current;
            var context = new QueuedContext();
            SynchronizationContext.SetSynchronizationContext(context);
            var calls = 0;
            var callId = Guid.NewGuid().ToString();
            var remove = CheckpointBridge.Register(callId, _ => calls++);
            try
            {
                CheckpointBridge.OnError(callId, "NOT_CONFIGURED", "Configure Purchases before calling a checkpoint.");
                UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                    "[RevenueCatUI] Checkpoint could not be started (NOT_CONFIGURED): Configure Purchases before calling a checkpoint.");
                context.Drain();
                CheckpointBridge.OnPassed(callId, Result().ToString());
                context.Drain();
                Assert.That(calls, Is.Zero);
            }
            finally
            {
                remove();
                SynchronizationContext.SetSynchronizationContext(previous);
            }
        }

        [Test]
        public void DetachNotifiesNativeOnce()
        {
            var callId = Guid.NewGuid().ToString();
            var detach = CheckpointBridge.Register(callId, _ => Assert.Fail());
            detach();
            detach();
            Assert.That(_native, Is.EqualTo(new[] { $"detachCheckpoint({callId}, null)" }));
        }

        [Test]
        public void DetachAfterPassingOrFailingDoesNotNotifyNative()
        {
            var passedId = Guid.NewGuid().ToString();
            var failedId = Guid.NewGuid().ToString();
            var detachPassed = CheckpointBridge.Register(passedId, _ => { });
            var detachFailed = CheckpointBridge.Register(failedId, _ => Assert.Fail());
            CheckpointBridge.OnPassed(passedId, Result().ToString());
            CheckpointBridge.OnError(failedId, "NOT_CONFIGURED", "Not configured.");
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error, "[RevenueCatUI] Checkpoint could not be started (NOT_CONFIGURED): Not configured.");
            _context.Drain();
            detachPassed();
            detachFailed();
            Assert.That(_native, Is.Empty);
        }

        [Test]
        public void PaywallRequestsWithoutPresenterNavigateBack()
        {
            var callId = Guid.NewGuid().ToString();
            var detach = CheckpointBridge.Register(callId, _ => Assert.Fail());
            CheckpointBridge.OnPaywallPresentationRequested(callId, "request-1", "{}");
            CheckpointBridge.OnPaywallPresentationRequested("unknown", "request-2", "{}");
            _context.Drain();
            Assert.That(_native, Is.EqualTo(new[]
            {
                "completePaywallPresentation(request-1, NAVIGATED_BACK)",
                "completePaywallPresentation(request-2, NAVIGATED_BACK)"
            }));
            detach();
        }

        [Test]
        public void ErrorDialogRequestsWithoutFactoryUseDefault()
        {
            CheckpointBridge.OnErrorDialogRequested("unknown", "request-1", "{\"kind\":\"flowActionFailed\",\"code\":1,\"message\":\"m\"}");
            _context.Drain();
            Assert.That(_native, Is.EqualTo(new[] { "resolveErrorDialog(request-1, {\"type\":\"useDefault\"})" }));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void KnownCallWithoutFactoryDefaultsOnce(bool detachBeforeDelivery)
        {
            var callId = Guid.NewGuid().ToString();
            var detach = CheckpointBridge.Register(callId, _ => Assert.Fail());
            CheckpointBridge.OnErrorDialogRequested(callId, "request", Error);
            if (detachBeforeDelivery) detach();
            _context.Drain();

            var expected = detachBeforeDelivery
                ? $"detachCheckpoint({callId}, null)"
                : "resolveErrorDialog(request, {\"type\":\"useDefault\"})";
            Assert.That(_native, Is.EqualTo(new[] { expected }));
            detach();
        }

        [Test]
        public void RoutesTypedPaywallParamsAndReturnsOutcome()
        {
            PaywallPresentationParams received = null;
            var detach = Start(parameters =>
            {
                received = parameters;
                return Task.FromResult(PaywallPresentationResult.Continued);
            });
            Assert.That(_starts, Is.EqualTo(new[] { "upgrade, custom presenter: True" }));
            CheckpointBridge.OnPaywallPresentationRequested(_lastCallId, "request", PaywallParams);
            Assert.That(received, Is.Null, "The presenter runs on the Unity main thread, not the native one.");
            _context.Drain();
            Assert.That(received.CheckpointIdentifier, Is.EqualTo("upgrade"));
            Assert.That(received.Offering.Identifier, Is.EqualTo("pro"));
            Assert.That(received.PresentationMode, Is.EqualTo(FlowPresentationMode.ModalSheet));
            Assert.That(received.CustomVariables, Is.EquivalentTo(new Dictionary<string, CustomVariableValue>
            {
                { "name", CustomVariableValue.String("Taylor") },
                { "level", CustomVariableValue.Number(12) },
                { "premium", CustomVariableValue.Boolean(true) }
            }));
            Assert.That(_native, Is.EqualTo(new[] { "completePaywallPresentation(request, CONTINUED)" }));
            detach();
        }

        [Test]
        public void CapturesGlobalPresenterAndSupportsPerCallOverride()
        {
            var called = new List<string>();
            Checkpoints.SetPaywallPresenter(_ => { called.Add("first"); return Task.FromResult(PaywallPresentationResult.Closed); });
            var detachFirst = Start();
            var first = _lastCallId;
            Checkpoints.SetPaywallPresenter(_ => { called.Add("second"); return Task.FromResult(PaywallPresentationResult.Closed); });
            var detachSecond = Start(_ => { called.Add("override"); return Task.FromResult(PaywallPresentationResult.Closed); });
            var second = _lastCallId;
            Checkpoints.SetPaywallPresenter(null);
            var detachNative = Start();
            var native = _lastCallId;
            Assert.That(_starts, Is.EqualTo(new[]
            {
                "upgrade, custom presenter: True", "upgrade, custom presenter: True", "upgrade, custom presenter: False"
            }));
            CheckpointBridge.OnPaywallPresentationRequested(first, "one", PaywallParams);
            CheckpointBridge.OnPaywallPresentationRequested(second, "two", PaywallParams);
            CheckpointBridge.OnPaywallPresentationRequested(native, "three", PaywallParams);
            _context.Drain();
            Assert.That(called, Is.EqualTo(new[] { "first", "override" }));
            Assert.That(_native, Is.EqualTo(new[]
            {
                "completePaywallPresentation(three, NAVIGATED_BACK)",
                "completePaywallPresentation(one, CLOSED)",
                "completePaywallPresentation(two, CLOSED)"
            }));
            detachFirst();
            detachSecond();
            detachNative();
        }

        [Test]
        public void PresenterThatThrowsNavigatesBack()
        {
            var detach = Start(_ => throw new InvalidOperationException("boom"));
            CheckpointBridge.OnPaywallPresentationRequested(_lastCallId, "request", PaywallParams);
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("presenter failed.*boom"));
            _context.Drain();
            Assert.That(_native, Is.EqualTo(new[] { "completePaywallPresentation(request, NAVIGATED_BACK)" }));
            detach();
            Assert.That(_native.Count, Is.EqualTo(1), "Backing out ends the call, so there is nothing to detach.");
        }

        [Test]
        public void PendingPresenterCanFaultAfterPresentation()
        {
            var outcome = new TaskCompletionSource<PaywallPresentationResult>();
            var detach = Start(_ => outcome.Task);
            CheckpointBridge.OnPaywallPresentationRequested(_lastCallId, "request", PaywallParams);
            _context.Drain();
            Assert.That(_native, Is.Empty);
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("presenter failed.*boom"));
            outcome.SetException(new InvalidOperationException("boom"));
            _context.Drain();
            Assert.That(_native, Is.EqualTo(new[] { "completePaywallPresentation(request, NAVIGATED_BACK)" }));
            detach();
        }

        [Test]
        public void MalformedPaywallParamsNavigateBackWithoutInvokingPresenter()
        {
            var called = false;
            var detach = Start(_ => { called = true; return Task.FromResult(PaywallPresentationResult.Closed); });
            CheckpointBridge.OnPaywallPresentationRequested(_lastCallId, "request", "{\"bad\":true}");
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Malformed checkpoint paywall parameters"));
            _context.Drain();
            Assert.That(called, Is.False);
            Assert.That(_native, Is.EqualTo(new[] { "completePaywallPresentation(request, NAVIGATED_BACK)" }));
            detach();
        }

        [Test]
        public void DetachCancelsQueuedAndLatePresentations()
        {
            var called = false;
            var detach = Start(_ => { called = true; return Task.FromResult(PaywallPresentationResult.Closed); });
            var callId = _lastCallId;
            CheckpointBridge.OnPaywallPresentationRequested(callId, "queued", PaywallParams);
            detach();
            detach();
            CheckpointBridge.OnPaywallPresentationRequested(callId, "late", PaywallParams);
            _context.Drain();
            Assert.That(called, Is.False);
            // Native already backed out the queued request when it detached without an active request.
            Assert.That(_native, Is.EqualTo(new[]
            {
                $"detachCheckpoint({callId}, null)",
                "completePaywallPresentation(late, NAVIGATED_BACK)"
            }));
        }

        [Test]
        public void PresentedPaywallCanCompleteAfterDetach()
        {
            var outcome = new TaskCompletionSource<PaywallPresentationResult>();
            var detach = Start(_ => outcome.Task);
            var callId = _lastCallId;
            CheckpointBridge.OnPaywallPresentationRequested(callId, "request", PaywallParams);
            _context.Drain();
            detach();
            Assert.That(_native, Is.EqualTo(new[] { $"detachCheckpoint({callId}, request)" }));
            outcome.SetResult(PaywallPresentationResult.Continued);
            _context.Drain();
            Assert.That(_native.Last(), Is.EqualTo("completePaywallPresentation(request, CONTINUED)"));
        }

        [Test]
        public void CompletionReachesNativeBeforeADetachThatFollowsIt()
        {
            var outcome = new TaskCompletionSource<PaywallPresentationResult>();
            var detach = Start(_ => outcome.Task);
            var callId = _lastCallId;
            CheckpointBridge.OnPaywallPresentationRequested(callId, "request", PaywallParams);
            _context.Drain();
            outcome.SetResult(PaywallPresentationResult.Continued);
            detach();
            Assert.That(_native, Is.EqualTo(new[]
            {
                "completePaywallPresentation(request, CONTINUED)",
                $"detachCheckpoint({callId}, null)"
            }));
        }

        [Test]
        public void CompletionFromAnotherThreadReachesNativeOnTheMainThread()
        {
            var outcome = new TaskCompletionSource<PaywallPresentationResult>();
            var detach = Start(_ => outcome.Task);
            CheckpointBridge.OnPaywallPresentationRequested(_lastCallId, "request", PaywallParams);
            _context.Drain();
            var worker = new Thread(() => outcome.SetResult(PaywallPresentationResult.Closed));
            worker.Start();
            worker.Join();
            Assert.That(_native, Is.Empty);
            detach();
            _context.Drain();
            Assert.That(_native, Is.EqualTo(new[]
            {
                $"detachCheckpoint({_lastCallId}, request)",
                "completePaywallPresentation(request, CLOSED)"
            }));
        }

        [Test]
        public void PendingPresenterKeepsItsRequestUntilCompletion()
        {
            var outcome = new TaskCompletionSource<PaywallPresentationResult>();
            var presentations = 0;
            var detach = Start(_ => { presentations++; return outcome.Task; });
            CheckpointBridge.OnPaywallPresentationRequested(_lastCallId, "first", PaywallParams);
            CheckpointBridge.OnPaywallPresentationRequested(_lastCallId, "first", PaywallParams);
            CheckpointBridge.OnPaywallPresentationRequested(_lastCallId, "second", PaywallParams);
            _context.Drain();
            Assert.That(presentations, Is.EqualTo(1));
            Assert.That(_native, Is.EqualTo(new[] { "completePaywallPresentation(second, NAVIGATED_BACK)" }));

            detach();
            outcome.SetResult(PaywallPresentationResult.Continued);
            _context.Drain();
            Assert.That(_native, Is.EqualTo(new[]
            {
                "completePaywallPresentation(second, NAVIGATED_BACK)",
                $"detachCheckpoint({_lastCallId}, first)",
                "completePaywallPresentation(first, CONTINUED)"
            }));
        }

        [Test]
        public void RetainsOriginalCheckpointParamsConstructor()
        {
            var constructor = typeof(CheckpointParams).GetConstructor(new[]
            {
                typeof(Dictionary<string, CustomVariableValue>), typeof(FlowPresentationMode)
            });
            Assert.That(constructor, Is.Not.Null);
            var variables = new Dictionary<string, CustomVariableValue>();
            var options = (CheckpointParams)constructor.Invoke(new object[] { variables, FlowPresentationMode.ModalSheet });
            Assert.That(options.CustomVariables, Is.SameAs(variables));
            Assert.That(options.PresentationMode, Is.EqualTo(FlowPresentationMode.ModalSheet));
            Assert.That(options.PaywallPresenter, Is.Null);
        }

        [Test]
        public void RequestQueuedWhenTheCallBacksOutIsStillAnswered()
        {
            var presented = 0;
            var detach = Start(_ =>
            {
                presented++;
                return Task.FromResult(PaywallPresentationResult.NavigatedBack);
            });
            CheckpointBridge.OnPaywallPresentationRequested(_lastCallId, "first", PaywallParams);
            CheckpointBridge.OnPaywallPresentationRequested(_lastCallId, "second", PaywallParams);
            _context.Drain();
            Assert.That(presented, Is.EqualTo(1));
            Assert.That(_native, Is.EqualTo(new[]
            {
                "completePaywallPresentation(first, NAVIGATED_BACK)",
                "completePaywallPresentation(second, NAVIGATED_BACK)"
            }));
            detach();
        }

        [Test]
        public void NativeStartFailureDetachesAndRethrows()
        {
            CheckpointBridge.StartNative = (identifier, parameters, callId, custom, factory) =>
            {
                _lastCallId = callId;
                throw new InvalidOperationException("start failed");
            };
            Assert.Throws<InvalidOperationException>(() => Start(_ => throw new AssertionException("Unexpected presentation")));
            CheckpointBridge.OnPaywallPresentationRequested(_lastCallId, "request", PaywallParams);
            _context.Drain();
            Assert.That(_native, Is.EqualTo(new[]
            {
                $"detachCheckpoint({_lastCallId}, null)",
                "completePaywallPresentation(request, NAVIGATED_BACK)"
            }));
        }

        [Test]
        public void PassingAfterCompletionCallsTheCallbackOnce()
        {
            var passes = 0;
            var detach = CheckpointBridge.Start("upgrade", _ => passes++,
                new CheckpointParams(paywallPresenter: _ => Task.FromResult(PaywallPresentationResult.Continued)));
            CheckpointBridge.OnPaywallPresentationRequested(_lastCallId, "request", PaywallParams);
            _context.Drain();
            CheckpointBridge.OnPassed(_lastCallId, Result().ToString());
            CheckpointBridge.OnPassed(_lastCallId, Result().ToString());
            _context.Drain();
            detach();
            Assert.That(passes, Is.EqualTo(1));
            Assert.That(_native, Is.EqualTo(new[] { "completePaywallPresentation(request, CONTINUED)" }));
        }

        [Test]
        public void UsesTypedAsyncGlobalErrorFactoryAndMapsPrimaryButtonTitle()
        {
            CheckpointError received = null;
            Checkpoints.SetErrorDialogFactory(async error =>
            {
                received = error;
                await Task.Yield();
                return CheckpointErrorDialogOutcome.Show(new CheckpointErrorDialog("Try again", "OK"));
            });
            var callId = StartWithParams(new CheckpointParams());
            Assert.That(_lastHasErrorDialogFactory, Is.True);
            CheckpointBridge.OnErrorDialogRequested(callId, "request", Error);
            Assert.That(received, Is.Null, "The factory runs on the Unity main thread, not the native one.");
            _context.Drain();
            Assert.That(received.Kind, Is.EqualTo(CheckpointErrorKind.FlowResultSyncFailed));
            Assert.That(received.Code, Is.EqualTo(10));
            Assert.That(received.Message, Is.EqualTo("Offline"));
            Assert.That(_native, Is.EqualTo(new[]
            {
                "resolveErrorDialog(request, {\"type\":\"show\",\"dialog\":{\"message\":\"Try again\",\"buttonTitle\":\"OK\"}})"
            }));
        }

        [Test]
        public void CapturesGlobalErrorFactoryAtStartAcrossReplacementAndClear()
        {
            var options = new CheckpointParams(errorDialogFactory: null);
            Checkpoints.SetErrorDialogFactory(_ => Task.FromResult(CheckpointErrorDialogOutcome.Suppress()));
            var first = StartWithParams(options);
            Assert.That(_lastHasErrorDialogFactory, Is.True);

            Checkpoints.SetErrorDialogFactory(_ => Task.FromResult(
                CheckpointErrorDialogOutcome.Show(new CheckpointErrorDialog("Replacement", "OK"))));
            var second = StartWithParams(options);
            Assert.That(_lastHasErrorDialogFactory, Is.True);

            Checkpoints.SetErrorDialogFactory(null);
            StartWithParams(options);
            Assert.That(_lastHasErrorDialogFactory, Is.False);

            CheckpointBridge.OnErrorDialogRequested(second, "two", Error);
            CheckpointBridge.OnErrorDialogRequested(first, "one", Error);
            _context.Drain();
            Assert.That(_native, Is.EqualTo(new[]
            {
                "resolveErrorDialog(two, {\"type\":\"show\",\"dialog\":{\"message\":\"Replacement\",\"buttonTitle\":\"OK\"}})",
                "resolveErrorDialog(one, {\"type\":\"suppress\"})"
            }));
        }

        [Test]
        public void PerCallFactoryOverridesOnlyItsOwnCall()
        {
            Checkpoints.SetErrorDialogFactory(_ => Task.FromResult(CheckpointErrorDialogOutcome.Suppress()));
            var overridden = StartWithParams(new CheckpointParams(
                errorDialogFactory: _ => Task.FromResult(CheckpointErrorDialogOutcome.UseDefault())));
            Assert.That(_lastHasErrorDialogFactory, Is.True);
            var inherited = StartWithParams(new CheckpointParams());
            Assert.That(_lastHasErrorDialogFactory, Is.True);

            CheckpointBridge.OnErrorDialogRequested(overridden, "override", Error);
            CheckpointBridge.OnErrorDialogRequested(inherited, "global", Error);
            _context.Drain();
            Assert.That(_native, Is.EqualTo(new[]
            {
                "resolveErrorDialog(override, {\"type\":\"useDefault\"})",
                "resolveErrorDialog(global, {\"type\":\"suppress\"})"
            }));
        }

        [Test]
        public void SubsystemRegistrationClearsGlobalErrorFactory()
        {
            Checkpoints.SetErrorDialogFactory(_ => Task.FromResult(CheckpointErrorDialogOutcome.Suppress()));
            typeof(CheckpointBridge).GetMethod("Reset",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, null);
            Assert.That(CheckpointBridge.ErrorDialogFactory, Is.Null);
        }

        [Test]
        public void ResolvesUseDefaultAndSuppressOutcomes()
        {
            var useDefault = StartWithFactory(_ => Task.FromResult(CheckpointErrorDialogOutcome.UseDefault()));
            var suppress = StartWithFactory(_ => Task.FromResult(CheckpointErrorDialogOutcome.Suppress()));
            CheckpointBridge.OnErrorDialogRequested(useDefault, "one", Error);
            CheckpointBridge.OnErrorDialogRequested(suppress, "two", Error);
            _context.Drain();
            Assert.That(_native, Is.EqualTo(new[]
            {
                "resolveErrorDialog(one, {\"type\":\"useDefault\"})",
                "resolveErrorDialog(two, {\"type\":\"suppress\"})"
            }));
        }

        [TestCase("flowCouldNotBeShown", CheckpointErrorKind.FlowCouldNotBeShown)]
        [TestCase("flowActionFailed", CheckpointErrorKind.FlowActionFailed)]
        [TestCase("flowResultSyncFailed", CheckpointErrorKind.FlowResultSyncFailed)]
        [TestCase("somethingNew", CheckpointErrorKind.Unknown)]
        public void MapsNativeErrorKindForDialogFactory(string kind, CheckpointErrorKind expected)
        {
            CheckpointError received = null;
            var callId = StartWithFactory(error =>
            {
                received = error;
                return Task.FromResult(CheckpointErrorDialogOutcome.UseDefault());
            });
            CheckpointBridge.OnErrorDialogRequested(callId, "request", new JSONObject { ["kind"] = kind, ["code"] = 1, ["message"] = "m" }.ToString());
            _context.Drain();
            Assert.That(received.Kind, Is.EqualTo(expected));
        }

        [Test]
        public void FallsBackToDefaultWhenFactoryFailsOrReturnsInvalidContent()
        {
            var ids = new[]
            {
                StartWithFactory(_ => throw new InvalidOperationException("sync")),
                StartWithFactory(_ => Task.FromException<CheckpointErrorDialogOutcome>(new InvalidOperationException("faulted"))),
                StartWithFactory(_ => null),
                StartWithFactory(_ => Task.FromResult<CheckpointErrorDialogOutcome>(null)),
                StartWithFactory(_ => Task.FromResult(CheckpointErrorDialogOutcome.Show(new CheckpointErrorDialog("", "OK")))),
                StartWithFactory(_ => Task.FromResult(CheckpointErrorDialogOutcome.Show(new CheckpointErrorDialog("Try again", null))))
            };
            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("default checkpoint error dialog.*sync"));
            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("default checkpoint error dialog.*faulted"));
            for (var i = 0; i < ids.Length; i++) CheckpointBridge.OnErrorDialogRequested(ids[i], $"request-{i}", Error);
            _context.Drain();
            Assert.That(_native, Is.EqualTo(Enumerable.Range(0, ids.Length)
                .Select(i => $"resolveErrorDialog(request-{i}, {{\"type\":\"useDefault\"}})")));
        }

        [Test]
        public void DetachWhileFactoryIsPendingPreventsALateResolution()
        {
            var response = new TaskCompletionSource<CheckpointErrorDialogOutcome>();
            var invoked = false;
            var callId = StartWithFactory(_ =>
            {
                invoked = true;
                return response.Task;
            });
            CheckpointBridge.OnErrorDialogRequested(callId, "request", Error);
            _context.Drain();
            Assert.That(invoked, Is.True);
            _detachers.Single()();
            response.SetResult(CheckpointErrorDialogOutcome.Suppress());
            _context.Drain();
            Assert.That(_native, Is.EqualTo(new[] { $"detachCheckpoint({callId}, null)" }));
        }

        [Test]
        public void DetachDefaultsQueuedAndLateErrorRequestsWithoutCallingTheFactory()
        {
            var called = false;
            var callId = StartWithFactory(_ =>
            {
                called = true;
                return Task.FromResult(CheckpointErrorDialogOutcome.Suppress());
            });
            CheckpointBridge.OnErrorDialogRequested(callId, "queued", Error);
            _detachers.Single()();
            CheckpointBridge.OnErrorDialogRequested(callId, "late", Error);
            _context.Drain();
            Assert.That(called, Is.False);
            // Native already resolved the queued request with the default dialog when the call detached.
            Assert.That(_native, Is.EqualTo(new[]
            {
                $"detachCheckpoint({callId}, null)",
                "resolveErrorDialog(late, {\"type\":\"useDefault\"})"
            }));
        }

        [Test]
        public void ErrorRequestsAreStillAnsweredWhenTheCallEndsOnItsOwn()
        {
            var pending = new TaskCompletionSource<CheckpointErrorDialogOutcome>();
            var calls = 0;
            var detach = CheckpointBridge.Start("upgrade", _ => { }, new CheckpointParams(
                paywallPresenter: _ => Task.FromResult(PaywallPresentationResult.NavigatedBack),
                errorDialogFactory: _ =>
                {
                    calls++;
                    return pending.Task;
                }));
            _detachers.Add(detach);
            var callId = _lastCallId;
            CheckpointBridge.OnErrorDialogRequested(callId, "pending", Error);
            _context.Drain();
            CheckpointBridge.OnPaywallPresentationRequested(callId, "paywall", PaywallParams);
            CheckpointBridge.OnErrorDialogRequested(callId, "queued", Error);
            // Backing out ends the call before the queued error request runs.
            _context.Drain();
            pending.SetResult(CheckpointErrorDialogOutcome.Suppress());
            _context.Drain();
            Assert.That(calls, Is.EqualTo(1));
            Assert.That(_native, Is.EqualTo(new[]
            {
                "completePaywallPresentation(paywall, NAVIGATED_BACK)",
                "resolveErrorDialog(queued, {\"type\":\"useDefault\"})",
                "resolveErrorDialog(pending, {\"type\":\"suppress\"})"
            }));
        }

        [Test]
        public void ConcurrentCallsKeepTheirErrorFactoriesSeparate()
        {
            var first = StartWithFactory(_ => Task.FromResult(CheckpointErrorDialogOutcome.Suppress()));
            var second = StartWithFactory(_ => Task.FromResult(CheckpointErrorDialogOutcome.UseDefault()));
            Assert.That(first, Is.Not.EqualTo(second));
            CheckpointBridge.OnErrorDialogRequested(second, "two", Error);
            CheckpointBridge.OnErrorDialogRequested(first, "one", Error);
            _context.Drain();
            Assert.That(_native, Is.EqualTo(new[]
            {
                "resolveErrorDialog(two, {\"type\":\"useDefault\"})",
                "resolveErrorDialog(one, {\"type\":\"suppress\"})"
            }));
        }

        [Test]
        public void NativeStartupErrorReleasesTheFactoryAndDefaultsLateRequests()
        {
            var callId = StartWithFactory(_ => Task.FromResult(CheckpointErrorDialogOutcome.Suppress()));
            CheckpointBridge.OnError(callId, "NOT_CONFIGURED", "Not configured.");
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error, "[RevenueCatUI] Checkpoint could not be started (NOT_CONFIGURED): Not configured.");
            _context.Drain();
            CheckpointBridge.OnErrorDialogRequested(callId, "request", Error);
            _context.Drain();
            Assert.That(_native, Is.EqualTo(new[] { "resolveErrorDialog(request, {\"type\":\"useDefault\"})" }));
        }

        [Test]
        public void EditorDoesNotPretendToPassCheckpoints()
        {
            Assert.Throws<PlatformNotSupportedException>(() => Checkpoints.Checkpoint("upgrade", _ => Assert.Fail()));
        }
    }
}
