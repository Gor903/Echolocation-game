namespace EchoLocation.Game
{
    // True while the automated tests run in the editor (GitHub Actions).
    public static class TestRun
    {
#if UNITY_EDITOR
        public static readonly bool Is = UnityEngine.Application.isBatchMode || System.Environment.GetEnvironmentVariable("CI") != null;
#else
        public const bool Is = false;
#endif
    }
}
