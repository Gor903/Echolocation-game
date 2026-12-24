using UnityEngine;
using EchoLocation.Core;

namespace EchoLocation.Game
{
    // A sound in the level (a dripping tap, a bell, a clock's tick, a low
    // hum). Each time it sounds, the sound travels at the wave's speed:
    // when it reaches the player it is heard (louder when near, panned
    // left/right, muffled behind walls), and the small coloured light
    // flashes only if the wave got there - within the wave's reach and in
    // the player's line of sight (Gor, 18 Dec). LevelRunner decides when it sounds and sends its wave
    // (WaveSystem.EmitSource); timed doors use one for their bell.
    public class SoundSourceMarker : MonoBehaviour
    {
        private Vec2 _center;
        private RoomBuilder _room;
        private TuningAsset _tuning;
        private Transform _listener;
        // Sounds on their way to the player: when they arrive, and how.
        private readonly System.Collections.Generic.List<(float at, Vec2 from, SourceSound sound, float loudness, bool flash)> _travelling =
            new System.Collections.Generic.List<(float, Vec2, SourceSound, float, bool)>();
        private SpriteRenderer _dot;
        private SpriteRenderer _glow;
        private AudioSource _audio;
        private Color _colour;
        private float _flashAt = float.NegativeInfinity;
        private readonly System.Collections.Generic.List<VisibleInterval> _intervals = new System.Collections.Generic.List<VisibleInterval>();

        public int Plays { get; private set; }
        // Times the light flashed: the wave reached the player in sight.
        public int Flashes { get; private set; }
        // How bright that light is now, 1 to 0.
        public float Light => Mathf.Exp(-SinceFlash * 2.5f);
        // Seconds since it last flashed.
        public float SinceFlash => Time.time - _flashAt;

        public static Color ColourOf(SourceSound sound)
        {
            switch (sound)
            {
                case SourceSound.Bell: return new Color(1f, 0.82f, 0.4f, 1f);
                case SourceSound.Tick: return new Color(0.9f, 0.95f, 1f, 1f);
                case SourceSound.Scrape: return SurfaceMemoryGpu.SlidingWallColor;
                case SourceSound.Buzz: // a moving red block
                case SourceSound.Step:
                case SourceSound.Snore:
                case SourceSound.Growl: return new Color(0.95f, 0.15f, 0.12f, 1f); // a hunter: red
                case SourceSound.Hum: return new Color(0.7f, 0.55f, 1f, 1f);
                default: return new Color(0.45f, 0.8f, 1f, 1f); // drip
            }
        }

        public static SoundSourceMarker Create(string name, Transform parent, Vec2 center, SourceSound look, RoomBuilder room, TuningAsset tuning, Transform listener)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center.ToUnity();
            var m = go.AddComponent<SoundSourceMarker>();
            m._center = center;
            m._room = room;
            m._tuning = tuning;
            m._listener = listener;
            m._colour = ColourOf(look);
            m._glow = MakeSprite(go.transform, "Glow", ProceduralSprites.SoftGlow(), 1.4f, 4);
            m._dot = MakeSprite(go.transform, "Dot", ProceduralSprites.SoftDot(), 0.16f, 6);
            m._audio = go.AddComponent<AudioSource>();
            m._audio.playOnAwake = false;
            m._audio.spatialBlend = 0f;
            m.Apply();
            return m;
        }

