using System;
using System.Collections.Generic;
using PokeMaster.Battle;
using PokeMaster.Data;
using UnityEngine;
using UnityEngine.UI;

namespace PokeMaster.UI
{
    /// <summary>
    /// Pastimes and services: stamina shop, fishing, the lucky cat, bingo, the Pokémon warehouse, the guild hall,
    /// bond and effort pages, and the "Go" button that leads from a goal to the place where it is done.
    /// </summary>
    public partial class AuthenticFeatureWindowBuilder
    {
        #region Stamina

        private (string id, int tab) _back = ("Adventure", 0);

        private void StaminaShop()
        {
            const float ww = 760f, hh = 470f;
            var w = Win(ww, hh);
            NotchDialog(w, ww, hh, "Stamina", "Mua Thể Lực");
            int bought = GameProgress.Today("vitbuy"), limit = 6 + P.vipLevel, price = 50 + bought / 3 * 25;
            Slot(w, ww / 2f - 230f, 110f, 150f, "icon_zuanshi", 5);
            Txt(w, ww / 2f - 230f, 268f, 150f, 40f, price.ToString(), 29, White, TextAnchor.MiddleCenter);
            Txt(w, ww / 2f - 60f, 140f, 120f, 90f, "→", 70, Gold, TextAnchor.MiddleCenter);
            Slot(w, ww / 2f + 80f, 110f, 150f, "icon_NengLiangJieJing", 4, "icon_exp");
            Txt(w, ww / 2f + 80f, 268f, 150f, 40f, "+120", 29, Lime, TextAnchor.MiddleCenter);
            Txt(w, 40f, 312f, ww - 80f, 36f, $"You have {P.stamina}. Bought today {bought}/{limit}. One point returns every 5 minutes.", 21, Soft, TextAnchor.MiddleCenter, false);
            Btn(w, 70f, 366f, 290f, 76f, "Back", Look.Cyan, () => _hud.OpenFeatureWindow(_back.id, _back.tab), 28);
            Btn(w, 400f, 366f, 290f, 76f, "Buy", bought < limit ? Look.Yellow : Look.Dark, () =>
            {
                if (bought >= limit) { _hud.ShowToastMsg("No more today. A higher VIP level allows more."); return; }
                if (!PayDiamonds(price)) return;
                P.stamina += 120;
                GameProgress.Count("vitbuy");
                Done("+120 stamina.");
            }, 28);
        }

        #endregion

        #region Tết festival

        /// <summary>Red and gold invitation card that leads into the Tết map, or back to the city from there.</summary>
        private void TetInvitation()
        {
            const float ww = 1060f, hh = 720f;
            bool here = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "TetFestival";
            var red = new Color(0.72f, 0.07f, 0.05f);
            var gold = new Color(1f, 0.80f, 0.28f);
            var w = Win(ww, hh);
            Edged(w, 0f, 0f, ww, hh, red, gold, 7f, 0.8f);
            Txt(w, 90f, 14f, ww - 180f, 74f, "HỘI XUÂN ĐINH MÙI 2027", 50, new Color(1f, 0.91f, 0.52f), TextAnchor.MiddleCenter);
            Flat(w, 38f, 92f, ww - 76f, 432f, gold);
            Cover(w, 43f, 97f, ww - 86f, 422f, Art("tet_banner"));
            Txt(w, 40f, 530f, ww - 80f, 60f, here ? "Bạn đang ở Hội Xuân. Chúc mừng năm mới!" : "Hoa mai, hoa đào, múa lân, trống hội và pháo hoa đang chờ bạn!", 27, White, TextAnchor.MiddleCenter);
            Btn(w, 150f, 604f, 320f, 88f, here ? "Ở lại chơi" : "Để sau", Look.Dark, _hud.CloseModalWindow, 32);
            Btn(w, ww - 540f, 604f, 390f, 88f, here ? "Về thành phố" : "Vào Hội Xuân", Look.Yellow, () => PokeMaster.Map.MapSceneLoader.LoadMap(here ? "CenterCity" : "TetFestival"), 36);
            CloseGold(w, ww - 78f, 18f);
        }

        #endregion

        #region Pastimes

        private static readonly (string id, string name, string note)[] Fun =
        {
            ("Fishing", "Fishing", "Stop the marker in the green to hook rare fish."), ("LuckyCat", "Maneki Neko", "The lucky cat turns a few Diamonds into much Gold."),
            ("Bingo", "Bingo", "Fill rows, columns and diagonals of today's card."), ("Computer", "Warehouse", "Keep, swap and release your Pokémon."),
            ("GuildHall", "Guild Hall", "Donate, light the statue and collect the wages."), ("Mode:10042", "Training Base", "Six stations that raise training values.")
        };

        private static readonly (string name, int gold, Color c)[] Fishes = { ("Magikarp", 800, new Color(0.80f, 0.86f, 0.90f)), ("Goldeen", 2000, new Color(0.45f, 0.80f, 1f)), ("Feebas", 5000, new Color(0.80f, 0.55f, 1f)), ("Relicanth", 14000, new Color(1f, 0.80f, 0.30f)) };

