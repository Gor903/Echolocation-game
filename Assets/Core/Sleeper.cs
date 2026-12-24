using System;
using System.Collections.Generic;

namespace EchoLocation.Core
{
    // The mind of a sleeper (Gor, 24 Dec). It hears only what is sounded
    // close to it, walls or not. Each wave the player sends there counts, and
    // the count never goes back down; the last one, or a single decoy bell,
    // wakes it. Then it gets up and runs after the player, wherever they are,
    // and never sleeps again.
    public sealed class SleeperMind
    {
        // From waking to running: the player's head start.
        public const float RiseSeconds = 0.7f;
        // Awake, it looks for the way to the player again this often.
        private const float LookSeconds = 0.2f;

        private readonly LevelHunter _hunter;
        private readonly BodyWalk _walk;
        private readonly List<(float inSeconds, bool bell)> _coming = new List<(float, bool)>();
        private float _rising, _nextLook;

        public Vec2 Position => _walk.Position;
        // Sounds that counted so far, at most LevelHunter.Wakes.
        public int Heard { get; private set; }
        public bool Awake => Heard >= _hunter.Wakes;
        public bool Chasing => Awake && _rising <= 0f;

        public SleeperMind(LevelHunter hunter, LevelData level)
        {
            _hunter = hunter;
            _walk = new BodyWalk(hunter, level);
        }

        // A wave was sent (bell: a decoy bell rang) at `where`; it takes a
        // moment to get here.
        public void Hear(Vec2 where, float waveSpeed, bool bell = false)
        {
            float distance = Vec2.Distance(where, Position);
            if (Awake || distance > _hunter.Hears) return;
            _coming.Add((distance / Math.Max(0.01f, waveSpeed), bell));
        }

        // ownFirst/ownCount: as for NoiseChase.
        public void Advance(float dt, Vec2 player, IReadOnlyList<Segment> segments, int ownFirst, int ownCount, Func<int, bool> doorOpen)
        {
            if (!Awake)
            {
                for (int i = 0; i < _coming.Count; i++)
                {
                    var sound = _coming[i];
                    sound.inSeconds -= dt;
                    _coming[i] = sound;
                    if (sound.inSeconds > 0f) continue;
                    _coming.RemoveAt(i--);
                    Heard = sound.bell ? _hunter.Wakes : Math.Min(_hunter.Wakes, Heard + 1);
                }
                if (Awake) _rising = RiseSeconds;
                return;
            }
            if (_rising > 0f)
            {
                _rising -= dt;
                return;
            }
            _nextLook -= dt;
            if (_nextLook <= 0f)
            {
                _nextLook = LookSeconds;
                _walk.GoTo(player, doorOpen);
            }
            _walk.Advance(dt, _hunter.Speed, segments, ownFirst, ownCount);
        }
    }
}
