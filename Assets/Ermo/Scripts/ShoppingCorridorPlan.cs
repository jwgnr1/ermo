using UnityEngine;

namespace Ermo
{
    // Which rare set piece takes over a whole segment. Specials are the rarest
    // event in the ladder: doors > escalators > arcade / food court.
    public enum ShoppingCorridorSpecial
    {
        None = 0,
        Arcade = 1,
        FoodCourt = 2
    }

    // Deterministic plan for one corridor chunk. Nothing here touches a
    // Transform or a Mesh: the builder only reads the plan. Plans depend on the
    // seed (store variation and special type) and on the chunk index (events),
    // so the same seed and index always produce the same corridor.
    public sealed class ShoppingCorridorPlan
    {
        public readonly int index;
        public readonly ShoppingCorridorSpecial special;
        public readonly bool escalatorEast;
        public readonly bool escalatorWest;
        public readonly bool doorEast;
        public readonly bool doorWest;
        public readonly int variationEast0;
        public readonly int variationEast1;
        public readonly int variationWest0;
        public readonly int variationWest1;

        public bool HasEscalator => escalatorEast || escalatorWest;
        public bool HasDoor => doorEast || doorWest;
        public bool IsSpecial => special != ShoppingCorridorSpecial.None;
        public bool IsEvent => HasEscalator || HasDoor || IsSpecial;

        // allowDoors is false for the upper floor: it is the same corridor,
        // same shops and same escalators, but without any door.
        public ShoppingCorridorPlan(ShoppingCorridorSettings settings, int index, bool allowDoors = true)
        {
            this.index = Mathf.Max(0, index);
            uint hash = WorldHash.Of(settings.seed + "/shopping-corridor/" + this.index);

            int specialInterval = Mathf.Max(1, settings.specialInterval);
            bool isSpecial = this.index > 0 && specialInterval > 0 &&
                this.index % specialInterval == 0;
            if (isSpecial)
                special = (hash & 2u) == 0u ? ShoppingCorridorSpecial.Arcade : ShoppingCorridorSpecial.FoodCourt;

            bool escalator = !isSpecial && this.index > 0 && settings.escalatorInterval > 0 &&
                this.index % settings.escalatorInterval == 0;
            bool door = allowDoors && !isSpecial && !escalator && this.index > 0 &&
                settings.doorInterval > 0 && this.index % settings.doorInterval == 0;

            if (escalator)
            {
                if (settings.escalatorsOnBothSides)
                {
                    escalatorEast = escalatorWest = true;
                }
                else if ((hash & 1u) == 0u)
                {
                    escalatorEast = true;
                }
                else
                {
                    escalatorWest = true;
                }
            }

            if (door)
            {
                doorEast = doorWest = true;
            }

            int count = Mathf.Max(1, settings.variations != null ? settings.variations.Length : 1);
            variationEast0 = Pick(hash, 0, count);
            variationEast1 = Pick(hash, 1, count);
            variationWest0 = Pick(hash, 2, count);
            variationWest1 = Pick(hash, 3, count);
            // Two identical windows side by side read as a bug, so nudge the
            // second bay away from the first one.
            if (variationEast1 == variationEast0) variationEast1 = (variationEast1 + 1) % count;
            if (variationWest1 == variationWest0) variationWest1 = (variationWest1 + 1) % count;
        }

        private static int Pick(uint hash, int slot, int count)
            => (int)((hash + (uint)(slot * 2654435761u)) % (uint)count);

        // Every door resolves its cinema from the seed, its chunk index and its
        // side. Nothing is stored: re-entering the same door always rebuilds the
        // same room, and another seed produces another set of anomalous rooms.
        public static bool IsAnomaly(ShoppingCorridorSettings settings, int index, int side)
        {
            if (settings == null || !settings.cinemaEnabled || index <= 0) return false;
            float chance = Mathf.Clamp01(settings.cinemaAnomalyChance);
            if (chance <= 0f) return false;
            if (chance >= 1f) return true;
            int normalizedSide = side >= 0 ? 1 : -1;
            uint hash = WorldHash.Of(settings.seed + "/cinema-anomaly/" + index + "/" + normalizedSide);
            uint threshold = (uint)Mathf.RoundToInt(chance * 10000f);
            return hash % 10000u < threshold;
        }

        // Which security feed a room shows. It is independent from the anomaly
        // so a normal room still has a stable, varied image per door.
        public static int SecurityFeed(ShoppingCorridorSettings settings, int index, int side, int feedCount)
        {
            if (feedCount <= 0) return 0;
            int normalizedSide = side >= 0 ? 1 : -1;
            string seed = settings != null ? settings.seed : "shopping-1985";
            uint hash = WorldHash.Of(seed + "/cinema-feed/" + index + "/" + normalizedSide);
            return (int)(hash % (uint)feedCount);
        }

        public int Variation(int side, int slot)
        {
            if (side > 0) return slot == 0 ? variationEast0 : variationEast1;
            return slot == 0 ? variationWest0 : variationWest1;
        }

        public bool EscalatorOn(int side) => side > 0 ? escalatorEast : escalatorWest;
        public bool DoorOn(int side) => side > 0 ? doorEast : doorWest;
    }
}
