using UnityEngine;
using EchoLocation.Core;

namespace EchoLocation.Game
{
    // What shows round a sleeper (Gor, 24 Dec): how far it hears (a faint
    // dashed ring) and how many waves it has heard (marks under it, one
    // lights for each). They light with its own breath or growl, so only when
    // that reaches the player in plain sight, and stay a while longer than its
    // light, long enough to read the ring (Gor, 24 Dec). Gone once it runs.
    public class SleeperView : MonoBehaviour
    {
        // Full brightness, then a fade: 2 s of its 3 s breath.
        private const float HoldSeconds = 1f;
        private const float FadeSeconds = 1f;
        private const float MarkSize = 0.13f;
        private const float MarkGap = 0.22f;
        private const float RingAlpha = 0.4f;
        private const float EmptyMarkAlpha = 0.25f;

        private SoundSourceMarker _voice;
        private SpriteRenderer _ring;
        private SpriteRenderer[] _marks;
        private Color _colour;

        // Marks lit so far, and how bright it all is now (tests).
        public int Lit { get; private set; }
        public float Shown { get; private set; }

        public static SleeperView Create(string name, Transform parent, LevelHunter hunter, SoundSourceMarker voice)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = hunter.Stops[0].ToUnity();
            var view = go.AddComponent<SleeperView>();
            view._voice = voice;
            view._colour = SoundSourceMarker.ColourOf(SourceSound.Snore);
            view._ring = MakeSprite(go.transform, "Hears", ProceduralSprites.Ring(0.012f, 0.04f, 48), hunter.Hears * 2f, Vector2.zero);
            view._marks = new SpriteRenderer[hunter.Wakes];
            for (int i = 0; i < hunter.Wakes; i++)
                view._marks[i] = MakeSprite(go.transform, $"Mark_{i + 1}", ProceduralSprites.White(), MarkSize,
                    new Vector2((i - (hunter.Wakes - 1) * 0.5f) * MarkGap, -hunter.Radius - 0.2f));
            view.Paint(0f);
            return view;
        }

        public void Show(SleeperMind mind)
        {
            Lit = mind.Heard;
            Paint(mind.Chasing ? 0f : Mathf.Clamp01(1f - (_voice.SinceFlash - HoldSeconds) / FadeSeconds));
        }

        private void Paint(float light)
        {
            Shown = light;
            _ring.color = new Color(_colour.r, _colour.g, _colour.b, RingAlpha * light);
            for (int i = 0; i < _marks.Length; i++)
                _marks[i].color = new Color(_colour.r, _colour.g, _colour.b, (i < Lit ? 1f : EmptyMarkAlpha) * light);
        }

        private static SpriteRenderer MakeSprite(Transform parent, string name, Sprite sprite, float size, Vector2 at)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            float scale = size / Mathf.Max(0.01f, sprite.bounds.size.x);
            go.transform.localScale = new Vector3(scale, scale, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 4;
            return sr;
        }
    }
}
