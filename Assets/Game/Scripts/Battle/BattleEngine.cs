using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using PokeMaster.Data;
using UnityEngine;

namespace PokeMaster.Battle
{
    public enum Fx { Stun, Freeze, Sleep, Paralyze, Confuse, Burn, Poison, Bleed, Taunt, Guard, Shield, Stat, Heal, Absorb, Rage }
    public enum Aim { Enemy, Self, Allies }

    public class MoveFx
    {
        public Fx kind;
        public Aim aim;
        public int stat;          // for Fx.Stat: 1..5 as in MonStats, 6 = crit
        public float value;       // share, 0.2 = 20 %
        public int chance = 100;
        public int rounds = 2;
    }

    /// <summary>One move, read out of the game's own move table including its written description.</summary>
    public class BattleMove
    {
        public string name, element, icon, desc;
        public int power, cd, level, wait;
        public bool physical = true, special, group, ultimate, critical;
        public readonly List<MoveFx> fx = new List<MoveFx>();
        public bool Attacks => power > 0;

        private static readonly Regex Tag = new Regex("<[^>]*>");
        private static readonly Dictionary<PetMoveSlotDto, BattleMove> Cache = new Dictionary<PetMoveSlotDto, BattleMove>();

        public static BattleMove Read(PetMoveSlotDto m, int level)
        {
            if (!Cache.TryGetValue(m, out var src)) Cache[m] = src = Parse(m);
            var c = (BattleMove)src.MemberwiseClone();
            c.level = level;
            c.wait = 0;
            return c;
        }

        public static string CleanText(string s) => Regex.Replace(Tag.Replace(s ?? "", " "), @"\s+", " ").Trim();

        private static BattleMove Parse(PetMoveSlotDto m)
        {
            string t = CleanText(m.desc), l = t.ToLowerInvariant();
            var mv = new BattleMove { name = m.name, element = m.element, icon = m.iconKey, desc = t, power = Mathf.Clamp(m.power, 0, 300), ultimate = m.skillType == "EUnique" };
            bool sp = Regex.IsMatch(l, @"sp\.?\s*a(tk|tt)"), ph = Regex.IsMatch(l, @"(?<!s)p\.?\s*a(tk|tt)|physical");
            mv.special = sp;
            mv.physical = ph || !sp;
            mv.group = Regex.IsMatch(l, @"range\s*[:：]\s*(group|all|aoe)|all (the )?enem|all enemy");
            mv.critical = Regex.IsMatch(l, @"high\w*\s*(chance[^.]*)?crit");
            var cd = Regex.Match(l, @"cd\s*[:：]?\s*(\d+)");
            mv.cd = cd.Success ? Mathf.Clamp(int.Parse(cd.Groups[1].Value), 1, 6) : mv.power == 0 && !mv.ultimate ? 3 : 0;
            string body = Regex.Replace(l, @"(skill\s*)?cd\s*[:：]?\s*\d+\s*(rounds?|turns?)?(\(s\))?", " ");
            body = Regex.Replace(body, @"range\s*[:：].*$", " ");
            ReadFx(body, mv.power > 0, mv.group, mv.fx);
            // A support move without readable numbers still does what its wording promises
            if (mv.power == 0 && mv.fx.Count == 0)
            {
                bool heal = Regex.IsMatch(body, "heal|recover|restor|regenerat");
                mv.fx.Add(heal ? new MoveFx { kind = Fx.Heal, aim = mv.group ? Aim.Allies : Aim.Self, value = 0.3f }
                    : new MoveFx { kind = Fx.Stat, aim = Aim.Self, stat = sp ? 3 : 1, value = 0.25f, rounds = 3 });
            }
            return mv;
        }

