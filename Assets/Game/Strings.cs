using System.Collections.Generic;
using UnityEngine;

namespace EchoLocation.Game
{
    public enum StringKey
    {
        Title,
        StartButton,
        HeadphonesNotice,
        PauseResume,
        PauseQuit,
        SoundLabel,
        SoundWaterDrop,
        SoundSonar,
        SoundGlassBell,
        LevelTitle,
        WaveCounter,
        LevelComplete,
        AllLevelsComplete,
        WavesUsed,
        NextLevel,
        PlayAgain,
        Retry,
        RestartLevel,
        KeyCounter,
        TouchedRed,
        Paused,
        SignalLost,
        RedIsDeadly,
        TouchedRedOnLevel,
        TryAgain,
        Menu,
        HudLevel,
        LevelChoice,
        ThreeStarsAt,
        StarTotal,
        ChooseLevel,
        LevelTileNumber,
        MoreLevels,
        LoadingLevels,
        StarsForLevel,
        GetMoreStars,
        GetOneMoreStar,
        DownloadingLevels,
        NoNewLevels,
        NoConnection,
        NeedsGameUpdate,
        LevelsAdded,
        PagePrev,
        PageNext,
        ConnectToDownload,
        ConnectToOpen,
        YouAreOffline,
        ConnectSoon,
        Ok,
        Settings,
        ExitTwinkleLabel,
        SwitchOn,
        SwitchOff,
        PackLevels,
        PackComingOn,
        PackComingSoon,
        PackOutToday,
        PackOutSince,
        PackEarlyAccess,
        PackEarlyAccessLastDay,
        PackFreeWithAd,
        PackFreeAfterLevel,
        PassLevelToStart,
        PassedOf,
        WaveCounterLimit,
        DoorCountdown,
        OutOfWaves,
        OutOfWavesOnLevel,
        QuitGame,
        Caught,
        CaughtOnLevel,
        CaughtDetail,
        DeadZone,
        DeadZoneOnLevel,
        DeadZoneDetail,
        PackFree,
        PackOutAfter,
        BuyPack,
        BuyPackNoPrice,
        GetLevels,
        LevelsAreOut,
        LevelsOutTomorrow,
        LevelsOutInDays,
        ComeBackLevelWaits,
        ComeBackQuiet,
        ComeBackLightUp,
        Notifications,
        NotificationChannel,
        NotificationChannelAbout,
        WatchAdToOpen,
        AdNotFinished,
        StoreUnavailable,
        PurchasePending,
        PurchaseFailed,
        RestorePurchases,
        PurchasesRestored,
        NothingToRestore,
        Privacy,
    }

