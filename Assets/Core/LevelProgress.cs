using System;

namespace EchoLocation.Core
{
    // AdLocked: next in line, but its ten levels still need an ad (LevelBlocks).
    // StarLocked: next in line, but it needs more stars (StarGate).
    public enum LevelState { Passed, Open, Locked, AdLocked, StarLocked }

    // Which levels the level select lets the player start. Levels open
    // strictly one after another (Gor, 18 Dec): the first level is always
    // open, and finishing a level opens the next one. A level only counts
    // as passed when every level before it is passed too, so stars won out
    // of order (when any level could be picked) open nothing until the
    // player gets there. `blockOpen` says whether a block of ten levels is
    // free or unlocked; nothing after a closed block can be played.
    // `starsOpen` says whether a level has the stars it needs.
    public static class LevelProgress
    {
        public static LevelState StateOf(int index, Func<int, bool> passed, Func<int, bool> blockOpen, Func<int, bool> starsOpen = null)
        {
            if (index < 0) return LevelState.Locked;
            int block = LevelBlocks.Of(index);
            for (int b = 0; b < block; b++)
                if (!blockOpen(b)) return LevelState.Locked;
            bool open = blockOpen(block);
            // In a closed block only its first level is offered.
            if (!open && index != LevelBlocks.FirstLevel(block)) return LevelState.Locked;
            for (int i = 0; i < index; i++)
                if (!passed(i)) return LevelState.Locked;
            if (!open) return LevelState.AdLocked;
            if (passed(index)) return LevelState.Passed;
            return starsOpen == null || starsOpen(index) ? LevelState.Open : LevelState.StarLocked;
        }

        // The level to offer when the saved choice is locked: the first one
        // that is next in line but not yet passed (it may still need its ad or stars),
        // or 0 when every level is passed.
        public static int FirstUnpassed(int count, Func<int, bool> passed, Func<int, bool> blockOpen)
        {
            for (int i = 0; i < count; i++)
            {
                var state = StateOf(i, passed, blockOpen);
                if (state == LevelState.Open || state == LevelState.AdLocked) return i;
            }
            return 0;
        }
    }
}
