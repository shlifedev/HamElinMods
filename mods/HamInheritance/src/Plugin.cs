using System;
using System.IO;
using BepInEx;
using HamShared;
using HarmonyLib;
using static HamShared.HamText;

namespace HamInheritance {
    [BepInPlugin(Id, "Ham Inheritance", BuildInfo.ModVersion)]
    public sealed class Plugin : BaseUnityPlugin {
        const string Id = "ham.elin.inheritance";
        const string Sent = "ham_inheritance_sent", Received = "ham_inheritance_received", Invitation = "ham_inheritance_invitation";
        static string Folder => Path.Combine(CorePath.RootData, "HamInheritance");
        static bool enabledEvents;
        static Game world, starting;

        void Awake() {
            HamHooks.Patch(new Harmony(Id), typeof(UIContextMenuManager), "Create", typeof(Plugin), postfix: nameof(Menu));
            HamLog.Guard("inheritance events", () => {
                Action start = () => starting = EClass.game;
                Action save = () => HamLog.Guard("inheritance saved", () => {
                    if (Active()) Journal.Edit(Folder, book => Confirm(book, false));
                });
                BaseModManager.SubscribeEvent("elin.game.start_new", start);
                BaseModManager.SubscribeEvent("elin.game.post_save", save);
                enabledEvents = true;
            });
            HamMod.Ready();
        }

        static int Flag(string key) => EClass.player.dialogFlags.TryGetValue(key, out int n) ? n : 0;

        static bool Confirm(Journal book, bool loaded) => book.Confirm(Game.id, Flag(Sent), Flag(Invitation), Flag(Received), loaded);

        static bool Loaded() => enabledEvents && EClass.core && EClass.core.IsGameStarted && EClass.game != null
            && !EClass.game.isLoading && EClass.pc != null && EClass.player?.dialogFlags != null && !string.IsNullOrEmpty(Game.id);

        static bool Active() => Loaded() && !EClass.game.isCloud && !Game.id.StartsWith("elinlab_", StringComparison.OrdinalIgnoreCase);

        // Only the world that raised start_new can receive an invitation on its first playable frame.
        void Update() {
            if (!Loaded() || (ReferenceEquals(world, EClass.game) && starting == null)) return;
            bool newGame = ReferenceEquals(starting, EClass.game);
            starting = null;
            world = EClass.game;
            if (!Active()) return;
            HamLog.Guard("inheritance loaded", () => Journal.Edit(Folder, book => {
                bool changed = Confirm(book, true);
                if (newGame && book.CanInvite(Game.id, Flag(Received)))
                    EClass.player.dialogFlags[Invitation] = book.Pending.Seal;
                return changed;
            }));
        }

        static bool Ready(Game game) => Active() && ReferenceEquals(game, EClass.game)
            && ReferenceEquals(game, world) && !EClass.pc.isDead;

        static void Menu(string menuName, UIContextMenu __result) {
            if (menuName != HamMenu.SystemMenu || !__result || !Ready(world)) return;
            HamLog.Guard("inheritance menu", () => {
                var menu = HamMenu.Child(HamMenu.In(__result), T("유산"));
                var game = world;
                Journal book = null;
                try {
                    Journal.Edit(Folder, current => {
                        book = current;
                        return false;
                    });
                } catch (Exception e) {
                    HamLog.Warn("Inheritance unavailable: " + e.Message);
                    Info(menu, game, T("물건이나 유산 기록을 확인할 수 없다."));
                    return;
                }
                if (book.CanSend(Game.id, Flag(Sent))) {
                    bool any = false;
                    foreach (Thing item in EClass.pc.things) {
                        if (!Cargo.Eligible(item)) continue;
                        string label = item.GetName(NameStyle.Full, 1), signature = Cargo.Signature(item);
                        Button(menu, game, T("물려주기 · {0}", label), () =>
                            Dialog.YesNo(T("{0} 한 개를 꺼내 다음 캐릭터에게 남길까? 저장하면 확정되며 한 번만 가능하다.", label),
                                () => Run(game, () => Send(item, signature))));
                        any = true;
                    }
                    if (!any) Info(menu, game, T("가방에 일반 원목이나 주괴를 넣고 손과 단축바에서 뺀다."));
                } else if (book.CanReceive(Game.id, Flag(Invitation), Flag(Received))) {
                    var parcel = book.Pending;
                    if (!EClass.sources.things.map.TryGetValue(parcel.Item, out var row)
                        || !EClass.sources.materials.alias.TryGetValue(parcel.Material, out var material)) {
                        Info(menu, game, T("물건이나 유산 기록을 확인할 수 없다."));
                        return;
                    }
                    string label = row.GetName() + " · " + material.GetName();
                    Button(menu, game, T("상속받기 · {0}", label), () =>
                        Dialog.YesNo(T("{0} 한 개를 이 캐릭터로 받을까?", label), () => Run(game, () => Receive(parcel))));
                } else if (book.CanInvite(Game.id, Flag(Received)) && Flag(Invitation) == book.Pending.Seal) {
                    Info(menu, game, T("이 캐릭터를 먼저 저장한 뒤 유산을 받는다."));
                } else {
                    var p = book.Pending;
                    Info(menu, game, p == null ? T("이미 유산을 남겼다.") : !p.Saved || p.Delivering
                        ? T("물건을 옮긴 캐릭터의 저장을 기다린다.") : p.Recipient != null ? T("이미 다른 캐릭터에게 배정된 유산이다.")
                        : T("이후 새로 만든 캐릭터로 유산을 받을 수 있다."));
                }
            });
        }

