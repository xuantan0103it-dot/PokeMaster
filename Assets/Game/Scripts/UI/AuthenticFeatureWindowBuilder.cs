using System;
using System.Collections.Generic;
using PokeMaster.CameraSystem;
using PokeMaster.Battle;
using PokeMaster.Data;
using PokeMaster.Map;
using PokeMaster.Network;
using PokeMaster.Player;
using UnityEngine;
using UnityEngine.UI;

namespace PokeMaster.UI
{
    /// <summary>
    /// Builds the feature windows of the main HUD. Every feature draws its own frame, modelled on the original game:
    /// there is no shared window, header or tab bar.
    /// This file: which feature opens which window, and the Pokémon, backpack, quest and adventure windows.
    /// </summary>
    public partial class AuthenticFeatureWindowBuilder
    {
        // Places listed under Adventure > City Map
        private static readonly (string name, string note, string scene)[] CityMaps =
        {
            ("Neo Town", "Research Lab", "ResearchLab"),
            ("Hector City", "Main City", "CenterCity"),
            ("Hội Xuân 2027", "Tết Event Map", "TetFestival")
        };

        private readonly MainGameHUDController _hud;
        private readonly Font _font;
        private OriginalGameCamera _camera;
        private PlayerMapController _player;
        private string _mapName = "";

        public AuthenticFeatureWindowBuilder(MainGameHUDController hud, Font font)
        {
            _hud = hud;
            _font = font;
        }

        /// <summary>Pages inside a feature. Each window shows them its own way (side tabs, ribbons, round icons…).</summary>
        public string[] GetTabsForFeature(string featureId)
        {
            switch (featureId)
            {
                case "Backpack":
                case "Berry":
                    return new[] { "All", "Items", "Gifts", "Skills", "Other" };
                case "Monster":
                    return new[] { "Attr", "Skill", "PRO", "Train", "Bond" };
                case "Talent":
                    return new[] { "Basic", "Intermediate", "Advanced" };
                case "Medal":
                    return new[] { "Medals", "Gym Skills" };
                case "Adventure":
                case "Base":
                    return new[] { "Hytac", "Hoenn", "Legend Trip", "City Map" };
                case "ActiveQuest":
                    return new[] { "Daily", "Achievements" };
                case "QuestMain":
                case "QuestSub1":
                case "QuestSub2":
                    return new[] { "Main Story", "Branch & Elite" };
                case "CheckIn":
                    return new[] { "31-Day Check-In", "7-Day Newcomer" };
                case "Auction":
                    return new[] { "World Auction", "High-Tier Lots" };
                case "Store":
                    return new[] { "General", "Arena", "Guild", "All Shops" };
                case "Mailbox":
                    return new[] { "All", "New", "Read", "Story" };
                case "Friends":
                    return new[] { "Trainers", "My Guild", "Search" };
                case "Chat":
                    return new[] { "World", "Guild", "System" };
                case "ChampionsLeague":
                    return new[] { "Challenge", "Rewards" };
                case "Trial":
                    return new[] { "Against", "Explore", "Boss", "Play" };
                default:
                    return new[] { "" };
            }
        }

