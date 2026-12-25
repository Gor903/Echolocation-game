using System;
using EchoLocation.Game;

namespace EchoLocation.EditorTools
{
    // One moment of a player's story: the day, the player, what is online,
    // and what the game must show. PlayerStories makes it so, the window
    // tells it to Gor, and PlayerStoriesTests checks it.
    // Packs are numbered 0 = 41-80, 1 = 81-120, ... 4 = 201-240.
    public sealed class StoryStep
    {
        public string Day;                 // today, "2027-01-15"
        public string Joined = "2026-12-26";
        public int Passed;                 // levels passed from the first one
        public string[] Loaded = { };      // the day each pack was loaded, in order
        public int Bought;                 // the first packs are bought

        public string[] Days = { };        // the release day of each pack in the cloud, null = "soon"
        public bool LevelsMissing;         // the packs have days, but no levels online
        public bool BrokenLevel;           // one level file of 41-80 is damaged
        public bool CutOff;                // the connection breaks at level 60
        public bool NeedsNewerGame;
        public bool FixedPack;             // 41-80 has a newer version
        public bool BrokenDates;           // release-dates.json has a mistake
        public bool Offline;
        public PurchaseOutcome Payment = PurchaseOutcome.Bought;
        public AdOutcome Ad = AdOutcome.Earned;

        public bool KeepScreen;            // only the cloud changes, whatever is open stays open
        public string Do = OpenMoreLevels;
        public string Then;                // what else to try or look at

        // MORE LEVELS, as in the game; "|" stands between the left and the right of a line.
        public string[] See;
        public string Button;              // null: no button but OK
        public int LoadsAtOnce;            // opening MORE LEVELS downloads: this many levels in all
        public int ButtonLoads;            // pressing the button does
        public string ButtonSays;          // or it says this and loads nothing

        // Instead of MORE LEVELS: START on the first screen.
        public bool? StartPlays;
        public bool StartHasAd;
        public string StartSays;

        public const string OpenMoreLevels = "Open the level list and press MORE LEVELS.";
        public const string PressStart = "Press START.";
    }

    public sealed class Story
    {
        public readonly string Name;
        public readonly StoryStep[] Steps;

        public Story(string name, params StoryStep[] steps)
        {
            Name = name;
            Steps = steps;
        }
    }
}
