using System;
using System.Collections;
using System.Collections.Generic;
using PokeMaster.Battle;
using PokeMaster.Data;
using UnityEngine;
using UnityEngine.UI;

namespace PokeMaster.UI
{
    /// <summary>Marker that swings along a bar; the player stops it at the right moment.</summary>
    public class SwingMarker : MonoBehaviour
    {
        public float width, speed = 1.1f;
        /// <summary>0 at the ends, 1 in the middle.</summary>
        public float Accuracy => 1f - Mathf.Abs(_v - 0.5f) * 2f;
        private float _v;

        private void Update()
        {
            _v = Mathf.PingPong(Time.unscaledTime * speed, 1f);
            ((RectTransform)transform).anchoredPosition = new Vector2(_v * width, ((RectTransform)transform).anchoredPosition.y);
        }
    }

    /// <summary>
    /// The activities behind the "Trials" hall. Each kind has its own room: world boss, tower with a buff shop, duels against
    /// trainers, the three-opponent stage, expeditions, dungeons with waves, gyms, the wild area and the training base.
    /// </summary>
    public partial class AuthenticFeatureWindowBuilder
    {
        #region Which activity is what

        private enum Room { Dungeon, Boss, Tower, Duel, Stage, Expedition, Gym, Wild, Mirror, Training }

        private static Room RoomOf(ActionCfgDto a)
        {
            switch (a.id)
            {
                case 10002: case 10011: case 10035: case 10044: return Room.Wild;
                case 10003: case 10004: return Room.Boss;
                case 10006: case 10020: case 10029: case 10039: return Room.Tower;
                case 10007: case 10008: case 10009: case 10013: case 10015: case 10019: case 10024: case 10031: case 10036: case 10040: case 10041: case 10045: case 10048: return Room.Duel;
                case 10010: case 10043: return Room.Stage;
                case 10016: return Room.Gym;
                case 10018: case 10027: case 10032: case 10033: return Room.Expedition;
                case 10023: return Room.Mirror;
                case 10042: return Room.Training;
                default: return Room.Dungeon;
            }
        }

        private static readonly string[] RoomText =
        {
            "Waves of wild Pokémon guard the prize.", "Everyone hits the same giant. Damage decides the ranking.", "Climb floor by floor and buy buffs with your points.", "Fight another trainer's team for rank points.",
            "Three strong opponents, a new line-up whenever you like.", "Choose how far to go: rarer places need more power.", "Beat the members, then the leader.", "Weaken wild Pokémon and throw the ball at the right moment.",
            "Your own team stands on the other side.", "Six stations raise the training values of your Pokémon."
        };

        private void OpenMode(ActionCfgDto a) => _hud.OpenFeatureWindow("Mode:" + a.id);

        private static int TryLimit(ActionCfgDto a) => RoomOf(a) == Room.Boss ? 5 : RoomOf(a) == Room.Wild ? 30 : 10;
        private static int TriesLeft(ActionCfgDto a) => Mathf.Max(0, TryLimit(a) + GameProgress.Today("more:" + a.id) - GameProgress.Today("try:" + a.id));

        private bool UseTry(ActionCfgDto a)
        {
            if (TriesLeft(a) <= 0) { _hud.ShowToastMsg("No attempts left today. Buy more or come back tomorrow."); return false; }
            GameProgress.Count("try:" + a.id);
            GameProgress.Count("mode:" + a.name);
            return true;
        }

        private void Mode(int id)
        {
            var a = Array.Find(AuthenticGameDataManager.Menu.actions ?? new ActionCfgDto[0], x => x.id == id);
            if (a == null) { NoticeDialog(); return; }
            switch (RoomOf(a))
            {
                case Room.Boss: BossRoom(a); break;
                case Room.Tower: TowerRoom(a); break;
                case Room.Duel: DuelRoom(a); break;
                case Room.Stage: StageRoom(a); break;
                case Room.Expedition: ExpeditionRoom(a); break;
                case Room.Gym: GymRoom(a); break;
                case Room.Wild: WildRoom(a); break;
                case Room.Mirror: MirrorRoom(a); break;
                case Room.Training: TrainingRoom(a); break;
                default: DungeonRoom(a); break;
            }
        }

        /// <summary>Title plate, back button and today's attempts shared by the rooms; the rest of each room is its own.</summary>
        private void RoomHead(RectTransform s, ActionCfgDto a, string vi)
        {
            Plate(s, 0f, 0f, W, 110f, new Color(0f, 0.03f, 0.10f, 0.85f), new Color(0f, 0.03f, 0.10f, 0f));
            Plate(s, 24f, 16f, 620f, 72f, new Color(0.10f, 0.46f, 0.78f, 0.95f), new Color(0.04f, 0.20f, 0.44f, 0.95f), 0f, 0f, 60f, 0f);
            Txt(s, 48f, 16f, 550f, 72f, $"{a.name}  <size=24><color=#BFEAFF>{vi}</color></size>", 38, White);
            Wallet(s, W - 540f, 26f, new Color(0f, 0.05f, 0.12f, 0.80f));
            var c = Box(s, W - 108f, 10f, 88f, 88f, "Close");
            c.gameObject.AddComponent<Image>().sprite = Piece("Pokedex/UI/pdx_btn_close", 0f);
            Click(c, () => _hud.OpenFeatureWindow("Trial", IsExplore(a.name) ? 1 : 0));
        }

        private void Attempts(Transform s, float x, float y, ActionCfgDto a)
        {
            Txt(s, x, y, 260f, 46f, $"Attempts  <color=#58FF88>{TriesLeft(a)}</color>/{TryLimit(a)}", 25, White);
            Btn(s, x + 262f, y - 4f, 130f, 54f, "+5", Look.Cyan, () =>
            {
                if (!PayDiamonds(50)) return;
                GameProgress.Count("more:" + a.id, 5);
                Done("5 more attempts for 50 Diamonds.");
            }, 24);
        }

        private void MyRow(Transform s, float x, float y, float size, Color rim)
        {
            for (int i = 0; i < Mathf.Min(6, P.team.Count); i++)
            {
                float z = i < 3 ? size : size * 0.72f, ox = i < 3 ? i * (size + 10f) : 3 * (size + 10f) + 14f + (i - 3) * (size * 0.72f + 8f);
                Medallion(s, x + ox, y + (size - z), z, Pic(P.team[i].iconKey, "icon_chongwu"), new Color(0.03f, 0.13f, 0.25f, 0.95f), i < 3 ? rim : Soft);
            }
        }

        #endregion

        #region 3D line-up behind a room

        private BattleStage _lineStage;
        private string _lineKey = "";
        private RawImage _lineView;

        /// <summary>Shows Pokémon standing on a battlefield as the background of a room.</summary>
        private void LineUp(Transform p, string key, int field, Func<List<BattleUnit>> who, float[] xs, float scale)
        {
            if (InBattle) return;
            if (_lineKey != key || _lineStage == null)
            {
                DropLineUp();
                _lineKey = key;
                _lineStage = new GameObject("LineUpStage").AddComponent<BattleStage>();
                _lineStage.Setup(field);
                var l = who();
                for (int i = 0; i < l.Count && i < xs.Length; i++)
                {
                    l[i].slot = i;
                    l[i].side = 1;
                    var b = _lineStage.Spawn(l[i]);
                    b.home = new Vector3(xs[i], 0f, i == 1 && l.Count == 3 ? -0.4f : 0.6f);
                    b.yaw = 0f;
                    b.scale = scale;
                }
            }
            _lineView = Box(p, 0f, 0f, W, H, "LineUp").gameObject.AddComponent<RawImage>();
            _lineView.texture = _lineStage.Texture;
            _lineView.raycastTarget = false;
        }

        private void DropLineUp()
        {
            if (_lineStage != null) UnityEngine.Object.Destroy(_lineStage.gameObject);
            _lineStage = null;
            _lineKey = "";
        }

        #endregion

        #region World boss

        private static readonly string[] WorldBosses = { "Groudon", "Kyogre", "Rayquaza", "Dialga", "Palkia", "Giratina", "Lugia", "Ho-Oh" };

        private static int BossPower(ActionCfgDto a) => 90000 + Mathf.Max(P.level - 10, 0) * 4200 + (a.id == 10004 ? 0 : 30000);

