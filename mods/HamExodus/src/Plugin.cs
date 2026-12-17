using System;
using System.IO;
using System.Text;
using BepInEx;
using HamShared;
using HarmonyLib;
using Newtonsoft.Json;
using UnityEngine;

namespace HamExodus {
    [BepInPlugin(Id, "Ham Exodus", BuildInfo.ModVersion)]
    public sealed class Plugin : BaseUnityPlugin {
        internal const string Id = "ham.elin.exodus";
        static Game game;
        static string slot, path;
        static bool cloud, unavailable;
        static Evacuation run;
        static int lastDay, lastZone;
        static float nextCheck;

        void Awake() {
            HamHooks.Patch(new Harmony(Id), typeof(UIContextMenuManager), "Create", typeof(Plugin), postfix: nameof(SystemMenu));
            HamMod.Ready();
        }

        void Update() { HamLog.Guard("evacuation", () => Check(false)); }

        static bool InGame => EClass.core && EClass.core.IsGameStarted && EClass.game != null && !EClass.game.isLoading &&
            !EClass.game.isKilling && EClass.player != null && !EClass.player.simulatingZone && EClass.pc != null &&
            EClass._zone != null && EClass.pc.currentZone == EClass._zone && EClass.world != null &&
            EClass.world.date != null && !string.IsNullOrEmpty(Game.id);

        static bool AtBase => EClass._zone.IsPCFaction && EClass._zone.branch != null &&
            !EClass._zone.IsRegion && !EClass._zone.IsInstance && !(EClass._zone is Zone_Tent);

        static int Today {
            get {
                var d = EClass.world.date;
                return Evacuation.Day(d.year, d.month, d.day);
            }
        }

        static Wagon Load() {
            var wagon = new Wagon();
            void Add(Chara rider) {
                wagon.Weight += rider.ChildrenWeight;
                rider.things.Foreach(t => {
                    if (t != null && !t.isDestroyed && t.id == "log") wagon.Logs += t.Num;
                }, true);
            }
            Add(EClass.pc);
            foreach (var c in EClass.pc.party.members) {
                if (c == null || c.IsPC || c.isDead) continue;
                wagon.People++;
                Add(c);
            }
            return wagon;
        }

        static string FileError => HamText.T("도전 기록에 접근할 수 없어 도전을 중단했다. 로그를 확인하자.");

        static void Record(Action action) {
            try { action(); }
            catch (Exception e) {
                unavailable = true;
                HamLog.Warn("Evacuation record: " + e);
                Msg.SayRaw(FileError);
            }
        }

        static void Save() {
            Record(() => {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string temp = path + ".tmp";
                File.WriteAllText(temp, JsonConvert.SerializeObject(run));
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
            });
            if (!unavailable) Msg.SayRaw("Ham Exodus · " + Status());
        }

        static void Check(bool force) {
            if (!InGame) return;
            if (!ReferenceEquals(game, EClass.game) || slot != Game.id || cloud != EClass.game.isCloud) {
                game = EClass.game;
                slot = Game.id;
                cloud = game.isCloud;
                run = null;
                unavailable = false;
                force = true;
                Record(() => {
                    var key = BitConverter.ToString(Encoding.UTF8.GetBytes(slot)).Replace("-", "");
                    path = Path.Combine(CorePath.RootData, "HamExodus", (cloud ? "cloud-" : "local-") + key + ".json");
                    if (!File.Exists(path)) return;
                    run = JsonConvert.DeserializeObject<Evacuation>(File.ReadAllText(path));
                    if (run == null || run.Name == null || run.Closed == null || run.Week < 1 || run.Week > 3 ||
                        !Enum.IsDefined(typeof(Stage), run.State)) throw new InvalidDataException(path);
                });
            }
            if (unavailable || run == null || !run.Active || EClass.ui.IsDragging) return;
            int day = Today, zone = EClass._zone.uid;
            bool newDay = lastDay != day;
            if (!force && !newDay && zone == lastZone && !EClass.pc.isDead &&
                (!run.InTransit || Time.unscaledTime < nextCheck)) return;
            lastDay = day;
            lastZone = zone;
            nextCheck = Time.unscaledTime + 0.25f;
            if (run.Observe(day, zone, EClass._zone.Name, AtBase, EClass.pc.isDead, run.InTransit && !EClass.pc.isDead ? Load() : default)) Save();
            else if (newDay && run.Deadline - day == 1 && run.State != Stage.Settled) Msg.SayRaw(Status());
        }

