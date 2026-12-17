using System;
using System.Linq;
using System.Collections.Generic;

namespace HamWanted {
    // Disposable state for Board.cs, excluded from the game build.
    static class EClass {
        public static Game core = new Game(), game = core, player = core, world = core, _zone = core, _map = core;
        public static Chara pc = new Chara();
    }
    class Game {
        public bool IsGameStarted = true, isLoading = false, simulatingZone = false, IsRegion = false, IsUserZone = false;
        public Game date => this;
        public int year = 10, month = 1, day = 4;
        public Dictionary<string, int> dialogFlags = new Dictionary<string, int>();
        public static implicit operator bool(Game game) => game != null;
    }
    class Chara {
        public bool isDead = false;
        public Thing held;
        public List<Thing> things = new List<Thing>();
        public int Money, Limit = int.MaxValue;
        public int GetCurrency() => Money;
        public void ModCurrency(int n) { Money += Math.Min(n, Limit); }
    }
    enum NameStyle { Full }
    enum BlessedState { Normal, Blessed, Cursed, Doomed }
    enum Rarity { Common, Legendary }
    class Trait {
        public int Decay = 1;
        public bool CanOnlyCarry = false, CanBeDropped = true;
    }
    class TraitSeed : Trait {}
    class Thing {
        public string id = "log", alias = "oak";
        public Thing material => this;
        public int Num = 3, MaxDecay = 100, decay;
        public bool IsIdentified = true, isDestroyed, c_isImportant, IsHotItem, isEquipped, IsInstalled = false,
            isNPCProperty, isLostProperty = false, IsContainer = false, IsRotting = false, IsDecayed, Frozen, Linked;
        public List<Thing> things = new List<Thing>();
        public Thing c_idRefCard => this;
        public bool IsEmpty() => !Linked;
        public Trait trait = new Trait();
        public BlessedState blessedState;
        public Rarity rarity;
        public string GetName(NameStyle style, int n) => id;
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
        static bool Ship(Board board, Bounty order, Thing item) {
            return board.Deliver(order, item, item.id, board.Reward(order));
        }
        public static void Run() {
            EClass.player = new Game();
            EClass.world.day = 4;
            var pc = EClass.pc = new Chara();
            var board = new Board();
            var oak = board.Orders[0];
            var apple = board.Orders[1];
            var potion = board.Orders[2];
            Check(oak.Need == Need.Oak && apple.Need == Need.Apple && potion.Need == Need.Potion, "rotation");
            pc.things.AddRange(new[] {
                new Thing { c_isImportant = true }, new Thing { isEquipped = true }, new Thing { IsHotItem = true },
                new Thing { IsIdentified = false }, new Thing { isNPCProperty = true }, new Thing { Linked = true },
                new Thing { blessedState = BlessedState.Cursed }, new Thing { rarity = Rarity.Legendary },
                new Thing { things = { new Thing() } }, new Thing { alias = "pine" }, pc.held = new Thing()
            });
            Check(!board.Stacks(oak).Any(), "protected items and wrong material");
            var small = new Thing { Num = 2 };
            var log = new Thing { Num = 4, trait = new Trait { Decay = 0 } };
            var fruit = new Thing { id = "apple", Num = 2, decay = 25 };
            var vial = new Thing { id = "potion", Num = 1 };
            pc.things.AddRange(new[] { small, log, fruit, vial });
            Check(!Ship(board, oak, small) && !Ship(board, oak, new Thing()) && !Ship(board, potion, vial), "no substitution");
            Check(!Ship(board, apple, fruit), "freshness boundary");
            fruit.decay--;
            fruit.IsDecayed = true;
            Check(!Ship(board, apple, fruit), "spoiled");
            fruit.IsDecayed = false;
            Check(!board.Deliver(oak, log, "Other", 90) && !board.Deliver(oak, log, log.id, 95), "stale quote");
            log.c_isImportant = true;
            Check(!Ship(board, oak, log) && board.Total == 0 && pc.Money == 0, "protected after selection");
            log.c_isImportant = false;
            log.Frozen = true;
            Check(!Ship(board, oak, log) && pc.Money == 0, "stack refused");
            log.Frozen = false;
            pc.Limit = 10;
            Check(!Ship(board, oak, log) && log.Num == 4 && pc.Money == 0 && board.Total == 0, "partial credit");
            pc.Limit = int.MaxValue;
            Check(Ship(board, oak, log) && log.Num == 1 && small.Num == 2 && pc.Money == 90, "selected stack only");
            var duplicate = new Thing();
            pc.things.Add(duplicate);
            Check(!Ship(new Board(), oak, duplicate) && board.Completed == 1 && !duplicate.isDestroyed, "daily limit");
            vial.blessedState = BlessedState.Blessed;
            int quote = board.Reward(potion);
            Check(Ship(board, apple, fruit) && fruit.isDestroyed, "consume exact stack");
            Check(!board.Deliver(potion, vial, vial.id, quote) && board.Reward(potion) == 300, "bonus requote");
            Check(Ship(board, potion, vial) && pc.Money == 465 && new Board().Total == 3, "full board bonus");
            EClass.world.day++;
            var tomorrow = new Board();
            Check(!board.Current && tomorrow.Completed == 0 && tomorrow.Total == 3, "new date");
            var iron = tomorrow.Orders[1];
            var seed = tomorrow.Orders[2];
            Check(iron.Matches(new Thing { id = "ingot", alias = "iron" }) && !iron.Matches(log), "iron");
            Check(seed.Matches(new Thing { trait = new TraitSeed() }) && !seed.Matches(log), "seed");
            Check(!Ship(tomorrow, oak, duplicate), "off board");
            EClass._zone.IsRegion = true;
            Check(!tomorrow.Current, "world map");
            EClass._zone.IsRegion = false;
            EClass.player = new Game();
            Check(!tomorrow.Current && new Board().Total == 0, "other save");
            foreach (int count in new[] { 3, 4 }) {
                foreach (bool after in new[] { false, true }) {
                    EClass.player = new Game();
                    EClass.world.day = 4;
                    EClass.pc = new Chara();
                    var stack = new Thing { Num = count, ThrowBefore = !after, ThrowAfter = after };
                    EClass.pc.things.Add(stack);
                    var retry = new Board();
                    try {
                        Ship(retry, oak, stack);
                        throw new Exception("expected a failing inventory hook");
                    } catch (InvalidOperationException) {}
                    Check(retry.Done(oak) == after && retry.Total == (after ? 1 : 0), "hook completion");
                    Check(EClass.pc.Money == (after ? 90 : 0), "hook payment");
                    if (after) {
                        var extra = new Thing();
                        EClass.pc.things.Add(extra);
                        Check(!Ship(new Board(), oak, extra), "paid only once after hook failure");
                    }
                }
            }
            Console.WriteLine("PASS Ham Wanted");
        }
    }
}
