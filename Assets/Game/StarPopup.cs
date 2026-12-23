using System;
using UnityEngine;
using UnityEngine.UI;
using EchoLocation.Core;

namespace EchoLocation.Game
{
    // What a player sees when a tenth level still needs stars
    // (Core.StarGate): a gold star on the button that would play it, and the
    // popup it opens, with the stars so far and the levels to win more in.
    public static class StarPopup
    {
        private const float IconSize = 46f;

        // `chooseLevel` null (already in the level select) leaves only OK.
        public static InfoPopup Show(RectTransform parent, Button template, int index, Action chooseLevel)
        {
            var popup = InfoPopup.Open(parent, template, "StarPopup", StringKey.MoreLevels);
            popup.SetTitle(Strings.Format(StringKey.LevelChoice, index + 1));
            int have = LevelSession.StarsBefore(index);
            int more = StarGate.Needed - have;
            string range = StarGate.RangeLabel(index);
            popup.SayStars($"{have} / {StarGate.Needed}",
                more == 1 ? Strings.Format(StringKey.GetOneMoreStar, range) : Strings.Format(StringKey.GetMoreStars, more, range));
            popup.SetProgress(have / (float)StarGate.Needed, SonarStyle.Gold);
            if (chooseLevel != null)
            {
                popup.SetMain(Strings.Get(StringKey.ChooseLevel), () =>
                {
                    popup.Close();
                    chooseLevel();
                });
            }
            return popup;
        }

        // Marks a styled button of `parent` that would play the level.
        public static void Mark(Button button, RectTransform parent, int index)
        {
            var line = BlockAd.Sign(button, parent, "StarIcon", ProceduralSprites.Star4(), IconSize);
            line.text = SonarStyle.Caps(Strings.Format(StringKey.StarsForLevel, LevelSession.StarsBefore(index), StarGate.Needed, index + 1));
        }
    }
}
