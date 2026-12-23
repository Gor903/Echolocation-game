using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EchoLocation.Game
{
    // A light blur for one still UI graphic (image or text): draws it many
    // times, each copy faint and a little to the side. Needs no camera or
    // shader. Add it after UiLetterSpacing, which only knows single letters.
    [RequireComponent(typeof(Graphic))]
    public class UiBlur : BaseMeshEffect
    {
        private const int Copies = 28;
        // How far the copies spread, in canvas units.
        private const float Spread = 4f;
        // Copies draw over each other, so a solid colour can't be reached.
        // Higher makes faint fills too bright.
        private const float MaxAlpha = 0.85f;

        private static Vector2[] _offsets;
        private readonly List<UIVertex> _source = new List<UIVertex>();
        private readonly List<UIVertex> _result = new List<UIVertex>();

        public static void AddTo(GameObject root)
        {
            foreach (var g in root.GetComponentsInChildren<Graphic>(true))
                if (g.GetComponent<UiBlur>() == null) g.gameObject.AddComponent<UiBlur>();
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh == null) return;
            _source.Clear();
            _result.Clear();
            vh.GetUIVertexStream(_source);
            var offsets = Offsets();
            foreach (var offset in offsets)
            {
                foreach (var vertex in _source)
                {
                    var v = vertex;
                    v.position.x += offset.x;
                    v.position.y += offset.y;
                    Color c = v.color;
                    // All copies on top of each other give the old alpha.
                    c.a = 1f - Mathf.Pow(1f - Mathf.Min(c.a, MaxAlpha), 1f / offsets.Length);
                    v.color = c;
                    _result.Add(v);
                }
            }
            vh.Clear();
            vh.AddUIVertexTriangleStream(_result);
        }

        // A sunflower spiral, denser in the middle (a Gaussian). Even rings
        // of copies showed as doubled lines.
        private static Vector2[] Offsets()
        {
            if (_offsets != null) return _offsets;
            _offsets = new Vector2[Copies];
            for (int i = 0; i < Copies; i++)
            {
                float radius = Spread * Mathf.Sqrt(-2f * Mathf.Log(1f - (i + 0.5f) / Copies));
                float angle = i * 2.39996f; // the golden angle
                _offsets[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            }
            return _offsets;
        }
    }
}