        private void BossRoom(ActionCfgDto a)
        {
            int day = DateTime.Now.DayOfYear + (a.id == 10004 ? 3 : 0);
            var mon = PokedexTable.Find(WorldBosses[day % WorldBosses.Length]) ?? Encounters.Tier(4)[0];
            var s = FullScreen(null, White);
            LineUp(s, a.id + mon.name, a.id == 10004 ? 1 : 3, () => new List<BattleUnit> { BattleUnit.From(PokedexTable.Make(mon, 60, 6), false) }, new[] { -1.6f }, 1.9f);
            RoomHead(s, a, a.id == 10004 ? "Nổi Loạn" : "Boss Thế Giới");
            const float rw = 560f;
            float x = W - rw - 30f, h = H - 150f;
            Glass(s, x, 122f, rw, h);
            Notch(s, x + rw / 2f, 122f, 360f, "Damage", "Sát thương");
            int best = GameProgress.Today("bossdmg:" + a.id);
            var rows = new List<(string n, long d, bool me)> { (P.trainerName, best, true) };
            var r = new System.Random(day * 31 + a.id);
            for (int i = 0; i < 9; i++) rows.Add((Encounters.Rival(day * 10 + i, 60000).name, (long)(BossPower(a) * (0.25 + r.NextDouble() * 1.9)), false));
            rows.Sort((p, q) => q.d.CompareTo(p.d));
            int place = rows.FindIndex(q => q.me) + 1;
            Grid(s, x + 24f, 200f, rw - 36f, h - 250f, rows.Count, 1, 56f, 6f, (c, i, cw) =>
            {
                Plate(c, 0f, 0f, cw, 56f, rows[i].me ? new Color(0.70f, 0.50f, 0.12f, 0.9f) : new Color(0f, 0.10f, 0.16f, 0.75f), rows[i].me ? new Color(0.42f, 0.26f, 0.04f, 0.9f) : new Color(0f, 0.10f, 0.16f, 0.75f));
                Txt(c, 12f, 0f, 60f, 56f, (i + 1).ToString(), 28, i < 3 ? Gold : White, TextAnchor.MiddleCenter);
                Txt(c, 84f, 0f, cw - 300f, 56f, rows[i].n, 23, White);
                Txt(c, cw - 210f, 0f, 200f, 56f, rows[i].d == 0 ? "—" : rows[i].d.ToString("N0"), 23, Gold, TextAnchor.MiddleRight);
            });
            Txt(s, x + 24f, 122f + h - 46f, rw - 48f, 36f, "Other entries are computer trainers.", 18, Soft, TextAnchor.MiddleCenter, false);

            float bx = 40f, by = H - 330f, bw = x - 80f;
            Plate(s, bx, by, bw, 300f, new Color(0.02f, 0.10f, 0.20f, 0.60f), new Color(0.01f, 0.05f, 0.12f, 0.92f), 0f, 0f, 50f, 0f);
            Txt(s, bx + 30f, by + 14f, bw - 60f, 56f, $"{mon.name}   <size=26><color=#FFD94D>Boss power {BossPower(a):N0}</color></size>", 42, White);
            Txt(s, bx + 30f, by + 70f, bw - 60f, 40f, "Ten rounds. Your damage pays gold and coins; the best result of the day goes on the board.", 22, Soft, TextAnchor.MiddleLeft, false);
            MyRow(s, bx + 30f, by + 122f, 96f, Gold);
            Attempts(s, bx + 30f, by + 236f, a);
            Btn(s, bx + bw - 370f, by + 196f, 340f, 88f, "Challenge", Look.Yellow, () =>
            {
                if (!UseTry(a)) return;
                var run = Encounters.Boss(a.name, mon, BossPower(a), 10, 24f, a.id == 10004 ? 1 : 3);
                run.bossRun = true;
                Fight(run, e =>
                {
                    int d = (int)Math.Min(int.MaxValue, e.Damage(0));
                    if (d > GameProgress.Today("bossdmg:" + a.id)) GameProgress.SetToday("bossdmg:" + a.id, d);
                    int now = 1 + rows.FindAll(q => !q.me && q.d > d).Count;
                    if (now == 1 && GameProgress.Today("first:" + a.id) == 0) { GameProgress.Count("first:" + a.id); GameProgress.Count("boss1:" + a.name); }
                    int coins = Mathf.Clamp(d / 1500, 10, 600);
                    P.guildCoins += coins;
                    var l = new Loot { gold = 8000 + Mathf.Min(d / 12, 90000), diamonds = now <= 3 ? 60 : 20, exp = 260, monExp = 300 + P.level * 12, note = $"Place {now} on today's board   ·   Guild Coins +{coins}" };
                    Drops(l, new System.Random(), 2, 4);
                    return l;
                });
            }, 34);
            Txt(s, bx + bw - 370f, by + 132f, 340f, 50f, $"Your place  <color=#FFD94D>{(best > 0 ? place.ToString() : "—")}</color>", 27, White, TextAnchor.MiddleCenter);
        }

        #endregion

        #region Tower

        private static readonly (string name, string note, int cost, int stat, float v)[] Buffs =
        {
            ("Attack", "P.ATK & SP.ATK +10%", 60, 1, 0.10f), ("Defence", "P.DEF & SP.DEF +12%", 50, 2, 0.12f), ("Speed", "Speed +10%", 50, 5, 0.10f), ("Critical", "Crit chance +8%", 70, 6, 0.08f), ("Vitality", "Max HP +12%", 60, 0, 0.12f)
        };

        private void TowerRoom(ActionCfgDto a)
        {
            int floor = GameProgress.Today("floor:" + a.id) + 1, pts = GameProgress.Today("points:" + a.id), lost = GameProgress.Today("lost:" + a.id);
            var s = FullScreen(Art("2083367181"), new Color(0.65f, 0.70f, 0.95f));
            RoomHead(s, a, "Leo Tháp");
            // The tower itself: this floor in the middle, the next above
            const float tx = 40f, tw = 400f;
            float fh = (H - 330f) / 5f;
            for (int i = 0; i < 5; i++)
            {
                int f = floor + 3 - i;
                float y = 130f + i * fh, w = tw - Mathf.Abs(i - 3) * 14f;
                bool now = f == floor, done = f < floor;
                if (f < 1) continue;
                Cutout(s, tx + (tw - w) / 2f, y, w, fh - 10f, now ? new Color(0.98f, 0.72f, 0.24f) : done ? new Color(0.16f, 0.48f, 0.36f) : new Color(0.16f, 0.22f, 0.48f), now ? new Color(0.66f, 0.34f, 0.06f) : done ? new Color(0.06f, 0.26f, 0.18f) : new Color(0.07f, 0.09f, 0.26f), now ? White : new Color(0.5f, 0.65f, 0.95f), now ? 5f : 2f, 30f, fh / 3f);
                Txt(s, tx, y, tw, fh - 10f, $"Floor {f}{(done ? "  ✓" : "")}", now ? 38 : 28, White, TextAnchor.MiddleCenter);
            }
            Txt(s, tx, H - 186f, tw, 40f, $"Best floor  <color=#FFD94D>{GameProgress.Total("floor:" + a.name)}</color>", 26, White, TextAnchor.MiddleCenter);
            Txt(s, tx, H - 144f, tw, 40f, $"Losses today  <color=#FF8A80>{lost}</color>/3", 24, White, TextAnchor.MiddleCenter);
            Txt(s, tx, H - 102f, tw, 60f, "Each floor you can choose how hard it is. Harder foes pay more points.", 18, Soft, TextAnchor.UpperCenter, false);

            const float bw = 400f;
            float ox = tx + tw + 40f, ow = W - ox - bw - 70f, cw = (ow - 40f) / 3f, ch = H - 340f;
            string[] names = { "Easy", "Normal", "Hard" };
            Color[] tone = { new Color(0.30f, 0.80f, 0.35f), new Color(0.28f, 0.60f, 1f), new Color(0.78f, 0.35f, 1f) };
            for (int i = 0; i < 3; i++)
            {
                int d = i;
                int power = (int)((26000 + floor * 9000 + floor * floor * 160) * (0.8f + 0.25f * i));
                var t = Encounters.Rival(a.id + floor * 17 + i * 5, power);
                float x = ox + i * (cw + 20f);
                Cutout(s, x, 130f, cw, ch, new Color(tone[i].r * 0.4f, tone[i].g * 0.4f, tone[i].b * 0.4f, 0.95f), new Color(0.03f, 0.05f, 0.14f, 0.95f), tone[i], 4f, 20f, 20f);
                Medallion(s, x + 14f, 142f, 92f, null, new Color(tone[i].r * 0.5f, tone[i].g * 0.5f, tone[i].b * 0.5f), tone[i]);
                Txt(s, x + 14f, 142f, 92f, 92f, names[i], 23, White, TextAnchor.MiddleCenter);
                Txt(s, x + 114f, 146f, cw - 126f, 40f, t.name, 27, White);
                Txt(s, x + 114f, 188f, cw - 126f, 36f, $"Power {t.power:N0}", 21, t.power > Encounters.MyPower() ? new Color(1f, 0.55f, 0.48f) : Lime);
                float ps = Mathf.Min((cw - 48f) / 3f, ch - 330f);
                for (int j = 0; j < 3; j++) Medallion(s, x + cw / 2f - ps * 1.5f - 6f + j * (ps + 6f), 262f, ps, Pic(t.team[j].iconKey, "icon_chongwu"), new Color(0.04f, 0.07f, 0.18f), tone[i]);
                int win = 20 + 15 * i + floor;
                float ry = 130f + ch - 170f;
                Txt(s, x + 10f, ry, cw - 20f, 60f, $"Points <color=#FFD94D>+{win}</color>\nGold <color=#FFD94D>+{(2000 + floor * 300) * (i + 1):N0}</color>", 22, White, TextAnchor.MiddleCenter);
                Btn(s, x + 20f, ry + 78f, cw - 40f, 72f, "Fight", i == 2 ? Look.Purple : Look.Yellow, () =>
                {
                    if (lost >= 3) { _hud.ShowToastMsg("Three losses today. The tower opens again tomorrow."); return; }
                    if (GameProgress.Today("try:" + a.id) == 0) GameProgress.Count("tower");
                    else GameProgress.Count("tower");
                    GameProgress.Count("try:" + a.id);
                    GameProgress.Count("mode:" + a.name);
                    var b = Encounters.Duel(t, $"{a.name}  ·  Floor {floor}", 6);
                    foreach (var u in b.mine)
                        foreach (var bf in Buffs)
                        {
                            float v = GameProgress.Today($"buff:{a.id}:{bf.name}") * bf.v;
                            if (v <= 0f) continue;
                            if (bf.stat == 0) { u.maxHp = (long)(u.maxHp * (1f + v)); u.hp = u.maxHp; continue; }
                            foreach (int st in bf.stat == 1 ? new[] { 1, 3 } : bf.stat == 2 ? new[] { 2, 4 } : new[] { bf.stat }) u.status.Add(new Status { kind = Fx.Stat, stat = st, value = v, rounds = 999 });
                        }
                    Fight(b, e =>
                    {
                        if (!e.win) { GameProgress.Count("lost:" + a.id); return new Loot { gold = 1000, note = $"Losses today {lost + 1}/3" }; }
                        GameProgress.Count("floor:" + a.id);
                        GameProgress.Count("points:" + a.id, win);
                        GameProgress.Best("floor:" + a.name, floor);
                        GameProgress.Best("floor:Ancient Relic", a.name == "Ancient Relic" ? floor : 0);
                        var l = new Loot { gold = (2000 + floor * 300) * (d + 1), exp = 60 + floor * 6, monExp = 120 + floor * 25, diamonds = floor % 5 == 0 ? 50 : 0, note = $"Floor {floor} cleared   ·   Points +{win}" };
                        if (floor % 3 == 0) Drops(l, new System.Random(), 1 + d, 2 + d);
                        return l;
                    });
                }, 28);
            }
            Plate(s, ox, H - 188f, ow, 148f, new Color(0f, 0.06f, 0.18f, 0.75f), new Color(0f, 0.06f, 0.18f, 0.75f));
            MyRow(s, ox + 20f, H - 170f, Mathf.Clamp((ow - 370f) / 5.16f, 44f, 100f), Gold);
            Txt(s, ox + ow - 270f, H - 180f, 250f, 60f, $"<color=#FFD94D>{Encounters.MyPower():N0}</color>", 34, White, TextAnchor.MiddleRight);
            Btn(s, ox + ow - 220f, H - 118f, 200f, 62f, "Team", Look.Cyan, () => _hud.OpenFeatureWindow("Team"), 25);

            float sx = W - bw - 30f;
            Glass(s, sx, 130f, bw, H - 170f);
            Notch(s, sx + bw / 2f, 130f, 280f, "Buff Shop", "Cửa hàng BUFF", 58f);
            Txt(s, sx + 24f, 200f, bw - 48f, 40f, $"Your points  <color=#FFD94D>{pts}</color>", 26, White, TextAnchor.MiddleCenter);
            Grid(s, sx + 20f, 248f, bw - 28f, H - 310f, Buffs.Length, 1, 104f, 10f, (c, i, w) =>
            {
                var bf = Buffs[i];
                int have = GameProgress.Today($"buff:{a.id}:{bf.name}");
                Panel(c, 0f, 0f, w, 104f, new Color(0f, 0.12f, 0.20f, 0.9f));
                Txt(c, 14f, 8f, w - 150f, 38f, $"{bf.name}  <size=20><color=#58FF88>x{have}</color></size>", 25, White);
                Txt(c, 14f, 48f, w - 150f, 46f, bf.note, 18, Soft, TextAnchor.UpperLeft, false);
                Btn(c, w - 134f, 24f, 122f, 58f, bf.cost.ToString(), pts >= bf.cost ? Look.Yellow : Look.Dark, () =>
                {
                    if (pts < bf.cost) { _hud.ShowToastMsg("Not enough points. Win a floor first."); return; }
                    GameProgress.Count("points:" + a.id, -bf.cost);
                    GameProgress.Count($"buff:{a.id}:{bf.name}");
                    Done($"{bf.name} buff for today's climb.", false);
                }, 25);
            });
        }

