using System;
using System.Collections.Generic;
using PokeMaster.Battle;
using PokeMaster.Data;
using PokeMaster.Network;
using UnityEngine;
using UnityEngine.UI;

namespace PokeMaster.UI
{
    /// <summary>Ranking, shops, gifts, lucky draws, battle halls and social windows. Each has its own frame.</summary>
    public partial class AuthenticFeatureWindowBuilder
    {
        #region Ranking, recharge, cards, VIP

        /// <summary>Month and Prime cards: the original pinned-paper poster, one button on each paper.</summary>
        private void MonthCards()
        {
            const float k = 1.94f;
            var w = ArtWin("3438985981", 786f, 442f, k);
            CloseX(w, 786f * k - 70f, 8f, 62f, new Color(0.95f, 0.42f, 0.25f), White);
            Btn(w, 100f * k, 377f * k, 230f * k, 40f * k, P.monthlyCardActive ? "Claim Daily +120" : "Activate +300", Look.Purple, () =>
            {
                int g = P.monthlyCardActive ? 120 : 300;
                P.monthlyCardActive = true;
                P.diamonds += g;
                Done($"Monthly Card: +{g} Diamonds!");
            }, 29);
            Btn(w, 475f * k, 377f * k, 230f * k, 40f * k, "Claim +200 & 50,000 Gold", Look.Orange, () =>
            {
                P.supremeCardActive = true;
                P.diamonds += 200;
                P.gold += 50000;
                Done("Claimed Supreme Card daily reward!");
            }, 26);
        }

        private void Arrow(Transform p, float x, float y, float w, float h, bool right, Action act)
        {
            var rt = Box(p, x, y, w, h, "Arrow");
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = Piece("GameData/Team/team_jiantou_lefttouch", 0f);
            img.preserveAspect = true;
            img.color = act == null ? new Color(1f, 1f, 1f, 0.25f) : White;
            if (right)
            {
                rt.pivot = new Vector2(1f, 1f);
                rt.localScale = new Vector3(-1f, 1f, 1f);
                rt.anchoredPosition = new Vector2(x, -y);
            }
            if (act != null) Click(rt, act);
        }

        #endregion

        #region Check-in, auction, growth fund

        /// <summary>31-day check-in: calendar sheet beside the three starters.</summary>
        private void CheckInMonth()
        {
            const float k = 1.74f;
            var w = ArtWin("1798227982", 868f, 547f, k);
            CheckInTabs(w, 868f * k);
            var days = AuthenticGameDataManager.Menu.checkinMonth;
            int n = days?.Length ?? 0;
            const float gap = 9f;
            float x0 = 266f * k, y0 = 52f * k, cw = (584f * k - gap * 6f) / 7f, ch = (390f * k - gap * 4f) / 5f;
            int today = 0;
            while (today < n && P.claimedKeys.Contains($"Sign31_{today + 1}")) today++;
            for (int i = 0; i < n; i++)
            {
                var d = days[i];
                int day = i + 1;
                string key = $"Sign31_{day}";
                bool ok = P.claimedKeys.Contains(key), next = i == today;
                var c = Box(w, x0 + i % 7 * (cw + gap), y0 + i / 7 * (ch + gap), cw, ch, "Day");
                Panel(c, 0f, 0f, cw, ch, next ? new Color(1f, 0.82f, 0.30f) : ok ? new Color(0.36f, 0.24f, 0.48f, 0.9f) : new Color(0.97f, 0.92f, 1f, 0.95f), 1.3f);
                Color ink = ok ? new Color(0.75f, 0.68f, 0.85f) : new Color(0.32f, 0.10f, 0.40f);
                Txt(c, 9f, 3f, 60f, 32f, day.ToString(), 24, ink);
                Img(c, cw / 2f - 37f, 24f, 74f, 74f, Pic(d.iconKey, "icon_qiandao"), ok ? new Color(1f, 1f, 1f, 0.4f) : White, true);
                Txt(c, 4f, ch - 32f, cw - 8f, 28f, $"{d.name} x{d.num}", 15, ink, TextAnchor.MiddleCenter, true, 9);
                if (ok) Img(c, cw / 2f - 32f, 30f, 64f, 64f, Piece("Pokedex/UI/pdx_checkbox_tick", 0f), null, true);
                else Click(c, () =>
                {
                    if (!next) { _hud.ShowToastMsg($"Day {today + 1} comes first."); return; }
                    if (GameProgress.Today("signin") > 0) { _hud.ShowToastMsg("Signed in for today. See you tomorrow!"); return; }
                    GameProgress.Count("signin");
                    P.claimedKeys.Add(key);
                    AddToBag(d.itemId, d.num);
                    P.diamonds += 30;
                    Done($"Signed Day {day}: Received {d.name} x{d.num}!");
                });
            }
            Txt(w, 266f * k, 462f * k, 584f * k, 56f, $"Signed in {today} of {n} days.   One day a day.", 24, White, TextAnchor.MiddleCenter);
        }

        private void CheckInTabs(RectTransform w, float ww)
        {
            string[] tabs = GetTabsForFeature("CheckIn");
            for (int i = 0; i < 2; i++)
            {
                int t = i;
                bool on = i == _tab;
                var b = Plate(w, ww - 680f + i * 288f, 14f, 290f, 52f, on ? new Color(1f, 0.84f, 0.35f) : new Color(0.42f, 0.18f, 0.62f), on ? new Color(0.95f, 0.58f, 0.15f) : new Color(0.27f, 0.08f, 0.44f), 20f, 0f, 20f, 0f);
                Txt(b, 22f, 0f, 246f, 52f, tabs[i], 23, on ? Ink : White, TextAnchor.MiddleCenter);
                if (!on) Click(b, () => GoTab(t));
            }
            CloseX(w, ww - 82f, 10f, 60f, new Color(0.42f, 0.14f, 0.62f), White);
        }

        /// <summary>Newcomer week: Diancie's sign-in poster, four slanted ribbons per page.</summary>
        private void CheckInWeek()
        {
            const float k = 1.68f;
            var w = ArtWin("3063700109", 879f, 550f, k);
            CheckInTabs(w, 879f * k);
            var days = AuthenticGameDataManager.Menu.checkin7Day;
            int n = days?.Length ?? 0, page = Picked("week", 2);
            float[] px = { 440f, 413f, 388f, 362f }, cx = { 825f, 798f, 774f, 748f }, py = { 67f, 162f, 257f, 352f };
            for (int r = 0; r < 4 && page * 4 + r < n; r++)
            {
                var d = days[page * 4 + r];
                string key = $"Sign7_{d.day}";
                bool ok = P.claimedKeys.Contains(key);
                float y = py[r] * k, h = 87f * k;
                Txt(w, (px[r] + 14f) * k, y, 52f * k, h, $"<size=19>DAY</size>\n{d.day}", 42, new Color(0.35f, 0.16f, 0.58f), TextAnchor.MiddleCenter);
                int m = Mathf.Min(4, d.rewards?.Length ?? 0);
                for (int i = 0; i < m; i++)
                {
                    float sx = (px[r] + 72f) * k + i * 116f;
                    Slot(w, sx, y + 16f, 86f, d.rewards[i].iconKey, 6 - i, "icon_qitiansong");
                    Txt(w, sx - 12f, y + 103f, 110f, 34f, $"{d.rewards[i].name} x{d.rewards[i].num}", 15, new Color(0.30f, 0.16f, 0.48f), TextAnchor.MiddleCenter, true, 9);
                }
                var b = Box(w, cx[r] * k - 62f, y + h / 2f - 62f, 124f, 124f, "Claim");
                Img(b, 0f, 0f, 124f, 124f, Disc, ok ? new Color(0.62f, 0.58f, 0.70f) : new Color(1f, 0.62f, 0.16f));
                Img(b, 6f, 6f, 112f, 112f, Ring, new Color(1f, 1f, 1f, 0.7f));
                Txt(b, 8f, 0f, 108f, 124f, ok ? "Taken" : "Claim", 27, White, TextAnchor.MiddleCenter);
                if (!ok) Click(b, () =>
                {
                    int before = 0;
                    foreach (var o in days) if (P.claimedKeys.Contains($"Sign7_{o.day}")) before++;
                    if (d.day != before + 1) { _hud.ShowToastMsg($"Day {before + 1} comes first."); return; }
                    if (GameProgress.Today("week") > 0) { _hud.ShowToastMsg("Today's pack is taken. See you tomorrow!"); return; }
                    GameProgress.Count("week");
                    foreach (var g in d.rewards) Receive(g.name, g.num);
                    P.claimedKeys.Add(key);
                    P.diamonds += 150;
                    P.gold += 20000;
                    Done($"Claimed Day {d.day} Attendance Pack!");
                });
            }
            Btn(w, 1130f, 776f, 190f, 58f, page == 0 ? "Days 5–7" : "Days 1–4", Look.Purple, () => Pick("week", 1 - page), 22);
        }

