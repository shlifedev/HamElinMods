using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;

namespace HamLegacy {
    // The only data a sharing code contains. It cannot specify an NPC template or an item to generate.
    internal sealed class Life {
        public string Id, Name, Race, Job, Place, Memento, Picture;
        public int Skill, Rank, Gain;

        internal static string Role(string group) => group == "labor" || group == "craft" || group == "general" ? "merchant_fruit" : "trainer";
        internal string Flag => "ham_legacy_" + Id;
        internal const int Size = 32;
        internal const int Pixels = Size * Size * 4;

        internal static string Label(string text) {
            var clean = new StringBuilder();
            text = text ?? "";
            for (int i = 0; i < text.Length && clean.Length < 48; i++) {
                char c = text[i];
                if (char.IsSurrogatePair(text, i)) {
                    if (clean.Length == 47) break;
                    clean.Append(c).Append(text[++i]);
                } else if (!char.IsControl(c) && !char.IsSurrogate(c) && c != '<' && c != '>') clean.Append(c);
            }
            string label = clean.ToString().Trim();
            return label.Length == 0 ? "—" : label;
        }

        internal bool Valid() {
            return Guid.TryParseExact(Id, "N", out _) && Id == Id.ToLowerInvariant()
                && new[] { Name, Race, Job, Place, Memento }.All(s => !string.IsNullOrEmpty(s) && Label(s) == s)
                && Skill >= 0 && Gain >= 0 && Gain <= Rank && Rank <= 9999
                && (Picture == "" || (Picture != null && Picture.Length == (Pixels + 2) / 3 * 4
                    && Convert.FromBase64String(Picture).Length == Pixels));
        }

        internal string Code() => "HL1." + Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(this)));

        internal static Life FromCode(string code) {
            if (code == null || code.Length > 12000 || !code.StartsWith("HL1.", StringComparison.Ordinal)) throw new InvalidDataException();
            string text = Encoding.UTF8.GetString(Convert.FromBase64String(code.Substring(4)));
            var life = JsonConvert.DeserializeObject<Life>(text, new JsonSerializerSettings {
                MaxDepth = 3, TypeNameHandling = TypeNameHandling.None, MissingMemberHandling = MissingMemberHandling.Error
            });
            if (life == null || !life.Valid()) throw new InvalidDataException();
            return life;
        }
    }

    internal sealed class Origin {
        public string Slot, Id = Guid.NewGuid().ToString("N"), Memento;
        public Dictionary<int, int> Initial;
        public bool Recorded;

        internal void Describe(Life life, Dictionary<int, int> skills) {
            life.Id = Id;
            foreach (var pair in skills.OrderBy(p => p.Key)) {
                int rank = Math.Min(9999, Math.Max(0, pair.Value));
                int gain = Math.Max(0, rank - (Initial.TryGetValue(pair.Key, out int first) ? first : 0));
                if (gain < life.Gain || (gain == life.Gain && rank <= life.Rank)) continue;
                life.Skill = pair.Key;
                life.Rank = rank;
                life.Gain = gain;
            }
        }
    }

    internal sealed class Archive {
        public List<Origin> Origins = new List<Origin>();
        public List<Life> Lives = new List<Life>();

        internal Origin Observe(string slot, Dictionary<int, int> skills) {
            var origin = Origins.Find(o => o.Slot == slot);
            if (origin != null) Origins.Remove(origin);
            else origin = new Origin { Slot = slot, Initial = skills };
            Origins.Insert(0, origin);
            if (Origins.Count > 32) Origins.RemoveAt(32);
            return origin;
        }

        internal bool Remember(Life life) {
            if (!life.Valid()) throw new InvalidDataException();
            if (Lives.Any(l => l.Id == life.Id)) return false;
            var origin = Origins.Find(o => o.Id == life.Id);
            if (origin != null) origin.Recorded = true;
            Lives.Insert(0, life);
            if (Lives.Count > 8) Lives.RemoveAt(8);
            return true;
        }

        internal static Archive Read(string path) {
            if (!File.Exists(path)) return new Archive();
            var book = JsonConvert.DeserializeObject<Archive>(File.ReadAllText(path));
            if (book == null || book.Origins == null || book.Origins.Count > 32 || book.Lives == null || book.Lives.Count > 8
                || book.Lives.Any(l => l == null || !l.Valid())
                || book.Origins.Any(o => o == null || o.Initial == null || !Guid.TryParseExact(o.Id, "N", out _)))
                throw new InvalidDataException();
            return book;
        }

        internal void Write(string path) {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try {
                File.WriteAllText(temp, JsonConvert.SerializeObject(this));
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
            } finally {
                if (File.Exists(temp)) File.Delete(temp);
            }
        }
    }
}
