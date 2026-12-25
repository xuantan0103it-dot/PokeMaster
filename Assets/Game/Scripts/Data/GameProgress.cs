using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using PokeMaster.Network;
using UnityEngine;

namespace PokeMaster.Data
{
#pragma warning disable 0649
    [Serializable]
    public class PokedexMon
    {
        public int petId;
        public string name, rarity, modelKey;
        public int evoStage;
        public string[] elements, getWays;
        public int hp, patk, pdef, spatk, spdef, speed;
    }
#pragma warning restore 0649

    /// <summary>Species table shared by battles, evolution and catching.</summary>
    public static class PokedexTable
    {
#pragma warning disable 0649
        [Serializable] private class Db { public PokedexMon[] monsters; public PokedexMon[] dynamax; }
#pragma warning restore 0649
        private static Dictionary<int, PokedexMon> _byId;
        private static Dictionary<string, PokedexMon> _byName;
        private static PokedexMon[] _all = new PokedexMon[0];

        private static void Load()
        {
            if (_byId != null) return;
            _byId = new Dictionary<int, PokedexMon>();
            _byName = new Dictionary<string, PokedexMon>(StringComparer.OrdinalIgnoreCase);
            var ta = Resources.Load<TextAsset>("Pokedex/pokedex_database");
            var db = ta != null ? JsonUtility.FromJson<Db>(ta.text) : null;
            _all = db?.monsters ?? _all;
            foreach (var list in new[] { db?.monsters, db?.dynamax })
                foreach (var m in list ?? new PokedexMon[0])
                {
                    if (m == null) continue;
                    if (!_byId.ContainsKey(m.petId)) _byId[m.petId] = m;
                    if (!_byName.ContainsKey(m.name)) _byName[m.name] = m;
                }
        }

        public static PokedexMon[] All { get { Load(); return _all; } }
        public static PokedexMon Get(int petId) { Load(); return _byId.TryGetValue(petId, out var m) ? m : null; }
        public static PokedexMon Find(string name) { Load(); return name != null && _byName.TryGetValue(name, out var m) ? m : null; }

        /// <summary>Species whose table entry says it evolves from this one.</summary>
        public static List<PokedexMon> EvolvesInto(string name)
        {
            var list = new List<PokedexMon>();
            string way = "Evolve from " + name;
            foreach (var m in All)
                if (m.getWays != null && Array.IndexOf(m.getWays, way) >= 0) list.Add(m);
            return list;
        }

        public static string EvolvesFrom(PokedexMon m)
        {
            foreach (var w in m?.getWays ?? new string[0])
                if (w.StartsWith("Evolve from ")) return w.Substring(12);
            return null;
        }

        public static int RarityRank(string r)
        {
            switch (r)
            {
                case "C": return 0;
                case "B": return 1;
                case "A": return 2;
                case "S": return 3;
                case "SS": return 4;
                case "Mega": return 5;
                case "Synergy": return 6;
                default: return 7;
            }
        }

        public static OwnedMonsterSlot Make(PokedexMon m, int level, int stars)
        {
            var set = AuthenticGameDataManager.GetPetSkillSet(m.petId);
            return new OwnedMonsterSlot
            {
                petId = m.petId, name = m.name, rarity = m.rarity, iconKey = set?.iconKey, level = level, stars = stars,
                baseHp = m.hp, baseAtk = m.patk, baseDef = m.pdef, baseSpatk = m.spatk, baseSpdef = m.spdef, baseSpd = m.speed
            };
        }
    }

    /// <summary>The numbers a Pokémon really fights with. Every upgrade in the game ends up here.</summary>
    public static class MonStats
    {
        public static readonly string[] Names = { "HP", "P.ATK", "P.DEF", "SP.ATK", "SP.DEF", "Speed" };

        public static int BondLevel(OwnedMonsterSlot m) => Mathf.Min(90, m.intimacy / 100);

