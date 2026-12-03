using System;
using RevenueCat.SimpleJSON;

public partial class Purchases
{
    /// <summary>
    /// A reward configured for an ad unit, before an ad is shown. Switch on the concrete subtype
    /// to read its fields. Use <see cref="VerifiedReward"/> for rewards actually granted after verification.
    /// </summary>
    public abstract class AdRewardConfiguration
    {
        private AdRewardConfiguration() { }

        /// <summary> A configured virtual currency reward. </summary>
        public sealed class VirtualCurrency : AdRewardConfiguration
        {
            /// The virtual currency code.
            public readonly string Code;

            /// The configured reward amount.
            public readonly int Amount;

            internal VirtualCurrency(string code, int amount)
            {
                Code = code;
                Amount = amount;
            }

            public override string ToString() =>
                $"{nameof(VirtualCurrency)}({nameof(Code)}: {Code}, {nameof(Amount)}: {Amount})";
        }

        /// <summary> A configured entitlement reward. </summary>
        public sealed class Entitlement : AdRewardConfiguration
        {
            /// The entitlement identifier.
            public readonly string Identifier;

            /// The duration for which access will be granted, rather than an expiration date.
            public readonly TimeSpan Duration;

            internal Entitlement(string identifier, TimeSpan duration)
            {
                Identifier = identifier;
                Duration = duration;
            }

            public override string ToString() =>
                $"{nameof(Entitlement)}({nameof(Identifier)}: {Identifier}, {nameof(Duration)}: {Duration})";
        }

        /// <summary> A configured reward that this SDK version cannot represent. </summary>
        public sealed class Unsupported : AdRewardConfiguration
        {
            private Unsupported() { }
            public static Unsupported Instance { get; } = new Unsupported();

            public override string ToString() => nameof(Unsupported);
        }

        /// <summary>
        /// Maps a validated reward from purchases-hybrid-common. Null values return null;
        /// unknown types and values outside Unity's numeric ranges return <see cref="Unsupported"/>.
        /// </summary>
        public static AdRewardConfiguration FromJson(JSONNode response)
        {
            if (response == null || response.IsNull) return null;

            switch ((string)response["type"])
            {
                case "virtual_currency":
                    // iOS uses a 64-bit Int; Unity's currency amounts are 32-bit.
                    var amount = response["amount"].AsDouble;
                    if (amount > int.MaxValue) return Unsupported.Instance;
                    return new VirtualCurrency(response["code"], response["amount"].AsInt);
                case "entitlement":
                    // Unity 2022.3's TimeSpan.FromSeconds rounds to milliseconds.
                    var ticks = Math.Round(response["durationSeconds"].AsDouble * TimeSpan.TicksPerSecond);
                    // Native durations can exceed TimeSpan's range.
                    if (ticks >= long.MaxValue) return Unsupported.Instance;
                    return new Entitlement(response["identifier"], TimeSpan.FromTicks(checked((long)ticks)));
                default:
                    return Unsupported.Instance;
            }
        }
    }
}