        private static readonly (string pattern, Fx fx, int chance)[] Bad =
        {
            ("stun", Fx.Stun, 60), ("fre+z|frozen", Fx.Freeze, 60), ("sleep|hypnoti", Fx.Sleep, 60), ("paraly|palsy", Fx.Paralyze, 70), ("confus", Fx.Confuse, 60),
            ("burn|ignit", Fx.Burn, 100), ("poison(?!\\s*-?\\s*type)", Fx.Poison, 100), ("bleed", Fx.Bleed, 100), ("taunt", Fx.Taunt, 100)
        };
        private static readonly (string pattern, int[] stats)[] StatWords =
        {
            (@"(?<!s)p\s*[&＆]\s*sp?\.?\s*a(tk|tt)|physical and sp|attack and sp", new[] { 1, 3 }), (@"sp\.?\s*a(tk|tt)", new[] { 3 }), (@"(?<!s)p\.?\s*a(tk|tt)|physical attack", new[] { 1 }),
            (@"sp?\.\s*def|spdef", new[] { 4 }), (@"(?<!s)p\.?\s*def", new[] { 2 }), (@"(?<![ps]\.?\s?)(?<!p)def(ense)?\b", new[] { 2, 4 }), (@"\bspe?e?d\b", new[] { 5 }), (@"crit", new[] { 6 })
        };

        /// <summary>Goes through the description clause by clause.</summary>
        public static void ReadFx(string l, bool attack, bool group, List<MoveFx> to)
        {
            int rounds = 2;
            var rd = Regex.Match(l, @"(\d+)\s*(more )?(round|turn)");
            if (rd.Success) rounds = Mathf.Clamp(int.Parse(rd.Groups[1].Value), 1, 5);
            string last = "";
            foreach (string part in Regex.Split(l, @"(?<!\b(?:p|sp|s))\.(?!\d)|[;,]|\band (?=has|have|reduce|increase|decrease|recover|stun|with)"))
            {
                string c = part.Trim();
                if (c.Length < 4) continue;
                bool immune = c.Contains("immun"), when = Regex.IsMatch(c, @"\bif\b|\bwhen|already|targets? (that|under|with)|remov|dispel|ignor|cannot be|can't be");
                var pct = Regex.Match(c, @"(\d+(?:\.\d+)?)\s*%");
                float v = pct.Success ? float.Parse(pct.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture) / 100f : 0f;
                Aim who = Regex.IsMatch(c, @"\ball(y|ies|ied)\b|team|\bour\b|members") ? Aim.Allies : Regex.IsMatch(c, @"\bown\b|\bself\b|user|itself") ? Aim.Self : Regex.IsMatch(c, @"enem|target|opponent") ? Aim.Enemy : (Aim)(-1);

                if (immune)
                {
                    if (!attack || who != Aim.Enemy) Add(to, new MoveFx { kind = Fx.Guard, aim = who == Aim.Allies ? Aim.Allies : Aim.Self, rounds = rounds });
                    continue;
                }
                if (!when)
                    foreach (var b in Bad)
                    {
                        var hit = Regex.Match(c, b.pattern);
                        if (!hit.Success) continue;
                        var ch = Regex.Match(c.Substring(0, hit.Index), @"(\d+)\s*%");
                        Add(to, new MoveFx { kind = b.fx, aim = Aim.Enemy, chance = ch.Success ? Mathf.Clamp(int.Parse(ch.Groups[1].Value), 5, 100) : b.chance, rounds = b.fx >= Fx.Burn ? Mathf.Max(2, rounds) : Mathf.Min(2, rounds) });
                    }
                if (c.Contains("shield") && !when && Regex.IsMatch(c, "receiv|gain|grant|get|creat|add|give|provid")) Add(to, new MoveFx { kind = Fx.Shield, aim = who == Aim.Allies ? Aim.Allies : Aim.Self, value = Mathf.Clamp(v > 0f ? v : 0.2f, 0.1f, 0.4f), rounds = Mathf.Max(2, rounds) });
                if (Regex.IsMatch(c, "recover|heal|restor|absorb|drain|regenerat") && !Regex.IsMatch(c, "prevent|cannot|can not|unable|reduc|rage|fury|effect") && !when)
                    Add(to, attack ? new MoveFx { kind = Fx.Absorb, aim = Aim.Self, value = Mathf.Clamp(v > 0f ? v : 0.3f, 0.05f, 1f) }
                        : new MoveFx { kind = Fx.Heal, aim = who == Aim.Allies || group ? Aim.Allies : Aim.Self, value = Mathf.Clamp(v > 0f ? v : 0.3f, 0.1f, 0.6f) });
                if (Regex.IsMatch(c, @"\brage|fury") && v > 0f && Regex.IsMatch(c, "increas|gain|recover|restor|get") && !when) Add(to, new MoveFx { kind = Fx.Rage, aim = who == Aim.Allies ? Aim.Allies : Aim.Self, value = Mathf.Min(0.5f, v) });

                bool up = Regex.IsMatch(c, "increas|raise|boost|improv"), down = Regex.IsMatch(c, "reduc|decreas|lower|weaken");
                if (!up && !down && v > 0f && last != "") { up = last == "up"; down = !up; }
                if (up || down) last = up ? "up" : "down";
                if (when || (!up && !down)) continue;
                if (v <= 0f) { if (attack) continue; v = 0.25f; }
                if (Regex.IsMatch(c, @"damage|skill power") && !Regex.IsMatch(c, "crit")) continue;
                Aim aim = who != (Aim)(-1) ? who : up ? (group && !attack ? Aim.Allies : Aim.Self) : Aim.Enemy;
                if (up && aim == Aim.Enemy) aim = Aim.Self;
                if (down && aim == Aim.Allies) aim = Aim.Enemy;
                string rest = c;
                foreach (var (p, stats) in StatWords)
                {
                    if (!Regex.IsMatch(rest, p)) continue;
                    rest = Regex.Replace(rest, p, " ");
                    foreach (int s in stats) Add(to, new MoveFx { kind = Fx.Stat, stat = s, aim = aim, value = Mathf.Clamp(v, 0.03f, 0.6f) * (up ? 1f : -1f), rounds = Mathf.Max(2, rounds) });
                }
            }
        }

