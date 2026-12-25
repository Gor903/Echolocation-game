using System.Collections;
using UnityEngine;
using EchoLocation.Core;

namespace EchoLocation.Game
{
    // Every time the game opens, or comes back after an hour or more, asks
    // the server for the release days (CloudLevels.CheckList) and Gor's
    // messages (CloudMessages). Without an
    // answer it asks again when the connection is back, on any screen (Gor,
    // 24 Dec). Whenever the phone's copy changes, the planned notifications
    // follow it.
    public class ReleaseWatch : MonoBehaviour
    {
        private const float AgainAfterSeconds = 3600f;
        private const float LookEverySeconds = 1f;

        private static ReleaseWatch _instance;
        private readonly CheckTimer _timer = new CheckTimer();
        private System.DateTime _answeredAt;
        private float _nextLook;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnLaunch()
        {
            CloudLevels.RemoteChanged -= ReleaseNotifications.Sync;
            CloudLevels.RemoteChanged -= Arrived;
            // Tests bring their own pack lists.
            if (TestRun.Is) return;
            CloudLevels.RemoteChanged += ReleaseNotifications.Sync;
            CloudLevels.RemoteChanged += Arrived;
            Instance._timer.Need();
        }

        private static ReleaseWatch Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("ReleaseWatch");
                    DontDestroyOnLoad(go);
                    _instance = go.AddComponent<ReleaseWatch>();
                }
                return _instance;
            }
        }

        // A coroutine that outlives the screen that started it.
        public static void Run(IEnumerator routine) => Instance.StartCoroutine(routine);

        // MORE LEVELS brings the list too.
        private static void Arrived() => Instance.Finish(true);

        private void Update()
        {
            if (Time.unscaledTime < _nextLook) return;
            _nextLook = Time.unscaledTime + LookEverySeconds;
            if (!_timer.Due(Time.realtimeSinceStartupAsDouble, ConnectionPrompt.HasInternet)) return;
            _timer.Start();
            CloudLevels.CheckList(outcome =>
            {
                Finish(outcome != CloudLevels.Outcome.Offline);
                if (outcome != CloudLevels.Outcome.Offline) CloudMessages.Check();
            });
        }

        private void Finish(bool answered)
        {
            _timer.Finish(Time.realtimeSinceStartupAsDouble, answered);
            if (answered) _answeredAt = System.DateTime.UtcNow;
        }

        private void OnApplicationQuit() => ReleaseNotifications.Sync();

        private void OnApplicationPause(bool paused)
        {
            // The days until "come back" count from now.
            if (paused) ReleaseNotifications.Sync();
            else if (_answeredAt != default && System.Math.Abs((System.DateTime.UtcNow - _answeredAt).TotalSeconds) > AgainAfterSeconds) _timer.Need();
        }
    }
}
