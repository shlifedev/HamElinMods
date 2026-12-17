using System;
using System.IO;
using BepInEx;
using HamShared;
using HarmonyLib;

namespace HamMuseum {
    [BepInPlugin(Id, "Ham Museum", BuildInfo.ModVersion)]
    public sealed class Plugin : BaseUnityPlugin {
        const string Id = "ham.elin.museum";

        void Awake() {
            HamHooks.Patch(new Harmony(Id), typeof(UIContextMenuManager), "Create", typeof(Plugin), postfix: nameof(SystemMenu));
            HamMod.Ready();
        }

        static void SystemMenu(string menuName, UIContextMenu __result) {
            if (menuName != HamMenu.SystemMenu || !__result) return;
            HamLog.Guard("museum menu", () => {
                var ham = HamMenu.In(__result);
                ham.AddButton(HamText.T("수집 박물관"), () => HamLog.Guard("museum", () => {
                    HamMenu.CloseAll(ham);
                    if (Ready()) new Visit().NextOpen();
                }));
            });
        }

        static bool Ready() => EClass.core && EClass.core.IsGameStarted && EClass.game != null && !EClass.game.isLoading
            && EClass.pc != null && EClass._zone != null && EClass._map != null && !string.IsNullOrEmpty(Game.id);

        sealed class Visit {
            readonly Game world = EClass.game;
            readonly string slot = Game.id;
            Collection book;
            Dialog current;

            // Open the next dialog after the game has removed the preceding one.
            void Next(Action action) {
                var previous = current;
                EClass.core.actionsNextFrame.Add(() => HamLog.Guard("museum page", () => {
                    if (!Ready() || !ReferenceEquals(world, EClass.game) || Game.id != slot) return;
                    if (!ReferenceEquals(current, previous)) return;
                    if (previous) previous.Close();
                    current = null;
                    try { action(); }
                    catch (Exception e) {
                        HamLog.Warn("Museum visit failed: " + e);
                        Dialog.Ok(HamText.T("박물관 기록을 읽거나 저장하지 못했다."));
                    }
                }));
            }

            internal void NextOpen() {
                Next(() => {
                    book = new Collection(Path.Combine(CorePath.RootData, "HamMuseum"), slot, world.isCloud);
                    Home();
                });
            }

            void Home() {
                current = Dialog.Choice(HamText.T("수집 박물관") + "  " + book.Count, d => {
                    d.AddButton(HamText.T("가방과 주변 5칸 조사"), () => Next(Observe), false);
                    d.AddButton(HamText.T("전시실") + "  " + book.Displayed + "/" + Collection.Capacity, () => Next(() => Browse(null, 0)), false);
                    d.AddButton(HamText.T("물건"), () => Next(() => Browse(false, 0)), false);
                    d.AddButton(HamText.T("생물"), () => Next(() => Browse(true, 0)), false);
                    d.AddButton(Lang.Get("cancel"));
                });
            }

            void Observe() {
                int count = book.Count;
                var pc = EClass.pc;
                string zone = EClass._zone.Name;
                int turn = EClass.player.stats.turns;
                pc.things.Foreach(t => {
                    if (t != null && !t.isDestroyed && !t.isHidden && !t.isMasked)
                        book.Record(false, t.id, t.Name, zone, turn);
                }, true);
                if (!EClass._zone.IsRegion) foreach (var c in EClass._map.charas) {
                    if (c == null || c.IsPC || c.IsPCParty || c.isSummon || c.isDead || c.isDestroyed || !c.ExistsOnMap || c.isHidden) continue;
                    if (pc.pos.Distance(c.pos) <= 5 && pc.CanSeeLos(c)) book.Record(true, c.id, c.Name, zone, turn);
                }
                if (book.Count != count) book.Save();
                Msg.SayRaw(HamText.T("새 기록 {0}개", book.Count - count));
                Home();
            }

            void Browse(bool? creatures, int page) {
                var rows = book.Browse(creatures);
                int last = Math.Max(0, (rows.Length - 1) / Collection.Capacity);
                page = Math.Min(page, last);
                string title = !creatures.HasValue ? HamText.T("전시실") : creatures.Value ? HamText.T("생물") : HamText.T("물건");
                current = Dialog.Choice(title + "  " + (page + 1) + "/" + (last + 1) + (rows.Length == 0 ? "\n" + HamText.T("기록이 없다.") : ""), d => {
                    for (int i = page * Collection.Capacity; i < Math.Min(rows.Length, (page + 1) * Collection.Capacity); i++) {
                        var entry = rows[i];
                        d.AddButton((entry.Shown ? "* " : "") + entry.Name, () => Next(() => Details(entry, creatures, page)), false);
                    }
                    if (page > 0) d.AddButton("<", () => Next(() => Browse(creatures, page - 1)), false);
                    if (page < last) d.AddButton(">", () => Next(() => Browse(creatures, page + 1)), false);
                    d.AddButton(HamText.T("수집 박물관"), () => Next(Home), false);
                    d.AddButton(Lang.Get("cancel"));
                });
            }

            void Details(Exhibit entry, bool? creatures, int page) {
                string label = entry.Creature ? HamText.T("생물") : HamText.T("물건");
                current = Dialog.Choice(label + " / " + entry.Name + "\n" + HamText.T("첫 기록 {0} / {1}턴", entry.Zone, entry.Turn), d => {
                    d.AddButton(entry.Shown ? HamText.T("전시 해제") : HamText.T("전시하기"), () => Next(() => {
                        if (book.Toggle(entry)) book.Save();
                        else Msg.SayRaw(HamText.T("전시실이 가득 찼다."));
                        Browse(creatures, page);
                    }), false);
                    d.AddButton("<", () => Next(() => Browse(creatures, page)), false);
                    d.AddButton(Lang.Get("cancel"));
                });
            }
        }
    }
}