        public void Build(string featureId, int tab, RectTransform root, OriginalGameCamera cam, PlayerMapController player, string mapName)
        {
            AuthenticGameDataManager.EnsureInitialized();
            if (featureId == "Stamina" && _feature != "Stamina" && !string.IsNullOrEmpty(_feature)) _back = (_feature, _tab);
            if (!featureId.StartsWith("Mode:")) DropLineUp();
            if (_feature != featureId)
            {
                // The Pokémon screen spans several features; the chosen Pokémon stays chosen
                int mon = _picked.TryGetValue("mon", out int m) ? m : 0;
                _scrollPos.Clear();
                _picked.Clear();
                _picked["mon"] = mon;
            }
            _root = root;
            W = root.rect.width;
            H = root.rect.height;
            _feature = featureId;
            _tab = Mathf.Clamp(tab, 0, GetTabsForFeature(featureId).Length - 1);
            _page = featureId + "#" + _tab;
            _scrollCount = 0;
            _camera = cam;
            _player = player;
            _mapName = mapName;
            _stageView = null;

            switch (featureId)
            {
                case "Backpack": case "Berry": Backpack(); break;
                case "Monster": Monster(); break;
                case "Computer": Warehouse(); break;
                case "Shard": ShardWindow(); break;
                case "Stamina": StaminaShop(); break;
                case "Fishing": Fishing(); break;
                case "TetFestival": TetInvitation(); break;
                case "LuckyCat": LuckyCat(); break;
                case "Bingo": Bingo(); break;
                case "GuildHall": GuildHall(); break;
                case "Evolution": Evolution(); break;
                case "Enhance": Enhance(); break;
                case "Accessory": Accessory(); break;
                case "Cultivation": Cultivation(); break;
                case "Talent": Talent(); break;
                case "Medal": Medal(); break;
                case "Adventure": case "Base": Adventure(); break;
                case "ActiveQuest": ActiveQuest(); break;
                case "QuestMain": case "QuestSub1": case "QuestSub2": QuestBoard(); break;
                case "Achievement": Achievement(); break;
                case "Ranking": Ranking(); break;
                case "Recharge": case "FirstRecharge": Recharge(); break;
                case "MCard": MonthCards(); break;
                case "Welfare": VipPrivileges(); break;
                case "CheckIn": if (_tab == 0) CheckInMonth(); else CheckInWeek(); break;
                case "Auction": Auction(); break;
                case "GrowthFund": GrowthFund(); break;
                case "HappyWheel": HappyWheel(); break;
                case "FoxLand": FoxLand(); break;
                case "LuckyCup": LuckyCup(); break;
                case "LuckyLot": LuckyLot(); break;
                case "GoldenCarp": GoldenCarp(); break;
                case "LilyAiGift": LillieGift(); break;
                case "MiracleExchange": MiracleExchange(); break;
                case "HappyExchange": HappyExchange(); break;
                case "ItemRecycle": ItemRecycle(); break;
                case "NatureReset": NatureReset(); break;
                case "TimeLimitedDropping": TimeLimitedDropping(); break;
                case "PokemonWarToken": WarToken(); break;
                case "Capsule": Capsule(); break;
                case "Store": Store(); break;
                case "Guild": Guild(); break;
                case "Mailbox": Mailbox(); break;
                case "Chat": Chat(); break;
                case "Friends": Friends(); break;
                case "ChampionsLeague": ChampionsLeague(); break;
                case "CrossServer": CrossServer(); break;
                case "Trial": Trial(); break;
                case "TreasureRaid": TreasureRaid(); break;
                default:
                    if (featureId.StartsWith("Mode:")) Mode(int.Parse(featureId.Substring(5)));
                    else NoticeDialog();
                    break;
            }
            SweepList();
            GiftBand();
            Pokedex3DStageController.Instance?.SetStageActive(_stageView != null);
        }

        /// <summary>Called when the window closes or another one takes over.</summary>
        public void Closed()
        {
            if (_stageView != null) Pokedex3DStageController.Instance?.SetStageActive(false);
            _stageView = null;
            _summoned = null;
            DropLineUp();
        }

        /// <summary>Keeps the 3D picture attached when its texture is recreated after a resize.</summary>
        public void Tick()
        {
            if (_lineStage != null && _lineView != null)
            {
                _lineStage.Resize();
                _lineView.texture = _lineStage.Texture;
            }
            var st = Pokedex3DStageController.Instance;
            if (_stageView != null && st != null && _stageView.texture != st.StageRenderTexture)
                _stageView.texture = st.StageRenderTexture;
        }

        #region Pokémon: stage, evolution, PRO, props, training

        private RawImage _stageView;
        private string _stageModel;
        private static Dictionary<int, StagePet> _stagePets;

#pragma warning disable 0649
        [Serializable] private class StagePet { public int petId; public string modelKey; public string rarity; public string[] elements; }
        [Serializable] private class StagePetDb { public StagePet[] monsters; public StagePet[] dynamax; }
#pragma warning restore 0649

        private static StagePet FindStagePet(int petId)
        {
            if (_stagePets == null)
            {
                _stagePets = new Dictionary<int, StagePet>();
                var ta = Resources.Load<TextAsset>("Pokedex/pokedex_database");
                var db = ta != null ? JsonUtility.FromJson<StagePetDb>(ta.text) : null;
                foreach (var list in new[] { db?.monsters, db?.dynamax })
                    if (list != null)
                        foreach (var m in list)
                            if (m != null && !_stagePets.ContainsKey(m.petId)) _stagePets[m.petId] = m;
            }
            return _stagePets.TryGetValue(petId, out var pet) ? pet : null;
        }