        private void Fishing()
        {
            var s = FullScreen(Art("1412690115"), White);
            Plate(s, 0f, 0f, W, 130f, new Color(0f, 0.10f, 0.22f, 0.85f), new Color(0f, 0.10f, 0.22f, 0f));
            Txt(s, 40f, 18f, 620f, 72f, "FISHING  <size=26><color=#9FE6FF>Câu Cá</color></size>", 48, White);
            Wallet(s, W - 540f, 26f, new Color(0f, 0.08f, 0.14f, 0.8f));
            CloseGold(s, W - 92f, 18f, 70f);
            int exp = GameProgress.Total("fishexp"), lv = QuestGoals.FishLevel(exp), bait = 20 + GameProgress.Today("morebait") - GameProgress.Today("cast");
            Glass(s, 34f, 130f, 420f, H - 170f);
            Notch(s, 244f, 130f, 300f, "Fish log", null, 54f);
            for (int i = 0; i < 4; i++)
            {
                float y = 206f + i * 112f;
                Plate(s, 58f, y, 372f, 100f, new Color(0f, 0.10f, 0.18f, 0.8f), new Color(0f, 0.10f, 0.18f, 0.8f));
                Medallion(s, 68f, y + 8f, 84f, Pic(PetIcon(Fishes[i].name), "icon_chongwu"), new Color(0.03f, 0.20f, 0.34f), Fishes[i].c);
                Txt(s, 168f, y + 8f, 250f, 42f, Fishes[i].name, 25, Fishes[i].c);
                Txt(s, 168f, y + 50f, 250f, 38f, $"Caught {GameProgress.Total("fish:" + i)}   ·   {Fishes[i].gold:N0} Gold", 18, Soft);
            }
            Txt(s, 58f, H - 190f, 372f, 40f, $"Fishing level <color=#FFD94D>{lv}</color>", 26, White, TextAnchor.MiddleCenter);
            Bar(s, 74f, H - 140f, 340f, 20f, Mathf.InverseLerp((lv - 1) * (lv - 1) * 6f, lv * lv * 6f, exp), Cyan, new Color(0f, 0.06f, 0.1f));
            float cx = 454f + (W - 454f) / 2f, mw = Mathf.Min(820f, W - 560f), x = cx - mw / 2f, my = H - 330f;
            Plate(s, x - 40f, my - 90f, mw + 80f, 330f, new Color(0f, 0.10f, 0.20f, 0.80f), new Color(0f, 0.06f, 0.14f, 0.90f), 30f, 30f, 0f, 0f);
            Txt(s, x, my - 76f, mw, 50f, "Pull when the marker is in the green", 28, White, TextAnchor.MiddleCenter);
            Plate(s, x, my, mw, 46f, new Color(0.10f, 0.40f, 0.70f), new Color(0.05f, 0.22f, 0.46f));
            Plate(s, x + mw * 0.32f, my, mw * 0.36f, 46f, new Color(1f, 0.80f, 0.28f), new Color(0.85f, 0.54f, 0.10f));
            Plate(s, x + mw * 0.44f, my, mw * 0.12f, 46f, new Color(0.42f, 0.95f, 0.45f), new Color(0.15f, 0.62f, 0.22f));
            var hold = Box(s, x, my - 10f, mw, 66f, "Swing");
            var mark = Flat(hold, 0f, 0f, 10f, 66f, White).gameObject.AddComponent<SwingMarker>();
            mark.width = mw - 10f;
            mark.speed = 1.5f;
            Txt(s, x, my + 60f, mw * 0.5f, 50f, $"Bait  <color=#58FF88>{bait}</color>", 28, White, TextAnchor.MiddleCenter);
            Btn(s, x + mw * 0.55f, my + 58f, 260f, 56f, "10 bait · 20 Dia", Look.Cyan, () => { if (!PayDiamonds(20)) return; GameProgress.Count("morebait", 10); Done("+10 bait."); }, 21);
            Btn(s, cx - 170f, my + 128f, 340f, 90f, "Pull!", Look.Yellow, () =>
            {
                if (bait <= 0) { _hud.ShowToastMsg("No bait left today."); return; }
                float a = mark.Accuracy, r = UnityEngine.Random.value - lv * 0.002f;
                GameProgress.Count("cast");
                int f = a > 0.88f ? (r < 0.25f ? 3 : r < 0.7f ? 2 : 1) : a > 0.64f ? (r < 0.05f ? 3 : r < 0.3f ? 2 : r < 0.75f ? 1 : 0) : r < 0.55f ? 0 : -1;
                if (f < 0) { Done("It got away…", false); return; }
                GameProgress.Count("fish");
                GameProgress.Count("fish:" + f);
                GameProgress.Count("fishexp", 4 + f * 8);
                P.gold += Fishes[f].gold;
                Done($"Caught a {Fishes[f].name}! +{Fishes[f].gold:N0} Gold.");
            }, 38);
        }