        #endregion

        #region Duels

        private static readonly (string name, int at, Color c)[] Ranks =
        {
            ("Bronze", 0, new Color(0.85f, 0.55f, 0.32f)), ("Silver", 200, new Color(0.80f, 0.88f, 0.96f)), ("Gold", 500, new Color(1f, 0.82f, 0.25f)), ("Platinum", 900, new Color(0.45f, 0.95f, 0.88f)), ("Diamond", 1400, new Color(0.45f, 0.72f, 1f)), ("Master", 2000, new Color(0.90f, 0.45f, 1f))
        };

        private static int RankAt(int pts) { int r = 0; for (int i = 0; i < Ranks.Length; i++) if (pts >= Ranks[i].at) r = i; return r; }
        /// <summary>Rivals grow with the rank, but are never so weak that a duel is no contest.</summary>
        private static int DuelPower(int pts, int off) => (int)(Mathf.Max(Mathf.Lerp(40000, 110000, Mathf.Min(1f, pts / 400f)) + pts * 130, Encounters.MyPower() * (0.62f + 0.05f * RankAt(pts))) * (1f + off * 0.05f));

        private void DuelRoom(ActionCfgDto a)
        {
            string pk = "pts:" + a.id;
            int pts = GameProgress.Total(pk), rk = RankAt(pts), roll = GameProgress.Today("roll:" + a.id);
            var foe = Encounters.Rival(a.id * 3 + DateTime.Now.DayOfYear * 100 + roll + GameProgress.Today("try:" + a.id) * 11, DuelPower(pts, roll % 5 - 2));
            var s = FullScreen(Art("577951005"), White);
            RoomHead(s, a, "Đấu Hạng");
            float mid = W / 2f, top = 130f, ch = H - 400f, cw = Mathf.Min(620f, W * 0.36f);
            void Side(float x, bool left, string name, string info, int power, List<OwnedMonsterSlot> team)
            {
                Color c = left ? new Color(0.35f, 0.75f, 1f) : new Color(1f, 0.45f, 0.38f);
                Cutout(s, x, top, cw, ch, new Color(c.r * 0.28f, c.g * 0.28f, c.b * 0.36f, 0.88f), new Color(0.02f, 0.04f, 0.10f, 0.92f), c, 4f, 26f, 26f);
                Txt(s, x + 20f, top + 14f, cw - 40f, 54f, name, 38, White, TextAnchor.MiddleCenter);
                Txt(s, x + 20f, top + 66f, cw - 40f, 40f, info, 23, Soft, TextAnchor.MiddleCenter);
                float d = Mathf.Min((cw - 70f) / 3f, ch - 260f);
                for (int i = 0; i < 3 && i < team.Count; i++)
                {
                    float px = x + cw / 2f - d * 1.5f - 10f + i * (d + 10f);
                    Medallion(s, px, top + 124f, d, Pic(team[i].iconKey, "icon_chongwu"), new Color(0.03f, 0.07f, 0.16f), c);
                    Txt(s, px - 6f, top + 130f + d, d + 12f, 30f, $"Lv.{team[i].level}", 20, White, TextAnchor.MiddleCenter);
                    Txt(s, px - 6f, top + 158f + d, d + 12f, 30f, team[i].name, 18, Soft, TextAnchor.MiddleCenter, false, 10);
                }
                Txt(s, x + 20f, top + ch - 62f, cw - 40f, 50f, $"Power  <color=#FFD94D>{power:N0}</color>", 31, White, TextAnchor.MiddleCenter);
            }
            Side(mid - cw - 110f, true, P.trainerName, $"Lv.{P.level}   ·   {P.guildName}", Encounters.MyPower(), P.team);
            Side(mid + 110f, false, foe.name, $"Lv.{foe.level}   ·   Computer trainer", foe.power, foe.team);
            Txt(s, mid - 110f, top + ch / 2f - 90f, 220f, 130f, "VS", 110, Gold, TextAnchor.MiddleCenter);
            Btn(s, mid - 100f, top + ch / 2f + 60f, 200f, 62f, "New rival", Look.Cyan, () => { GameProgress.Count("roll:" + a.id); Reopen(); }, 24);

            float y = H - 250f;
            Plate(s, 0f, y, W, 250f, new Color(0f, 0.04f, 0.12f, 0.70f), new Color(0f, 0.02f, 0.08f, 0.95f));
            Medallion(s, 40f, y + 24f, 150f, Pic("icon_guanjunlianmeng"), new Color(Ranks[rk].c.r * 0.35f, Ranks[rk].c.g * 0.35f, Ranks[rk].c.b * 0.35f), Ranks[rk].c);
            Txt(s, 30f, y + 180f, 170f, 44f, Ranks[rk].name, 30, Ranks[rk].c, TextAnchor.MiddleCenter);
            int next = rk + 1 < Ranks.Length ? Ranks[rk + 1].at : pts;
            Txt(s, 220f, y + 26f, 520f, 44f, $"Rank points  <color=#FFD94D>{pts}</color>{(rk + 1 < Ranks.Length ? $" / {next}" : "")}", 29, White);
            Bar(s, 220f, y + 76f, 480f, 20f, rk + 1 < Ranks.Length ? (pts - Ranks[rk].at) / (float)(next - Ranks[rk].at) : 1f, Ranks[rk].c, new Color(0f, 0.05f, 0.12f));
            Txt(s, 220f, y + 104f, 520f, 40f, $"Won {GameProgress.Total("won:" + a.id)}   ·   Win +25, loss −10", 22, Soft);
            Attempts(s, 220f, y + 162f, a);

            // Chests for today's wins
            int won = GameProgress.Today("won:" + a.id);
            int[] marks = { 1, 3, 5 };
            float cx = 770f, cs = Mathf.Min(140f, (W - cx - 420f) / 3f);
            for (int i = 0; i < 3 && cs > 60f; i++)
            {
                string key = $"Day_duel_{a.id}_{i}";
                bool open = won >= marks[i], got = P.claimedKeys.Contains(key);
                int gem = 30 + i * 30;
                var c = Box(s, cx + i * (cs + 6f), y + 34f, cs, 180f, "WinChest");
                Img(c, cs / 2f - 50f, 0f, 100f, 100f, _hud.GetSprite("icon_dalibao"), open && !got ? White : new Color(0.45f, 0.50f, 0.58f), true);
                Txt(c, 0f, 104f, cs, 34f, $"{Mathf.Min(won, marks[i])}/{marks[i]} wins", 21, open ? Lime : White, TextAnchor.MiddleCenter);
                Txt(c, 0f, 138f, cs, 32f, got ? "Opened" : $"{gem} Diamonds", 18, Gold, TextAnchor.MiddleCenter);
                Click(c, () =>
                {
                    if (!open || got) { _hud.ShowToastMsg(got ? "Already opened today." : $"Win {marks[i > 2 ? 2 : i]} duel(s) today."); return; }
                    P.claimedKeys.Add(key);
                    P.diamonds += gem;
                    Done($"+{gem} Diamonds!");
                });
            }
            Btn(s, W - 370f, y + 74f, 330f, 100f, "Fight", Look.Yellow, () =>
            {
                if (!UseTry(a)) return;
                StartDuel(foe, a.name, a, 0);
            }, 40);
        }

