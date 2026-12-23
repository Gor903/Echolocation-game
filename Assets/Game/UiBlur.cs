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
        // Rings of copies around the centre one, in canvas units.
        private static readonly (float radius, int copies)[] Rings = { (4f, 6), (8.5f, 10) };
        // Copies draw over each other, so a solid colour can't be reached.
        private const float MaxAlpha = 0.95f;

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

        private static Vector2[] Offsets()
        {
            if (_offsets != null) return _offsets;
            var list = new List<Vector2> { Vector2.zero };
            foreach (var (radius, copies) in Rings)
                for (int i = 0; i < copies; i++)
                {
                    float a = 2f * Mathf.PI * (i + 0.25f) / copies;
                    list.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius);
                }
            return _offsets = list.ToArray();
        }
    }
}
