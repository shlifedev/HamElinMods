using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;

namespace HamMuseum {
    internal sealed class Exhibit {
        public string Name { get; set; }
        public string Zone { get; set; }
        public int Turn { get; set; }
        public bool Creature { get; set; }
        public bool Shown { get; set; }
    }

    internal sealed class Collection {
        internal const int Capacity = 5;
        readonly Dictionary<string, Exhibit> records;
        readonly string path;

        internal Collection(string folder, string slot, bool cloud) {
            if (string.IsNullOrEmpty(slot)) throw new ArgumentException("Missing save slot.");
            string key = BitConverter.ToString(Encoding.UTF8.GetBytes(slot)).Replace("-", "");
            path = Path.Combine(folder, (cloud ? "cloud-" : "local-") + key + ".json");
            records = File.Exists(path)
                ? JsonConvert.DeserializeObject<Dictionary<string, Exhibit>>(File.ReadAllText(path))
                : new Dictionary<string, Exhibit>();
            if (records == null || records.Values.Any(e => e == null || e.Name == null || e.Zone == null))
                throw new InvalidDataException("Invalid museum collection.");
        }

        internal void Save() {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string tmp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try {
                File.WriteAllText(tmp, JsonConvert.SerializeObject(records));
                if (File.Exists(path)) File.Replace(tmp, path, null);
                else File.Move(tmp, path);
            } finally {
                if (File.Exists(tmp)) File.Delete(tmp);
            }
        }

        internal void Record(bool creature, string id, string name, string zone, int turn) {
            if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(name) || string.IsNullOrEmpty(zone)) return;
            string key = (creature ? "creature:" : "item:") + id;
            if (!records.ContainsKey(key)) records[key] = new Exhibit { Creature = creature, Name = name, Zone = zone, Turn = turn };
        }

        internal int Count => records.Count;
        internal int Displayed => records.Values.Count(e => e.Shown);

        internal Exhibit[] Browse(bool? creatures) {
            return records.Values.Where(e => creatures.HasValue ? e.Creature == creatures.Value : e.Shown)
                .OrderByDescending(e => e.Turn).ThenBy(e => e.Name).ToArray();
        }

        internal bool Toggle(Exhibit exhibit) {
            if (!exhibit.Shown && Displayed >= Capacity) return false;
            exhibit.Shown = !exhibit.Shown;
            return true;
        }
    }
}
