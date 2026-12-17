using System;
using System.IO;
using System.Linq;

namespace HamInheritance {
    internal static class Cargo {
        internal static bool Eligible(Thing t) {
            return t != null && !t.isDestroyed && t.Num > 0 && Parcel.Supported(t.id)
                && ReferenceEquals(t.parent, EClass.pc) && !t.isEquipped && !t.IsInstalled && !t.IsHotItem
                && !ReferenceEquals(t, EClass.pc.held) && !t.c_isImportant && t.IsIdentified
                && !t.isNPCProperty && !t.isLostProperty && string.IsNullOrEmpty(t.c_altName)
                && t.trait != null && t.trait.CanStack && t.trait.CanBeDropped && !t.trait.CanOnlyCarry && t.trait.Decay == 0
                && !t.IsContainer && (t.things == null || t.things.Count == 0) && t.encLV == 0 && t.blessedState == BlessedState.Normal
                && t.c_charges == 0 && (t.sockets == null || t.sockets.Count == 0)
                && t.material != null && !string.IsNullOrEmpty(t.material.alias);
        }

        // Only send items the game would stack with a freshly generated unit of the same material.
        internal static string Signature(Thing t) {
            string effects = t.elements?.dict == null ? "" : string.Join(",", t.elements.dict.Values.Where(e => e.Value != 0).OrderBy(e => e.id)
                .Select(e => e.id + "=" + e.Value));
            return t.id + "/" + t.material.alias + "/" + t.idMaterial + "/" + t.refVal + "/" + t.colorInt + "/" + (int)t.rarity
                + "/" + t.encLV + "/" + (int)t.blessedState + "/" + t.c_charges + "/" + t.c_IDTState + "/" + effects;
        }

        internal static Thing Make(string item, string material, string signature) {
            if (!Parcel.Supported(item) || !EClass.sources.things.map.ContainsKey(item)
                || !EClass.sources.materials.alias.ContainsKey(material)) throw new InvalidDataException();
            var sample = ThingGen.Create(item, material);
            try {
                sample.SetNum(1);
                if (Signature(sample) != signature) throw new InvalidDataException("The game cannot reproduce this item");
                return sample;
            } catch {
                sample.Destroy();
                throw;
            }
        }

        internal static int Count(Parcel parcel) {
            int count = 0;
            EClass.pc.things.Foreach(t => {
                if (t.id == parcel.Item && t.material?.alias == parcel.Material) count += t.Num;
            }, true);
            return count;
        }
    }
}
