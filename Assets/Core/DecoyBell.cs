using System;

namespace EchoLocation.Core
{
    // A decoy bell on the floor (Gor, 24 Dec). The player touches it, it
    // counts down and rings: hunters that listen go to it instead of to the
    // player, and a sleeper close to it wakes up.
    public sealed class LevelBell
    {
        // How close the player's centre must come to touch it (as for keys).
        public const float TouchRadius = LevelCheck.KeyPickupRadius;

        public Vec2 Position;
        public float Seconds; // from the touch to the ring

        public bool TouchedFrom(Vec2 player) => Vec2.Distance(player, Position) <= TouchRadius;
    }

    // What one decoy bell is doing. It can be used again and again, but the
    // player has to step away and come back to start it again.
    public struct BellClock
    {
        private readonly float _seconds;
        private bool _wasTouched;

        public bool Counting { get; private set; }
        public float Left { get; private set; } // seconds to the ring
        public int Rings { get; private set; }
        // The number to show: 3, 2, 1; 0 when it isn't counting.
        public int Count => Counting ? (int)Math.Ceiling(Left) : 0;

        public BellClock(LevelBell bell)
        {
            _seconds = bell.Seconds;
            _wasTouched = false;
            Counting = false;
            Left = 0f;
            Rings = 0;
        }

        // True when it rings now.
        public bool Advance(float dt, bool touched)
        {
            bool started = touched && !_wasTouched && !Counting;
            _wasTouched = touched;
            if (started)
            {
                Counting = true;
                Left = _seconds;
                return false;
            }
            if (!Counting) return false;
            Left -= dt;
            if (Left > 0f) return false;
            Counting = false;
            Left = 0f;
            Rings++;
            return true;
        }
    }
}
