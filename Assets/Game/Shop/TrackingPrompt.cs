using System;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
using AOT;
#endif

namespace EchoLocation.Game
{
    // Apple's "Allow to track?" box (Plugins/iOS/TrackingPrompt.mm). iOS shows
    // it once; whatever the answer, ads still run, and without a yes they are
    // not personal. Android has no such question.
    public static class TrackingPrompt
    {
#if UNITY_IOS && !UNITY_EDITOR
        private delegate void Answered();

        private static Action _then;

        [DllImport("__Internal")]
        private static extern void EchoLocationAskTracking(Answered done);

        // `then` may run on any thread.
        public static void Ask(Action then)
        {
            _then = then;
            EchoLocationAskTracking(OnAnswered);
        }

        [MonoPInvokeCallback(typeof(Answered))]
        private static void OnAnswered()
        {
            var then = _then;
            _then = null;
            then?.Invoke();
        }
#else
        public static void Ask(Action then) => then();
#endif
    }
}