        /// <summary>HP, P.ATK, P.DEF, SP.ATK, SP.DEF, Speed of the Pokémon alone, or with the trainer's own bonuses.</summary>
        public static int[] Of(OwnedMonsterSlot m, bool trainer = true, int extraStars = 0)
        {
            var n = AuthenticGameDataManager.GetNature(m.natureId);
            float k = 10 + m.level * 2 + (m.stars + extraStars) * 5;
            float[] v =
            {
                m.baseHp * k / 4f, m.baseAtk * k / 6f * (n?.atk ?? 1f), m.baseDef * k / 6f * (n?.def ?? 1f),
                m.baseSpatk * k / 6f * (n?.spatk ?? 1f), m.baseSpdef * k / 6f * (n?.spdef ?? 1f), m.baseSpd * k / 6f * (n?.spd ?? 1f)
            };
            float all = 1f + BondLevel(m) * 0.002f + m.proRank * 0.01f * (m.proFamilyId > 0 ? 1 : 0) + (m.esotericSkillId > 0 ? 0.03f : 0f);
            var eq = AuthenticGameDataManager.GetEquip(m.equippedItemId);
            if (eq != null) all += 0.02f + 0.01f * Mathf.Clamp(eq.quality, 0, 6);
            for (int i = 0; i < 6; i++)
            {
                float mul = all + (m.effort != null && i < m.effort.Length ? m.effort[i] * 0.003f : 0f);
                if (trainer) mul += TrainerBonus(i);
                v[i] = v[i] * mul + (trainer ? GymBonus(i) : 0);
            }
            var r = new int[6];
            for (int i = 0; i < 6; i++) r[i] = Mathf.Max(1, Mathf.RoundToInt(v[i]));
            return r;
        }

        public static int Power(OwnedMonsterSlot m, bool trainer = true)
        {
            if (m == null) return 0;
            var s = Of(m, trainer);
            float p = s[0] * 0.55f + (s[1] + s[2] + s[3] + s[4]) * 1.15f + s[5] * 0.9f;
            if (m.moveLv != null) foreach (int l in m.moveLv) p *= 1f + l * 0.0015f;
            return Mathf.RoundToInt(p * 5f);
        }

        /// <summary>Share added by talents and medals.</summary>
        private static float TrainerBonus(int stat)
        {
            var p = AuthenticGameDataManager.Player;
            float b = GameProgress.Total("ptech:" + Research[stat]) * (stat == 5 ? 0.01f : 0.02f);
            foreach (var kv in p.medalRanks) b += kv.Value * 0.0004f;
            foreach (var t in AuthenticGameDataManager.CharacterExtra?.techNodes ?? new TechNodeDto[0])
            {
                if (t == null || t.maxVal <= 0 || !p.techRanks.TryGetValue(t.id, out int r)) continue;
                int at = StatOf(t.propName);
                if (at == stat && t.maxVal >= 1000) b += t.maxVal / 10000f * r / Mathf.Max(1, t.maxRank) * 0.5f;
            }
            return b;
        }

        // The guild research on the profile page, in the order of the stats
        private static readonly string[] Research = { "HP Research", "Power Research", "Skin Research", "Energy Research", "Barrier Research", "Speed Research" };

        private static int StatOf(string prop)
        {
            if (prop == null) return -1;
            if (prop.StartsWith("AdLife")) return 0;
            if (prop.StartsWith("AdPhyAtt")) return 1;
            if (prop.StartsWith("AdPhyDef")) return 2;
            if (prop.StartsWith("AdSpeAtt")) return 3;
            if (prop.StartsWith("AdSpeDef")) return 4;
            return prop.StartsWith("AdSpeed") ? 5 : -1;
        }

        private static float GymBonus(int stat)
        {
            float b = 0f;
            foreach (var g in AuthenticGameDataManager.Menu?.gymSkills ?? new GymSkillCfgDto[0])
            {
                int lv = GameProgress.Total("gymskill:" + g.id);
                if (lv == 0) continue;
                b += lv * (stat == 0 ? g.hp : stat == 1 ? g.atk : stat == 2 ? g.def : stat == 3 ? g.spatk : stat == 4 ? g.spdef : g.spd) * 0.1f;
            }
            return b;
        }
    }

