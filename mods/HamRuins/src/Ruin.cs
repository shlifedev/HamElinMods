using System;
using System.Collections.Generic;

namespace HamRuins {
    internal enum Piece : byte { Empty, Wall, Floor, Fixture }
    internal enum Phase { Design, Repair, Compare }

    internal sealed class Ruin {
        internal const int Side = 9, Size = Side * Side, Minimum = 6;
        readonly Piece[] board = new Piece[Size];
        readonly bool[] damaged = new bool[Size];
        readonly int[] stock = new int[4];
        Piece[] original;
        byte generation;

        internal Phase Mode { get; private set; }
        internal int Lost { get; private set; }
        internal int Correct { get; private set; }
        internal int Remaining(Piece piece) { return stock[(int)piece]; }
        internal bool Damaged(int i) { return damaged[i]; }
        internal Piece Tile(int i) { return board[i]; }
        internal Piece Original(int i) { return original[i]; }

        internal bool CanShare {
            get {
                if (Mode != Phase.Design) return false;
                int built = 0;
                foreach (var piece in board)
                    if (piece != Piece.Empty) built++;
                return built >= Minimum;
            }
        }

        // Click the same material twice to take it back. An unsuccessful swap costs nothing.
        internal bool Place(int i, Piece piece) {
            if (Mode == Phase.Compare || piece == Piece.Empty) return false;
            Piece before = board[i];
            Piece next = piece == before ? Piece.Empty : piece;
            if (Mode == Phase.Repair) {
                if (!damaged[i] || (next != Piece.Empty && Remaining(next) == 0)) return false;
                if (before != Piece.Empty) stock[(int)before]++;
                if (next != Piece.Empty) stock[(int)next]--;
            }
            board[i] = next;
            return true;
        }

        // HR1 contains a generation, 81 two-bit cells, then a checksum for copying errors.
        // Re-encoding on import checks both the checksum and unused bits.
        byte[] Pack() {
            var data = new byte[24];
            data[0] = generation;
            for (int i = 0; i < Size; i++)
                data[1 + i / 4] |= (byte)((int)board[i] << (2 * (i % 4)));
            int check = 1;
            for (int i = 0; i < 22; i++) check = (check * 257 + data[i]) % 65521;
            data[22] = (byte)(check >> 8);
            data[23] = (byte)(check & 255);
            return data;
        }

        internal string Code() {
            return CanShare ? "HR1-" + Convert.ToBase64String(Pack()) : "";
        }

        internal static Ruin Import(string code) {
            if (code == null || code.Length > 48) return null;
            code = code.Trim();
            if (code.Length != 36 || !code.StartsWith("HR1-", StringComparison.Ordinal)) return null;
            byte[] data;
            try { data = Convert.FromBase64String(code.Substring(4)); }
            catch (FormatException) { return null; }
            if (data.Length != 24) return null;
            var next = new Ruin { generation = data[0] };
            for (int i = 0; i < Size; i++)
                next.board[i] = (Piece)((data[1 + i / 4] >> (2 * (i % 4))) & 3);
            if (next.Code() != code || !next.Begin()) return null;
            return next;
        }

        // Draw without replacement. Use a local sequence so a code gives every player
        // the same gaps without reading or advancing the game's random state.
        void Hide(List<int> cells, int count, ref uint seed) {
            while (count-- > 0) {
                seed = unchecked(seed * 1664525u + 1013904223u);
                int pick = (int)(seed % (uint)cells.Count);
                int i = cells[pick];
                cells.RemoveAt(pick);
                damaged[i] = true;
                if (board[i] != Piece.Empty) stock[(int)board[i]]++;
                board[i] = Piece.Empty;
            }
        }

        internal bool Begin() {
            if (!CanShare) return false;
            var data = Pack();
            uint seed = (uint)(data[22] * 256 + data[23]);
            var built = new List<int>();
            var spaces = new List<int>();
            for (int i = 0; i < Size; i++)
                (board[i] == Piece.Empty ? spaces : built).Add(i);
            original = (Piece[])board.Clone();
            Lost = (built.Count + 2) / 3;
            Hide(built, Lost, ref seed);
            Hide(spaces, Math.Min(spaces.Count, (Lost + 1) / 2), ref seed);
            Mode = Phase.Repair;
            return true;
        }

        // A positive clue is still missing. A negative clue means an excess.
        internal int Clue(Piece piece, int line, bool column) {
            int difference = 0;
            for (int n = 0; n < Side; n++) {
                int i = column ? n * Side + line : line * Side + n;
                if (original[i] == piece) difference++;
                if (board[i] == piece) difference--;
            }
            return difference;
        }

        internal bool Finish() {
            if (Mode != Phase.Repair || stock[1] + stock[2] + stock[3] != 0) return false;
            for (int i = 0; i < Size; i++)
                if (damaged[i] && board[i] != Piece.Empty && board[i] == original[i]) Correct++;
            Mode = Phase.Compare;
            return true;
        }

        internal void Extend() {
            if (Mode != Phase.Compare) return;
            // Keep the player's reconstruction, including any creative deviations.
            generation = unchecked((byte)(generation + 1));
            Mode = Phase.Design;
            original = null;
            Array.Clear(damaged, 0, Size);
            Correct = Lost = 0;
        }
    }
}
