using System;

namespace EchoLocation.Game
{
    public enum NotificationPermission { NotAsked, Allowed, Blocked }

    // The phone's notifications, as far as the game needs them: one planned message.
    public interface INotificationService
    {
        NotificationPermission Permission { get; }

        // Shows the phone's question; `done` runs after the answer.
        void Ask(Action done);

        // Replaces the message planned before. `when` is the phone's local time.
        void Schedule(DateTime when, string title, string text);
        void Cancel();

        // The phone's settings page for this game.
        void OpenSettings();
    }

    // The editor and tests: nothing to ask and nothing shown.
    public sealed class NullNotificationService : INotificationService
    {
        public NotificationPermission Permission => NotificationPermission.Allowed;
        public void Ask(Action done) => done?.Invoke();
        public void Schedule(DateTime when, string title, string text) { }
        public void Cancel() { }
        public void OpenSettings() { }
    }
}
