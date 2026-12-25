using EchoLocation.Game;

namespace EchoLocation.EditorTools
{
    // Every way a player meets the cloud (Gor, 25 Dec). The days are the
    // stories' own, whatever the real release days are.
    public static class StoryList
    {
        private const string Jan15 = "2027-01-15", Jan20 = "2027-01-20";

        private static readonly string[] NoDay = { null, null };
        private static readonly string[] First = { Jan15, null };
        private static readonly string[] Two = { Jan15, Jan20 };
        private static readonly string[] Five = { Jan15, Jan20, "2027-02-03", "2027-02-17", "2027-03-03" };

        private const string Buy = "BUY $2.99";
        private const string Get41 = "GET LEVELS 41-80";
        private const string Get81 = "GET LEVELS 81-120";
        private const string Out41 = "LEVELS 41-80", Out81 = "LEVELS 81-120";
        private const string Coming81 = "LEVELS 81-120|COMING 20 JAN";
        private const string After41 = "LEVELS 81-120|OUT NOW · AFTER 41-80";
        private const string OnePerTen = "OUT SINCE 15 JAN · ONE [ad] PER TEN LEVELS";
        private const string Nothing = "NO NEW LEVELS YET";

        private static string Pass(int level, int passed) => $"PASS LEVEL {level} TO START THIS PACK|{passed} OF {level}";

