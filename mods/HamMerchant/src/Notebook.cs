using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;

namespace HamMerchant {
    // Only the words and numbers seen at a visit survive it. Never keep a reference to
    // the merchant or an item in the notebook or query a previous zone to fill a gap.
    internal sealed class Offer {
        public string Name;
        public int Count, Price;
    }

    internal sealed class Visit {
        public int ZoneId, MerchantId;
        public string Zone, Merchant, Role, Currency, Date;
        public List<Offer> Offers = new List<Offer>();

        static bool Contains(string value, string query) {
            return value != null && value.IndexOf(query, StringComparison.CurrentCultureIgnoreCase) >= 0;
        }

        internal bool MatchesShop(string query) {
            return query.Length == 0 || Contains(Zone, query) || Contains(Merchant, query) || Contains(Role, query);
        }

        internal IEnumerable<Offer> Find(string query) {
            return MatchesShop(query) ? Offers : Offers.Where(item => Contains(item.Name, query));
        }
    }

    internal sealed class Notebook {
        internal readonly List<Visit> Visits;
        readonly string file;

        internal Notebook(string directory, string slot, bool cloud) {
            if (string.IsNullOrWhiteSpace(slot)) throw new ArgumentException("Missing save id.");
            // A filename made from the id with punctuation removed collides across saves.
            string key;
            using (var sha = SHA256.Create())
                key = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(slot))).Replace("-", "");
            file = Path.Combine(directory, (cloud ? "cloud-" : "local-") + key + ".json");
            Visits = File.Exists(file) ? JsonConvert.DeserializeObject<List<Visit>>(File.ReadAllText(file, Encoding.UTF8)) : new List<Visit>();
            if (Visits == null || Visits.Any(v => v == null || v.Offers == null || v.Offers.Any(item => item == null)))
                throw new InvalidDataException("Invalid merchant notebook.");
        }

        internal IEnumerable<Visit> Search(string query) {
            return Visits.Where(visit => visit.MatchesShop(query) || visit.Find(query).Any());
        }

        // The new visit replaces the old stock, even if the merchant sold the last item.
        // Commit the file first so the reader and the disk agree on a failed write.
        internal void Record(Visit visit) {
            var next = Visits.Where(v => v.ZoneId != visit.ZoneId || v.MerchantId != visit.MerchantId).ToList();
            next.Insert(0, visit);
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            string tmp = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try {
                File.WriteAllText(tmp, JsonConvert.SerializeObject(next), Encoding.UTF8);
                if (File.Exists(file)) File.Replace(tmp, file, null);
                else File.Move(tmp, file);
            } finally {
                if (File.Exists(tmp)) File.Delete(tmp);
            }
            Visits.Clear();
            Visits.AddRange(next);
        }
    }
}
