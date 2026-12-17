# Compile the production selector and grant path with an in-memory game catalog and player.
$ErrorActionPreference = 'Stop'
Add-Type -TypeDefinition ((Get-Content -Raw "$PSScriptRoot/../src/Offer.cs") + @'
namespace HamDraft {
    using System.Collections.Generic;

    class SourceElement {
        internal class Row {
            internal int id;
            internal bool available = true;
            internal string category = "feat", name = "feat";
            internal string GetName() => name;
        }
        internal List<Row> rows = new List<Row>();
        internal Dictionary<int, Row> map = new Dictionary<int, Row>();
    }
    class Sources { internal SourceElement elements = new SourceElement(); }
    class EMod {
        internal bool activated = true, builtin = false;
        internal List<SourceElement.Row> sourceRows = new List<SourceElement.Row>();
    }
    class ModManager {
        internal static ModManager Instance = new ModManager();
        internal List<object> packages = new List<object>();
    }
    class Player { internal Dictionary<string,int> dialogFlags = new Dictionary<string,int>(); }
    class Element { internal int id, ValueWithoutLink; internal SourceElement.Row source; }
    class Elements { internal Dictionary<int, Element> dict = new Dictionary<int,Element>(); }
    class Chara {
        internal Elements elements = new Elements();
        internal Dictionary<int,int> levels = new Dictionary<int,int>();
        internal bool refuse, fail;
        internal List<Element> ListAvailabeFeats() => EClass.sources.elements.rows.Where(r => r.available)
            .Select(r => new Element { id = r.id, source = r }).ToList();
        internal int Evalue(int id) => levels.TryGetValue(id, out int level) ? level : 0;
        internal void SetFeat(int id, int level) {
            if (!refuse) levels[id] = level;
            if (fail) throw new InvalidOperationException();
        }
    }
    static class EClass {
        internal static Player player = new Player();
        internal static Chara pc = new Chara();
        internal static Sources sources = new Sources();
    }

    public static class Check {
        static void Assert(bool pass, string label) {
            if (!pass) throw new Exception(label);
        }
        static int[] Hand() => Enumerable.Range(0, Offer.Size).Select(Offer.Slot).ToArray();
        public static void Run() {
            var table = EClass.sources.elements;
            for (int i = 1; i <= 9; i++) {
                var row = new SourceElement.Row { id = i };
                table.rows.Add(row);
                table.map.Add(i, row);
            }
            table.map[1].category = "skill";
            table.map[2].available = false;
            EClass.pc.levels[3] = 2;
            table.map[4].name = "";
            EClass.pc.elements.dict[5] = new Element { id = 5, ValueWithoutLink = 1 };
            ModManager.Instance.packages.Add(new EMod { sourceRows = { table.map[6] } });
            table.rows.Add(table.map[7]);
            table.map[9].available = false;
            Assert(!Offer.Deal() && EClass.player.dialogFlags.Count == 0, "no partial hand or duplicate");
            table.map[9].available = true;
            Assert(Offer.Deal() && Offer.Pending, "deal");
            var hand = Hand();
            Assert(hand.OrderBy(i=>i).SequenceEqual(new[]{7,8,9}), "eligible rows only");
            var save = EClass.player;
            EClass.player = new Player();
            Assert(!Offer.Pending && !Offer.Claim(0, table.map[hand[0]]), "unrelated save");
            EClass.player = save;
            Assert(!Offer.Deal() && Hand().SequenceEqual(hand), "no reroll");
            Assert(!Offer.Claim(0, table.map[hand[1]]) && !Offer.Claim(3,null), "invalid selection");
            EClass.pc.levels[hand[0]] = 3;
            Assert(!Offer.Claim(0, table.map[hand[0]]) && EClass.pc.Evalue(hand[0]) == 3, "learned meanwhile");
            table.map[hand[1]].available = false;
            Assert(!Offer.Claim(1, table.map[hand[1]]) && Offer.Pending, "no longer eligible");
            table.map[hand[1]].available = true;
            EClass.pc.refuse = true;
            Assert(!Offer.Claim(1, table.map[hand[1]]) && Offer.Pending, "refusal");
            EClass.pc.refuse = false;
            Assert(Offer.Claim(1, table.map[hand[1]]) && EClass.pc.Evalue(hand[1]) == 1, "grant");
            Assert(!Offer.Pending && Offer.Chosen == hand[1] && !Offer.Claim(2, table.map[hand[2]]) && !Offer.Deal(), "one choice");
            EClass.player = new Player();
            EClass.pc = new Chara { fail = true };
            Assert(Offer.Deal(), "new game");
            int id = Offer.Slot(0);
            try { Offer.Claim(0, table.map[id]); }
            catch (InvalidOperationException) { }
            Assert(Offer.Chosen == id && !Offer.Pending, "throw after grant");
        }
    }
}
'@)
[HamDraft.Check]::Run()
'PASS Ham Draft offers'
