namespace EchoLocation.Core
{
    // Boss levels (Gor, 20 Dec): every tenth level - 10, 20, 30, 40, and
    // 50, 60... in the downloaded packs - is a boss: a harder map in an odd
    // shape that uses everything from its pack, and a wave limit
    // ("waveLimit" in the world file). Sending a wave with none left loses
    // the level, like touching red.
    public static class Boss
    {
        public const int Every = 10;

        // number counts from 1, as players see it.
        public static bool IsBossLevel(int number) => number > 0 && number % Every == 0;

        // Waves still to send; -1 when the level has no limit.
        public static int WavesLeft(int wavesUsed, int waveLimit) =>
            waveLimit <= 0 ? -1 : (wavesUsed >= waveLimit ? 0 : waveLimit - wavesUsed);

        // May the player send one more wave?
        public static bool CanSendWave(int wavesUsed, int waveLimit) =>
            waveLimit <= 0 || wavesUsed < waveLimit;
    }
}
