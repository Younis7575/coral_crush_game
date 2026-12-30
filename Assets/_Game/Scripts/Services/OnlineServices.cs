using System;

namespace EndlessRunner
{
    /// <summary>
    /// Boundaries for services that need an account, a server or a store listing. This version ships without any
    /// of them: every property is null, nothing contacts a network, and no screen offers these features.
    /// To add one, implement its interface in a separate assembly, assign it here before the scene loads, add the
    /// matching interface to the game and update the privacy text and the Play Console data safety form.
    /// </summary>
    public static class OnlineServices
    {
        public static IRewardedAds Ads { get; set; }
        public static IStore Store { get; set; }
        public static IAnalytics Analytics { get; set; }
        public static ICrashReports Crashes { get; set; }
        public static ICloudSave Cloud { get; set; }
    }

    /// <summary>Rewarded video. The reward may only be paid from <c>finished(true)</c>.</summary>
    public interface IRewardedAds { bool Ready { get; } void Show(string placement, Action<bool> finished); }
    /// <summary>Real money purchases. Pay out only after the receipt has been verified, using the order id as the transaction id.</summary>
    public interface IStore { bool Available { get; } string PriceOf(string productId); void Buy(string productId, Action<string> verifiedOrder, Action<string> failed); }
    /// <summary>Usage events. Requires the player's consent where the law asks for it.</summary>
    public interface IAnalytics { bool Consent { get; set; } void Log(string name, string parameter = null); }
    /// <summary>Crash reporting.</summary>
    public interface ICrashReports { void Report(Exception e); }
    /// <summary>Copies the database to the player's account.</summary>
    public interface ICloudSave { void Upload(string databaseFile, Action<bool> done); void Download(string targetFile, Action<bool> done); }
}
