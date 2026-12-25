using System;
using System.Collections.Generic;
using PokeMaster.Battle;
using PokeMaster.Data;
using UnityEngine;
using UnityEngine.UI;

namespace PokeMaster.UI
{
    /// <summary>
    /// Panel with cut corners, a vertical gradient and an outline. Pulling the corners in far enough gives hexagons,
    /// so one shape covers the glass panels, the pointed rail buttons and the talent nodes of the original game.
    /// </summary>
    public class CutPanel : MaskableGraphic
    {
        public Color bottomColor = Color.white;
        public Color edgeColor = Color.clear;
        public float edge;
        public Vector2 cut;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            var outer = Corners(r, 1f, 1f);
            bool line = edge > 0f && edgeColor.a > 0f;
            var inner = line ? Corners(r, 1f - 2f * edge / r.width, 1f - 2f * edge / r.height) : outer;
            for (int i = 0; i < 8; i++)
                vh.AddVert(inner[i], Color.Lerp(bottomColor, color, Mathf.InverseLerp(r.yMin, r.yMax, inner[i].y)), Vector2.zero);
            for (int i = 1; i < 7; i++) vh.AddTriangle(0, i, i + 1);
            if (!line) return;
            for (int i = 0; i < 8; i++)
            {
                vh.AddVert(outer[i], edgeColor, Vector2.zero);
                vh.AddVert(inner[i], edgeColor, Vector2.zero);
            }
            for (int i = 0; i < 8; i++)
            {
                int a = 8 + i * 2, b = 8 + (i + 1) % 8 * 2;
                vh.AddTriangle(a, b, b + 1);
                vh.AddTriangle(b + 1, a + 1, a);
            }
        }

