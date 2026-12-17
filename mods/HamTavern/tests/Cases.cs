using System;
using System.Linq;
using System.Collections.Generic;

namespace HamTavern {
    // Stand-ins for the game state read by Tavern.cs. Never compiled into the mod.
    static class EClass {
        public static Game core = new Game(), game = core, player = core, world = core, _zone = core, _map = core;
        public static Chara pc = new Chara();
    }
    class Game {
        public bool IsGameStarted = true, IsPCFactionOrTent = true;
        public bool isLoading = false, simulatingZone = false, IsRegion = false;
        public Game date => this;
        public int year = 10, month = 1, day = 4;
        public Dictionary<string, int> dialogFlags = new Dictionary<string, int>();
        public static implicit operator bool(Game game) => game != null;
    }
    class Chara {
        public bool isDead = false;
        public Thing held;
        public List<Thing> things = new List<Thing>();
        public bool CanEat(Thing item, bool auto) => item.Edible;
        public int Money, Limit = int.MaxValue;
        public int GetCurrency() => Money;
        public void ModCurrency(int n) { Money += Math.Min(n, Limit); }
    }
    enum NameStyle { Full }
    enum BlessedState { Normal, Blessed, Cursed, Doomed }
    class Trait {
        public bool CanOnlyCarry = false, CanBeDropped = true;
        public int Decay = 1;
    }
    class TraitFoodPrepared : Trait {}
    class Element {
        public Element source => this;
        public string category = "food", group = "", alias = "";
        public int Value = 1;
        public Dictionary<int, Element> dict = new Dictionary<int, Element>();
    }
    class Thing {
        public int Num = 1, MaxDecay = 100, decay, Price = 100;
        public string Name = "Dinner";
        public bool Edible = true, IsIdentified = true, isDestroyed, c_isImportant, IsHotItem, isEquipped = false, IsInstalled = false,
            isNPCProperty, isLostProperty = false, IsContainer = false, IsRotting = false, IsDecayed, Frozen;
        public List<Thing> things = new List<Thing>();
        public Thing c_idRefCard => this;
        public bool IsEmpty() => true;
        public Trait trait = new TraitFoodPrepared();
        public BlessedState blessedState;
        public Element elements = new Element();
        public string GetName(NameStyle style, int n) => Name;
        public int GetPrice() => Price;
        public bool ThrowBefore, ThrowAfter;
        public void Destroy() { SetNum(0); }
        public void SetNum(int n) {
            if (ThrowBefore) throw new InvalidOperationException();
            if (!Frozen) {
                if (n == 0) isDestroyed = true;
                else Num = n;
            }
            if (ThrowAfter) throw new InvalidOperationException();
        }
    }

    public static class Cases {
        static void Check(bool condition, string what) {
            if (!condition) throw new Exception(what);
        }
        static bool Sell(Tavern day, int id, Thing meal) {
            return day.Serve(id, meal, meal.Name, day.Price(id, meal), day.Fame(id, meal));
        }
        public static void Run() {
            EClass.player.dialogFlags.Clear();
            EClass.world.day = 4;
            var pc = EClass.pc = new Chara();
            var day = new Tavern();
            Check(day.Guests().SequenceEqual(new[] { 0, 1 }) && day.Special == Taste.Luxury, "rotation");
            pc.things.AddRange(new[] {
                new Thing { c_isImportant = true }, new Thing { IsHotItem = true }, new Thing { IsDecayed = true },
                new Thing { IsIdentified = false }, new Thing { Edible = false }, new Thing { trait = new Trait() },
                new Thing { blessedState = BlessedState.Cursed }, new Thing { isNPCProperty = true },
                new Thing { things = { new Thing() } }, pc.held = new Thing()
            });
            Check(!day.Meals().Any(), "protected or unsuitable");
            var meal = new Thing { Num = 3, decay = 25 };
            pc.things.Add(meal);
            Check(!Tavern.Matches(meal, Taste.Fresh), "freshness boundary");
            meal.decay--;
            meal.elements.dict[1] = new Element();
            meal.elements.dict[2] = new Element { Value = -1 };
            meal.elements.dict[3] = new Element { category = "combat" };
            Check(!Tavern.Matches(meal, Taste.Traits), "food traits only");
            meal.elements.dict[2].Value = 1;
            Check(!Sell(day, 4, meal) && !Sell(day, 3, meal) && !Sell(day, 0, new Thing()), "no phantom orders or dishes");
            Check(!day.Serve(0, meal, meal.Name, 169, 2) && !day.Serve(0, meal, "Other", 170, 2), "changed quote");
            EClass._zone.IsPCFactionOrTent = false;
            Check(!Sell(day, 0, meal), "left home");
            EClass._zone.IsPCFactionOrTent = true;
            pc.Limit = 1;
            Check(!Sell(day, 0, meal) && pc.Money == 0 && meal.Num == 3, "partial credit");
            pc.Limit = int.MaxValue;
            meal.Frozen = true;
            Check(!Sell(day, 0, meal) && pc.Money == 0 && day.Reputation == 0, "refused consumption");
            meal.Frozen = false;
            Check(Sell(day, 0, meal) && pc.Money == 170 && meal.Num == 2 && day.Reputation == 2, "first plate");
            Check(!Sell(new Tavern(), 0, meal) && pc.Money == 170 && meal.Num == 2, "reopen");
            Check(Sell(day, 1, meal) && day.Reputation == 4 && day.Guests().Contains(4), "critic unlocked");
            meal.Price = 99;
            Check(!Sell(day, 4, meal) && !meal.isDestroyed, "critic requires the special");
            meal.Price++;
            Check(Sell(day, 4, meal) && meal.isDestroyed && pc.Money == 570, "critic bonus and last plate");
            var other = new Thing { blessedState = BlessedState.Blessed };
            pc.things.Add(other);
            EClass.world.day++;
            var market = new Tavern();
            Check(!day.Current && market.Market && market.Special == Taste.Blessed, "market day");
            Check(!market.Served(1) && market.Visits(1) == 1 && market.Price(1, other) == 190, "repeat diner");
            EClass.world.day++;
            Check(!Sell(market, 1, other) && !other.isDestroyed, "old day");
            var festival = new Tavern();
            Check(festival.Festival && festival.Fame(2, other) == 3, "festival");
            EClass.pc = new Chara();
            Check(!festival.Current, "changed character");
            var oldSave = new Tavern();
            EClass.player = new Game();
            Check(!oldSave.Current, "changed save");
            foreach (int count in new[] { 1, 2 }) {
                foreach (bool after in new[] { false, true }) {
                    EClass.player = new Game();
                    EClass.world.day = 4;
                    EClass.pc = new Chara();
                    var dish = new Thing { Num = count, ThrowBefore = !after, ThrowAfter = after };
                    EClass.pc.things.Add(dish);
                    var retry = new Tavern();
                    try {
                        Sell(retry, 0, dish);
                        throw new Exception("expected a failing inventory hook");
                    } catch (InvalidOperationException) {}
                    Check(retry.Served(0) == after && retry.Visits(0) == (after ? 1 : 0), "hook completion");
                    Check(retry.Reputation == (after ? 2 : 0) && EClass.pc.Money == (after ? 170 : 0), "hook rewards");
                    if (after) {
                        var extra = new Thing();
                        EClass.pc.things.Add(extra);
                        Check(!Sell(new Tavern(), 0, extra), "paid only once after hook failure");
                    }
                }
            }
            Console.WriteLine("PASS Ham Tavern");
        }
    }
}
