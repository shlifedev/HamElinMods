using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;

namespace HamVillageStories {
    internal static class RecordFile {
        internal static string PathFor(string directory, string saveId, bool cloud) {
            using (var hash = SHA256.Create()) {
                string key = BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(saveId))).Replace("-", "");
                return Path.Combine(directory, (cloud ? "cloud-" : "local-") + key + ".json");
            }
        }

        internal static Gazette Read(string path) {
            if (!File.Exists(path)) return new Gazette();
            return JsonConvert.DeserializeObject<Gazette>(File.ReadAllText(path))
                ?? throw new InvalidDataException("Empty HamVillageStories record.");
        }

        internal static void Write(string path, Gazette book) {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + ".tmp";
            File.WriteAllText(temp, JsonConvert.SerializeObject(book));
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }
    }
}