        /// <summary>Auction house: bronze hall, lot list left, the lot on the block in the lit ring right.</summary>
        private void Auction()
        {
            const float k = 1.62f;
            var w = ArtWin("1998543479", 943f, 556f, k);
            float ww = 943f * k, hh = 556f * k;
            Txt(w, 34f, 16f, 640f, 66f, "AUCTION  <size=24><color=#FFD98A>Đấu Giá</color></size>", 42, White);
            Wallet(w, ww - 330f, 28f, new Color(0.20f, 0.08f, 0.02f, 0.85f), false);
            CloseX(w, ww - 88f, 18f, 62f, new Color(0.98f, 0.72f, 0.22f), new Color(0.35f, 0.14f, 0.02f));
            var lots = AuthenticGameDataManager.Menu.auctions;
            int start = _tab == 0 ? 0 : Mathf.Min(80, lots?.Length ?? 0);
            int n = Mathf.Min(80, (lots?.Length ?? 0) - start);
            string[] tabs = GetTabsForFeature("Auction");
            for (int i = 0; i < 2; i++)
            {
                int t = i;
                var b = Box(w, 34f + i * 300f, 92f, 290f, 56f, "Tab");
                Flat(b, 0f, 0f, 290f, 56f, i == _tab ? new Color(0.98f, 0.76f, 0.28f) : new Color(0.24f, 0.10f, 0.03f, 0.85f));
                Txt(b, 0f, 0f, 290f, 56f, tabs[i], 23, i == _tab ? Ink : White, TextAnchor.MiddleCenter);
                if (i != _tab) Click(b, () => GoTab(t));
            }
            if (n <= 0) return;
            int sel = Picked("lot" + _tab, n);
            Panel(w, 26f, 148f, 610f, hh - 174f, new Color(0.17f, 0.07f, 0.02f, 0.72f), 2f);
            Grid(w, 38f, 162f, 594f, hh - 202f, n, 1, 96f, 8f, (c, i, cw) =>
            {
                var l = lots[start + i];
                bool on = i == sel;
                Flat(c, 0f, 0f, cw, 96f, on ? new Color(0.95f, 0.70f, 0.24f) : new Color(0.45f, 0.22f, 0.07f, 0.85f));
                Slot(c, 8f, 8f, 80f, l.iconKey, 4);
                Txt(c, 100f, 8f, cw - 270f, 46f, $"{l.name} x{l.num}", 23, on ? Ink : White);
                Txt(c, 100f, 54f, cw - 270f, 32f, $"Lv.{l.lv}+", 18, on ? new Color(0.45f, 0.20f, 0f) : new Color(1f, 0.85f, 0.6f));
                Img(c, cw - 158f, 28f, 40f, 40f, _hud.GetSprite("icon_zuanshi"), null, true);
                Txt(c, cw - 114f, 0f, 100f, 96f, l.price.ToString("N0"), 25, on ? Ink : Gold, TextAnchor.MiddleRight);
                Click(c, () => Pick("lot" + _tab, i));
            });
            var s = lots[start + sel];
            Img(w, 506f * k - 62f, 151f * k - 62f, 124f, 124f, Pic(s.iconKey, "icon_bag"), null, true);
            Txt(w, 585f * k, 112f * k, 330f * k, 36f * k, $"Lot {s.id}", 27, new Color(1f, 0.82f, 0.5f));
            Txt(w, 585f * k, 150f * k, 340f * k, 46f * k, $"{s.name} x{s.num}", 34, White);
            float dx = 690f, dw = ww - dx - 40f;
            Txt(w, dx, 392f, dw, 130f, s.desc.Replace("悠闲", "Relaxed"), 25, White, TextAnchor.UpperLeft);
            (string c, string v)[] f = { ("Starting bid", $"{s.price:N0}"), ("Bid step", $"+{s.step}"), ("Level needed", $"Lv.{s.lv}") };
            for (int i = 0; i < 3; i++)
            {
                float fx = dx + i * (dw / 3f);
                Panel(w, fx, 540f, dw / 3f - 14f, 130f, new Color(0.22f, 0.09f, 0.02f, 0.85f));
                Txt(w, fx, 552f, dw / 3f - 14f, 36f, f[i].c, 20, new Color(1f, 0.85f, 0.6f), TextAnchor.MiddleCenter);
                Txt(w, fx, 590f, dw / 3f - 14f, 66f, f[i].v, 38, Gold, TextAnchor.MiddleCenter);
            }
            Btn(w, dx + dw / 2f - 220f, 720f, 440f, 96f, $"Bid {s.price:N0}", Look.Yellow, () =>
            {
                if (!PayDiamonds(s.price)) return;
                AddToBag(s.itemId, s.num);
                Done($"Won Auction: {s.name} x{s.num} added to Backpack!");
            }, 34);
        }

        /// <summary>Growth fund: the original rising chart; every tier is a point on the curve.</summary>
        private void GrowthFund()
        {
            const float k = 1.8f;
            var w = ArtWin("464399363", 853f, 475f, k);
            // Own status replaces the printed sales text, which quoted a price this build does not charge
            Plate(w, 606f * k, 48f * k, 236f * k, 330f * k, new Color(0.17f, 0.08f, 0.12f), new Color(0.13f, 0.07f, 0.11f), 24f * k, 0f, 0f, 24f * k);
            var tiers = AuthenticGameDataManager.Menu.growthFund ?? new GrowthFundTierDto[0];
            int total = 0, got = 0;
            foreach (var t in tiers)
            {
                total += t.diamond;
                if (P.claimedKeys.Contains($"GF_{t.id}")) got += t.diamond;
            }
            float rx = 640f * k, rw = 190f * k;
            Txt(w, rx, 66f * k, rw, 50f, "GROWTH FUND", 32, White, TextAnchor.MiddleCenter);
            Txt(w, rx, 66f * k + 48f, rw, 34f, "Quỹ Trưởng Thành", 22, Gold, TextAnchor.MiddleCenter);
            Txt(w, rx, 122f * k, rw, 34f, "Your level", 21, Soft, TextAnchor.MiddleCenter);
            Txt(w, rx, 142f * k, rw, 78f, $"Lv.{P.level}", 58, Gold, TextAnchor.MiddleCenter);
            Txt(w, rx, 200f * k, rw, 34f, "Collected", 21, Soft, TextAnchor.MiddleCenter);
            Txt(w, rx, 218f * k, rw, 60f, $"{got:N0} / {total:N0}", 36, White, TextAnchor.MiddleCenter);
            Img(w, rx + rw / 2f - 46f, 258f * k, 92f, 92f, _hud.GetSprite("icon_zuanshi"), null, true);
            CloseX(w, 853f * k - 78f, 16f, 58f, new Color(1f, 0.62f, 0.32f), new Color(0.40f, 0.05f, 0.12f));

            Vector2[] path = { new Vector2(40f, 355f), new Vector2(107f, 303f), new Vector2(130f, 332f), new Vector2(243f, 245f), new Vector2(268f, 273f), new Vector2(383f, 183f), new Vector2(407f, 212f), new Vector2(590f, 70f) };
            float Height(float x)
            {
                for (int i = 1; i < path.Length; i++)
                    if (x <= path[i].x) return Mathf.Lerp(path[i - 1].y, path[i].y, (x - path[i - 1].x) / (path[i].x - path[i - 1].x));
                return path[path.Length - 1].y;
            }
            for (int i = 0; i < tiers.Length; i++)
            {
                var t = tiers[i];
                string key = $"GF_{t.id}";
                bool ok = P.claimedKeys.Contains(key), can = P.level >= t.lv && !ok;
                float ax = Mathf.Lerp(62f, 566f, i / (float)Mathf.Max(1, tiers.Length - 1));
                var b = Box(w, ax * k - 44f, Height(ax) * k - 44f, 88f, 126f, "Tier");
                Medallion(b, 0f, 0f, 88f, _hud.GetSprite("icon_zuanshi"), ok ? new Color(0.22f, 0.32f, 0.24f) : new Color(0.42f, 0.06f, 0.16f), can ? Gold : ok ? new Color(0.5f, 0.85f, 0.55f) : new Color(0.85f, 0.65f, 0.60f));
                if (ok) Img(b, 40f, 38f, 52f, 52f, Piece("Pokedex/UI/pdx_checkbox_tick", 0f), null, true);
                Panel(b, -6f, 78f, 100f, 48f, can ? new Color(1f, 0.80f, 0.25f) : new Color(0.25f, 0.03f, 0.09f, 0.92f), 1.4f);
                Txt(b, -2f, 79f, 92f, 24f, $"Lv.{t.lv}", 18, can ? Ink : White, TextAnchor.MiddleCenter);
                Txt(b, -2f, 101f, 92f, 22f, $"+{t.diamond:N0}", 16, can ? Ink : Gold, TextAnchor.MiddleCenter);
                Click(b, () =>
                {
                    if (!can) { _hud.ShowToastMsg(ok ? "Already claimed." : $"Requires Trainer Lv.{t.lv}."); return; }
                    P.claimedKeys.Add(key);
                    P.diamonds += t.diamond;
                    Done($"Claimed Growth Fund Lv.{t.lv}: +{t.diamond} Diamonds!");
                });
            }
            Txt(w, 60f, 396f * k, 540f * k, 60f, "Reach a level, then tap its point on the curve to collect the diamonds.", 23, White, TextAnchor.MiddleCenter);
        }