    /// <summary>
    /// What the player has done so far: counters for quests and achievements, daily limits, stage stars, experience,
    /// and the save file on this computer.
    /// </summary>
    public static class GameProgress
    {
        public static bool SaveEnabled = true;
        public static string SaveName = "pokemaster_save.json";
        public static string SavePath => Path.Combine(Application.persistentDataPath, SaveName);

        private static readonly Dictionary<string, int> _total = new Dictionary<string, int>();
        private static readonly Dictionary<string, int> _today = new Dictionary<string, int>();
        private static string _day = "";
        private static bool _dirty;
        private static double _staminaAt, _skillAt;

        private static PlayerSessionState P => AuthenticGameDataManager.Player;

        #region Counters

        public static int Total(string key) => _total.TryGetValue(key, out int n) ? n : 0;
        public static int Today(string key) { CheckDay(); return _today.TryGetValue(key, out int n) ? n : 0; }

        public static void Count(string key, int n = 1)
        {
            CheckDay();
            _total[key] = Total(key) + n;
            _today[key] = Today(key) + n;
            _dirty = true;
        }

        public static void SetToday(string key, int v) { CheckDay(); _today[key] = v; _dirty = true; }
        public static void Set(string key, int v) { _total[key] = v; _dirty = true; }
        public static void Best(string key, int v) { if (v > Total(key)) Set(key, v); }

        /// <summary>Starts a new day: daily counters and daily quests open again.</summary>
        private static void CheckDay()
        {
            string now = DateTime.Now.ToString("yyyy-MM-dd");
            if (_day == now) return;
            bool first = _day == "";
            _day = now;
            _today.Clear();
            if (first) return;
            foreach (var q in AuthenticGameDataManager.StoryQuests?.quests ?? new StoryQuestDto[0])
                if (q != null && (q.questType == "Daily" || q.questType == "Loop")) P.claimedKeys.Remove("Quest_" + q.id);
            P.claimedKeys.RemoveWhere(k => k.StartsWith("Day_"));
            _dirty = true;
        }

        #endregion

        #region Stages

        public static string StageKey(int chapterId, int stage) => $"Stage_{chapterId}_{stage}";
        public static int Stars(int chapterId, int stage)
        {
            string k = StageKey(chapterId, stage);
            int s = Total("star:" + k);
            return s == 0 && P.claimedKeys.Contains(k) ? 1 : s;
        }

        public static int StarSum(bool elite)
        {
            int n = 0;
            foreach (var c in AuthenticGameDataManager.StoryQuests.chapters ?? new StoryChapterDto[0])
                for (int i = 1; i <= c.totalStages; i++)
                    if (i > c.normalCount == elite) n += Stars(c.id, i);
            return n;
        }

        #endregion

        #region Experience, stamina, Pokémon

        public static int ExpNeeded(int level) => 200 + level * 80;

        /// <summary>Trainer experience; returns how many levels were gained.</summary>
        public static int GainExp(int exp)
        {
            P.exp += exp;
            P.expMax = ExpNeeded(P.level);
            int up = 0;
            while (P.exp >= P.expMax && P.level < 120)
            {
                P.exp -= P.expMax;
                P.level++;
                up++;
                P.stamina += 20;
                P.expMax = ExpNeeded(P.level);
            }
            return up;
        }

        public static int MonExpNeeded(int level) => 100 + level * 45;

        /// <summary>Pokémon experience; a Pokémon cannot grow more than ten levels past its trainer.</summary>
        public static int GainMonExp(OwnedMonsterSlot m, int exp)
        {
            int cap = Mathf.Min(120, P.level + 10), up = 0;
            m.exp += exp;
            while (m.level < cap && m.exp >= MonExpNeeded(m.level)) { m.exp -= MonExpNeeded(m.level); m.level++; up++; }
            if (m.level >= cap) m.exp = Mathf.Min(m.exp, MonExpNeeded(m.level) - 1);
            return up;
        }

