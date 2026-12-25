using System;
using System.Collections.Generic;
using PokeMaster.Data;
using UnityEngine;

namespace PokeMaster.Battle
{
    /// <summary>A trainer run by the computer. There is no live opponent matching on the server, so these stand in.</summary>
    public class RivalTrainer
    {
        public string name, icon;
        public int level, power;
        public List<OwnedMonsterSlot> team = new List<OwnedMonsterSlot>();
    }

    /// <summary>Puts together who is met where, and how strong they are.</summary>
    public static class Encounters
    {
        private static PlayerSessionState P => AuthenticGameDataManager.Player;
        private static readonly Dictionary<int, List<PokedexMon>> _tiers = new Dictionary<int, List<PokedexMon>>();

        /// <summary>Species by strength: 0 = common wild ones … 4 = overlords.</summary>
        public static List<PokedexMon> Tier(int t)
        {
            t = Mathf.Clamp(t, 0, 4);
            if (_tiers.TryGetValue(t, out var l)) return l;
            l = new List<PokedexMon>();
            foreach (var m in PokedexTable.All)
            {
                int r = PokedexTable.RarityRank(m.rarity);
                int at = r <= 1 ? 0 : r == 2 ? 1 : r == 3 ? 2 : r <= 6 ? 3 : 4;
                if (at == t && AuthenticGameDataManager.GetPetSkillSet(m.petId)?.moves?.Length > 0) l.Add(m);
            }
            return _tiers[t] = l;
        }

        private static OwnedMonsterSlot Pick(System.Random r, int tier, int level, int stars)
        {
            var l = Tier(tier);
            var m = PokedexTable.Make(l[r.Next(l.Count)], Mathf.Max(1, level), Mathf.Clamp(stars, 0, 12));
            m.natureId = 0;
            return m;
        }

        /// <summary>The player's fighters: the first three, each helped by the Pokémon standing behind it.</summary>
        public static List<BattleUnit> MyTeam(int max = 3)
        {
            var l = new List<BattleUnit>();
            for (int i = 0; i < Mathf.Min(max, P.team.Count); i++) l.Add(BattleUnit.From(P.team[i], true, i + 3 < P.team.Count ? P.team[i + 3] : null));
            return l;
        }

        public static int MyPower()
        {
            int n = 0;
            for (int i = 0; i < P.team.Count; i++) n += i < 3 ? MonStats.Power(P.team[i]) : MonStats.Power(P.team[i]) / 5;
            return n;
        }

        public static int PowerOf(List<OwnedMonsterSlot> l)
        {
            int n = 0;
            foreach (var m in l) n += MonStats.Power(m, false);
            return n;
        }

        #region Story stages

        public static string Kind(StoryChapterDto c, int stage) => stage <= c.normalCount ? "Normal" : stage <= c.normalCount + c.eliteCount ? "Elite" : "Master";

        public static int StageLevel(StoryChapterDto c, int stage)
        {
            string k = Kind(c, stage);
            int first = k == "Normal" ? 0 : k == "Elite" ? c.normalCount : c.normalCount + c.eliteCount;
            int of = k == "Normal" ? c.normalCount : k == "Elite" ? c.eliteCount : c.masterCount;
            float part = (stage - first) / (float)Mathf.Max(1, of);
            return Mathf.RoundToInt(4 + (c.chapterNum - 1) * 4 + part * 4 + (k == "Elite" ? 5 : k == "Master" ? 11 : 0));
        }

        /// <summary>The same stage always has the same enemies.</summary>
        public static List<List<OwnedMonsterSlot>> Stage(StoryChapterDto c, int stage)
        {
            var r = new System.Random(c.id * 1000 + stage);
            string k = Kind(c, stage);
            int lv = StageLevel(c, stage), stars = c.chapterNum / 3 + (k == "Elite" ? 1 : k == "Master" ? 2 : 0);
            int tier = Mathf.Min(3, c.chapterNum / 8 + (k == "Normal" ? 0 : k == "Elite" ? 1 : 2));
            int waves = k == "Normal" ? 2 : 3;
            var all = new List<List<OwnedMonsterSlot>>();
            for (int w = 0; w < waves; w++)
            {
                var one = new List<OwnedMonsterSlot>();
                bool last = w == waves - 1;
                for (int i = 0; i < (last || w > 0 ? 3 : 2); i++) one.Add(Pick(r, last && i == 0 ? tier + 1 : tier, lv - (waves - 1 - w), stars));
                all.Add(one);
            }
            return all;
        }

        public static BattleSetup StageBattle(StoryChapterDto c, int stage)
        {
            var s = new BattleSetup { title = $"{c.name}  {stage}", mine = MyTeam(), field = 1 + c.chapterNum % 8, roundLimit = 40 };
            foreach (var w in Stage(c, stage)) s.waves.Add(Units(w));
            return s;
        }

