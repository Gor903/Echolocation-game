using UnityEngine;

namespace EchoLocation.Game
{
    // The version code of this build (17, 18...), the same number on Android and iOS.
    public static class GameVersion
    {
        // Written into Resources by Editor/VersionBuildStep.
        public const string ResourceName = "VersionCode";

        private static int? _code;

        // 0 when unknown.
        public static int Code
        {
            get
            {
                if (_code == null) _code = Read();
                return _code.Value;
            }
            set => _code = value; // tests
        }

        public static void ForgetForTests() => _code = null;

        private static int Read()
        {
#if UNITY_EDITOR
            return UnityEditor.PlayerSettings.Android.bundleVersionCode;
#else
            var text = Resources.Load<TextAsset>(ResourceName);
            return text != null && int.TryParse(text.text, out int code) ? code : 0;
#endif
        }
    }
}