        /// <summary>Puts a caught Pokémon in the team when there is room, otherwise into storage.</summary>
        public static bool AddPokemon(OwnedMonsterSlot m)
        {
            if (P.team.Count < 6 && !P.team.Exists(x => x.petId == m.petId)) P.team.Add(m);
            else if (P.storage.Count < P.storageCap) P.storage.Add(m);
            else return false;
            P.ownedPetIds.Add(m.petId);
            _dirty = true;
            return true;
        }

        public static void Tick()
        {
            CheckDay();
            double now = DateTime.UtcNow.Subtract(new DateTime(2020, 1, 1)).TotalSeconds;
            Regen(ref _staminaAt, now, 300, ref P.stamina, P.maxStamina);
            Regen(ref _skillAt, now, 300, ref P.skillPoints, 20);
        }

        /// <summary>One point per interval up to the cap, also for the time the game was closed.</summary>
        private static void Regen(ref double at, double now, double every, ref int value, int cap)
        {
            if (at <= 0 || at > now || value >= cap) { at = now; return; }
            int n = (int)((now - at) / every);
            if (n <= 0) return;
            at += n * every;
            value = Mathf.Min(cap, value + n);
            _dirty = true;
            AuthenticGameDataManager.NotifyPlayerStateChanged();
        }

        #endregion

        #region Save file

        [Serializable] private class KV { public string k; public int v; }
        [Serializable]
        private class Save
        {
            public string account, name, day, equip;
            public double staminaAt, skillAt;
            public int level, exp, vip, vipExp, diamonds, gold, stamina, maxStamina, arena, guild, flash, shards, title, master, storageCap, skillPoints;
            public string guildName;
            public bool month, supreme, fund;
            public List<KV> bag = new List<KV>(), stickers = new List<KV>(), tech = new List<KV>(), medals = new List<KV>(), total = new List<KV>(), today = new List<KV>();
            public List<int> titles = new List<int>(), pets = new List<int>();
            public List<string> claimed = new List<string>();
            public List<OwnedMonsterSlot> team = new List<OwnedMonsterSlot>(), storage = new List<OwnedMonsterSlot>();
        }

        public static void MarkDirty() => _dirty = true;

        public static void Flush()
        {
            if (!_dirty || !SaveEnabled) return;
            _dirty = false;
            var s = new Save
            {
                account = P.accountCode, name = P.trainerName, day = _day, staminaAt = _staminaAt, skillAt = _skillAt,
                level = P.level, exp = P.exp, vip = P.vipLevel, vipExp = P.vipExp, diamonds = P.diamonds, gold = P.gold, stamina = P.stamina, maxStamina = P.maxStamina,
                arena = P.arenaCoins, guild = P.guildCoins, flash = P.flashCoins, shards = P.universalShards, title = P.equippedTitleId, master = P.masterLevel,
                storageCap = P.storageCap, skillPoints = P.skillPoints, guildName = P.guildName, month = P.monthlyCardActive, supreme = P.supremeCardActive, fund = P.growthFundPurchased,
                titles = new List<int>(P.unlockedTitles), pets = new List<int>(P.ownedPetIds), claimed = new List<string>(P.claimedKeys),
                team = new List<OwnedMonsterSlot>(P.team), storage = new List<OwnedMonsterSlot>(P.storage)
            };
            foreach (var x in P.bagCounts) if (x.Value > 0) s.bag.Add(new KV { k = x.Key, v = x.Value });
            foreach (var x in P.stickerCounts) s.stickers.Add(new KV { k = x.Key.ToString(), v = x.Value });
            foreach (var x in P.techRanks) s.tech.Add(new KV { k = x.Key.ToString(), v = x.Value });
            foreach (var x in P.medalRanks) s.medals.Add(new KV { k = x.Key.ToString(), v = x.Value });
            foreach (var x in _total) s.total.Add(new KV { k = x.Key, v = x.Value });
            foreach (var x in _today) s.today.Add(new KV { k = x.Key, v = x.Value });
            try
            {
                // Written next to the old file first, so a crash never leaves half a save behind
                string tmp = SavePath + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(s));
                if (File.Exists(SavePath)) File.Replace(tmp, SavePath, null);
                else File.Move(tmp, SavePath);
            }
            catch (Exception e) { Debug.LogWarning("[GameProgress] Could not save: " + e.Message); }
        }