        private static SpriteRenderer MakeSprite(Transform parent, string name, Sprite sprite, float size, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            float world = Mathf.Max(0.01f, sprite.bounds.size.x);
            go.transform.localScale = new Vector3(size / world, size / world, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = order;
            return sr;
        }

        // A sound carried by something solid that moves (a hunter, a sliding
        // wall): radius reaches just past its edge.
        private float _bodyRadius;
        // Set for a sliding wall: the sound and its light stay with it as it
        // moves on (null: the light stays where the sound was made), and
        // past _range metres from its nearest edge there is neither, nor when
        // something stands between it and the player (Gor, 22 Dec).
        private LevelBody _ridesOn;
        private int _firstSegment;
        private float _range;
        private bool Rides => _ridesOn != null;
        // Sounds that reached the player loud enough to hear.
        public int Heard { get; private set; }

        public void RideOn(LevelBody body, int firstSegment, float range)
        {
            _ridesOn = body;
            _firstSegment = firstSegment;
            _range = range;
        }

        public void Carry(Vec2 centre, float radius)
        {
            _center = centre;
            _bodyRadius = radius;
            if (Rides) transform.position = centre.ToUnity();
        }

        // Sounds once from here. It is heard, and (flash) lights the dot,
        // when its wave reaches the player.
        public void Sound(SourceSound sound, float loudness = 1f, bool flash = true)
        {
            Plays++;
            float travel = 0f;
            if (_listener != null && _tuning != null)
                travel = Vector2.Distance(_listener.position, _center.ToUnity()) / Mathf.Max(0.01f, _tuning.waveSpeed);
            _travelling.Add((Time.time + travel, _center, sound, loudness, flash));
        }

        public void Update()
        {
            for (int i = _travelling.Count - 1; i >= 0; i--)
            {
                var s = _travelling[i];
                if (Time.time < s.at) continue;
                _travelling.RemoveAt(i);
                Arrive(Rides ? _center : s.from, s.sound, s.loudness, s.flash);
            }
            Apply();
        }

        private void Arrive(Vec2 soundedAt, SourceSound sound, float loudness, bool flash)
        {
            if (_listener == null) return;
            Vector2 from = _listener.position;
            Vector2 to = soundedAt.ToUnity();
            float d = Vector2.Distance(from, to);
            float loudnessLeft = Mathf.Lerp(1f, 0.1f, Mathf.Clamp01(d / 14f));
            if (Rides)
            {
                float share = _ridesOn.DistanceTo(_center, from.ToCore()) / _range;
                if (share >= 1f) return;
                loudnessLeft = 1f - share * share;
                if (!TouchesDirectly(from.ToCore())) return;
            }
            Heard++;
            float life = _tuning != null ? _tuning.LifeDistance : 7.5f;
            var poly = Visibility.Compute(from.ToCore(), _room.Segments, Mathf.Max(d + 1f, 1f), _intervals);
            // A body hides its own middle: look at its side facing the player.
            var seen = _center;
            if (_bodyRadius > 0f) seen = seen + (from.ToCore() - _center).Normalized() * (_bodyRadius + 0.05f);
            bool inSight = Rides || Visibility.IsVisible(poly, seen);
            if (flash && inSight && d <= life)
            {
                _flashAt = Time.time;
                transform.position = to; // the light stays where the sound was made
                Flashes++;
            }
            float volume = 0.5f * loudness * loudnessLeft;
            if (!inSight) volume *= 0.45f;
            _audio.panStereo = Mathf.Clamp((to.x - from.x) / 5f, -0.85f, 0.85f);
            _audio.PlayOneShot(SourceClips.Get(sound), volume);
        }

        // Can any part of the wall's outline be seen from here?
        private bool TouchesDirectly(Vec2 from)
        {
            const int Pieces = 8;
            float life = _tuning != null ? _tuning.LifeDistance : 7.5f;
            Visibility.Compute(from, _room.Segments, SightCheck.PlayerRadius(life), _intervals);
            for (int id = _firstSegment; id < _firstSegment + _ridesOn.Shape.Length; id++)
                for (int i = 0; i < Pieces; i++)
                    if (SightCheck.Sees(_intervals, id, (i + 0.5f) / Pieces)) return true;
            return false;
        }

        private void Apply()
        {
            float f = Light;
            var c = _colour;
            _dot.color = new Color(c.r, c.g, c.b, 0.95f * f);
            _glow.color = new Color(c.r, c.g, c.b, 0.5f * f);
        }
    }

    // The sounds, synthesized once (no audio files).
    public static class SourceClips
    {
        private static readonly AudioClip[] Clips = new AudioClip[System.Enum.GetValues(typeof(SourceSound)).Length];

        public static AudioClip Get(SourceSound sound)
        {
            int i = (int)sound;
            if (Clips[i] == null) Clips[i] = Build(sound);
            return Clips[i];
        }