        /// <summary>Live 3D Pokémon on its ring pedestal, filling the box.</summary>
        private void Stage(Transform p, float x, float y, float w, float h, OwnedMonsterSlot mon, float shift = 0f)
        {
            var st = Pokedex3DStageController.Instance;
            if (st == null) return;
            st.SetStageActive(true);
            var rt = Box(p, x, y, w, h, "Stage3D");
            _stageView = rt.gameObject.AddComponent<RawImage>();
            var tex = st.StageRenderTexture;
            _stageView.texture = tex;
            float boxA = w / h, texA = tex != null ? tex.width / (float)tex.height : 16f / 9f;
            float uw = Mathf.Min(1f, boxA / texA), uh = Mathf.Min(1f, texA / boxA);
            _stageView.uvRect = new Rect(Mathf.Clamp((1f - uw) / 2f + shift, 0f, 1f - uw), (1f - uh) / 2f, uw, uh);
            rt.gameObject.AddComponent<DragSpinner>().onDrag = dx => st.RotateTurntable(dx * 0.45f);

            var pet = FindStagePet(mon.petId);
            string model = pet?.modelKey ?? "";
            if (_stageModel != model) st.ResetTurntableYaw();
            _stageModel = model;
            st.ShowPokemonModel(model, pet?.rarity ?? "", pet?.elements);
        }

        private OwnedMonsterSlot SelectedMon => P.team.Count == 0 ? null : P.team[Picked("mon", P.team.Count)];

        private static (string name, int value)[] StatsOf(OwnedMonsterSlot m, int extraStars = 0)
        {
            var v = MonStats.Of(m, true, extraStars);
            var r = new (string, int)[6];
            for (int i = 0; i < 6; i++) r[i] = (MonStats.Names[i], v[i]);
            return r;
        }

        private static int PowerOf(OwnedMonsterSlot m) => MonStats.Power(m);

        private void PickRow(RectTransform c, float w, float h, string icon, string title, string desc, string btn, Action act)
        {
            Panel(c, 0f, 0f, w, h, new Color(0.03f, 0.17f, 0.29f, 0.95f), 1.4f);
            Slot(c, 8f, 10f, h - 20f, icon);
            Txt(c, h, 6f, w - h - 144f, 32f, title, 21, White);
            Txt(c, h, 38f, w - h - 144f, h - 44f, desc, 16, Soft, TextAnchor.UpperLeft, false, 11);
            Btn(c, w - 136f, h / 2f - 26f, 126f, 52f, btn, Look.Cyan, act, 20);
        }

        private static string ProText(ProFamilyDto pf, OwnedMonsterSlot mon)
        {
            int rk = mon.proFamilyId == pf.id ? mon.proRank : 1;
            return pf.tiers != null && pf.tiers.Length > 0 ? pf.tiers[Mathf.Clamp(rk - 1, 0, pf.tiers.Length - 1)].desc : pf.note;
        }

        private static int LevelCost(OwnedMonsterSlot m) => 1000 + m.level * 150;
        private static int StarCost(OwnedMonsterSlot m) => 5000 * (m.stars + 1);
        private static int StarShards(OwnedMonsterSlot m) => m.stars < 3 ? 0 : (m.stars - 2) * 2;
        private static int ProCost(OwnedMonsterSlot m, ProFamilyDto pf) => 8000 * (m.proFamilyId == pf.id ? m.proRank + 1 : 1);

        private void LevelUp(OwnedMonsterSlot m)
        {
            if (m.level >= Mathf.Min(120, P.level + 10)) { _hud.ShowToastMsg($"{m.name} cannot grow more than 10 levels past you. Raise your trainer level first."); return; }
            if (!PayGold(LevelCost(m))) return;
            m.level++;
            Done($"{m.name} reached Lv.{m.level}!");
        }

        private void StarUp(OwnedMonsterSlot m)
        {
            if (m.stars >= 12) { _hud.ShowToastMsg($"{m.name} already has 12 stars."); return; }
            int shards = StarShards(m);
            if (P.universalShards < shards) { _hud.ShowToastMsg($"Need {shards} Universal Shards. Recycle items or release Pokémon."); return; }
            if (!PayGold(StarCost(m))) return;
            P.universalShards -= shards;
            m.stars++;
            GameProgress.Count("starup");
            Done($"{m.name} promoted to +{m.stars} Stars!");
        }

