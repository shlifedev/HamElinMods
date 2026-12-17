using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;

namespace HamInheritance {
    // A seal belongs to one confirmed handoff. Its two receipts travel with the native saves.
    internal sealed class Parcel {
        public string Donor, Recipient, Item, Material, Signature;
        public int Seal;
        public bool Saved, Delivering;

        internal static bool Supported(string id) => id == "log" || id == "ingot";

        internal bool Valid() {
            return Supported(Item) && !string.IsNullOrEmpty(Material) && !string.IsNullOrEmpty(Signature)
                && Seal > 0 && !string.IsNullOrEmpty(Donor) && Recipient != Donor
                && (Recipient == null ? !Delivering : Saved && Recipient.Length > 0);
        }
    }

    internal sealed class Journal {
        [JsonProperty(Required = Required.Always)] public List<string> Sent = new List<string>();
        [JsonProperty(Required = Required.Always)] public List<string> Received = new List<string>();
        [JsonProperty(Required = Required.AllowNull)] public Parcel Pending;

        internal bool CanSend(string slot, int sent) => Pending == null && !string.IsNullOrEmpty(slot)
            && sent == 0 && !Sent.Contains(slot);

        internal void Reserve(string slot, int sent, string item, string material, string signature) {
            if (!CanSend(slot, sent)) throw new InvalidOperationException("Cannot reserve this inheritance");
            var parcel = new Parcel {
                Donor = slot, Seal = (Guid.NewGuid().GetHashCode() & int.MaxValue) | 1, Item = item, Material = material, Signature = signature
            };
            if (!parcel.Valid()) throw new InvalidDataException();
            Pending = parcel;
        }

        internal bool Cancel(string slot, int seal) {
            if (Pending == null || Pending.Saved || Pending.Donor != slot || Pending.Seal != seal) return false;
            Pending = null;
            return true;
        }

        internal bool CanInvite(string slot, int received) {
            return Pending != null && Pending.Saved && Pending.Recipient == null && !string.IsNullOrEmpty(slot)
                && slot != Pending.Donor && !Received.Contains(slot) && !Sent.Contains(slot) && received == 0;
        }

        internal bool CanReceive(string slot, int invitation, int received) {
            return Pending != null && Pending.Saved && !Pending.Delivering && !string.IsNullOrEmpty(slot)
                && slot == Pending.Recipient && invitation == Pending.Seal && received == 0;
        }

        internal void Claim(string slot, int invitation, int received, int seal) {
            if (!CanReceive(slot, invitation, received) || seal != Pending.Seal)
                throw new InvalidOperationException("Inheritance unavailable");
            Pending.Delivering = true;
        }

        // A fresh load without the matching flag rolled back the bag change. A recipient keeps
        // the exclusive right to retry. A completed receipt is final, even on an older backup.
        internal bool Confirm(string slot, int sent, int invitation, int received, bool loaded) {
            if (Pending == null) return false;
            if (!Pending.Saved && slot == Pending.Donor) {
                if (sent == Pending.Seal) {
                    Pending.Saved = true;
                    Sent.Add(slot);
                } else if (loaded && sent == 0) Pending = null;
                else return false;
                return true;
            }
            // Require a saved recipient before handing over the item. A failed first save
            // must not strand the parcel in a new world that never reached disk.
            if (CanInvite(slot, received) && invitation == Pending.Seal && sent == 0) {
                Pending.Recipient = slot;
                return true;
            }
            if (Pending.Delivering && slot == Pending.Recipient && invitation == Pending.Seal) {
                if (received == Pending.Seal) {
                    Received.Add(slot);
                    Pending = null;
                } else if (loaded && received == 0) Pending.Delivering = false;
                else return false;
                return true;
            }
            return false;
        }

        internal static void Edit(string folder, Func<Journal, bool> change) {
            Directory.CreateDirectory(folder);
            using (File.Open(Path.Combine(folder, "transfer.lock"), FileMode.OpenOrCreate, FileAccess.Write, FileShare.None)) {
                string path = Path.Combine(folder, "transfer.json");
                var book = File.Exists(path) ? JsonConvert.DeserializeObject<Journal>(File.ReadAllText(path)) : new Journal();
                var parcel = book?.Pending;
                if (book == null || (parcel != null && (!parcel.Valid() || book.Sent.Contains(parcel.Donor) != parcel.Saved
                    || (parcel.Recipient != null && book.Received.Contains(parcel.Recipient)))))
                    throw new InvalidDataException("Invalid inheritance journal");
                if (!change(book)) return;
                string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try {
                    File.WriteAllText(temp, JsonConvert.SerializeObject(book));
                    if (File.Exists(path)) File.Replace(temp, path, null);
                    else File.Move(temp, path);
                } finally {
                    if (File.Exists(temp)) File.Delete(temp);
                }
            }
        }
    }
}
