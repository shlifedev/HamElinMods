using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using HamShared;
using HarmonyLib;
using UnityEngine;
using static HamShared.HamText;

namespace HamLegacy {
    [BepInPlugin(Id, "Ham Legacy", BuildInfo.ModVersion)]
    public sealed class Plugin : BaseUnityPlugin {
        const string Id = "ham.elin.legacy";
        static string FileName => Path.Combine(CorePath.RootData, "HamLegacy", "archive.json");
        static Game world;
        static Archive archive;
        static Origin origin;
        static bool recorded;
        static string portrait;
        static float retryAt;

        void Awake() {
            var harmony = new Harmony(Id);
            HamHooks.Patch(harmony, typeof(UIContextMenuManager), "Create", typeof(Plugin), postfix: nameof(Menu));
            HamHooks.Patch(harmony, typeof(DramaCustomSequence), "Build", typeof(Plugin), postfix: nameof(Talk));
            HamMod.Ready();
        }

        static bool Ready() => EClass.core && EClass.core.IsGameStarted && EClass.game != null && !EClass.game.isLoading
            && EClass.player != null && EClass.pc != null && EClass._zone != null && !string.IsNullOrEmpty(Game.id);

        static Dictionary<int, int> Skills() {
            var skills = new Dictionary<int, int>();
            foreach (var e in EClass.pc.elements.dict.Values)
                if (e.source.isSkill && !e.source.isAttribute && e.vBase > 0) skills[e.id] = e.vBase;
            return skills;
        }

        void Update() {
            if (!Ready() || Time.unscaledTime < retryAt) return;
            bool dead = EClass.pc.isDead || EClass.player.deathDialog;
            if (ReferenceEquals(world, EClass.game) && (!dead || recorded)) return;
            HamLog.Guard("record life", () => {
                retryAt = Time.unscaledTime + 2;
                if (!ReferenceEquals(world, EClass.game)) {
                    var book = Archive.Read(FileName);
                    var start = book.Observe((EClass.game.isCloud ? "cloud/" : "local/") + Game.id, Skills());
                    book.Write(FileName);
                    archive = book;
                    origin = start;
                    world = EClass.game;
                    recorded = origin.Recorded;
                    portrait = "";
                    if (!recorded) CapturePortrait();
                }
                if (dead && !recorded) {
                    var pc = EClass.pc;
                    var item = (pc.held as Thing) ?? pc.things.FirstOrDefault(t => t.isEquipped);
                    var life = new Life {
                        Name = Life.Label(pc.Name), Race = pc.race.id, Job = pc.job.id,
                        Place = Life.Label(EClass._zone.Name ?? EClass._zone.id),
                        Memento = origin.Memento ?? Life.Label(item?.Name ?? "—"), Picture = portrait
                    };
                    origin.Describe(life, Skills());
                    Remember(life);
                    recorded = true;
                }
                retryAt = 0;
            });
        }

        static void CapturePortrait() {
            HamLog.Guard("portrait", () => portrait = Portrait.Read(EClass.pc.GetSprite()));
        }

        static void Remember(Life life) {
            var book = Archive.Read(FileName);
            if (!book.Remember(life)) throw new InvalidDataException("Duplicate record");
            book.Write(FileName);
            archive = book;
            origin = archive.Origins.First(o => o.Id == origin.Id);
        }

        static void Menu(string menuName, UIContextMenu __result) {
            if (menuName != HamMenu.SystemMenu || !__result || !Ready() || !ReferenceEquals(world, EClass.game)) return;
            HamLog.Guard("legacy menu", () => {
                var menu = HamMenu.Child(HamMenu.In(__result), T("지난 생"));
                Button(menu, T("손에 든 물건을 유품으로 기록"), () => {
                    var item = EClass.pc.held as Thing;
                    if (item == null || item.GetRootCard() != EClass.pc || recorded) {
                        Dialog.Ok(T("첫 사망 전에 가방의 물건을 손에 든다."));
                        return;
                    }
                    var saved = origin.Memento;
                    origin.Memento = Life.Label(item.Name);
                    try { archive.Write(FileName); }
                    catch { origin.Memento = saved; throw; }
                    CapturePortrait();
                    Dialog.Ok(T("유품 · {0}", origin.Memento));
                });
                Button(menu, T("친구의 기록 붙여넣기"), () => {
                    var life = Life.FromCode(GUIUtility.systemCopyBuffer);
                    if (life.Id == origin.Id || archive.Lives.Any(l => l.Id == life.Id)) throw new InvalidDataException("Duplicate record");
                    Remember(life);
                    Dialog.Ok(Story(life));
                });
                int i = 0;
                foreach (var life in archive.Lives) {
                    var entry = HamMenu.Child(menu, (++i) + ". " + life.Name);
                    var story = Button(entry, T("지난 생 이야기") + "      ", () => Dialog.Ok(Story(life)));
                    HamLog.Guard("show portrait", () => Portrait.Show(story, life.Picture));
                    Button(entry, T("기록 복사"), () => {
                        GUIUtility.systemCopyBuffer = life.Code();
                        Dialog.Ok(T("공유 코드를 복사했다."));
                    });
                    if (life.Id != origin.Id && !EClass.player.dialogFlags.ContainsKey(life.Flag))
                        Button(entry, T("거점으로 초대"), () => Invite(life));
                }
            });
        }

