using System;

namespace HamChaos {
    internal enum Law { Hunger, Pollen, Burden, Magic, Sleep, Wealth, Diet }

    // The shuffle uses its own state. A friend's game, language and installed mods cannot affect the deal.
    internal sealed class Laws {
        internal readonly int Seed;
        internal readonly Law[] Order = (Law[])Enum.GetValues(typeof(Law));

        internal Laws(int seed) {
            Seed = seed;
            uint state = (uint)seed;
            for (int i = Order.Length - 1; i > 0; i--) {
                state ^= state << 13;
                state ^= state >> 17;
                state ^= state << 5;
                int j = (int)(state % (uint)(i + 1));
                Law swap = Order[i];
                Order[i] = Order[j];
                Order[j] = swap;
            }
        }

        // Day one deals the first card. A second pass through the deck strengthens each law in turn.
        internal int Rank(Law law, int day) {
            return (day + Order.Length - 1 - Array.IndexOf(Order, law)) / Order.Length;
        }

        // Elin advances the month after 30 days and the year after 12 months.
        internal static int CalendarDay(int year, int month, int day) {
            return (year * 12 + month - 1) * 30 + day;
        }

        internal static int Pulses(int lastTurn, int turn, int start) {
            return (turn - start) / 10 - (lastTurn - start) / 10;
        }

        internal static int Increase(int value, int max, long amount) {
            return value >= max ? value : (int)Math.Min(max, value + amount);
        }

        internal static int Drain(int value, long cost) {
            return value <= 1 ? value : (int)Math.Max(1, value - cost);
        }

        // Diminishing returns. At rank one a meal restores 3/4, at rank two 3/5, and so on.
        internal static int Diet(int before, int now, int rank) {
            if (before <= now || rank == 0) return now;
            return now + (int)((long)(before - now) * rank / (3 + rank));
        }
    }
}