        private void LuckyCat()
        {
            const float ww = 1040f, hh = 760f;
            var w = Win(ww, hh);
            Edged(w, 0f, 0f, ww, hh, new Color(0.62f, 0.12f, 0.12f), new Color(1f, 0.80f, 0.32f), 8f);
            Plate(w, ww / 2f - 300f, -30f, 600f, 90f, new Color(1f, 0.86f, 0.42f), new Color(0.90f, 0.54f, 0.12f), 0f, 0f, 50f, 50f);
            Txt(w, ww / 2f - 260f, -30f, 520f, 88f, "Maneki Neko  <size=24>Mèo May Mắn</size>", 42, GoldText, TextAnchor.MiddleCenter);
            CloseX(w, ww - 60f, -24f, 72f, new Color(0.85f, 0.20f, 0.18f), White);
            Plate(w, 50f, 100f, 420f, 560f, new Color(0.86f, 0.34f, 0.20f), new Color(0.44f, 0.06f, 0.08f));
            Medallion(w, 90f, 150f, 340f, Pic(PetIcon("Meowth"), "icon_jinbi"), new Color(1f, 0.90f, 0.62f), Gold);
            Img(w, 200f, 510f, 120f, 120f, _hud.GetSprite("icon_jinbi"), null, true);
            int used = GameProgress.Today("cat"), limit = 10 + P.vipLevel * 2, price = used == 0 ? 0 : 10 + used * 4, gain = 12000 + P.level * 600;
            Txt(w, 510f, 110f, 480f, 54f, "Pet the cat and it calls for gold.", 28, White, TextAnchor.MiddleCenter, false);
            Txt(w, 510f, 180f, 480f, 90f, $"+{gain:N0}", 72, Gold, TextAnchor.MiddleCenter);
            (string t, string c)[] luck = { ("x1", "60%"), ("x2", "28%"), ("x5", "10%"), ("x10", "2%") };
            for (int i = 0; i < 4; i++)
            {
                Panel(w, 520f + i * 118f, 300f, 108f, 108f, new Color(0.36f, 0.04f, 0.06f, 0.9f), 2f);
                Txt(w, 520f + i * 118f, 304f, 108f, 60f, luck[i].t, 36, Gold, TextAnchor.MiddleCenter);
                Txt(w, 520f + i * 118f, 362f, 108f, 36f, luck[i].c, 21, White, TextAnchor.MiddleCenter);
            }
            Txt(w, 510f, 440f, 480f, 44f, $"Today {used}/{limit}", 26, White, TextAnchor.MiddleCenter);
            Price(w, 510f, 490f, 480f, 48f, "icon_zuanshi", price == 0 ? "Free" : price.ToString(), 32, White);
            Btn(w, 580f, 560f, 340f, 96f, "Pet the cat", Look.Yellow, () =>
            {
                if (used >= limit) { _hud.ShowToastMsg("The cat is asleep. Come back tomorrow."); return; }
                if (!PayDiamonds(price)) return;
                float r = UnityEngine.Random.value;
                int m = r < 0.02f ? 10 : r < 0.12f ? 5 : r < 0.40f ? 2 : 1;
                GameProgress.Count("cat");
                P.gold += gain * m;
                Done($"Meow! x{m}: +{gain * m:N0} Gold.");
            }, 34);
        }

        private void Bingo()
        {
            const float ww = 1240f, hh = 860f, c0 = 116f;
            var w = Win(ww, hh);
            Edged(w, 0f, 0f, ww, hh, new Color(0.14f, 0.32f, 0.66f), new Color(0.60f, 0.88f, 1f), 8f);
            Txt(w, 40f, 20f, 700f, 74f, "BINGO  <size=26><color=#FFD94D>Lô Tô Mỗi Ngày</color></size>", 50, White);
            CloseX(w, ww - 84f, 18f, 66f, new Color(0.90f, 0.35f, 0.30f), White);
            int mask = GameProgress.Today("bingo"), draws = GameProgress.Today("bingodraw");
            string[] icons = { "icon_jinbi", "icon_zuanshi", "icon_exp", "icon_suipian", "icon_dalibao" };
            Panel(w, 40f, 110f, 5f * (c0 + 8f) + 12f, 5f * (c0 + 8f) + 12f, new Color(0.05f, 0.12f, 0.34f), 2f);
            for (int i = 0; i < 25; i++)
            {
                bool on = (mask >> i & 1) == 1;
                var c = Box(w, 50f + i % 5 * (c0 + 8f), 120f + i / 5 * (c0 + 8f), c0, c0, "Cell");
                Panel(c, 0f, 0f, c0, c0, on ? new Color(1f, 0.82f, 0.32f) : new Color(0.86f, 0.93f, 1f), 1.6f);
                Img(c, 24f, 12f, 68f, 68f, _hud.GetSprite(icons[i * 7 % 5]), on ? White : new Color(1f, 1f, 1f, 0.55f), true);
                Txt(c, 0f, 80f, c0, 32f, (i + 1).ToString(), 23, Ink, TextAnchor.MiddleCenter);
                if (on) Img(c, 14f, 14f, 88f, 88f, Ring, new Color(0.90f, 0.20f, 0.18f));
            }
            int lines = BingoLines(mask);
            float x = 40f + 5f * (c0 + 8f) + 44f, rw = ww - x - 40f;
            Txt(w, x, 110f, rw, 50f, $"Lines  <color=#FFD94D>{lines}</color>/12", 34, White, TextAnchor.MiddleCenter);
            int[] need = { 1, 3, 6, 12 }, gem = { 30, 80, 200, 600 };
            for (int i = 0; i < 4; i++)
            {
                int q = i;
                string key = "Day_bingo_" + i;
                bool got = P.claimedKeys.Contains(key), ok = lines >= need[i];
                Panel(w, x, 176f + i * 96f, rw, 84f, new Color(0.05f, 0.12f, 0.34f, 0.9f), 2f);
                Img(w, x + 14f, 184f + i * 96f, 66f, 66f, _hud.GetSprite("icon_zuanshi"), null, true);
                Txt(w, x + 92f, 176f + i * 96f, rw - 260f, 84f, $"{need[i]} line{(need[i] > 1 ? "s" : "")}\n<size=20>{gem[i]} Diamonds</size>", 25, White);
                Btn(w, x + rw - 160f, 188f + i * 96f, 146f, 60f, got ? "Claimed" : "Claim", ok && !got ? Look.Yellow : Look.Dark, () =>
                {
                    if (!ok) { _hud.ShowToastMsg($"Complete {need[q]} line(s) first."); return; }
                    P.claimedKeys.Add(key);
                    P.diamonds += gem[q];
                    Done($"Bingo! +{gem[q]} Diamonds.");
                }, 22);
            }
            int price = draws < 5 ? 0 : 20;
            Txt(w, x, 584f, rw, 40f, draws < 5 ? $"{5 - draws} free draws left" : "20 Diamonds a draw", 24, Soft, TextAnchor.MiddleCenter);
            Btn(w, x + rw / 2f - 150f, 640f, 300f, 92f, "Draw", Look.Yellow, () =>
            {
                if (mask == (1 << 25) - 1) { _hud.ShowToastMsg("Today's card is full!"); return; }
                if (!PayDiamonds(price)) return;
                var free = new List<int>();
                for (int i = 0; i < 25; i++) if ((mask >> i & 1) == 0) free.Add(i);
                int n = free[UnityEngine.Random.Range(0, free.Count)];
                GameProgress.SetToday("bingo", mask | 1 << n);
                GameProgress.Count("bingodraw");
                P.gold += 3000;
                Done($"Number {n + 1}! +3,000 Gold.");
            }, 36);
            Txt(w, 40f, hh - 60f, ww - 80f, 40f, "A new card every day. Every number also pays 3,000 Gold.", 21, Soft, TextAnchor.MiddleLeft, false);
        }

