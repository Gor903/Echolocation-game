using UnityEngine;

namespace EchoLocation.Game
{
    // Keeps interactive UI inside Screen.safeArea - camera cutouts and
    // gesture bars must not cover the joystick/voice button (phase 4 rule).
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        // Tests and pictures only: pretend this part of the screen (0..1) is
        // the safe area, to see a phone with a cutout.
        public static Rect? Simulated;

        private RectTransform _rect;
        private Rect _lastSafeArea;

        public void Awake()
        {
            _rect = GetComponent<RectTransform>();
            Apply();
        }

        public void Update()
        {
            if (SafeArea() != _lastSafeArea) Apply();
        }

        private static Rect SafeArea() => Simulated is Rect s
            ? new Rect(s.x * Screen.width, s.y * Screen.height, s.width * Screen.width, s.height * Screen.height)
            : Screen.safeArea;

        private void Apply()
        {
            _lastSafeArea = SafeArea();
            var anchorMin = _lastSafeArea.position;
            var anchorMax = _lastSafeArea.position + _lastSafeArea.size;
            anchorMin.x /= Screen.width;
            anchorMin.y /= Screen.height;
            anchorMax.x /= Screen.width;
            anchorMax.y /= Screen.height;
            _rect.anchorMin = anchorMin;
            _rect.anchorMax = anchorMax;
        }
    }
}