        static string Status() {
            switch (run.State) {
                case Stage.Won: return HamText.T("세 번째 정착 성공! 도전 완료.");
                case Stage.Late: return HamText.T("기한 내에 정착하지 못했다.");
                case Stage.Returned: return HamText.T("떠난 거점에 돌아와 실패했다.");
                case Stage.LostCargo: return HamText.T("이주 중 마차 조건을 어겨 실패했다.");
                case Stage.Died: return HamText.T("사망으로 도전이 끝났다.");
                case Stage.Abandoned: return HamText.T("도전을 포기했다.");
            }
            string disaster = run.Week == 1 ? HamText.T("산사태") : run.Week == 2 ? HamText.T("홍수") : HamText.T("눈보라");
            string step = run.State == Stage.Packing ? HamText.T("{0}에서 출발을 선택하자.", run.Name)
                : run.State == Stage.Settled ? HamText.T("{0} 정착 완료. 다음 주까지 생존하자.", run.Name)
                : HamText.T("다른 거점으로 이동하자. 돌아가면 실패한다.");
            var w = Load();
            return HamText.T("{0}/3 · {1} · 남은 일수 {2}", run.Week, disaster, run.Deadline - Today)
                + "\n" + step + "\n" + HamText.T("일행 {0}/{1}명 · 짐 {2}/{3}s · 통나무 최소 {4}/{5}개",
                    w.People, run.Seats, (w.Weight / 1000d).ToString("0.###"), run.WeightLimit, w.Logs, run.Fuel)
                + (run.Closed.Count == 0 ? "" : "\n" + HamText.T("출입 금지 · {0}", string.Join(", ", run.Closed.Values)));
        }

        static void SystemMenu(string menuName, UIContextMenu __result) {
            if (menuName != HamMenu.SystemMenu || !__result || !InGame) return;
            HamLog.Guard("system menu", () => {
                Check(true);
                var menu = HamMenu.Child(HamMenu.In(__result), "Ham Exodus");
                var current = run;
                var owner = game;
                var record = path;
                var stage = run?.State;
                void Button(string title, Action action) {
                    menu.AddButton(title, () => {
                        HamMenu.CloseAll(menu);
                        EClass.core.actionsNextFrame.Add(() => HamLog.Guard("evacuation action", () => {
                            Check(true);
                            if (InGame && ReferenceEquals(owner, game) && record == path && current == run && stage == run?.State) {
                                if (unavailable) Dialog.Ok(FileError);
                                else action();
                            }
                        }));
                    });
                }
                void Confirm(string text, Action action) {
                    Dialog.YesNo(text, () => HamLog.Guard("evacuation confirmation", () => {
                        Check(true);
                        if (InGame && ReferenceEquals(owner, game) && record == path && current == run && stage == run?.State && !unavailable) action();
                    }));
                }
                if (unavailable || run != null) Button(HamText.T("도전 현황"), () => Dialog.Ok(Status()));
                if (unavailable) return;
                if (run == null || !run.Active) {
                    Button(HamText.T("도전 시작"), () => {
                        if (!AtBase || EClass.pc.isDead) { Dialog.Ok(HamText.T("내 거점에서 시작하자.")); return; }
                        Confirm(HamText.T("7일마다 다른 거점으로 총 세 번 이주한다. 떠난 거점에 돌아가거나 사망하면 실패한다. 시작할까?"), () => {
                            if (!AtBase || EClass.pc.isDead) return;
                            run = new Evacuation { Home = EClass._zone.uid, Name = EClass._zone.Name, Deadline = Today + 7 };
                            Save();
                        });
                    });
                    return;
                }
                if (run.State == Stage.Packing) Button(HamText.T("출발"), () => {
                    if (!AtBase || EClass._zone.uid != run.Home || !run.Fits(Load())) { Dialog.Ok(Status()); return; }
                    Confirm(Status() + "\n" + HamText.T("도착할 때까지 마차 조건을 지켜야 한다. 출발할까?"), () => {
                        if (AtBase && run.Depart(EClass._zone.uid, Load())) Save();
                    });
                });
                Button(HamText.T("도전 포기"), () => Confirm(HamText.T("도전을 포기할까?"), () => {
                    run.State = Stage.Abandoned;
                    Save();
                }));
            });
        }
    }
}