        public static readonly Story[] All =
        {
            new Story("Joined before the release, passed all 40 in time",
                new StoryStep { Day = "2026-12-26", Passed = 10, Days = NoDay, See = new[] { Out41, "COMING SOON" }, Then = "There is no release day yet." },
                new StoryStep { Day = "2027-01-01", Passed = 25, Days = First, See = new[] { Out41, "COMING 15 JAN" }, Then = "The day was named in the cloud. The game wasn't updated." },
                new StoryStep
                {
                    Day = Jan15, Passed = 40, Days = Two, See = new[] { Out41, "OUT TODAY · FREE WITH [ad] IN 7 DAYS", Coming81 }, Button = Buy, ButtonLoads = 80,
                    Then = "This player doesn't buy. You can press BUY to see 41-80 load; the next step starts without them.",
                },
                new StoryStep
                {
                    Day = "2027-01-22", Passed = 40, Days = Two, See = new[] { Out41, OnePerTen, After41 }, Button = Get41, ButtonLoads = 80,
                    Then = "Press GET LEVELS: 41-80 load free. Level 41 then asks for an ad, and so does each next ten.",
                },
                new StoryStep
                {
                    Day = "2027-01-23", Passed = 45, Loaded = new[] { "2027-01-22" }, Days = Two, Button = Buy, ButtonLoads = 120,
                    See = new[] { Out81, "OUT SINCE 20 JAN · FREE WITH [ad] IN 6 DAYS", Pass(80, 45) }, Then = "The week for 81-120 counts from 22 January, when 41-80 were loaded.",
                },
                new StoryStep
                {
                    Day = "2027-02-05", Passed = 80, Loaded = new[] { "2027-01-22" }, Days = Two, Button = Get81, ButtonLoads = 120,
                    See = new[] { Out81, "OUT SINCE 20 JAN · ONE [ad] PER TEN LEVELS" }, Then = "Press GET LEVELS: 81-120 load free.",
                }),

            new Story("Joined before the release, didn't pass 40 by that day",
                new StoryStep
                {
                    Day = Jan15, Passed = 23, Days = Two, See = new[] { Out41, "OUT TODAY · FREE WITH [ad] IN 7 DAYS", Pass(40, 23), Coming81 }, Button = Buy, ButtonLoads = 80,
                    Then = "This player can buy, but doesn't.",
                },
                new StoryStep
                {
                    Day = "2027-01-22", Passed = 30, Days = Two, See = new[] { Out41, "OUT SINCE 15 JAN · FREE WITH [ad] AFTER LEVEL 40", Pass(40, 30), After41 }, Button = Buy, ButtonLoads = 80,
                    Then = "The week is over, but level 40 isn't passed: still BUY.",
                },
                new StoryStep
                {
                    Day = "2027-02-10", Passed = 40, Days = Two, See = new[] { Out41, OnePerTen, After41 }, Button = Get41, ButtonLoads = 80,
                    Then = "Level 40 is passed: GET LEVELS loads them free.",
                }),

            new Story("Joined before the release, buys",
                new StoryStep
                {
                    Day = Jan15, Passed = 5, Days = Two, See = new[] { Out41, "OUT TODAY · FREE WITH [ad] IN 7 DAYS", Pass(40, 5), Coming81 }, Button = Buy, ButtonLoads = 80,
                    Then = "Press BUY: 41-80 load, even at level 5. They still open in order.",
                },
                new StoryStep
                {
                    Day = "2027-01-18", Passed = 40, Loaded = new[] { Jan15 }, Bought = 1, Days = Two, Do = StoryStep.PressStart, StartPlays = true,
                    Then = "Level 41 plays with no ad, because the pack is bought.",
                },
                new StoryStep { Day = "2027-01-18", Passed = 40, Loaded = new[] { Jan15 }, Bought = 1, Days = Two, See = new[] { Out81, "COMING 20 JAN" } },
                new StoryStep
                {
                    Day = Jan20, Passed = 45, Loaded = new[] { Jan15 }, Bought = 1, Days = Two, Button = Buy, ButtonLoads = 120,
                    See = new[] { Out81, "OUT TODAY · FREE WITH [ad] IN 7 DAYS", Pass(80, 45) }, Then = "Press BUY: 81-120 load.",
                },
                new StoryStep { Day = "2027-01-21", Passed = 45, Loaded = new[] { Jan15, Jan20 }, Bought = 2, Days = Two, See = new[] { Nothing } }),

            new Story("Joined between the first and the second release",
                new StoryStep
                {
                    Day = "2027-01-17", Joined = "2027-01-17", Days = Two, Button = Buy, ButtonLoads = 80,
                    See = new[] { Out41, "OUT SINCE 15 JAN · FREE WITH [ad] IN 7 DAYS", Pass(40, 0), Coming81 }, Then = "The week counts from the day this player joined.",
                },
                new StoryStep
                {
                    Day = Jan20, Joined = "2027-01-17", Passed = 20, Days = Two, Button = Buy, ButtonLoads = 80,
                    See = new[] { Out41, "OUT SINCE 15 JAN · FREE WITH [ad] IN 4 DAYS", Pass(40, 20), After41 }, Then = "81-120 are out too, but only after 41-80.",
                },
                new StoryStep
                {
                    Day = "2027-01-23", Joined = "2027-01-17", Passed = 35, Days = Two, Button = Buy, ButtonLoads = 80,
                    See = new[] { Out41, "OUT SINCE 15 JAN · FREE WITH [ad] TOMORROW", Pass(40, 35), After41 },
                },
                new StoryStep
                {
                    Day = "2027-01-24", Joined = "2027-01-17", Passed = 40, Days = Two, See = new[] { Out41, OnePerTen, After41 }, Button = Get41, ButtonLoads = 80,
                    Then = "Press GET LEVELS: 41-80 load free.",
                },
                new StoryStep
                {
                    Day = "2027-01-24", Joined = "2027-01-17", Passed = 40, Loaded = new[] { "2027-01-24" }, Days = Two, Button = Buy, ButtonLoads = 120,
                    See = new[] { Out81, "OUT SINCE 20 JAN · FREE WITH [ad] IN 7 DAYS", Pass(80, 40) }, Then = "A new week starts for 81-120.",
                }),

            new Story("Joined after 5 releases",
                new StoryStep
                {
                    Day = "2027-03-10", Joined = "2027-03-10", Days = Five, Button = Buy, ButtonLoads = 80,
                    See = new[]
                    {
                        Out41, "OUT SINCE 15 JAN · FREE WITH [ad] IN 7 DAYS", Pass(40, 0), After41,
                        "LEVELS 121-160|OUT NOW · AFTER 81-120", "LEVELS 161-200|OUT NOW · AFTER 121-160",
                    },
                    Then = "Only four lines fit, so 201-240 isn't listed yet.",
                },
                new StoryStep
                {
                    Day = "2027-03-17", Joined = "2027-03-10", Passed = 40, Days = Five, Button = Get41, ButtonLoads = 80,
                    See = new[]
                    {
                        Out41, OnePerTen, After41, "LEVELS 121-160|OUT NOW · AFTER 81-120", "LEVELS 161-200|OUT NOW · AFTER 121-160", "LEVELS 201-240|OUT NOW · AFTER 161-200",
                    },
                },
                new StoryStep
                {
                    Day = "2027-03-24", Joined = "2027-03-10", Passed = 80, Loaded = new[] { "2027-03-17" }, Days = Five, Button = Get81, ButtonLoads = 120,
                    See = new[] { Out81, "OUT SINCE 20 JAN · ONE [ad] PER TEN LEVELS", "LEVELS 121-160|OUT NOW · AFTER 81-120" }, Then = "The free way: one pack a week at most.",
                },
                new StoryStep
                {
                    Day = "2027-03-10", Joined = "2027-03-10", Loaded = new[] { "2027-03-10" }, Bought = 1, Days = Five, Button = Buy, ButtonLoads = 120,
                    See = new[] { Out81, "OUT SINCE 20 JAN · FREE WITH [ad] IN 7 DAYS", Pass(80, 0) },
                    Then = "The other way: buying. All five can be bought on one day, one after the other. Press BUY, open MORE LEVELS again, and so on.",
                },
                new StoryStep
                {
                    Day = "2027-03-10", Joined = "2027-03-10", Loaded = new[] { "2027-03-10", "2027-03-10", "2027-03-10", "2027-03-10", "2027-03-10" }, Bought = 5, Days = Five,
                    See = new[] { Nothing }, Then = "All 240 levels are in the level list.",
                }),

            new Story("Payment goes wrong",
                new StoryStep
                {
                    Day = Jan15, Passed = 40, Days = Two, Payment = PurchaseOutcome.Cancelled, See = new[] { Out41 }, Button = Buy, ButtonSays = "OUT TODAY",
                    Then = "Press BUY. The player cancels the payment: nothing loads, and BUY stays.",
                },
                new StoryStep
                {
                    Day = Jan15, Passed = 40, Days = Two, Payment = PurchaseOutcome.Failed, See = new[] { Out41 }, Button = Buy, ButtonSays = "PURCHASE DID NOT GO THROUGH",
                    Then = "Press BUY. It says: Purchase did not go through.",
                },
                new StoryStep
                {
                    Day = Jan15, Passed = 40, Days = Two, Payment = PurchaseOutcome.Unavailable, See = new[] { Out41 }, Button = Buy, ButtonSays = "STORE NOT AVAILABLE. TRY AGAIN SOON",
                    Then = "Press BUY. It says: Store not available. Try again soon.",
                },
                new StoryStep
                {
                    Day = Jan15, Passed = 40, Days = Two, Payment = PurchaseOutcome.Pending, See = new[] { Out41 }, Button = Buy,
                    ButtonSays = "PAYMENT PENDING. THE PACK OPENS WHEN IT CLEARS", Then = "Press BUY. It says: Payment pending. The pack opens when it clears.",
                },
                new StoryStep
                {
                    Day = "2027-01-16", Passed = 40, Bought = 1, Days = Two, LoadsAtOnce = 80,
                    Then = "The payment cleared. MORE LEVELS loads 41-80 at once, without BUY.",
                }),

            new Story("Deleted the data, or has a new phone",
                new StoryStep
                {
                    Day = "2027-01-16", Joined = "2027-01-16", Bought = 1, Days = Two, LoadsAtOnce = 80,
                    Then = "Bought before: MORE LEVELS loads 41-80 again without paying. The stars are gone.",
                },
                new StoryStep
                {
                    Day = "2027-01-10", Joined = "2027-01-10", Bought = 1, Days = Two, See = new[] { Out41, "COMING 15 JAN" },
                    Then = "Bought before, but the release day was moved: it waits for the day. This was the mistake on your phone.",
                },
                new StoryStep
                {
                    Day = "2027-01-25", Joined = "2027-01-25", Days = Two, Button = Buy, ButtonLoads = 80,
                    See = new[] { Out41, "OUT SINCE 15 JAN · FREE WITH [ad] IN 7 DAYS", Pass(40, 0), After41 }, Then = "Never bought: the stars are gone and the week starts again.",
                }),

            new Story("Ads",
                new StoryStep
                {
                    Day = "2027-01-22", Passed = 20, Days = Two, Do = StoryStep.PressStart, StartHasAd = true, StartPlays = true,
                    Then = "The pretend ad is watched to the end at once, and level 21 plays. 21-30 stay open.",
                },
                new StoryStep
                {
                    Day = "2027-01-22", Passed = 20, Days = Two, Ad = AdOutcome.Dismissed, Do = StoryStep.PressStart, StartHasAd = true, StartPlays = false,
                    StartSays = "WATCH TO THE END TO OPEN THEM", Then = "The ad is closed early: nothing opens, and it says: Watch to the end to open them.",
                },
                new StoryStep
                {
                    Day = "2027-01-22", Passed = 20, Days = Two, Ad = AdOutcome.Unavailable, Do = StoryStep.PressStart, StartHasAd = true, StartPlays = true,
                    Then = "There is internet, but no ad to show: 21-30 open free.",
                },
                new StoryStep
                {
                    Day = "2027-01-22", Passed = 20, Days = Two, Offline = true, Do = "Press OK on the reminder, then START.", StartHasAd = true, StartPlays = false,
                    StartSays = "NO CONNECTION", Then = "Without internet it asks to connect. Turn off EchoLocation > No internet and press TRY AGAIN: the ad plays.",
                },
                new StoryStep
                {
                    Day = "2027-01-22", Passed = 40, Loaded = new[] { "2027-01-22" }, Days = Two, Do = StoryStep.PressStart, StartHasAd = true, StartPlays = true,
                    Then = "41-80 were loaded free, so level 41 needs an ad too.",
                }),

            new Story("Internet problems",
                new StoryStep
                {
                    Day = "2027-01-16", Passed = 40, Days = Two, Offline = true, See = new[] { "NO CONNECTION" }, Button = "TRY AGAIN",
                    Then = "Turn off EchoLocation > No internet and press TRY AGAIN: BUY appears.",
                },
                new StoryStep
                {
                    Day = "2027-01-16", Passed = 10, Days = Two, Offline = true, Do = "Press OK on the reminder, then START.", StartPlays = false, StartSays = "NO CONNECTION",
                    Then = "Level 11 starts a new ten, so it needs internet once.",
                },
                new StoryStep
                {
                    Day = "2027-01-22", Passed = 45, Loaded = new[] { "2027-01-22" }, Days = Two, Offline = true, Do = "Press OK on the reminder, then START.", StartPlays = true,
                    Then = "Loaded levels play without internet.",
                },
                new StoryStep
                {
                    Day = "2027-01-22", Passed = 40, Days = Two, CutOff = true, See = new[] { Out41, OnePerTen }, Button = Get41, ButtonSays = "NO CONNECTION",
                    Then = "Press GET LEVELS. The connection breaks at level 60: No connection, and none of the 40 levels are added. Leave the popup open and press Next step here.",
                },
                new StoryStep
                {
                    Day = "2027-01-22", Passed = 40, Days = Two, KeepScreen = true, Do = "The connection is back. Press TRY AGAIN in the popup.",
                    See = new[] { "NO CONNECTION" }, Button = "TRY AGAIN", ButtonLoads = 80, Then = "All 40 levels load from the start.",
                }),

            new Story("The cloud changes",
                new StoryStep { Day = "2027-01-10", Passed = 40, Days = Two, See = new[] { Out41, "COMING 15 JAN" } },
                new StoryStep
                {
                    Day = "2027-01-10", Passed = 40, Days = new[] { "2027-01-18", Jan20 }, See = new[] { Out41, "COMING 18 JAN" }, Then = "The day was moved before it came.",
                },
                new StoryStep
                {
                    Day = Jan15, Passed = 40, Days = Two, See = new[] { Out41, "OUT TODAY" }, Button = Buy, ButtonLoads = 80, Then = "Don't press BUY. Leave the popup open and press Next step here.",
                },
                new StoryStep
                {
                    Day = Jan15, Passed = 40, Days = new[] { "2027-01-18", Jan20 }, KeepScreen = true, Do = "The day was moved while the popup was open. Press BUY.",
                    See = new[] { Out41, "OUT TODAY" }, Button = Buy, ButtonSays = "COMING 18 JAN", Then = "It says Coming 18 Jan, and the player doesn't pay.",
                },
                new StoryStep
                {
                    Day = "2027-01-16", Passed = 40, Days = Two, LevelsMissing = true, See = new[] { Out41, "COMING SOON" },
                    Then = "The day came, but nobody put the levels online. That is why 41-80 must be uploaded before 15 January.",
                },
                new StoryStep
                {
                    Day = "2027-01-22", Passed = 40, Days = Two, BrokenLevel = true, See = new[] { Out41, OnePerTen }, Button = Get41, ButtonSays = Nothing,
                    Then = "Press GET LEVELS. One level file is damaged, so none are added. Levels 1-40 still play.",
                },
                new StoryStep
                {
                    Day = "2027-01-22", Passed = 40, Days = Two, NeedsNewerGame = true, See = new[] { Out41, OnePerTen }, Button = Get41, ButtonSays = "UPDATE THE GAME",
                    Then = "Press GET LEVELS. The levels need a newer game: Update the game.",
                },
                new StoryStep
                {
                    Day = "2027-01-23", Passed = 40, Loaded = new[] { "2027-01-22" }, Days = Two, FixedPack = true, Button = Buy, ButtonLoads = 120,
                    See = new[] { Out81, "FREE WITH [ad] IN 6 DAYS" }, Then = "We fixed a loaded level. After MORE LEVELS, level 41 is called \"Fixed level\".",
                },
                new StoryStep
                {
                    Day = "2027-01-22", Passed = 40, Days = Two, BrokenDates = true, See = new[] { Nothing },
                    Then = "The dates file has a mistake. Nothing breaks, and the phone keeps what it knew. Publishing refuses such a file, so players shouldn't meet this.",
                }),
        };
    }
}
