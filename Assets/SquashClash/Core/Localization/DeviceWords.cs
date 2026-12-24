namespace SquashClash.Core.Localization
{
    // What the texts call the player's phone and its browser. The editor and the tests read the iPhone's, as every build did before Android.
    internal static class DeviceWords
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        internal const string PhoneEs = "teléfono", PhoneEn = "phone", BrowserEs = "el navegador", BrowserEn = "your browser";
#else
        internal const string PhoneEs = "iPhone", PhoneEn = "iPhone", BrowserEs = "Safari", BrowserEn = "Safari";
#endif
    }
}
