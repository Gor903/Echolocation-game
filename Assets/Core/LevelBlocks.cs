namespace EchoLocation.Core
{
    // Levels open ten at a time (Gor, 22 Dec): 1-20 are free, and from there
    // on one rewarded ad opens each next ten for good (21-30, 31-40, 41-50...).
    // Blocks count from 0 (block 2 is levels 21-30); level indexes count from 0 too.
    public static class LevelBlocks
    {
        public const int Size = 10;
        public const int FreeBlocks = 2;

        public static int Of(int levelIndex) => levelIndex / Size;

        public static int FirstLevel(int block) => block * Size;

        public static bool IsFree(int block) => block < FreeBlocks;

        // "21-30", as players see it.
        public static string RangeLabel(int block) => $"{FirstLevel(block) + 1}-{FirstLevel(block) + Size}";
    }
}