        private static void Add(List<MoveFx> to, MoveFx f)
        {
            if (to.Count < 8 && !to.Exists(x => x.kind == f.kind && x.stat == f.stat && x.aim == f.aim)) to.Add(f);
        }
    }

    public class Status
    {
        public Fx kind;
        public int stat, rounds;
        public float value;
        public bool Good => kind == Fx.Guard || kind == Fx.Shield || (kind == Fx.Stat && value > 0f);
    }

    public class BattleUnit
    {
        public OwnedMonsterSlot mon;
        public string name, icon, modelKey, rarity, owner = "";
        public string[] elements = new string[0];
        public int level, side, slot, rage;
        public int[] stats = new int[6];
        public long maxHp, hp, dealt, healed;
        public float size = 1f;
        public bool boss, ai;
        public readonly List<BattleMove> moves = new List<BattleMove>();
        public readonly List<Status> status = new List<Status>();
        public readonly List<string> passives = new List<string>();
        public bool acted;
        public bool Alive => hp > 0;
        public bool Has(Fx k) => status.Exists(s => s.kind == k);
        public bool Held => Has(Fx.Stun) || Has(Fx.Freeze) || Has(Fx.Sleep);

        public float Stat(int i)
        {
            float m = 1f;
            foreach (var s in status) if (s.kind == Fx.Stat && s.stat == i) m += s.value;
            if (i == 5 && Has(Fx.Paralyze)) m -= 0.3f;
            return stats[i] * Mathf.Clamp(m, 0.3f, 3f);
        }

        public float CritChance
        {
            get
            {
                float c = 0.08f;
                foreach (var s in status) if (s.kind == Fx.Stat && s.stat == 6) c += s.value;
                return Mathf.Clamp(c, 0f, 0.8f);
            }
        }

