using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using HamShared;
using HarmonyLib;

namespace HamAlternateLife {
    [BepInPlugin(Id, "Ham Alternate Life", BuildInfo.ModVersion)]
    public sealed class Plugin : BaseUnityPlugin {
        internal const string Id = "ham.elin.alternatelife";
        static WeakReference game;
        static string saveId, path;
        static bool cloud, failed, confirming;
        static Comparison book;

        void Awake() {
            HamHooks.Patch(new Harmony(Id), typeof(UIContextMenuManager), "Create", typeof(Plugin), postfix: nameof(SystemMenu));
            HamLog.Guard("comparison page", () => HamOptions.Mod(Id, Title).Page("compare", Title).List(Rows));
            HamMod.Ready();
        }

        static string Title() => HamText.T("다른 선택의 결과");

        static void SystemMenu(string menuName, UIContextMenu __result) {
            if (menuName != HamMenu.SystemMenu || !__result) return;
            HamLog.Guard("system menu", () => {
                HamOptions.Door(__result);
                var ham = HamMenu.In(__result);
                ham.AddButton(Title(), () => {
                    HamMenu.CloseAll(ham);
                    confirming = false;
                    EClass.core.actionsNextFrame.Add(() => HamOptions.Open(Id));
                });
            });
        }

        static bool Ready() {
            return EClass.core && EClass.core.IsGameStarted && EClass.game != null && !EClass.game.isLoading && !EClass.game.isKilling
                && EClass.player != null && !EClass.player.simulatingZone && EClass.player.stats != null
                && EClass.pc != null && EClass.pc.pos != null && EClass._zone != null && EClass.pc.currentZone == EClass._zone
                && EClass.world != null && EClass.world.date != null && !string.IsNullOrEmpty(Game.id);
        }

        static bool SameSession() {
            return ReferenceEquals(game?.Target, EClass.game) && saveId == Game.id && cloud == EClass.game.isCloud;
        }

        static Snapshot Observe() {
            var date = EClass.world.date;
            return new Snapshot {
                Date = date.year + "/" + date.month + "/" + date.day + " " + date.hour.ToString("00") + ":" + date.min.ToString("00"),
                Character = EClass.pc.uid, Place = EClass._zone.Name, Zone = EClass._zone.uid, X = EClass.pc.pos.x, Z = EClass.pc.pos.z,
                Turn = EClass.player.stats.turns, Level = EClass.pc.LV, Money = EClass.pc.GetCurrency(), Fame = EClass.player.fame,
                Karma = EClass.player.karma, Quests = new HashSet<string>(EClass.game.quests.completedIDs)
            };
        }

        static void Read() {
            if (SameSession()) return;
            game = new WeakReference(EClass.game);
            saveId = Game.id;
            cloud = EClass.game.isCloud;
            confirming = failed = false;
            book = null;
            try {
                path = RecordFile.PathFor(Path.Combine(CorePath.RootData, "HamAlternateLife"), saveId, cloud);
                book = RecordFile.Read(path);
            } catch (Exception e) {
                failed = true;
                HamLog.Warn("Cannot read comparison: " + e.Message);
            }
        }

        static void Write() {
            try { RecordFile.Write(path, book); }
            catch (Exception e) {
                failed = true;
                HamLog.Warn("Cannot save comparison: " + e.Message);
            }
        }

        static string Location(Snapshot s) => s.Date + " · " + s.Place + " (" + s.X + ", " + s.Z + ") · " + HamText.T("턴") + " " + s.Turn;

        static List<Dictionary<string, object>> Rows() {
            var rows = new List<Dictionary<string, object>>();
            void Note(string text) => rows.Add(HamOptionsPage.Line(text));
            if (!Ready()) {
                Note(HamText.T("게임을 불러오세요."));
                return rows;
            }
            Read();
            if (failed) {
                Note(HamText.T("기록 오류. 로그를 확인하세요."));
                return rows;
            }
            var current = book;
            var now = Observe();
            var stage = current.Status(now);
            string next = current.A == null ? "A" : "B";
            bool Valid() => Ready() && SameSession() && !failed && ReferenceEquals(current, book);
            void Button(string text, Action act, string label = "") {
                rows.Add(HamOptionsPage.Row(label, text, () => HamLog.Guard("comparison", () => {
                    if (Valid() && stage == current.Status(Observe())) act();
                })));
            }
            void Outcome(string name, Snapshot end) {
                Note(name + " · " + Location(end));
                Button(HamText.T("선택 이름"), () => {
                    Dialog.InputName("dialogChangeName", end.Choice ?? "", (cancel, text) => HamLog.Guard("name choice", () => {
                        if (cancel || !Valid()) return;
                        end.Choice = string.IsNullOrWhiteSpace(text) ? null : text.Trim().Replace('<', '＜').Replace('>', '＞');
                        Write();
                        HamOptions.Open(Id);
                    }), Dialog.InputType.Item);
                }, name + " · " + (end.Choice ?? "—"));
            }

            if (confirming) {
                Note(HamText.T("이 슬롯의 비교 기록만 삭제할까요?"));
                Button(HamText.T("취소"), () => confirming = false);
                Button(HamText.T("삭제"), () => {
                    book = new Comparison();
                    confirming = false;
                    Write();
                });
                return rows;
            }

            if (current.Start != null) Note(HamText.T("기준점") + " · " + Location(current.Start));
            if (stage == Stage.Start)
                Note(HamText.T("먼저 복원 가능한 세이브 사본을 준비하세요. 이 모드는 게임을 저장하거나 불러오지 않습니다."));
            if (stage == Stage.Start || stage == Stage.Ready) {
                Button(HamText.T("{0} 시작", next), () => {
                    if (current.Begin(Observe())) Write();
                });
            } else if (stage == Stage.Playing) {
                Note(HamText.T("{0} 진행 중. 선택한 행동을 한 뒤 이 창을 다시 열어 결과를 기록하세요.", next));
                if (current.CanFinish(now))
                    Button(HamText.T("{0} 결과 기록", next), () => {
                        if (current.Finish(Observe())) Write();
                    });
            } else if (stage == Stage.Reload) {
                Note(HamText.T("같은 슬롯에서 기준점의 세이브를 직접 불러온 뒤 행동하기 전에 이 창을 여세요."));
                Note(HamText.T("현재") + " · " + Location(now));
                if (!current.Start.Matches(now)) Note(HamText.T("캐릭터, 위치, 시각 또는 기록한 수치가 기준점과 다릅니다."));
            }

            if (current.A != null) {
                Note(HamText.T("기준값 · 각 선택의 변화량 · 두 결과의 차이"));
                Note(HamText.T("턴") + " · " + current.Changes(s => s.Turn));
                Note(HamText.T("소지금") + " · " + current.Changes(s => s.Money));
                Note(HamText.T("레벨") + " · " + current.Changes(s => s.Level));
                Note(HamText.T("명성") + " · " + current.Changes(s => s.Fame));
                Note(HamText.T("카르마") + " · " + current.Changes(s => s.Karma));
                Note(HamText.T("완료 퀘스트") + " · " + current.Changes(s => s.Quests.Count));
                Outcome("A", current.A);
                if (current.B != null) Outcome("B", current.B);
            }
            if (current.Start != null) Button(HamText.T("비교 초기화"), () => confirming = true);
            return rows;
        }
    }
}