        #endregion

        public static List<BattleUnit> Units(List<OwnedMonsterSlot> l)
        {
            var u = new List<BattleUnit>();
            foreach (var m in l) u.Add(BattleUnit.From(m, false));
            return u;
        }

        /// <summary>Waves whose strength follows a wanted power; used by trials, towers and expeditions.</summary>
        public static BattleSetup Waves(string title, int seed, int power, int waves, int tier, int field)
        {
            var r = new System.Random(seed);
            // Several groups in a row wear a team down; 0.8 makes the stated power a fair fight
            power = power * 4 / 5;
            var s = new BattleSetup { title = title, mine = MyTeam(), field = field, roundLimit = 20 + 10 * waves };
            for (int w = 0; w < waves; w++) s.waves.Add(Units(TeamOf(r, (int)(power * (0.75f + 0.25f * (w + 1) / waves)), tier, 3)));
            return s;
        }

        /// <summary>Finds levels and stars that make three Pokémon add up to about the wanted power.</summary>
        public static List<OwnedMonsterSlot> TeamOf(System.Random r, int power, int tier, int count)
        {
            var l = new List<OwnedMonsterSlot>();
            for (int i = 0; i < count; i++)
            {
                var m = Pick(r, tier, 1, 0);
                int lo = 1, hi = 220;
                while (lo < hi)
                {
                    int mid = (lo + hi) / 2;
                    m.level = mid;
                    m.stars = Mathf.Min(12, mid / 10);
                    if (MonStats.Power(m, false) * count >= power) hi = mid; else lo = mid + 1;
                }
                m.level = lo;
                m.stars = Mathf.Min(12, lo / 10);
                l.Add(m);
            }
            return l;
        }

        public static BattleSetup Boss(string title, PokedexMon mon, int power, int rounds, float hpTimes, int field)
        {
            var m = PokedexTable.Make(mon, 1, 0);
            m.natureId = 0;
            power = power * 9 / 10;
            int lo = 1, hi = 220;
            while (lo < hi)
            {
                int mid = (lo + hi) / 2;
                m.level = mid;
                m.stars = Mathf.Min(12, mid / 10);
                if (MonStats.Power(m, false) * 3 >= power) hi = mid; else lo = mid + 1;
            }
            m.level = lo;
            var u = BattleUnit.From(m, false);
            u.MakeBoss(hpTimes, 1.35f);
            return new BattleSetup { title = title, mine = MyTeam(), waves = new List<List<BattleUnit>> { new List<BattleUnit> { u } }, roundLimit = rounds, field = field };
        }

        #region Computer trainers

        private static readonly string[] First = { "Brock", "Misty", "Gary", "Serena", "Clemont", "Bonnie", "Iris", "Cilan", "Dawn", "May", "Max", "Tracey", "Lana", "Kiawe", "Mallow", "Sophocles", "Goh", "Chloe", "Leon", "Raihan", "Nessa", "Bea", "Marnie", "Hop", "Paul", "Barry", "Zoey", "Drew", "Harley", "Conway" };

        /// <summary>Always the same trainer for the same number; its strength is set by the caller.</summary>
        public static RivalTrainer Rival(int seed, int power, int tier = -1)
        {
            var r = new System.Random(seed * 7919 + 13);
            if (tier < 0) tier = power < 120000 ? 1 : power < 260000 ? 2 : 3;
            var t = new RivalTrainer { name = First[Mathf.Abs(seed) % First.Length], team = TeamOf(r, power, tier, 3) };
            t.power = PowerOf(t.team);
            t.level = Mathf.Min(120, t.team[0].level);
            t.icon = t.team[0].iconKey;
            return t;
        }

        public static BattleSetup Duel(RivalTrainer t, string title, int field = 0)
        {
            return new BattleSetup { title = title, rival = t.name, rivalPower = t.power, rivalIcon = t.icon, mine = MyTeam(), waves = new List<List<BattleUnit>> { Units(t.team) }, roundLimit = 20, field = field, fast = true };
        }

        /// <summary>Trainers to befriend and compare with while no server is connected.</summary>
        public static List<LiveLeaderboardEntryDto> Neighbours()
        {
            var l = new List<LiveLeaderboardEntryDto>();
            for (int i = 0; i < 14; i++)
            {
                var t = Rival(500 + i, 90000 + (13 - i) * (13 - i) * 2600, -1);
                l.Add(new LiveLeaderboardEntryDto { rank = i + 1, trainerName = t.name, level = t.level, vipLevel = i % 5, combatPower = t.power, guildName = i % 3 == 0 ? P.guildName : "Computer trainer", signaturePokemon = t.team[0].name });
            }
            l.Sort((a, b) => b.combatPower.CompareTo(a.combatPower));
            for (int i = 0; i < l.Count; i++) l[i].rank = i + 1;
            return l;
        }

        #endregion
    }
}
