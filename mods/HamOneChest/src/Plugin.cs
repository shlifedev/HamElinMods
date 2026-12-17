using System;
using System.IO;
using System.Text;
using BepInEx;
using HamShared;
using HarmonyLib;
using Newtonsoft.Json;
using UnityEngine;

namespace HamOneChest {
    [BepInPlugin(Id, "Ham One Chest", BuildInfo.ModVersion)]
    public sealed class Plugin : BaseUnityPlugin {
        internal const string Id = "ham.elin.onechest";
        static Game game;
        static string slot, path;
        static bool cloud, unavailable;
        static Challenge run;
        static Survey survey;
        static int carried, lastZone, warned;
        static float nextScan;

        void Awake() {
            HamHooks.Patch(new Harmony(Id), typeof(UIContextMenuManager), "Create", typeof(Plugin), postfix: nameof(SystemMenu));
            HamMod.Ready();
        }

        void Update() { HamLog.Guard("chest check", () => Check(false)); }

        static bool InGame => EClass.core && EClass.core.IsGameStarted && EClass.game != null && !EClass.game.isLoading &&
            !EClass.game.isKilling && EClass.player != null && !EClass.player.simulatingZone && EClass.pc != null &&
            EClass._zone != null && EClass.pc.currentZone == EClass._zone && EClass._map != null && EClass.world != null &&
            EClass.world.date != null && !string.IsNullOrEmpty(Game.id);

        static int Today {
            get {
                var date = EClass.world.date;
                return (date.year * 12 + date.month) * 30 + date.day;
            }
        }

        static string FileError => HamText.T("도전 기록에 접근할 수 없어 도전을 중단했다. 로그를 확인하자.");