        public static BattleUnit From(OwnedMonsterSlot m, bool trainer, OwnedMonsterSlot support = null)
        {
            var dex = PokedexTable.Get(m.petId);
            var u = new BattleUnit { mon = m, name = m.name, icon = m.iconKey, level = m.level, rarity = m.rarity, modelKey = dex?.modelKey, elements = dex?.elements ?? new string[0], stats = MonStats.Of(m, trainer) };
            if (support != null)
            {
                var s = MonStats.Of(support, trainer);
                for (int i = 0; i < 5; i++) u.stats[i] += s[i] / 5;
            }
            var set = AuthenticGameDataManager.GetPetSkillSet(m.petId);
            for (int i = 0; set?.moves != null && i < set.moves.Length; i++)
            {
                var mv = set.moves[i];
                if (mv == null) continue;
                bool active = mv.skillType == "EInitiative" || mv.skillType == "EUnique";
                if (active && u.moves.Count < 4) u.moves.Add(BattleMove.Read(mv, i < (m.moveLv?.Length ?? 0) ? m.moveLv[i] : 0));
                else if (!active) u.passives.Add(mv.desc);
            }
            // Someone always has to be able to hit
            if (!u.moves.Exists(x => x.Attacks && !x.ultimate && x.cd == 0))
            {
                var basic = u.moves.Find(x => x.Attacks && !x.ultimate);
                if (basic != null) basic.cd = 0;
                else u.moves.Insert(0, new BattleMove { name = "Tackle", element = "ENormal", icon = m.iconKey, power = 50, desc = "Deals Normal-type P.ATK damage." });
            }
            u.maxHp = u.hp = (long)(u.stats[0] * 2.2f);
            u.rage = 25;
            return u;
        }

        public void MakeBoss(float hpTimes, float atkTimes)
        {
            boss = true;
            size = 1.9f;
            maxHp = hp = (long)(maxHp * (double)hpTimes);
            for (int i = 1; i < 5; i++) stats[i] = (int)(stats[i] * atkTimes);
        }
    }

    public enum Ev { Round, Turn, Cast, Hit, Miss, Heal, Shield, Status, Tick, Skip, Faint, Wave, End }

    public class BattleEvent
    {
        public Ev type;
        public BattleUnit who, by;
        public BattleMove move;
        public long amount, hp;
        public bool crit;
        public float type_ = 1f;
        public Status status;
        public string text;
    }

    public class BattleSetup
    {
        public string title = "", rival = "", rivalIcon;
        public int rivalPower;
        public List<BattleUnit> mine = new List<BattleUnit>();
        public List<List<BattleUnit>> waves = new List<List<BattleUnit>>();
        public int roundLimit = 30, field;
        public bool bossRun;      // counts the damage; running out of rounds is a normal end
        public bool fast;         // opponent is another trainer: show both names
    }

    /// <summary>Rules of a battle. Knows nothing about pictures; the window plays the events it reports.</summary>
    public class BattleEngine
    {
        public readonly BattleSetup setup;
        public readonly List<BattleUnit> mine, foes = new List<BattleUnit>();
        public int round, wave;
        public bool over, win;
        private readonly System.Random _rng;

        public BattleEngine(BattleSetup s, int seed = 0)
        {
            setup = s;
            mine = s.mine;
            _rng = seed == 0 ? new System.Random() : new System.Random(seed);
            for (int i = 0; i < mine.Count; i++) { mine[i].side = 0; mine[i].slot = i; }
        }

        #region Types

        private static readonly string[] Order = { "ENormal", "EFire", "EWater", "EElectric", "EGrass", "EIce", "EFight", "EPoison", "EOverground", "EFly", "ESuperPower", "EInsect", "ERock", "EGhost", "EDragon", "EEvil", "ESteel", "ESprite" };
        // Rows attack, columns defend: 2 = double, h = half, 0 = nothing
        private static readonly string[] Chart =
        {
            "111111111111h011h1", "1hh122111112h1h121", "12h1h111211121h111", "112hh111021111h111", "1h21h11h2h1h21h1h1", "1hh12h1122111121h1", "2111121h1hhh20122h", "1111211hh111hh1102", "1212h112101h211121",
            "111h21211112h111h1", "1111112211h11110h1", "1h1121hh1h211h12hh", "121112h1h2121111h1", "011111111121121h11", "1111111111111121h0", "111111h11121121h1h", "1hhh121111112111h2", "1h11112h11111122h1"
        };