        #endregion

        #region Lucky draws

        private int _won = -1;
        private string _wonIn = "";
        private int WonHere => _wonIn == _feature ? _won : -1;

        private void DrawPrize(int poolSize, int gold, Func<int, string> message, bool sync)
        {
            if (poolSize == 0 || !PayDiamonds(50)) return;
            _won = UnityEngine.Random.Range(0, poolSize);
            _wonIn = _feature;
            P.gold += gold;
            Done(message(_won), sync);
        }

        private void DrawLaba(string place)
        {
            var pool = AuthenticGameDataManager.Menu.labaPool ?? new LabaSlotDto[0];
            DrawPrize(pool.Length, 12000, i =>
            {
                Receive(pool[i].name, pool[i].num);
                return $"{place}: [{pool[i].name} x{pool[i].num}]!";
            }, false);
        }

        /// <summary>Fox Land: golden casino table, sixteen prizes running round the edge of the board, 777 in the middle.</summary>
        private void FoxLand()
        {
            const float k = 1.9f;
            var w = ArtWin("4041270303", 753f, 486f, k);
            float ww = 753f * k;
            CloseX(w, ww - 84f, 20f, 62f, new Color(0.85f, 0.18f, 0.20f), White);
            var pool = AuthenticGameDataManager.Menu.labaPool ?? new LabaSlotDto[0];
            const float s = 154f, g = 10f, bx = 44f, by = 46f;
            Panel(w, bx - 16f, by - 16f, 5f * s + 4f * g + 32f, 5f * s + 4f * g + 32f, new Color(0.62f, 0.14f, 0.10f));
            for (int i = 0; i < Mathf.Min(16, pool.Length); i++)
            {
                int c = i <= 4 ? i : i <= 8 ? 4 : i <= 12 ? 12 - i : 0;
                int r = i <= 4 ? 0 : i <= 8 ? i - 4 : i <= 12 ? 4 : 16 - i;
                var b = Box(w, bx + c * (s + g), by + r * (s + g), s, s, "Slot");
                Panel(b, 0f, 0f, s, s, i == WonHere ? new Color(1f, 0.45f, 0.15f) : (i % 2 == 0 ? new Color(1f, 0.96f, 0.84f) : new Color(1f, 0.86f, 0.55f)));
                Img(b, s / 2f - 46f, 12f, 92f, 92f, Pic(pool[i].iconKey, "icon_bag"), null, true);
                Txt(b, 6f, 106f, s - 12f, 42f, $"{pool[i].name} x{pool[i].num}", 17, i == WonHere ? White : Ink, TextAnchor.MiddleCenter, true, 11);
            }
            float mx = bx + s + g, my = by + s + g, m = 3f * s + 2f * g;
            Panel(w, mx, my, m, m, new Color(0.28f, 0.03f, 0.06f));
            Txt(w, mx, my + 18f, m, 60f, "FOX LAND", 44, Gold, TextAnchor.MiddleCenter);
            for (int i = 0; i < 3; i++)
            {
                Edged(w, mx + 34f + i * 142f, my + 96f, 126f, 170f, White, Gold, 6f);
                Txt(w, mx + 34f + i * 142f, my + 96f, 126f, 170f, "7", 120, new Color(0.86f, 0.10f, 0.14f), TextAnchor.MiddleCenter);
            }
            Btn(w, mx + 60f, my + 304f, m - 120f, 112f, "Spin 777", Look.Orange, () => DrawLaba("Fox Land Jackpot"), 44);
            Txt(w, mx, my + 420f, m, 40f, "50 Diamonds per spin", 22, Gold, TextAnchor.MiddleCenter);

            float x = 900f, pw = ww - x - 50f;
            Panel(w, x, 110f, pw, 760f, new Color(0.55f, 0.10f, 0.10f, 0.92f));
            Txt(w, x, 124f, pw, 60f, "Săn Bài 777", 36, Gold, TextAnchor.MiddleCenter);
            Wallet(w, x + pw / 2f - 98f, 196f, new Color(0.25f, 0.02f, 0.04f), false);
            Txt(w, x, 274f, pw, 40f, "Last prize", 23, White, TextAnchor.MiddleCenter);
            if (WonHere >= 0)
            {
                Slot(w, x + pw / 2f - 105f, 330f, 210f, pool[WonHere].iconKey, 5);
                Txt(w, x + 20f, 556f, pw - 40f, 80f, $"{pool[WonHere].name} x{pool[WonHere].num}", 30, Gold, TextAnchor.MiddleCenter);
            }
            else
            {
                Img(w, x + pw / 2f - 105f, 330f, 210f, 210f, AuthenticGameDataManager.GetQualityFrameSprite(5));
                Txt(w, x + pw / 2f - 105f, 330f, 210f, 210f, "?", 110, Gold, TextAnchor.MiddleCenter);
                Txt(w, x + 20f, 556f, pw - 40f, 80f, "Spin to find out", 26, White, TextAnchor.MiddleCenter);
            }
            Txt(w, x + 24f, 680f, pw - 48f, 150f, "Every spin also pays\n+12,000 Gold", 26, White, TextAnchor.MiddleCenter);
        }

        /// <summary>Lucky Cup: neon table with three covered balls; pick one.</summary>
        private void LuckyCup()
        {
            const float k = 1.44f, x0 = 150f;
            var w = Win(930f * k, 640f * k);
            Img(w, 0f, 0f, 930f * k, 640f * k, Crop("448590807", x0, 0f, 930f, 640f));
            var pool = AuthenticGameDataManager.Menu.labaPool ?? new LabaSlotDto[0];
            float l = (325f - x0) * k, r = (905f - x0) * k, mid = (l + r) / 2f;
            CloseX(w, r + 70f, 180f, 68f, new Color(0.10f, 0.50f, 0.85f), White);
            Txt(w, mid - 300f, 156f, 600f, 44f, "Pick a cup · 50 Diamonds   <color=#FFD94D>Chén Thánh May Mắn</color>", 25, White, TextAnchor.MiddleCenter);
            int cup = Picked("cup", 3);
            for (int i = 0; i < 3; i++)
            {
                int c = i;
                float cx = Mathf.Lerp(l + 160f, r - 160f, i / 2f);
                var b = Box(w, cx - 110f, 216f, 220f, 270f, "Cup");
                Img(b, 10f, 214f, 200f, 44f, Disc, new Color(0f, 0f, 0f, 0.35f));
                bool open = WonHere >= 0 && i == cup;
                if (open)
                {
                    Img(b, 0f, 20f, 220f, 220f, Ring, Gold);
                    Slot(b, 40f, 60f, 140f, pool[WonHere].iconKey, 5);
                }
                else Img(b, 10f, 30f, 200f, 200f, Piece("Pokedex/UI/pdx_btn_pokeball_gold", 0f), null, true);
                Click(b, () => { _picked["cup"] = c; DrawLaba("Lucky Cup"); });
            }
            Txt(w, mid - 380f, 490f, 760f, 46f, WonHere >= 0 ? $"You found {pool[WonHere].name} x{pool[WonHere].num}! Pick again?" : "One of these prizes hides under each cup", 25, WonHere >= 0 ? Gold : White, TextAnchor.MiddleCenter);
            Strip(w, l + 50f, 548f, r - l - 100f, 152f, pool.Length, 118f, 12f, (c, i, h) =>
            {
                Panel(c, 0f, 0f, 118f, h, new Color(0.02f, 0.18f, 0.24f, 0.85f));
                Img(c, 24f, 8f, 70f, 70f, Pic(pool[i].iconKey, "icon_bag"), null, true);
                Txt(c, 4f, 80f, 110f, h - 84f, $"{pool[i].name} x{pool[i].num}", 16, White, TextAnchor.MiddleCenter, true, 10);
            });
            Wallet(w, mid - 98f, 722f, new Color(0f, 0.12f, 0.18f, 0.9f), false);
        }