        private void WashNature(OwnedMonsterSlot m)
        {
            var nats = AuthenticGameDataManager.SkillsPro.natures;
            if (nats == null || nats.Length == 0 || !PayGold(2000)) return;
            var n = nats[UnityEngine.Random.Range(0, nats.Length)];
            m.natureId = n.id;
            Done($"{m.name} Nature changed to [{n.name}]!", false);
        }

        private void AwakenPro(OwnedMonsterSlot m, ProFamilyDto pf)
        {
            if (m.proFamilyId == pf.id && m.proRank >= 10) { _hud.ShowToastMsg("This ability is at its highest rank."); return; }
            if (!PayGold(ProCost(m, pf))) return;
            if (m.proFamilyId == pf.id) m.proRank++;
            else { m.proFamilyId = pf.id; m.proRank = 1; }
            Done($"Awakened {pf.name} Rank {m.proRank} on {m.name}!", false);
        }

        private static int PropPrice(EquipItemDto eq) => 3000 * Mathf.Max(1, eq.quality) * Mathf.Max(1, eq.quality);

        private void EquipProp(OwnedMonsterSlot m, EquipItemDto eq)
        {
            if (m.level < eq.reqLv) { _hud.ShowToastMsg($"{m.name} must reach Lv.{eq.reqLv} first."); return; }
            if (!P.claimedKeys.Contains("Prop_" + eq.id))
            {
                if (!PayGold(PropPrice(eq))) return;
                P.claimedKeys.Add("Prop_" + eq.id);
            }
            m.equippedItemId = eq.id;
            GameProgress.Count("accessory");
            Done($"Equipped {eq.name} on {m.name}!", false);
        }

        /// <summary>Row of team heads used by the single-purpose Pokémon windows.</summary>
        private void HeadStrip(Transform p, float x, float y, float size, Color on, Color off)
        {
            int sel = Picked("mon", P.team.Count);
            for (int i = 0; i < P.team.Count; i++)
            {
                int idx = i;
                var c = Box(p, x + i * (size + 14f), y, size, size, "Head");
                Medallion(c, 0f, 0f, size, Pic(P.team[i].iconKey, "icon_chongwu"), new Color(0.05f, 0.08f, 0.16f, 0.95f), i == sel ? on : off);
                Click(c, () => Pick("mon", idx));
            }
        }

        private static string CultivationIcon(string sub)
        {
            switch (sub)
            {
                case "Medal": case "Medals": return "icon_huizhang";
                case "Pokémon Evolution": case "Evolve": case "Fusion": return "icon_chongwujinhua";
                case "Skill": case "Passive": return "icon_jinengshengji";
                case "Gym Skill": return "icon_daoguanjineng";
                case "Friendship": return "icon_jibanzhi";
                case "Trainer Path": return "icon_zhujue";
                case "Title": return "icon_chengjiu";
                case "Gear": return "icon_bag";
                default: return "icon_yangchengwanfa";
            }
        }

        #endregion

        #region Backpack, talent, medals

        #endregion

        #region Adventure and quests

        private static readonly string[] Scenes = { "638893304", "983756486", "1412690115", "345342588", "1329993540", "3536767293", "2634412539", "3681633581", "3712589288", "1589274796" };

        private static string PetIcon(string name)
        {
            foreach (var f in AuthenticGameDataManager.SkillsPro.petSkills ?? new PetSkillSetDto[0])
                if (f != null && f.name == name) return f.iconKey;
            return null;
        }

