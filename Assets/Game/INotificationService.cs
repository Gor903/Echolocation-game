using System;

namespace EchoLocation.Game
{
    public enum NotificationPermission { NotAsked, Allowed, Blocked }

    // The phone's notifications, as far as the game needs them.
    public interface INotificationService
    {
        NotificationPermission Permission { get; }

        // Shows the phone's question; `done` runs after the answer.
        void Ask(Action done);

        // Plans one more message; ids are 1 to PackAccess.MessageDays.Length. `when` is the phone's local time.
        void Schedule(int id, DateTime when, string title, string text);

        // Takes back every planned message.
        void CancelAll();

        // The phone's settings page for this game.
        void OpenSettings();
    }

    // The editor and tests: nothing to ask and nothing shown.
    public sealed class NullNotificationService : INotificationService
    {
        public NotificationPermission Permission => NotificationPermission.Allowed;
        public void Ask(Action done) => done?.Invoke();
        public void Schedule(int id, DateTime when, string title, string text) { }
        public void CancelAll() { }
        public void OpenSettings() { }
    }
}