        private static int BingoLines(int m)
        {
            int n = 0, d1 = 0, d2 = 0;
            for (int i = 0; i < 5; i++)
            {
                int row = 31 << i * 5, col = 0;
                for (int j = 0; j < 5; j++) col |= 1 << i + j * 5;
                if ((m & row) == row) n++;
                if ((m & col) == col) n++;
                d1 |= 1 << i * 6;
                d2 |= 1 << i * 4 + 4;
            }
            return n + ((m & d1) == d1 ? 1 : 0) + ((m & d2) == d2 ? 1 : 0);
        }

        #endregion

        #region Warehouse

        private void Warehouse()
        {
            var s = FullScreen(Art("1570070444"), White);
            MetalBar(s, "WAREHOUSE", "Kho Pokémon");
            int ts = _picked.TryGetValue("wt", out int a) ? a : -1, ss = _picked.TryGetValue("ws", out int b) ? b : -1;
            float lw = 520f, h = H - 250f;
            Glass(s, 30f, 116f, lw, h);
            Txt(s, 50f, 126f, lw - 40f, 44f, $"Team  {P.team.Count}/6", 28, Gold, TextAnchor.MiddleCenter);
            void Cell(RectTransform c, float cw, OwnedMonsterSlot m, bool on, Action act)
            {
                Slot(c, cw / 2f - 58f, 2f, 116f, m.iconKey, Mathf.Min(6, PokedexTable.RarityRank(m.rarity) + 1), "icon_chongwu");
                if (on) Brackets(c, cw / 2f - 62f, -1f, 124f, 122f, 30f, 6f, Cyan);
                Txt(c, 0f, 120f, cw, 28f, $"Lv.{m.level} {m.name}", 18, on ? Cyan : White, TextAnchor.MiddleCenter, true, 11);
                Txt(c, 0f, 146f, cw, 26f, MonStats.Power(m).ToString("N0"), 17, Gold, TextAnchor.MiddleCenter);
                Click(c, act);
            }
            Grid(s, 48f, 180f, lw - 28f, h - 80f, P.team.Count, 3, 180f, 10f, (c, i, cw) => Cell(c, cw, P.team[i], i == ts, () => { _picked["wt"] = i == ts ? -1 : i; Reopen(); }));
            float x = lw + 50f, w = W - x - 30f;
            Glass(s, x, 116f, w, h);
            Txt(s, x + 20f, 126f, w - 40f, 44f, $"Stored  {P.storage.Count}/{P.storageCap}", 28, Cyan, TextAnchor.MiddleCenter);
            if (P.storage.Count == 0) Txt(s, x + 40f, 300f, w - 80f, 120f, "Nothing stored yet. Catch Pokémon in Safari or Myst and they come here.", 25, Soft, TextAnchor.MiddleCenter, false);
            Grid(s, x + 18f, 180f, w - 28f, h - 80f, P.storage.Count, Mathf.Max(4, Mathf.FloorToInt((w - 30f) / 160f)), 180f, 10f, (c, i, cw) => Cell(c, cw, P.storage[i], i == ss, () => { _picked["ws"] = i == ss ? -1 : i; Reopen(); }));
            var tm = ts >= 0 && ts < P.team.Count ? P.team[ts] : null;
            var sm = ss >= 0 && ss < P.storage.Count ? P.storage[ss] : null;
            void Clean(string msg) { _picked.Remove("wt"); _picked.Remove("ws"); _picked["mon"] = 0; Done(msg); }
            float y = H - 112f, bw = Mathf.Min(300f, (W - 120f) / 5f);
            (string t, Look l, Action act)[] bs =
            {
                (tm != null && sm != null ? "Swap" : sm != null ? "To team" : "To warehouse", tm != null || sm != null ? Look.Yellow : Look.Dark, () =>
                {
                    if (tm == null && sm == null) { _hud.ShowToastMsg("Choose a Pokémon first."); return; }
                    if (sm != null && P.team.Exists(m => m != tm && m.petId == sm.petId)) { _hud.ShowToastMsg("This species is already in the team."); return; }
                    if (tm != null && sm != null) { P.team[ts] = sm; P.storage[ss] = tm; Clean($"{sm.name} joined the team."); return; }
                    if (sm != null)
                    {
                        if (P.team.Count >= 6) { _hud.ShowToastMsg("The team is full. Also choose who leaves."); return; }
                        P.team.Add(sm); P.storage.RemoveAt(ss); Clean($"{sm.name} joined the team."); return;
                    }
                    if (P.team.Count <= 1) { _hud.ShowToastMsg("At least one Pokémon must stay in the team."); return; }
                    if (P.storage.Count >= P.storageCap) { _hud.ShowToastMsg("The warehouse is full."); return; }
                    P.team.RemoveAt(ts); P.storage.Add(tm); Clean($"{tm.name} is stored.");
                }),
                (_picked.TryGetValue("wr", out int sure) && sure == 1 ? "Really release?" : "Release", sm != null ? Look.Red : Look.Dark, () =>
                {
                    if (sm == null) { _hud.ShowToastMsg("Choose a stored Pokémon."); return; }
                    if (sure != 1) { _picked["wr"] = 1; Reopen(); return; }
                    int shards = 2 + PokedexTable.RarityRank(sm.rarity) * 3;
                    P.storage.RemoveAt(ss);
                    P.universalShards += shards;
                    _picked.Remove("wr");
                    Clean($"{sm.name} returned to the wild. +{shards} Universal Shards.");
                }),
                ("+10 places · 100 Dia", Look.Cyan, () => { if (!PayDiamonds(100)) return; P.storageCap += 10; Done("The warehouse grew by 10 places."); }),
                ("Catch more", Look.Cyan, () => _hud.OpenFeatureWindow("Mode:10002"))
            };
            for (int i = 0; i < bs.Length; i++) Btn(s, W / 2f - bs.Length * (bw + 12f) / 2f + i * (bw + 12f), y, bw, 80f, bs[i].t, bs[i].l, bs[i].act, 24);
        }

