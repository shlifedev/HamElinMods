using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using HamShared;
using HarmonyLib;
using UnityEngine;

namespace HamDiary {
    [BepInPlugin(Id, "Ham Diary", BuildInfo.ModVersion)]
    public sealed class Plugin : BaseUnityPlugin {
        internal const string Id = "ham.elin.diary";
        const int PageSize = 10;
        static Game game;
        static string saveId, path;
        static Diary book;
        static int offset;
        static bool failed, cloud;
        float nextCheck;

        void Awake() {
            HamHooks.Patch(new Harmony(Id), typeof(UIContextMenuManager), "Create", typeof(Plugin), postfix: nameof(SystemMenu));
            HamLog.Guard("diary page", () => HamOptions.Mod(Id, Title).Page("entries", Title).List(Rows));
            HamMod.Ready();
        }

        static string Title() => HamText.T("모험 일기");

        static void SystemMenu(string menuName, UIContextMenu __result) {
            if (menuName != HamMenu.SystemMenu || !__result) return;
            HamLog.Guard("system menu", () => {
                HamOptions.Door(__result);
                var ham = HamMenu.In(__result);
                ham.AddButton(Title(), () => {
                    HamMenu.CloseAll(ham);
                    offset = 0;
                    EClass.core.actionsNextFrame.Add(() => HamOptions.Open(Id));
                });
            });
        }

        void Update() {
            if (Time.realtimeSinceStartup < nextCheck) return;
            nextCheck = Time.realtimeSinceStartup + .5f;
            HamLog.Guard("diary", Record);
        }

        static bool Ready() {
            return EClass.core && EClass.core.IsGameStarted && EClass.game != null && !EClass.game.isLoading && !EClass.game.isKilling
                && EClass.player != null && !EClass.player.simulatingZone && EClass.player.stats != null
                && EClass.pc != null && EClass._zone != null && EClass.pc.currentZone == EClass._zone
                && EClass.world != null && EClass.world.date != null && !string.IsNullOrEmpty(Game.id);
        }

        static void Record() {
            if (!Ready()) {
                if (EClass.game == null || EClass.game.isLoading) game = null;
                return;
            }
            if (!ReferenceEquals(game, EClass.game) || saveId != Game.id || cloud != EClass.game.isCloud) {
                game = EClass.game;
                saveId = Game.id;
                cloud = EClass.game.isCloud;
                offset = 0;
                failed = false;
                book = null;
            }
            if (failed) return;
            try {
                if (book == null) {
                    path = RecordFile.PathFor(Path.Combine(CorePath.RootData, "HamDiary"), saveId, cloud);
                    book = RecordFile.Read(path);
                }
                var date = EClass.world.date;
                var now = new Reading {
                    Turn = EClass.player.stats.turns, Date = date.year + "/" + date.month + "/" + date.day,
                    Place = EClass._zone.Name, Zone = EClass._zone.uid,
                    Level = EClass.pc.LV, Fame = EClass.player.fame, Karma = EClass.player.karma
                };
                foreach (var e in EClass.pc.elements.dict.Values)
                    if (e.source != null && (e.source.isSkill || e.source.isAttribute)) now.Skills[e.id] = e.vBase;
                foreach (string id in EClass.game.quests.completedIDs) now.Completed.Add(id);
                if (book.Observe(now,
                        id => EClass.pc.elements.GetElement(id).Name,
                        id => EClass.sources.quests.map.TryGetValue(id, out var row) ? row.GetName() : id))
                    RecordFile.Write(path, book);
            } catch (Exception e) {
                failed = true;
                HamLog.Warn("Diary recording stopped: " + e.Message);
            }
        }

        static List<Dictionary<string, object>> Rows() {
            Record();
            var rows = new List<Dictionary<string, object>>();
            if (!Ready() || failed) {
                rows.Add(HamOptionsPage.Line(failed ? HamText.T("기록 오류. 로그를 확인하세요.") : HamText.T("게임을 불러오세요.")));
                return rows;
            }
            int start = offset;
            int last = book.Entries.Count - 1 - start;
            if (offset > 0) rows.Add(HamOptionsPage.Row("", HamText.T("최신 기록"), () => offset = start - PageSize));
            for (int i = last; i >= 0 && i > last - PageSize; i--) {
                var e = book.Entries[i];
                rows.Add(HamOptionsPage.Line(e.Date + " · " + e.Turn + " · " + e.Place + " — " + Describe(e)));
            }
            if (last >= PageSize) rows.Add(HamOptionsPage.Row("", HamText.T("이전 기록"), () => offset = start + PageSize));
            return rows;
        }

        static string Describe(Entry e) {
            string delta = " " + e.Before + " → " + e.After;
            switch (e.Kind) {
                case EventKind.Start: return HamText.T("기록 시작 · 레벨 {0}", e.After);
                case EventKind.Arrival: return HamText.T("도착");
                case EventKind.Level: return HamText.T("레벨") + delta;
                case EventKind.Skill: return e.Subject + delta;
                case EventKind.Fame: return HamText.T("명성") + delta;
                case EventKind.Karma: return HamText.T("카르마") + delta;
                case EventKind.Quest: return HamText.T("퀘스트 완료 · {0}", e.Subject);
                default: throw new InvalidDataException("Unknown diary event.");
            }
        }
    }
}