        static Transform Button(UIContextMenu menu, string label, Action action) {
            var game = world;
            return menu.AddButton(label, () => {
                HamMenu.CloseAll(menu);
                EClass.core.actionsNextFrame.Add(() => HamLog.Guard("legacy action", () => {
                    if (!Ready() || EClass.pc.isDead || !ReferenceEquals(game, EClass.game) || !ReferenceEquals(world, game)) return;
                    try { action(); }
                    catch (Exception e) {
                        HamLog.Warn("Legacy action failed: " + e.Message);
                        Dialog.Ok(T("기록을 확인할 수 없거나 이미 등록된 기록이다."));
                    }
                }));
            }, false).transform;
        }

        static string Story(Life life) {
            var sources = EClass.sources;
            string job = sources.jobs.map.TryGetValue(life.Job, out var profession) ? profession.GetName() : life.Job;
            string skill = sources.elements.map.TryGetValue(life.Skill, out var row) ? row.GetName() : "—";
            string tale = Life.Role(row?.categorySub) == "merchant_fruit"
                ? T("{0}에서 {1} 기술을 {2}만큼 익혔지. 그때부터 장사를 꿈꿨어.", life.Place, skill, life.Gain)
                : T("{0}에서 {1} 기술을 {2}만큼 익혔지. 이제는 남을 가르치고 싶어.", life.Place, skill, life.Gain);
            return life.Name + " · " + job + "\n" + tale
                + "\n" + T("유품 · {0}", life.Memento);
        }

        static void Invite(Life life) {
            var branch = EClass.Branch;
            var sources = EClass.sources;
            if (life.Id == origin.Id || EClass.player.dialogFlags.ContainsKey(life.Flag)) return;
            if (branch == null || !EClass._zone.IsPCFaction || branch.CountMembers(FactionMemberType.Default) >= branch.MaxPopulation) {
                Dialog.Ok(T("주민 자리가 남은 내 거점에서 초대한다."));
                return;
            }
            var p = EClass.pc.pos.GetNearestPoint(false, false, false);
            if (p == null || !p.IsInBounds || p.IsBlocked || p.HasChara || p.Installed != null) {
                Dialog.Ok(T("주변에 빈 칸이 없다."));
                return;
            }
            bool known = sources.elements.map.TryGetValue(life.Skill, out var skill) && skill.isSkill && !skill.isAttribute;
            string role = Life.Role(known ? skill.categorySub : "");
            if (!sources.charas.map.ContainsKey(role) || !sources.races.map.ContainsKey(life.Race)
                || !sources.jobs.map.ContainsKey(life.Job) || !sources.things.map.ContainsKey("log"))
                throw new InvalidDataException("Missing character data");
            var guest = CharaGen.Create(role);
            if (guest.race.id != life.Race) guest.ChangeRace(life.Race);
            if (guest.job.id != life.Job) guest.ChangeJob(life.Job);
            guest.c_altName = life.Name;
            if (known) {
                int increase = Math.Min(life.Rank, 20) - (guest.elements.GetElement(life.Skill)?.vBase ?? 0);
                if (increase > 0) guest.elements.ModBase(life.Skill, increase);
            }
            guest.Refresh();
            if (life.Memento != "—") {
                var keepsake = ThingGen.Create("log");
                keepsake.c_altName = T("유품 · {0}", life.Memento);
                guest.AddThing(keepsake, false);
            }
            try {
                EClass._zone.AddCard(guest, p);
                branch.AddMemeber(guest);
                if (!branch.members.Contains(guest)) throw new InvalidOperationException("Resident not accepted");
            } finally {
                if (branch.members.Contains(guest)) EClass.player.dialogFlags[life.Flag] = guest.uid;
                else if (!guest.isDestroyed) guest.Destroy();
            }
            Dialog.Ok(Story(life));
        }

        static void Talk(DramaCustomSequence __instance, Chara c) {
            if (!Ready() || !ReferenceEquals(world, EClass.game) || c == null) return;
            HamLog.Guard("legacy story", () => {
                var life = archive.Lives.Find(l => EClass.player.dialogFlags.TryGetValue(l.Flag, out int uid) && c.uid == uid);
                if (life == null || __instance?.events == null || __instance.manager == null) return;
                var talk = __instance.events.OfType<DramaEventTalk>().FirstOrDefault(t => t.choices != null && t.choices.Count > 0);
                if (talk == null) return;
                const string step = "_hamLegacyStory";
                var choice = new DramaChoice(T("지난 생 이야기"), step);
                talk.choices.Insert(0, choice);
                __instance.manager._choices.Add(choice);
                __instance.Step(step);
                __instance.Method(() => HamLog.Guard("tell story", () => __instance._TempTalk("tg", Story(life), __instance.StepDefault)));
                __instance.Goto(__instance.StepDefault);
            });
        }
    }
}