        private void StartDuel(RivalTrainer foe, string title, ActionCfgDto a, int field)
        {
            GameProgress.Count("duel");
            Fight(Encounters.Duel(foe, title, field), e =>
            {
                string note = "";
                if (a != null)
                {
                    int was = GameProgress.Total("pts:" + a.id), now = Mathf.Max(0, was + (e.win ? 25 : -10));
                    GameProgress.Set("pts:" + a.id, now);
                    note = $"Rank points {was} → {now}   ·   {Ranks[RankAt(now)].name}";
                    if (e.win) GameProgress.Count("won:" + a.id);
                    if (e.win && a.name.Contains("Cross"))
                        foreach (var (at, rank) in new[] { (200, 500), (500, 100), (900, 10), (1400, 1) }) if (now >= at) GameProgress.Best("cross:" + rank, 1);
                }
                if (e.win) GameProgress.Count("duelwin");
                P.arenaCoins += e.win ? 50 : 15;
                var l = new Loot { gold = e.win ? 12000 : 3000, exp = e.win ? 200 : 60, monExp = e.win ? 260 + foe.level * 14 : 90, note = $"{note}{(note == "" ? "" : "   ·   ")}Arena Coins +{(e.win ? 50 : 15)}" };
                if (e.win) Drops(l, new System.Random(), 1, 3);
                return l;
            });
        }

        #endregion

        #region Stage with three opponents

        private void StageRoom(ActionCfgDto a)
        {
            bool hard = _picked.TryGetValue("hard", out int hv) && hv == 1;
            int won = GameProgress.Today("won:" + a.id), roll = GameProgress.Today("roll:" + a.id);
            int power = (int)(Encounters.MyPower() * (hard ? 1.05f : 0.72f) * (0.9f + 0.02f * won));
            int seed = DateTime.Now.DayOfYear * 1000 + a.id + won * 7 + roll * 13 + (hard ? 500 : 0);
            var team = Encounters.TeamOf(new System.Random(seed), power, hard ? 3 : 2, 3);
            var s = FullScreen(null, White);
            LineUp(s, "stage" + seed, 0, () => Encounters.Units(team), new[] { -2.9f, 0f, 2.9f }, 1.35f);
            RoomHead(s, a, "Sàn Đấu");
            for (int i = 0; i < 3; i++)
            {
                Vector2 at = _lineStage.Point(BodyOf(i), -0.12f);
                Plate(s, at.x * W - 130f, (1f - at.y) * H, 260f, 62f, new Color(0.02f, 0.10f, 0.26f, 0.85f), new Color(0.02f, 0.06f, 0.16f, 0.85f), 22f, 22f, 0f, 0f);
                Txt(s, at.x * W - 120f, (1f - at.y) * H, 240f, 34f, team[i].name, 22, White, TextAnchor.MiddleCenter);
                Txt(s, at.x * W - 120f, (1f - at.y) * H + 32f, 240f, 28f, $"Lv.{team[i].level}   {MonStats.Power(team[i], false):N0}", 18, Gold, TextAnchor.MiddleCenter);
            }
            // Reward card
            Glass(s, 26f, 124f, 320f, 330f);
            Notch(s, 186f, 124f, 240f, "Rewards", null, 50f);
            int gold = hard ? 16000 : 9000, dia = hard ? 30 : 10;
            (string ic, string t)[] rw = { ("icon_jinbi", gold.ToString("N0")), ("icon_zuanshi", "x" + dia), ("icon_exp", hard ? "+240" : "+150"), ("icon_bag", hard ? "Rare" : "Item") };
            for (int i = 0; i < 4; i++) { Slot(s, 60f + i % 2 * 132f, 190f + i / 2 * 128f, 92f, rw[i].ic, 3 + (hard ? 2 : 0)); Txt(s, 50f + i % 2 * 132f, 284f + i / 2 * 128f, 112f, 30f, rw[i].t, 20, White, TextAnchor.MiddleCenter); }
            // Chest right
            const int need = 10;
            string key = "Day_stage_" + a.id;
            bool got = P.claimedKeys.Contains(key), full = won >= need;
            float rx = W - 300f;
            Glass(s, rx, 124f, 274f, 290f);
            Img(s, rx + 77f, 150f, 120f, 120f, _hud.GetSprite("icon_dalibao"), full && !got ? White : new Color(0.62f, 0.66f, 0.74f), true);
            Bar(s, rx + 26f, 284f, 222f, 20f, won / (float)need, Gold, new Color(0f, 0.05f, 0.1f));
            Txt(s, rx + 26f, 282f, 222f, 24f, $"{Mathf.Min(won, need)} / {need}", 18, White, TextAnchor.MiddleCenter);
            Btn(s, rx + 47f, 326f, 180f, 62f, got ? "Claimed" : "Claim", full ? Look.Yellow : Look.Dark, () =>
            {
                if (!full) { _hud.ShowToastMsg($"Win {need} fights today to open the chest."); return; }
                P.claimedKeys.Add(key);
                P.diamonds += 200;
                P.universalShards += 10;
                Done("Challenge chest: +200 Diamonds & +10 Universal Shards!");
            }, 25);
            for (int i = 0; i < 2; i++)
            {
                int m = i;
                bool on = hard == (i == 1);
                var t = Cutout(s, rx, 432f + i * 88f, 274f, 76f, on ? new Color(1f, 0.82f, 0.32f) : new Color(0.14f, 0.36f, 0.66f), on ? new Color(0.86f, 0.48f, 0.08f) : new Color(0.05f, 0.16f, 0.36f), White, 2f, 18f, 18f);
                Txt(t, 0f, 0f, 274f, 76f, i == 0 ? "Normal" : "Hard", 29, on ? GoldText : White, TextAnchor.MiddleCenter);
                if (!on) Click(t, () => Pick("hard", m));
            }
            float y = H - 128f;
            Plate(s, 0f, y - 20f, W, 148f, new Color(0f, 0.04f, 0.12f, 0.4f), new Color(0f, 0.03f, 0.10f, 0.92f));
            Attempts(s, 40f, y + 26f, a);
            Btn(s, W / 2f - 330f, y + 4f, 280f, 88f, "Refresh", Look.Cyan, () => { if (!PayGold(1000)) return; GameProgress.Count("roll:" + a.id); Reopen(); }, 29);
            Btn(s, W / 2f - 30f, y + 4f, 380f, 88f, "Challenge", Look.Yellow, () =>
            {
                if (!UseTry(a)) return;
                GameProgress.Count("arena");
                var b = new BattleSetup { title = a.name, mine = Encounters.MyTeam(), waves = new List<List<BattleUnit>> { Encounters.Units(team) }, roundLimit = 25 };
                Fight(b, e =>
                {
                    if (!e.win) return new Loot { gold = 1500 };
                    GameProgress.Count("won:" + a.id);
                    var l = new Loot { gold = gold, diamonds = dia, exp = hard ? 240 : 150, monExp = 200 + P.level * 10 };
                    Drops(l, new System.Random(), 1, hard ? 5 : 3);
                    return l;
                });
            }, 34);
            Txt(s, W / 2f + 370f, y + 4f, 240f, 88f, $"Your power\n<color=#FFD94D>{Encounters.MyPower():N0}</color>", 25, White, TextAnchor.MiddleCenter);
        }

        private BattleUnit BodyOf(int slot)
        {
            foreach (var u in _lineStage.bodies.Keys) if (u.slot == slot) return u;
            return null;
        }

        #endregion

        #region Expedition

