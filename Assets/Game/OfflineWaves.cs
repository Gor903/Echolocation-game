using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EchoLocation.Game
{
    // Behind the words of the no-internet popups (Gor, 23 Dec: "not only
    // text"): the game's waves leave the player's dot like a big Wi-Fi sign,
    // and the farthest breaks into red pieces. The waves fade behind the
    // text and at the edge of the box, so the words stay easy to read.
    // Without its own CanvasRenderer the editor draws nothing, with no error.
    [RequireComponent(typeof(CanvasRenderer))]
    public class OfflineWaves : Graphic
    {
        private const float DotY = -80f;
        private const float FirstRadius = 40f;
        private const float Gap = 92f;
        private const float BreakRadius = 430f;
        private const float LastRadius = 500f;
        private const int Waves = 5;
        private const float SecondsPerGap = 1.6f;
        private const float HalfLine = 2.5f;
        private const float Feather = 1.5f;
        private const float StepDegrees = 3f;
        private const float TextFade = 24f;
        private const float EdgeFade = 40f;

        private static readonly Vector2 Whole = new Vector2(30f, 150f);
        // What is left of a broken wave, in degrees from the right.
        private static readonly Vector2[] Pieces =
        {
            new Vector2(30f, 41f), new Vector2(46f, 50f), new Vector2(130f, 134f), new Vector2(139f, 150f),
        };

        private readonly List<Rect> _words = new List<Rect>();
        private Vector2 _half;
        private float _start;

        // `box` is the popup's size; put right over its background.
        public static OfflineWaves Make(RectTransform parent, Vector2 box, int siblingIndex)
        {
            var go = new GameObject("OfflineWaves", typeof(RectTransform));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.sizeDelta = box;
            rect.SetSiblingIndex(siblingIndex);
            var waves = go.AddComponent<OfflineWaves>();
            waves.raycastTarget = false;
            waves._half = box * 0.5f;
            waves._start = Time.unscaledTime;
            SonarStyle.MakeImage(rect, "Glow", ProceduralSprites.SoftGlow(), new Color(1f, 1f, 1f, 0.6f), new Vector2(90f, 90f), new Vector2(0f, DotY));
            SonarStyle.MakeImage(rect, "Dot", ProceduralSprites.SoftDot(), SonarStyle.Ink, new Vector2(24f, 24f), new Vector2(0f, DotY));
            return waves;
        }

        // The texts the waves fade behind.
        public void KeepClear(params Text[] texts)
        {
            _words.Clear();
            foreach (var text in texts)
            {
                var spacing = text.GetComponent<UiLetterSpacing>();
                float width = text.preferredWidth + (spacing != null ? spacing.Spacing * text.fontSize * text.text.Length : 0f);
                var size = new Vector2(width, text.fontSize * 1.1f);
                _words.Add(new Rect(text.rectTransform.anchoredPosition - size * 0.5f, size));
            }
        }

        private void Update() => SetVerticesDirty();

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            float moved = Mathf.Repeat((Time.unscaledTime - _start) / SecondsPerGap + 0.5f, 1f);
            for (int i = 0; i < Waves; i++)
            {
                float radius = FirstRadius + (i + moved) * Gap;
                if (radius >= LastRadius) continue;
                float fadeIn = Mathf.Clamp01((radius - FirstRadius) / 40f);
                if (radius < BreakRadius)
                {
                    float alpha = Mathf.Lerp(0.55f, 0.16f, radius / BreakRadius) * fadeIn;
                    Arc(vh, radius, Whole, SonarStyle.Echo, alpha);
                    continue;
                }
                float left = Mathf.Clamp01((LastRadius - radius) / 40f);
                foreach (var piece in Pieces) Arc(vh, radius, piece, SonarStyle.Red, 0.65f * left);
            }
        }

        // A line with soft sides: clear, full, full, clear.
        private void Arc(VertexHelper vh, float radius, Vector2 degrees, Color tint, float alpha)
        {
            int steps = Mathf.Max(1, Mathf.CeilToInt((degrees.y - degrees.x) / StepDegrees));
            for (int i = 0; i <= steps; i++)
            {
                float angle = Mathf.Lerp(degrees.x, degrees.y, (float)i / steps) * Mathf.Deg2Rad;
                var way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var middle = new Vector2(0f, DotY) + way * radius;
                var full = new Color(tint.r, tint.g, tint.b, alpha * Seen(middle));
                var clear = new Color(tint.r, tint.g, tint.b, 0f);
                int first = vh.currentVertCount;
                vh.AddVert(middle - way * (HalfLine + Feather), clear, Vector2.zero);
                vh.AddVert(middle - way * HalfLine, full, Vector2.zero);
                vh.AddVert(middle + way * HalfLine, full, Vector2.zero);
                vh.AddVert(middle + way * (HalfLine + Feather), clear, Vector2.zero);
                if (i == 0) continue;
                for (int k = first; k < first + 3; k++)
                {
                    vh.AddTriangle(k - 4, k - 3, k + 1);
                    vh.AddTriangle(k - 4, k + 1, k);
                }
            }
        }

        // 0 behind the words and at the edge of the box, 1 in the open.
        private float Seen(Vector2 at)
        {
            float seen = Mathf.Clamp01(Mathf.Min(_half.x - Mathf.Abs(at.x), _half.y - Mathf.Abs(at.y)) / EdgeFade);
            foreach (var word in _words)
            {
                float dx = Mathf.Max(word.xMin - at.x, 0f, at.x - word.xMax);
                float dy = Mathf.Max(word.yMin - at.y, 0f, at.y - word.yMax);
                seen = Mathf.Min(seen, Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy) / TextFade));
            }
            return seen;
        }
    }
}