        public static float TypeFactor(string attack, string[] defend)
        {
            int a = Array.IndexOf(Order, attack);
            if (a < 0 || defend == null) return 1f;
            float f = 1f;
            foreach (var d in defend)
            {
                int j = Array.IndexOf(Order, d != null && d.StartsWith("E") ? d : "E" + d);
                if (j < 0 || j >= Chart[a].Length) continue;
                char c = Chart[a][j];
                f *= c == '2' ? 1.6f : c == 'h' ? 0.6f : c == '0' ? 0.25f : 1f;
            }
            return f;
        }

        public static bool ChartOk => Chart.Length == 18 && Array.TrueForAll(Chart, r => r.Length == 18);

        #endregion

        #region Flow

        public IEnumerable<BattleUnit> All { get { foreach (var u in mine) yield return u; foreach (var u in foes) yield return u; } }
        private List<BattleUnit> Living(int side) => (side == 0 ? mine : foes).FindAll(u => u.Alive);

        public void Begin(List<BattleEvent> ev)
        {
            foreach (var u in mine) Passives(u, mine);
            SpawnWave(ev);
        }

        private void SpawnWave(List<BattleEvent> ev)
        {
            foes.Clear();
            foes.AddRange(setup.waves[wave]);
            for (int i = 0; i < foes.Count; i++) { foes[i].side = 1; foes[i].slot = i; foes[i].ai = true; }
            foreach (var u in foes) Passives(u, foes);
            foreach (var u in All) u.acted = false;
            ev.Add(new BattleEvent { type = Ev.Wave, amount = wave + 1 });
            NewRound(ev);
        }

        private void Passives(BattleUnit u, List<BattleUnit> team)
        {
            foreach (string d in u.passives)
            {
                var list = new List<MoveFx>();
                BattleMove.ReadFx(BattleMove.CleanText(d).ToLowerInvariant(), false, false, list);
                foreach (var f in list)
                    if (f.kind == Fx.Stat && f.value > 0f)
                        foreach (var t in f.aim == Aim.Allies ? team : new List<BattleUnit> { u })
                            t.status.Add(new Status { kind = Fx.Stat, stat = f.stat, value = Mathf.Min(0.15f, f.value), rounds = 999 });
            }
        }

        private void NewRound(List<BattleEvent> ev)
        {
            round++;
            foreach (var u in All) u.acted = false;
            ev.Add(new BattleEvent { type = Ev.Round, amount = round });
        }

        private BattleUnit Fastest()
        {
            BattleUnit best = null;
            foreach (var u in All)
                if (u.Alive && !u.acted && (best == null || u.Stat(5) > best.Stat(5))) best = u;
            return best;
        }

        /// <summary>Who still acts this round and who follows in the next one.</summary>
        public List<BattleUnit> Queue()
        {
            var now = new List<BattleUnit>(); var next = new List<BattleUnit>();
            foreach (var u in All) if (u.Alive) { if (!u.acted) now.Add(u); next.Add(u); }
            Comparison<BattleUnit> by = (a, b) => b.Stat(5).CompareTo(a.Stat(5));
            now.Sort(by); next.Sort(by);
            now.AddRange(next);
            return now;
        }

