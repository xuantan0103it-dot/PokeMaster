using System;
using System.Collections;
using System.Collections.Generic;
using PokeMaster.Battle;
using PokeMaster.Data;
using PokeMaster.Network;
using UnityEngine;
using UnityEngine.UI;

namespace PokeMaster.UI
{
    /// <summary>What a battle or an expedition brings home.</summary>
    public class Loot
    {
        public int gold, diamonds, exp, monExp;
        public string note = "";
        public readonly List<(string icon, string name, int num)> items = new List<(string icon, string name, int num)>();
        public string nextLabel;
        public Action next;
        public OwnedMonsterSlot caught;
    }

    /// <summary>
    /// The battle screen, laid out like the original: pause, speed and auto left; names or the boss bar on top; the order of
    /// turns right; the log bottom left; four hexagonal moves bottom right.
    /// </summary>
    public partial class AuthenticFeatureWindowBuilder
    {
        public static bool InBattle => _battle != null;
        private static BattleScreen _battle;

        /// <summary>Runs a battle over the whole screen. <paramref name="settle"/> books the result and says what was won.</summary>
        public void Fight(BattleSetup setup, Func<BattleEngine, Loot> settle)
        {
            if (_battle != null) return;
            if (setup.mine.Count == 0) { _hud.ShowToastMsg("Put at least one Pokémon in your team first."); return; }
            DropLineUp();
            var go = new GameObject("BattleScreen");
            var rt = go.AddComponent<RectTransform>();
            rt.SetParent(_hud.transform, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            _battle = go.AddComponent<BattleScreen>();
            _battle.Open(this, setup, settle);
        }

        /// <summary>Adds the loot to the player and gives the fighters their experience.</summary>
        private static void Book(Loot l)
        {
            P.gold += l.gold;
            P.diamonds += l.diamonds;
            if (l.exp > 0) GameProgress.GainExp(l.exp);
            if (l.monExp > 0) foreach (var m in P.team) GameProgress.GainMonExp(m, l.monExp);
            foreach (var i in l.items) Receive(i.name, i.num);
            if (l.caught != null) GameProgress.AddPokemon(l.caught);
            AuthenticGameDataManager.NotifyPlayerStateChanged();
            GameServerClient.Instance?.SyncPlayerToServer();
        }

        /// <summary>Random useful items; better ones with a higher grade.</summary>
        private static void Drops(Loot l, System.Random r, int count, int grade)
        {
            if (_drops == null)
            {
                _drops = new List<BagItemDto>();
                foreach (var it in AuthenticGameDataManager.Bag.items)
                    if (it != null && !string.IsNullOrEmpty(it.iconKey) && !string.IsNullOrEmpty(it.name) && (it.category == "tieu_hao" || it.category == "da_tien_hoa" || it.category == "ruong_trung" || it.category == "manh_pokemon" || it.name.StartsWith("Exp Shard"))) _drops.Add(it);
            }
            for (int i = 0; i < count && _drops.Count > 0; i++)
            {
                BagItemDto best = null;
                // Two tries, the one nearer to the wanted quality stays
                for (int t = 0; t < 3; t++)
                {
                    var it = _drops[r.Next(_drops.Count)];
                    if (best == null || Mathf.Abs(it.quality - grade) < Mathf.Abs(best.quality - grade)) best = it;
                }
                l.items.Add((best.iconKey, best.name, best.quality <= 2 ? r.Next(2, 6) : 1));
            }
        }
        private static List<BagItemDto> _drops;

        private static readonly Dictionary<string, Color> TypeTone = new Dictionary<string, Color>
        {
            { "ENormal", new Color(0.80f, 0.78f, 0.70f) }, { "EFire", new Color(1f, 0.45f, 0.12f) }, { "EWater", new Color(0.25f, 0.60f, 1f) }, { "EElectric", new Color(1f, 0.90f, 0.20f) }, { "EGrass", new Color(0.35f, 0.90f, 0.30f) },
            { "EIce", new Color(0.55f, 0.95f, 1f) }, { "EFight", new Color(0.95f, 0.35f, 0.25f) }, { "EPoison", new Color(0.75f, 0.30f, 0.90f) }, { "EOverground", new Color(0.85f, 0.65f, 0.30f) }, { "EFly", new Color(0.65f, 0.80f, 1f) },
            { "ESuperPower", new Color(1f, 0.40f, 0.75f) }, { "EInsect", new Color(0.70f, 0.85f, 0.15f) }, { "ERock", new Color(0.75f, 0.62f, 0.38f) }, { "EGhost", new Color(0.55f, 0.40f, 0.95f) }, { "EDragon", new Color(0.40f, 0.45f, 1f) },
            { "EEvil", new Color(0.55f, 0.35f, 0.50f) }, { "ESteel", new Color(0.72f, 0.80f, 0.90f) }, { "ESprite", new Color(1f, 0.62f, 0.90f) }
        };
        private static Color ToneOf(string element) => element != null && TypeTone.TryGetValue(element, out var c) ? c : new Color(0.9f, 0.9f, 0.9f);

        private static readonly string[] Tips =
        {
            "Water beats Fire, Fire beats Grass, Grass beats Water. Match the element before a hard stage.",
            "A Pokémon in slots 4–6 lends 20% of its stats to the fighter in front of it.",
            "Every action fills 25 rage. At 100 the first, golden move is ready.",
            "Weaken a wild Pokémon before throwing the ball: the less HP, the better the chance.",
            "Moves have their own levels. Spend skill points on the Skill page of a Pokémon.",
            "Bosses cannot be stunned. Bring damage and a healer.",
            "A stage gives four stars when nobody faints and you are quick."
        };

#if CLIENT_UI_SHOTS
        public static void TestCloseBattle() { if (_battle != null) { UnityEngine.Object.DestroyImmediate(_battle.gameObject); _battle = null; } }
        public static void TestAuto(bool auto, int speed, bool redraw = true) => _battle?.Test(auto, speed, redraw);
        public static bool TestEnded => _battle != null && _battle.Ended;
#endif
        /// <summary>One running battle.</summary>
        private class BattleScreen : MonoBehaviour
        {
            private AuthenticFeatureWindowBuilder b;
            private BattleSetup _setup;
            private BattleEngine _eng;
            private BattleStage _stage;
            private Func<BattleEngine, Loot> _settle;
            private RectTransform _rt, _top, _bars, _float, _skills, _order, _side;
            private RawImage _view;
            private Text _logText, _roundText, _clock, _bossText, _damageText;
            private RectTransform _bossFill;
            private float W, H;
            private static bool _auto;
            private static int _speed = 1;
            private bool _paused, _skip, _ended;
            private BattleUnit _turn, _aim;
            private BattleMove _chosen;
            private readonly List<string> _log = new List<string>();
            private readonly Dictionary<BattleUnit, Tag> _tags = new Dictionary<BattleUnit, Tag>();
            private readonly Dictionary<BattleUnit, long> _shown = new Dictionary<BattleUnit, long>();

            private class Tag { public RectTransform box, fill, rage, marks, aim; public float width; }

            public void Open(AuthenticFeatureWindowBuilder owner, BattleSetup s, Func<BattleEngine, Loot> settle)
            {
                b = owner;
                _setup = s;
                _settle = settle;
                _rt = (RectTransform)transform;
                var img = gameObject.AddComponent<Image>();
                img.color = new Color(0.02f, 0.03f, 0.07f);
                Canvas.ForceUpdateCanvases();
                W = _rt.rect.width;
                H = _rt.rect.height;
                StartCoroutine(Run());
            }

            private RectTransform Layer(string n)
            {
                var r = Box(_rt, 0f, 0f, W, H, n);
                return r;
            }

            #region Loading

            private IEnumerator Run()
            {
                var load = Layer("Loading");
                string[] art = { "638893304", "1589274796", "3712589288", "2634412539" };
                Cover(load, 0f, 0f, W, H, Art(art[UnityEngine.Random.Range(0, art.Length)]));
                Plate(load, 0f, H - 170f, W, 170f, new Color(0f, 0f, 0f, 0.35f), new Color(0f, 0f, 0f, 0.85f));
                b.Txt(load, 0f, 60f, W, 90f, _setup.title, 56, White, TextAnchor.MiddleCenter);
                int n = _setup.mine.Count;
                for (int i = 0; i < n; i++) b.Medallion(load, W / 2f - n * 90f + i * 180f + 10f, H / 2f - 80f, 160f, b.Pic(_setup.mine[i].icon, "icon_chongwu"), new Color(0.03f, 0.12f, 0.24f, 0.9f), Gold);
                var pct = b.Txt(load, W - 190f, H - 128f, 130f, 44f, "0%", 30, White, TextAnchor.MiddleRight);
                Panel(load, 60f, H - 116f, W - 270f, 20f, new Color(1f, 1f, 1f, 0.25f), 2f);
                var fill = Panel(load, 60f, H - 116f, 20f, 20f, new Color(0.35f, 0.70f, 1f), 2f);
                b.Txt(load, 60f, H - 84f, W - 120f, 50f, $"<color=#FFD94D>Tips:</color> {Tips[UnityEngine.Random.Range(0, Tips.Length)]}", 25, White, TextAnchor.MiddleCenter, false);
                void Show(float k) { pct.text = Mathf.RoundToInt(k * 100f) + "%"; fill.sizeDelta = new Vector2(Mathf.Max(20f, (W - 270f) * k), 20f); }
                yield return null;
                yield return null;

                _stage = new GameObject("BattleStageDriver").AddComponent<BattleStage>();
                _stage.Setup(_setup.field);
                Show(0.15f);
                yield return null;
                _eng = new BattleEngine(_setup);
                var first = new List<BattleEvent>();
                _eng.Begin(first);
                var units = new List<BattleUnit>(_eng.All);
                for (int i = 0; i < units.Count; i++)
                {
                    _stage.Spawn(units[i]);
                    Show(0.15f + 0.8f * (i + 1) / units.Count);
                    yield return null;
                }
                Show(1f);
                yield return new WaitForSecondsRealtime(0.25f);
                Destroy(load.gameObject);
                BuildHud();
                foreach (var u in units) AddTag(u);
                yield return Play(first);
                yield return Loop();
                yield return Finish();
            }

            #endregion

            #region Frame

            private void BuildHud()
            {
                foreach (Transform c in _rt) Destroy(c.gameObject);
                _tags.Clear();
                W = _rt.rect.width;
                H = _rt.rect.height;
                _view = Layer("Field").gameObject.AddComponent<RawImage>();
                _view.texture = _stage.Texture;
                _bars = Layer("Bars");
                _float = Layer("Numbers");
                _top = Layer("Frame");
                Plate(_top, 0f, 0f, W, 130f, new Color(0f, 0.03f, 0.10f, 0.65f), new Color(0f, 0.03f, 0.10f, 0f));
                Plate(_top, 0f, H - 260f, W, 260f, new Color(0f, 0.02f, 0.08f, 0f), new Color(0f, 0.02f, 0.08f, 0.70f));

                _side = Box(_top, 0f, 0f, 160f, 420f, "Left");
                Side();
                if (_setup.bossRun) BossBar(); else Versus();
                Round_(W - 150f, 18f, 128f, 56f, "Skip", new Color(0.12f, 0.45f, 0.62f), () => { _skip = true; _chosen = null; });
                _order = Box(_top, W - 118f, 96f, 118f, H - 380f, "Order");
                _skills = Box(_top, W - 780f, H - 236f, 780f, 236f, "Moves");
                _logText = b.Txt(_top, 34f, H - 158f, Mathf.Min(760f, W - 830f), 140f, string.Join("\n", _log), 22, White, TextAnchor.LowerLeft, false, 15);
                Order();
            }

            private void Side()
            {
                if (_side == null || _ended) return;
                foreach (Transform c in _side) Destroy(c.gameObject);
                (string t, bool on, Action a)[] bs =
                {
                    (_paused ? "▶" : "II", _paused, () => { _paused = !_paused; Side(); PausePanel(); }), ("x" + _speed, _speed > 1, () => { _speed = _speed % 3 + 1; Side(); }),
                    ("Auto", _auto, () => { _auto = !_auto; Side(); if (_auto && _turn != null) _chosen = null; })
                };
                for (int i = 0; i < bs.Length; i++)
                {
                    var x = Box(_side, 22f, 18f + i * 104f, 92f, 92f, "SideBtn");
                    Cutout(x, 0f, 0f, 92f, 92f, bs[i].on ? new Color(1f, 0.80f, 0.28f) : new Color(0.12f, 0.50f, 0.62f), bs[i].on ? new Color(0.85f, 0.48f, 0.08f) : new Color(0.04f, 0.24f, 0.36f), bs[i].on ? White : new Color(0.50f, 0.92f, 1f), 4f, 28f, 28f);
                    b.Txt(x, 0f, 0f, 92f, 92f, bs[i].t, i == 2 ? 27 : 34, bs[i].on ? GoldText : White, TextAnchor.MiddleCenter);
                    Click(x, bs[i].a);
                }
            }

            private RectTransform Round_(float x, float y, float w, float h, string t, Color c, Action a)
            {
                var r = Box(_top, x, y, w, h, "TopBtn");
                Cutout(r, 0f, 0f, w, h, c, new Color(c.r * 0.45f, c.g * 0.45f, c.b * 0.5f), new Color(0.55f, 0.92f, 1f), 3f, 16f, 16f);
                b.Txt(r, 0f, 0f, w, h, t, 25, White, TextAnchor.MiddleCenter);
                Click(r, a);
                return r;
            }

            private void Versus()
            {
                float cx = W / 2f;
                bool duel = _setup.rival != "";
                string right = duel ? _setup.rival : _setup.title;
                Plate(_top, cx - 520f, 14f, 400f, 50f, new Color(0.16f, 0.52f, 0.92f, 0.92f), new Color(0.05f, 0.20f, 0.48f, 0.92f), 0f, 0f, 40f, 0f);
                Plate(_top, cx + 120f, 14f, 400f, 50f, new Color(0.90f, 0.32f, 0.26f, 0.92f), new Color(0.46f, 0.08f, 0.10f, 0.92f), 0f, 0f, 0f, 40f);
                b.Txt(_top, cx - 500f, 14f, 350f, 50f, P.trainerName, 26, White, TextAnchor.MiddleCenter);
                b.Txt(_top, cx + 160f, 14f, 350f, 50f, right, 26, White, TextAnchor.MiddleCenter);
                b.Txt(_top, cx - 500f, 64f, 350f, 36f, $"Power {Encounters.MyPower():N0}", 21, Gold, TextAnchor.MiddleCenter);
                if (duel) b.Txt(_top, cx + 160f, 64f, 350f, 36f, $"Power {_setup.rivalPower:N0}", 21, Gold, TextAnchor.MiddleCenter);
                b.Medallion(_top, cx - 138f, 4f, 88f, b.Pic("icon_zhujue"), new Color(0.05f, 0.18f, 0.42f), new Color(0.45f, 0.80f, 1f));
                b.Medallion(_top, cx + 50f, 4f, 88f, b.Pic(duel ? _setup.rivalIcon : _eng.foes[0].icon, "icon_chongwu"), new Color(0.40f, 0.06f, 0.08f), new Color(1f, 0.55f, 0.45f));
                b.Txt(_top, cx - 50f, 0f, 100f, 74f, "VS", 48, Gold, TextAnchor.MiddleCenter);
                _roundText = b.Txt(_top, cx - 160f, 96f, 320f, 34f, "", 22, White, TextAnchor.MiddleCenter);
                _clock = b.Txt(_top, cx - 60f, 70f, 120f, 34f, "", 24, Cyan, TextAnchor.MiddleCenter);
                Rounds();
            }

            private void BossBar()
            {
                var boss = _eng.foes[0];
                float w = Mathf.Min(980f, W - 560f), x = (W - w) / 2f;
                b.Medallion(_top, x - 50f, 10f, 108f, b.Pic(boss.icon, "icon_shijieboss"), new Color(0.35f, 0.05f, 0.08f), new Color(1f, 0.62f, 0.30f));
                b.Txt(_top, x + 70f, 8f, w * 0.6f, 36f, $"{boss.name}   <size=20>Lv.{boss.level}</size>", 27, White);
                Panel(_top, x + 62f, 48f, w - 62f, 32f, new Color(0.12f, 0.02f, 0.03f, 0.92f), 2f);
                _bossFill = Panel(_top, x + 66f, 52f, w - 70f, 24f, new Color(1f, 0.30f, 0.18f), 2f);
                _bossText = b.Txt(_top, x + 62f, 48f, w - 62f, 32f, "", 21, White, TextAnchor.MiddleCenter);
                _roundText = b.Txt(_top, x + 70f, 82f, 300f, 34f, "", 22, White);
                _damageText = b.Txt(_top, x + w - 420f, 82f, 420f, 34f, "", 23, Gold, TextAnchor.MiddleRight);
                _clock = b.Txt(_top, x + w - 160f, 8f, 160f, 36f, "", 24, Cyan, TextAnchor.MiddleRight);
                Rounds();
                Boss();
            }

            private void Boss()
            {
                if (_bossFill == null || _eng.foes.Count == 0) return;
                var boss = _eng.foes[0];
                long hp = _shown.TryGetValue(boss, out long v) ? v : boss.hp;
                float w = Mathf.Min(980f, W - 560f) - 70f;
                _bossFill.sizeDelta = new Vector2(Mathf.Max(6f, w * (float)(hp / (double)boss.maxHp)), 24f);
                _bossText.text = $"{hp:N0} / {boss.maxHp:N0}";
                _damageText.text = $"Damage  {boss.maxHp - hp:N0}";
            }

            private void Rounds()
            {
                if (_roundText == null) return;
                string w = _setup.waves.Count > 1 ? $"Group {_eng.wave + 1}/{_setup.waves.Count}   ·   " : "";
                _roundText.text = $"{w}Round {_eng.round}/{_setup.roundLimit}";
            }

            private void AddTag(BattleUnit u)
            {
                _shown[u] = u.hp;
                if (_setup.bossRun && u.boss) return;
                float w = u.boss ? 230f : 150f;
                var t = new Tag { width = w, box = Box(_bars, 0f, 0f, w, 64f, "Tag") };
                b.Txt(t.box, -30f, -4f, w + 60f, 26f, $"Lv.{u.level} {u.name}", 17, White, TextAnchor.MiddleCenter, true, 11);
                Flat(t.box, 0f, 24f, w, 13f, new Color(0f, 0f, 0f, 0.8f));
                t.fill = (RectTransform)Flat(t.box, 2f, 26f, w - 4f, 9f, u.side == 0 ? new Color(0.35f, 0.95f, 0.35f) : new Color(1f, 0.32f, 0.26f)).transform;
                Flat(t.box, 0f, 38f, w, 6f, new Color(0f, 0f, 0f, 0.8f));
                t.rage = (RectTransform)Flat(t.box, 1f, 39f, w - 2f, 4f, new Color(1f, 0.80f, 0.20f)).transform;
                t.marks = Box(t.box, 0f, 46f, w, 20f, "Marks");
                if (u.side == 1)
                {
                    t.aim = Box(_bars, 0f, 0f, 200f, 200f, "Aim");
                    Click(t.aim, () => { _aim = u; Aims(); });
                    Brackets(t.aim, 10f, 10f, 180f, 180f, 44f, 6f, new Color(1f, 0.85f, 0.30f));
                }
                _tags[u] = t;
                Refresh(u);
                Aims();
            }

            private void DropTag(BattleUnit u)
            {
                if (!_tags.TryGetValue(u, out var t)) return;
                Destroy(t.box.gameObject);
                if (t.aim != null) Destroy(t.aim.gameObject);
                _tags.Remove(u);
            }

            private void Aims()
            {
                foreach (var kv in _tags)
                    if (kv.Value.aim != null)
                        foreach (Transform c in kv.Value.aim) c.gameObject.SetActive(kv.Key == _aim && _turn != null && !_auto);
            }

            private void Refresh(BattleUnit u)
            {
                if (_setup.bossRun && u.boss) { Boss(); return; }
                if (!_tags.TryGetValue(u, out var t)) return;
                float k = Mathf.Clamp01((float)(_shown[u] / (double)u.maxHp));
                t.fill.sizeDelta = new Vector2((t.width - 4f) * k, 9f);
                t.rage.sizeDelta = new Vector2((t.width - 2f) * u.rage / 100f, 4f);
                foreach (Transform c in t.marks) Destroy(c.gameObject);
                int n = 0;
                foreach (var s in u.status)
                {
                    if (s.rounds > 900 || n >= 5) continue;
                    var box = Flat(t.marks, n * 30f, 2f, 28f, 18f, s.Good ? new Color(0.10f, 0.45f, 0.80f, 0.95f) : new Color(0.72f, 0.12f, 0.20f, 0.95f)).rectTransform;
                    b.Txt(box, 0f, 0f, 28f, 18f, Short(s), 12, White, TextAnchor.MiddleCenter, true, 8);
                    n++;
                }
            }

            private static string Short(Status s)
            {
                if (s.kind != Fx.Stat) return new[] { "STN", "FRZ", "SLP", "PAR", "CNF", "BRN", "PSN", "BLD", "TNT", "GRD", "SHD" }[(int)s.kind];
                return new[] { "", "A", "D", "SA", "SD", "SP", "CR" }[s.stat] + (s.value > 0f ? "↑" : "↓");
            }

            private void Order()
            {
                if (_order == null) return;
                foreach (Transform c in _order) Destroy(c.gameObject);
                var q = _eng.Queue();
                if (_turn != null) q.Insert(0, _turn);
                float step = 96f;
                int max = Mathf.Clamp(Mathf.FloorToInt((H - 440f) / step), 3, 6);
                b.Txt(_order, 0f, 0f, 104f, 30f, "Order", 20, Soft, TextAnchor.MiddleCenter);
                for (int i = 0; i < Mathf.Min(max, q.Count); i++)
                {
                    var u = q[i];
                    Color c = u.side == 0 ? new Color(0.35f, 0.75f, 1f) : new Color(1f, 0.42f, 0.36f);
                    float d = i == 0 ? 90f : 76f, y = 34f + i * step;
                    Cutout(_order, 104f - d, y, d, d, new Color(c.r * 0.35f, c.g * 0.35f, c.b * 0.4f), new Color(0.02f, 0.05f, 0.12f), i == 0 ? Gold : c, i == 0 ? 6f : 3f, 12f, 12f);
                    Img(_order, 104f - d + 7f, y + 7f, d - 14f, d - 14f, b.Pic(u.icon, "icon_chongwu"), null, true);
                }
            }

            private void Moves(BattleUnit u)
            {
                foreach (Transform c in _skills) Destroy(c.gameObject);
                if (u == null) return;
                const float d = 146f;
                for (int i = 0; i < u.moves.Count; i++)
                {
                    var m = u.moves[i];
                    bool ok = BattleEngine.Ready(u, m);
                    Color c = m.ultimate ? Gold : ToneOf(m.element);
                    var x = Box(_skills, 780f - 640f + i * 158f - (u.moves.Count == 4 ? 0f : -158f * (4 - u.moves.Count)), 10f, d, 220f, "Move");
                    Cutout(x, 0f, 0f, d, d, ok ? new Color(c.r * 0.55f, c.g * 0.55f, c.b * 0.55f) : new Color(0.16f, 0.18f, 0.24f), ok ? new Color(c.r * 0.2f, c.g * 0.2f, c.b * 0.25f) : new Color(0.07f, 0.08f, 0.12f), ok ? c : new Color(0.45f, 0.5f, 0.56f), m.ultimate && ok ? 8f : 5f, d / 2f, d / 4f);
                    Img(x, 32f, 28f, 82f, 82f, b.Pic(m.icon, "icon_jinengshengji"), ok ? White : new Color(0.55f, 0.58f, 0.64f), true);
                    Img(x, d / 2f - 19f, d - 34f, 38f, 38f, Piece("Pokedex/UI/pdx_ele_" + m.element, 0f), null, true);
                    if (!ok) b.Txt(x, 0f, 30f, d, 76f, m.wait > 0 ? m.wait.ToString() : u.rage + "%", 42, White, TextAnchor.MiddleCenter);
                    b.Txt(x, -4f, d + 6f, d + 8f, 28f, m.name, 20, ok ? White : Soft, TextAnchor.MiddleCenter, true, 12);
                    b.Txt(x, -4f, d + 34f, d + 8f, 26f, (m.Attacks ? "Power " + m.power : "Support") + (m.group ? " · All" : ""), 17, Soft, TextAnchor.MiddleCenter, false, 11);
                    if (ok) Click(x, () => _chosen = m);
                    else Click(x, () => b._hud.ShowToastMsg(m.wait > 0 ? $"{m.name}: ready in {m.wait} turn(s)." : $"{m.name} needs 100 rage."));
                }
            }

            private RectTransform _pausePanel;
            private void PausePanel()
            {
                if (_pausePanel != null) Destroy(_pausePanel.gameObject);
                _pausePanel = null;
                if (!_paused) return;
                _pausePanel = Layer("Paused");
                _pausePanel.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);
                var w = Box(_pausePanel, W / 2f - 330f, H / 2f - 170f, 660f, 340f, "Window");
                Glass(w, 0f, 0f, 660f, 340f);
                b.Notch(w, 330f, 0f, 380f, "Paused", "Tạm dừng");
                b.Txt(w, 40f, 90f, 580f, 90f, "Leave the battle now? It counts as lost" + (_setup.bossRun ? ", but the damage so far is kept." : "."), 26, White, TextAnchor.MiddleCenter, false);
                b.Btn(w, 50f, 220f, 260f, 80f, "Give up", Look.Cyan, () => { _paused = false; PausePanel(); _eng.GiveUp(new List<BattleEvent>()); _chosen = null; _skip = true; }, 28);
                b.Btn(w, 350f, 220f, 260f, 80f, "Continue", Look.Yellow, () => { _paused = false; Side(); PausePanel(); }, 28);
            }

            private void Update()
            {
                if (_stage == null) return;
                _stage.Speed = _speed;
                if (_view != null && (Mathf.Abs(_rt.rect.width - W) > 2f || Mathf.Abs(_rt.rect.height - H) > 2f) && !_ended)
                {
                    BuildHud();
                    foreach (var u in _eng.All) if (_shown.TryGetValue(u, out long hp) && hp > 0) { AddTag(u); _shown[u] = hp; Refresh(u); }
                    if (_turn != null) Moves(_turn);
                }
                _stage.Resize();
                if (_view != null) _view.texture = _stage.Texture;
                foreach (var kv in _tags)
                {
                    Vector2 p = _stage.Point(kv.Key, 1.12f);
                    kv.Value.box.anchoredPosition = new Vector2(Mathf.Clamp(p.x * W, 150f, W - 210f) - kv.Value.width / 2f, -(Mathf.Max(150f, (1f - p.y) * H) - 60f));
                    if (kv.Value.aim == null) continue;
                    Vector2 m = _stage.Point(kv.Key, 0.5f);
                    kv.Value.aim.anchoredPosition = new Vector2(m.x * W - 100f, -((1f - m.y) * H - 100f));
                }
            }

            #endregion

            #region Course of the battle

            private IEnumerator Wait(float s)
            {
                for (float t = 0f; t < s && !_skip;)
                {
                    if (!_paused) t += Time.unscaledDeltaTime * _speed;
                    yield return null;
                }
            }

            private IEnumerator Loop()
            {
                while (!_eng.over)
                {
                    if (_skip)
                    {
                        // The rest is worked out without pictures
                        _eng.RunToEnd(new List<BattleEvent>());
                        break;
                    }
                    while (_paused) yield return null;
                    var ev = new List<BattleEvent>();
                    var u = _eng.Next(ev);
                    yield return Play(ev);
                    if (u == null || _eng.over) continue;
                    _turn = u;
                    Order();
                    BattleMove move = null;
                    BattleUnit target = null;
                    if (!u.ai && !u.boss)
                    {
                        if (_aim == null || !_aim.Alive || !_eng.foes.Contains(_aim)) _aim = _eng.foes.Find(x => x.Alive);
                        Moves(u);
                        Aims();
                        _chosen = null;
                        float left = 30f;
                        yield return Wait(0.15f);
                        while (_chosen == null && !_auto && !_skip && !_eng.over && left > 0f)
                        {
                            if (!_paused) left -= Time.unscaledDeltaTime;
                            if (_clock != null) _clock.text = Mathf.CeilToInt(left) + "s";
                            yield return null;
                        }
                        if (_clock != null) _clock.text = "";
                        if (_eng.over) break;
                        move = _chosen;
                        target = _aim;
                    }
                    else yield return Wait(0.2f);
                    if (_skip) { var (m0, t0) = _eng.Think(u); _eng.Act(u, m0, t0, new List<BattleEvent>()); continue; }
                    if (move == null) (move, target) = _eng.Think(u);
                    _turn = null;
                    Aims();
                    Moves(null);
                    ev.Clear();
                    _eng.Act(u, move, target, ev);
                    yield return Play(ev);
                }
            }

            private void Log(string s)
            {
                _log.Add(s);
                while (_log.Count > 4) _log.RemoveAt(0);
                if (_logText != null) _logText.text = string.Join("\n", _log);
            }

            private static string Who(BattleUnit u) => $"<color={(u.side == 0 ? "#6CF58A" : "#FF7A6E")}>[{u.name}]</color>";

            private IEnumerator Play(List<BattleEvent> ev)
            {
                BattleUnit acting = null;
                bool moved = false;
                for (int i = 0; i < ev.Count && !_skip; i++)
                {
                    while (_paused) yield return null;
                    var e = ev[i];
                    switch (e.type)
                    {
                        case Ev.Round: Rounds(); Order(); break;
                        case Ev.Wave:
                            foreach (var old in new List<BattleUnit>(_tags.Keys)) if (old.side == 1 && !_eng.foes.Contains(old)) DropTag(old);
                            foreach (var f in _eng.foes) if (!_stage.bodies.ContainsKey(f)) { _stage.Spawn(f); AddTag(f); StartCoroutine(_stage.Burst(f, new Color(1f, 0.9f, 0.6f), 2f)); }
                            Rounds();
                            Order();
                            if (_setup.waves.Count > 1) Banner($"Group {e.amount}/{_setup.waves.Count}", "Nhóm địch");
                            else if (e.amount == 1) Banner("BATTLE!", "Chiến đấu");
                            yield return Wait(0.9f);
                            break;
                        case Ev.Turn: _shown[e.who] = Math.Max(0, _shown.TryGetValue(e.who, out long sh) ? sh : e.who.hp); break;
                        case Ev.Tick:
                            _shown[e.who] = e.hp;
                            Refresh(e.who);
                            Number(e.who, "-" + Num(e.amount), new Color(0.85f, 0.45f, 1f), 30);
                            yield return Wait(0.25f);
                            break;
                        case Ev.Skip:
                            Log($"{Who(e.who)} {e.text}.");
                            Number(e.who, e.text == "cannot move" ? "Stunned" : "Paralysed", new Color(1f, 0.85f, 0.3f), 28);
                            yield return Wait(0.45f);
                            break;
                        case Ev.Cast:
                            acting = e.by;
                            moved = false;
                            Log($"{Who(e.by)} used <color=#FFD94D>[{e.move.name}]</color>");
                            Color tone = ToneOf(e.move.element);
                            if (e.move.ultimate)
                            {
                                Banner(e.move.name, e.by.name);
                                yield return _stage.Aura(e.by, tone, 0.55f);
                            }
                            else Number(e.by, e.move.name, tone, 26);
                            if (e.move.Attacks)
                            {
                                bool melee = e.move.physical && !e.move.special && !e.move.group;
                                yield return _stage.Lunge(e.by, e.who, melee);
                                moved = true;
                                if (!melee)
                                {
                                    if (e.move.group) foreach (var f in _eng.All) { if (f.side != e.by.side && _stage.bodies.ContainsKey(f) && f != e.who) StartCoroutine(_stage.Shoot(e.by, f, tone)); }
                                    yield return _stage.Shoot(e.by, e.who, tone);
                                }
                            }
                            else yield return _stage.Aura(e.by, tone, 0.4f);
                            break;
                        case Ev.Miss: Number(e.who, "Miss", Soft, 30); break;
                        case Ev.Shield: Number(e.who, "Shield " + Num(e.amount), Cyan, 26); break;
                        case Ev.Hit:
                            _shown[e.who] = e.hp;
                            Refresh(e.who);
                            Refresh(e.by);
                            StartCoroutine(_stage.Flinch(e.who, e.crit || e.move.ultimate));
                            StartCoroutine(_stage.Burst(e.who, ToneOf(e.move.element), e.crit ? 2.2f : 1.5f));
                            Number(e.who, "-" + Num(e.amount), e.crit ? new Color(1f, 0.80f, 0.15f) : White, e.crit ? 46 : 36);
                            if (e.type_ > 1.1f) Number(e.who, "Super effective", new Color(0.45f, 0.80f, 1f), 24, 44f);
                            else if (e.type_ < 0.9f) Number(e.who, "Not very effective", new Color(0.70f, 0.72f, 0.78f), 22, 44f);
                            if (i + 1 >= ev.Count || ev[i + 1].type != Ev.Hit) yield return Wait(0.4f);
                            break;
                        case Ev.Heal:
                            _shown[e.who] = e.hp;
                            Refresh(e.who);
                            Number(e.who, "+" + Num(e.amount), new Color(0.45f, 1f, 0.45f), 34);
                            StartCoroutine(_stage.Aura(e.who, new Color(0.45f, 1f, 0.45f), 0.4f));
                            yield return Wait(0.2f);
                            break;
                        case Ev.Status:
                            Refresh(e.who);
                            if (string.IsNullOrEmpty(e.text)) break;
                            Number(e.who, e.text, e.status == null || e.status.Good ? Cyan : new Color(1f, 0.55f, 0.50f), 24, 30f);
                            yield return Wait(0.14f);
                            break;
                        case Ev.Faint:
                            _shown[e.who] = 0;
                            Refresh(e.who);
                            Log($"{Who(e.who)} fainted.");
                            DropTag(e.who);
                            yield return _stage.Faint(e.who);
                            Order();
                            break;
                    }
                }
                if (acting != null && moved) yield return _stage.Back(acting);
                if (acting != null) Refresh(acting);
            }

            private static string Num(long n) => n >= 100000000 ? (n / 1000000) + "M" : n.ToString("N0");

            private void Banner(string t, string sub)
            {
                var bn = Box(_float, 0f, H * 0.30f, W, 120f, "Banner");
                Plate(bn, 0f, 0f, W, 120f, new Color(0.02f, 0.10f, 0.24f, 0.85f), new Color(0.02f, 0.05f, 0.14f, 0.85f));
                Flat(bn, 0f, 0f, W, 3f, Gold);
                Flat(bn, 0f, 117f, W, 3f, Gold);
                b.Txt(bn, 0f, 0f, W, 120f, $"{t}   <size=28><color=#9FE6FF>{sub}</color></size>", 56, Gold, TextAnchor.MiddleCenter);
                StartCoroutine(Fade(bn, 0.85f, Vector2.zero));
            }

            private void Number(BattleUnit u, string t, Color c, int size, float down = 0f)
            {
                Vector2 p = _stage.Point(u, 0.85f);
                var x = Box(_float, p.x * W - 160f + UnityEngine.Random.Range(-18f, 18f), (1f - p.y) * H - 30f + down, 320f, 60f, "Number");
                b.Txt(x, 0f, 0f, 320f, 60f, t, size, c, TextAnchor.MiddleCenter);
                StartCoroutine(Fade(x, 0.9f, new Vector2(0f, 90f)));
            }

            private IEnumerator Fade(RectTransform r, float time, Vector2 rise)
            {
                var g = r.gameObject.AddComponent<CanvasGroup>();
                g.blocksRaycasts = false;
                Vector2 at = r.anchoredPosition;
                for (float t = 0f; t < 1f && r != null; t += Time.unscaledDeltaTime * _speed / time)
                {
                    r.anchoredPosition = at + rise * t;
                    r.localScale = Vector3.one * (1f + 0.4f * Mathf.Max(0f, 0.2f - t) / 0.2f);
                    g.alpha = t < 0.6f ? 1f : (1f - t) / 0.4f;
                    yield return null;
                }
                if (r != null) Destroy(r.gameObject);
            }

            #endregion

            #region Result

            private IEnumerator Finish()
            {
                _ended = true;
                if (!_skip) yield return new WaitForSecondsRealtime(0.5f);
                var before = new Dictionary<OwnedMonsterSlot, int>();
                foreach (var u in _eng.mine) before[u.mon] = u.mon.level;
                GameProgress.Count("battle");
                var loot = _settle(_eng) ?? new Loot();
                Book(loot);
                Result(loot, before);
            }

            private void Result(Loot l, Dictionary<OwnedMonsterSlot, int> before)
            {
                _tags.Clear();
                foreach (Transform c in _rt) if (c.name != "Field") Destroy(c.gameObject);
                W = _rt.rect.width;
                H = _rt.rect.height;
                var r = Layer("Result");
                bool win = _eng.win;
                Color tone = _setup.bossRun ? new Color(0.98f, 0.75f, 0.25f) : win ? Gold : new Color(0.62f, 0.72f, 0.86f);
                Plate(r, 0f, 0f, W, H, new Color(0f, 0.02f, 0.08f, 0.80f), new Color(0f, 0.02f, 0.08f, 0.92f));
                Plate(r, 0f, 60f, W, 150f, new Color(tone.r * 0.5f, tone.g * 0.35f, tone.b * 0.15f, 0.1f), new Color(tone.r * 0.6f, tone.g * 0.4f, tone.b * 0.2f, 0.75f));
                Flat(r, 0f, 208f, W, 4f, tone);
                b.Txt(r, 0f, 60f, W, 150f, _setup.bossRun ? "FINISHED!  <size=40>Kết thúc</size>" : win ? "VICTORY  <size=40>Thắng</size>" : "DEFEAT  <size=40>Thua</size>", 104, tone, TextAnchor.MiddleCenter);
                float y = 232f;
                if (win && !_setup.bossRun && _setup.rival == "") { b.Txt(r, 0f, y, W, 64f, $"<color=#FFD94D>{new string('★', _eng.Stars)}</color><color=#4A5668>{new string('★', 4 - _eng.Stars)}</color>", 58, White, TextAnchor.MiddleCenter); y += 70f; }
                if (_setup.bossRun) { b.Txt(r, 0f, y, W, 64f, $"Round damage   <color=#FFD94D>{_eng.Damage(0):N0}</color>", 44, White, TextAnchor.MiddleCenter); y += 70f; }
                if (_setup.rival != "") { Compare(r, y); y += 120f; }
                if (!string.IsNullOrEmpty(l.note)) { b.Txt(r, 80f, y, W - 160f, 44f, l.note, 27, Cyan, TextAnchor.MiddleCenter); y += 50f; }

                int n = _eng.mine.Count;
                float cw = Mathf.Min(420f, (W - 160f) / 3f), x0 = W / 2f - n * cw / 2f;
                for (int i = 0; i < n; i++)
                {
                    var u = _eng.mine[i];
                    float x = x0 + i * cw;
                    Cutout(r, x + 8f, y, cw - 16f, 132f, new Color(0.08f, 0.26f, 0.42f, 0.9f), new Color(0.03f, 0.12f, 0.22f, 0.9f), GlassRim, 2f, 14f, 14f);
                    b.Medallion(r, x + 22f, y + 16f, 100f, b.Pic(u.icon, "icon_chongwu"), new Color(0.03f, 0.12f, 0.24f), u.Alive ? Gold : new Color(0.5f, 0.5f, 0.55f));
                    int up = u.mon.level - before[u.mon];
                    b.Txt(r, x + 136f, y + 12f, cw - 160f, 34f, $"Lv.{u.mon.level} {u.name}", 22, White);
                    Bar(r, x + 136f, y + 52f, cw - 170f, 14f, u.mon.exp / (float)GameProgress.MonExpNeeded(u.mon.level), new Color(0.40f, 0.85f, 1f), new Color(0f, 0.06f, 0.12f));
                    b.Txt(r, x + 136f, y + 72f, cw - 160f, 28f, (l.monExp > 0 ? $"EXP +{l.monExp:N0}" : "EXP —") + (up > 0 ? $"  <color=#58FF88>Level up +{up}</color>" : ""), 18, Soft);
                    b.Txt(r, x + 136f, y + 98f, cw - 160f, 26f, $"Damage {Num(u.dealt)}", 17, Gold);
                }
                y += 152f;

                var slots = new List<(string icon, string text)>();
                if (l.gold > 0) slots.Add(("icon_jinbi", l.gold.ToString("N0")));
                if (l.diamonds > 0) slots.Add(("icon_zuanshi", "x" + l.diamonds));
                if (l.exp > 0) slots.Add(("icon_exp", "+" + l.exp));
                if (l.caught != null) slots.Add((l.caught.iconKey, l.caught.name));
                foreach (var it in l.items) slots.Add((it.icon, $"{it.name} x{it.num}"));
                int show = Mathf.Min(slots.Count, Mathf.FloorToInt((W - 80f) / 142f));
                float sx = W / 2f - show * 71f;
                float room = H - 130f - y;
                float sz = Mathf.Clamp(room - 56f, 60f, 108f);
                for (int i = 0; i < show; i++)
                {
                    b.Slot(r, sx + i * 142f + (142f - sz) / 2f, y, sz, slots[i].icon, 4);
                    b.Txt(r, sx + i * 142f + 2f, y + sz + 2f, 138f, 46f, slots[i].text, 18, White, TextAnchor.UpperCenter, true, 11);
                }
                if (slots.Count == 0) b.Txt(r, 0f, y, W, 60f, win ? "" : "Raise your Pokémon, change the elements or upgrade their moves, then try again.", 25, Soft, TextAnchor.MiddleCenter, false);

                bool two = l.next != null;
                b.Btn(r, W / 2f - (two ? 330f : 160f), H - 112f, 320f, 84f, "Continue", Look.Cyan, () => Close(null), 31);
                if (two) b.Btn(r, W / 2f + 10f, H - 112f, 320f, 84f, l.nextLabel ?? "Next", Look.Yellow, () => Close(l.next), 31);
            }

            /// <summary>Bars that compare both trainers after a duel.</summary>
            private void Compare(RectTransform r, float y)
            {
                long mine = _eng.Damage(0), his = _eng.Damage(1);
                (string n, double a, double c)[] rows = { ("Power", Encounters.MyPower(), _setup.rivalPower), ("Damage", mine, his) };
                for (int i = 0; i < rows.Length; i++)
                {
                    double sum = Math.Max(1.0, rows[i].a + rows[i].c);
                    float w = Mathf.Min(900f, W - 700f), x = (W - w) / 2f, k = (float)(rows[i].a / sum), yy = y + 16f + i * 48f;
                    b.Txt(r, x - 250f, yy - 10f, 240f, 40f, rows[i].a.ToString("N0"), 26, new Color(0.5f, 0.85f, 1f), TextAnchor.MiddleRight);
                    b.Txt(r, x + w + 10f, yy - 10f, 240f, 40f, rows[i].c.ToString("N0"), 26, new Color(1f, 0.6f, 0.55f));
                    Flat(r, x, yy, w * k, 20f, new Color(0.22f, 0.62f, 1f));
                    Flat(r, x + w * k, yy, w * (1f - k), 20f, new Color(0.95f, 0.30f, 0.26f));
                    b.Txt(r, x, yy - 10f, w, 40f, rows[i].n, 20, White, TextAnchor.MiddleCenter);
                }
            }

            private void Close(Action then)
            {
                _battle = null;
                Destroy(_stage.gameObject);
                Destroy(gameObject);
                if (then != null) then();
                else if (b._hud != null && !string.IsNullOrEmpty(b._feature)) b.Reopen();
            }

            #endregion

            private void OnDestroy()
            {
                if (_battle == this) _battle = null;
                if (_stage != null) Destroy(_stage.gameObject);
            }

#if CLIENT_UI_SHOTS
            public void Test(bool auto, int speed, bool redraw) { _auto = auto; _speed = speed; if (redraw) Side(); }
            public bool Ended => _ended && transform.Find("Result") != null;
#endif
        }
    }
}
