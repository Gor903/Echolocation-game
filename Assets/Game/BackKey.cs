using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EchoLocation.Game
{
    // Android's back gesture (Unity sends it as the Escape key) goes back from
    // the screen on top: the one opened last that is still showing. The start
    // menu has none, so back does nothing there.
    public class BackKey : MonoBehaviour
    {
        private static readonly List<BackKey> Showing = new List<BackKey>();
        private static int _pressedFrame = -1;

        private Action _back;

        public static void On(GameObject screen, Action back) => screen.AddComponent<BackKey>()._back = back;

        public void OnEnable() => Showing.Add(this);
        public void OnDisable() => Showing.Remove(this);

        public void Update()
        {
            // One press, one screen: going back may show another BackKey in the same frame.
            if (_pressedFrame == Time.frameCount) return;
            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;
            _pressedFrame = Time.frameCount;
            Press();
        }

        public static void Press()
        {
            if (Showing.Count > 0) Showing[Showing.Count - 1]._back?.Invoke();
        }
    }
}