        /// <summary>Capsule lab: two light beams (normal green, advanced blue) with ×1 / ×10, hot items on the right.</summary>
        private void Capsule()
        {
            var s = FullScreen(Art("652187177"), new Color(0.75f, 0.85f, 1f));
            var types = AuthenticGameDataManager.Menu.lotteryTypes ?? new LotteryTypeDto[0];
            Txt(s, 44f, 20f, 700f, 70f, "CAPSULE LAB  <size=26><color=#7FE9FF>Máy Ấp Trứng</color></size>", 44, White);
            Wallet(s, W - 560f, 36f, new Color(0f, 0.06f, 0.14f, 0.9f));
            CloseMetal(s, W - 106f, 16f);
            const float side = 470f;
            float area = W - side - 60f;
            string[] names = { "Normal", "Advanced" };
            string[] vi = { "Ấp Thường", "Ấp Cao Cấp" };
            for (int b = 0; b < 2; b++)
            {
                float cx = area * (b == 0 ? 0.27f : 0.75f) + 20f;
                Color c = b == 0 ? new Color(0.30f, 1f, 0.55f) : new Color(0.35f, 0.70f, 1f);
                Plate(s, cx - 250f, 110f, 500f, H - 400f, new Color(c.r, c.g, c.b, 0.55f), new Color(c.r, c.g, c.b, 0.04f), 175f, 175f, 0f, 0f);
                Plate(s, cx - 160f, 110f, 320f, H - 400f, new Color(1f, 1f, 1f, 0.35f), new Color(c.r, c.g, c.b, 0.02f), 120f, 120f, 0f, 0f);
                Plate(s, cx - 110f, 96f, 220f, 26f, new Color(0.75f, 0.80f, 0.86f), new Color(0.32f, 0.36f, 0.42f), 0f, 0f, 24f, 24f);
                float fy = H - 340f;
                Img(s, cx - 230f, fy - 44f, 460f, 110f, Disc, new Color(c.r * 0.35f, c.g * 0.35f, c.b * 0.35f, 0.95f));
                Img(s, cx - 205f, fy - 40f, 410f, 90f, Disc, new Color(c.r, c.g, c.b, 0.35f));
                float sz = Mathf.Min(290f, H - 640f);
                Img(s, cx - sz / 2f, fy - 40f - sz, sz, sz, Piece("Pokedex/UI/pdx_btn_pokeball_gold", 0f), b == 0 ? new Color(0.62f, 1f, 0.72f) : new Color(0.65f, 0.85f, 1f), true);
                Txt(s, cx - 240f, 136f, 480f, 50f, names[b], 38, White, TextAnchor.MiddleCenter);
                Txt(s, cx - 240f, 184f, 480f, 34f, vi[b], 24, White, TextAnchor.MiddleCenter);
                for (int j = 0; j < 2 && b * 2 + j < types.Length; j++)
                {
                    var t = types[b * 2 + j];
                    int times = j == 0 ? 1 : 10;
                    float bx = cx - 236f + j * 242f;
                    Img(s, bx + 30f, H - 238f, 38f, 38f, _hud.GetSprite(t.diamond > 0 ? "icon_zuanshi" : "icon_jinbi"), null, true);
                    Txt(s, bx + 74f, H - 240f, 150f, 42f, (t.diamond > 0 ? t.diamond : t.coin).ToString("N0"), 26, White);
                    Btn(s, bx, H - 190f, 230f, 84f, $"Draw x{times}", j == 0 ? Look.Cyan : Look.Yellow, () => DrawCapsule(t, times), 28);
                }
            }

            float x = W - side - 34f, h = H - 150f;
            Edged(s, x, 116f, side, h, new Color(0.02f, 0.08f, 0.17f, 0.94f), new Color(0.95f, 0.55f, 0.20f));
            Plate(s, x, 116f, side, 58f, new Color(1f, 0.62f, 0.22f), new Color(0.86f, 0.30f, 0.10f), 0f, 0f, 44f, 0f);
            Txt(s, x + 20f, 116f, side - 80f, 58f, "HOT PRIZES", 29, White);
            int adv = Picked("pool", 2);
            for (int i = 0; i < 2; i++)
            {
                int q = i;
                var b = Box(s, x + 16f + i * 220f, 186f, 212f, 46f, "Pool");
                Panel(b, 0f, 0f, 212f, 46f, i == adv ? new Color(1f, 0.80f, 0.30f) : new Color(0.10f, 0.22f, 0.36f), 1.5f);
                Txt(b, 0f, 0f, 212f, 46f, i == 0 ? "Advanced" : "Normal", 21, i == adv ? Ink : White, TextAnchor.MiddleCenter);
                Click(b, () => Pick("pool", q));
            }
            var pool = (adv == 0 ? AuthenticGameDataManager.Menu.lotteryAdv : AuthenticGameDataManager.Menu.lotteryNormal) ?? new LotteryDropDto[0];
            float gh = h - 340f;
            Grid(s, x + 14f, 246f, side - 20f, gh, pool.Length, 4, 126f, 8f, (c, i, cw) =>
            {
                Panel(c, 0f, 0f, cw, 126f, new Color(0.07f, 0.17f, 0.30f));
                Img(c, cw / 2f - 36f, 6f, 72f, 72f, Pic(pool[i].iconKey, "icon_bag"), null, true);
                Txt(c, 4f, 80f, cw - 8f, 42f, PoolName(pool[i]), 15, White, TextAnchor.MiddleCenter, false, 10);
            });
            float ly = 246f + gh + 12f;
            Txt(s, x + 20f, ly, side - 40f, 36f, "Limited-time draws", 22, Gold);
            int[] lots = { 1, 30, 100 };
            for (int j = 0; j < 3 && 4 + j < types.Length; j++)
            {
                var t = types[4 + j];
                int times = lots[j];
                float bw = (side - 44f) / 3f, bx = x + 14f + j * (bw + 8f);
                Btn(s, bx, ly + 42f, bw, 66f, $"x{times}", Look.Orange, () => DrawCapsule(t, times), 28);
                Txt(s, bx, ly + 112f, bw, 34f, $"{t.diamond:N0} Dia", 20, White, TextAnchor.MiddleCenter);
            }
        }

        private void DrawCapsule(LotteryTypeDto t, int times)
        {
            if (t.diamond > 0 ? !PayDiamonds(t.diamond) : !PayGold(t.coin)) return;
            var pool = t.diamond > 0 ? AuthenticGameDataManager.Menu.lotteryAdv : AuthenticGameDataManager.Menu.lotteryNormal;
            if (pool == null || pool.Length == 0) return;
            int sum = 0;
            foreach (var d in pool) sum += Mathf.Max(1, d.w);
            var got = new Dictionary<string, (string icon, int n)>();
            for (int i = 0; i < times; i++)
            {
                int r = UnityEngine.Random.Range(0, sum), at = 0;
                while (at < pool.Length - 1 && (r -= Mathf.Max(1, pool[at].w)) >= 0) at++;
                var d = pool[at];
                string nm = PoolName(d);
                got[nm] = (d.iconKey, (got.TryGetValue(nm, out var g) ? g.n : 0) + Mathf.Max(1, d.num));
            }
            _gifts.Clear();
            foreach (var g in got) { Receive(g.Key, g.Value.n); if (_gifts.Count < Mathf.FloorToInt(W / 172f)) _gifts.Add((g.Value.icon, g.Key, g.Value.n)); }
            _wonIn = _feature;
            GameProgress.Count("capsule", times);
            Done($"Capsule Summon x{times}: {got.Count} kinds of prizes are in your bag.");
        }

        #endregion

        #region Gifts and exchanges

