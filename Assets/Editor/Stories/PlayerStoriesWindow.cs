using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;
using EchoLocation.Game;

namespace EchoLocation.EditorTools
{
    // EchoLocation > Player stories: choose a story, then go through it step
    // by step beside the running game.
    public sealed class PlayerStoriesWindow : EditorWindow
    {
        private Vector2 _scroll;

        [MenuItem("EchoLocation/Player stories", false, 2)]
        private static void Open()
        {
            var window = GetWindow<PlayerStoriesWindow>("Player stories");
            window.minSize = new Vector2(380f, 420f);
        }

        private void OnInspectorUpdate() => Repaint();

        private void OnGUI()
        {
            var text = new GUIStyle(EditorStyles.label) { wordWrap = true, fontSize = 13 };
            var head = new GUIStyle(EditorStyles.boldLabel) { wordWrap = true, fontSize = 14 };
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            if (PlayerStories.Current is (int story, int step)) DrawStep(story, step, text, head);
            else DrawList(text, head);
            EditorGUILayout.EndScrollView();
        }

        private void DrawList(GUIStyle text, GUIStyle head)
        {
            GUILayout.Label("Choose a story", head);
            GUILayout.Label("The days, packs, payments and ads are pretend, only in Unity. Your progress in Unity is replaced.", text);
            GUILayout.Space(8f);
            for (int i = 0; i < StoryList.All.Length; i++)
                if (GUILayout.Button($"{i + 1}. {StoryList.All[i].Name}", GUILayout.Height(30f))) Go(i, 0);
            GUILayout.Space(8f);
            GUILayout.Label("Only a phone can show real payments and refunds, real ads, notifications, and a changed phone clock.", text);
        }

        private void DrawStep(int story, int step, GUIStyle text, GUIStyle head)
        {
            var all = StoryList.All[story];
            var s = all.Steps[step];
            GUILayout.Label($"{story + 1}. {all.Name}", head);
            GUILayout.Label($"Step {step + 1} of {all.Steps.Length}", text);

            Part("Now", head, text, Now(s));
            Part("Do", head, text, s.Do);
            if (s.See != null || s.LoadsAtOnce > 0)
                Part("You should see", head, text, s.LoadsAtOnce > 0 ? $"The levels load at once: {s.LoadsAtOnce} in all" : string.Join("\n", Lines(s)));
            if (s.Then != null) Part("And", head, text, s.Then);

            GUILayout.Space(12f);
            // A download still running would land in the next step.
            using (new EditorGUI.DisabledScope(CloudLevels.Busy))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    using (new EditorGUI.DisabledScope(step == 0))
                        if (GUILayout.Button("Back", GUILayout.Height(32f))) Go(story, step - 1);
                    if (GUILayout.Button("This step again", GUILayout.Height(32f))) Go(story, step);
                    using (new EditorGUI.DisabledScope(step + 1 >= all.Steps.Length))
                        if (GUILayout.Button("Next step", GUILayout.Height(32f))) Go(story, step + 1, all.Steps[Mathf.Min(step + 1, all.Steps.Length - 1)].KeepScreen);
                }
                if (GUILayout.Button("All stories", GUILayout.Height(28f))) PlayerStories.Stop();
            }
        }

        private static void Go(int story, int step, bool keepScreen = false)
        {
            // Opened by Back or "again", its popup isn't there: start from the step before.
            var steps = StoryList.All[story].Steps;
            if (steps[step].KeepScreen && !(keepScreen && EditorApplication.isPlaying))
            {
                step--;
                keepScreen = false;
            }
            PlayerStories.Begin(story, step, keepScreen);
            if (!keepScreen) TestMenu.OpenStartMenu();
        }

        private static void Part(string title, GUIStyle head, GUIStyle text, string body)
        {
            GUILayout.Space(8f);
            GUILayout.Label(title, head);
            GUILayout.Label(body, text);
        }

        private static IEnumerable<string> Lines(StoryStep s)
        {
            foreach (var line in s.See) yield return line.Replace("|", "   ").Replace("[ad]", "(gold sign)");
            yield return s.Button == null ? "No button, only OK" : $"Button: {s.Button}";
        }

        private static string Now(StoryStep s)
        {
            var player = $"It is {Day(s.Day)}. The player joined on {Day(s.Joined)} and passed {(s.Passed == 0 ? "no levels" : $"levels 1-{s.Passed}")}.";
            for (int i = 0; i < s.Loaded.Length; i++)
                player += $"\nHas {PlayerStories.RangeOf(i)}, {(i < s.Bought ? "bought" : "loaded free")} on {Day(s.Loaded[i])}.";
            for (int i = s.Loaded.Length; i < s.Bought; i++) player += $"\nBought {PlayerStories.RangeOf(i)}, not on this phone.";
            var days = new List<string>();
            for (int i = 0; i < s.Days.Length; i++) days.Add($"{PlayerStories.RangeOf(i)}: {(s.Days[i] == null ? "soon" : Day(s.Days[i]))}");
            return player + "\nCloud: " + string.Join(", ", days);
        }

        private static string Day(string day) => PlayerStories.Date(day).ToString("d MMM", CultureInfo.InvariantCulture);
    }
}