        /// <summary>Light-blue activity panel: points bar with milestone chests above two columns of task cards.</summary>
        private void ActiveQuest()
        {
            const float k = 1.56f;
            var w = ArtWin("1696248288", 960f, 608f, k);
            float ww = 960f * k, hh = 608f * k;
            Panel(w, 14f, 14f, ww - 28f, hh - 28f, new Color(0.45f, 0.78f, 1f, 0.22f));
            Txt(w, 50f, 24f, 700f, 64f, "ACTIVE QUEST  <size=23><color=#BDEBFF>Nhiệm Vụ Sôi Nổi</color></size>", 38, White);
            CloseX(w, ww - 92f, 24f, 62f, new Color(0.10f, 0.45f, 0.80f), White);
            string[] tabs = { "Daily Tasks", "Milestones" };
            for (int i = 0; i < 2; i++)
            {
                int t = i;
                var b = Panel(w, ww - 590f + i * 240f, 32f, 230f, 48f, i == _tab ? White : new Color(0.05f, 0.25f, 0.48f, 0.9f), 1.1f);
                Txt(b, 0f, 0f, 230f, 48f, tabs[i], 22, i == _tab ? new Color(0.05f, 0.25f, 0.50f) : White, TextAnchor.MiddleCenter);
                if (i != _tab) Click(b, () => GoTab(t));
            }

            var daily = new List<StoryQuestDto>();
            foreach (var q in AuthenticGameDataManager.StoryQuests.quests ?? new StoryQuestDto[0])
                if (q != null && (q.questType == "Daily" || q.questType == "Loop")) daily.Add(q);
            int done = daily.FindAll(q => P.claimedKeys.Contains($"Quest_{q.id}")).Count;
            int pts = daily.Count == 0 ? 0 : done * 150 / daily.Count;

            Panel(w, 44f, 106f, ww - 88f, 136f, new Color(0.03f, 0.20f, 0.42f, 0.85f));
            Txt(w, 60f, 116f, 160f, 60f, pts.ToString(), 50, Gold, TextAnchor.MiddleCenter);
            Txt(w, 60f, 178f, 160f, 40f, "Activity", 21, Soft, TextAnchor.MiddleCenter);
            float bx = 250f, bw = ww - 370f;
            Bar(w, bx, 186f, bw, 20f, pts / 150f, new Color(1f, 0.80f, 0.25f), new Color(0.01f, 0.09f, 0.22f));
            for (int i = 1; i <= 5; i++)
            {
                float cx = bx + bw * i / 5f;
                bool hit = pts >= i * 30;
                string ck = "Day_active_" + i;
                bool got = P.claimedKeys.Contains(ck);
                int gem = i * 20;
                var chest = Box(w, cx - 32f, 112f, 64f, 64f, "Chest");
                Img(chest, 0f, 0f, 64f, 64f, _hud.GetSprite("icon_dalibao"), hit && !got ? White : new Color(0.55f, 0.62f, 0.72f), true);
                Click(chest, () =>
                {
                    if (!hit || got) { _hud.ShowToastMsg(got ? "Already opened today." : "Finish more daily tasks to open this chest."); return; }
                    P.claimedKeys.Add(ck);
                    P.diamonds += gem;
                    P.stamina += 20;
                    Done($"+{gem} Diamonds and +20 stamina!");
                });
                Img(w, cx - 15f, 181f, 30f, 30f, Disc, hit ? Gold : new Color(0.25f, 0.42f, 0.62f));
                Txt(w, cx - 40f, 208f, 80f, 28f, (i * 30).ToString(), 20, White, TextAnchor.MiddleCenter);
            }

            if (_tab == 0)
                Grid(w, 44f, 260f, ww - 80f, hh - 300f, daily.Count, 2, 128f, 14f, (c, i, cw) => QuestCard(c, cw, daily[i]));
            else
            {
                var list = AchievementsOf("Novice Path");
                Grid(w, 44f, 260f, ww - 80f, hh - 300f, list.Count, 2, 128f, 14f, (c, i, cw) =>
                {
                    var a = list[i];
                    Panel(c, 0f, 0f, cw, 128f, new Color(0.88f, 0.95f, 1f));
                    Slot(c, 12f, 14f, 100f, "icon_chengjiu", 4);
                    Txt(c, 126f, 10f, cw - 300f, 36f, a.name, 24, new Color(0.06f, 0.22f, 0.42f));
                    Txt(c, 126f, 46f, cw - 300f, 74f, $"{a.desc} ({a.progress})\n+{a.gold:N0} Gold   +{a.rmb} Diamonds", 18, new Color(0.24f, 0.36f, 0.50f), TextAnchor.UpperLeft, false, 12);
                    ClaimAchievement(c, cw - 162f, 34f, 148f, 60f, a, Look.Orange);
                });
            }
        }

        private void QuestCard(RectTransform c, float cw, StoryQuestDto q)
        {
            Panel(c, 0f, 0f, cw, 128f, new Color(0.88f, 0.95f, 1f));
            Slot(c, 12f, 14f, 100f, "detail_richang", 3);
            Txt(c, 126f, 10f, cw - 300f, 36f, q.questName, 24, new Color(0.06f, 0.22f, 0.42f));
            Txt(c, 126f, 46f, cw - 300f, 74f, $"{Plain(string.IsNullOrEmpty(q.goalDesc) ? q.questDesc : q.goalDesc)}\n{QuestReward(q)}", 18, new Color(0.24f, 0.36f, 0.50f), TextAnchor.UpperLeft, false, 12);
            ClaimQuest(c, cw - 162f, 34f, 148f, 60f, q, Look.Orange);
        }