        /// <summary>Lillie's gift: the original illustrated card; her gifts scroll in the lilac tray.</summary>
        private void LillieGift()
        {
            const float k = 1.7f;
            var w = ArtWin("3986218024", 891f, 532f, k);
            var list = AuthenticGameDataManager.Menu.lilyai ?? new LilyAiTierDto[0];
            Color plum = new Color(0.45f, 0.16f, 0.45f);
            Txt(w, 400f * k, 58f * k, 420f * k, 56f * k, "Lillie's Gift", 62, plum, TextAnchor.MiddleCenter);
            Txt(w, 400f * k, 112f * k, 420f * k, 44f, "Quà Của Lillie — a little present for every step.", 25, new Color(0.55f, 0.32f, 0.55f), TextAnchor.MiddleCenter, false);
            CloseX(w, 800f * k, 44f * k, 62f, new Color(0.92f, 0.45f, 0.70f), White);
            Grid(w, 400f * k, 178f * k, 434f * k, 244f * k, list.Length, 4, 200f, 10f, (c, i, cw) =>
            {
                var g = list[i];
                string key = $"Lily_{g.id}";
                Panel(c, 0f, 0f, cw, 200f, new Color(1f, 0.97f, 1f, 0.95f));
                Slot(c, cw / 2f - 44f, 8f, 88f, g.iconKey, 5);
                Txt(c, 6f, 98f, cw - 12f, 42f, $"{g.name} x{g.num}", 18, plum, TextAnchor.MiddleCenter, true, 11);
                Btn(c, 14f, 146f, cw - 28f, 46f, P.claimedKeys.Contains(key) ? "Claimed" : "Claim", Look.Orange, () =>
                {
                    if (P.claimedKeys.Contains(key)) { _hud.ShowToastMsg("Already opened."); return; }
                    if (GameProgress.Today("lily") > 0) { _hud.ShowToastMsg("One gift a day. Come back tomorrow!"); return; }
                    GameProgress.Count("lily");
                    P.claimedKeys.Add(key);
                    Receive(g.name, g.num);
                    P.gold += 15000;
                    Done($"Claimed Lillie's Gift: {g.name} x{g.num}!", false);
                }, 21);
            });
            int got = 0;
            foreach (var g in list) if (P.claimedKeys.Contains($"Lily_{g.id}")) got++;
            Txt(w, 400f * k, 436f * k, 420f * k, 44f, $"{got} of {list.Length} gifts opened", 25, plum, TextAnchor.MiddleCenter);
        }

        private void Recipe(ExchangeFormulaDto ex)
        {
            int q = 1 + Mathf.Max(0, Array.IndexOf(Recipes, ex)) % 5, need = 5;
            if (CountQuality(q) < need) { _hud.ShowToastMsg($"Needs {need} items of quality {q}. You have {CountQuality(q)}."); return; }
            foreach (var it in AuthenticGameDataManager.Bag.items)
            {
                if (it == null || it.quality != q || !P.bagCounts.TryGetValue(it.uid, out int n) || n <= 0) continue;
                int take = Mathf.Min(need, n);
                P.bagCounts[it.uid] = n - take;
                need -= take;
                if (need == 0) break;
            }
            P.universalShards += 2 * q;
            Done($"Recycled 5 items: +{2 * q} Universal Shards.");
        }

        private static int CountQuality(int q)
        {
            int sum = 0;
            foreach (var it in AuthenticGameDataManager.Bag.items) if (it != null && it.quality == q && P.bagCounts.TryGetValue(it.uid, out int n)) sum += n;
            return sum;
        }

        private static ExchangeFormulaDto[] Recipes => AuthenticGameDataManager.Menu.exchanges ?? new ExchangeFormulaDto[0];

        /// <summary>Recycle: pixel furnace. Recipes queue on the dark strip, output drops into the reward tray.</summary>
        private void ItemRecycle()
        {
            const float k = 1.7f;
            var w = ArtWin("4237733666", 855f, 547f, k);
            Panel(w, 455f * k, 68f * k, 260f * k, 52f * k, new Color(0.38f, 0.32f, 0.70f), 1.4f);
            Txt(w, 430f * k, 68f * k, 300f * k, 52f * k, "ITEM RECYCLE  <size=22>Tái Chế</size>", 38, White, TextAnchor.MiddleCenter);
            CloseX(w, 790f * k, 12f, 62f, new Color(0.62f, 0.30f, 0.85f), White);
            var ex = Recipes;
            if (ex.Length == 0) return;
            int sel = Picked("rec", ex.Length);
            Txt(w, 88f * k, 84f * k, 306f * k, 44f * k, "Choose a recipe", 26, White, TextAnchor.MiddleCenter);
            Grid(w, 26f * k, 138f * k, 380f * k, 386f * k, ex.Length, 1, 80f, 8f, (c, i, cw) =>
            {
                Flat(c, 0f, 0f, cw, 80f, i == sel ? new Color(0.98f, 0.62f, 0.22f) : new Color(0.44f, 0.36f, 0.74f, 0.85f));
                Img(c, 12f, 10f, 60f, 60f, Pic("icon_suipian"), null, true);
                Txt(c, 90f, 0f, cw - 110f, 80f, ex[i].name, 25, i == sel ? Ink : White);
                Click(c, () => Pick("rec", i));
            });
            Img(w, 745f * k, 72f * k, 64f * k, 64f * k, Pic("icon_suipian"), null, true);
            Txt(w, 740f * k, 118f * k, 72f * k, 26f, P.universalShards.ToString(), 20, White, TextAnchor.MiddleRight);
            float x = 422f * k, rw = 418f * k;
            Txt(w, x, 166f * k, rw, 50f, ex[sel].name, 34, White, TextAnchor.MiddleCenter);
            int ql = 1 + sel % 5;
            Slot(w, x + rw / 2f - 270f, 216f * k, 180f, "icon_duiduile", ql);
            Txt(w, x + rw / 2f - 290f, 326f * k, 220f, 70f, $"Any 5 items of quality {ql}\nYou have {CountQuality(ql)}", 20, CountQuality(ql) >= 5 ? Lime : White, TextAnchor.MiddleCenter);
            for (int i = 0; i < 3; i++)
                Img(w, x + rw / 2f - 72f + i * 46f, 216f * k + 54f, 46f, 72f, Piece("GameData/Team/team_jiantou_01", 0f), new Color(1f, 1f, 1f, 0.5f + 0.25f * i), true);
            Slot(w, x + rw / 2f + 90f, 216f * k, 180f, "icon_suipian", 5);
            Txt(w, x + rw / 2f + 70f, 326f * k, 220f, 70f, $"Universal Shard x{2 * ql}", 23, Gold, TextAnchor.MiddleCenter);
            Btn(w, x + rw / 2f - 190f, 430f * k, 380f, 96f, "Recycle", Look.Orange, () => Recipe(ex[sel]), 36);
        }

        /// <summary>Nature reset: the leader's sheet on top, all natures as chips with their stat changes underneath.</summary>
        private void NatureReset()
        {
            const float k = 1.62f;
            var w = ArtWin("1019099744", 834f, 570f, k);
            float ww = 834f * k;
            Txt(w, 34f, 14f, 760f, 66f, "NATURE RESET  <size=24><color=#FFD98A>Đổi Tính Cách</color></size>", 40, White);
            CloseX(w, ww - 84f, 18f, 60f, new Color(0.16f, 0.62f, 0.44f), White);
            var mon = SelectedMon;
            var nats = AuthenticGameDataManager.SkillsPro.natures;
            if (mon == null || nats == null || nats.Length == 0) return;
            HeadStrip(w, 40f, 92f, 86f, Gold, new Color(0.25f, 0.55f, 0.55f));
            Medallion(w, 40f, 192f, 176f, Pic(mon.iconKey, "icon_chongwu"), new Color(0.05f, 0.18f, 0.24f), Gold);
            var now = AuthenticGameDataManager.GetNature(mon.natureId);
            Txt(w, 236f, 206f, 400f, 50f, mon.name, 36, White);
            Txt(w, 236f, 260f, 400f, 40f, "Current nature", 21, Soft);
            Txt(w, 236f, 298f, 400f, 54f, now?.name ?? "Hardy", 40, Gold);
            int cur = Mathf.Max(0, Array.FindIndex(nats, n => n.id == mon.natureId));
            int sel = _picked.ContainsKey("nat") ? Picked("nat", nats.Length) : cur;
            var s = nats[sel];
            (string n, float a, float b)[] st = { ("ATK", now?.atk ?? 1f, s.atk), ("DEF", now?.def ?? 1f, s.def), ("SP.ATK", now?.spatk ?? 1f, s.spatk), ("SP.DEF", now?.spdef ?? 1f, s.spdef), ("SPEED", now?.spd ?? 1f, s.spd) };
            for (int i = 0; i < 5; i++)
            {
                float y = 100f + i * 44f;
                Txt(w, 690f, y, 110f, 40f, st[i].n, 20, Soft);
                Bar(w, 804f, y + 12f, 300f, 16f, (st[i].b - 0.6f) / 0.8f, st[i].b > 1.001f ? new Color(0.35f, 0.92f, 0.50f) : st[i].b < 0.999f ? new Color(0.95f, 0.38f, 0.34f) : new Color(0.55f, 0.72f, 0.82f), new Color(0.03f, 0.13f, 0.18f));
                Txt(w, 1120f, y, 190f, 40f, $"{Tone(st[i].a)} → {Tone(st[i].b)}", 21, White);
            }
            Btn(w, 860f, 324f, 330f, 58f, sel == cur ? "In use" : $"Apply {s.name}", sel == cur ? Look.Done : Look.Yellow, () =>
            {
                mon.natureId = s.id;
                Done($"Applied [{s.name}] Nature to {mon.name}!", false);
            }, 24);
            Grid(w, 34f, 250f * k, ww - 60f, 298f * k, nats.Length, 6, 104f, 10f, (c, i, cw) =>
            {
                var n = nats[i];
                bool on = i == sel;
                Edged(c, 0f, 0f, cw, 104f, on ? new Color(0.80f, 0.55f, 0.16f) : new Color(0.08f, 0.27f, 0.30f), i == cur ? Lime : on ? Gold : new Color(0.16f, 0.45f, 0.45f), 3f);
                Txt(c, 8f, 6f, cw - 16f, 44f, n.name, 23, White, TextAnchor.MiddleCenter);
                Txt(c, 8f, 50f, cw - 16f, 44f, NatureNote(n), 17, White, TextAnchor.MiddleCenter, false, 11);
                Click(c, () => Pick("nat", i));
            });
        }