        #endregion

        #region Guild hall

        private void GuildHall()
        {
            var s = FullScreen(Art("3712589288"), new Color(0.70f, 0.74f, 0.82f));
            MetalBar(s, "GUILD HALL", "Đại Sảnh Công Hội");
            int fund = GameProgress.Total("fund"), lv = 1 + fund / 1000, given = GameProgress.Today("donate");
            Plate(s, W / 2f - 420f, 106f, 840f, 84f, new Color(0f, 0.08f, 0.16f, 0.85f), new Color(0f, 0.08f, 0.16f, 0.85f), 0f, 0f, 40f, 40f);
            Txt(s, W / 2f - 380f, 108f, 760f, 44f, $"{(string.IsNullOrEmpty(P.guildName) ? "Guild" : P.guildName)}   Hall Lv.<color=#FFD94D>{lv}</color>", 30, White, TextAnchor.MiddleCenter);
            Bar(s, W / 2f - 300f, 156f, 600f, 20f, fund % 1000 / 1000f, Gold, new Color(0f, 0.04f, 0.08f));
            float cw = (W - 140f) / 3f, ch = H - 250f;
            string[] head = { "Donation", "Statue", "Wages" }, icon = { "icon_jinbi", "icon_guanjunlianmeng", "icon_dalibao" };
            for (int i = 0; i < 3; i++)
            {
                float x = 40f + i * (cw + 30f);
                Glass(s, x, 214f, cw, ch);
                Notch(s, x + cw / 2f, 214f, 300f, head[i], new[] { "Quyên góp", "Tượng", "Lương" }[i]);
                Medallion(s, x + cw / 2f - 95f, 300f, 190f, _hud.GetSprite(icon[i]) ?? Pic(icon[i]), new Color(0.04f, 0.16f, 0.28f), Gold);
            }
            float by = 214f + ch, bw = cw - 80f;
            (string t, int gold, int dia, int pts)[] give = { ("10,000 Gold", 10000, 0, 50), ("50,000 Gold", 50000, 0, 180), ("50 Diamonds", 0, 50, 300) };
            Txt(s, 60f, 506f, cw - 40f, 40f, $"Donations today {given}/5", 24, Soft, TextAnchor.MiddleCenter);
            for (int i = 0; i < 3; i++)
            {
                var g = give[i];
                Btn(s, 80f, by - 260f + i * 80f, bw, 68f, $"{g.t}  →  {g.pts} Guild Coins", g.dia > 0 ? Look.Yellow : Look.Cyan, () =>
                {
                    if (given >= 5) { _hud.ShowToastMsg("Five donations a day are enough."); return; }
                    if (g.dia > 0 ? !PayDiamonds(g.dia) : !PayGold(g.gold)) return;
                    GameProgress.Count("donate");
                    GameProgress.Count("fund", g.pts);
                    P.guildCoins += g.pts;
                    Done($"Thank you! +{g.pts} Guild Coins.");
                }, 21);
            }
            float x2 = 40f + cw + 30f, x3 = x2 + cw + 30f;
            bool lit = GameProgress.Today("statue") > 0, paid = P.claimedKeys.Contains("Day_wage");
            Txt(s, x2 + 40f, 510f, cw - 80f, 130f, $"Lights lit so far: {GameProgress.Total("statue")}\nEvery light gives 300 trainer EXP and 20 stamina.", 23, White, TextAnchor.UpperCenter, false);
            Btn(s, x2 + 40f, by - 100f, bw, 78f, lit ? "Lit today" : "Light the statue", lit ? Look.Dark : Look.Yellow, () =>
            {
                if (lit) { _hud.ShowToastMsg("The statue already shines today."); return; }
                GameProgress.Count("statue");
                GameProgress.GainExp(300);
                P.stamina += 20;
                Done("The statue shines! +300 EXP and +20 stamina.");
            }, 27);
            int wage = 5000 + lv * 3000;
            Txt(s, x3 + 40f, 510f, cw - 80f, 130f, $"{wage:N0} Gold and {10 + lv * 2} Diamonds a day. A higher hall pays more.", 23, White, TextAnchor.UpperCenter, false);
            Btn(s, x3 + 40f, by - 100f, bw, 78f, paid ? "Collected" : "Collect", paid ? Look.Dark : Look.Yellow, () =>
            {
                if (paid) { _hud.ShowToastMsg("Come back tomorrow."); return; }
                P.claimedKeys.Add("Day_wage");
                P.gold += wage;
                P.diamonds += 10 + lv * 2;
                Done($"+{wage:N0} Gold and +{10 + lv * 2} Diamonds.");
            }, 27);
        }

