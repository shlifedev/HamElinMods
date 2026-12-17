using System.Linq;

namespace HamRuins {
    internal static class Footprint {
        // Read the local base once on demand. No tile IDs, item data or coordinates leave this method.
        internal static Ruin Read() {
            var zone = EClass._zone;
            var pc = EClass.pc;
            if (pc == null || zone == null || zone.IsRegion || !zone.IsPCFactionOrTent || EClass._map == null) return null;
            var plan = new Ruin();
            var pos = pc.pos;
            for (int i = 0; i < Ruin.Size; i++) {
                int x = pos.x + i % Ruin.Side - Ruin.Side / 2;
                int z = pos.z + i / Ruin.Side - Ruin.Side / 2;
                if (!EClass._map.bounds.Contains(x, z)) continue;
                var point = new Point(x, z);
                if (!point.cell.isSeen) continue;
                if (point.HasWallOrFence) plan.Place(i, Piece.Wall);
                else if (point.Things.Any(t => t.IsInstalled)) plan.Place(i, Piece.Fixture);
                else if (point.HasBridge || (point.cell.isModified && point.cell._floor > 0))
                    plan.Place(i, Piece.Floor);
            }
            return plan;
        }
    }
}
