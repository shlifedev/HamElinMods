using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HamMerchant;

// The inventory and pricing surfaces read by Trade, without game assemblies.
namespace HamShared {
    static class HamLog { internal static void Warn(string message) { } }
}
enum CurrencyType { Money, Influence }
enum ShopType { None, Grocer }
enum NameStyle { FullNoArticle }
static class Currency {
    internal static string ToID(CurrencyType type) => type.ToString();
    internal static string lang(this string text) => text;
}
class Goods : List<Thing> {
    internal Thing Find(string id) => this.FirstOrDefault(t => t.id == id);
}
class Trait {
    internal CurrencyType CurrencyType = CurrencyType.Money;
    internal ShopType ShopType = ShopType.Grocer;
    internal int PriceType = 5;
}
class Chara {
    internal bool IsAliveInCurrentZone = true;
    internal int uid = 42;
    internal string Name = "Remi", Aka = "Grocer";
    internal Trait trait = new Trait();
    internal Goods things = new Goods();
}
class Thing {
    internal int uid, Num = 1;
    internal bool isDestroyed;
    internal string id;
    internal Chara parent;
    internal Goods things = new Goods();
    internal Chara GetRootCard() => parent;
    internal string GetName(NameStyle style, int n) => id;
    internal int GetPrice(CurrencyType money, bool sell, int pricing) {
        if (id == "unknown") throw new InvalidOperationException();
        return sell ? -1 : pricing * 10 + (int)money;
    }
}
class InvOwner {
    internal static bool HasTrader;
    internal object Container;
}
class Inventory {
    public static implicit operator bool(Inventory inv) => inv != null;
    internal Inventory gameObject => this;
    internal bool activeInHierarchy = true;
    internal InvOwner owner = new InvOwner();
}
class LayerInventory : Inventory {
    internal static List<LayerInventory> listInv = new List<LayerInventory>();
    internal List<Inventory> invs = new List<Inventory>();
}
class EClass {
    internal static Chara _zone = new Chara { uid = 7, Name = "Harbor" }, pc = new Chara();
    internal static EClass world = new EClass(), sources = new EClass();
    internal EClass date => this;
    internal EClass things => this;
    internal int year = 501, month = 2, day = 3, hour = 4, min = 5;
    internal Dictionary<string, EClass> map = new Dictionary<string, EClass>();
    internal string GetName() => "Orens";
}

public static class NotebookChecks {
    static int count;
    static void Check(bool ok, string name) {
        count++;
        if (!ok) throw new Exception(name);
    }

    public static int Run(string dir) {
        const string Slot = "A:/한글";
        var book = new Notebook(dir, Slot, false);
        var merchant = new Chara();
        var stock = new Thing { id = "chest_merchant", parent = merchant };
        var goods = new Thing { id = "Apple", uid = 14, Num = 3 };
        stock.things.Add(goods);
        merchant.things.Add(stock);
        var layer = new LayerInventory();
        var inv = new Inventory();
        layer.invs.Add(inv);
        LayerInventory.listInv.Add(layer);
        inv.owner.Container = stock;
        Check(Trade.OpenStock(out _) == null && !book.Visits.Any(), "no trade");
        InvOwner.HasTrader = true;
        inv.owner.Container = EClass.pc;
        Check(Trade.OpenStock(out _) == null, "bag during trade");
        inv.owner.Container = stock;
        inv.activeInHierarchy = false;
        Check(Trade.OpenStock(out _) == null, "inactive shop");
        inv.activeInHierarchy = true;
        merchant.IsAliveInCurrentZone = false;
        Check(Trade.OpenStock(out _) == null, "old zone");
        merchant.IsAliveInCurrentZone = true;
        Check(Trade.OpenStock(out var seller) == stock && seller == merchant, "active merchant chest");
        Check(Trade.Changed(stock), "first visit");
        EClass.sources.map["Money"] = new EClass();
        book.Record(Trade.Capture(stock, seller));
        Check(!Trade.Changed(stock), "unchanged window");
        goods.Num = 1;
        Check(Trade.Changed(stock) && book.Visits.Single().Offers.Single().Count == 3, "detached snapshot");
        var loaded = new Notebook(dir, Slot, false);
        var offer = loaded.Search("aPP").Single().Find("app").Single();
        Check(offer.Price == 50 && offer.Name == "Apple" && loaded.Visits.Single().Currency == "Orens", "merchant price, currency and item search");
        Check(loaded.Search("harBor").Any() && loaded.Search("Remi").Any() && loaded.Search("grocer").Any(), "zone, name and role search");
        Check(!loaded.Search("missing").Any() && loaded.Visits.Single().Date == "501/2/3 04:05", "no match and visit time");
        Check(!new Notebook(dir, Slot, true).Visits.Any(), "cloud scope");
        Check(!new Notebook(dir, "A?_한글", false).Visits.Any(), "punctuation in slot");
        Check(!new Notebook(dir, "a:/한글", false).Visits.Any(), "case-sensitive slot");
        Trade.End();
        Check(Trade.Changed(stock), "return visit");
        stock.things.Add(new Thing { id = "unknown", uid = 15 });
        stock.things.Add(new Thing { id = "gone", uid = 16, isDestroyed = true });
        merchant.trait.CurrencyType = CurrencyType.Influence;
        book.Record(Trade.Capture(stock, seller));
        var again = book.Visits.Single();
        Check(again.Offers.Count == 2 && again.Currency == "influence" && again.Offers[0].Price == 51 && again.Offers[1].Price < 0, "one broken price and one destroyed item");
        stock.things.Clear();
        Check(Trade.Changed(stock), "last item sold");
        book.Record(Trade.Capture(stock, seller));
        Check(book.Search("").Single().Offers.Count == 0 && !book.Search("apple").Any(), "empty shop replaces old stock");
        EClass._zone.uid++;
        book.Record(Trade.Capture(stock, seller));
        merchant.uid++;
        book.Record(Trade.Capture(stock, seller));
        Check(new Notebook(dir, Slot, false).Visits.Count == 3, "same names, separate merchants and zones");
        string file = Directory.GetFiles(dir).Single();
        File.WriteAllText(file, "broken");
        bool rejected = false;
        try { new Notebook(dir, Slot, false); }
        catch (Newtonsoft.Json.JsonException) { rejected = true; }
        Check(rejected && File.ReadAllText(file) == "broken", "corrupt file preserved");
        return count;
    }
}