        static void Info(UIContextMenu menu, Game game, string message) {
            Button(menu, game, T("유산 안내"), () => Dialog.Ok(message));
        }

        static void Button(UIContextMenu menu, Game game, string label, Action action) {
            menu.AddButton(label, () => {
                HamMenu.CloseAll(menu);
                EClass.core.actionsNextFrame.Add(() => Run(game, action));
            }, false);
        }

        static void Run(Game game, Action action) {
            if (!Ready(game)) return;
            try { action(); }
            catch (Exception e) {
                HamLog.Warn("Inheritance failed: " + e.Message);
                Dialog.Ok(T("물건이나 유산 기록을 확인할 수 없다."));
            }
        }

        static void Send(Thing item, string signature) {
            if (!Cargo.Eligible(item) || Cargo.Signature(item) != signature) throw new InvalidOperationException("Item changed");
            var sample = Cargo.Make(item.id, item.material.alias, signature);
            try {
                if (!item.CanStackTo(sample)) throw new InvalidOperationException("Custom stack");
            } finally { sample.Destroy(); }
            int seal = 0;
            Journal.Edit(Folder, book => {
                book.Reserve(Game.id, Flag(Sent), item.id, item.material.alias, signature);
                seal = book.Pending.Seal;
                return true;
            });
            // Another mod can throw either before or after changing the stack.
            // Use the observed change to decide which side of the transfer to keep.
            int count = item.Num;
            Exception failure = null;
            try {
                if (count == 1) item.Destroy();
                else item.SetNum(count - 1);
            } catch (Exception e) { failure = e; }
            bool removed = count == 1 ? item.isDestroyed : !item.isDestroyed && item.Num == count - 1;
            if (!removed) {
                if (!item.isDestroyed && item.Num == count)
                    Journal.Edit(Folder, book => book.Cancel(Game.id, seal));
                throw new InvalidOperationException("Withdrawal failed", failure);
            }
            EClass.player.dialogFlags[Sent] = seal;
            if (failure != null) HamLog.Warn("Item removed before withdrawal hook failed: " + failure);
            Complete();
        }

        static void Receive(Parcel parcel) {
            var item = Cargo.Make(parcel.Item, parcel.Material, parcel.Signature);
            try {
                if (!EClass.pc.things.GetDest(item, true).IsValid) {
                    Dialog.Ok(T("가방에 빈 칸이 없다."));
                    return;
                }
                int before = Cargo.Count(parcel);
                Journal.Edit(Folder, book => {
                    book.Claim(Game.id, Flag(Invitation), Flag(Received), parcel.Seal);
                    return true;
                });
                // Pick can merge the new item and destroy its card. Mark the receipt first
                // so an exception after that merge can never lead to a second grant.
                EClass.player.dialogFlags[Received] = parcel.Seal;
                try {
                    EClass.pc.Pick(item, false);
                    if (Cargo.Count(parcel) != before + 1) throw new InvalidOperationException("Delivery failed");
                } catch {
                    if (!item.isDestroyed && item.parent == null && Cargo.Count(parcel) == before) {
                        EClass.player.dialogFlags.Remove(Received);
                        Journal.Edit(Folder, book => Confirm(book, true));
                    }
                    throw;
                }
                Complete();
            } finally {
                if (!item.isDestroyed && item.parent == null) item.Destroy();
            }
        }

        static void Complete() {
            EClass.pc.SetDirtyWeight();
            EClass.pc.CalcBurden();
            LayerInventory.SetDirtyAll();
            Dialog.Ok(T("물건 한 개를 옮겼다. 게임을 저장하면 확정된다."));
        }
    }
}