        /// <summary>Next Pokémon that may act; null when its turn was lost (see the events) or the battle is over.</summary>
        public BattleUnit Next(List<BattleEvent> ev)
        {
            if (over) return null;
            var u = Fastest();
            if (u == null)
            {
                if (round >= setup.roundLimit) { Finish(setup.bossRun || Share(mine) > Share(foes) && setup.fast, ev); return null; }
                NewRound(ev);
                u = Fastest();
            }
            u.acted = true;
            ev.Add(new BattleEvent { type = Ev.Turn, who = u });
            foreach (var m in u.moves) if (m.wait > 0) m.wait--;
            bool held = u.Held, numb = u.Has(Fx.Paralyze) && Roll(35);
            foreach (var s in u.status.ToArray())
            {
                if (s.kind == Fx.Burn || s.kind == Fx.Poison || s.kind == Fx.Bleed)
                {
                    long d = Math.Max(1, (long)(u.maxHp * (u.boss ? 0.004 : s.kind == Fx.Bleed ? 0.04 : 0.06)));
                    u.hp = Math.Max(0, u.hp - d);
                    if (u.side == 1) Credit(d);
                    ev.Add(new BattleEvent { type = Ev.Tick, who = u, status = s, amount = d, hp = u.hp });
                }
                if (--s.rounds <= 0) { u.status.Remove(s); ev.Add(new BattleEvent { type = Ev.Status, who = u }); }
                if (!u.Alive) { Fall(new List<BattleUnit> { u }, ev); return null; }
            }
            if (held || numb)
            {
                ev.Add(new BattleEvent { type = Ev.Skip, who = u, text = held ? "cannot move" : "is paralysed" });
                return null;
            }
            return u;
        }

        private static float Share(List<BattleUnit> l)
        {
            double a = 0, b = 0;
            foreach (var u in l) { a += u.hp; b += u.maxHp; }
            return b <= 0 ? 0f : (float)(a / b);
        }

        private void Credit(long d) { TickDamage += d; }
        public long TickDamage { get; private set; }
        public long Damage(int side) { long n = side == 0 ? TickDamage : 0; foreach (var u in side == 0 ? mine : foes) n += u.dealt; return n; }
        private bool Roll(int pct) => _rng.Next(100) < pct;

        private void Fall(List<BattleUnit> gone, List<BattleEvent> ev)
        {
            foreach (var u in gone)
            {
                u.status.Clear();
                ev.Add(new BattleEvent { type = Ev.Faint, who = u });
            }
            if (Living(0).Count == 0) { Finish(setup.bossRun, ev); return; }
            if (Living(1).Count > 0) return;
            if (wave + 1 >= setup.waves.Count) { Finish(true, ev); return; }
            wave++;
            foreach (var m in Living(0))
            {
                m.status.RemoveAll(s => !s.Good);
                Heal(m, m, m.maxHp / 5, ev);
            }
            SpawnWave(ev);
        }

        private void Finish(bool won, List<BattleEvent> ev)
        {
            if (over) return;
            over = true;
            win = won;
            ev.Add(new BattleEvent { type = Ev.End });
        }

        public void GiveUp(List<BattleEvent> ev) => Finish(setup.bossRun, ev);

        /// <summary>Stars of a won stage: win, at most one loss, no loss, quick.</summary>
        public int Stars
        {
            get
            {
                if (!win) return 0;
                int lost = mine.FindAll(u => !u.Alive).Count;
                return 1 + (lost <= 1 ? 1 : 0) + (lost == 0 ? 1 : 0) + (round <= 5 * setup.waves.Count ? 1 : 0);
            }
        }

        #endregion

        #region Acting

        public static bool Ready(BattleUnit u, BattleMove m) => m.wait <= 0 && (!m.ultimate || u.rage >= 100);

        public List<BattleUnit> Targets(BattleUnit u, BattleMove m)
        {
            var foe = Living(1 - u.side);
            var taunt = foe.FindAll(x => x.Has(Fx.Taunt));
            return !m.group && taunt.Count > 0 ? taunt : foe;
        }