        private static string Tone(float v) => v > 1.001f ? $"<color=#58FF88>x{v:F1}</color>" : v < 0.999f ? $"<color=#FF8A80>x{v:F1}</color>" : $"x{v:F1}";

        private static string NatureNote(NatureDto n)
        {
            var parts = new List<string>();
            foreach (var (name, v) in new[] { ("ATK", n.atk), ("DEF", n.def), ("SPA", n.spatk), ("SPD", n.spdef), ("SPE", n.spd) })
                if (v > 1.001f) parts.Add($"<color=#58FF88>{name}▲</color>");
                else if (v < 0.999f) parts.Add($"<color=#FF9C92>{name}▼</color>");
            return parts.Count == 0 ? "Balanced" : string.Join(" ", parts);
        }

        #endregion

        #region Shops, guild, mail, chat, friends

        private static string ShopName(string type)
        {
            switch (type)
            {
                case "ShopType_Normal": return "General Store";
                case "ShopType_Mounts": return "Mount Shop";
                case "ShopType_VIP": return "VIP Store";
                case "ShopType_JJC": return "Arena Store";
                case "ShopType_GongHui": return "Guild Store";
                case "ShopType_WorldBoss": return "World Boss Store";
                case "ShopType_LeagueMatch": return "League Store";
                case "ShopType_Extreme": return "EX Store";
                case "ShopType_LeagueConvention": return "Conference Store";
                case "ShopType_Ruins": return "Ancient Relic Store";
                case "ShopType_FriendCard": return "Friendship Card Shop";
                case "ShopType_Camp": return "Team Store";
                case "ShopType_PetMarket": return "Pokémon Market";
                case "ShopType_FeedingHouse": return "Feeding House";
                case "ShopType_CampBuild": return "Team Building Store";
                default: return type;
            }
        }

        private static List<ShopGoodDto> GoodsFor(int shop)
        {
            var goods = new List<ShopGoodDto>();
            if (shop == 0) goods.AddRange(P.liveServerShopGoods);
            foreach (var g in AuthenticGameDataManager.Menu.shopGoods ?? new ShopGoodDto[0])
                if (g != null && (shop == 0 ? g.coin > 0 || g.rmb > 0 : shop == 1 ? g.pvp > 0 : g.guild > 0)) goods.Add(g);
            return goods;
        }

        private string _draft = "";

        /// <summary>Chat: drawer docked to the left edge with speech bubbles; the city stays visible beside it.</summary>
        private void Chat()
        {
            const float ww = 860f;
            var w = Box(_root, 0f, 0f, ww, H, "Drawer");
            Block(w);
            Plate(w, 0f, 0f, ww, H, new Color(0.05f, 0.12f, 0.22f, 0.95f), new Color(0.03f, 0.07f, 0.14f, 0.95f));
            Flat(w, ww - 4f, 0f, 4f, H, new Color(0.30f, 0.80f, 1f));
            string[] tabs = GetTabsForFeature("Chat");
            string[] icons = { "icon_shanguang_chat", "icon_shetuan", "icon_xinxi" };
            Flat(w, 0f, 0f, 132f, H, new Color(0f, 0f, 0f, 0.35f));
            for (int i = 0; i < 3; i++)
            {
                int t = i;
                var b = Box(w, 0f, 30f + i * 150f, 132f, 140f, "Channel");
                Flat(b, 0f, 0f, 132f, 140f, i == _tab ? new Color(0.12f, 0.45f, 0.72f, 0.9f) : Color.clear);
                Img(b, 30f, 16f, 72f, 72f, Pic(icons[i], "icon_xinxi"), i == _tab ? White : new Color(1f, 1f, 1f, 0.6f), true);
                Txt(b, 0f, 92f, 132f, 38f, tabs[i], 22, White, TextAnchor.MiddleCenter);
                if (i != _tab) Click(b, () => GoTab(t));
            }
            string channel = tabs[_tab];
            Txt(w, 158f, 14f, 560f, 60f, $"{channel} Chat  <size=21><color=#7FE9FF>Kênh Trò Chuyện</color></size>", 32, White);
            // Pull tab on the outer edge closes the drawer
            var pull = Plate(w, ww, H / 2f - 90f, 54f, 180f, new Color(0.16f, 0.60f, 0.86f), new Color(0.07f, 0.34f, 0.56f), 0f, 14f, 14f, 0f);
            Txt(pull, 0f, 0f, 50f, 180f, "‹", 60, White, TextAnchor.MiddleCenter);
            Click(pull, _hud.CloseModalWindow);

            var msgs = P.liveChatMessages.FindAll(m => m != null && string.Equals(m.channel, channel, StringComparison.OrdinalIgnoreCase));
            float ah = H - 194f;
            if (msgs.Count == 0)
                Txt(w, 170f, 86f, ww - 200f, ah, P.isServerConnected ? "No messages yet. Say hello!" : "You are offline. Messages appear here once the game is connected to its server.", 25, Soft, TextAnchor.MiddleCenter, false);
            Grid(w, 156f, 86f, ww - 176f, ah, msgs.Count, 1, 118f, 10f, (c, i, cw) =>
            {
                var m = msgs[i];
                bool mine = m.senderName == P.trainerName;
                float ax = mine ? cw - 84f : 0f, bw = cw - 104f, bx = mine ? 0f : 100f;
                Medallion(c, ax, 6f, 80f, Pic("avatar_player_ash", "icon_zhujue"), new Color(0.10f, 0.24f, 0.40f), mine ? Gold : Cyan);
                Txt(c, bx, 0f, bw, 30f, $"{m.senderName}  <size=16><color=#9FB6CC>Lv.{m.senderLevel} · VIP {m.senderVip}</color></size>", 20, mine ? Gold : Cyan, mine ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft);
                Panel(c, bx, 34f, bw, 80f, mine ? new Color(0.20f, 0.52f, 0.30f) : new Color(0.15f, 0.27f, 0.42f));
                Txt(c, bx + 18f, 38f, bw - 36f, 72f, m.message, 22, White, TextAnchor.MiddleLeft, false);
            });

            var field = Panel(w, 156f, H - 92f, ww - 372f, 68f, White, 1.2f);
            field.GetComponent<Image>().raycastTarget = true;
            var text = Txt(field, 20f, 4f, ww - 412f, 60f, "", 23, new Color(0.10f, 0.16f, 0.25f), TextAnchor.MiddleLeft, false);
            text.supportRichText = false;
            text.resizeTextForBestFit = false;
            var hint = Txt(field, 20f, 4f, ww - 412f, 60f, _tab == 2 ? "System channel" : $"Message to {channel}…", 23, new Color(0.40f, 0.46f, 0.54f), TextAnchor.MiddleLeft, false);
            var inp = field.gameObject.AddComponent<InputField>();
            inp.textComponent = text;
            inp.placeholder = hint;
            inp.text = _draft;
            inp.onValueChanged.AddListener(v => _draft = v);
            Btn(w, ww - 200f, H - 92f, 176f, 68f, "Send", Look.Blue, () =>
            {
                if (string.IsNullOrWhiteSpace(_draft)) return;
                GameServerClient.Instance?.SendChatMessage(channel, _draft);
                _draft = "";
                Reopen();
            }, 27);
        }

        private void NotchDialog(RectTransform w, float ww, float hh, string title, string sub)
        {
            Edged(w, 0f, 0f, ww, hh, new Color(0.04f, 0.15f, 0.27f, 0.98f), new Color(0.35f, 0.85f, 1f), 4f);
            Plate(w, ww / 2f - 230f, 0f, 460f, 70f, new Color(0.28f, 0.78f, 0.95f), new Color(0.08f, 0.42f, 0.64f), 0f, 0f, 44f, 44f);
            Txt(w, ww / 2f - 180f, 0f, 360f, 66f, string.IsNullOrEmpty(sub) ? title : $"{title}  <size=21>{sub}</size>", 33, White, TextAnchor.MiddleCenter);
            CloseMetal(w, ww - 60f, -24f, 80f);
        }