        static void Record(Action action) {
            try { action(); }
            catch (Exception e) {
                unavailable = true;
                HamLog.Warn("Chest record: " + e);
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
        }

        static void Check(bool force) {
            if (!InGame) return;
            if (!ReferenceEquals(game, EClass.game) || slot != Game.id || cloud != EClass.game.isCloud) {
                game = EClass.game;
                slot = Game.id;
                cloud = game.isCloud;
                run = null;
                survey = new Survey();
                unavailable = false;
                warned = -1;
                force = true;
                Record(() => {
                    var key = BitConverter.ToString(Encoding.UTF8.GetBytes(slot)).Replace("-", "");
                    path = Path.Combine(CorePath.RootData, "HamOneChest", (cloud ? "cloud-" : "local-") + key + ".json");
                    if (!File.Exists(path)) return;
                    run = JsonConvert.DeserializeObject<Challenge>(File.ReadAllText(path));
                    if (run == null || run.Name == null || run.Capacity <= 0 || run.LastDay < run.Started ||
                        !Enum.IsDefined(typeof(Result), run.State)) throw new InvalidDataException(path);
                });
            }
            if (unavailable || run == null || run.State != Result.Active || EClass.ui.IsDragging) return;
            int day = Today;
            bool midnight = day > run.LastDay;
            if (!force && !midnight && lastZone == EClass._zone.uid && !EClass.pc.isDead && Time.unscaledTime < nextScan) return;
            lastZone = EClass._zone.uid;
            nextScan = Time.unscaledTime + 0.25f;
            var items = EClass.pc.isDead ? new Inventory() : survey.Scan(run);
            carried = items.Carried;
            if (run.Check(day, EClass.pc.isDead, items)) Save();
            if (unavailable) return;
            if (run.State != Result.Active || midnight) Msg.SayRaw(Status());
            else if (carried != 0 && EClass.world.date.hour >= 21 && warned != day) {
                warned = day;
                Msg.SayRaw(Status());
            }
        }

        static string Reason(Challenge record) {
            switch (record.State) {
                case Result.ChestLost: return HamText.T("지정한 상자를 사용할 수 없다.");
                case Result.OtherStorage: return HamText.T("다른 보관함에 물건이 있다. {0}", record.Problem);
                case Result.OnFloor: return HamText.T("바닥에 소지품을 내려놓았다. {0}", record.Problem);
                case Result.Full: return HamText.T("소지품과 보관품이 상자의 칸 수를 넘었다.");
                case Result.Midnight: return HamText.T("자정에 일행의 짐이 남았다.");
                case Result.Died: return HamText.T("사망으로 도전이 끝났다.");
                case Result.Abandoned: return HamText.T("도전을 포기했다.");
                default: return HamText.T("착용 장비 외의 짐은 자정 전에 모두 보관하자.");
            }
        }

        static string Slots(Challenge record, int loose) {
            return record.Name + "\n" + HamText.T("보관 {0} + 휴대 {1} / {2}칸", record.Used, loose, record.Capacity);
        }

        static string Status() {
            return "Ham One Chest · " + HamText.T("생존 {0}일", run.Days) + "\n" +
                (run.State == Result.Active ? Slots(run, carried) : HamText.T("도전 종료")) + "\n" + Reason(run);
        }

        static Challenge Candidate(out Survey scan, out int loose) {
            scan = new Survey();
            loose = 0;
            var t = Survey.NearbyChest();
            if (t == null) { Dialog.Ok(HamText.T("내 거점에서 일반 상자 한 개 옆에 서자.")); return null; }
            var candidate = new Challenge {
                Home = EClass._zone.uid, Chest = t.uid, Name = EClass._zone.Name + " · " + t.Name,
                Started = Today, LastDay = Today
            };
            var items = scan.Scan(candidate);
            candidate.Check(Today, false, items);
            loose = items.Carried;
            if (candidate.State == Result.Active) return candidate;
            Dialog.Ok(Slots(candidate, loose) + "\n" + Reason(candidate));
            return null;
        }

        static void SystemMenu(string menuName, UIContextMenu __result) {
            if (menuName != HamMenu.SystemMenu || !__result || !InGame) return;
            HamLog.Guard("system menu", () => {
                Check(true);
                var menu = HamMenu.Child(HamMenu.In(__result), "Ham One Chest");
                var current = run;
                var owner = game;
                var record = path;
                var state = run?.State;
                void Button(string title, Action action) {
                    menu.AddButton(title, () => {
                        HamMenu.CloseAll(menu);
                        EClass.core.actionsNextFrame.Add(() => HamLog.Guard("chest action", () => {
                            Check(true);
                            if (InGame && ReferenceEquals(owner, game) && record == path && current == run && state == run?.State) {
                                if (unavailable) Dialog.Ok(FileError);
                                else action();
                            }
                        }));
                    });
                }
                void Confirm(string text, Action action) {
                    Dialog.YesNo(text, () => HamLog.Guard("chest confirmation", () => {
                        Check(true);
                        if (InGame && ReferenceEquals(owner, game) && record == path && current == run && state == run?.State && !unavailable) action();
                    }));
                }
                if (unavailable || run != null) Button(HamText.T("도전 현황"), () => Dialog.Ok(Status()));
                if (unavailable) return;
                if (run == null || run.State != Result.Active) {
                    Button(HamText.T("도전 시작"), () => {
                        var chosen = Candidate(out _, out int loose);
                        if (chosen == null) return;
                        Confirm(Slots(chosen, loose) + "\n" + HamText.T("거점과 텐트 바닥에 짐을 놓아도 실패한다.") + "\n" + HamText.T("이 상자만 사용한다. 짐도 한 칸씩 차지하며 자정까지 넣어야 한다. 시작할까?"), () => {
                            var next = Candidate(out var scan, out int count);
                            if (next == null || chosen.Chest != next.Chest || chosen.Home != next.Home) return;
                            run = next;
                            survey = scan;
                            carried = count;
                            warned = -1;
                            Save();
                            if (!unavailable) Msg.SayRaw(Status());
                        });
                    });
                } else Button(HamText.T("도전 포기"), () => Confirm(HamText.T("도전을 포기할까?"), () => {
                    run.State = Result.Abandoned;
                    Save();
                    if (!unavailable) Msg.SayRaw(Status());
                }));
            });
        }
    }
}
