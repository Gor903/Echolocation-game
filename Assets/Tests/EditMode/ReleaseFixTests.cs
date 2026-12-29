using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using EchoLocation.Game;

namespace EchoLocation.Tests
{
    public class ReleaseFixTests
    {
        [Test]
        public void SecondAdRequest_DropsTheFirst_SoOnlyOneGetsTheAd()
        {
            var waiting = new WaitingAd();
            var first = new List<AdOutcome>();
            var second = new List<AdOutcome>();
            int a = waiting.Begin(first.Add, null);
            int b = waiting.Begin(second.Add, null);

            CollectionAssert.AreEqual(new[] { AdOutcome.Cancelled }, first);
            Assert.IsNull(waiting.Take(a), "the first no longer waits");
            var done = waiting.Take(b);
            Assert.IsNotNull(done);
            Assert.IsNull(waiting.Take(b), "answered once");
            Assert.IsEmpty(second, "nothing is said until the ad answers");
        }

        [Test]
        public void AdForAScreenThatIsGone_IsNotShown()
        {
            var waiting = new WaitingAd();
            var heard = new List<AdOutcome>();
            bool there = true;
            int ticket = waiting.Begin(heard.Add, () => there);
            there = false;

            Assert.IsNull(waiting.Take(ticket));
            CollectionAssert.AreEqual(new[] { AdOutcome.Cancelled }, heard);
        }

        [Test]
        public void SecondFinger_DoesNotMoveOrReleaseTheStick()
        {
            var go = new GameObject("touch", typeof(RectTransform));
            try
            {
                var touch = go.AddComponent<TouchUiSource>();
                touch.joystickBackground = go.GetComponent<RectTransform>();
                touch.joystickKnob = new GameObject("knob", typeof(RectTransform)).GetComponent<RectTransform>();
                touch.joystickKnob.SetParent(go.transform);
                touch.joystickTrigger = go.AddComponent<EventTrigger>();
                touch.Awake();

                Send(touch.joystickTrigger, EventTriggerType.PointerDown, 1, new Vector2(100f, 0f));
                Vector2 held = touch.MoveAxis;
                Send(touch.joystickTrigger, EventTriggerType.PointerDown, 2, new Vector2(-100f, 0f));
                Send(touch.joystickTrigger, EventTriggerType.Drag, 2, new Vector2(-100f, 0f));
                Send(touch.joystickTrigger, EventTriggerType.PointerUp, 2, Vector2.zero);
                Assert.AreEqual(held, touch.MoveAxis);
                Assert.AreNotEqual(Vector2.zero, held);

                Send(touch.joystickTrigger, EventTriggerType.PointerUp, 1, Vector2.zero);
                Assert.AreEqual(Vector2.zero, touch.MoveAxis);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        private static void Send(EventTrigger trigger, EventTriggerType type, int pointer, Vector2 at)
        {
            var data = new PointerEventData(null) { pointerId = pointer, position = at };
            foreach (var entry in trigger.triggers)
                if (entry.eventID == type) entry.callback.Invoke(data);
        }
    }
}