        #endregion

        #region Bond and effort pages of the Pokémon screen

        private static readonly (string name, int pts, int gold)[] Foods = { ("Oran Berry", 10, 500), ("Pecha Berry", 20, 900), ("Sitrus Berry", 40, 1600), ("Poké Puff", 150, 5000), ("Rare Cake", 600, 18000) };

        private void BondPage(RectTransform p, float w, float h, float top, OwnedMonsterSlot mon)
        {
            int lv = MonStats.BondLevel(mon);
            Medallion(p, w / 2f - 90f, top, 180f, Pic("icon_jibanzhi", "icon_haoyou"), new Color(0.40f, 0.08f, 0.20f), new Color(1f, 0.55f, 0.70f));
            Txt(p, w / 2f - 90f, top, 180f, 180f, lv.ToString(), 70, White, TextAnchor.MiddleCenter);
            Bar(p, 50f, top + 196f, w - 100f, 26f, lv >= 90 ? 1f : mon.intimacy % 100 / 100f, new Color(1f, 0.50f, 0.68f), new Color(0.10f, 0.02f, 0.06f));
            Txt(p, 50f, top + 194f, w - 100f, 30f, lv >= 90 ? "Best friends" : $"{mon.intimacy % 100} / 100", 20, White, TextAnchor.MiddleCenter);
            Txt(p, 30f, top + 230f, w - 60f, 40f, $"Bond Lv.{lv}: all stats <color=#58FF88>+{lv * 0.2f:F1}%</color>", 24, White, TextAnchor.MiddleCenter);
            float rh = Mathf.Min(104f, (h - top - 300f) / Foods.Length);
            for (int i = 0; i < Foods.Length; i++)
            {
                var f = Foods[i];
                float y = top + 284f + i * rh;
                Plate(p, 22f, y, w - 44f, rh - 8f, new Color(0f, 0.10f, 0.16f, 0.8f), new Color(0f, 0.10f, 0.16f, 0.8f));
                Txt(p, 40f, y, w - 330f, rh - 8f, $"{f.name}  <size=19><color=#FF9CC0>+{f.pts}</color></size>", 25, White);
                Price(p, w - 330f, y + (rh - 48f) / 2f, 130f, 40f, "icon_jinbi", f.gold.ToString("N0"), 21, P.gold >= f.gold ? White : new Color(1f, 0.5f, 0.45f));
                Btn(p, w - 180f, y + (rh - 66f) / 2f, 146f, 58f, "Feed", Look.Yellow, () =>
                {
                    if (lv >= 90) { _hud.ShowToastMsg($"{mon.name} could not like you more."); return; }
                    if (!PayGold(f.gold)) return;
                    mon.intimacy += f.pts;
                    GameProgress.Count("feed");
                    Done($"{mon.name} loves it! Bond +{f.pts}.");
                }, 24);
            }
        }

        private void EffortPage(RectTransform p, float w, float h, float top, OwnedMonsterSlot mon)
        {
            Txt(p, 30f, top - 4f, w - 60f, 34f, "Values change by chance. Lock the ones you want to keep.", 18, Soft, TextAnchor.MiddleCenter, false);
            int locks = 0;
            for (int i = 0; i < 6; i++) if (mon.effortLock[i]) locks++;
            for (int i = 0; i < 6; i++)
            {
                int q = i;
                float y = top + 34f + i * 50f;
                Plate(p, 22f, y, w - 44f, 44f, new Color(0f, 0.10f, 0.16f, 0.8f), new Color(0f, 0.10f, 0.16f, 0.8f));
                Txt(p, 36f, y, 110f, 44f, MonStats.Names[i], 21, White);
                Bar(p, 146f, y + 11f, w - 390f, 22f, mon.effort[i] / 100f, Color.Lerp(new Color(1f, 0.5f, 0.3f), Lime, mon.effort[i] / 100f), new Color(0f, 0.04f, 0.08f));
                Txt(p, w - 236f, y, 110f, 44f, $"{mon.effort[i]}/100", 20, Gold, TextAnchor.MiddleCenter);
                Btn(p, w - 120f, y + 3f, 90f, 38f, mon.effortLock[i] ? "Locked" : "Lock", mon.effortLock[i] ? Look.Orange : Look.Dark, () =>
                {
                    if (!mon.effortLock[q] && locks >= 5) { _hud.ShowToastMsg("One value must stay open."); return; }
                    mon.effortLock[q] = !mon.effortLock[q];
                    GameProgress.MarkDirty();
                    Reopen();
                }, 18);
            }
            int cost = 2000 + locks * 1500;
            void Train(int times)
            {
                int done = 0, sum = 0;
                for (; done < times; done++)
                {
                    if (P.gold < cost) break;
                    P.gold -= cost;
                    for (int i = 0; i < 6; i++)
                    {
                        if (mon.effortLock[i]) continue;
                        int d = UnityEngine.Random.Range(-2, 5), was = mon.effort[i];
                        mon.effort[i] = Mathf.Clamp(was + d, 0, 100);
                        sum += mon.effort[i] - was;
                    }
                }
                if (done == 0) { _hud.ShowToastMsg($"Need {cost:N0} Gold."); return; }
                Done($"Trained {done}x: total {(sum >= 0 ? "+" : "")}{sum}.");
            }
            float by = top + 342f;
            Btn(p, 30f, by, (w - 80f) / 2f, 60f, $"Train · {cost:N0}", Look.Cyan, () => Train(1), 22);
            Btn(p, 50f + (w - 80f) / 2f, by, (w - 80f) / 2f, 60f, $"Train x10 · {cost * 10:N0}", Look.Yellow, () => Train(10), 22);
            var list = AuthenticGameDataManager.Menu.cultivations;
            Grid(p, 22f, by + 74f, w - 34f, h - by - 94f, list?.Length ?? 0, 4, 128f, 8f, (c, i, cw) => TrainCard(c, cw, 128f, list[i], mon));
        }

