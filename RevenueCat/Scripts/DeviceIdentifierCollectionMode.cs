public partial class Purchases
{
    /// <summary>
    /// Which device identifiers the SDK collects and sends on its own.
    /// <see cref="Purchases.CollectDeviceIdentifiers"/> collects them in every mode.
    /// </summary>
    public sealed class DeviceIdentifierCollectionMode
    {
        /// <summary>
        /// When setting the identifier for an attribution network, for example with <see cref="Purchases.SetAdjustID"/>
        /// or <see cref="Purchases.SetAppsflyerID"/>, the SDK also collects device identifiers like the IDFA, IDFV,
        /// Android advertising ID or IP, if available, and sends them to RevenueCat. Some attribution networks need them
        /// to attribute installs and re-installs. On iOS, the SDK also sends the IDFV in the
        /// <c>X-Apple-Device-Identifier</c> header of its requests.
        ///
        /// This is the default.
        /// </summary>
        public static readonly DeviceIdentifierCollectionMode Automatic = new DeviceIdentifierCollectionMode("AUTOMATIC");

        /// <summary>
        /// iOS only: the SDK only sends the IDFV in the <c>X-Apple-Device-Identifier</c> header of its requests, and
        /// only collects device identifiers when calling <see cref="Purchases.CollectDeviceIdentifiers"/>.
        /// Same as <see cref="ManualOnly"/> on Android.
        /// </summary>
        public static readonly DeviceIdentifierCollectionMode Functional = new DeviceIdentifierCollectionMode("FUNCTIONAL");

        /// <summary>
        /// The SDK sends no device identifiers on its own, and only collects them when calling
        /// <see cref="Purchases.CollectDeviceIdentifiers"/>.
        ///
        /// On iOS, StoreKit 1 purchases made with a StoreKit Configuration file fail in this mode: RevenueCat needs the
        /// <c>X-Apple-Device-Identifier</c> header to validate those receipts. Use <see cref="Functional"/> to keep
        /// sending it.
        /// </summary>
        public static readonly DeviceIdentifierCollectionMode ManualOnly = new DeviceIdentifierCollectionMode("MANUAL_ONLY");

        internal string Value { get; }

        private DeviceIdentifierCollectionMode(string value)
        {
            Value = value;
        }

        public override string ToString()
        {
            return Value;
        }

        public override bool Equals(object obj) => obj is DeviceIdentifierCollectionMode other && other.Value == Value;
        public override int GetHashCode() => Value?.GetHashCode() ?? 0;
        public static bool operator ==(DeviceIdentifierCollectionMode a, DeviceIdentifierCollectionMode b) => Equals(a, b);
        public static bool operator !=(DeviceIdentifierCollectionMode a, DeviceIdentifierCollectionMode b) => !Equals(a, b);
    }
}
