using System;

namespace EchoLocation.Game
{
    // The one ad request still waiting for its ad. Two waiting at once let the
    // second find the ad taken and open its levels for free.
    public sealed class WaitingAd
    {
        private Action<AdOutcome> _done;
        private Func<bool> _wanted;
        private int _ticket;

        // Drops the request waiting before, if any. Returns this one's ticket.
        public int Begin(Action<AdOutcome> done, Func<bool> stillWanted)
        {
            var earlier = _done;
            _done = done;
            _wanted = stillWanted;
            int ticket = ++_ticket;
            earlier?.Invoke(AdOutcome.Cancelled);
            return ticket;
        }

        public bool IsWaiting(int ticket) => ticket == _ticket && _done != null;

        public bool StillWanted => _done != null && (_wanted == null || _wanted());

        // The caller answers the request now: its callback, or null if it was
        // answered already or is no longer wanted (then it hears Cancelled).
        public Action<AdOutcome> Take(int ticket)
        {
            if (!IsWaiting(ticket)) return null;
            bool wanted = StillWanted;
            var done = _done;
            _done = null;
            _wanted = null;
            if (wanted) return done;
            done(AdOutcome.Cancelled);
            return null;
        }
    }
}