        /// <summary>Where each kind of training is really done.</summary>
        private void OpenTraining(string sub)
        {
            switch (sub)
            {
                case "Mount": _hud.OpenFeatureWindow("Mount"); break;
                case "Book": _hud.OpenFeatureWindow("Pokedex"); break;
                case "Medal": case "Medals": _hud.OpenFeatureWindow("Medal"); break;
                case "Gym Skill": _hud.OpenFeatureWindow("Medal", 1); break;
                case "Pokémon Evolution": case "Evolve": case "Fusion": _hud.OpenFeatureWindow("Evolution"); break;
                case "Friendship": case "Pokémon Assist": _hud.OpenFeatureWindow("Monster", 4); break;
                case "Skill": case "Passive": _hud.OpenFeatureWindow("Monster", 1); break;
                case "Gear": case "Z Bracelet": _hud.OpenFeatureWindow("Accessory"); break;
                case "Title": _hud.OpenFeatureWindow("Title"); break;
                case "Technology": case "Talent": _hud.OpenFeatureWindow("Talent"); break;
                case "Biography": case "Trainer Path": _hud.OpenFeatureWindow("Achievement"); break;
                case "Wishing Star": _hud.OpenFeatureWindow("Enhance"); break;
                default: _hud.OpenFeatureWindow("Monster", 3); break;
            }
        }

        #endregion

        #region Evolution into another species

        private void EvolveBox(RectTransform p, float y, float w, float h, OwnedMonsterSlot mon)
        {
            var next = PokedexTable.EvolvesInto(mon.name);
            Plate(p, 22f, y, w - 44f, 40f, new Color(0.14f, 0.50f, 0.80f), new Color(0.06f, 0.28f, 0.55f), 0f, 0f, 24f, 0f);
            Txt(p, 40f, y, w - 90f, 40f, "Next form  <size=18>Tiến Hoá</size>", 23, White);
            if (next.Count == 0) { Txt(p, 40f, y + 50f, w - 80f, h - 60f, $"{mon.name} is already in its last form.", 23, Soft, TextAnchor.MiddleCenter, false); return; }
            Grid(p, 22f, y + 48f, w - 34f, h - 56f, next.Count, 1, 142f, 8f, (c, i, cw) =>
            {
                var m = next[i];
                int rank = PokedexTable.RarityRank(m.rarity), lv = Mathf.Min(100, 16 + rank * 14), bond = rank >= 4 ? 5 + rank * 2 : 0;
                bool mega = m.rarity == "Mega" || m.name.Contains("Mega ");
                int stones = P.bagCounts.TryGetValue("70026", out int n) ? n : 0;
                bool a = mon.level >= lv, b = MonStats.BondLevel(mon) >= bond, d = !mega || stones > 0;
                Plate(c, 0f, 0f, cw, 142f, new Color(0f, 0.12f, 0.20f, 0.9f), new Color(0f, 0.07f, 0.13f, 0.9f));
                Slot(c, 10f, 14f, 112f, AuthenticGameDataManager.GetPetSkillSet(m.petId)?.iconKey, Mathf.Min(6, rank + 1), "icon_chongwu");
                Txt(c, 134f, 8f, cw - 300f, 38f, $"{m.name}  <size=18><color=#FFD94D>{m.rarity}</color></size>", 24, White, TextAnchor.MiddleLeft, true, 13);
                string Mark(bool ok, string t) => $"<color={(ok ? "#58FF88" : "#FF8A80")}>{t}</color>";
                Txt(c, 134f, 46f, cw - 300f, 90f, Mark(a, "Level " + lv) + (bond > 0 ? "\n" + Mark(b, "Bond Lv." + bond) : "") + (mega ? "\n" + Mark(d, "Mega Evolve Stone 1") : ""), 20, White, TextAnchor.UpperLeft, false);
                Btn(c, cw - 160f, 40f, 148f, 64f, "Evolve", a && b && d ? Look.Yellow : Look.Dark, () =>
                {
                    if (!a || !b || !d) { _hud.ShowToastMsg("Not all conditions are met yet."); return; }
                    if (P.team.Exists(q => q != mon && q.petId == m.petId)) { _hud.ShowToastMsg($"{m.name} is already in your team."); return; }
                    if (!PayGold(20000)) return;
                    if (mega) P.bagCounts["70026"] = stones - 1;
                    string old = mon.name;
                    var f = PokedexTable.Make(m, mon.level, mon.stars);
                    mon.petId = f.petId; mon.name = f.name; mon.rarity = f.rarity; mon.iconKey = f.iconKey;
                    mon.baseHp = f.baseHp; mon.baseAtk = f.baseAtk; mon.baseDef = f.baseDef; mon.baseSpatk = f.baseSpatk; mon.baseSpdef = f.baseSpdef; mon.baseSpd = f.baseSpd;
                    P.ownedPetIds.Add(m.petId);
                    GameProgress.Count("evolve");
                    Done($"{old} evolved into {m.name}!");
                }, 24);
                Txt(c, cw - 160f, 104f, 148f, 30f, "20,000 Gold", 17, Soft, TextAnchor.MiddleCenter);
            });
        }

