// Minimal game types for running the real Survey.Scan while away from home.
namespace HamOneChest {
    static class EClass {
        public static readonly Chara pc = new Chara();
        public static readonly Zone _zone = new Zone();
        public static readonly Map _map = new Map();
        public static readonly Game game = new Game();
    }
    public class Game { public Cards cards = new Cards(); }
    public class Cards {
        public Thing container_deposit, container_shipping, container_deliver;
        public List<Thing> listPackage = new List<Thing>();
    }
    public class Map { public Items things = new Items(); }
    public class Zone {
        public int uid = 9;
        public bool IsPCFaction, IsPCFactionOrTent, IsInstance, IsRegion;
        public object branch;
    }
    public class Zone_Tent : Zone { }
    public class Point { public int x, z; public int Distance(Point other) => 0; }
    public class Party { public List<Chara> members = new List<Chara>(); }
    public class Chara {
        public bool IsPC, isDead;
        public Point pos = new Point();
        public Items things = new Items();
        public Party party = new Party();
    }
    public class Items : List<Thing> { public int MaxCapacity; }
    public class Thing {
        public int uid, invY, c_lockLv, Num;
        public bool isDestroyed, isNPCProperty, IsInstalled, isSale, IsSharedContainer, IsContainer, isEquipped;
        public string id, Name;
        public Point pos = new Point();
        public Trait trait = new Trait();
        public Items things = new Items();
    }
    public class Trait { public bool IsContainer, IsFridge; }
    public class TraitAbility : Trait { }
    public class TraitBaseContainer : Trait { public bool HasChara; }
    public class TraitContainer : TraitBaseContainer { }
    public class TraitContainerShared : TraitContainer { }
    public class TraitMagicChest : TraitContainer { }
    public class TraitContainerShop : TraitContainer { }
    public class TraitChestMerchant : TraitContainer { }
    public class TraitChestPractice : TraitContainer { }
    public class TraitCoffin : TraitContainer { }
    public class TraitShippingChest : TraitContainer { }
    public class TraitDeliveryChest : TraitContainer { }
    public class TraitDeposit : TraitContainer { }
    public class TraitSalaryChest : TraitContainer { }
    public class TraitMannequin : TraitContainer { }
    public class TraitBrewery : TraitContainer { }
    public class TraitBeekeep : TraitContainer { }
    public class TraitCoolerBox : TraitContainer { }
    public class TraitToolBelt : TraitContainer { }
    public class TraitMixedFood : TraitContainer { }
}
