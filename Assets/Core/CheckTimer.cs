using System;

namespace EchoLocation.Core
{
    // When to ask the server again after a check it didn't answer: soon at
    // first, then less and less often, and never without a connection.
    // Easy on battery and data.
    public class CheckTimer
    {
        public const double FirstWaitSeconds = 15;
        public const double LongestWaitSeconds = 300;

        private bool _needed;
        private bool _asking;
        private bool _wasOffline;
        private double _wait = FirstWaitSeconds;
        private double _askedAt = double.NegativeInfinity;

        public void Need()
        {
            _needed = true;
            _wait = FirstWaitSeconds;
        }

        public bool Due(double now, bool online)
        {
            if (!online)
            {
                _wasOffline = true;
                return false;
            }
            // The connection is back: no more long waits.
            if (_wasOffline) _wait = FirstWaitSeconds;
            _wasOffline = false;
            return _needed && !_asking && now >= _askedAt + _wait;
        }

        public void Start() => _asking = true;

        public void Finish(double now, bool answered)
        {
            _asking = false;
            if (answered)
            {
                _needed = false;
                _askedAt = double.NegativeInfinity;
                return;
            }
            // The first wait follows the first failure; each later one is twice as long.
            if (!double.IsNegativeInfinity(_askedAt)) _wait = Math.Min(_wait * 2, LongestWaitSeconds);
            _askedAt = now;
        }
    }
}
