using System;

namespace EchoLocation.Core
{
    // A dead zone (Gor, 24 Dec): a stretch of floor, usually a whole room.
    // Stepping in starts a warning; when it ends, red fills all of it at
    // once and kills whoever is still inside. No spot in it is safe, so the
    // only way to live is to be out in time.
    public sealed class LevelZone
    {
        public Vec2[] Points; // counter-clockwise
        public float Warn;    // seconds from stepping in to the strike
        public float Rest;    // seconds after a strike before it can start again
    }

    // What one dead zone is doing.
    public struct ZoneClock
    {
        public enum Phase { Quiet, Warning, Strike, Rest }

        public const float StrikeSeconds = 0.5f;
        // When the three beats of the warning sound, as shares of it: each
        // comes sooner after the one before.
        public static readonly float[] Beats = { 0.1f, 0.48f, 0.74f };

        private readonly float _warn, _rest;
        private float _time; // into the phase

        public Phase Now { get; private set; }
        public int Strikes { get; private set; }

        public ZoneClock(LevelZone zone)
        {
            _warn = zone.Warn;
            _rest = zone.Rest;
            _time = 0f;
            Now = Phase.Quiet;
            Strikes = 0;
        }

        // 0 to 1 through the phase.
        public float Progress => Now == Phase.Quiet ? 0f : Math.Min(1f, _time / Math.Max(1e-4f, Length(Now)));

        // Beats of the running warning sounded so far.
        public int BeatsSounded
        {
            get
            {
                if (Now != Phase.Warning) return 0;
                int n = 0;
                while (n < Beats.Length && _time >= Beats[n] * _warn) n++;
                return n;
            }
        }

        // `inside`: the player is in the zone now. True when that kills them.
        // Once started, a warning runs to its strike, in or out.
        public bool Advance(float dt, bool inside)
        {
            if (Now == Phase.Quiet)
            {
                // The warning starts now, so the player gets all of it.
                if (inside) Enter(Phase.Warning, 0f);
                return false;
            }
            _time += dt;
            if (_time >= Length(Now))
            {
                float over = _time - Length(Now);
                Enter(Now == Phase.Warning ? Phase.Strike : Now == Phase.Strike ? Phase.Rest : Phase.Quiet, over);
            }
            return Now == Phase.Strike && inside;
        }

        private float Length(Phase phase) =>
            phase == Phase.Warning ? _warn : phase == Phase.Strike ? StrikeSeconds : _rest;

        private void Enter(Phase phase, float time)
        {
            Now = phase;
            _time = time;
            if (phase == Phase.Strike) Strikes++;
        }
    }
}