        private void ExpeditionRoom(ActionCfgDto a)
        {
            var s = FullScreen(Art("2634412539"), new Color(0.75f, 0.80f, 1f));
            RoomHead(s, a, "Thám Hiểm");
            string[] grade = { "B", "A", "S", "SS", "SSS", "MAX" };
            Color[] tone = { new Color(0.35f, 0.75f, 0.45f), new Color(0.30f, 0.62f, 1f), new Color(0.65f, 0.45f, 1f), new Color(1f, 0.62f, 0.20f), new Color(1f, 0.35f, 0.32f), new Color(1f, 0.82f, 0.25f) };
            Plate(s, 40f, 116f, W - 80f, 54f, new Color(0f, 0.05f, 0.16f, 0.8f), new Color(0f, 0.05f, 0.16f, 0.8f), 0f, 0f, 30f, 0f);
            Txt(s, 64f, 116f, W * 0.5f, 54f, $"Your power  <color=#FFD94D>{Encounters.MyPower():N0}</color>     Stamina  <color=#58FF88>{P.stamina}</color>", 26, White);
            Btn(s, W - 330f, 116f, 260f, 54f, "Buy stamina", Look.Cyan, () => _hud.OpenFeatureWindow("Stamina"), 23);
            Grid(s, 40f, 184f, W - 68f, H - 210f, grade.Length, 1, 148f, 12f, (c, i, cw) =>
            {
                int need = (int)(35000 * Mathf.Pow(1.75f, i)), cost = 10 + i * 4;
                string key = $"exp:{a.id}:{i}";
                bool cleared = GameProgress.Total(key) > 0;
                Cutout(c, 0f, 0f, cw, 148f, new Color(tone[i].r * 0.35f, tone[i].g * 0.35f, tone[i].b * 0.4f, 0.95f), new Color(0.03f, 0.05f, 0.15f, 0.95f), tone[i], 3f, 20f, 20f);
                Plate(c, 0f, 0f, 200f, 148f, tone[i], new Color(tone[i].r * 0.4f, tone[i].g * 0.4f, tone[i].b * 0.4f), 0f, 0f, 50f, 0f);
                Txt(c, 0f, 0f, 170f, 148f, grade[i], 66, White, TextAnchor.MiddleCenter);
                Txt(c, 224f, 16f, 420f, 44f, $"Needs power <color={(Encounters.MyPower() >= need ? "#58FF88" : "#FF8A80")}>{need:N0}</color>", 26, White);
                Txt(c, 224f, 60f, 420f, 36f, $"{cost} stamina   ·   {(cleared ? "Cleared, sweeping open" : "Not cleared yet")}", 20, Soft);
                string[] ic = { "icon_jinbi", "icon_exp", "icon_bag", "icon_zuanshi" };
                float sx = Mathf.Max(640f, cw - 990f);
                for (int k = 0; k < 4 && sx + k * 96f < cw - 580f; k++) Slot(c, sx + k * 96f, 30f, 86f, ic[k], Mathf.Min(6, i + 1));
                void Go(int times)
                {
                    if (times > 1 && !cleared) { _hud.ShowToastMsg("Clear this grade once before sweeping it."); return; }
                    if (P.stamina < cost * times) { _hud.OpenFeatureWindow("Stamina"); return; }
                    P.stamina -= cost * times;
                    GameProgress.Count("mode:" + a.name, times);
                    GameProgress.Count("expedition", times);
                    Loot One() { var l = new Loot { gold = 6000 + i * 5000, exp = 120 + i * 60, monExp = 200 + i * 220, diamonds = i >= 3 ? 10 : 0 }; Drops(l, new System.Random(UnityEngine.Random.Range(1, 1 << 28)), 1 + i / 2, i + 1); return l; }
                    if (times > 1) { GameProgress.Count("sweep", times); var all = new List<Loot>(); for (int t = 0; t < times; t++) all.Add(One()); ShowSweep(all, a.name + " " + grade[i]); return; }
                    Fight(Encounters.Waves($"{a.name}  {grade[i]}", UnityEngine.Random.Range(1, 1 << 28), need, 2 + i / 3, Mathf.Min(3, 1 + i / 2), 1 + i % 8), e =>
                    {
                        if (!e.win) return new Loot { gold = 1000 };
                        GameProgress.Count(key);
                        return One();
                    });
                }
                float bw = 170f;
                Btn(c, cw - 3f * bw - 40f, 38f, bw, 72f, "Sweep x10", cleared ? Look.Cyan : Look.Dark, () => Go(10), 24);
                Btn(c, cw - 2f * bw - 28f, 38f, bw, 72f, "Sweep x3", cleared ? Look.Cyan : Look.Dark, () => Go(3), 24);
                Btn(c, cw - bw - 16f, 38f, bw, 72f, "Enter", Look.Yellow, () => Go(1), 29);
            });
        }

        private readonly List<Loot> _sweep = new List<Loot>();
        private string _sweepTitle = "";

        /// <summary>Books several sweeps and shows them in a list.</summary>
        private void ShowSweep(List<Loot> l, string title)
        {
            foreach (var x in l) Book(x);
            _sweep.Clear();
            _sweep.AddRange(l);
            _sweepTitle = title;
            _wonIn = _feature;
            Reopen();
        }

        /// <summary>List of sweep results: one row a battle.</summary>
        private void SweepList()
        {
            if (_sweep.Count == 0) return;
            if (_wonIn != _feature) { _sweep.Clear(); return; }
            var veil = Box(_root, 0f, 0f, W, H, "Sweep");
            veil.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.65f);
            Click(veil, () => { _sweep.Clear(); Reopen(); });
            const float ww = 1100f, hh = 820f;
            var w = Box(veil, (W - ww) / 2f, (H - hh) / 2f, ww, hh, "Window");
            Block(w);
            Glass(w, 0f, 0f, ww, hh);
            Notch(w, ww / 2f, 0f, 460f, "Sweep", "Quét");
            Txt(w, 40f, 72f, ww - 80f, 40f, _sweepTitle, 27, Gold, TextAnchor.MiddleCenter);
            Grid(w, 36f, 122f, ww - 60f, hh - 240f, _sweep.Count, 1, 136f, 10f, (c, i, cw) =>
            {
                var l = _sweep[i];
                Plate(c, 0f, 0f, cw, 136f, new Color(0f, 0.12f, 0.19f, 0.9f), new Color(0f, 0.08f, 0.13f, 0.9f));
                Txt(c, 16f, 0f, 150f, 136f, $"Battle {i + 1}", 26, Cyan);
                var it = new List<(string, string)> { ("icon_jinbi", l.gold.ToString("N0")), ("icon_exp", "+" + l.exp) };
                if (l.diamonds > 0) it.Add(("icon_zuanshi", "x" + l.diamonds));
                foreach (var x in l.items) it.Add((x.icon, $"{x.name} x{x.num}"));
                for (int k = 0; k < it.Count && 180f + k * 140f + 130f < cw; k++)
                {
                    Slot(c, 200f + k * 140f, 8f, 84f, it[k].Item1, 4);
                    Txt(c, 176f + k * 140f, 94f, 132f, 38f, it[k].Item2, 17, White, TextAnchor.MiddleCenter, true, 11);
                }
            });
            Btn(w, ww / 2f - 160f, hh - 104f, 320f, 78f, "OK", Look.Yellow, () => { _sweep.Clear(); Reopen(); }, 32);
        }

        #endregion

        #region Dungeons and mirror

