using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using EchoLocation.Core;

namespace EchoLocation.Tests
{
    // Messages Gor writes in the cloud for the phone to show (25 Dec).
    public class PlayerMessagesTests
    {
        private const string Update = "{ \"messages\": [ { \"text\": \"Update the game\", \"first\": \"2027-01-10\", \"last\": \"2027-01-16\", \"everyDays\": 3, \"hour\": 12, \"olderThan\": 18 } ] }";

        private static string[] Plan(string json, string now, int version) =>
            PlayerMessages.Plan(PlayerMessages.Parse(json), DateTime.Parse(now), version).Select(m => $"{m.When:MM-dd HH} {m.Text}").ToArray();

        private static string One(string rest) => "{ \"messages\": [ { \"text\": \"Hi\", " + rest + " } ] }";

        [Test]
        public void Schedule_ShowsOnItsDays()
        {
            CollectionAssert.AreEqual(new[] { "01-10 12 Update the game", "01-13 12 Update the game", "01-16 12 Update the game" }, Plan(Update, "2026-12-26", 17));
            CollectionAssert.AreEqual(new[] { "01-16 12 Update the game" }, Plan(Update, "2027-01-13 12:00", 17), "past ones are not sent late");
            Assert.IsEmpty(Plan(Update, "2027-02-01", 17));
        }

        [TestCase(18)]
        [TestCase(19)]
        [TestCase(0)]
        public void UpdateMessage_IsOnlyForOlderGames(int version) => Assert.IsEmpty(Plan(Update, "2026-12-26", version));

        [Test]
        public void OnlyTextAndDay_OneMessageForEveryone() =>
            CollectionAssert.AreEqual(new[] { "01-01 18 Hi" }, Plan(One("\"first\": \"2027-01-01\""), "2026-12-26", 0));

        [Test]
        public void ManyMessages_TheSoonestArePlanned()
        {
            string json = "{ \"messages\": [ { \"text\": \"Late\", \"first\": \"2027-06-01\", \"last\": \"2028-06-01\" }, { \"text\": \"Soon\", \"first\": \"2027-01-01\" } ] }";
            var plan = Plan(json, "2026-12-26", 17);
            Assert.AreEqual(PlayerMessages.MostPlanned, plan.Length);
            Assert.AreEqual("01-01 18 Soon", plan[0]);
        }

        [TestCase("nonsense")]
        [TestCase("{ }")]
        [TestCase("{ \"format\": 2, \"messages\": [] }")]
        [TestCase("{ \"messages\": [ { \"first\": \"2027-01-01\" } ] }")]
        [TestCase("{ \"messages\": [ { \"text\": \"Hi\" } ] }")]
        [TestCase("{ \"messages\": [ { \"text\": \"Hi\", \"first\": \"1 Jan\" } ] }")]
        [TestCase("{ \"messages\": [ { \"text\": \"Hi\", \"first\": \"2027-01-02\", \"last\": \"2027-01-01\" } ] }")]
        [TestCase("{ \"messages\": [ { \"text\": \"Hi\", \"first\": \"2027-01-01\", \"everyDays\": 0 } ] }")]
        [TestCase("{ \"messages\": [ { \"text\": \"Hi\", \"first\": \"2027-01-01\", \"hour\": 24 } ] }")]
        [TestCase("{ \"messages\": [ { \"text\": \"Hi\", \"first\": \"2027-01-01\", \"olderThan\": \"18\" } ] }")]
        public void Mistakes_AreRefused(string json) => Assert.Throws<LevelFormatException>(() => PlayerMessages.Parse(json));

        [Test]
        public void TheCloudFile_CanBeRead()
        {
            string root = Environment.GetEnvironmentVariable("ECHO_PROJECT_ROOT") ?? Directory.GetCurrentDirectory();
            Assert.DoesNotThrow(() => PlayerMessages.Parse(File.ReadAllText(Path.Combine(root, "cloud", "levels", "messages.json"))));
        }
    }
}