    // One table per language. v1 ships English only (docs/DECISIONS.md), but
    // the lookup already resolves by system locale with an English fallback,
    // so adding a language later is "add a table to ByLanguage", not a
    // rewrite - this is the phase-6 gate, not the string count.
    public static class Strings
    {
        private static readonly Dictionary<StringKey, string> English = new()
        {
            { StringKey.Title, "Echolocation" },
            { StringKey.StartButton, "Start" },
            { StringKey.HeadphonesNotice, "Headphones required" },
            { StringKey.PauseResume, "Resume" },
            { StringKey.PauseQuit, "Quit to menu" },
            { StringKey.SoundLabel, "Sound" },
            { StringKey.SoundWaterDrop, "Water drop" },
            { StringKey.SoundSonar, "Sonar" },
            { StringKey.SoundGlassBell, "Glass bell" },
            // {0} level number, {1} level name.
            { StringKey.LevelTitle, "Level {0}: {1}" },
            { StringKey.WaveCounter, "Waves {0:00}" },
            { StringKey.LevelComplete, "Level complete" },
            { StringKey.AllLevelsComplete, "All levels complete" },
            { StringKey.WavesUsed, "Waves used {0:00}" },
            { StringKey.NextLevel, "Next level" },
            { StringKey.PlayAgain, "Play again" },
            { StringKey.Retry, "Retry" },
            { StringKey.RestartLevel, "Restart" },
            // {0} keys picked up, {1} keys in the level.
            { StringKey.KeyCounter, "Keys {0} / {1}" },
            { StringKey.TouchedRed, "Red is deadly. Try again" },
            { StringKey.Paused, "Paused" },
            { StringKey.SignalLost, "Signal lost" },
            { StringKey.RedIsDeadly, "Red is deadly" },
            // {0} level number.
            { StringKey.TouchedRedOnLevel, "You touched red · Level {0:00}" },
            { StringKey.TryAgain, "Try again" },
            { StringKey.Menu, "Menu" },
            // In-game top-left line: {0} level number, {1} level name.
            { StringKey.HudLevel, "Lvl {0:00} · {1}" },
            // Start screen level picker: {0} level number.
            { StringKey.LevelChoice, "Level {0:00}" },
            // {0} waves needed for three stars.
            { StringKey.ThreeStarsAt, "3 stars at {0:00}" },
            // {0} stars earned, {1} stars possible.
            { StringKey.StarTotal, "{0} / {1}" },
            // Level select screen title.
            { StringKey.ChooseLevel, "Choose level" },
            // Level select tile: {0} level number.
            { StringKey.LevelTileNumber, "{0:00}" },
            // Downloading the next level pack (CloudLevels).
            { StringKey.MoreLevels, "More levels" },
            { StringKey.LoadingLevels, "Loading..." },
            // A tenth level short of stars: {0} won of {1} for level {2};
            // then {0} still to win in levels {1}.
            { StringKey.StarsForLevel, "{0} of {1} stars for level {2}" },
            { StringKey.GetMoreStars, "Get {0} more stars in levels {1}" },
            { StringKey.GetOneMoreStar, "Get 1 more star in levels {0}" },
            // {0} levels here of {1}.
            { StringKey.DownloadingLevels, "Downloading {0} of {1}" },
            { StringKey.NoNewLevels, "No new levels yet" },
            { StringKey.NoConnection, "No connection" },
            { StringKey.NeedsGameUpdate, "Update the game" },
            // {0} levels added.
            { StringKey.LevelsAdded, "+{0} levels" },
            // Level select page buttons.
            { StringKey.PagePrev, "<" },
            { StringKey.PageNext, ">" },
            // Box shown when MORE LEVELS finds no internet.
            { StringKey.ConnectToDownload, "Turn on Wi-Fi or mobile data to download new levels" },
            // The same box when ten levels need an ad.
            { StringKey.ConnectToOpen, "Turn on Wi-Fi or mobile data to open these levels" },
            // Reminder when the game opens without internet (Gor's words).
            { StringKey.YouAreOffline, "You're offline" },
            { StringKey.ConnectSoon, "Connect soon to keep playing" },
            { StringKey.Ok, "OK" },
            // Settings screen (start menu and pause menu).
            { StringKey.Settings, "Settings" },
            // The exit's twinkle every 2.5 s: "Exit twinkle: On".
            { StringKey.ExitTwinkleLabel, "Exit twinkle" },
            { StringKey.SwitchOn, "On" },
            { StringKey.SwitchOff, "Off" },
            // Level packs box (PackOfferPanel). {0} level range "41-80".
            { StringKey.PackLevels, "Levels {0}" },
            // {0} release day "5 Jan".
            { StringKey.PackComingOn, "Coming {0}" },
            { StringKey.PackComingSoon, "Coming soon" },
            { StringKey.PackOutToday, "Out today" },
            { StringKey.PackOutSince, "Out since {0}" },
            // [ad] is where the gold ad sign goes (AdSign); the word "ad" is
            // not shown anywhere (Gor, 23 Dec). {0} "Out today" or "Out since
            // 19 Jan", {1} days until ads open its levels.
            { StringKey.PackEarlyAccess, "{0} · free with [ad] in {1} days" },
            { StringKey.PackEarlyAccessLastDay, "{0} · free with [ad] tomorrow" },
            { StringKey.PackFreeWithAd, "{0} · one [ad] per ten levels" },
            // The last level before the pack isn't passed yet; {1} its number.
            { StringKey.PackFreeAfterLevel, "{0} · free with [ad] after level {1}" },
            { StringKey.PassLevelToStart, "Pass level {0} to start this pack" },
            { StringKey.PassedOf, "{0} of {1}" },
            { StringKey.PackFree, "Free" },
            // {0} "Out since 2 Feb", {1} the levels before it "41-80".
            { StringKey.PackOutAfter, "Out now · after {0}" },
            // {0} store price "$2.99".
            { StringKey.BuyPack, "Buy {0}" },
            { StringKey.BuyPackNoPrice, "Buy" },
            { StringKey.GetLevels, "Get levels {0}" },
            // The notifications on a release day and before it; {0} "41-80", {1} days.
            { StringKey.LevelsAreOut, "Levels {0} are out!" },
            { StringKey.LevelsOutTomorrow, "Levels {0} come out tomorrow" },
            { StringKey.LevelsOutInDays, "Levels {0} come out in {1} days" },
            // The notifications when nobody played for 3, 7 and 14 days; {0} the next level.
            { StringKey.ComeBackLevelWaits, "Level {0} is waiting for you" },
            { StringKey.ComeBackQuiet, "It's quiet in the dark. Ready for level {0}?" },
            { StringKey.ComeBackLightUp, "Come back and light up level {0}" },
            { StringKey.Notifications, "Notifications" },
            { StringKey.NotificationChannel, "New levels and reminders" },
            { StringKey.NotificationChannelAbout, "Tells you when new levels come out, and reminds you to play" },
            // On a button that plays the ad for ten levels; {0} "21-30" (BlockAd).
            { StringKey.WatchAdToOpen, "Watch to open {0}" },
            { StringKey.AdNotFinished, "Watch to the end to open them" },
            { StringKey.StoreUnavailable, "Store not available. Try again soon" },
            { StringKey.PurchasePending, "Payment pending. The pack opens when it clears" },
            { StringKey.PurchaseFailed, "Purchase did not go through" },
            { StringKey.RestorePurchases, "Restore purchases" },
            { StringKey.PurchasesRestored, "Purchases restored" },
            { StringKey.NothingToRestore, "No purchases found" },
            { StringKey.Privacy, "Privacy" },
            // Wave counter with a limit: {0} used, {1} allowed.
            { StringKey.WaveCounterLimit, "Waves {0:00} / {1:00}" },
            { StringKey.DoorCountdown, "Door {0}" },
            { StringKey.OutOfWaves, "Out of waves" },
            // {0} waves allowed, {1} level number.
            { StringKey.OutOfWavesOnLevel, "All {0} waves used · Level {1:00}" },
            // Touched by a hunter. {0} level number.
            { StringKey.Caught, "It caught you" },
            { StringKey.CaughtOnLevel, "A hunter touched you · Level {0:00}" },
            { StringKey.CaughtDetail, "A hunter touched you" },
            // Still inside a dead zone when it struck. {0} level number.
            { StringKey.DeadZone, "Too slow" },
            { StringKey.DeadZoneOnLevel, "The room struck · Level {0:00}" },
            { StringKey.DeadZoneDetail, "The room struck" },
            // Start menu: closes the game (not shown on iOS).
            { StringKey.QuitGame, "Quit" },
        };

        private static readonly Dictionary<SystemLanguage, Dictionary<StringKey, string>> ByLanguage = new()
        {
            { SystemLanguage.English, English },
        };

        public static SystemLanguage CurrentLanguage { get; } = Resolve(Application.systemLanguage);

        public static string Get(StringKey key)
        {
            var table = ByLanguage.TryGetValue(CurrentLanguage, out var t) ? t : English;
            return table.TryGetValue(key, out var s) ? s : English[key];
        }

        public static string Format(StringKey key, params object[] args) => string.Format(Get(key), args);

        private static SystemLanguage Resolve(SystemLanguage systemLanguage) =>
            ByLanguage.ContainsKey(systemLanguage) ? systemLanguage : SystemLanguage.English;
    }
}
