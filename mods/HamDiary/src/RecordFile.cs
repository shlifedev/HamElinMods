using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;

namespace HamDiary {
    internal static class RecordFile {
        internal static string PathFor(string directory, string saveId, bool cloud) {
            using (var hash = SHA256.Create()) {
                string key = BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(saveId))).Replace("-", "");
                return Path.Combine(directory, (cloud ? "cloud-" : "local-") + key + ".json");
            }
        }

        internal static Diary Read(string path) {
            if (!File.Exists(path)) return new Diary();
            return JsonConvert.DeserializeObject<Diary>(File.ReadAllText(path))
                ?? throw new InvalidDataException("Empty HamDiary record.");
        }

        internal static void Write(string path, Diary book) {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + ".tmp";
            File.WriteAllText(temp, JsonConvert.SerializeObject(book));
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }
    }
}