        /// <summary>Removes colour tags that were picked for dark panels and would vanish on pale paper.</summary>
        private static string Plain(string s) => System.Text.RegularExpressions.Regex.Replace(SpaceOutColourTags(s), "</?color[^>]*>", "");

        private static string QuestReward(StoryQuestDto q) => $"+{Mathf.Max(2000, q.gold):N0} Gold   +{Mathf.Max(100, q.exp)} EXP   +{Mathf.Max(20, q.rmb)} Diamonds";

        private void ClaimQuest(Transform p, float x, float y, float w, float h, StoryQuestDto q, Look look)
        {
            string key = $"Quest_{q.id}";
            if (P.claimedKeys.Contains(key)) { Btn(p, x, y, w, h, "Completed", Look.Done, () => _hud.ShowToastMsg("Already finished.")); return; }
            var (have, need) = QuestGoals.Progress(q);
            if (P.level < q.requireLevel) { Btn(p, x, y, w, h, $"Lv.{q.requireLevel}", Look.Dark, () => _hud.ShowToastMsg($"Reach trainer level {q.requireLevel} first.")); return; }
            if (have < need) { Btn(p, x, y, w, h, need > 1 ? $"Go  {have}/{need}" : "Go", Look.Cyan, () => GoQuest(q)); return; }
            Btn(p, x, y, w, h, "Claim", look, () =>
            {
                P.claimedKeys.Add(key);
                P.gold += Mathf.Max(2000, q.gold);
                P.diamonds += Mathf.Max(20, q.rmb);
                int up = GameProgress.GainExp(Mathf.Max(100, q.exp));
                Done($"Completed [{q.questName}]!{(up > 0 ? $" Trainer level {P.level}!" : "")}");
            });
        }

        private static List<AchievementDto> AchievementsOf(string type)
        {
            var list = new List<AchievementDto>();
            foreach (var a in AuthenticGameDataManager.StoryQuests.achievements ?? new AchievementDto[0])
                if (a != null && a.type == type) list.Add(a);
            return list;
        }

        private void ClaimAchievement(Transform p, float x, float y, float w, float h, AchievementDto a, Look look)
        {
            string key = $"Ach_{a.id}";
            if (P.claimedKeys.Contains(key)) { Btn(p, x, y, w, h, "Claimed", Look.Done, () => _hud.ShowToastMsg("Already claimed.")); return; }
            var (have, need) = QuestGoals.Progress(a);
            if (have < need)
            {
                string goal = GoalKey(a);
                Btn(p, x, y, w, h, $"{Short(have)}/{Short(need)}", Look.Cyan, () => { if (goal == "bond") _hud.OpenFeatureWindow("Monster", 4); else GoFor(goal); });
                return;
            }
            Btn(p, x, y, w, h, "Claim", look, () =>
            {
                P.claimedKeys.Add(key);
                P.gold += a.gold;
                P.diamonds += a.rmb;
                Done($"Achievement Unlocked: {a.name}!");
            });
        }