        public static void Load()
        {
            _total.Clear();
            _today.Clear();
            _day = "";
            _dirty = false;
            _staminaAt = _skillAt = 0;
            P.expMax = ExpNeeded(P.level);
            if (!SaveEnabled || !File.Exists(SavePath)) return;
            Save s = null;
            try { s = JsonUtility.FromJson<Save>(File.ReadAllText(SavePath)); }
            catch (Exception e) { Debug.LogWarning("[GameProgress] Could not read the save: " + e.Message); }
            if (s == null || s.level < 1) return;
            P.trainerName = s.name; P.level = s.level; P.exp = s.exp; P.expMax = ExpNeeded(s.level); P.vipLevel = s.vip; P.vipExp = s.vipExp;
            P.diamonds = s.diamonds; P.gold = s.gold; P.stamina = s.stamina; P.maxStamina = s.maxStamina; P.arenaCoins = s.arena; P.guildCoins = s.guild; P.flashCoins = s.flash;
            P.universalShards = s.shards; P.equippedTitleId = s.title; P.masterLevel = s.master; P.storageCap = s.storageCap; P.skillPoints = s.skillPoints; P.guildName = s.guildName;
            P.monthlyCardActive = s.month; P.supremeCardActive = s.supreme; P.growthFundPurchased = s.fund;
            P.bagCounts.Clear(); foreach (var x in s.bag) P.bagCounts[x.k] = x.v;
            void Fill(Dictionary<int, int> to, List<KV> from) { to.Clear(); foreach (var x in from) to[int.Parse(x.k)] = x.v; }
            Fill(P.stickerCounts, s.stickers); Fill(P.techRanks, s.tech); Fill(P.medalRanks, s.medals);
            foreach (var x in s.total) _total[x.k] = x.v;
            foreach (var x in s.today) _today[x.k] = x.v;
            P.unlockedTitles.Clear(); P.unlockedTitles.UnionWith(s.titles);
            P.ownedPetIds.UnionWith(s.pets);
            P.claimedKeys.UnionWith(s.claimed);
            if (s.team.Count > 0) { P.team.Clear(); P.team.AddRange(s.team); }
            P.storage.Clear(); P.storage.AddRange(s.storage);
            foreach (var m in P.team) Repair(m);
            foreach (var m in P.storage) Repair(m);
            _day = s.day;
            _staminaAt = s.staminaAt;
            _skillAt = s.skillAt;
            CheckDay();
        }

        private static void Repair(OwnedMonsterSlot m)
        {
            if (m.moveLv == null || m.moveLv.Length != 5) m.moveLv = new int[5];
            if (m.effort == null || m.effort.Length != 6) m.effort = new int[6];
            if (m.effortLock == null || m.effortLock.Length != 6) m.effortLock = new bool[6];
        }

