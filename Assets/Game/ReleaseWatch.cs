using System.Collections;
using UnityEngine;

namespace EchoLocation.Game
{
    // Every time the game opens, or comes back after an hour or more, asks
    // the server for the release days (CloudLevels.CheckList). Whenever the
    // phone's copy changes, the planned notification follows it.
    public class ReleaseWatch : MonoBehaviour
    {
        private const float AgainAfterSeconds = 3600f;

        private static ReleaseWatch _instance;
        private System.DateTime _checkedAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnLaunch()
        {
            CloudLevels.RemoteChanged -= ReleaseNotifications.Sync;
            // Tests bring their own pack lists.
            if (TestRun.Is) return;
            CloudLevels.RemoteChanged += ReleaseNotifications.Sync;
            Instance.Check();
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

        // The connection is back.
        public static void CheckNow()
        {
            if (!TestRun.Is) Instance.Check();
        }

        private void Check()
        {
            _checkedAt = System.DateTime.UtcNow;
            CloudLevels.CheckList();
        }

        private void OnApplicationQuit() => ReleaseNotifications.Sync();

        private void OnApplicationPause(bool paused)
        {
            // The days until "come back" count from now.
            if (paused) ReleaseNotifications.Sync();
            if (!paused && _checkedAt != default && System.Math.Abs((System.DateTime.UtcNow - _checkedAt).TotalSeconds) > AgainAfterSeconds) Check();
        }
    }
}