        private double Expect(BattleUnit u, BattleMove m, BattleUnit t)
        {
            double Side(int atk, int def) { double a = u.Stat(atk), d = t.Stat(def); return a * a / (a + d); }
            double dmg = m.physical && m.special ? (Side(1, 2) + Side(3, 4)) / 2 : m.special ? Side(3, 4) : Side(1, 2);
            dmg *= m.power / 100.0 * (1.0 + m.level * 0.02) * TypeFactor(m.element, t.elements) * (m.group ? 0.65 : 1.0);
            if (Array.IndexOf(u.elements, m.element) >= 0) dmg *= 1.2;
            return Math.Max(1.0, dmg);
        }

        /// <summary>The computer's choice, also used for the player's side in auto mode.</summary>
        public (BattleMove move, BattleUnit target) Think(BattleUnit u)
        {
            BattleMove best = null; BattleUnit at = null; double top = -1;
            foreach (var m in u.moves)
            {
                if (!Ready(u, m)) continue;
                var ts = Targets(u, m);
                if (ts.Count == 0) continue;
                double extra = 0;
                foreach (var f in m.fx)
                {
                    double worth = ts[0].maxHp * (ts[0].boss ? 0.002 : 0.05);
                    if (f.kind == Fx.Heal)
                    {
                        double miss = 0;
                        foreach (var a in f.aim == Aim.Allies ? Living(u.side) : new List<BattleUnit> { u }) miss += Math.Min(a.maxHp - a.hp, a.maxHp * f.value);
                        extra += miss * 0.9;
                    }
                    else if (f.kind == Fx.Stat || f.kind == Fx.Shield || f.kind == Fx.Guard) extra += u.status.Exists(s => s.kind == f.kind && s.stat == f.stat && s.rounds < 900) ? 0 : u.maxHp * 0.06;
                    else if (f.kind != Fx.Absorb) extra += worth * f.chance / 100.0 * (f.kind <= Fx.Confuse ? 2.2 : 1.2);
                }
                if (!m.Attacks) { if (extra * (0.85 + _rng.NextDouble() * 0.3) > top) { top = extra; best = m; at = ts[0]; } continue; }
                double sum = 0;
                if (m.group) foreach (var t in ts) sum += Math.Min(t.hp, Expect(u, m, t));
                foreach (var t in ts)
                {
                    double e = Expect(u, m, t), v = m.group ? sum : Math.Min(t.hp, e) + (e >= t.hp ? t.maxHp * 0.15 : 0);
                    v = (v + extra) * (0.94 + _rng.NextDouble() * 0.12);
                    if (v > top) { top = v; best = m; at = t; }
                }
            }
            return (best, at);
        }

