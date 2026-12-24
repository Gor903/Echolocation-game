using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using EchoLocation.Game;

namespace EchoLocation.EditorTools
{
    // Try the things that move before they go into real levels (Gor, 22 Dec).
    // Menu: EchoLocation > Moving test levels. Works with the game stopped
    // or running. The level files are in Editor/Resources, so they are
    // never part of a build.
    [InitializeOnLoad]
    public static class MovingTestLevels
    {
        public static readonly string[] Ids =
        {
            "test-moving-1-sliding-wall", "test-moving-2-red-block", "test-moving-3-patrol", "test-moving-4-noise-hunter",
            "test-moving-5-predictor", "test-moving-6-dead-zone",
            "test-moving-7-sleeper", "test-moving-8-decoy-bell",
        };

        private const string PendingKey = "EchoLocation.MovingTestLevel";
        private const string ScenePath = "Assets/Scenes/Game.unity";

        // Runs again after the script reload that pressing Play causes.
        static MovingTestLevels()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        [MenuItem("EchoLocation/Moving test levels/1 Sliding wall", false, 61)]
        public static void SlidingWall() => Open(Ids[0]);

        [MenuItem("EchoLocation/Moving test levels/2 Moving red block", false, 62)]
        public static void RedBlock() => Open(Ids[1]);

        [MenuItem("EchoLocation/Moving test levels/3 Patrolling hunter", false, 63)]
        public static void Patrol() => Open(Ids[2]);

        [MenuItem("EchoLocation/Moving test levels/4 Noise hunter", false, 64)]
        public static void NoiseHunter() => Open(Ids[3]);

        [MenuItem("EchoLocation/Moving test levels/5 Predicting hunter", false, 65)]
        public static void Predictor() => Open(Ids[4]);

        [MenuItem("EchoLocation/Moving test levels/6 Dead zones", false, 66)]
        public static void DeadZones() => Open(Ids[5]);

        [MenuItem("EchoLocation/Moving test levels/7 Sleeper", false, 67)]
        public static void Sleeper() => Open(Ids[6]);

        [MenuItem("EchoLocation/Moving test levels/8 Decoy bell", false, 68)]
        public static void DecoyBell() => Open(Ids[7]);

        private static void Open(string id)
        {
            if (EditorApplication.isPlaying)
            {
                PlayLevel(id);
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(ScenePath);
            SessionState.SetString(PendingKey, id);
            EditorApplication.EnterPlaymode();
        }

        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingPlayMode)
            {
                Forget();
                return;
            }
            if (change != PlayModeStateChange.EnteredPlayMode) return;
            string id = SessionState.GetString(PendingKey, "");
            SessionState.EraseString(PendingKey);
            if (id.Length > 0) PlayLevel(id);
        }

        private static void PlayLevel(string id)
        {
            LevelSession.ForcedPlaylist = Ids;
            LevelSession.ForcedLevelId = id;
            GameBootstrap.Play();
        }

        // Back on the start menu: START and the level select play the real
        // levels again.
        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (GameBootstrap.OpenMenu) Forget();
        }

        private static void Forget()
        {
            if (Array.IndexOf(Ids, LevelSession.ForcedLevelId) >= 0) LevelSession.ForcedLevelId = null;
            LevelSession.ForcedPlaylist = null;
        }
    }
}
