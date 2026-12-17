namespace HamBlueprint {
    internal sealed class Courtyard {
        internal enum Result { Building, Complete, Timeout, OverBudget, Mixed }
        internal const int Seconds = 180, Limit = 17;
        const string Plan = "#####"
                          + "#...#"
                          + "#...#"
                          + "#...#"
                          + "##.##";

        // 0 is empty, -1 another block, a positive number the wall material plus one.
        readonly int[] previous = new int[25];
        int material;
        internal int Used { get; private set; }
        internal int Correct { get; private set; }
        internal char Mark(int i) {
            if (previous[i] == 0) return Plan[i];
            return Plan[i] == '#' && previous[i] > 0 ? 'O' : 'X';
        }

        internal Result Check(int[] tiles, float elapsed) {
            if (elapsed >= Seconds) return Result.Timeout;
            Correct = 0;
            bool extra = false;
            for (int i = 0; i < tiles.Length; i++) {
                int tile = tiles[i];
                if (tile != 0 && tile != previous[i]) Used++;
                previous[i] = tile;
                if (tile == 0) continue;
                if (tile > 0) {
                    if (material == 0) material = tile;
                    if (material != tile) return Result.Mixed;
                }
                if (Mark(i) == 'O') Correct++;
                else extra = true;
            }
            if (Used + (15 - Correct) > Limit) return Result.OverBudget;
            return Correct == 15 && !extra ? Result.Complete : Result.Building;
        }
    }
}