        #endregion

        #region From a goal to its place

        private void GoFor(string key)
        {
            if (key.StartsWith("mode:"))
            {
                var a = Array.Find(AuthenticGameDataManager.Menu.actions, x => x.name == key.Substring(5));
                if (a != null) OpenMode(a);
                return;
            }
            string open =
                key == "mount" || key == "mountlv" ? "Mount" : key == "starup" || key == "evolve" ? "Evolution" : key == "safari" ? "Mode:10002" : key == "title" ? "Title" : key == "friend" || key == "vit" ? "Friends" :
                key == "arena" ? "Mode:10010" : key == "duel" ? "Mode:10008" : key == "cat" ? "LuckyCat" : key == "gymwin" ? "Mode:10016" : key == "accessory" ? "Accessory" : key == "capsule" ? "Capsule" :
                key == "tower" ? "Mode:10020" : key == "teamdungeon" ? "Mode:10026" : key == "statue" ? "GuildHall" : key == "fish" ? "Fishing" : key == "expedition" ? "Mode:10018" : key == "signin" ? "CheckIn" : "";
            if (key == "gymskill") _hud.OpenFeatureWindow("Medal", 1);
            else if (key == "skillup") _hud.OpenFeatureWindow("Monster", 1);
            else if (open != "") _hud.OpenFeatureWindow(open);
            else _hud.OpenFeatureWindow("Adventure");
        }

        private void GoQuest(StoryQuestDto q)
        {
            var g = QuestGoals.Parse(q);
            if (g.kind == "talk")
            {
                foreach (var n in AuthenticGameDataManager.StoryQuests.npcs)
                    if (n != null && string.Equals(n.name, g.arg, StringComparison.OrdinalIgnoreCase)) { StoryNpcDialogueUI.Instance?.OpenNpcDialogue(n.id, "", n.name); break; }
                // Someone who has no place on the maps is reached by phone
                GameProgress.Count("talk:" + g.arg);
                Done($"You talked with {g.arg}.");
                return;
            }
            if (g.kind == "fight")
            {
                if (g.arg == "Santalune Gym") { _hud.OpenFeatureWindow("Mode:10016"); return; }
                int seed = 0;
                foreach (char c in g.arg) seed = seed * 31 + c & 0xFFFF;
                var foe = Encounters.Rival(seed, 22000 + Mathf.Max(1, q.chapterNum) * 9000);
                foe.name = g.arg;
                Fight(Encounters.Duel(foe, q.questName, 1), e =>
                {
                    if (!e.win) return new Loot { gold = 1000 };
                    GameProgress.Count("beat:" + g.arg);
                    return new Loot { gold = 6000, exp = 120, monExp = 260, note = "Quest goal reached" };
                });
                return;
            }
            if (g.kind == "stage")
            {
                var chs = AuthenticGameDataManager.StoryQuests.chapters;
                var ch = Array.Find(chs, x => x.id == g.a);
                int tab = ch != null && ch.chapterNum > 14 ? 1 : 0, at = 0;
                foreach (var c in chs) if (c != null && c.chapterNum <= 14 == (tab == 0) && c.chapterNum < (ch?.chapterNum ?? 0)) at++;
                _jump = (tab, at, g.a, g.b - 1);
                _hud.OpenFeatureWindow("Adventure", tab);
                return;
            }
            GoFor(g.arg);
        }
        private (int tab, int at, int chapter, int stage)? _jump;

        private static string GoalKey(AchievementDto a)
        {
            switch (a.subClass)
            {
                case "Love Comes": case "Friendship": case "Intimate": case "Real Friend": return "bond";
                case "Fusion": case "Fusion Master": return "starup";
                case "Raise Mount": return "mountlv";
                case "Monster League": case "Fated Enemy": return "duel";
                case "Sign-in": return "signin";
                case "World BOSS": return "mode:World BOSS";
                case "Monster Riot": return "mode:Riot";
                case "Gym Challenge": return "gymwin";
                case "Explore": return "expedition";
                case "Gym Skill": return "gymskill";
                case "Ancient Relic": return "mode:Ancient Relic";
                case "Friends number": case "Friends VIT": return "friend";
                case "Servers EXVS Rank": return "mode:Cross Servers EXVS";
                case "Normal fish": case "Fine fish": case "Unusual fish": case "Rare fish": case "Fishing level": return "fish";
                case "Book Master": case "Biography": case "Flash Monster": return "safari";
                default: return "stage";
            }
        }

        #endregion
    }
}