        public void Act(BattleUnit u, BattleMove m, BattleUnit target, List<BattleEvent> ev)
        {
            if (over || !u.Alive || m == null) return;
            var foes_ = Targets(u, m);
            if (foes_.Count == 0) return;
            if (target == null || !foes_.Contains(target)) target = foes_[0];
            if (m.ultimate) u.rage = 0; else u.rage = Mathf.Min(100, u.rage + 25);
            m.wait = m.cd > 0 ? m.cd + 1 : 0;
            ev.Add(new BattleEvent { type = Ev.Cast, who = target, by = u, move = m });

            var hits = m.group ? foes_ : new List<BattleUnit> { target };
            // A confused Pokémon may turn on its own side
            if (m.Attacks && u.Has(Fx.Confuse) && Roll(40))
            {
                var own = Living(u.side);
                hits = new List<BattleUnit> { own[_rng.Next(own.Count)] };
            }
            long total = 0;
            if (m.Attacks)
                foreach (var t in hits)
                {
                    if (t.Held == false && Roll((int)Mathf.Clamp(6f * t.Stat(5) / Mathf.Max(1f, u.Stat(5)), 2f, 14f))) { ev.Add(new BattleEvent { type = Ev.Miss, who = t, by = u }); continue; }
                    bool crit = _rng.NextDouble() < u.CritChance + (m.critical ? 0.25f : 0f);
                    float tf = TypeFactor(m.element, t.elements);
                    long d = (long)(Expect(u, m, t) * (crit ? 1.6 : 1.0) * (0.92 + _rng.NextDouble() * 0.16));
                    var sh = t.status.Find(s => s.kind == Fx.Shield);
                    if (sh != null)
                    {
                        long soak = Math.Min(d, (long)sh.value);
                        sh.value -= soak;
                        d -= soak;
                        if (sh.value < 1f) t.status.Remove(sh);
                        ev.Add(new BattleEvent { type = Ev.Shield, who = t, amount = soak });
                    }
                    d = Math.Min(d, t.hp);
                    t.hp -= d;
                    u.dealt += d;
                    total += d;
                    t.rage = Mathf.Min(100, t.rage + 10);
                    t.status.RemoveAll(s => s.kind == Fx.Sleep && d > 0);
                    ev.Add(new BattleEvent { type = Ev.Hit, who = t, by = u, move = m, amount = d, crit = crit, type_ = tf, hp = t.hp });
                }
            foreach (var f in m.fx)
            {
                if (f.kind == Fx.Absorb) { if (total > 0) Heal(u, u, (long)(total * (double)f.value), ev); continue; }
                foreach (var t in f.aim == Aim.Enemy ? hits : f.aim == Aim.Allies ? Living(u.side) : new List<BattleUnit> { u })
                {
                    if (!t.Alive) continue;
                    if (f.kind == Fx.Heal) { Heal(u, t, (long)(t.maxHp * (double)f.value), ev); continue; }
                    if (f.kind == Fx.Rage) { t.rage = Mathf.Min(100, t.rage + (int)(f.value * 100)); continue; }
                    Give(t, f, ev);
                }
            }
            var gone = hits.FindAll(t => !t.Alive);
            if (gone.Count > 0) Fall(gone, ev);
        }

        private void Give(BattleUnit t, MoveFx f, List<BattleEvent> ev)
        {
            bool hold = f.kind <= Fx.Confuse;
            if (!Roll(f.chance)) return;
            // Bosses shake off anything that would take their turn away
            if (hold && (t.boss || t.Has(Fx.Guard))) { ev.Add(new BattleEvent { type = Ev.Status, who = t, text = "Immune" }); return; }
            var old = t.status.Find(s => s.kind == f.kind && s.stat == f.stat && s.rounds < 900 && (f.kind != Fx.Stat || s.value > 0f == f.value > 0f));
            float v = f.kind == Fx.Shield ? t.maxHp * f.value : f.value;
            if (old != null)
            {
                old.rounds = Mathf.Max(old.rounds, f.rounds);
                old.value = f.kind == Fx.Stat ? Mathf.Clamp(old.value + v * 0.5f, -0.6f, 1f) : Mathf.Max(old.value, v);
            }
            else t.status.Add(old = new Status { kind = f.kind, stat = f.stat, value = v, rounds = f.rounds });
            ev.Add(new BattleEvent { type = Ev.Status, who = t, status = old, text = Label(old) });
        }

        private void Heal(BattleUnit by, BattleUnit t, long n, List<BattleEvent> ev)
        {
            if (t.Has(Fx.Bleed)) return;
            n = Math.Min(n, t.maxHp - t.hp);
            if (n <= 0 || !t.Alive) return;
            t.hp += n;
            by.healed += n;
            ev.Add(new BattleEvent { type = Ev.Heal, who = t, by = by, amount = n, hp = t.hp });
        }

        public static string Label(Status s)
        {
            if (s.kind != Fx.Stat) return s.kind.ToString();
            return (s.stat == 6 ? "CRIT" : MonStats.Names[s.stat]) + (s.value > 0f ? "↑" : "↓");
        }

        /// <summary>Plays everything that is left without pictures.</summary>
        public void RunToEnd(List<BattleEvent> ev)
        {
            for (int guard = 0; !over && guard < 5000; guard++)
            {
                var u = Next(ev);
                if (u == null) continue;
                var (m, t) = Think(u);
                Act(u, m, t, ev);
            }
            if (!over) Finish(false, ev);
        }

        #endregion
    }
}