        private Vector2[] Corners(Rect r, float kx, float ky)
        {
            Vector2 c = r.center;
            float x = r.width / 2f * kx, y = r.height / 2f * ky, cx = cut.x * kx, cy = cut.y * ky;
            return new[]
            {
                c + new Vector2(-x + cx, y), c + new Vector2(x - cx, y), c + new Vector2(x, y - cy), c + new Vector2(x, -y + cy),
                c + new Vector2(x - cx, -y), c + new Vector2(-x + cx, -y), c + new Vector2(-x, -y + cy), c + new Vector2(-x, y - cy)
            };
        }
    }

    /// <summary>One slice of the prize wheel. Angles run clockwise from the top.</summary>
    public class WheelSlice : MaskableGraphic
    {
        public float from, to;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            const int n = 10;
            vh.AddVert(r.center, color, Vector2.zero);
            for (int i = 0; i <= n; i++)
            {
                float a = Mathf.Lerp(from, to, i / (float)n) * Mathf.Deg2Rad;
                vh.AddVert(r.center + new Vector2(Mathf.Sin(a) * r.width, Mathf.Cos(a) * r.height) / 2f, color, Vector2.zero);
                if (i > 0) vh.AddTriangle(0, i, i + 1);
            }
        }
    }

    /// <summary>
    /// Window frames laid out after footage of the original game: glass panels with cut corners, full-width violet
    /// bands, blue strip headers and the painted event boards.
    /// </summary>
    public partial class AuthenticFeatureWindowBuilder
    {
        #region Shared frame parts

        private static readonly Color GlassTop = new Color(0.05f, 0.27f, 0.34f, 0.96f), GlassLow = new Color(0.02f, 0.15f, 0.21f, 0.97f), GlassRim = new Color(0.30f, 0.84f, 0.90f);
        private static readonly Color GoldText = new Color(0.28f, 0.14f, 0f);

        private static RectTransform Cutout(Transform p, float x, float y, float w, float h, Color top, Color low, Color rim, float line, float cutX, float cutY)
        {
            var rt = Box(p, x, y, w, h, "Cut");
            var g = rt.gameObject.AddComponent<CutPanel>();
            g.color = top;
            g.bottomColor = low;
            g.edgeColor = rim;
            g.edge = line;
            g.cut = new Vector2(cutX, cutY);
            g.raycastTarget = false;
            return rt;
        }

        /// <summary>Teal glass sheet with a thin rim and bright corner brackets.</summary>
        private static RectTransform Glass(Transform p, float x, float y, float w, float h, float cut = 22f)
        {
            var rt = Cutout(p, x, y, w, h, GlassTop, GlassLow, GlassRim, 2.5f, cut, cut);
            Brackets(rt, 10f, 10f, w - 20f, h - 20f, 26f, 4f, new Color(0.62f, 1f, 1f, 0.55f), cut);
            return rt;
        }

        /// <summary>Corner brackets around an area; also marks the selected entry of a list.</summary>
        private static void Brackets(Transform p, float x, float y, float w, float h, float len, float t, Color c, float skip = 0f)
        {
            foreach (bool right in new[] { false, true })
                foreach (bool low in new[] { false, true })
                {
                    Flat(p, right ? x + w - len - skip : x + skip, low ? y + h - t : y, len, t, c);
                    Flat(p, right ? x + w - t : x, low ? y + h - len - skip : y + skip, t, len, c);
                }
        }

        /// <summary>Notched title hanging from the top edge.</summary>
        private void Notch(Transform p, float cx, float y, float w, string title, string sub = null, float h = 62f)
        {
            Plate(p, cx - w / 2f, y, w, h, new Color(0.34f, 0.88f, 0.92f), new Color(0.09f, 0.47f, 0.57f), 0f, 0f, 40f, 40f);
            Plate(p, cx - w / 2f + 12f, y, w - 24f, h - 5f, new Color(0.10f, 0.50f, 0.60f), new Color(0.05f, 0.32f, 0.42f), 0f, 0f, 36f, 36f);
            Txt(p, cx - w / 2f + 46f, y, w - 92f, h - 4f, string.IsNullOrEmpty(sub) ? title : $"{title}  <size=20><color=#9FF3FF>{sub}</color></size>", 31, White, TextAnchor.MiddleCenter);
        }

        /// <summary>Gold/blue metal tabs down the right edge of a window.</summary>
        private void SideTabs(Transform p, float x, float y, float w, float h, float gap, string[] tabs, int on, Action<int> go, bool wide = false)
        {
            for (int i = 0; i < tabs.Length; i++)
            {
                int t = i;
                var b = Box(p, x, y + i * (h + gap), w, h, "SideTab");
                b.gameObject.AddComponent<Image>().sprite = Piece("Pokedex/UI/pdx_tab_" + (wide ? "wide_" : "") + (i == on ? "gold" : "blue"), 0f);
                Txt(b, 5f, 4f, w - 10f, h - 8f, tabs[i], wide ? 24 : 21, i == on ? GoldText : White, TextAnchor.MiddleCenter);
                if (i != on) Click(b, () => go(t));
            }
        }

        /// <summary>Yellow cross without a plate, used by the popups and event boards.</summary>
        private void CloseGold(Transform p, float x, float y, float size = 58f)
        {
            var rt = Box(p, x, y, size, size, "Close");
            float a = size * 0.18f, b = size * 0.82f;
            for (int i = 0; i < 2; i++)
            {
                Color c = i == 0 ? new Color(0.30f, 0.14f, 0.02f) : new Color(1f, 0.82f, 0.22f);
                float t = size * (i == 0 ? 0.27f : 0.17f);
                Line(rt, a, a, b, b, t, c);
                Line(rt, a, b, b, a, t, c);
            }
            Click(rt, _hud.CloseModalWindow);
        }

        /// <summary>Slanted title plate with a bright outline.</summary>
        private void SlantTitle(Transform p, float x, float y, float w, float h, string text, Color top, Color low, Color rim, int size = 44)
        {
            Plate(p, x, y, w, h, rim, rim, 34f, 0f, 34f, 0f);
            Plate(p, x + 7f, y + 5f, w - 14f, h - 10f, top, low, 31f, 0f, 31f, 0f);
            Txt(p, x + 44f, y, w - 88f, h, text, size, White, TextAnchor.MiddleCenter);
        }

        /// <summary>Full-width translucent violet band between two glowing lines. The world stays visible around it.</summary>
        private RectTransform Band(float y, float h, Color top, Color low, Color glow)
        {
            var b = Box(_root, 0f, y, W, h, "Band");
            Block(b);
            Plate(b, 0f, 0f, W, h, top, low);
            foreach (float ly in new[] { 0f, h })
            {
                Plate(b, 0f, ly - 16f, W, 16f, new Color(glow.r, glow.g, glow.b, 0f), new Color(glow.r, glow.g, glow.b, 0.45f));
                Plate(b, 0f, ly, W, 16f, new Color(glow.r, glow.g, glow.b, 0.45f), new Color(glow.r, glow.g, glow.b, 0f));
                Flat(b, 0f, ly - 2f, W, 5f, Color.Lerp(glow, White, 0.55f));
            }
            return b;
        }

        /// <summary>Blue dotted strip across the top with title, purse and a yellow cross.</summary>
        private void BlueHead(Transform s, string title, string sub)
        {
            Plate(s, 0f, 0f, W, 92f, new Color(0.13f, 0.50f, 0.92f), new Color(0.06f, 0.24f, 0.62f));
            for (int i = 0; i * 34f < W; i++)
                for (int r = 0; r < 3; r++)
                    Img(s, i * 34f + r % 2 * 17f, 10f + r * 28f, 11f, 11f, Disc, new Color(1f, 1f, 1f, 0.07f));
            Flat(s, 0f, 90f, W, 4f, new Color(0.45f, 0.85f, 1f));
            Txt(s, 40f, 0f, 760f, 90f, $"{title}  <size=25><color=#BFEAFF>{sub}</color></size>", 42, White);
            Wallet(s, W - 540f, 23f, new Color(0.02f, 0.10f, 0.30f, 0.75f));
            CloseGold(s, W - 88f, 14f, 62f);
        }

        /// <summary>Big round or hexagonal categories threaded on a vertical line with round ends.</summary>
        private void Thread(Transform s, float cx, float y, float gap, string[] names, string[] icons, bool hex)
        {
            float len = gap * (names.Length - 1);
            Flat(s, cx - 3f, y - 90f, 6f, len + 250f, new Color(0.70f, 0.88f, 1f, 0.55f));
            Img(s, cx - 11f, y - 104f, 22f, 22f, Disc, new Color(0.80f, 0.94f, 1f));
            Img(s, cx - 11f, y + len + 152f, 22f, 22f, Disc, new Color(0.80f, 0.94f, 1f));
            for (int i = 0; i < names.Length; i++)
            {
                int t = i;
                bool on = i == _tab;
                float d = on ? 138f : 112f;
                var b = Box(s, cx - 80f, y + i * gap - (d - 112f) / 2f, 160f, d + 40f, "Round");
                Color rim = on ? Gold : new Color(0.62f, 0.82f, 1f), fill = on ? new Color(0.62f, 0.36f, 0.06f) : new Color(0.07f, 0.20f, 0.48f);
                if (hex)
                {
                    Cutout(b, 80f - d / 2f, 0f, d, d, fill, new Color(fill.r * 0.5f, fill.g * 0.5f, fill.b * 0.6f), rim, 6f, d / 2f, d / 4f);
                    Img(b, 80f - d * 0.29f, d * 0.21f, d * 0.58f, d * 0.58f, Pic(icons[i]), null, true);
                }
                else Medallion(b, 80f - d / 2f, 0f, d, Pic(icons[i], "Action_Boss"), fill, rim);
                Plate(b, 0f, d + 2f, 160f, 36f, new Color(0.03f, 0.10f, 0.32f, 0.92f), new Color(0.03f, 0.10f, 0.32f, 0.92f), 14f, 14f, 14f, 14f);
                Txt(b, 0f, d + 2f, 160f, 36f, names[i], 24, on ? Gold : White, TextAnchor.MiddleCenter);
                if (on) Plate(b, 80f + d / 2f + 6f, d / 2f - 14f, 20f, 28f, Gold, Gold, 0f, 20f, 0f, 0f);
                else Click(b, () => GoTab(t));
            }
        }

        /// <summary>Price with its coin, centred.</summary>
        private void Price(Transform p, float x, float y, float w, float h, string icon, string text, int size, Color c)
        {
            float tw = Mathf.Min(w - h - 8f, text.Length * size * 0.60f + 10f), x0 = x + (w - tw - h - 6f) / 2f;
            Img(p, x0, y, h, h, _hud.GetSprite(icon), null, true);
            Txt(p, x0 + h + 6f, y, tw, h, text, size, c);
        }

        #endregion

        #region Draw results

        private readonly List<(string icon, string name, int num)> _gifts = new List<(string icon, string name, int num)>();
        // How often something was done since the game started, for the counters on the boards
        private static readonly Dictionary<string, int> _times = new Dictionary<string, int>();
        private static int Times(string key) => _times.TryGetValue(key, out int n) ? n : 0;

        /// <summary>Draws prizes, puts them in the bag and shows them on the reward band.</summary>
        private void DrawPrizes(int count, int times, int price, Func<int, (string icon, string name, int num)> prize, string place)
        {
            if (count == 0 || !PayDiamonds(price * times)) return;
            _gifts.Clear();
            for (int i = 0; i < times; i++)
            {
                _won = UnityEngine.Random.Range(0, count);
                var g = prize(_won);
                Receive(g.name, g.num);
                _gifts.Add(g);
            }
            _wonIn = _feature;
            _times[_feature] = Times(_feature) + times;
            Done(times == 1 ? $"{place}: {_gifts[0].name} x{_gifts[0].num}!" : $"{place}: {times} prizes received!");
        }

        private static void Receive(string name, int num)
        {
            if (name == "Flash Coin") { P.flashCoins += num; return; }
            foreach (var it in AuthenticGameDataManager.Bag.items)
                if (it != null && it.name == name)
                {
                    P.bagCounts[it.uid] = (P.bagCounts.TryGetValue(it.uid, out int c) ? c : 0) + num;
                    return;
                }
            var pet = PokedexTable.Find(name);
            if (pet != null) for (int i = 0; i < num; i++) if (!GameProgress.AddPokemon(PokedexTable.Make(pet, Mathf.Max(5, P.level - 5), 0))) P.universalShards += 5;
        }

        /// <summary>Brown-gold reward band over everything; a tap anywhere puts it away.</summary>
        private void GiftBand()
        {
            if (_gifts.Count == 0) return;
            if (_wonIn != _feature) { _gifts.Clear(); return; }
            var veil = Box(_root, 0f, 0f, W, H, "Gifts");
            veil.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.62f);
            float y = H / 2f - 170f;
            Plate(veil, 0f, y, W, 300f, new Color(0.46f, 0.28f, 0.08f, 0.97f), new Color(0.22f, 0.11f, 0.03f, 0.97f));
            Flat(veil, 0f, y, W, 5f, Gold);
            Flat(veil, 0f, y + 295f, W, 5f, Gold);
            Plate(veil, W / 2f - 260f, y - 46f, 520f, 74f, new Color(1f, 0.84f, 0.36f), new Color(0.86f, 0.50f, 0.10f), 46f, 46f, 0f, 0f);
            Txt(veil, W / 2f - 200f, y - 46f, 400f, 74f, "Rewards  <size=24>Nhận Quà</size>", 38, GoldText, TextAnchor.MiddleCenter);
            float x = W / 2f - (_gifts.Count * 170f - 20f) / 2f;
            for (int i = 0; i < _gifts.Count; i++)
            {
                Slot(veil, x + i * 170f, y + 58f, 150f, _gifts[i].icon, 5);
                Txt(veil, x + i * 170f - 8f, y + 214f, 166f, 56f, $"{_gifts[i].name} x{_gifts[i].num}", 20, White, TextAnchor.UpperCenter, true, 13);
            }
            Txt(veil, 0f, y + 316f, W, 44f, "Tap to continue", 25, Soft, TextAnchor.MiddleCenter);
            Click(veil, () => { _gifts.Clear(); Reopen(); });
        }

        private static (string icon, string name, int num) Laba(int i)
        {
            var s = AuthenticGameDataManager.Menu.labaPool[i];
            return (s.iconKey, s.name, s.num);
        }

        #endregion

        #region Event boards

        /// <summary>Lucky lot: festival board. Four fortune ribbons with their prizes left, the lot holder on the red stage right.</summary>
        private void LuckyLot()
        {
            const float k = 1.7f;
            var w = ArtWin("523245160", 830f, 546f, k);
            var pool = AuthenticGameDataManager.Menu.labaPool ?? new LabaSlotDto[0];
            Medallion(w, 26f, 4f, 78f, Pic(PetIcon("Jirachi"), "icon_huodong"), new Color(0.45f, 0.20f, 0.55f), Gold);
            Txt(w, 170f * k, 2f, 490f * k, 38f * k, "LUCKY LOT  <size=26>Quẻ May Mắn</size>", 44, new Color(0.45f, 0.12f, 0.02f), TextAnchor.MiddleCenter);
            CloseGold(w, 830f * k - 76f, 10f);

            // Rarest prizes on the best ribbon
            var order = new List<int>();
            for (int i = 0; i < pool.Length; i++) order.Add(i);
            order.Sort((a, b) => pool[a].w != pool[b].w ? pool[a].w.CompareTo(pool[b].w) : a.CompareTo(b));
            string[] luck = { "Đại\nCát", "Cát", "Tiểu\nCát", "Hòa" };
            float[] ys = { 137f, 237f, 335f, 434f };
            for (int r = 0; r < 4; r++)
            {
                Txt(w, 34f * k, (ys[r] - 25f) * k, 66f * k, 50f * k, luck[r], r % 2 == 0 ? 27 : 36, White, TextAnchor.MiddleCenter);
                for (int i = 0; i < 4 && r * 4 + i < order.Count; i++)
                {
                    int id = order[r * 4 + i];
                    float x = (114f + i * 68f) * k, y = (ys[r] - 38f) * k;
                    if (id == WonHere) Panel(w, x - 6f, y - 6f, 106f, 106f, White, 1.4f);
                    Slot(w, x, y, 94f, pool[id].iconKey, 6 - r);
                    Txt(w, x, y + 66f, 88f, 26f, "x" + pool[id].num, 20, White, TextAnchor.MiddleRight);
                    Txt(w, x - 8f, y + 95f, 110f, 26f, pool[id].name, 16, White, TextAnchor.MiddleCenter, true, 9);
                }
            }

            float mid = 625f * k;
            Wallet(w, mid - 98f, 78f * k, new Color(0.28f, 0.02f, 0.05f, 0.85f), false);
            Img(w, mid - 165f, 120f * k, 330f, 330f, Ring, new Color(1f, 0.75f, 0.35f, 0.55f));
            Medallion(w, mid - 140f, 120f * k + 25f, 280f, Pic(PetIcon("Psyduck"), "icon_chongwu"), new Color(0.98f, 0.84f, 0.42f), new Color(1f, 0.93f, 0.70f));
            Txt(w, 512f * k, 334f * k, 240f * k, 42f * k, "50 Diamonds a lot", 27, new Color(0.50f, 0.16f, 0.03f), TextAnchor.MiddleCenter);
            Btn(w, mid - 165f, 390f * k, 330f, 92f, "Draw Lot", Look.Purple, () => DrawPrizes(pool.Length, 1, 50, Laba, "Lucky Lot"), 36);
            Txt(w, mid - 200f, 450f * k, 400f, 42f, $"Lots drawn: {Times("LuckyLot")}", 25, White, TextAnchor.MiddleCenter);
            Txt(w, 60f * k, 510f * k, 710f * k, 32f * k, "Every lot wins. The higher the fortune, the rarer the prize.", 25, new Color(0.45f, 0.12f, 0.02f), TextAnchor.MiddleCenter);
        }

        /// <summary>Miracle exchange: green ornate board, host on the left, trade rows with a round button between cost and prize.</summary>
        private void MiracleExchange()
        {
            const float ww = 1500f, hh = 930f;
            var w = Win(ww, hh, 50f);
            Img(w, 0f, 0f, ww, hh, Art("3825648749"));
            var list = AuthenticGameDataManager.Menu.flashList ?? new FlashExchangeDto[0];
            SlantTitle(w, 320f, -22f, 900f, 112f, "MIRACLE EXCHANGE  <size=28>Đổi Kì Tích</size>", new Color(1f, 0.50f, 0.18f), new Color(0.82f, 0.13f, 0.10f), new Color(1f, 0.90f, 0.55f), 46);
            CloseX(w, ww - 92f, 18f, 66f, new Color(0.85f, 0.16f, 0.16f), White);

            // The host leans over the left edge of the board
            var card = Cutout(w, -96f, 40f, 430f, 632f, White, White, Gold, 0f, 72f, 120f);
            card.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            Cover(card, 0f, 0f, 430f, 632f, Crop("3986218024", 24f, 6f, 348f, 510f));
            Btn(w, -30f, 700f, 300f, 88f, "Recharge", Look.Yellow, () => _hud.OpenFeatureWindow("Recharge"), 32);
            Wallet(w, 20f, 812f, new Color(0f, 0.12f, 0.16f, 0.9f), false);
            Panel(w, 20f, 862f, 196f, 44f, new Color(0f, 0.12f, 0.16f, 0.9f), 1.2f);
            Img(w, 28f, 866f, 36f, 36f, _hud.GetSprite("shanguangbi"), null, true);
            Txt(w, 70f, 862f, 138f, 44f, P.flashCoins.ToString("N0"), 23, White, TextAnchor.MiddleRight);

            Grid(w, 356f, 122f, 1106f, hh - 172f, list.Length, 1, 190f, 14f, (c, i, cw) =>
            {
                var f = list[i];
                bool can = P.diamonds >= f.diamond && P.flashCoins >= f.flashCoin;
                Plate(c, 0f, 6f, cw * 0.56f, 160f, new Color(0.86f, 0.97f, 1f), new Color(0.56f, 0.84f, 0.92f), 0f, 0f, 60f, 0f);
                Plate(c, cw * 0.56f - 34f, 6f, cw * 0.44f + 34f, 160f, new Color(1f, 0.90f, 0.76f), new Color(1f, 0.70f, 0.45f), 60f, 0f, 0f, 0f);
                (string icon, int own, int need, string cap)[] cost = { ("icon_zuanshi", P.diamonds, f.diamond, "Diamonds"), ("shanguangbi", P.flashCoins, f.flashCoin, "Flash Coins") };
                for (int j = 0; j < 2; j++)
                {
                    float x = 34f + j * 226f;
                    Slot(c, x, 34f, 104f, cost[j].icon, 4 - j, "icon_shanguangduihuan");
                    Txt(c, x + 108f, 40f, 84f, 40f, cost[j].cap, 18, Ink, TextAnchor.MiddleLeft, true, 11);
                    bool ok = cost[j].own >= cost[j].need;
                    Txt(c, x + 106f, 80f, 112f, 50f, $"{Short(cost[j].own)}/{cost[j].need:N0}", 24, ok ? new Color(0.06f, 0.42f, 0.14f) : new Color(0.78f, 0.08f, 0.06f));
                    if (j == 0) Txt(c, x + 194f, 26f, 30f, 60f, "+", 44, Ink, TextAnchor.MiddleCenter);
                }
                Slot(c, cw - 330f, 24f, 124f, f.iconKey, 5, "icon_chongwu");
                Txt(c, cw - 194f, 24f, 180f, 116f, f.name, 28, new Color(0.45f, 0.12f, 0.02f));

                var b = Box(c, cw * 0.56f - 82f, 4f, 164f, 164f, "Exchange");
                Img(b, 0f, 0f, 164f, 164f, Disc, White);
                Img(b, 8f, 8f, 148f, 148f, Disc, can ? new Color(1f, 0.48f, 0.12f) : new Color(0.52f, 0.55f, 0.58f));
                Img(b, 20f, 20f, 124f, 124f, Ring, new Color(1f, 1f, 1f, 0.85f));
                // Gaps and heads turn the ring into two arrows chasing each other
                Color hub = can ? new Color(1f, 0.48f, 0.12f) : new Color(0.52f, 0.55f, 0.58f);
                Flat(b, 14f, 70f, 28f, 24f, hub);
                Flat(b, 122f, 70f, 28f, 24f, hub);
                Plate(b, 10f, 66f, 32f, 20f, White, White, 16f, 16f, 0f, 0f);
                Plate(b, 122f, 78f, 32f, 20f, White, White, 0f, 0f, 16f, 16f);
                Plate(b, 10f, 60f, 144f, 44f, new Color(0.45f, 0.14f, 0.02f, 0.85f), new Color(0.45f, 0.14f, 0.02f, 0.85f), 12f, 12f, 12f, 12f);
                Txt(b, 14f, 60f, 136f, 44f, "Exchange", 25, White, TextAnchor.MiddleCenter);
                string key = "Flash" + f.id;
                Click(b, () =>
                {
                    if (P.flashCoins < f.flashCoin) { _hud.ShowToastMsg($"Need {f.flashCoin:N0} Flash Coins."); return; }
                    if (!PayDiamonds(f.diamond)) return;
                    P.flashCoins -= f.flashCoin;
                    _times[key] = Times(key) + 1;
                    Done($"Exchanged Shiny Pokémon [{f.name}]!");
                });
                Txt(c, cw * 0.56f - 200f, 166f, 400f, 26f, $"Exchanges: {Times(key)}", 19, White, TextAnchor.MiddleCenter);
            });
        }

        private static string Short(int n) => n >= 100000 ? n / 1000 + "K" : n.ToString("N0");

        /// <summary>Happy exchange: market popup. Time tabs on the left, three columns of trade cards with a quantity stepper.</summary>
        private void HappyExchange()
        {
            const float ww = 1380f, hh = 900f;
            var w = Win(ww, hh, 30f);
            Glass(w, 0f, 0f, ww, hh);
            Notch(w, ww / 2f, 0f, 560f, "Happy Exchange", "Chợ Đổi Quà");
            CloseGold(w, ww - 74f, 12f);
            var ex = Recipes;
            if (ex.Length == 0) return;
            string[] terms = { "Daily", "Weekly", "Monthly" };
            int per = (ex.Length + 2) / 3, term = Picked("term", 3);
            SideTabs(w, -84f, 96f, 88f, 150f, 14f, terms, term, t => Pick("term", t));
            Txt(w, 40f, 74f, 600f, 40f, $"You have  <color=#FFD94D>{P.universalShards:N0}</color>  Universal Shards", 23, White);

            int first = term * per, n = Mathf.Min(per, ex.Length - first);
            Grid(w, 34f, 122f, ww - 60f, hh - 186f, n, 3, 356f, 16f, (c, i, cw) =>
            {
                var r = ex[first + i];
                string key = "qty" + r.id;
                int qty = _picked.TryGetValue(key, out int q) ? Mathf.Clamp(q, 1, 99) : 1;
                Cutout(c, 0f, 0f, cw, 356f, new Color(0.09f, 0.38f, 0.46f, 0.95f), new Color(0.04f, 0.22f, 0.29f, 0.95f), new Color(0.26f, 0.68f, 0.74f), 2f, 14f, 14f);
                Slot(c, cw / 2f - 52f, 12f, 104f, "icon_suipian", 5);
                Txt(c, cw / 2f + 58f, 38f, cw / 2f - 64f, 52f, "x" + 5 * qty, 28, Gold);
                Txt(c, 8f, 116f, cw - 16f, 28f, "Universal Shard", 19, Gold, TextAnchor.MiddleCenter);
                Img(c, cw / 2f - 20f, 146f, 40f, 34f, Piece("GameData/Team/team_jiantou_up", 0f), null, true);
                Slot(c, 40f, 184f, 76f, "icon_duiduile", 3);
                Txt(c, 128f, 184f, cw - 140f, 42f, r.name, 22, White);
                Txt(c, 128f, 226f, cw - 140f, 32f, "Free", 20, Lime);
                (string cap, int to)[] step = { ("−", qty - 1), ("+", qty + 1), ("MAX", 99) };
                float[] sx = { 24f, 152f, 208f }, sw = { 48f, 48f, 76f };
                for (int j = 0; j < 3; j++)
                {
                    int to = Mathf.Clamp(step[j].to, 1, 99);
                    var b = Panel(c, sx[j], 268f, sw[j], 38f, new Color(0.18f, 0.62f, 0.72f), 1.6f);
                    Txt(b, 0f, 0f, sw[j], 38f, step[j].cap, j == 2 ? 18 : 28, White, TextAnchor.MiddleCenter);
                    Click(b, () => Pick(key, to));
                }
                Panel(c, 78f, 268f, 68f, 38f, new Color(0.01f, 0.10f, 0.14f), 1.6f);
                Txt(c, 78f, 268f, 68f, 38f, qty.ToString(), 22, White, TextAnchor.MiddleCenter);
                Btn(c, cw - 136f, 262f, 124f, 52f, "Trade", Look.Yellow, () =>
                {
                    P.universalShards += 5 * qty;
                    _times["Trade" + r.id] = Times("Trade" + r.id) + qty;
                    Done($"Completed {r.name} x{qty}! +{5 * qty} Universal Shards.", false);
                }, 22);
                Txt(c, 8f, 320f, cw - 16f, 28f, $"Traded: {Times("Trade" + r.id)}", 18, Soft, TextAnchor.MiddleCenter);
            });
            Txt(w, 40f, hh - 56f, ww - 80f, 40f, "Set the amount with − and +, then press Trade.", 21, Cyan, TextAnchor.MiddleCenter);
        }

        /// <summary>Treasure raid: violet chamber. Prizes run round the edge, the crystal and draw buttons sit in the middle.</summary>
        private void TreasureRaid()
        {
            const float ww = 1420f, hh = 920f;
            var w = Win(ww, hh, 70f);
            Img(w, 0f, 0f, ww, hh, Art("4254710847"));
            Edged(w, 0f, 0f, ww, hh, Color.clear, Color.clear);
            SlantTitle(w, 300f, -20f, 780f, 112f, "TREASURE RAID  <size=30>Đoạt Bảo</size>", new Color(1f, 0.80f, 0.26f), new Color(0.90f, 0.42f, 0.06f), new Color(1f, 0.96f, 0.72f), 50);
            for (int i = 0; i < 2; i++)
                Img(w, i == 0 ? 236f : 1064f, -14f, 90f, 90f, _hud.GetSprite("icon_zuanshi"), null, true);
            CloseGold(w, ww - 80f, 14f, 62f);
            Wallet(w, 1090f, 108f, new Color(0.10f, 0.04f, 0.26f, 0.9f), false);
            Img(w, -230f, 210f, 560f, 700f, Piece("GameData/SevenDayGift/UI/sdg_mewtwo", 0f), null, true);

            var pool = AuthenticGameDataManager.Menu.labaPool ?? new LabaSlotDto[0];
            int n = Mathf.Min(14, pool.Length);
            const float sz = 118f, dx = 208f, dy = 178f, x0 = 320f, y0 = 172f;
            for (int i = 0; i < n; i++)
            {
                // Clockwise: five on top, two right, five below, two left
                int c = i < 5 ? i : i < 7 ? 4 : i < 12 ? 11 - i : 0;
                int r = i < 5 ? 0 : i < 7 ? i - 4 : i < 12 ? 3 : 14 - i;
                float x = x0 + c * dx, y = y0 + r * dy;
                bool hit = i == WonHere, rare = pool[i].w <= 1;
                if (hit) Img(w, x - 16f, y - 16f, sz + 32f, sz + 32f, Ring, White);
                Medallion(w, x, y, sz, Pic(pool[i].iconKey, "icon_bag"), rare ? new Color(0.42f, 0.18f, 0.05f) : new Color(0.18f, 0.10f, 0.42f), rare ? Gold : new Color(0.70f, 0.55f, 1f));
                Plate(w, x - 30f, y + sz - 6f, sz + 60f, 36f, new Color(0.60f, 0.30f, 0.92f), new Color(0.36f, 0.12f, 0.66f), 14f, 0f, 14f, 0f);
                Txt(w, x - 16f, y + sz - 6f, sz + 32f, 36f, $"{pool[i].name} x{pool[i].num}", 17, White, TextAnchor.MiddleCenter, true, 10);
            }

            float mx = x0 + dx - 28f, my = y0 + dy - 4f, mw = dx * 3f - 34f, mh = dy * 2f - 18f;
            Cutout(w, mx, my, mw, mh, new Color(0.22f, 0.08f, 0.42f, 0.92f), new Color(0.12f, 0.04f, 0.28f, 0.92f), new Color(0.80f, 0.55f, 1f), 3f, 24f, 24f);
            Cutout(w, mx + 34f, my + 40f, 96f, 150f, new Color(1f, 0.42f, 0.42f), new Color(0.62f, 0.04f, 0.16f), new Color(1f, 0.80f, 0.72f), 4f, 48f, 44f);
            Plate(w, mx + 58f, my + 62f, 26f, 90f, new Color(1f, 1f, 1f, 0.75f), new Color(1f, 1f, 1f, 0f), 10f, 0f, 6f, 6f);
            Txt(w, mx + 150f, my + 30f, mw - 170f, 60f, $"Luck: {Times("TreasureRaid")}", 40, Gold);
            Txt(w, mx + 150f, my + 92f, mw - 170f, 110f, "Break the crystal to win one of the prizes around it. Gold rims are the rarest.", 22, White, TextAnchor.UpperLeft, false);
            float bw = mw / 2f - 34f;
            Btn(w, mx + 24f, my + mh - 104f, bw, 84f, "Draw x1", Look.Blue, () => DrawPrizes(n, 1, 50, Laba, "Treasure Raid"), 32);
            Btn(w, mx + 44f + bw, my + mh - 104f, bw, 84f, "Draw x5", Look.Yellow, () => DrawPrizes(n, 5, 50, Laba, "Treasure Raid"), 32);
            Price(w, mx + 24f, my + mh - 146f, bw, 36f, "icon_zuanshi", "50", 25, White);
            Price(w, mx + 44f + bw, my + mh - 146f, bw, 36f, "icon_zuanshi", "250", 25, White);
        }

        /// <summary>War token: green-framed pass. Banner on top, then the level track with a free row and a premium row.</summary>
        private void WarToken()
        {
            const float ww = 1480f, hh = 930f;
            var w = Win(ww, hh, 0f, 16f);
            Cutout(w, 0f, 0f, ww, hh, new Color(0.36f, 0.86f, 0.42f), new Color(0.10f, 0.50f, 0.26f), new Color(0.80f, 1f, 0.72f), 3f, 26f, 26f);
            Cutout(w, 14f, 14f, ww - 28f, hh - 28f, new Color(0.05f, 0.20f, 0.30f), new Color(0.03f, 0.11f, 0.18f), new Color(0.05f, 0.30f, 0.22f), 3f, 22f, 22f);

            Plate(w, 32f, 34f, ww - 64f, 210f, new Color(0.66f, 0.30f, 0.62f), new Color(0.36f, 0.12f, 0.46f));
            Cover(w, 32f, 34f, 480f, 210f, Crop("2614217663", 0f, 190f, 420f, 184f));
            Plate(w, 420f, 34f, ww - 452f, 210f, new Color(0.30f, 0.05f, 0.35f, 0.55f), new Color(0.18f, 0.03f, 0.28f, 0.85f), 90f);
            SlantTitle(w, -26f, -34f, 640f, 104f, "WAR TOKEN  <size=28>Lệnh Chiến</size>", new Color(1f, 0.62f, 0.16f), new Color(0.90f, 0.30f, 0.06f), new Color(1f, 0.93f, 0.62f), 46);
            Txt(w, 560f, 96f, 540f, 110f, "Level up as a trainer to open the free row. The gold row holds shiny Pokémon.", 27, White, TextAnchor.MiddleLeft);
            Btn(w, ww - 330f, 120f, 270f, 84f, "Buy Diamonds", Look.Yellow, () => _hud.OpenFeatureWindow("Recharge"), 27);
            CloseGold(w, ww - 76f, -10f, 64f);

            string[] tabs = { "Token Rewards", "Token Tasks" };
            int page = Picked("wt", 2);
            for (int i = 0; i < 2; i++)
            {
                int t = i;
                bool on = i == page;
                var b = Plate(w, 40f + i * 260f, 262f, 270f, 60f, on ? new Color(0.35f, 0.80f, 1f) : new Color(0.10f, 0.30f, 0.52f), on ? new Color(0.10f, 0.45f, 0.85f) : new Color(0.05f, 0.17f, 0.34f), 24f, 0f, 24f, 0f);
                Txt(b, 28f, 0f, 214f, 60f, tabs[i], 24, White, TextAnchor.MiddleCenter);
                if (!on) Click(b, () => Pick("wt", t));
            }
            Txt(w, 620f, 262f, 250f, 60f, $"Token level <color=#FFD94D>{P.level}</color>", 27, White);
            Img(w, 872f, 270f, 40f, 44f, Piece("GameData/Team/team_jiantou_up", 0f), Lime, true);
            Bar(w, 930f, 280f, 490f, 26f, P.exp / (float)Mathf.Max(1, P.expMax), new Color(0.40f, 0.90f, 0.42f), new Color(0f, 0.05f, 0.09f));
            Txt(w, 930f, 280f, 490f, 26f, $"{P.exp:N0} / {P.expMax:N0}", 20, White, TextAnchor.MiddleCenter);

            if (page == 1)
            {
                var daily = new List<StoryQuestDto>();
                foreach (var q in AuthenticGameDataManager.StoryQuests.quests ?? new StoryQuestDto[0])
                    if (q != null && (q.questType == "Daily" || q.questType == "Loop")) daily.Add(q);
                Grid(w, 40f, 344f, ww - 72f, hh - 384f, daily.Count, 2, 128f, 14f, (c, i, cw) => QuestCard(c, cw, daily[i]));
                return;
            }

            var list = AuthenticGameDataManager.Menu.flashList ?? new FlashExchangeDto[0];
            const int per = 6;
            int pages = Mathf.Max(1, (list.Length + per - 1) / per);
            int cur = _picked.ContainsKey("wp") ? Picked("wp", pages) : Mathf.Clamp((P.level / 5 - 1) / per, 0, pages - 1);
            const float headW = 150f, cw0 = 180f, tx = 98f, ty = 346f;
            Plate(w, tx, ty + 62f, headW, 216f, new Color(0.24f, 0.62f, 1f), new Color(0.08f, 0.30f, 0.68f));
            Plate(w, tx, ty + 286f, headW, 240f, new Color(1f, 0.66f, 0.22f), new Color(0.84f, 0.34f, 0.06f));
            Medallion(w, tx + 28f, ty + 96f, 94f, Pic(PetIcon("Vulpix"), "icon_chongwu"), new Color(0.06f, 0.20f, 0.44f), White);
            Txt(w, tx, ty + 200f, headW, 40f, "Free", 27, White, TextAnchor.MiddleCenter);
            Medallion(w, tx + 28f, ty + 326f, 94f, Pic("Action_guanjunliansai", "icon_shijiedasai"), new Color(0.50f, 0.18f, 0.02f), Gold);
            Txt(w, tx, ty + 430f, headW, 40f, "Premium", 26, White, TextAnchor.MiddleCenter);
            for (int i = 0; i < per && cur * per + i < list.Length; i++)
            {
                int id = cur * per + i, lv = (id + 1) * 5;
                var f = list[id];
                float x = tx + headW + 8f + i * (cw0 + 8f);
                bool open = P.level >= lv;
                string key = $"Token_{lv}";
                bool got = P.claimedKeys.Contains(key);
                Plate(w, x, ty, cw0, 54f, open ? new Color(0.45f, 0.90f, 0.46f) : new Color(0.26f, 0.36f, 0.44f), open ? new Color(0.14f, 0.55f, 0.26f) : new Color(0.13f, 0.20f, 0.27f));
                Txt(w, x, ty, cw0, 54f, $"Lv.{lv}", 25, White, TextAnchor.MiddleCenter);

                Plate(w, x, ty + 62f, cw0, 216f, new Color(0.16f, 0.44f, 0.76f), new Color(0.07f, 0.24f, 0.50f));
                Slot(w, x + 34f, ty + 76f, 112f, "icon_jinbi", 3);
                Txt(w, x + 34f, ty + 156f, 104f, 28f, "5,000", 20, White, TextAnchor.MiddleRight);
                if (!open)
                {
                    Panel(w, x + 34f, ty + 76f, 112f, 112f, new Color(0f, 0.04f, 0.10f, 0.55f));
                    Img(w, x + 64f, ty + 104f, 52f, 56f, Piece("GameData/Team/team_lock_02", 0f), null, true);
                }
                Btn(w, x + 14f, ty + 212f, cw0 - 28f, 54f, got ? "Claimed" : open ? "Claim" : $"Lv.{lv}", open ? Look.Cyan : Look.Dark, () =>
                {
                    if (!open) { _hud.ShowToastMsg($"Requires Trainer Lv.{lv}."); return; }
                    P.claimedKeys.Add(key);
                    P.gold += 5000;
                    Done($"War Token Lv.{lv}: +5,000 Gold!");
                }, 22);

                Plate(w, x, ty + 286f, cw0, 240f, new Color(0.86f, 0.48f, 0.16f), new Color(0.52f, 0.22f, 0.05f));
                Slot(w, x + 34f, ty + 298f, 112f, f.iconKey, 5, "icon_chongwu");
                Txt(w, x + 6f, ty + 412f, cw0 - 12f, 30f, f.name, 20, White, TextAnchor.MiddleCenter, true, 11);
                Btn(w, x + 10f, ty + 452f, cw0 - 20f, 60f, $"{f.diamond:N0} Dia", Look.Yellow, () =>
                {
                    if (!PayDiamonds(f.diamond)) return;
                    Done($"Exchanged Shiny Pokémon [{f.name}]!");
                }, 23);
            }
            Arrow(w, 26f, ty + 220f, 62f, 104f, false, cur > 0 ? () => Pick("wp", cur - 1) : (Action)null);
            Arrow(w, ww - 88f, ty + 220f, 62f, 104f, true, cur < pages - 1 ? () => Pick("wp", cur + 1) : (Action)null);
        }

        /// <summary>Gift shop: violet band across the world with four tall cards and arrows at the edges.</summary>
        private void TimeLimitedDropping()
        {
            float bh = Mathf.Min(760f, H - 230f), by = (H - bh) / 2f + 40f;
            var b = Band(by, bh, new Color(0.38f, 0.10f, 0.58f, 0.94f), new Color(0.20f, 0.04f, 0.38f, 0.96f), new Color(1f, 0.42f, 0.92f));
            Txt(_root, 0f, by - 122f, W, 100f, "GIFT SHOP  <size=34>Shop Quà</size>", 68, new Color(1f, 0.62f, 0.95f), TextAnchor.MiddleCenter);
            CloseMetal(b, W - 112f, -46f, 92f);
            var ex = Recipes;
            if (ex.Length == 0) return;
            int pages = (ex.Length + 3) / 4, page = Picked("page", pages);
            float gap = 26f, cw = Mathf.Min(330f, (W - 330f - 3f * gap) / 4f), x0 = (W - 4f * cw - 3f * gap) / 2f, ch = bh - 110f;
            for (int i = 0; i < 4 && page * 4 + i < ex.Length; i++)
            {
                var r = ex[page * 4 + i];
                float x = x0 + i * (cw + gap);
                Cutout(b, x, 36f, cw, ch, new Color(0.64f, 0.34f, 0.96f), new Color(0.32f, 0.10f, 0.60f), new Color(0.94f, 0.74f, 1f), 4f, 20f, 20f);
                Txt(b, x + 12f, 46f, cw - 24f, 52f, r.name, 28, White, TextAnchor.MiddleCenter);
                float g = Mathf.Min(cw - 80f, ch - 380f);
                Img(b, x + (cw - g) / 2f - 14f, 100f, g + 28f, g + 28f, Disc, new Color(1f, 1f, 1f, 0.12f));
                Img(b, x + (cw - g) / 2f, 112f, g, g, _hud.GetSprite("icon_dalibao"), null, true);
                Slot(b, x + cw / 2f - 48f, ch - 236f, 96f, "icon_suipian", 5);
                Txt(b, x + 12f, ch - 138f, cw - 24f, 34f, "Universal Shard x5", 21, Gold, TextAnchor.MiddleCenter);
                Txt(b, x + 12f, ch - 104f, cw - 24f, 32f, $"Collected: {GameProgress.Total("drop:" + r.id)}", 19, Soft, TextAnchor.MiddleCenter);
                Btn(b, x + 26f, ch - 64f, cw - 52f, 82f, GameProgress.Today("drop:" + r.id) > 0 ? "Tomorrow" : "Free", GameProgress.Today("drop:" + r.id) > 0 ? Look.Dark : Look.Purple, () =>
                {
                    if (GameProgress.Today("drop:" + r.id) > 0) { _hud.ShowToastMsg("Each box opens once a day."); return; }
                    GameProgress.Count("drop:" + r.id);
                    P.universalShards += 5;
                    Done("+5 Universal Shards!");
                }, 36);
            }
            Txt(b, 0f, bh - 58f, W, 42f, $"{page + 1} / {pages}", 25, White, TextAnchor.MiddleCenter);
            Arrow(b, 34f, bh / 2f - 66f, 92f, 132f, false, page > 0 ? () => Pick("page", page - 1) : (Action)null);
            Arrow(b, W - 126f, bh / 2f - 66f, 92f, 132f, true, page < pages - 1 ? () => Pick("page", page + 1) : (Action)null);
        }

        /// <summary>Happy wheel: no window at all. A rainbow wheel floats over the world, its rules on a violet band beside it.</summary>
        private void HappyWheel()
        {
            var pool = AuthenticGameDataManager.Menu.wheelPool ?? new WheelSlotDto[0];
            float r = Mathf.Min(430f, H * 0.41f), cx = Mathf.Max(r + 60f, W * 0.31f), cy = H / 2f + 8f;
            const float bh = 640f;
            var band = Band(H / 2f - bh / 2f, bh, new Color(0.36f, 0.10f, 0.60f, 0.94f), new Color(0.18f, 0.04f, 0.38f, 0.95f), new Color(0.95f, 0.50f, 1f));
            var s = Box(_root, cx - r - 30f, cy - r - 30f, 2f * r + 60f, 2f * r + 60f, "Wheel");
            float o = r + 30f;
            Img(s, 0f, 0f, 2f * o, 2f * o, Disc, new Color(1f, 0.78f, 0.24f));
            Img(s, 10f, 10f, 2f * o - 20f, 2f * o - 20f, Disc, new Color(0.62f, 0.22f, 0.05f));
            for (int i = 0; i < 30; i++)
            {
                float a = i * 12f * Mathf.Deg2Rad;
                Img(s, o + Mathf.Cos(a) * (o - 15f) - 7f, o + Mathf.Sin(a) * (o - 15f) - 7f, 14f, 14f, Disc, i % 2 == 0 ? White : Gold);
            }
            float step = 360f / Mathf.Max(1, pool.Length);
            for (int i = 0; i < pool.Length; i++)
            {
                var sl = Box(s, 30f, 30f, 2f * r, 2f * r, "Slice").gameObject.AddComponent<WheelSlice>();
                sl.from = (i - 0.5f) * step;
                sl.to = (i + 0.5f) * step;
                sl.color = Color.HSVToRGB(i / (float)pool.Length, i == WonHere ? 0.25f : 0.72f, 1f);
                sl.raycastTarget = false;
            }
            for (int i = 0; i < pool.Length; i++)
            {
                float a = i * step * Mathf.Deg2Rad, e = a + step / 2f * Mathf.Deg2Rad, d = r * 0.70f, sz = r * 0.29f;
                Line(s, o, o, o + Mathf.Sin(e) * r, o - Mathf.Cos(e) * r, 4f, new Color(1f, 1f, 1f, 0.85f));
                float px = o + Mathf.Sin(a) * d, py = o - Mathf.Cos(a) * d;
                Slot(s, px - sz / 2f, py - sz / 2f, sz, pool[i].iconKey, pool[i].big == 1 ? 6 : 4);
                Txt(s, px - sz / 2f, py + sz / 2f - 30f, sz - 8f, 28f, "x" + pool[i].num, 21, White, TextAnchor.MiddleRight);
            }
            Plate(s, o - 26f, o - 142f, 52f, 70f, Gold, new Color(1f, 0.60f, 0.12f), 26f, 26f, 0f, 0f);
            var hub = Box(s, o - 98f, o - 98f, 196f, 196f, "Spin");
            Img(hub, 0f, 0f, 196f, 196f, Disc, new Color(0.62f, 0.26f, 0.04f));
            Img(hub, 8f, 8f, 180f, 180f, Disc, new Color(1f, 0.72f, 0.18f));
            Img(hub, 22f, 18f, 152f, 152f, Disc, new Color(1f, 0.88f, 0.42f));
            Txt(hub, 24f, 46f, 148f, 60f, "Buy", 50, GoldText, TextAnchor.MiddleCenter);
            Price(hub, 34f, 108f, 128f, 36f, "icon_zuanshi", "50", 28, GoldText);
            Click(hub, () => DrawPrizes(pool.Length, 1, 50, i => (pool[i].iconKey, pool[i].name, pool[i].num), "Happy Wheel"));

            float x = cx + o + 30f, w = W - x - 50f;
            Txt(band, x, 22f, w - 60f, 66f, "HAPPY WHEEL", 48, Gold);
            Txt(band, x, 84f, w, 36f, "Vòng Quay May Mắn — every spin wins one prize.", 23, White, TextAnchor.MiddleLeft, false);
            Panel(band, x, 134f, w, bh - 268f, new Color(0.10f, 0.02f, 0.24f, 0.7f));
            Grid(band, x + 14f, 146f, w - 18f, bh - 292f, pool.Length, 1, 56f, 6f, (c, i, cw) =>
            {
                Flat(c, 0f, 0f, cw, 56f, i == WonHere ? new Color(1f, 0.75f, 0.25f, 0.55f) : new Color(1f, 1f, 1f, i % 2 == 0 ? 0.09f : 0.03f));
                Img(c, 8f, 4f, 48f, 48f, Pic(pool[i].iconKey, "icon_bag"), null, true);
                Txt(c, 68f, 0f, cw - 200f, 56f, pool[i].name, 21, White);
                Txt(c, cw - 130f, 0f, 118f, 56f, pool[i].big == 1 ? $"Grand x{pool[i].num}" : "x" + pool[i].num, 21, Gold, TextAnchor.MiddleRight);
            });
            Txt(band, x, bh - 124f, w, 34f, $"Spins so far: <color=#FFD94D>{Times("HappyWheel")}</color>", 23, White);
            Wallet(band, x, bh - 80f, new Color(0.08f, 0.01f, 0.20f, 0.9f), false);
            Btn(band, W - 300f, bh - 100f, 250f, 78f, "Recharge", Look.Yellow, () => _hud.OpenFeatureWindow("Recharge"), 28);
            CloseGold(band, W - 88f, 14f, 62f);
        }

        /// <summary>Golden carp: winged sign and striped booth with six number windows; rounds on a ribboned red panel at the side.</summary>
        private void GoldenCarp()
        {
            const float k = 1.42f, side = 330f;
            float mw = 853f * k, mh = 510f * k, ww = mw + side - 60f, hh = mh + 136f;
            var w = Win(ww, hh);
            var tiers = AuthenticGameDataManager.Menu.goldfish ?? new GoldfishTierDto[0];
            Img(w, 0f, 66f, mw, mh, Art("3057602907"));
            var m = Box(w, 0f, 66f, mw, mh, "Booth");
            Plate(m, 0f, 0f, mw, 96f * k, new Color(0.24f, 0.05f, 0.52f), new Color(0.25f, 0.06f, 0.54f));

            // Winged sign above the awning
            float mid = mw / 2f - 20f;
            for (int i = 0; i < 3; i++)
            {
                float wy = 20f + i * 24f, wl = 170f - i * 40f;
                Plate(w, mid - 330f - wl, wy, wl + 20f, 20f, new Color(1f, 0.80f, 0.30f), new Color(0.92f, 0.45f, 0.08f), 0f, 0f, 0f, wl * 0.5f);
                Plate(w, mid + 310f, wy, wl + 20f, 20f, new Color(1f, 0.80f, 0.30f), new Color(0.92f, 0.45f, 0.08f), 0f, 0f, wl * 0.5f, 0f);
            }
            Cutout(w, mid - 330f, 0f, 660f, 108f, new Color(0.95f, 0.24f, 0.18f), new Color(0.62f, 0.05f, 0.08f), Gold, 5f, 34f, 34f);
            Txt(w, mid - 290f, 4f, 580f, 100f, "GOLDEN CARP  <size=30><color=#FFE08A>Cá Chép Vàng</color></size>", 48, White, TextAnchor.MiddleCenter);
            Txt(m, mid - 330f, 46f, 660f, 44f, "Put diamonds in and the carp gives back 115% to 145%.", 24, Gold, TextAnchor.MiddleCenter);
            for (int i = 0; i < 2; i++)
                Medallion(w, i == 0 ? 24f : mw - 160f, 88f, 104f, Pic(PetIcon("Magikarp"), "icon_zhaocaimao"), new Color(0.98f, 0.78f, 0.30f), Gold);

            int cur = Array.FindIndex(tiers, t => !P.claimedKeys.Contains($"Carp_{t.id}"));
            int back = _picked.TryGetValue("carp", out int last) ? last : 0;
            string digits = back.ToString("D6");
            for (int i = 0; i < 6; i++)
                Txt(m, (157f + i * 97f) * k, 170f * k, 87f * k, 125f * k, digits[Mathf.Min(i, digits.Length - 1)].ToString(), 120, back > 0 ? Gold : new Color(0.75f, 0.42f, 0.25f), TextAnchor.MiddleCenter);
            Txt(m, 165f * k, 328f * k, 205f * k, 40f * k, cur < 0 ? "All rounds finished" : $"Round {cur + 1} of {tiers.Length}", 26, White);
            Txt(m, 165f * k, 366f * k, 205f * k, 40f * k, back > 0 ? $"Last return: {back:N0}" : "Your diamonds", 21, new Color(1f, 0.85f, 0.6f));
            Img(m, 180f * k, 429f * k, 36f * k, 36f * k, _hud.GetSprite("icon_zuanshi"), null, true);
            Txt(m, 220f * k, 420f * k, 122f * k, 53f * k, P.diamonds.ToString("N0"), 27, White, TextAnchor.MiddleCenter);
            Txt(m, 540f * k, 340f * k, 168f * k, 51f * k, cur < 0 ? "—" : $"Pay {tiers[cur].cost:N0}", 27, Gold, TextAnchor.MiddleCenter);
            Txt(m, 540f * k, 421f * k, 168f * k, 51f * k, cur < 0 ? "—" : $"{tiers[cur].cost * 115 / 100:N0} ~ {tiers[cur].cost * 145 / 100:N0}", 24, Lime, TextAnchor.MiddleCenter);
            var b = Box(m, 443f * k - 100f, 408f * k - 96f, 200f, 200f, "Draw");
            Img(b, 0f, 0f, 200f, 200f, Disc, new Color(0.45f, 0.20f, 0.03f));
            Img(b, 8f, 4f, 184f, 184f, Disc, cur < 0 ? new Color(0.55f, 0.50f, 0.45f) : new Color(1f, 0.70f, 0.16f));
            Img(b, 22f, 18f, 156f, 156f, Disc, cur < 0 ? new Color(0.68f, 0.64f, 0.60f) : new Color(1f, 0.86f, 0.38f));
            Txt(b, 24f, 46f, 152f, 96f, cur < 0 ? "Done" : "Draw", 46, new Color(0.45f, 0.14f, 0f), TextAnchor.MiddleCenter);
            if (cur >= 0) Click(b, () =>
            {
                var t = tiers[cur];
                if (!PayDiamonds(t.cost)) return;
                int ret = t.cost + Mathf.Max(20, t.cost * UnityEngine.Random.Range(15, 45) / 100);
                P.diamonds += ret;
                P.claimedKeys.Add($"Carp_{t.id}");
                _picked["carp"] = ret;
                Done($"Golden Carp Rebate: Invested {t.cost}, Received {ret} Diamonds!");
            });

            float sx = ww - side, sy = 92f, sh = mh - 40f;
            Cutout(w, sx, sy, side, sh, new Color(0.80f, 0.13f, 0.16f, 0.98f), new Color(0.44f, 0.04f, 0.10f, 0.98f), Gold, 4f, 20f, 20f);
            int won = cur < 0 ? tiers.Length : cur;
            Plate(w, sx - 24f, sy + 20f, side + 48f, 74f, new Color(1f, 0.84f, 0.36f), new Color(0.92f, 0.50f, 0.08f), 0f, 0f, 24f, 24f);
            Txt(w, sx, sy + 20f, side, 72f, $"Rounds {won} / {tiers.Length}", 31, GoldText, TextAnchor.MiddleCenter);
            Grid(w, sx + 18f, sy + 108f, side - 22f, sh - 126f, tiers.Length, 1, 62f, 7f, (c, i, cw) =>
            {
                bool ok = i < won, now = i == cur;
                Panel(c, 0f, 0f, cw, 62f, now ? new Color(1f, 0.80f, 0.28f) : new Color(0.30f, 0.02f, 0.06f, 0.85f), 1.4f);
                Img(c, 10f, 7f, 48f, 48f, _hud.GetSprite("icon_zuanshi"), null, true);
                Txt(c, 66f, 0f, 110f, 62f, tiers[i].cost.ToString("N0"), 26, now ? Ink : White);
                Txt(c, cw - 122f, 0f, 110f, 62f, ok ? "Done" : now ? "Now" : $"Round {i + 1}", 21, now ? Ink : ok ? Lime : Soft, TextAnchor.MiddleRight);
            });
            Plate(w, 40f, hh - 62f, ww - 80f, 56f, new Color(1f, 0.86f, 0.36f), new Color(0.95f, 0.60f, 0.12f), 30f, 30f, 0f, 0f);
            Txt(w, 90f, hh - 62f, ww - 180f, 54f, "Each round can be played once. Later rounds cost more and pay back more.", 23, GoldText, TextAnchor.MiddleCenter);
            CloseGold(w, ww - 64f, 14f, 62f);
        }

        #endregion

        #region Purse and VIP

        /// <summary>VIP badge with the bar to the next level; shared by the two violet purse bands.</summary>
        private void VipBar(Transform p, float x, float y, float w)
        {
            var vips = AuthenticGameDataManager.Menu.vips;
            var next = vips != null && vips.Length > 0 ? vips[Mathf.Min(vips.Length - 1, P.vipLevel + 1)] : null;
            Txt(p, x, y, 110f, 50f, $"VIP {P.vipLevel}", 34, Gold);
            Bar(p, x + 120f, y + 11f, w - 240f, 28f, next == null ? 1f : P.vipExp / (float)Mathf.Max(1, next.rmb), new Color(1f, 0.70f, 0.20f), new Color(0.10f, 0.01f, 0.22f));
            Txt(p, x + 120f, y + 11f, w - 240f, 28f, next == null ? "Top level" : $"{P.vipExp:N0} / {next.rmb:N0}", 20, White, TextAnchor.MiddleCenter);
            Txt(p, x + w - 110f, y, 110f, 50f, next == null ? "MAX" : $"VIP {next.id}", 34, Gold, TextAnchor.MiddleRight);
        }

        /// <summary>Recharge: violet band over the world, Meowth on the left, two rows of diamond packs.</summary>
        private void Recharge()
        {
            float bh = Mathf.Min(820f, H - 170f), by = (H - bh) / 2f + 26f;
            var b = Band(by, bh, new Color(0.34f, 0.12f, 0.62f, 0.95f), new Color(0.16f, 0.05f, 0.40f, 0.96f), new Color(1f, 0.45f, 0.95f));
            Txt(_root, 46f, by - 104f, 700f, 90f, "RECHARGE  <size=32>Nạp Xu</size>", 60, Gold);
            CloseMetal(b, W - 112f, -46f, 92f);
            float lw = Mathf.Clamp(W * 0.20f, 290f, 360f);
            VipBar(b, lw + 40f, 26f, W - lw - 470f);
            Btn(b, W - 400f, 18f, 270f, 66f, "View Privileges", Look.Yellow, () => _hud.OpenFeatureWindow("Welfare"), 24);

            // Meowth's coin corner
            Cutout(b, 36f, 30f, lw - 20f, bh - 92f, new Color(0.58f, 0.26f, 0.90f, 0.55f), new Color(0.20f, 0.05f, 0.44f, 0.75f), new Color(0.85f, 0.60f, 1f), 3f, 24f, 24f);
            float d = lw - 80f;
            Medallion(b, 66f, 66f, d, Pic(PetIcon("Meowth"), "icon_zhaocaimao"), new Color(1f, 0.86f, 0.46f), White);
            Txt(b, 46f, 84f + d, lw - 40f, 80f, "Fast and easy", 30, White, TextAnchor.MiddleCenter);
            Wallet(b, 36f + (lw - 20f) / 2f - 98f, 172f + d, new Color(0.08f, 0.01f, 0.20f, 0.9f), false);

            var list = AuthenticGameDataManager.Menu.recharges;
            float ch = (bh - 186f) / 2f;
            Grid(b, lw + 40f, 100f, W - lw - 80f, bh - 164f, list?.Length ?? 0, 4, ch, 16f, (c, i, cw) =>
            {
                var r = list[i];
                int gain = r.gain + r.extra;
                bool pink = i == 0;
                Cutout(c, 0f, 0f, cw, ch, pink ? new Color(1f, 0.56f, 0.80f) : new Color(0.22f, 0.62f, 0.86f), pink ? new Color(0.76f, 0.18f, 0.52f) : new Color(0.08f, 0.28f, 0.56f), pink ? new Color(1f, 0.86f, 0.95f) : new Color(0.60f, 0.92f, 1f), 3f, 16f, 16f);
                float g = Mathf.Min(ch - 170f, Mathf.Lerp(120f, 190f, Mathf.InverseLerp(60f, 6480f, r.gain)));
                Img(c, cw / 2f - g * 0.65f, ch / 2f - 22f - g * 0.65f, g * 1.3f, g * 1.3f, Disc, new Color(1f, 1f, 1f, 0.10f));
                Img(c, cw / 2f - g / 2f, ch / 2f - 22f - g / 2f, g, g, _hud.GetSprite("icon_zuanshi"), null, true);
                Txt(c, cw - 150f, 8f, 134f, 44f, "$" + r.price, 30, White, TextAnchor.MiddleRight);
                bool month = r.type == "EChargeType_Month";
                if (month || r.extra > 0)
                {
                    Plate(c, 0f, 14f, 136f, 40f, new Color(1f, 0.32f, 0.24f), new Color(0.78f, 0.06f, 0.10f), 0f, 0f, 20f, 0f);
                    Txt(c, 10f, 14f, 104f, 40f, month ? "30 DAYS" : "HOT", 21, White);
                }
                if (r.extra > 0) Txt(c, 10f, ch - 92f, cw - 20f, 32f, $"+{r.extra:N0} free", 21, Gold, TextAnchor.MiddleCenter);
                Plate(c, 3f, ch - 58f, cw - 6f, 46f, new Color(0f, 0f, 0f, 0.38f), new Color(0f, 0f, 0f, 0.38f));
                Txt(c, 10f, ch - 58f, cw - 20f, 46f, $"{r.gain:N0} Diamonds", 27, White, TextAnchor.MiddleCenter);
                Click(c, () =>
                {
                    P.diamonds += gain;
                    P.vipExp += Mathf.Max(60, r.gain);
                    P.vipLevel = Mathf.Min(20, P.vipLevel + 1);
                    Done($"Recharged +{gain:N0} Diamonds! VIP Level is now VIP {P.vipLevel}.");
                });
            });
            Txt(b, 40f, bh - 54f, W - 80f, 44f, "Tap a pack to buy it. Every purchase also raises your VIP level.", 22, Soft, TextAnchor.MiddleCenter);
        }

        /// <summary>VIP privileges: same violet band, one level at a time with its offer on the right and arrows at the edges.</summary>
        private void VipPrivileges()
        {
            var vips = AuthenticGameDataManager.Menu.vips;
            if (vips == null || vips.Length == 0) return;
            int sel = _picked.ContainsKey("vip") ? Picked("vip", vips.Length) : Mathf.Clamp(P.vipLevel, 0, vips.Length - 1);
            var v = vips[sel];
            float bh = Mathf.Min(740f, H - 230f), by = (H - bh) / 2f + 46f;
            var b = Band(by, bh, new Color(0.34f, 0.12f, 0.62f, 0.95f), new Color(0.16f, 0.05f, 0.40f, 0.96f), new Color(1f, 0.45f, 0.95f));
            Txt(_root, 0f, by - 120f, W, 100f, $"VIP {v.id} PRIVILEGES  <size=32>Quyền VIP {v.id}</size>", 58, Gold, TextAnchor.MiddleCenter);
            CloseMetal(b, W - 112f, -46f, 92f);

            const float x = 170f;
            float w = W - 2f * x;
            var coin = Box(b, x, 20f, 270f, 76f, "Recharge");
            Medallion(coin, 0f, 0f, 76f, Pic("icon_chongzhi"), new Color(0.45f, 0.20f, 0.06f), Gold);
            Txt(coin, 88f, 0f, 180f, 76f, "Recharge", 30, Gold);
            Click(coin, () => _hud.OpenFeatureWindow("Recharge"));
            VipBar(b, x + 290f, 33f, w - 330f);

            float rw = 470f, lw = w - rw - 24f, ph = bh - 152f;
            Cutout(b, x, 116f, lw, ph, new Color(0.20f, 0.05f, 0.40f, 0.85f), new Color(0.10f, 0.02f, 0.24f, 0.9f), new Color(0.72f, 0.46f, 1f), 3f, 22f, 22f);
            (string cap, int val)[] rows = { ("Buy stamina", v.vitBuy), ("Use the Gold Hand", v.zhaocai), ("Fight extra arena battles", v.pvpMax), ("Sweep stages instantly", v.sweep) };
            float rh = (ph - 40f) / 6f;
            Txt(b, x + 34f, 130f, lw - 68f, rh, $"Reach {v.rmb:N0} VIP points to enjoy:", 27, Gold);
            for (int i = 0; i < rows.Length; i++)
                Txt(b, x + 34f, 130f + (i + 1) * rh, lw - 68f, rh, $"{i + 1}.  {rows[i].cap}  <color=#58FF88>{rows[i].val}</color>  times a day", 27, White);
            Txt(b, x + 34f, 130f + 5f * rh, lw - 68f, rh, $"5.  Save up to  <color=#58FF88>{v.skillMax}</color>  skill points", 27, White);

            VipPackDto pack = null;
            foreach (var q in AuthenticGameDataManager.Menu.vipPacks ?? new VipPackDto[0]) if (q != null && q.vip % 100 == v.id) { pack = q; break; }
            float gx = x + lw + 24f;
            Cutout(b, gx, 116f, rw, ph, new Color(0.50f, 0.18f, 0.74f, 0.9f), new Color(0.26f, 0.06f, 0.46f, 0.92f), new Color(0.95f, 0.74f, 1f), 3f, 22f, 22f);
            Txt(b, gx, 126f, rw, 52f, "VIP Offer", 32, White, TextAnchor.MiddleCenter);
            if (pack == null) Txt(b, gx + 20f, 220f, rw - 40f, 160f, "No gift pack at this level.", 25, Soft, TextAnchor.MiddleCenter, false);
            else
            {
                float sz = Mathf.Min(170f, ph - 260f);
                Slot(b, gx + rw / 2f - sz - 10f, 186f, sz, "icon_dalibao", 6);
                Slot(b, gx + rw / 2f + 10f, 186f, sz, "icon_jinbi", 5);
                Txt(b, gx + rw / 2f + 10f, 186f + sz - 40f, sz - 12f, 32f, "50,000", 23, White, TextAnchor.MiddleRight);
                float py = 116f + ph - 176f;
                Panel(b, gx + 24f, py, rw - 48f, 50f, new Color(0.10f, 0.02f, 0.24f, 0.85f), 1.4f);
                if (pack.orig > 0)
                {
                    Price(b, gx + 40f, py + 7f, 180f, 36f, "icon_zuanshi", pack.orig.ToString("N0"), 24, Soft);
                    Flat(b, gx + 60f, py + 23f, 140f, 4f, new Color(1f, 0.3f, 0.3f));
                }
                Price(b, pack.orig > 0 ? gx + 230f : gx + rw / 2f - 100f, py + 7f, 200f, 36f, "icon_zuanshi", pack.price > 0 ? pack.price.ToString("N0") : "Free", 27, Gold);
                string key = $"VipPack_{pack.id}";
                bool locked = P.vipLevel < v.id;
                Btn(b, gx + rw / 2f - 130f, py + 66f, 260f, 88f, P.claimedKeys.Contains(key) ? "Claimed" : locked ? $"VIP {v.id}" : pack.price > 0 ? "Buy" : "Claim", locked ? Look.Dark : Look.Yellow, () =>
                {
                    if (locked) { _hud.ShowToastMsg($"Requires VIP {v.id}."); return; }
                    if (!PayDiamonds(pack.price)) return;
                    P.gold += 50000;
                    P.claimedKeys.Add(key);
                    Done($"Claimed VIP {v.id} Bundle!");
                }, 36);
            }
            void Edge(bool right, int to)
            {
                bool ok = to >= 0 && to < vips.Length;
                float ax = right ? W - 128f : 36f;
                Arrow(b, ax, bh / 2f - 60f, 92f, 120f, right, ok ? () => Pick("vip", to) : (Action)null);
                if (ok) Txt(b, ax - 20f, bh / 2f + 62f, 132f, 40f, $"VIP {vips[to].id}", 25, Gold, TextAnchor.MiddleCenter);
            }
            Edge(false, sel - 1);
            Edge(true, sel + 1);
        }

        #endregion

        #region Ranking, store, guild, mail, friends

        /// <summary>Record hall: steel bar, pointed teal category buttons left, rows tinted by place with the medal on the right.</summary>
        private void Ranking()
        {
            var s = FullScreen(null, White);
            Plate(s, 0f, 0f, W, H, new Color(0.05f, 0.22f, 0.28f, 0.99f), new Color(0.02f, 0.09f, 0.13f, 0.99f));
            MetalBar(s, "RANKING", "Bảng Xếp Hạng");

            var groups = new List<string>();
            var ranks = AuthenticGameDataManager.Menu.rankings ?? new RankingCfgDto[0];
            foreach (var r in ranks) if (r != null && !groups.Contains(r.type)) groups.Add(r.type);
            groups.Insert(0, "Combat Power");
            int open = Picked("group", groups.Count);
            var subs = new List<RankingCfgDto>();
            foreach (var r in ranks) if (r != null && r.type == groups[open]) subs.Add(r);
            int sub = Picked("sub" + open, subs.Count);

            const float gh = 74f, sh = 54f;
            var rail = Scroll(s, 22f, 110f, 350f, H - 132f, groups.Count * (gh + 8f) + subs.Count * (sh + 5f));
            float y = 0f;
            for (int i = 0; i < groups.Count; i++)
            {
                int g = i;
                bool on = i == open;
                var b = Cutout(rail, 0f, y, 336f, gh, on ? new Color(1f, 0.86f, 0.38f) : new Color(0.12f, 0.52f, 0.60f), on ? new Color(0.88f, 0.52f, 0.08f) : new Color(0.05f, 0.29f, 0.36f), on ? new Color(1f, 0.96f, 0.70f) : new Color(0.34f, 0.80f, 0.86f), 3f, 26f, gh / 2f);
                Txt(b, 32f, 0f, 272f, gh, groups[i], 25, on ? GoldText : White, TextAnchor.MiddleCenter);
                Click(b, () => Pick("group", g));
                y += gh + 8f;
                if (!on) continue;
                for (int j = 0; j < subs.Count; j++)
                {
                    int q = j;
                    bool pickd = j == sub;
                    var c = Plate(rail, 26f, y, 284f, sh, pickd ? new Color(0.72f, 0.52f, 0.16f) : new Color(0.16f, 0.46f, 0.32f), pickd ? new Color(0.46f, 0.28f, 0.06f) : new Color(0.08f, 0.28f, 0.20f), 12f, 12f, 12f, 12f);
                    Txt(c, 18f, 0f, 248f, sh, subs[j].cls, 21, pickd ? Gold : White, TextAnchor.MiddleCenter);
                    Click(c, () => Pick("sub" + open, q));
                    y += sh + 5f;
                }
            }

            var pick = subs.Count > 0 ? subs[sub] : null;
            string board = pick != null ? pick.cls : "Combat Power", unit = pick != null ? pick.unit : "Power";
            float x = 392f, w = W - x - 26f;
            Txt(s, x, 106f, w - 340f, 50f, $"{board}   <size=20><color=#9FD8DE>{(pick == null && P.liveLeaderboard.Count == 0 ? "Computer trainers until the server is connected" : pick != null && pick.cross == 1 ? "All servers" : "This server")} · ranked by {unit}</color></size>", 29, White);
            Btn(s, x + w - 330f, 104f, 318f, 54f, "Worship Champion", Look.Yellow, () =>
            {
                if (GameProgress.Today("worship") >= 3) { _hud.ShowToastMsg("Three times a day are enough."); return; }
                GameProgress.Count("worship");
                P.gold += 1000;
                Done($"Worshipped the {board} champion! +1,000 Gold.", false);
            }, 21);

            // Only the power board has live player data; others say so instead of inventing names
            bool offline = P.liveLeaderboard.Count == 0;
            var live = pick == null ? (offline ? Encounters.Neighbours() : P.liveLeaderboard) : new List<LiveLeaderboardEntryDto>();
            float bodyH = H - 172f - 130f;
            if (live.Count == 0)
            {
                Glass(s, x, 170f, w - 12f, bodyH - 10f);
                Img(s, x + w / 2f - 80f, 170f + bodyH / 2f - 130f, 160f, 160f, Pic("icon_paihang"), new Color(1f, 1f, 1f, 0.45f), true);
                Txt(s, x, 170f + bodyH / 2f + 40f, w, 50f, pick == null ? "Connect to the server to see the live ranking." : "No results on this board yet.", 25, Soft, TextAnchor.MiddleCenter, false);
            }
            Grid(s, x, 170f, w, bodyH, live.Count, 1, 108f, 8f, (c, i, cw) =>
            {
                var r = live[i];
                Color a = i == 0 ? new Color(0.86f, 0.42f, 0.12f) : i == 1 ? new Color(0.68f, 0.58f, 0.16f) : i == 2 ? new Color(0.24f, 0.58f, 0.28f) : new Color(0.10f, 0.42f, 0.48f);
                RankRow(c, cw, a, (i + 1).ToString(), r.trainerName, $"Lv.{r.level}   VIP {r.vipLevel}   {r.guildName}", r.signaturePokemon, $"{unit}: {r.combatPower:N0}");
            });
            var me = Box(s, x, H - 122f, w - 16f, 104f, "Me");
            RankRow(me, w - 16f, new Color(0.50f, 0.88f, 0.94f), "—", P.trainerName, $"Lv.{P.level}   VIP {P.vipLevel}   {P.guildName}", P.team.Count > 0 ? P.team[0].name : "", $"Power: {P.ComputeTotalCombatPower():N0}");
        }

        private void RankRow(RectTransform c, float w, Color tone, string place, string name, string info, string pet, string score)
        {
            float h = c.sizeDelta.y;
            Color lite = Color.Lerp(tone, White, 0.35f);
            Cutout(c, 0f, 0f, w, h, tone, new Color(tone.r * 0.55f, tone.g * 0.55f, tone.b * 0.55f), lite, 2f, 14f, 14f);
            Medallion(c, 16f, 8f, h - 16f, Pic(PetIcon(pet), "icon_zhujue"), new Color(0.03f, 0.14f, 0.20f), lite);
            Plate(c, h + 14f, 12f, w * 0.32f, h * 0.44f, new Color(0f, 0.06f, 0.10f, 0.70f), new Color(0f, 0.06f, 0.10f, 0.70f), 0f, 0f, 22f, 0f);
            Txt(c, h + 28f, 12f, w * 0.32f - 40f, h * 0.44f, name, 26, White);
            Txt(c, h + 28f, h * 0.58f, w * 0.34f, h * 0.32f, info, 18, White, TextAnchor.MiddleLeft, false);
            Txt(c, w * 0.46f, 0f, w * 0.38f, h, score, 28, White, TextAnchor.MiddleCenter);
            bool medal = place == "1" || place == "2" || place == "3";
            float d = h - 22f;
            if (medal)
            {
                Color m = place == "1" ? new Color(1f, 0.80f, 0.24f) : place == "2" ? new Color(0.82f, 0.88f, 0.95f) : new Color(0.88f, 0.55f, 0.32f);
                Plate(c, w - d - 8f, 2f, d * 0.7f, 34f, new Color(0.90f, 0.20f, 0.22f), new Color(0.62f, 0.05f, 0.10f), 0f, 0f, 16f, 16f);
                Medallion(c, w - d - 20f, 14f, d, null, new Color(m.r * 0.72f, m.g * 0.66f, m.b * 0.6f), m);
                Txt(c, w - d - 20f, 14f, d, d, place, 42, White, TextAnchor.MiddleCenter);
            }
            else
            {
                Cutout(c, w - d - 20f, 11f, d, d, new Color(0.05f, 0.20f, 0.27f), new Color(0.02f, 0.11f, 0.16f), lite, 3f, d / 4f, d / 2f);
                Txt(c, w - d - 14f, 11f, d - 12f, d, place, 32, White, TextAnchor.MiddleCenter);
            }
        }

        /// <summary>Store: steel bar with the purse, shop tabs under it and two rows of dark cards inside bright brackets.</summary>
        private void Store()
        {
            var s = FullScreen(null, White);
            Plate(s, 0f, 0f, W, H, new Color(0.04f, 0.20f, 0.26f, 0.99f), new Color(0.02f, 0.08f, 0.12f, 0.99f));
            MetalBar(s, "POKÉ MART", "Đổi Vật Phẩm");
            if (_tab == 1 || _tab == 2)
            {
                Panel(s, 24f, 21f, 250f, 46f, new Color(0f, 0.08f, 0.12f, 0.85f), 1.2f);
                Img(s, 32f, 25f, 38f, 38f, Pic(_tab == 1 ? "icon_daoguanjifen" : "icon_huobigonghui", "icon_jinbi"), null, true);
                Txt(s, 78f, 21f, 184f, 46f, (_tab == 1 ? P.arenaCoins : P.guildCoins).ToString("N0"), 25, White, TextAnchor.MiddleRight);
            }
            else Wallet(s, 24f, 22f, new Color(0f, 0.08f, 0.12f, 0.85f));

            string[] tabs = GetTabsForFeature("Store");
            for (int i = 0; i < tabs.Length; i++)
            {
                int t = i;
                bool on = i == _tab;
                var b = Cutout(s, 50f + i * 246f, 108f, 234f, 66f, on ? new Color(1f, 0.86f, 0.38f) : new Color(0.12f, 0.50f, 0.58f), on ? new Color(0.88f, 0.52f, 0.08f) : new Color(0.05f, 0.28f, 0.35f), on ? new Color(1f, 0.96f, 0.70f) : new Color(0.34f, 0.80f, 0.86f), 3f, 16f, 16f);
                Txt(b, 10f, 0f, 214f, 66f, tabs[i], 26, on ? GoldText : White, TextAnchor.MiddleCenter);
                if (on) Plate(s, 50f + i * 246f + 97f, 173f, 40f, 16f, new Color(0.88f, 0.52f, 0.08f), new Color(0.88f, 0.52f, 0.08f), 0f, 0f, 20f, 20f);
                else Click(b, () => GoTab(t));
            }
            string say = _tab == 1 ? "Arena coins are won in the Champions League." : _tab == 2 ? "Guild coins come from helping your guild." : _tab == 3 ? "Every shop in the region, and when it opens." : "Tap a card to buy one.";
            Txt(s, 1060f, 108f, W - 1100f, 66f, say, 22, Soft, TextAnchor.MiddleRight, false);

            float ax = 34f, ay = 200f, aw = W - 68f, ah = H - 232f;
            Plate(s, ax, ay, aw, ah, new Color(0f, 0.12f, 0.17f, 0.7f), new Color(0f, 0.06f, 0.10f, 0.7f));
            Brackets(s, ax, ay, aw, ah, 60f, 6f, GlassRim);
            if (_tab == 3)
            {
                var shops = AuthenticGameDataManager.Menu.shops ?? new ShopTypeCfgDto[0];
                Grid(s, ax + 26f, ay + 24f, aw - 44f, ah - 48f, shops.Length, 3, 132f, 14f, (c, i, cw) =>
                {
                    Cutout(c, 0f, 0f, cw, 132f, new Color(0.10f, 0.40f, 0.48f), new Color(0.04f, 0.21f, 0.27f), new Color(0.24f, 0.62f, 0.68f), 2f, 14f, 14f);
                    Img(c, 18f, 24f, 84f, 84f, Pic("icon_shop"), null, true);
                    Txt(c, 118f, 14f, cw - 132f, 46f, ShopName(shops[i].type), 26, Gold);
                    Txt(c, 118f, 60f, cw - 132f, 60f, shops[i].tip, 19, White, TextAnchor.UpperLeft, false);
                    Click(c, () => GoTab(shops[i].type == "ShopType_JJC" ? 1 : shops[i].type == "ShopType_GongHui" ? 2 : 0));
                });
                return;
            }
            var goods = GoodsFor(_tab);
            float ch = (ah - 48f - 18f) / 2f;
            Grid(s, ax + 26f, ay + 24f, aw - 44f, ah - 48f, goods.Count, 6, ch, 18f, (c, i, cw) => GoodCard(c, cw, ch, goods[i], _tab));
        }

        private void GoodCard(RectTransform c, float cw, float h, ShopGoodDto g, int shop)
        {
            int price = shop == 1 ? g.pvp : shop == 2 ? g.guild : g.rmb > 0 ? g.rmb : g.coin;
            string coin = shop == 1 ? "icon_daoguanjifen" : shop == 2 ? "icon_huobigonghui" : g.rmb > 0 ? "icon_zuanshi" : "icon_jinbi";
            bool can = (shop == 1 ? P.arenaCoins : shop == 2 ? P.guildCoins : g.rmb > 0 ? P.diamonds : P.gold) >= price;
            Cutout(c, 0f, 0f, cw, h, new Color(0.10f, 0.40f, 0.48f), new Color(0.04f, 0.21f, 0.27f), new Color(0.24f, 0.62f, 0.68f), 2f, 16f, 16f);
            Plate(c, 2f, 14f, cw - 4f, 58f, new Color(0f, 0.10f, 0.15f, 0.65f), new Color(0f, 0.10f, 0.15f, 0.65f));
            Txt(c, 12f, 14f, cw - 24f, 58f, g.name, 23, White, TextAnchor.MiddleCenter, true, 12);
            float sz = Mathf.Min(cw - 70f, h - 164f);
            Slot(c, (cw - sz) / 2f, 82f + (h - 164f - sz) / 2f, sz, g.iconKey, 4, "icon_shop");
            Plate(c, 16f, h - 68f, cw - 32f, 52f, new Color(0f, 0.08f, 0.12f, 0.85f), new Color(0f, 0.08f, 0.12f, 0.85f), 16f, 0f, 16f, 0f);
            Price(c, 24f, h - 62f, cw - 48f, 40f, coin, price.ToString("N0"), 27, can ? White : new Color(1f, 0.48f, 0.42f));
            Click(c, () =>
            {
                if (shop == 1)
                {
                    if (!can) { _hud.ShowToastMsg("Not enough Arena Coins."); return; }
                    P.arenaCoins -= price;
                }
                else if (shop == 2)
                {
                    if (!can) { _hud.ShowToastMsg("Not enough Guild Coins."); return; }
                    P.guildCoins -= price;
                }
                else if (g.rmb > 0 ? !PayDiamonds(price) : !PayGold(price)) return;
                AddToBag(g.itemId, 1);
                Done($"Purchased [{g.name}]! Stored in Backpack.");
            });
        }

        /// <summary>Guild hall: steel bar, guild facts left, notice right and the big facility icons along the bottom.</summary>
        private void Guild()
        {
            var s = FullScreen(Art("3712589288"), new Color(0.55f, 0.62f, 0.72f));
            MetalBar(s, "GUILD", "Công Hội");
            const float foot = 230f, top = 114f;
            float h = H - foot - top - 26f, lw = W * 0.42f - 40f;
            Glass(s, 30f, top, lw, h);
            Cutout(s, 58f, top + 26f, 150f, 150f, new Color(0.14f, 0.48f, 0.70f), new Color(0.05f, 0.20f, 0.40f), Gold, 6f, 75f, 38f);
            Img(s, 58f + 34f, top + 60f, 82f, 82f, Pic("icon_shetuan"), null, true);
            Txt(s, 232f, top + 34f, lw - 230f, 66f, string.IsNullOrEmpty(P.guildName) ? "No guild" : P.guildName, 40, Gold);
            Txt(s, 232f, top + 104f, lw - 230f, 44f, "Hector City", 24, Soft);
            (string c, string v)[] facts =
            {
                ("Member", P.trainerName), ("Trainer level", "Lv." + P.level), ("Your power", P.ComputeTotalCombatPower().ToString("N0")),
                ("Guild coins", P.guildCoins.ToString("N0")), ("VIP", P.vipLevel.ToString())
            };
            float fh = (h - 226f) / facts.Length;
            for (int i = 0; i < facts.Length; i++)
            {
                float fy = top + 200f + i * fh;
                Plate(s, 56f, fy, lw - 52f, fh - 8f, new Color(0f, 0.10f, 0.15f, 0.75f), new Color(0f, 0.10f, 0.15f, 0.75f), 0f, 0f, 24f, 0f);
                Flat(s, 56f, fy, 6f, fh - 8f, GlassRim);
                Txt(s, 80f, fy, 260f, fh - 8f, facts[i].c, 25, Soft);
                Txt(s, 300f, fy, lw - 330f, fh - 8f, facts[i].v, 27, White, TextAnchor.MiddleRight);
            }

            float nx = 30f + lw + 20f, nw = W - nx - 30f;
            Glass(s, nx, top, nw, h);
            Notch(s, nx + nw / 2f, top, 420f, "Notice", "Thông Báo");
            var news = P.liveAnnouncements;
            if (news.Count == 0) Txt(s, nx + 40f, top + 90f, nw - 80f, h - 220f, "No announcements right now.", 26, Soft, TextAnchor.MiddleCenter, false);
            Grid(s, nx + 30f, top + 84f, nw - 48f, h - 200f, news.Count, 1, 104f, 8f, (c, i, cw) =>
            {
                Plate(c, 0f, 0f, cw, 104f, new Color(0f, 0.10f, 0.15f, 0.75f), new Color(0f, 0.10f, 0.15f, 0.75f));
                Txt(c, 18f, 6f, cw - 36f, 38f, news[i].title, 24, Gold);
                Txt(c, 18f, 46f, cw - 36f, 52f, news[i].content, 19, White, TextAnchor.UpperLeft, false);
            });
            Btn(s, nx + nw / 2f - 340f, top + h - 100f, 320f, 76f, "Guild Chat", Look.Cyan, () => _hud.OpenFeatureWindow("Chat", 1), 27);
            Btn(s, nx + nw / 2f + 20f, top + h - 100f, 320f, 76f, "Find Trainers", Look.Yellow, () => _hud.OpenFeatureWindow("Friends"), 27);

            float sy = H - foot;
            Plate(s, 0f, sy, W, foot, new Color(0.04f, 0.18f, 0.25f, 0.96f), new Color(0.01f, 0.07f, 0.11f, 0.98f));
            Flat(s, 0f, sy, W, 4f, GlassRim);
            (string t, string icon, Action a)[] go =
            {
                ("Guild Shop", "icon_shop", () => _hud.OpenFeatureWindow("Store", 2)), ("Technology", "icon_tianfu", () => _hud.OpenFeatureWindow("Talent")),
                ("Boss Raid", "icon_shijieboss", () => _hud.OpenFeatureWindow("Trial", 2)), ("Ranking", "icon_paihang", () => _hud.OpenFeatureWindow("Ranking")),
                ("Guild War", "icon_gonghuizhan", () => _hud.OpenFeatureWindow("Mode:10013")), ("Guild Hall", "icon_shetuan", () => _hud.OpenFeatureWindow("GuildHall"))
            };
            float step = (W - 80f) / go.Length;
            for (int i = 0; i < go.Length; i++)
            {
                var b = Box(s, 40f + i * step, sy + 16f, step, foot - 26f, "Facility");
                Cutout(b, step / 2f - 70f, 0f, 140f, 140f, new Color(0.14f, 0.55f, 0.66f), new Color(0.05f, 0.26f, 0.36f), new Color(0.55f, 0.95f, 1f), 4f, 35f, 70f);
                Img(b, step / 2f - 48f, 22f, 96f, 96f, Pic(go[i].icon, "icon_shetuan"), null, true);
                Txt(b, 0f, 146f, step, 42f, go[i].t, 26, White, TextAnchor.MiddleCenter);
                Click(b, go[i].a);
            }
        }

        /// <summary>Mailbox: one glass window. Letters left, the open letter right, filters as metal tabs on the edge.</summary>
        private void Mailbox()
        {
            const float ww = 1420f, hh = 880f;
            var w = Win(ww, hh, -40f, 10f);
            Glass(w, 0f, 0f, ww, hh);
            Notch(w, ww / 2f, 0f, 420f, "Mail", "Hộp Thư");
            string Key(MailCfgDto m) => !string.IsNullOrEmpty(m.serverId) ? $"SrvMail_{m.serverId}" : $"OrigMail_{m.id}";
            bool Read(MailCfgDto m) => P.claimedKeys.Contains(Key(m));
            var every = new List<MailCfgDto>(P.liveServerMails);
            foreach (var m in AuthenticGameDataManager.Menu.mails ?? new MailCfgDto[0]) if (m != null) every.Add(m);
            every.RemoveAll(m => P.claimedKeys.Contains("Del" + Key(m)));
            var list = every.FindAll(m => _tab == 0 || _tab == 1 && !Read(m) || _tab == 2 && Read(m) || _tab == 3 && m.id > 20 && string.IsNullOrEmpty(m.serverId));
            int Dia(MailCfgDto m) => m.rewardDiamonds > 0 ? m.rewardDiamonds : 100;
            int Coins(MailCfgDto m) => m.rewardGold > 0 ? m.rewardGold : 15000;

            Btn(w, 34f, 18f, 220f, 58f, "Delete Read", Look.Cyan, () =>
            {
                int n = 0;
                foreach (var m in every) if (Read(m)) { P.claimedKeys.Add("Del" + Key(m)); n++; }
                if (n == 0) { _hud.ShowToastMsg("No read mail to delete."); return; }
                _picked.Remove("mail");
                Done($"Deleted {n} read letters.");
            }, 22);
            Btn(w, ww - 330f, 18f, 220f, 58f, "Claim All", Look.Yellow, () =>
            {
                int n = 0, dia = 0, gold = 0;
                foreach (var m in every)
                    if (!Read(m)) { P.claimedKeys.Add(Key(m)); dia += Dia(m); gold += Coins(m); n++; }
                if (n == 0) { _hud.ShowToastMsg("Everything is already claimed."); return; }
                P.diamonds += dia;
                P.gold += gold;
                Done($"Claimed {n} letters: +{dia:N0} Diamonds & +{gold:N0} Gold!");
            }, 22);
            CloseMetal(w, ww - 62f, -26f, 88f);
            SideTabs(w, ww - 4f, 120f, 92f, 150f, 12f, GetTabsForFeature("Mailbox"), _tab, GoTab);
            Txt(w, 40f, hh - 52f, ww - 80f, 38f, $"{list.Count} letters", 21, Soft);
            if (list.Count == 0) { Txt(w, 0f, 100f, ww, hh - 200f, "No letters here.", 30, Soft, TextAnchor.MiddleCenter); return; }

            int sel = Picked("mail", list.Count);
            Grid(w, 34f, 96f, 540f, hh - 160f, list.Count, 1, 106f, 10f, (c, i, cw) =>
            {
                bool read = Read(list[i]), on = i == sel;
                Plate(c, 0f, 0f, cw, 106f, on ? new Color(0.16f, 0.58f, 0.68f) : new Color(0.04f, 0.24f, 0.31f), on ? new Color(0.07f, 0.36f, 0.46f) : new Color(0.02f, 0.15f, 0.20f));
                if (on) Brackets(c, 0f, 0f, cw, 106f, 26f, 5f, White);
                // Envelope with a flap; the wax seal is gone once it was opened
                Color paper = read ? new Color(0.62f, 0.70f, 0.74f) : White;
                Flat(c, 18f, 22f, 92f, 62f, paper);
                Plate(c, 18f, 22f, 92f, 36f, new Color(paper.r * 0.84f, paper.g * 0.86f, paper.b * 0.90f), new Color(paper.r * 0.74f, paper.g * 0.78f, paper.b * 0.84f), 0f, 0f, 44f, 44f);
                if (!read) Img(c, 51f, 45f, 26f, 26f, Disc, new Color(0.95f, 0.62f, 0.12f));
                Txt(c, 128f, 10f, cw - 150f, 46f, list[i].title, 24, read ? Soft : White);
                Txt(c, 128f, 56f, cw - 150f, 36f, read ? $"{list[i].sender} · read" : list[i].sender, 19, new Color(0.55f, 0.86f, 0.90f), TextAnchor.MiddleLeft, false);
                Click(c, () => Pick("mail", i));
            });

            var s = list[sel];
            float rx = 594f, rw = ww - rx - 40f, rh = hh - 160f;
            Cutout(w, rx, 96f, rw, rh, new Color(0f, 0.13f, 0.18f, 0.85f), new Color(0f, 0.09f, 0.13f, 0.85f), new Color(0.18f, 0.55f, 0.62f), 2f, 16f, 16f);
            Txt(w, rx + 30f, 112f, rw - 60f, 56f, $"〔{s.title}〕", 32, Gold, TextAnchor.MiddleCenter);
            Flat(w, rx + 30f, 174f, rw - 60f, 2f, new Color(0.30f, 0.84f, 0.90f, 0.5f));
            Txt(w, rx + 36f, 192f, rw - 72f, rh - 380f, $"Dear {P.trainerName},\n\n{s.content}\n\n<color=#9FE6EC>— {s.sender}</color>", 26, White, TextAnchor.UpperLeft, false);
            float ay = 96f + rh - 252f;
            Flat(w, rx + 30f, ay, rw - 60f, 2f, new Color(0.30f, 0.84f, 0.90f, 0.5f));
            Txt(w, rx + 36f, ay + 8f, 300f, 40f, "Attached:", 24, Cyan);
            Slot(w, rx + 36f, ay + 56f, 112f, "icon_zuanshi", 5);
            Txt(w, rx + 36f, ay + 170f, 112f, 32f, $"x{Dia(s):N0}", 21, White, TextAnchor.MiddleCenter);
            Slot(w, rx + 172f, ay + 56f, 112f, "icon_jinbi", 4);
            Txt(w, rx + 172f, ay + 170f, 112f, 32f, $"x{Coins(s):N0}", 21, White, TextAnchor.MiddleCenter);
            if (!string.IsNullOrEmpty(s.attSummary)) Txt(w, rx + 36f, ay + 204f, rw - 72f, 40f, s.attSummary, 18, Soft, TextAnchor.MiddleLeft, false, 11);
            Btn(w, rx + rw - 300f, ay + 74f, 264f, 84f, Read(s) ? "Claimed" : "Extract", Look.Yellow, () =>
            {
                P.claimedKeys.Add(Key(s));
                P.diamonds += Dia(s);
                P.gold += Coins(s);
                // The letter leaves the "New" list, so the next one slides under the cursor
                Done($"Claimed Mail [{s.title}]: +{Dia(s)} Diamonds & +{Coins(s):N0} Gold!");
            }, 31);
        }

        private string _find = "";

        private static RivalTrainer FriendTeam(LiveLeaderboardEntryDto r)
        {
            int seed = 0;
            foreach (char c in r.trainerName ?? "") seed = (seed * 31 + c) & 0xFFFF;
            var t = Encounters.Rival(seed, Mathf.Clamp(r.combatPower, 10000, 3000000));
            t.name = r.trainerName;
            return t;
        }

        /// <summary>Friends: glass window with three slanted tabs on top and trainer cards in two columns.</summary>
        private void Friends()
        {
            const float ww = 1340f, hh = 850f;
            var w = Win(ww, hh, 0f, 20f);
            Glass(w, 0f, 0f, ww, hh);
            string[] tabs = GetTabsForFeature("Friends");
            for (int i = 0; i < tabs.Length; i++)
            {
                int t = i;
                bool on = i == _tab;
                var b = Plate(w, 50f + i * 268f, -24f, 290f, 78f, on ? new Color(1f, 0.86f, 0.38f) : new Color(0.14f, 0.54f, 0.62f), on ? new Color(0.90f, 0.54f, 0.08f) : new Color(0.05f, 0.29f, 0.36f), 30f, 0f, 30f, 0f);
                Txt(b, 34f, 0f, 222f, 78f, tabs[i], 28, on ? GoldText : White, TextAnchor.MiddleCenter);
                if (!on) Click(b, () => GoTab(t));
            }
            CloseMetal(w, ww - 62f, -30f, 88f);
            float top = 82f;
            var list = (P.liveLeaderboard.Count > 0 ? P.liveLeaderboard : Encounters.Neighbours()).FindAll(r => r != null && r.trainerName != P.trainerName);
            if (_tab == 1) list.RemoveAll(r => r.guildName != P.guildName);
            if (_tab == 2)
            {
                Txt(w, 40f, 76f, 220f, 64f, "Trainer name", 25, Cyan);
                var field = Panel(w, 260f, 78f, 700f, 60f, White, 1.2f);
                field.GetComponent<Image>().raycastTarget = true;
                var text = Txt(field, 20f, 4f, 660f, 52f, "", 25, new Color(0.08f, 0.18f, 0.24f), TextAnchor.MiddleLeft, false);
                text.supportRichText = false;
                text.resizeTextForBestFit = false;
                var hint = Txt(field, 20f, 4f, 660f, 52f, "Type part of a name…", 25, new Color(0.40f, 0.48f, 0.54f), TextAnchor.MiddleLeft, false);
                var inp = field.gameObject.AddComponent<InputField>();
                inp.textComponent = text;
                inp.placeholder = hint;
                inp.text = _find;
                inp.onValueChanged.AddListener(v => _find = v);
                Btn(w, 980f, 74f, 220f, 68f, "Search", Look.Yellow, Reopen, 27);
                top = 160f;
                if (_find.Trim() != "") list.RemoveAll(r => (r.trainerName ?? "").IndexOf(_find.Trim(), StringComparison.OrdinalIgnoreCase) < 0);
            }
            if (list.Count == 0)
            {
                Img(w, ww / 2f - 90f, 270f, 180f, 180f, Pic("icon_haoyou"), new Color(1f, 1f, 1f, 0.7f), true);
                Txt(w, 100f, 470f, ww - 200f, 110f, P.liveLeaderboard.Count == 0 ? "No trainers to show yet.\nConnect to the server to meet other players." : "Nobody matches.", 27, Soft, TextAnchor.MiddleCenter, false);
            }
            Grid(w, 36f, top, ww - 64f, hh - top - 110f, list.Count, 2, 138f, 14f, (c, i, cw) =>
            {
                var r = list[i];
                bool mate = P.claimedKeys.Contains("Friend_" + r.trainerName), sent = P.claimedKeys.Contains("Day_vit_" + r.trainerName);
                Cutout(c, 0f, 0f, cw, 138f, new Color(0.10f, 0.42f, 0.50f), new Color(0.04f, 0.22f, 0.28f), new Color(0.26f, 0.68f, 0.74f), 2f, 14f, 14f);
                Medallion(c, 14f, 18f, 102f, Pic(PetIcon(r.signaturePokemon), "icon_zhujue"), new Color(0.02f, 0.13f, 0.18f), Cyan);
                Txt(c, 130f, 12f, cw - 146f, 40f, $"{r.trainerName}  <size=20><color=#9FE6EC>Lv.{r.level}</color></size>", 27, White);
                Txt(c, 130f, 52f, 220f, 32f, $"Power {r.combatPower:N0}", 21, Gold);
                Txt(c, 130f, 86f, 210f, 34f, r.guildName, 19, Soft, TextAnchor.MiddleLeft, false);
                Btn(c, cw - 270f, 72f, 124f, 52f, "Battle", Look.Cyan, () => StartDuel(FriendTeam(r), $"Friendly battle", null, 1), 21);
                Btn(c, cw - 138f, 72f, 124f, 52f, mate ? (sent ? "Sent" : "Send VIT") : "Add", mate && sent ? Look.Dark : Look.Yellow, () =>
                {
                    if (!mate) { P.claimedKeys.Add("Friend_" + r.trainerName); GameProgress.Count("friend"); Done($"{r.trainerName} is now your friend."); return; }
                    if (sent) { _hud.ShowToastMsg("Already sent today."); return; }
                    P.claimedKeys.Add("Day_vit_" + r.trainerName);
                    GameProgress.Count("vit");
                    P.stamina += 5;
                    Done($"Stamina sent to {r.trainerName}, and 5 came back.");
                }, 20);
            });
            Btn(w, ww / 2f - 160f, hh - 92f, 320f, 70f, "Open Chat", Look.Cyan, () => _hud.OpenFeatureWindow("Chat"), 27);
        }

        #endregion

        #region Trials

        /// <summary>Trials: blue strip on top, big icons threaded on a line at the left, wide illustrated cards in two columns.</summary>
        private void Trial()
        {
            var s = FullScreen(null, White);
            Plate(s, 0f, 0f, W, H, new Color(0.08f, 0.26f, 0.66f), new Color(0.32f, 0.12f, 0.58f));
            Cover(s, 0f, 90f, W, H - 90f, Art("3282204860"), new Color(1f, 1f, 1f, 0.45f));
            BlueHead(s, "TRIALS", "Luyện");
            Thread(s, 122f, 240f, Mathf.Min(250f, (H - 460f) / 3f), GetTabsForFeature("Trial"), new[] { "icon_jixianduizhan", "icon_yewaimaoxian", "icon_shijieboss", "icon_happybirthday" }, false);
            float gx = 262f, gw = W - gx - 26f;
            const float ch = 236f;
            if (_tab == 2)
            {
                var bosses = AuthenticGameDataManager.StoryQuests.legendBosses ?? new LegendBossDto[0];
                Grid(s, gx, 120f, gw, H - 142f, bosses.Length, 2, ch, 18f, (c, i, cw) =>
                {
                    var b = bosses[i];
                    HubCard(c, cw, ch, i + 7, BossName(b.name), b.rewardSummary, "Raid", () => RaidBoss(b));
                });
                return;
            }
            if (_tab == 3)
            {
                Grid(s, gx, 120f, gw, H - 142f, Fun.Length, 2, ch, 18f, (c, i, cw) => HubCard(c, cw, ch, i + 19, Fun[i].name, Fun[i].note, "Play", () => _hud.OpenFeatureWindow(Fun[i].id)));
                return;
            }
            var acts = new List<ActionCfgDto>();
            foreach (var a in AuthenticGameDataManager.Menu.actions ?? new ActionCfgDto[0])
                if (a != null && IsExplore(a.name) == (_tab == 1)) acts.Add(a);
            Grid(s, gx, 120f, gw, H - 142f, acts.Count, 2, ch, 18f, (c, i, cw) =>
            {
                var a = acts[i];
                HubCard(c, cw, ch, i + _tab * 13, a.name, GiftText(a.desc), "Join", () =>
                {
                    OpenMode(a);
                }, GameProgress.Total("mode:" + a.name));
            });
        }

        private void HubCard(RectTransform c, float w, float h, int art, string title, string desc, string btn, Action act, int done = -1)
        {
            Cutout(c, 0f, 0f, w, h, new Color(0.12f, 0.36f, 0.80f), new Color(0.12f, 0.12f, 0.46f), new Color(0.50f, 0.80f, 1f), 3f, 18f, 18f);
            float pw = w * 0.46f;
            Cover(c, 8f, 8f, pw, h - 16f, Crop(Cards[art % Cards.Length], 0f, 0f, 250f, 176f));
            Plate(c, pw - 60f, 8f, 80f, h - 16f, new Color(0.12f, 0.35f, 0.78f), new Color(0.12f, 0.13f, 0.48f), 80f, 0f, 0f, 20f);
            Plate(c, pw - 20f, 16f, w - pw + 14f, 54f, new Color(0.02f, 0.08f, 0.30f, 0.85f), new Color(0.02f, 0.08f, 0.30f, 0.85f), 34f, 0f, 0f, 0f);
            float tx = pw + 24f, tw = w - tx - 18f;
            Txt(c, tx, 16f, tw, 54f, title, 28, White);
            string[] icons = { "icon_zuanshi", "icon_jinbi", "icon_exp" };
            for (int i = 0; i < 3; i++) Slot(c, tx + i * 74f, 80f, 66f, icons[i], 5 - i);
            Txt(c, tx + 230f, 78f, tw - 230f, 72f, desc, 17, Soft, TextAnchor.MiddleLeft, false, 11);
            if (done >= 0)
            {
                Plate(c, 8f, h - 50f, 190f, 42f, new Color(0.02f, 0.06f, 0.24f, 0.85f), new Color(0.02f, 0.06f, 0.24f, 0.85f), 0f, 26f, 0f, 0f);
                Txt(c, 22f, h - 50f, 160f, 42f, $"Cleared: {done}", 22, White);
            }
            Btn(c, w - 226f, h - 82f, 204f, 66f, btn, Look.Yellow, act, 28);
        }

        #endregion
    }
}