        #endregion
    }

    /// <summary>Saves shortly after a change and when the game closes; refills stamina over time.</summary>
    public class GameProgressRunner : MonoBehaviour
    {
        private float _next;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            AuthenticGameDataManager.EnsureInitialized();
            var go = new GameObject("GameProgress");
            DontDestroyOnLoad(go);
            go.AddComponent<GameProgressRunner>();
        }

        private void OnEnable() => AuthenticGameDataManager.OnPlayerStateChanged += GameProgress.MarkDirty;
        private void OnDisable() => AuthenticGameDataManager.OnPlayerStateChanged -= GameProgress.MarkDirty;

        private void Update()
        {
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 2f;
            GameProgress.Tick();
            GameProgress.Flush();
        }

        private void OnApplicationPause(bool paused) { if (paused) GameProgress.Flush(); }
        private void OnApplicationQuit() => GameProgress.Flush();
    }

    /// <summary>Turns the goal texts of quests and achievements into "done so far / needed".</summary>
    public static class QuestGoals
    {
        private static readonly Regex Tags = new Regex("<[^>]*>"), Number = new Regex(@"\d+");
        private static PlayerSessionState P => AuthenticGameDataManager.Player;

        public static string Clean(string s) => Regex.Replace(Tags.Replace(s ?? "", ""), @"\s+", " ").Trim();

        /// <summary>What a quest asks for: "stage", "talk", "fight" or the name of a counter.</summary>
        public static (string kind, string arg, int need, int a, int b) Parse(StoryQuestDto q)
        {
            string t = Clean(string.IsNullOrEmpty(q.goalDesc) ? q.questDesc : q.goalDesc), l = t.ToLowerInvariant();
            var m = Regex.Match(t, @"(Elite)?\W*Chap\s*(\d+)-(\d+)");
            if (m.Success)
            {
                int ch = int.Parse(m.Groups[2].Value), st = int.Parse(m.Groups[3].Value);
                var c = Array.Find(AuthenticGameDataManager.StoryQuests.chapters, x => x.chapterNum == ch);
                if (c != null) return ("stage", "", 1, c.id, Mathf.Min(c.totalStages, m.Groups[1].Success ? c.normalCount + st : st));
            }
            m = Regex.Match(t, @"^Talk to\s*(.+)$", RegexOptions.IgnoreCase);
            if (!m.Success) m = Regex.Match(t, @"^attend (.+?) Take a chat", RegexOptions.IgnoreCase);
            if (m.Success) return ("talk", m.Groups[1].Value.Trim(), 1, 0, 0);
            int need = 1;
            foreach (Match d in Number.Matches(t)) need = int.Parse(d.Value);
            if (l.Contains("members of")) return ("fight", "Santalune Gym", need, 0, 0);
            m = Regex.Match(t, @"^(?:Play against|Fight with|Pass)\s+(.+)$", RegexOptions.IgnoreCase);
            if (m.Success) return ("fight", m.Groups[1].Value.Trim(), 1, 0, 0);
            string key =
                l.Contains("mount") ? (l.Contains("lv.") ? "mountlv" : "mount") : l.Contains("fusion") ? "starup" : l.Contains("evolution") ? "evolve" :
                l.Contains("safari") || l.Contains("outdoor") || l.Contains("fairy land") ? "safari" : l.Contains("lair") ? "mode:Lair Hunting" : l.Contains("title") ? "title" :
                l.Contains("friend") ? "friend" : l.Contains("combat challenge") || l.Contains("arena") ? "arena" : l.Contains("maneki") ? "cat" :
                l.Contains("gym") ? (l.Contains("upgrade") ? "gymskill" : "gymwin") : l.Contains("accessory") ? "accessory" : l.Contains("lucky draw") ? "capsule" :
                l.Contains("elite level") ? "elite" : l.Contains("master level") ? "master" : l.Contains("any level") ? "stage" : l.Contains("skill") ? "skillup" :
                l.Contains("monster league") ? "duel" : l.Contains("crystal") ? "mode:Collect Crystals" : l.Contains("mopping") ? "sweep" : l.Contains("sky pillar") || l.Contains("battle tower") ? "tower" :
                l.Contains("team dungeon") ? "teamdungeon" : l.Contains("statue") ? "statue" : l.Contains("bait") ? "fish" : "stage";
            return ("count", key, need, 0, 0);
        }

        public static (int have, int need) Progress(StoryQuestDto q)
        {
            var g = Parse(q);
            switch (g.kind)
            {
                case "stage": return (GameProgress.Stars(g.a, g.b) > 0 ? 1 : 0, 1);
                case "talk": return (Mathf.Min(1, GameProgress.Total("talk:" + g.arg)), 1);
                case "fight": return (Mathf.Min(g.need, GameProgress.Total("beat:" + g.arg)), g.need);
            }
            bool daily = q.questType == "Daily" || q.questType == "Loop";
            int have = g.arg == "title" ? (P.equippedTitleId > 0 ? 1 : 0) : g.arg == "gymskill" ? BestGym() : daily ? GameProgress.Today(g.arg) : GameProgress.Total(g.arg);
            return (Mathf.Min(have, g.need), g.need);
        }

        private static int BestGym()
        {
            int b = 0;
            foreach (var s in AuthenticGameDataManager.Menu.gymSkills ?? new GymSkillCfgDto[0]) b = Mathf.Max(b, GameProgress.Total("gymskill:" + s.id));
            return b;
        }

        public static (int have, int need) Progress(AchievementDto a)
        {
            var nums = new List<int>();
            foreach (Match d in Number.Matches(Clean(a.desc))) nums.Add(int.Parse(d.Value));
            int last = nums.Count > 0 ? nums[nums.Count - 1] : 1, first = nums.Count > 0 ? nums[0] : 1;
            int T(string k) => GameProgress.Total(k);
            int Mons(Func<OwnedMonsterSlot, bool> f) => P.team.FindAll(x => f(x)).Count + P.storage.FindAll(x => f(x)).Count;
            (int, int) R(int have, int need) => (Mathf.Min(have, Mathf.Max(1, need)), Mathf.Max(1, need));
            switch (a.subClass)
            {
                case "Trainer Path":
                case "Unlock Event":
                case "Level Up":
                case "Top Level":
                    var lv = Number.Match(a.progress ?? "");
                    return R(P.level, lv.Success ? int.Parse(lv.Value) : last);
                case "Love Comes": case "Friendship": case "Intimate": case "Real Friend": return R(Mons(x => MonStats.BondLevel(x) >= last), first);
                case "Fusion": case "Fusion Master": return R(Mons(x => x.stars >= last), first);
                case "Book Master": return R(P.ownedPetIds.Count, last);
                case "Flash Monster": return R(Mons(x => PokedexTable.RarityRank(x.rarity) >= 5), last);
                case "Power Up":
                    var pw = Number.Match(a.progress ?? "");
                    return R(P.ComputeTotalCombatPower(), pw.Success && int.TryParse(pw.Value, out int v) ? v : 1000000);
                case "Raise Mount": return R(T("mountlv"), last);
                case "Ordinary Dungeon": case "Upgrade": return R(GameProgress.StarSum(false), last);
                case "Elite Dungeon": case "Elite Upgrade": return R(GameProgress.StarSum(true), last);
                case "Battle Count": return R(T("battle"), last);
                case "Monster League": return R(T("duel"), Once(a, last));
                case "Fated Enemy": return R(T("duelwin"), last);
                case "Sign-in": return R(T("signin"), last);
                case "World BOSS": return R(T("boss1:World BOSS"), LastOfProgress(a));
                case "Monster Riot": return R(T("boss1:Riot"), LastOfProgress(a));
                case "Gym Challenge": return R(T(Clean(a.desc).Contains("Master") ? "gymmaster" : "gymwin"), last);
                case "Explore": return R(T("expedition"), last);
                case "Gym Skill":
                    int n = 0;
                    foreach (var g in AuthenticGameDataManager.Menu.gymSkills ?? new GymSkillCfgDto[0]) if (T("gymskill:" + g.id) >= last) n++;
                    return R(n, first);
                case "Biography": return R(P.ownedPetIds.Count, last);
                case "Ancient Relic": return R(T("floor:Ancient Relic"), last);
                case "Designate Costume": return R(0, 1);
                case "Costume Amount": return R(Mathf.Max(1, T("costume")), last);
                case "Friends number": return R(T("friend"), last);
                case "Friends VIT": return R(T("vit"), Once(a, last));
                case "Servers EXVS Rank": return R(T("cross:" + first), 1);
                case "Normal fish": return R(T("fish:0"), first);
                case "Fine fish": return R(T("fish:1"), first);
                case "Unusual fish": return R(T("fish:2"), first);
                case "Rare fish": return R(T("fish:3"), first);
                case "Fishing level": return R(FishLevel(T("fishexp")), last);
                default: return R(0, 1);
            }
        }

        private static int Once(AchievementDto a, int n) => Clean(a.desc).Contains("once") ? 1 : n;
        private static int LastOfProgress(AchievementDto a)
        {
            int n = 1;
            foreach (Match d in Number.Matches(a.progress ?? "")) n = int.Parse(d.Value);
            return n;
        }

        public static int FishLevel(int exp) => Mathf.Min(150, 1 + Mathf.FloorToInt(Mathf.Sqrt(exp / 6f)));
    }
}
