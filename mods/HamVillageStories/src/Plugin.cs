using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using HamShared;
using HarmonyLib;
using UnityEngine;

namespace HamVillageStories {
    [BepInPlugin(Id, "Ham Village Stories", BuildInfo.ModVersion)]
    public sealed class Plugin : BaseUnityPlugin {
        internal const string Id = "ham.elin.villagestories";
        const int PageSize = 10;
        static Game game;
        static string saveId, path;
        static Gazette book;
        static int offset;
        static bool failed, cloud;
        float nextCheck;

        void Awake() {
            HamHooks.Patch(new Harmony(Id), typeof(UIContextMenuManager), "Create", typeof(Plugin), postfix: nameof(SystemMenu));
            HamLog.Guard("news page", () => HamOptions.Mod(Id, Title).Page("entries", Title).List(Rows));
            HamMod.Ready();
        }

        static string Title() => HamText.T("마을 소식");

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
            HamLog.Guard("news", Record);
        }

        static bool Ready() {
            return EClass.core && EClass.core.IsGameStarted && EClass.game != null && !EClass.game.isLoading && !EClass.game.isKilling
                && EClass.player != null && !EClass.player.simulatingZone
                && EClass.pc != null && EClass._zone != null && EClass.pc.currentZone == EClass._zone
                && EClass.world != null && EClass.world.date != null && !string.IsNullOrEmpty(Game.id);
        }

        static void Record() {
            if (!Ready()) {
                book?.Leave();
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
                    path = RecordFile.PathFor(Path.Combine(CorePath.RootData, "HamVillageStories"), saveId, cloud);
                    book = RecordFile.Read(path);
                }
                var zone = EClass._zone;
                var branch = zone.IsPCFaction ? zone.branch : null;
                if (branch == null) {
                    book.Leave();
                    return;
                }
                var present = new List<Resident>();
                foreach (var c in branch.members) {
                    if (c == null || c.isDestroyed || c.isDead || c.IsPC || c.memberType == FactionMemberType.Livestock
                        || !c.ExistsOnMap || c.currentZone != zone || c.pos == null) continue;
                    present.Add(new Resident {
                        Id = c.uid, Name = c.Name, Level = c.LV, X = c.pos.x, Z = c.pos.z, Doing = ResidentActivity.Current(c.ai)
                    });
                }
                var date = EClass.world.date;
                if (book.Observe(date.year + "/" + date.month + "/" + date.day, zone.uid, zone.Name, present))
                    RecordFile.Write(path, book);
            } catch (Exception e) {
                failed = true;
                HamLog.Warn("News recording stopped: " + e.Message);
            }
        }

        static List<Dictionary<string, object>> Rows() {
            Record();
            var rows = new List<Dictionary<string, object>>();
            if (!Ready() || failed) {
                rows.Add(HamOptionsPage.Line(failed ? HamText.T("기록 오류. 로그를 확인하세요.") : HamText.T("게임을 불러오세요.")));
                return rows;
            }
            if (book.Stories.Count == 0)
                rows.Add(HamOptionsPage.Line(HamText.T("거점에서 주민을 만나면 소식이 실립니다.")));
            int start = offset;
            int last = book.Stories.Count - 1 - start;
            if (offset > 0) rows.Add(HamOptionsPage.Row("", HamText.T("최신 기록"), () => offset = start - PageSize));
            for (int i = last; i >= 0 && i > last - PageSize; i--) {
                var e = book.Stories[i];
                rows.Add(HamOptionsPage.Line(e.Date + " · " + e.Village + " — " + Describe(e)));
            }
            if (last >= PageSize) rows.Add(HamOptionsPage.Row("", HamText.T("이전 기록"), () => offset = start + PageSize));
            return rows;
        }

        static string Describe(Story e) {
            switch (e.Kind) {
                case Activity.Census: return HamText.T("첫 소식 · 마을에서 주민 {0}명 확인.", e.Number);
                case Activity.Moved: return HamText.T("{0}, 마을에서 이동하는 모습이 보였다.", e.Name);
                case Activity.Level: return HamText.T("{0}, 레벨 {1} 달성!", e.Name, e.Number);
                case Activity.Fishing: return HamText.T("{0}, 낚시에 한창.", e.Name);
                case Activity.Eating: return HamText.T("{0}, 식사 중.", e.Name);
                case Activity.Music: return HamText.T("{0}, 마을에서 연주 중.", e.Name);
                case Activity.Farming: return HamText.T("{0}, 밭일에 한창.", e.Name);
                case Activity.Crafting: return HamText.T("{0}, 제작에 몰두.", e.Name);
                case Activity.Animals: return HamText.T("{0}, 동물을 돌보는 중.", e.Name);
                case Activity.Cleaning: return HamText.T("{0}, 청소에 나섰다.", e.Name);
                case Activity.Meditation: return HamText.T("{0}, 명상 중.", e.Name);
                case Activity.Mining: return HamText.T("{0}, 채굴에 한창.", e.Name);
                case Activity.Gathering: return HamText.T("{0}, 채집 중.", e.Name);
                default: throw new InvalidDataException("Unknown village story.");
            }
        }
    }
}
