using UnityEngine;
using UnityEngine.UI;

namespace EchoLocation.Game
{
    // The gold ad sign inside a centred one-line label, where its text says
    // "[ad]" (Gor, 23 Dec: the sign instead of the word). The text gets a gap
    // there and the sign is laid over it.
    public class AdSign : MonoBehaviour
    {
        private const string Token = "[AD]";
        private const int GapSpaces = 5;
        private const float SizePerFont = 1.55f;

        private Text _text;
        private Image _sign;

        public static AdSign On(Text text)
        {
            var sign = text.gameObject.AddComponent<AdSign>();
            sign._text = text;
            sign._sign = SonarStyle.MakeImage(text.transform, "AdIcon", ProceduralSprites.AdIcon(), SonarStyle.Gold, Vector2.zero, Vector2.zero);
            sign._sign.gameObject.SetActive(false);
            return sign;
        }

        // `caps` is already in capitals.
        public void Set(string caps)
        {
            int at = caps.IndexOf(Token, System.StringComparison.Ordinal);
            _sign.gameObject.SetActive(at >= 0);
            if (at < 0)
            {
                _text.text = caps;
                return;
            }
            string before = caps.Substring(0, at).TrimEnd(), after = caps.Substring(at + Token.Length).TrimStart();
            _text.text = before + new string(' ', GapSpaces) + after;

            // The font is monospaced. UiLetterSpacing adds a step after each
            // letter but not after spaces, which have no mesh of their own.
            float advance = _text.preferredWidth / _text.text.Length;
            float step = SonarStyle.LabelSpacing * _text.fontSize;
            float x = (before.Length + GapSpaces * 0.5f - _text.text.Length * 0.5f) * advance
                + (Letters(before) - Letters(after)) * 0.5f * step;
            float size = _text.fontSize * SizePerFont;
            _sign.rectTransform.sizeDelta = new Vector2(size, size);
            _sign.rectTransform.anchoredPosition = new Vector2(x, 0f);
        }

        private static int Letters(string s)
        {
            int n = 0;
            foreach (char c in s) if (c != ' ') n++;
            return n;
        }
    }
}
