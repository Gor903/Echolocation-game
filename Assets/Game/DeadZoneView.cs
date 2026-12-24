using UnityEngine;
using EchoLocation.Core;

namespace EchoLocation.Game
{
    // How a dead zone looks and sounds: nothing at rest; during the warning a
    // hum, a weak red glow along its edge, and three beats, each louder and
    // brighter; then red fills all of it. LevelRunner runs its clock.
    public class DeadZoneView : MonoBehaviour
    {
        private const float EdgeWidth = 0.05f;
        private const float StrikeAlpha = 0.6f;
        private const float BeatFadePerSecond = 5f;

        private Mesh _mesh;
        private Color[] _colours;
        private LineRenderer _edge;
        private AudioSource _audio;
        private Color _red;
        private float _beatAt = float.NegativeInfinity;
        private int _beats;
        private ZoneClock.Phase _shown = ZoneClock.Phase.Quiet;

        // How opaque the red over the floor is (tests).
        public float Fill { get; private set; }

        public static DeadZoneView Create(string name, Transform parent, LevelZone zone, Color red)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = Vector3.zero;
            var view = go.AddComponent<DeadZoneView>();
            view._red = red;

            // A sprite's own default material is in every build (as in
            // PlayerStar); it draws the mesh's vertex colours.
            var sprite = new GameObject("Material").AddComponent<SpriteRenderer>();
            sprite.transform.SetParent(go.transform, false);
            sprite.enabled = false;
            var material = sprite.sharedMaterial;

            var points = new Vector3[zone.Points.Length];
            for (int i = 0; i < points.Length; i++) points[i] = zone.Points[i].ToUnity();
            view._colours = new Color[points.Length];
            view._mesh = new Mesh { name = name, vertices = points, colors = view._colours, triangles = new Polygon(zone.Points).Triangles() };
            go.AddComponent<MeshFilter>().sharedMesh = view._mesh;
            var fill = go.AddComponent<MeshRenderer>();
            fill.sharedMaterial = material;
            fill.sortingOrder = 2;

            // A game object holds only one renderer, so the edge is a child.
            var edge = new GameObject("Edge");
            edge.transform.SetParent(go.transform, false);
            view._edge = edge.AddComponent<LineRenderer>();
            view._edge.sharedMaterial = material;
            view._edge.useWorldSpace = false;
            view._edge.loop = true;
            view._edge.widthMultiplier = EdgeWidth;
            view._edge.sortingOrder = 3;
            view._edge.positionCount = points.Length;
            view._edge.SetPositions(points);

            view._audio = go.AddComponent<AudioSource>();
            view._audio.playOnAwake = false;
            view._audio.spatialBlend = 0f;
            view.Paint(0f, 0f);
            return view;
        }

        public void Show(in ZoneClock clock)
        {
            if (clock.Now != _shown)
            {
                _shown = clock.Now;
                _beats = 0;
                if (_shown == ZoneClock.Phase.Warning) _audio.PlayOneShot(SourceClips.Get(SourceSound.Hum), 0.5f);
                if (_shown == ZoneClock.Phase.Strike) _audio.PlayOneShot(SourceClips.Get(SourceSound.Strike), 0.9f);
            }
            if (clock.BeatsSounded > _beats)
            {
                _beats = clock.BeatsSounded;
                _beatAt = Time.time;
                float share = _beats / (float)ZoneClock.Beats.Length;
                _audio.PlayOneShot(SourceClips.Get(SourceSound.Throb), Mathf.Lerp(0.25f, 0.9f, share));
                _audio.PlayOneShot(SourceClips.Get(SourceSound.Hum), 0.5f * share);
            }

            switch (clock.Now)
            {
                case ZoneClock.Phase.Warning:
                    float beat = _beats == 0 ? 0f : _beats / (float)ZoneClock.Beats.Length * Mathf.Exp(-(Time.time - _beatAt) * BeatFadePerSecond);
                    Paint(0.12f * beat, 0.25f + 0.65f * beat);
                    break;
                case ZoneClock.Phase.Strike:
                    Paint(StrikeAlpha, 1f);
                    break;
                case ZoneClock.Phase.Rest:
                    float left = Mathf.Clamp01(1f - clock.Progress * 3f);
                    Paint(0.4f * left * left, left);
                    break;
                default:
                    Paint(0f, 0f);
                    break;
            }
        }

        private void Paint(float fill, float edge)
        {
            if (fill == Fill && edge == _edge.startColor.a) return;
            Fill = fill;
            var c = new Color(_red.r, _red.g, _red.b, fill);
            for (int i = 0; i < _colours.Length; i++) _colours[i] = c;
            _mesh.colors = _colours;
            _edge.startColor = _edge.endColor = new Color(_red.r, _red.g, _red.b, edge);
        }

        private void OnDestroy() => Destroy(_mesh);
    }
}
