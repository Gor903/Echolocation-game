using System;

namespace EchoLocation.Core
{
    // Every tenth level needs 18 of the 27 stars of the nine levels before
    // it (Gor, 23 Dec): 1-9 for level 10, 11-19 for level 20, and so on, in
    // downloaded packs too. A tenth level passed before this rule stays
    // open. Level indexes count from 0.
    public static class StarGate
    {
        public const int Needed = 18;

        public static bool Applies(int levelIndex) => Boss.IsBossLevel(levelIndex + 1);

        // "11-19" for level 20, as players see it.
        public static string RangeLabel(int levelIndex) => $"{levelIndex - Boss.Every + 2}-{levelIndex}";

        // Stars in the nine levels before it; `stars` gives a level's best.
        public static int Have(int levelIndex, Func<int, int> stars)
        {
            int sum = 0;
            for (int i = levelIndex - Boss.Every + 1; i < levelIndex; i++) sum += stars(i);
            return sum;
        }

        public static bool IsOpen(int levelIndex, Func<int, int> stars) => !Applies(levelIndex) || Have(levelIndex, stars) >= Needed;
    }
}