        private static AudioClip Build(SourceSound sound)
        {
            const int rate = 44100;
            float seconds = sound == SourceSound.Snore ? 1.6f : sound == SourceSound.Throb ? 0.35f : sound == SourceSound.Strike ? 0.8f : sound == SourceSound.Bell ? 1.4f : sound == SourceSound.Hum ? 0.9f : sound == SourceSound.Growl ? 1f : sound == SourceSound.Scrape ? 0.45f : sound == SourceSound.Buzz ? 0.4f : sound == SourceSound.Step ? 0.25f : sound == SourceSound.Tick ? 0.08f : 0.35f;
            int n = (int)(rate * seconds);
            var data = new float[n];
            var rng = new System.Random(11);
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float v;
                switch (sound)
                {
                    case SourceSound.Bell: // soft bell: a fundamental and two bell partials
                    {
                        float env = Mathf.Clamp01(t * 300f) * Mathf.Exp(-t * 3f);
                        v = env * (0.55f * Mathf.Sin(2f * Mathf.PI * 659.25f * t)
                                 + 0.25f * Mathf.Sin(2f * Mathf.PI * 659.25f * 2.76f * t) * Mathf.Exp(-t * 3f)
                                 + 0.15f * Mathf.Sin(2f * Mathf.PI * 659.25f * 5.4f * t) * Mathf.Exp(-t * 6f));
                        break;
                    }
                    case SourceSound.Tick: // clock tick: a click with a woody ring
                    {
                        float env = Mathf.Exp(-t * 90f);
                        v = env * (0.5f * (float)(rng.NextDouble() * 2 - 1) + 0.6f * Mathf.Sin(2f * Mathf.PI * 2400f * t));
                        break;
                    }
                    case SourceSound.Hum: // low hum swelling in and out
                    {
                        float env = Mathf.Sin(Mathf.PI * t / seconds);
                        v = env * (0.6f * Mathf.Sin(2f * Mathf.PI * 110f * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * 220f * t)
                                 + 0.1f * Mathf.Sin(2f * Mathf.PI * 330f * t));
                        break;
                    }
                    case SourceSound.Step: // heavy footstep: a low thump with a scuff
                    {
                        phase += 2f * Mathf.PI * (60f + 90f * Mathf.Exp(-t * 30f)) / rate;
                        float env = Mathf.Clamp01(t * 500f) * Mathf.Exp(-t * 18f);
                        v = env * (0.9f * Mathf.Sin(phase) + 0.35f * Mathf.Sin(3f * phase) + 0.2f * (float)(rng.NextDouble() * 2 - 1));
                        break;
                    }
                    case SourceSound.Scrape: // stone dragged over stone: gritty filtered noise
                    {
                        phase = Mathf.Lerp(phase, (float)(rng.NextDouble() * 2 - 1), 0.18f); // low-passed noise
                        float env = Mathf.Sin(Mathf.PI * t / seconds) * (0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * 31f * t));
                        v = env * (1.4f * phase + 0.12f * Mathf.Sin(2f * Mathf.PI * 180f * t));
                        break;
                    }
                    case SourceSound.Buzz: // electric buzz: danger
                    {
                        float env = Mathf.Clamp01(t * 60f) * Mathf.Clamp01((seconds - t) * 12f);
                        v = env * 0.35f * (Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 140f * t)) + 0.6f * Mathf.Sin(2f * Mathf.PI * 560f * t));
                        break;
                    }
                    case SourceSound.Growl: // rough low growl
                    {
                        phase += 2f * Mathf.PI * (85f - 25f * t / seconds) / rate;
                        float env = Mathf.Sin(Mathf.PI * Mathf.Sqrt(t / seconds)) * (0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * 24f * t));
                        v = env * (0.5f * Mathf.Sin(phase) + 0.35f * Mathf.Sin(2f * phase) + 0.3f * Mathf.Sin(5f * phase));
                        break;
                    }
                    case SourceSound.Throb: // a dead zone's warning: one heavy heartbeat
                    {
                        phase += 2f * Mathf.PI * (75f + 60f * Mathf.Exp(-t * 25f)) / rate;
                        float env = Mathf.Clamp01(t * 200f) * Mathf.Exp(-t * 11f) * Mathf.Clamp01((seconds - t) * 30f);
                        // The overtones carry it on a phone's small speaker.
                        v = env * (0.7f * Mathf.Sin(phase) + 0.35f * Mathf.Sin(2f * phase) + 0.2f * Mathf.Sin(4f * phase));
                        break;
                    }
                    case SourceSound.Strike: // the dead zone fires: a crash over a falling drone
                    {
                        phase += 2f * Mathf.PI * (190f - 120f * t / seconds) / rate;
                        float env = Mathf.Clamp01(t * 300f) * Mathf.Exp(-t * 4f) * Mathf.Clamp01((seconds - t) * 20f);
                        v = env * (0.45f * Mathf.Sign(Mathf.Sin(phase)) + 0.3f * Mathf.Sin(3f * phase)
                                 + 0.5f * (float)(rng.NextDouble() * 2 - 1) * Mathf.Exp(-t * 8f));
                        break;
                    }
                    case SourceSound.Snore: // a sleeper's breath: a rattling breath in, a softer one out
                    {
                        bool breathIn = t < 0.75f;
                        float part = breathIn ? t / 0.75f : (t - 0.75f) / (seconds - 0.75f);
                        phase = Mathf.Lerp(phase, (float)(rng.NextDouble() * 2 - 1), breathIn ? 0.12f : 0.06f); // low-passed noise
                        float env = Mathf.Sin(Mathf.PI * part);
                        float rattle = breathIn ? 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * 27f * t) : 1f;
                        v = env * rattle * (breathIn ? 1.6f * phase + 0.25f * Mathf.Sin(2f * Mathf.PI * 95f * t) : 1.5f * phase);
                        break;
                    }
                    default: // drip: a short rising "plip"
                    {
                        float f = 700f + 1600f * Mathf.Clamp01(t / 0.06f);
                        phase += 2f * Mathf.PI * f / rate;
                        float env = Mathf.Clamp01(t * 400f) * Mathf.Exp(-t * 25f);
                        v = env * Mathf.Sin(phase);
                        break;
                    }
                }
                data[i] = v;
            }
            var clip = AudioClip.Create("Source" + sound, n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