        private void DungeonRoom(ActionCfgDto a)
        {
            bool team = a.id == 10026 || a.id == 10012;
            var s = FullScreen(Art(Scenes[a.id % Scenes.Length]), new Color(0.80f, 0.82f, 0.90f));
            RoomHead(s, a, team ? "Phó Bản Tổ Đội" : "Phó Bản");
            int d = Picked("diff", 3);
            string[] names = { "Normal", "Elite", "Master" };
            int power = (int)((30000 + P.level * 1700) * new[] { 0.75f, 1.15f, 1.7f }[d]);
            int waves = team ? 5 : 3, day = DateTime.Now.DayOfYear;
            float lw = 330f;
            for (int i = 0; i < 3; i++)
            {
                int q = i;
                bool on = i == d;
                var t = Cutout(s, 40f, 136f + i * 118f, lw, 104f, on ? new Color(1f, 0.82f, 0.32f) : new Color(0.10f, 0.36f, 0.56f, 0.95f), on ? new Color(0.86f, 0.48f, 0.08f) : new Color(0.04f, 0.16f, 0.30f, 0.95f), White, 3f, 24f, 24f);
                Txt(t, 24f, 8f, lw - 48f, 50f, names[i], 32, on ? GoldText : White);
                Txt(t, 24f, 58f, lw - 48f, 34f, GameProgress.Total($"dun:{a.id}:{i}") > 0 ? "Cleared" : "New", 20, on ? GoldText : Soft);
                if (!on) Click(t, () => Pick("diff", q));
            }
            float x = 40f + lw + 30f, w = W - x - 40f, h = H - 176f;
            Glass(s, x, 136f, w, h);
            Notch(s, x + w / 2f, 136f, 420f, names[d], $"{waves} groups");
            Txt(s, x + 36f, 212f, w - 72f, 40f, RoomText[0] + "   " + GiftText(a.desc).Replace("\n", "  "), 21, Soft, TextAnchor.MiddleLeft, false);
            var b = Encounters.Waves(a.name, day * 100 + a.id + d, power, waves, 1 + d, a.id % 9);
            Txt(s, x + 36f, 262f, 400f, 40f, "Enemies", 26, Cyan);
            var foes = b.waves[waves - 1];
            float sz = Mathf.Min(150f, (h - 420f));
            for (int i = 0; i < foes.Count; i++)
            {
                float ex = x + 40f + i * (sz + 40f);
                Medallion(s, ex, 308f, sz, Pic(foes[i].icon, "icon_chongwu"), new Color(0.22f, 0.05f, 0.08f), new Color(1f, 0.5f, 0.42f));
                Txt(s, ex - 14f, 312f + sz, sz + 28f, 30f, $"Lv.{foes[i].level} {foes[i].name}", 18, White, TextAnchor.MiddleCenter, true, 11);
                for (int k = 0; k < Mathf.Min(2, foes[i].elements.Length); k++) Img(s, ex + k * 34f, 306f, 34f, 34f, Piece("Pokedex/UI/pdx_ele_" + foes[i].elements[k], 0f), null, true);
            }
            if (team)
            {
                Txt(s, x + w - 440f, 262f, 400f, 40f, "Team-mates (computer)", 24, Cyan);
                for (int i = 0; i < 2; i++)
                {
                    var t = Encounters.Rival(day + i * 3 + a.id, Encounters.MyPower());
                    Medallion(s, x + w - 430f + i * 200f, 308f, 120f, Pic(t.icon, "icon_zhujue"), new Color(0.03f, 0.14f, 0.28f), Cyan);
                    Txt(s, x + w - 460f + i * 200f, 432f, 180f, 30f, t.name, 21, White, TextAnchor.MiddleCenter);
                }
            }
            float by = 136f + h - 210f;
            Flat(s, x + 30f, by, w - 60f, 2f, GlassRim);
            MyRow(s, x + 36f, by + 16f, 86f, Gold);
            Txt(s, x + w - 560f, by + 14f, 520f, 40f, $"Suggested <color=#FFD94D>{power:N0}</color>    Yours <color={(Encounters.MyPower() >= power ? "#58FF88" : "#FF8A80")}>{Encounters.MyPower():N0}</color>", 25, White, TextAnchor.MiddleRight);
            Attempts(s, x + 36f, by + 132f, a);
            Btn(s, x + w - 380f, by + 96f, 340f, 90f, "Enter", Look.Yellow, () =>
            {
                if (!UseTry(a)) return;
                if (team)
                {
                    // One own fighter and the leader of each team-mate
                    GameProgress.Count("teamdungeon");
                    b.mine = Encounters.MyTeam(1);
                    for (int i = 0; i < 2; i++)
                    {
                        var t = Encounters.Rival(day + i * 3 + a.id, Encounters.MyPower());
                        var u = BattleUnit.From(t.team[0], false);
                        u.ai = true;
                        u.owner = t.name;
                        b.mine.Add(u);
                    }
                }
                Fight(b, e =>
                {
                    if (!e.win) return new Loot { gold = 1500 };
                    GameProgress.Count($"dun:{a.id}:{d}");
                    var l = new Loot { gold = 9000 * (d + 1), diamonds = 15 * (d + 1), exp = 180 + 90 * d, monExp = 260 + 260 * d + P.level * 6 };
                    if (a.id == 10001) P.universalShards += 2 + d;
                    if (a.id == 10001) l.note = $"Universal Shards +{2 + d}";
                    Drops(l, new System.Random(), 2 + d, 2 + d);
                    return l;
                });
            }, 36);
        }

        private void MirrorRoom(ActionCfgDto a)
        {
            int won = GameProgress.Today("won:" + a.id);
            float k = 0.80f + 0.06f * won;
            var s = FullScreen(Art("720982019"), White);
            Plate(s, 0f, 0f, W, H, new Color(0.10f, 0.04f, 0.22f, 0.55f), new Color(0.04f, 0.02f, 0.12f, 0.75f));
            RoomHead(s, a, "Khiêu Chiến Gương");
            float d = Mathf.Min(200f, (W - 320f) / 6f - 14f);
            for (int side = 0; side < 2; side++)
            {
                Color c = side == 0 ? new Color(0.45f, 0.85f, 1f) : new Color(0.95f, 0.45f, 1f);
                Txt(s, side == 0 ? 60f : W / 2f + 40f, 170f, W / 2f - 100f, 60f, side == 0 ? P.trainerName : "Mirror " + P.trainerName, 42, c, TextAnchor.MiddleCenter);
                for (int i = 0; i < 3 && i < P.team.Count; i++)
                {
                    float x = (side == 0 ? W * 0.25f : W * 0.75f) - d * 1.5f - 14f + i * (d + 14f);
                    Medallion(s, x, 260f, d, Pic(P.team[i].iconKey, "icon_chongwu"), new Color(0.06f, 0.04f, 0.16f), c);
                    Txt(s, x - 6f, 266f + d, d + 12f, 34f, P.team[i].name, 21, White, TextAnchor.MiddleCenter, true, 11);
                }
            }
            Flat(s, W / 2f - 2f, 160f, 4f, d + 180f, new Color(1f, 1f, 1f, 0.6f));
            float y = 360f + d;
            Txt(s, 0f, y, W, 50f, $"The reflection has <color=#FFD94D>{k * 100f:F0}%</color> of your strength. Every win makes it 6% stronger today.", 27, White, TextAnchor.MiddleCenter, false);
            Txt(s, 0f, y + 54f, W, 44f, $"Beaten today: {won}", 27, Gold, TextAnchor.MiddleCenter);
            Attempts(s, W / 2f - 196f, H - 220f, a);
            Btn(s, W / 2f - 200f, H - 150f, 400f, 100f, "Challenge", Look.Purple, () =>
            {
                if (!UseTry(a)) return;
                var foes = Encounters.MyTeam();
                foreach (var u in foes)
                {
                    u.maxHp = u.hp = (long)(u.maxHp * k);
                    for (int i = 0; i < 6; i++) u.stats[i] = (int)(u.stats[i] * k);
                    u.name = "Mirror " + u.name;
                }
                Fight(new BattleSetup { title = a.name, rival = "Mirror", rivalPower = (int)(Encounters.MyPower() * k), rivalIcon = P.team[0].iconKey, mine = Encounters.MyTeam(), waves = new List<List<BattleUnit>> { foes }, roundLimit = 25, field = 6, fast = true }, e =>
                {
                    if (!e.win) return new Loot { gold = 1500 };
                    GameProgress.Count("won:" + a.id);
                    var l = new Loot { gold = 12000 + won * 2000, diamonds = 20, exp = 200, monExp = 400 };
                    Drops(l, new System.Random(), 2, 4);
                    return l;
                });
            }, 38);
        }

        #endregion

        #region Gyms

        private static readonly (string name, string leader, string element)[] GymList =
        {
            ("Santalune Gym", "Viola", "EInsect"), ("Pewter Gym", "Brock", "ERock"), ("Cerulean Gym", "Misty", "EWater"), ("Vermilion Gym", "Lt. Surge", "EElectric"), ("Celadon Gym", "Erika", "EGrass"), ("Fuchsia Gym", "Koga", "EPoison"), ("Cinnabar Gym", "Blaine", "EFire"), ("Blackthorn Gym", "Clair", "EDragon")
        };

        private void GymRoom(ActionCfgDto a)
        {
            var s = FullScreen(null, White);
            Plate(s, 0f, 0f, W, H, new Color(0.10f, 0.20f, 0.42f), new Color(0.05f, 0.08f, 0.20f));
            RoomHead(s, a, "Khiêu Chiến Võ Đài");
            int open = GameProgress.Total("gymwin"), sel = _picked.ContainsKey("gymr") ? Picked("gymr", 8) : Mathf.Min(7, open);
            const int cols = 4;
            float gw = W - 560f, cw = (gw - 40f - 3f * 16f) / cols, ch = (H - 170f) / 2f - 16f;
            for (int i = 0; i < 8; i++)
            {
                int q = i;
                bool ok = i <= open;
                var c = Box(s, 40f + i % cols * (cw + 16f), 130f + i / cols * (ch + 16f), cw, ch, "Gym");
                Edged(c, 0f, 0f, cw, ch, new Color(0.03f, 0.08f, 0.18f), i == sel ? Gold : ToneOf(GymList[i].element), i == sel ? 6f : 3f);
                Cover(c, 8f, 8f, cw - 16f, ch - 92f, Art(Gyms[i]), ok ? White : new Color(0.35f, 0.38f, 0.45f));
                Txt(c, 8f, ch - 80f, cw - 16f, 40f, GymList[i].name, 24, White, TextAnchor.MiddleCenter);
                Txt(c, 8f, ch - 44f, cw - 16f, 34f, i < open ? "Badge won" : ok ? "Open" : "Locked", 19, i < open ? Lime : ok ? Gold : Soft, TextAnchor.MiddleCenter);
                if (!ok) Img(c, cw / 2f - 36f, ch / 2f - 80f, 72f, 72f, Piece("GameData/Team/team_lock_02", 0f), null, true);
                Click(c, () => Pick("gymr", q));
            }
            var g = GymList[sel];
            float x = W - 490f, w = 450f;
            Glass(s, x, 130f, w, H - 170f);
            Notch(s, x + w / 2f, 130f, 360f, g.name, null, 56f);
            int beaten = GameProgress.Total("gym:" + sel), step = Mathf.Min(3, beaten);
            int power = (int)(28000 * Mathf.Pow(1.38f, sel) * (0.8f + 0.12f * step));
            Img(s, x + w / 2f - 30f, 200f, 60f, 60f, Piece("Pokedex/UI/pdx_ele_" + g.element, 0f), null, true);
            for (int i = 0; i < 4; i++)
            {
                float y = 276f + i * 74f;
                bool done = beaten > i, now = i == step && beaten < 4;
                Plate(s, x + 30f, y, w - 60f, 64f, done ? new Color(0.14f, 0.46f, 0.28f) : now ? new Color(0.72f, 0.46f, 0.10f) : new Color(0.02f, 0.12f, 0.20f), done ? new Color(0.06f, 0.26f, 0.15f) : now ? new Color(0.42f, 0.22f, 0.04f) : new Color(0.02f, 0.08f, 0.14f));
                Txt(s, x + 50f, y, w - 200f, 64f, i < 3 ? $"Gym member {i + 1}" : $"Leader {g.leader}", 25, White);
                Txt(s, x + w - 170f, y, 130f, 64f, done ? "Beaten" : now ? "Next" : "—", 22, done ? Lime : Gold, TextAnchor.MiddleRight);
            }
            Txt(s, x + 30f, 580f, w - 60f, 40f, $"Power needed <color=#FFD94D>{power:N0}</color>", 24, White, TextAnchor.MiddleCenter);
            Txt(s, x + 30f, 620f, w - 60f, 60f, "Every badge opens the matching page of gym skills.", 20, Soft, TextAnchor.UpperCenter, false);
            Attempts(s, x + 30f, H - 220f, a);
            Btn(s, x + 55f, H - 150f, w - 110f, 88f, beaten >= 4 ? "Fight again" : "Challenge", sel <= open ? Look.Yellow : Look.Dark, () =>
            {
                if (sel > open) { _hud.ShowToastMsg("Win the badge before this one first."); return; }
                if (!UseTry(a)) return;
                var r = new System.Random(sel * 100 + step);
                var team = Encounters.TeamOf(r, power, Mathf.Min(3, 1 + sel / 3), 3);
                // The house type leads
                var fit = Encounters.Tier(Mathf.Min(3, 1 + sel / 3)).FindAll(m => Array.IndexOf(m.elements, g.element) >= 0);
                for (int i = 0; i < 2 && fit.Count > 0; i++)
                {
                    var m = PokedexTable.Make(fit[r.Next(fit.Count)], team[i].level, team[i].stars);
                    m.natureId = 0;
                    team[i] = m;
                }
                string who = step < 3 ? "Gym member" : g.leader;
                Fight(new BattleSetup { title = g.name, rival = who, rivalPower = Encounters.PowerOf(team), rivalIcon = team[0].iconKey, mine = Encounters.MyTeam(), waves = new List<List<BattleUnit>> { Encounters.Units(team) }, roundLimit = 25, field = 0, fast = true }, e =>
                {
                    if (!e.win) return new Loot { gold = 1000 };
                    GameProgress.Count("beat:" + g.name);
                    bool badge = false;
                    if (beaten < 4) { GameProgress.Count("gym:" + sel); if (beaten == 3) { GameProgress.Count("gymwin"); GameProgress.Count("gymmaster"); badge = true; } }
                    var l = new Loot { gold = 6000 + sel * 2500, exp = 160 + sel * 30, monExp = 220 + sel * 120, diamonds = badge ? 200 : 10, note = badge ? $"You won the badge of {g.name}!" : "" };
                    Drops(l, new System.Random(), badge ? 4 : 1, 3);
                    return l;
                });
            }, 31);
        }

        #endregion

        #region Wild area

        private static readonly (string name, int gold, float rate, Color c)[] Balls = { ("Poké Ball", 1000, 1f, new Color(1f, 0.45f, 0.42f)), ("Great Ball", 4000, 1.6f, new Color(0.45f, 0.70f, 1f)), ("Ultra Ball", 12000, 2.4f, new Color(1f, 0.85f, 0.30f)) };
        private OwnedMonsterSlot _wild;
        private int _wildHp, _wildTurns, _wildCalm;
        private bool _wildBusy;

        private static int BallCount(int i) => GameProgress.Total("ball:" + i);

        private void NewWild(int region)
        {
            int tier = UnityEngine.Random.value < 0.05f + region * 0.03f ? 3 : UnityEngine.Random.value < 0.25f + region * 0.1f ? 2 : UnityEngine.Random.value < 0.5f ? 1 : 0;
            // First forms and those the table calls catchable
            var l = Encounters.Tier(tier).FindAll(m => tier >= 2 ? PokedexTable.EvolvesFrom(m) == null : m.evoStage <= 1 || Array.IndexOf(m.getWays ?? new string[0], "Mystery Dungeon Capture") >= 0);
            if (l.Count == 0) l = Encounters.Tier(tier);
            _wild = PokedexTable.Make(l[UnityEngine.Random.Range(0, l.Count)], Mathf.Max(3, P.level + UnityEngine.Random.Range(-8, 1)), UnityEngine.Random.Range(0, 3));
            var nats = AuthenticGameDataManager.SkillsPro.natures;
            if (nats.Length > 0) _wild.natureId = nats[UnityEngine.Random.Range(0, nats.Length)].id;
            _wildHp = 100;
            _wildTurns = 8;
            _wildCalm = 0;
        }

        private float CatchChance(int ball)
        {
            float rare = new[] { 0.55f, 0.48f, 0.38f, 0.28f, 0.18f, 0.14f, 0.14f, 0.10f }[PokedexTable.RarityRank(_wild.rarity)];
            return Mathf.Clamp01(rare * Balls[ball].rate * (1.7f - _wildHp / 100f) * (1f + _wildCalm * 0.12f));
        }

        private void WildRoom(ActionCfgDto a)
        {
            if (GameProgress.Total("ballgift") == 0)
            {
                GameProgress.Set("ballgift", 1);
                GameProgress.Count("ball:0", 20);
                GameProgress.Count("ball:1", 5);
                GameProgress.Count("ball:2", 1);
            }
            var s = FullScreen(null, White);
            if (_wild == null)
            {
                Cover(s, 0f, 0f, W, H, Art("3712589288"), new Color(0.85f, 0.88f, 0.92f));
                RoomHead(s, a, "Mê Cung");
                string[] region = { "Meadow", "Old Forest", "Crystal Cave" }, art = { "638893304", "983756486", "2634412539" };
                float cw = (W - 160f) / 3f, ch = H - 380f;
                for (int i = 0; i < 3; i++)
                {
                    int q = i;
                    bool ok = P.level >= 1 + i * 20;
                    var c = Box(s, 40f + i * (cw + 40f), 140f, cw, ch, "Region");
                    Edged(c, 0f, 0f, cw, ch, new Color(0.02f, 0.10f, 0.12f), new Color(0.45f, 0.90f, 0.60f), 5f);
                    Cover(c, 12f, 12f, cw - 24f, ch - 150f, Art(art[i]), ok ? White : new Color(0.4f, 0.42f, 0.5f));
                    Txt(c, 12f, ch - 134f, cw - 24f, 46f, region[i], 34, White, TextAnchor.MiddleCenter);
                    Btn(c, cw / 2f - 140f, ch - 84f, 280f, 70f, ok ? "Explore" : $"Lv.{1 + i * 20}", ok ? Look.Yellow : Look.Dark, () =>
                    {
                        if (!ok) { _hud.ShowToastMsg($"Reach trainer level {1 + q * 20} first."); return; }
                        if (!UseTry(a)) return;
                        GameProgress.Count("safari");
                        _region = q;
                        NewWild(q);
                        Reopen();
                    }, 29);
                }
                float y = H - 216f;
                Plate(s, 0f, y, W, 216f, new Color(0f, 0.08f, 0.10f, 0.75f), new Color(0f, 0.04f, 0.06f, 0.95f));
                Attempts(s, 50f, y + 30f, a);
                Txt(s, 50f, y + 96f, 460f, 90f, $"Caught so far <color=#FFD94D>{GameProgress.Total("caught")}</color>\nStorage {P.storage.Count}/{P.storageCap}", 25, White);
                for (int i = 0; i < 3; i++)
                {
                    int q = i;
                    float bx = 540f + i * Mathf.Min(420f, (W - 580f) / 3f);
                    Img(s, bx, y + 36f, 96f, 96f, Piece("Pokedex/UI/pdx_btn_pokeball_gold", 0f), Balls[i].c, true);
                    Txt(s, bx + 104f, y + 34f, 240f, 40f, $"{Balls[i].name}  x{BallCount(i)}", 23, White);
                    Btn(s, bx + 104f, y + 80f, 220f, 58f, $"5 for {Balls[i].gold * 5:N0}", Look.Cyan, () =>
                    {
                        if (!PayGold(Balls[q].gold * 5)) return;
                        GameProgress.Count("ball:" + q, 5);
                        Done($"Bought 5 {Balls[q].name}s.");
                    }, 20);
                }
                return;
            }
            LineUp(s, "wild" + _wild.GetHashCode(), new[] { 1, 6, 6 }[_region], () => new List<BattleUnit> { BattleUnit.From(_wild, false) }, new[] { 0f }, 1.7f);
            RoomHead(s, a, "Mê Cung");
            Plate(s, W / 2f - 330f, 116f, 660f, 100f, new Color(0.02f, 0.08f, 0.16f, 0.85f), new Color(0.02f, 0.05f, 0.12f, 0.85f), 30f, 30f, 0f, 0f);
            Txt(s, W / 2f - 300f, 120f, 600f, 44f, $"{_wild.name}  <size=22>Lv.{_wild.level}   <color=#FFD94D>{_wild.rarity}</color></size>", 32, White, TextAnchor.MiddleCenter);
            Bar(s, W / 2f - 260f, 172f, 520f, 24f, _wildHp / 100f, _wildHp > 50 ? new Color(0.35f, 0.92f, 0.40f) : _wildHp > 20 ? new Color(1f, 0.78f, 0.22f) : new Color(1f, 0.35f, 0.28f), new Color(0f, 0.04f, 0.08f));
            Txt(s, W / 2f - 260f, 170f, 520f, 28f, $"HP {_wildHp}%     Turns left {_wildTurns}", 19, White, TextAnchor.MiddleCenter);
            if (P.ownedPetIds.Contains(_wild.petId)) Txt(s, W / 2f + 340f, 126f, 200f, 60f, "Already in the Pokédex", 20, Lime);

            float by = H - 250f;
            Plate(s, 0f, by, W, 250f, new Color(0f, 0.04f, 0.10f, 0.25f), new Color(0f, 0.03f, 0.08f, 0.92f));
            // Timing bar: the middle is best
            float mw = 520f, mx = W / 2f - mw / 2f;
            Plate(s, mx, by - 46f, mw, 26f, new Color(0.85f, 0.25f, 0.22f), new Color(0.60f, 0.12f, 0.12f));
            Plate(s, mx + mw * 0.25f, by - 46f, mw * 0.5f, 26f, new Color(1f, 0.80f, 0.25f), new Color(0.85f, 0.55f, 0.10f));
            Plate(s, mx + mw * 0.42f, by - 46f, mw * 0.16f, 26f, new Color(0.40f, 0.95f, 0.45f), new Color(0.16f, 0.65f, 0.25f));
            var holder = Box(s, mx, by - 54f, mw, 42f, "Swing");
            var mark = Flat(holder, 0f, 0f, 8f, 42f, White).gameObject.AddComponent<SwingMarker>();
            mark.width = mw - 8f;
            for (int i = 0; i < 3; i++)
            {
                int q = i;
                var c = Box(s, W / 2f - 270f + i * 184f, by + 10f, 172f, 220f, "Ball");
                Medallion(c, 16f, 0f, 140f, Piece("Pokedex/UI/pdx_btn_pokeball_gold", 0f), new Color(0.04f, 0.10f, 0.20f, 0.9f), Balls[i].c);
                Txt(c, 0f, 142f, 172f, 34f, $"{Balls[i].name} x{BallCount(i)}", 20, White, TextAnchor.MiddleCenter);
                Txt(c, 0f, 176f, 172f, 34f, $"up to {CatchChance(i) * 100f:F0}%", 20, Balls[i].c, TextAnchor.MiddleCenter);
                Click(c, () => Throw(q, mark.Accuracy));
            }
            void Tool(float x, string icon, string name, string note, Action act)
            {
                var c = Box(s, x, by + 26f, 160f, 190f, "Tool");
                Medallion(c, 24f, 0f, 112f, Pic(icon), new Color(0.04f, 0.10f, 0.20f, 0.9f), new Color(0.70f, 0.85f, 0.95f));
                Txt(c, 0f, 116f, 160f, 32f, name, 22, White, TextAnchor.MiddleCenter);
                Txt(c, 0f, 146f, 160f, 28f, note, 17, Soft, TextAnchor.MiddleCenter, false);
                Click(c, act);
            }
            Tool(W / 2f - 620f, "icon_jixianduizhan", "Throw stone", "HP down", () => { if (_wildBusy) return; _wildHp = Mathf.Max(5, _wildHp - UnityEngine.Random.Range(18, 34)); WildTurn("It got weaker."); });
            Tool(W / 2f - 450f, "icon_haoyou", "Offer berry", "Calmer", () => { if (_wildBusy) return; _wildCalm = Mathf.Min(4, _wildCalm + 1); WildTurn("It looks happier."); });
            Tool(W / 2f + 310f, "icon_yewaimaoxian", "Run", "Leave it", () => { if (_wildBusy) return; _wild = null; DropLineUp(); Reopen(); });
        }
        private int _region;

        private void WildTurn(string msg)
        {
            _wildTurns--;
            if (_wildTurns <= 0)
            {
                _hud.ShowToastMsg($"{_wild.name} ran away!");
                _wild = null;
                DropLineUp();
            }
            else _hud.ShowToastMsg(msg);
            Reopen();
        }

        private void Throw(int ball, float accuracy)
        {
            if (_wildBusy || _wild == null) return;
            if (BallCount(ball) <= 0) { _hud.ShowToastMsg($"No {Balls[ball].name} left."); return; }
            if (P.storage.Count >= P.storageCap && P.team.Count >= 6) { _hud.ShowToastMsg("Your storage is full. Make room in the warehouse."); return; }
            GameProgress.Count("ball:" + ball, -1);
            float k = accuracy > 0.84f ? 1f : accuracy > 0.5f ? 0.75f : 0.4f;
            bool got = UnityEngine.Random.value < CatchChance(ball) * k;
            _hud.StartCoroutine(ThrowBall(ball, got, accuracy > 0.84f ? "Perfect throw!" : accuracy > 0.5f ? "Good throw." : "Weak throw."));
        }

        private IEnumerator ThrowBall(int ball, bool got, string word)
        {
            _wildBusy = true;
            var root = _root;
            string feature = _feature;
            var b = Img(root, W / 2f - 50f, H - 250f, 100f, 100f, Piece("Pokedex/UI/pdx_btn_pokeball_gold", 0f), Balls[ball].c, true).rectTransform;
            b.pivot = new Vector2(0.5f, 0.5f);
            Vector2 from = new Vector2(W / 2f, -(H - 200f)), to = new Vector2(W / 2f, -H * 0.48f);
            for (float t = 0f; t < 1f && b != null; t += Time.unscaledDeltaTime / 0.45f)
            {
                b.anchoredPosition = Vector2.Lerp(from, to, t) + new Vector2(0f, Mathf.Sin(t * Mathf.PI) * 200f);
                b.localRotation = Quaternion.Euler(0f, 0f, t * 720f);
                yield return null;
            }
            var unit = _lineStage != null ? BodyOf(0) : null;
            float size = 1.7f;
            BattleStage.Body body = null;
            if (unit != null) { body = _lineStage.bodies[unit]; _lineStage.StartCoroutine(_lineStage.Burst(unit, Balls[ball].c, 2.4f)); }
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.25f) { if (body != null) body.scale = size * (1f - t); yield return null; }
            if (body != null) body.scale = 0.001f;
            for (int i = 0; i < 3 && b != null; i++)
            {
                for (float t = 0f; t < 1f && b != null; t += Time.unscaledDeltaTime / 0.4f) { b.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * Mathf.PI * 2f) * 28f); yield return null; }
                if (!got && i == 1) break;
            }
            _wildBusy = false;
            if (b == null || _wild == null || _feature != feature)
            {
                if (body != null) body.scale = size;
                yield break;
            }
            if (!got)
            {
                if (body != null) body.scale = size;
                WildTurn($"{word} But {_wild.name} broke free!");
                yield break;
            }
            var mon = _wild;
            _wild = null;
            DropLineUp();
            GameProgress.Count("caught");
            GameProgress.AddPokemon(mon);
            GameProgress.GainExp(80);
            P.gold += 2000;
            _gifts.Clear();
            _gifts.Add((mon.iconKey, mon.name, 1));
            _wonIn = _feature;
            Done($"{word} {mon.name} was caught!");
        }

        #endregion

        #region Training base

        private const int TrainMinutes = 30;

        private static int NowMinutes => (int)DateTime.UtcNow.Subtract(new DateTime(2024, 1, 1)).TotalMinutes;

        private OwnedMonsterSlot ById(int hash) => P.team.Find(m => m.petId == hash) ?? P.storage.Find(m => m.petId == hash);

        /// <summary>Six stations on a map. A Pokémon left there for half an hour comes back with better training values.</summary>
        private void TrainingRoom(ActionCfgDto a)
        {
            var s = FullScreen(Art("3536767293"), new Color(0.92f, 0.92f, 0.95f));
            RoomHead(s, a, "Căn Cứ Huấn Luyện");
            var spots = new[] { new Vector2(0.17f, 0.34f), new Vector2(0.38f, 0.24f), new Vector2(0.60f, 0.33f), new Vector2(0.24f, 0.62f), new Vector2(0.45f, 0.54f), new Vector2(0.66f, 0.62f) };
            for (int i = 0; i + 1 < spots.Length; i++) Line(s, spots[i].x * W, spots[i].y * H, spots[i + 1].x * W, spots[i + 1].y * H, 6f, new Color(1f, 0.35f, 0.25f, 0.7f));
            int sel = Picked("spot", 6);
            for (int i = 0; i < 6; i++)
            {
                int q = i;
                int pet = GameProgress.Total("train:" + i), left = TrainMinutes - (NowMinutes - GameProgress.Total("trainat:" + i));
                var m = pet > 0 ? ById(pet) : null;
                var c = Box(s, spots[i].x * W - 95f, spots[i].y * H - 75f, 190f, 200f, "Spot");
                Medallion(c, 25f, 0f, 140f, m != null ? Pic(m.iconKey, "icon_chongwu") : Piece("GameData/Team/team_plus", 0f), new Color(0.05f, 0.14f, 0.26f, 0.95f), i == sel ? Gold : m != null && left <= 0 ? Lime : Cyan);
                Plate(c, 0f, 142f, 190f, 54f, new Color(0.02f, 0.08f, 0.18f, 0.9f), new Color(0.02f, 0.08f, 0.18f, 0.9f), 0f, 0f, 20f, 20f);
                Txt(c, 6f, 142f, 178f, 28f, MonStats.Names[i], 21, i == sel ? Gold : White, TextAnchor.MiddleCenter);
                Txt(c, 6f, 168f, 178f, 26f, m == null ? "Free" : left <= 0 ? "Ready!" : left + " min", 19, m != null && left <= 0 ? Lime : Soft, TextAnchor.MiddleCenter);
                Click(c, () => Pick("spot", q));
            }
            const float pw = 440f;
            float x = W - pw - 30f, h = H - 160f;
            Glass(s, x, 126f, pw, h);
            Notch(s, x + pw / 2f, 126f, 300f, MonStats.Names[sel], null, 54f);
            int here = GameProgress.Total("train:" + sel), wait = TrainMinutes - (NowMinutes - GameProgress.Total("trainat:" + sel));
            var mon = here > 0 ? ById(here) : null;
            if (mon != null)
            {
                Medallion(s, x + pw / 2f - 90f, 200f, 180f, Pic(mon.iconKey, "icon_chongwu"), new Color(0.03f, 0.14f, 0.24f), Gold);
                Txt(s, x + 20f, 392f, pw - 40f, 44f, mon.name, 30, White, TextAnchor.MiddleCenter);
                Bar(s, x + 50f, 452f, pw - 100f, 26f, 1f - Mathf.Max(0, wait) / (float)TrainMinutes, Lime, new Color(0f, 0.06f, 0.10f));
                Txt(s, x + 20f, 488f, pw - 40f, 40f, wait <= 0 ? "Training finished" : $"{wait} minutes to go", 24, Soft, TextAnchor.MiddleCenter);
                Btn(s, x + 60f, H - 150f, pw - 120f, 84f, wait <= 0 ? "Collect" : "Finish now (20 Dia)", wait <= 0 ? Look.Yellow : Look.Cyan, () =>
                {
                    if (wait > 0 && !PayDiamonds(20)) return;
                    mon.effort[sel] = Mathf.Min(100, mon.effort[sel] + 4);
                    GameProgress.GainMonExp(mon, 400);
                    GameProgress.Set("train:" + sel, 0);
                    GameProgress.Count("mode:" + a.name);
                    Done($"{mon.name}: {MonStats.Names[sel]} training +4 and 400 EXP.");
                }, 25);
                return;
            }
            Txt(s, x + 20f, 190f, pw - 40f, 40f, "Choose who trains here", 24, Soft, TextAnchor.MiddleCenter);
            var all = new List<OwnedMonsterSlot>(P.team);
            all.AddRange(P.storage);
            for (int i = 0; i < 6; i++) { int busy = GameProgress.Total("train:" + i); if (busy > 0) all.RemoveAll(m => m.petId == busy); }
            Grid(s, x + 24f, 240f, pw - 36f, h - 140f, all.Count, 3, 156f, 10f, (c, i, cw) =>
            {
                Medallion(c, (cw - 100f) / 2f, 0f, 100f, Pic(all[i].iconKey, "icon_chongwu"), new Color(0.03f, 0.14f, 0.24f), Cyan);
                Txt(c, 0f, 102f, cw, 26f, all[i].name, 17, White, TextAnchor.MiddleCenter, true, 10);
                Txt(c, 0f, 126f, cw, 24f, $"{all[i].effort[sel]}/100", 17, Gold, TextAnchor.MiddleCenter);
                Click(c, () =>
                {
                    if (all[i].effort[sel] >= 100) { _hud.ShowToastMsg("This value is already at its best."); return; }
                    GameProgress.Set("train:" + sel, all[i].petId);
                    GameProgress.Set("trainat:" + sel, NowMinutes);
                    Done($"{all[i].name} started training.", false);
                });
            });
        }

        #endregion
    }
}