        /// <summary>Story quests: Professor's blackboard, quest slips pinned left and the full story chalked on the right.</summary>
        private void QuestBoard()
        {
            const float ww = 1540f, hh = 860f;
            var w = Win(ww, hh);
            Img(w, 0f, 0f, ww, hh, Art("3168130809"));
            CloseX(w, ww - 60f, -14f, 66f, new Color(0.75f, 0.22f, 0.18f), White);
            string type = _tab == 0 ? "Main" : "Branch";
            var list = new List<StoryQuestDto>();
            foreach (var q in AuthenticGameDataManager.StoryQuests.quests ?? new StoryQuestDto[0])
                if (q != null && q.questType == type && list.Count < 120) list.Add(q);
            string[] tabs = GetTabsForFeature("QuestMain");
            for (int i = 0; i < 2; i++)
            {
                int t = i;
                var b = Box(w, 270f + i * 250f, 52f, 236f, 60f, "ChalkTab");
                Txt(b, 0f, 0f, 236f, 52f, tabs[i], 30, i == _tab ? Gold : new Color(0.75f, 0.86f, 0.80f), TextAnchor.MiddleCenter);
                if (i == _tab) Line(b, 20f, 54f, 216f, 52f, 4f, Gold);
                else Click(b, () => GoTab(t));
            }
            if (list.Count == 0) return;
            int firstOpen = Mathf.Max(0, list.FindIndex(q => !P.claimedKeys.Contains($"Quest_{q.id}")));
            int sel = _picked.ContainsKey("q" + _tab) ? Picked("q" + _tab, list.Count) : firstOpen;

            Grid(w, 90f, 126f, 560f, hh - 240f, list.Count, 1, 88f, 10f, (c, i, cw) =>
            {
                var q = list[i];
                bool ok = P.claimedKeys.Contains($"Quest_{q.id}");
                Panel(c, 0f, 0f, cw, 88f, i == sel ? new Color(1f, 0.93f, 0.66f) : new Color(0.95f, 0.93f, 0.86f, ok ? 0.55f : 0.94f), 2f);
                Img(c, cw / 2f - 12f, -4f, 24f, 24f, Disc, new Color(0.85f, 0.20f, 0.18f));
                Img(c, 12f, 14f, 60f, 60f, _hud.GetSprite(_tab == 0 ? "detail_zhuxian" : "detail_zhi"), null, true);
                Txt(c, 84f, 10f, cw - 190f, 40f, q.questName, 24, Ink);
                Txt(c, 84f, 48f, cw - 190f, 30f, $"Lv.{q.requireLevel}   Chapter {q.chapterNum}", 17, new Color(0.45f, 0.33f, 0.24f), TextAnchor.MiddleLeft, false);
                if (ok) Txt(c, cw - 104f, 0f, 92f, 88f, "Done", 20, new Color(0.12f, 0.45f, 0.20f), TextAnchor.MiddleRight);
                Click(c, () => Pick("q" + _tab, i));
            });

            var s = list[sel];
            Color chalk = new Color(0.95f, 0.98f, 0.94f);
            Panel(w, 690f, 120f, 770f, hh - 226f, new Color(0.05f, 0.17f, 0.14f, 0.82f), 2f);
            var npc = AuthenticGameDataManager.GetNpc(s.startNpcId);
            Medallion(w, 716f, 142f, 132f, Pic(npc?.iconKey, "icon_zhujue"), new Color(0.14f, 0.32f, 0.27f), chalk);
            Txt(w, 866f, 142f, 570f, 52f, s.questName, 36, Gold);
            Txt(w, 866f, 196f, 570f, 36f, $"{s.startNpcName}  →  {s.endNpcName}", 22, chalk);
            Txt(w, 866f, 232f, 570f, 34f, $"Trainer Lv.{s.requireLevel} required", 20, P.level >= s.requireLevel ? Lime : new Color(1f, 0.6f, 0.5f));
            Txt(w, 720f, 292f, 710f, 118f, s.questDesc, 23, chalk, TextAnchor.UpperLeft, false);
            Line(w, 720f, 420f, 1430f, 418f, 3f, new Color(1f, 1f, 1f, 0.4f));
            Txt(w, 720f, 432f, 710f, 36f, "Goal", 24, Cyan);
            Txt(w, 720f, 468f, 710f, 60f, s.goalDesc, 25, White, TextAnchor.UpperLeft);
            Txt(w, 720f, 540f, 710f, 36f, "Reward", 24, Cyan);
            Txt(w, 720f, 576f, 710f, 40f, QuestReward(s), 24, Gold);
            ClaimQuest(w, 1130f, hh - 206f, 310f, 76f, s, Look.Yellow);
        }

