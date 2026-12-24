using System.Collections.Generic;

namespace EchoLocation.Core
{
    // The colour a door shares with the key or plate that opens it (Gor,
    // 24 Dec: "green button opens green door"). Worked out from the level,
    // so world files don't name colours. A level's first plate is green and
    // its first key pink; more of them take the colours still free.
    // Clock doors open by themselves, so they get a colour of their own.
    public enum LockColor { Green = 0, Pink = 1, Blue = 2, Clock = 3 }

    public sealed class LockColors
    {
        // Openers a level can have before a colour is used twice.
        public const int Count = 3;

        private static readonly LockColor[] PlateOrder = { LockColor.Green, LockColor.Blue, LockColor.Pink };
        private static readonly LockColor[] KeyOrder = { LockColor.Pink, LockColor.Blue, LockColor.Green };

        // Same order as the level's lists.
        public readonly LockColor[] Plates;
        public readonly LockColor[] Keys;
        public readonly LockColor[] Doors;

        public LockColors(LevelData level)
        {
            Plates = new LockColor[level.Plates.Count];
            Keys = new LockColor[level.Keys.Count];
            Doors = new LockColor[level.Doors.Count];
            var free = new List<LockColor>();
            for (int i = 0; i < Plates.Length; i++) Plates[i] = Next(PlateOrder, free);
            for (int i = 0; i < Keys.Length; i++) Keys[i] = Next(KeyOrder, free);
            for (int i = 0; i < Doors.Length; i++)
            {
                var door = level.Doors[i];
                Doors[i] = door.Key != null ? Keys[level.Keys.FindIndex(k => k.Id == door.Key)]
                    : door.Plate != null ? Plates[level.Plates.FindIndex(p => p.Id == door.Plate)]
                    : LockColor.Clock;
            }
        }

        // The first colour in order that is still free; with none left, all are free again.
        private static LockColor Next(LockColor[] order, List<LockColor> free)
        {
            if (free.Count == 0) free.AddRange(order);
            foreach (var color in order)
                if (free.Remove(color)) return color;
            return order[0];
        }
    }
}