        /// <summary>Anything without a window of its own opens as a short notice.</summary>
        private void NoticeDialog()
        {
            const float ww = 900f, hh = 640f;
            var w = Win(ww, hh);
            NotchDialog(w, ww, hh, _feature, "");
            var acts = AuthenticGameDataManager.Menu.actions ?? new ActionCfgDto[0];
            Grid(w, 36f, 92f, ww - 66f, hh - 124f, acts.Length, 1, 96f, 8f, (c, i, cw) => ActionLine(c, cw, acts[i]));
        }

        private void ActionLine(RectTransform c, float cw, ActionCfgDto a)
        {
            Panel(c, 0f, 0f, cw, 96f, new Color(0.10f, 0.28f, 0.44f));
            Txt(c, 20f, 6f, cw - 230f, 40f, a.name, 24, White);
            Txt(c, 20f, 46f, cw - 230f, 44f, GiftText(a.desc), 17, Soft, TextAnchor.UpperLeft, false);
            Btn(c, cw - 190f, 18f, 174f, 60f, "Enter", Look.Cyan, () => EnterMode(a), 23);
        }

        private void EnterMode(ActionCfgDto a)
        {
            OpenMode(a);
        }

        #endregion

        #region English names for texts the game data only has in Chinese

        private static readonly string[,] BossNames =
        {
            { "雷吉奇卡斯", "Regigigas" }, { "凯路迪欧", "Keldeo" }, { "裂空座", "Rayquaza" }, { "幻影霸者", "Marshadow" }, { "化石骨龙", "Fossil Dragon" }, { "费洛美螂", "Pheromosa" }, { "骑拉帝纳", "Giratina" }, { "甲贺忍蛙", "Greninja" }, { "席多蓝恩", "Heatran" }, { "魂心", "Magearna" }, { "黑暗洛奇亚", "Shadow Lugia" }, { "超梦Y", "Mewtwo Y" }, { "合众酋雷姆", "Unova Kyurem" }, { "纸御剑", "Kartana" }, { "地之魔物", "Zygarde" }, { "蒂安希", "Diancie" }, { "皮卡丘", "Pikachu" }
        };

        // Longer phrases first, because some contain shorter ones
        private static readonly string[,] GiftNames =
        {
            { "虎符（可在军需所兑换武将）", "Tokens to trade for Pokémon" },
            { "先祖之币（可在上古秘藏兑换武将）", "Relic coins to trade for Pokémon" },
            { "特定高级物品奖励（可用于武将进阶）", "Rare advancement items" },
            { "有几率获得武将或武将信物", "Chance of a Pokémon or its shards" },
            { "大量的铜钱和道具", "Lots of gold and items" },
            { "大量铜钱", "Lots of gold" },
            { "大量经验卡", "Lots of EXP cards" },
            { "大量探险石", "Lots of expedition stones" },
            { "大量遗迹币", "Lots of relic coins" },
            { "各类稀有道具", "Various rare items" },
            { "元宝", "Diamonds" },
            { "专属时装", "Exclusive costume" },
            { "专属称号", "Exclusive title" },
            { "天赋点", "Talent points" },
            { "宝石精华", "Gem essence" },
            { "宝石", "Gems" },
            { "镜像纯晶", "Mirror crystals" },
            { "援助宠物专属道具", "Assist Pokémon items" },
            { "彗星石", "Comet stones" },
            { "古代金币", "Ancient coins" },
            { "高级糖果宝箱", "Advanced candy chest" },
            { "白银波导之理", "Silver aura" },
            { "黄金波导之理", "Golden aura" },
            { "领域力量压缩卡", "Domain power card" },
            { "联盟大会币", "Conference coins" },
            { "洗练石", "Training stones" },
            { "突破卡", "Breakthrough cards" },
            { "训练币", "Training coins" }
        };

        private static string BossName(string s)
        {
            for (int i = 0; i < BossNames.GetLength(0); i++)
                if (s == "霸主" + BossNames[i, 0]) return "Overlord " + BossNames[i, 1];
            return s;
        }

        /// <summary>"1.xx\n2.yy" from the event table becomes one English line per reward.</summary>
        private static string GiftText(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            for (int i = 0; i < GiftNames.GetLength(0); i++) s = s.Replace(GiftNames[i, 0], GiftNames[i, 1]);
            return System.Text.RegularExpressions.Regex.Replace(s, @"\s*\d\.", "\n• ").Trim();
        }

        private static readonly Dictionary<string, string> _poolNames = new Dictionary<string, string>();

        /// <summary>The draw pools share their pictures with the bag table, which has the English names.</summary>
        private static string PoolName(LotteryDropDto d)
        {
            if (_poolNames.TryGetValue(d.name, out string known)) return known;
            var m = System.Text.RegularExpressions.Regex.Match(d.name, "(I|II|III|IV)$");
            string found = null;
            foreach (var it in AuthenticGameDataManager.Bag.items)
            {
                if (it.iconKey != d.iconKey) continue;
                if (found == null) found = it.name;
                if (m.Success && System.Text.RegularExpressions.Regex.IsMatch(it.name, "[^IV]" + m.Value + "$")) { found = it.name; break; }
            }
            return _poolNames[d.name] = found ?? d.name;
        }

        #endregion

        #region Battle halls

        private static readonly string[] Trainers = { "216812013", "3433305016", "2177088575", "2371784265", "4093161170", "4016249044" };

        /// <summary>Champions League: dark arena, three challengers on lit pedestals, own standing top-left.</summary>
        private void ChampionsLeague()
        {
            var s = FullScreen(Art("1570070444"), White);
            Txt(s, 0f, 16f, W, 72f, "CHAMPIONS LEAGUE  <size=27><color=#7FE9FF>Giải Quán Quân</color></size>", 46, White, TextAnchor.MiddleCenter);
            CloseMetal(s, W - 106f, 16f);
            Edged(s, 30f, 30f, 340f, 214f, new Color(0.02f, 0.09f, 0.20f, 0.92f), new Color(0.25f, 0.65f, 0.95f));
            Txt(s, 54f, 42f, 290f, 44f, P.trainerName, 28, White);
            Txt(s, 54f, 88f, 290f, 40f, $"Power  <color=#FFD94D>{P.ComputeTotalCombatPower():N0}</color>", 23, Soft);
            Txt(s, 54f, 130f, 290f, 40f, $"Arena Coins  <color=#FFD94D>{P.arenaCoins:N0}</color>", 23, Soft);
            Btn(s, 54f, 176f, 292f, 54f, "Arena Store", Look.Cyan, () => _hud.OpenFeatureWindow("Store", 1), 22);

            string[] tabs = { "Battle", "Rewards" };
            for (int i = 0; i < 2; i++)
            {
                int t = i;
                var tab = Box(s, W - 118f, 150f + i * 160f, 106f, 146f, "SideTab");
                tab.gameObject.AddComponent<Image>().sprite = Piece(i == _tab ? "Pokedex/UI/pdx_tab_wide_gold" : "Pokedex/UI/pdx_tab_wide_blue", 0f);
                Txt(tab, 6f, 6f, 94f, 134f, tabs[i], 24, i == _tab ? new Color(0.28f, 0.14f, 0f) : White, TextAnchor.MiddleCenter);
                if (i != _tab) Click(tab, () => GoTab(t));
            }
            var aw = AuthenticGameDataManager.Menu.champAwards ?? new ChampAwardDto[0];
            if (_tab == 1)
            {
                float gx = 410f, gw = W - gx - 150f;
                Grid(s, gx, 120f, gw, H - 150f, aw.Length, 3, 150f, 16f, (c, i, cw) =>
                {
                    Color tone = i == 0 ? new Color(0.72f, 0.48f, 0.08f) : i == 1 ? new Color(0.42f, 0.48f, 0.56f) : i == 2 ? new Color(0.55f, 0.30f, 0.14f) : new Color(0.05f, 0.20f, 0.36f);
                    Plate(c, 0f, 0f, cw, 150f, tone, new Color(tone.r * 0.5f, tone.g * 0.5f, tone.b * 0.5f), 0f, 34f, 0f, 0f);
                    Img(c, 18f, 24f, 102f, 102f, Pic("Action_guanjunliansai", "icon_shijiedasai"), null, true);
                    Txt(c, 136f, 20f, cw - 180f, 60f, $"Tier {aw[i].rank}", 34, White);
                    Txt(c, 136f, 80f, cw - 160f, 44f, aw[i].desc, 22, Soft, TextAnchor.MiddleLeft, false);
                });
                return;
            }
            if (aw.Length == 0) return;
            int pages = (aw.Length + 2) / 3, page = Picked("rival", pages);
            for (int i = 0; i < 3 && page * 3 + i < aw.Length; i++)
            {
                float cx = 400f + (W - 540f) * (i + 0.5f) / 3f;
                float ph = Mathf.Min(560f, H - 430f), pw = ph * 460f / 729f, y = 130f + (i == 1 ? 0f : 34f);
                Plate(s, cx - pw * 0.9f, y - 20f, pw * 1.8f, ph + 40f, new Color(0.35f, 0.75f, 1f, 0.02f), new Color(0.35f, 0.75f, 1f, 0.35f), pw * 0.55f, pw * 0.55f, 0f, 0f);
                Edged(s, cx - pw / 2f - 5f, y - 5f, pw + 10f, ph + 10f, White, i == 1 ? Gold : new Color(0.70f, 0.88f, 1f), 5f, 1.6f);
                Img(s, cx - pw / 2f, y, pw, ph, Art(Trainers[(page * 3 + i) % Trainers.Length]));
                Plate(s, cx - 215f, y + ph - 2f, 430f, 34f, White, new Color(0.72f, 0.80f, 0.90f), 40f, 40f, 0f, 0f);
                Plate(s, cx - 215f, y + ph + 32f, 430f, 74f, new Color(0.60f, 0.70f, 0.82f), new Color(0.24f, 0.32f, 0.45f), 0f, 0f, 22f, 22f);
                var foe = Encounters.Rival(DateTime.Now.DayOfYear * 50 + page * 3 + i, DuelPower(GameProgress.Total("pts:10019"), 4 - i * 4 - page));
                Txt(s, cx - 190f, y + ph + 34f, 380f, 38f, $"{foe.name}   Lv.{foe.level}", 27, White, TextAnchor.MiddleCenter);
                Txt(s, cx - 190f, y + ph + 70f, 380f, 32f, $"Power {foe.power:N0}", 21, White, TextAnchor.MiddleCenter);
                Btn(s, cx - 140f, y + ph + 118f, 280f, 74f, "Challenge", Look.Yellow, () =>
                {
                    var act = Array.Find(AuthenticGameDataManager.Menu.actions, q => q.id == 10019);
                    if (UseTry(act)) StartDuel(foe, "Champions League", act, 0);
                }, 28);
            }
            Btn(s, 30f, H - 110f, 260f, 76f, "Change Rivals", Look.Cyan, () => Pick("rival", (page + 1) % pages), 25);
        }