        /// <summary>Achievement: steel top bar, category rail, green ledger rows and a total-progress bar with a chest.</summary>
        private void Achievement()
        {
            var s = FullScreen(null, White);
            Plate(s, 0f, 0f, W, H, new Color(0.10f, 0.20f, 0.19f, 0.99f), new Color(0.04f, 0.09f, 0.09f, 0.99f));
            MetalBar(s, "ACHIEVEMENT", "Thành Tựu");
            var types = new List<string>();
            int total = 0, got = 0;
            foreach (var a in AuthenticGameDataManager.StoryQuests.achievements ?? new AchievementDto[0])
            {
                if (a == null) continue;
                if (!types.Contains(a.type)) types.Add(a.type);
                total++;
                if (P.claimedKeys.Contains($"Ach_{a.id}")) got++;
            }
            if (types.Count == 0) return;
            int sel = Picked("type", types.Count);
            Grid(s, 24f, 112f, 316f, H - 136f, types.Count, 1, 78f, 8f, (c, i, cw) =>
            {
                bool on = i == sel;
                Plate(c, 0f, 0f, cw, 78f, on ? new Color(1f, 0.83f, 0.32f) : new Color(0.24f, 0.31f, 0.32f), on ? new Color(0.82f, 0.52f, 0.10f) : new Color(0.13f, 0.18f, 0.19f), 0f, 18f, 0f, 0f);
                Txt(c, 22f, 0f, cw - 50f, 78f, types[i], 24, on ? Ink : White);
                Click(c, () => Pick("type", i));
            });

            float x = 362f, w = W - x - 28f;
            Edged(s, x, 112f, w, 96f, new Color(0.06f, 0.20f, 0.14f), new Color(0.22f, 0.55f, 0.36f), 2f);
            Txt(s, x + 24f, 112f, 230f, 96f, "Total Progress", 26, White);
            Bar(s, x + 260f, 146f, w - 440f, 28f, got / (float)Mathf.Max(1, total), new Color(0.28f, 0.85f, 0.42f), new Color(0.02f, 0.10f, 0.07f));
            Txt(s, x + 260f, 146f, w - 440f, 28f, $"{got} / {total}", 20, White, TextAnchor.MiddleCenter);
            Img(s, x + w - 130f, 116f, 88f, 88f, _hud.GetSprite("icon_dalibao"), null, true);

            var list = AchievementsOf(types[sel]);
            Grid(s, x, 224f, w + 12f, H - 248f, list.Count, 1, 104f, 8f, (c, i, cw) =>
            {
                var a = list[i];
                bool ok = P.claimedKeys.Contains($"Ach_{a.id}");
                Flat(c, 0f, 0f, cw, 104f, new Color(0.07f, 0.25f, 0.18f, 0.95f));
                Flat(c, 0f, 0f, 6f, 104f, ok ? Gold : new Color(0.25f, 0.62f, 0.42f));
                Img(c, 26f, 8f, 88f, 88f, Pic("icon_chengjiu"), ok ? White : new Color(0.72f, 0.82f, 0.78f), true);
                Txt(c, 136f, 10f, cw - 700f, 42f, $"{a.name}  <size=18><color=#9FE0BD>{a.subClass}</color></size>", 26, White);
                Txt(c, 136f, 52f, cw - 700f, 42f, $"{a.desc}  <color=#FFD94D>{a.progress}</color>", 20, Soft, TextAnchor.MiddleLeft, false);
                Img(c, cw - 540f, 30f, 44f, 44f, _hud.GetSprite("icon_jinbi"), null, true);
                Txt(c, cw - 490f, 30f, 120f, 44f, a.gold.ToString("N0"), 22, White);
                Img(c, cw - 360f, 30f, 44f, 44f, _hud.GetSprite("icon_zuanshi"), null, true);
                Txt(c, cw - 310f, 30f, 80f, 44f, a.rmb.ToString(), 22, White);
                if (!ok) { ClaimAchievement(c, cw - 210f, 20f, 184f, 64f, a, Look.Yellow); return; }
                // Finished ones carry a round stamp instead of a button
                Img(c, cw - 168f, 4f, 96f, 96f, Ring, new Color(1f, 0.55f, 0.35f));
                var st = Txt(c, cw - 176f, 32f, 112f, 40f, "DONE", 26, new Color(1f, 0.62f, 0.42f), TextAnchor.MiddleCenter);
                st.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 14f);
            });
        }

        /// <summary>Steel bar across the top with a black title plate, used by the original record screens.</summary>
        private void MetalBar(Transform s, string title, string sub)
        {
            Plate(s, 0f, 0f, W, 88f, new Color(0.62f, 0.66f, 0.70f), new Color(0.30f, 0.33f, 0.37f));
            Flat(s, 0f, 84f, W, 5f, new Color(0.10f, 0.12f, 0.14f));
            Plate(s, W / 2f - 330f, 0f, 660f, 80f, new Color(0.10f, 0.11f, 0.13f), new Color(0.03f, 0.03f, 0.04f), 0f, 0f, 50f, 50f);
            Txt(s, W / 2f - 270f, 0f, 540f, 78f, $"{title}  <size=22><color=#FFD94D>{sub}</color></size>", 36, White, TextAnchor.MiddleCenter);
            CloseMetal(s, W - 96f, 4f, 78f);
        }

        #endregion
    }
}