        /// <summary>Cross-server battle: blue side against red side, modes lined up along the bottom.</summary>
        private void CrossServer()
        {
            var s = FullScreen(Art("577951005"), White);
            Txt(s, 0f, 18f, W, 74f, "CROSS-SERVER BATTLE", 50, White, TextAnchor.MiddleCenter);
            Txt(s, 0f, 88f, W, 40f, "Chiến Trường Liên Server", 27, Gold, TextAnchor.MiddleCenter);
            CloseX(s, W - 112f, 26f, 76f, new Color(0.80f, 0.20f, 0.25f), White);
            var acts = AuthenticGameDataManager.Menu.actions ?? new ActionCfgDto[0];
            if (acts.Length == 0) return;
            int sel = Picked("mode", acts.Length);
            float cy = 160f, ch = H - 510f;
            // Your team on the blue side
            for (int i = 0; i < Mathf.Min(6, P.team.Count); i++)
            {
                float sz = Mathf.Min(150f, ch / 2f - 50f);
                float x = W * 0.05f + i % 3 * (sz + 18f) + i / 3 * 36f, y = cy + 66f + i / 3 * (sz + 18f);
                Medallion(s, x, y, sz, Pic(P.team[i].iconKey, "icon_chongwu"), new Color(0.03f, 0.15f, 0.34f), new Color(0.35f, 0.78f, 1f));
                Medallion(s, W - x - sz, y, sz, null, new Color(0.26f, 0.04f, 0.07f), new Color(1f, 0.42f, 0.38f));
                Txt(s, W - x - sz, y, sz, sz, "?", 64, new Color(1f, 0.70f, 0.65f), TextAnchor.MiddleCenter);
            }
            Txt(s, W * 0.05f, cy, 480f, 54f, $"{P.trainerName}  <size=22>{P.ComputeTotalCombatPower():N0}</size>", 33, new Color(0.70f, 0.90f, 1f));
            Txt(s, W * 0.95f - 480f, cy, 480f, 54f, "Rival server", 33, new Color(1f, 0.75f, 0.72f), TextAnchor.MiddleRight);
            Txt(s, W / 2f - 160f, cy + 20f, 320f, 170f, "VS", 140, Gold, TextAnchor.MiddleCenter);
            Txt(s, W / 2f - 290f, cy + 196f, 580f, 52f, acts[sel].name, 34, White, TextAnchor.MiddleCenter);
            Txt(s, W / 2f - 250f, cy + 250f, 500f, Mathf.Max(50f, ch - 350f), GiftText(acts[sel].desc), 20, Soft, TextAnchor.UpperCenter, false);
            Btn(s, W / 2f - 170f, H - 432f, 340f, 90f, "Enter", Look.Yellow, () => EnterMode(acts[sel]), 36);
            Plate(s, 0f, H - 318f, W, 318f, new Color(0f, 0f, 0f, 0.35f), new Color(0f, 0f, 0f, 0.8f));
            Strip(s, 34f, H - 296f, W - 68f, 276f, acts.Length, 330f, 18f, (c, i, h) =>
            {
                bool on = i == sel;
                Color tone = i % 2 == 0 ? new Color(0.12f, 0.42f, 0.75f) : new Color(0.70f, 0.18f, 0.22f);
                Plate(c, 0f, 0f, 330f, h, on ? Gold : tone, on ? new Color(0.85f, 0.50f, 0.10f) : new Color(tone.r * 0.4f, tone.g * 0.4f, tone.b * 0.4f), 30f, 0f, 30f, 0f);
                Cover(c, 34f, 14f, 262f, h - 84f, Crop(Cards[i % Cards.Length], 0f, 0f, 250f, 176f));
                Txt(c, 20f, h - 64f, 280f, 56f, acts[i].name, 25, on ? Ink : White, TextAnchor.MiddleCenter);
                Click(c, () => Pick("mode", i));
            });
        }

        private static readonly string[] Cards =
        {
            "1309168669", "1411233030", "2571368036", "3590951181", "2894801727", "1488320688", "4252689184", "2988537153", "1609805642", "3334250366",
            "2730598373", "1365500096", "3691877737", "464717539", "2217128768", "324092265", "3276853905", "3812842726", "4009584081", "1457434528",
            "61529522", "2052238931", "493980243", "1988741643", "3448206729", "2959251874", "1617300256", "672522627", "484854808", "1145830427"
        };

        private static bool IsExplore(string name)
        {
            foreach (var k in new[] { "Crystal", "Safari", "Run", "Road", "Myst", "Lair", "xpedition", "Journey", "Wormhole", "Relic", "Transport", "Frontier", "Forest", "Tower", "Pillar", "Training", "Treasure" })
                if (name.IndexOf(k, StringComparison.Ordinal) >= 0) return true;
            return false;
        }

        private void RaidBoss(LegendBossDto b)
        {
            int at = Mathf.Max(0, Array.IndexOf(AuthenticGameDataManager.StoryQuests.legendBosses, b)), left = 10 - GameProgress.Today("try:raid");
            if (left <= 0) { _hud.ShowToastMsg("Ten raids a day are the limit."); return; }
            string name = BossName(b.name);
            var mon = PokedexTable.Find("Overlord " + name) ?? PokedexTable.Find(name) ?? Encounters.Tier(4)[at % Encounters.Tier(4).Count];
            GameProgress.Count("try:raid");
            Fight(Encounters.Boss(name, mon, 45000 + at * 9000, 15, 4f, 1 + at % 8), e =>
            {
                if (!e.win) return new Loot { gold = 2000 + (int)Math.Min(20000, e.Damage(0) / 20), note = "The boss is still standing" };
                P.universalShards += 5;
                var l = new Loot { gold = 25000, diamonds = GameProgress.Total("raid:" + b.id) == 0 ? 100 : 10, exp = 300, monExp = 600 + at * 30, note = $"{name} was defeated!   ·   Universal Shards +5" };
                GameProgress.Count("raid:" + b.id);
                Drops(l, new System.Random(), 3, 5);
                return l;
            });
        }

        #endregion
    }
}
