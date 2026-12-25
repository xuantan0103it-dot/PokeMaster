using System;
using System.Collections.Generic;
using PokeMaster.Battle;
using PokeMaster.Data;
using PokeMaster.Network;
using UnityEngine;
using UnityEngine.UI;

namespace PokeMaster.UI
{
    /// <summary>
    /// Shard window: a panel with the values the Pokémon would arrive with, six large cards with their shards, and the
    /// "new monster" scene after a summon. Missing shards are paid with ten Universal Shards each.
    /// </summary>
    public partial class AuthenticFeatureWindowBuilder
    {
        private const int UniversalPerShard = 10;

        private class ShardMon
        {
            public StickerShardItemDto item;
            public PokedexMon pet;
            public int Need => item.needShards > 0 ? item.needShards : 100;
            public int Limit => pet.hp + pet.patk + pet.pdef + pet.spatk + pet.spdef + pet.speed;
        }

        private class ShardRoll
        {
            public float[] share = new float[6];
            public int total;
            public NatureDto nature;
            public ProFamilyDto pro;
        }

        private static List<ShardMon> _shardMons;
        private OwnedMonsterSlot _summoned;
        private int _shardFocus;

        private static List<ShardMon> ShardMons
        {
            get
            {
                if (_shardMons != null) return _shardMons;
                _shardMons = new List<ShardMon>();
                foreach (var it in AuthenticGameDataManager.Stickers.items)
                {
                    var pet = it == null ? null : PokedexTable.Find(it.shortName) ?? (it.name != null && it.name.EndsWith(" Shard") ? PokedexTable.Find(it.name.Substring(0, it.name.Length - 6)) : null);
                    if (pet != null && !_shardMons.Exists(x => x.pet == pet)) _shardMons.Add(new ShardMon { item = it, pet = pet });
                }
                return _shardMons;
            }
        }

        private static int BagOf(string uid) => P.bagCounts.TryGetValue(uid, out int n) ? n : 0;

        /// <summary>Shards of one Pokémon wherever they are kept: the bag, the sticker book and the place older saves used.</summary>
        private static int ShardsOf(ShardMon m) => BagOf(m.item.id.ToString()) + (P.stickerCounts.TryGetValue(m.item.id, out int n) ? n : 0) + BagOf("shard_" + m.pet.petId);

        private static void SpendShards(ShardMon m, int num)
        {
            foreach (string uid in new[] { m.item.id.ToString(), "shard_" + m.pet.petId })
            {
                int take = Mathf.Min(num, BagOf(uid));
                if (take <= 0) continue;
                P.bagCounts[uid] = BagOf(uid) - take;
                num -= take;
            }
            if (num > 0 && P.stickerCounts.TryGetValue(m.item.id, out int have)) P.stickerCounts[m.item.id] = Mathf.Max(0, have - num);
        }

        private static int UniversalCost(ShardMon m) => Mathf.Max(0, m.Need - ShardsOf(m)) * UniversalPerShard;
        private static bool CanSummon(ShardMon m) => UniversalCost(m) <= P.universalShards;

        /// <summary>Values, personality and attribute of today; they change at 5:00 and with every reset.</summary>
        private static ShardRoll RollOf(ShardMon m)
        {
            int day = (int)(DateTime.Now.AddHours(-5) - new DateTime(2020, 1, 1)).TotalDays;
            var r = new System.Random(unchecked(m.pet.petId * 31 + day * 7919 + GameProgress.Total("shardreset:" + m.pet.petId) * 104729));
            var s = new ShardRoll();
            int[] b = BaseOf(m.pet);
            for (int i = 0; i < 6; i++)
            {
                s.share[i] = 0.2f + (float)r.NextDouble() * 0.6f;
                s.total += Mathf.RoundToInt(b[i] * s.share[i]);
            }
            var nat = AuthenticGameDataManager.SkillsPro.natures;
            var pro = AuthenticGameDataManager.SkillsPro.proFamilies;
            if (nat != null && nat.Length > 0) s.nature = nat[r.Next(nat.Length)];
            if (pro != null && pro.Length > 0) s.pro = pro[r.Next(pro.Length)];
            return s;
        }

        private static int[] BaseOf(PokedexMon p) => new[] { p.hp, p.patk, p.pdef, p.spatk, p.spdef, p.speed };

        /// <summary>The Pokémon as it would arrive. Its values move every base stat by up to a tenth.</summary>
        private static OwnedMonsterSlot Arrival(ShardMon m)
        {
            var o = PokedexTable.Make(m.pet, Mathf.Max(5, P.level - 5), 0);
            var r = RollOf(m);
            int By(int v, int i) => Mathf.Max(1, Mathf.RoundToInt(v * (0.9f + 0.2f * r.share[i])));
            o.baseHp = By(o.baseHp, 0);
            o.baseAtk = By(o.baseAtk, 1);
            o.baseDef = By(o.baseDef, 2);
            o.baseSpatk = By(o.baseSpatk, 3);
            o.baseSpdef = By(o.baseSpdef, 4);
            o.baseSpd = By(o.baseSpd, 5);
            if (r.nature != null) o.natureId = r.nature.id;
            if (r.pro != null) { o.proFamilyId = r.pro.id; o.proRank = 1; }
            return o;
        }

        private int Mark(string key) => _picked.TryGetValue(key, out int v) ? v : 0;

        private void SetMark(string key, int v)
        {
            foreach (string k in new[] { "tip", "ways", "ask", "menu" }) _picked.Remove(k);
            Pick(key, v);
        }

        private static string ElementName(string e)
        {
            switch (e)
            {
                case "ESuperPower": return "Psychic";
                case "EOverground": return "Ground";
                case "EFight": return "Fighting";
                case "EFly": return "Flying";
                case "EInsect": return "Bug";
                case "EEvil": return "Dark";
                case "ESprite": return "Fairy";
                default: return string.IsNullOrEmpty(e) ? "" : e.Substring(1);
            }
        }

        private static readonly string[] ShardElements =
        {
            "", "ENormal", "EFire", "EWater", "EGrass", "EElectric", "EIce", "EFight", "EPoison", "EOverground", "EFly", "ESuperPower", "EInsect", "ERock", "EGhost", "EDragon", "EEvil", "ESteel", "ESprite"
        };

        private static Color ElementTone(string e) => Color.Lerp(ToneOf(e), new Color(0.12f, 0.10f, 0.22f), 0.22f);

        private static Sprite UniversalIcon => AuthenticGameDataManager.GetSprite("Giai_Ma_Sticker_Manh/Manh_Thuong_Pokemon/80116_Poke_Shard.png");

        private void ShardWindow()
        {
            if (_summoned != null) { NewMonster(_summoned); return; }
            var s = FullScreen(null, White);
            Flat(s, 0f, 0f, W, H, new Color(0.015f, 0.05f, 0.07f));
            // Quiet circuit pattern behind everything
            for (int i = 0; i < 9; i++)
            {
                float y = 130f + i * (H - 180f) / 8f, x = W * (0.42f + 0.05f * (i * 37 % 7));
                var c = new Color(0.10f, 0.55f, 0.55f, 0.10f);
                Line(s, 0f, y, x, y, 2f, c);
                Line(s, x, y, x + 60f, y - 60f, 2f, c);
                Line(s, x + 60f, y - 60f, W, y - 60f, 2f, c);
            }

            // Header: universal shards, title between two light strokes, element filter
            Cutout(s, 24f, 20f, 250f, 60f, new Color(0.04f, 0.14f, 0.17f), new Color(0.02f, 0.08f, 0.10f), new Color(0.35f, 0.88f, 0.88f), 2f, 14f, 14f);
            Img(s, 34f, 24f, 52f, 52f, UniversalIcon, null, true);
            Txt(s, 96f, 20f, 160f, 60f, P.universalShards.ToString("N0"), 30, White);
            Txt(s, W / 2f - 260f, 8f, 520f, 78f, "Shard  <size=24><color=#9FF3FF>Mảnh</color></size>", 46, new Color(0.62f, 0.98f, 1f), TextAnchor.MiddleCenter);
            Plate(s, W / 2f - 420f, 42f, 190f, 8f, new Color(0.45f, 1f, 1f, 0.9f), new Color(0.20f, 0.70f, 0.75f, 0.2f), 60f, 0f, 0f, 0f);
            Plate(s, W / 2f + 230f, 42f, 190f, 8f, new Color(0.45f, 1f, 1f, 0.9f), new Color(0.20f, 0.70f, 0.75f, 0.2f), 0f, 60f, 0f, 0f);
            CloseMetal(s, W - 104f, 12f);

            string el = ShardElements[Mathf.Clamp(Mark("el"), 0, ShardElements.Length - 1)];
            var list = new List<ShardMon>();
            foreach (var m in ShardMons)
                if (el == "" || (m.pet.elements != null && Array.IndexOf(m.pet.elements, el) >= 0)) list.Add(m);
            // Ready ones first, then those already begun, then by rarity
            var rank = new Dictionary<ShardMon, float>();
            foreach (var m in list)
            {
                int own = ShardsOf(m);
                rank[m] = (own >= m.Need ? 1000f : own > 0 && CanSummon(m) ? 600f : 0f) + 300f * Mathf.Min(1f, own / (float)m.Need) + PokedexTable.RarityRank(m.pet.rarity) + (m.item.category == "manh_thuong" ? 8f : 0f);
            }
            list.Sort((a, b) => rank[a] != rank[b] ? rank[b].CompareTo(rank[a]) : a.item.id.CompareTo(b.item.id));

            if (_shardFocus != 0)
            {
                int at = list.FindIndex(m => m.pet.petId == _shardFocus);
                if (at >= 0) { _picked["sel"] = _shardFocus; _picked["page"] = at / 6; }
                _shardFocus = 0;
            }
            int pages = Mathf.Max(1, (list.Count + 5) / 6), page = Mathf.Clamp(Mark("page"), 0, pages - 1);
            var sel = list.Find(m => m.pet.petId == Mark("sel")) ?? (list.Count > page * 6 ? list[page * 6] : null);

            float px = Mathf.Max(36f, W * 0.05f), top = 104f, ph = H - top - 66f, pw = 480f;
            if (sel != null) ShardPanel(s, px, top, pw, ph, sel);

            // Six cards
            float gx = px + pw + 44f, gw = W - gx - 44f, rowH = ph / 2f, cardH = rowH - 88f, cardW = Mathf.Min((gw - 60f) / 3f, cardH * 0.84f), gap = (gw - 3f * cardW) / 2f;
            gap = Mathf.Min(gap, 80f);
            float left = gx + (gw - 3f * cardW - 2f * gap) / 2f;
            for (int i = 0; i < 6 && page * 6 + i < list.Count; i++)
                ShardCard(s, left + i % 3 * (cardW + gap), top + i / 3 * rowH, cardW, cardH, list[page * 6 + i], sel);
            if (list.Count == 0) Txt(s, gx, H / 2f - 40f, gw, 80f, "No Pokémon of this element here.", 27, Soft, TextAnchor.MiddleCenter);

            // Tapped skill, explained above the cards
            int tip = Mark("tip") - 1;
            var known = sel == null ? null : AuthenticGameDataManager.GetPetSkillSet(sel.pet.petId)?.moves;
            if (tip >= 0 && known != null && tip < known.Length) SkillTip(s, px + 200f, H - 350f, known[tip]);

            // Footer
            Txt(s, px, H - 58f, W - px - 480f, 44f, "Particular value, personality and attribute are refreshed at daily 5:00AM", 23, White);
            Btn(s, W - 440f, H - 62f, 110f, 52f, "‹", page > 0 ? Look.Cyan : Look.Dark, () => { if (page > 0) { _picked.Remove("sel"); SetMark("page", page - 1); } }, 36);
            Txt(s, W - 326f, H - 62f, 170f, 52f, $"{page + 1} / {pages}", 26, White, TextAnchor.MiddleCenter);
            Btn(s, W - 152f, H - 62f, 110f, 52f, "›", page < pages - 1 ? Look.Cyan : Look.Dark, () => { if (page < pages - 1) { _picked.Remove("sel"); SetMark("page", page + 1); } }, 36);

            var f = Cutout(s, W - 400f, 22f, 270f, 56f, new Color(0.06f, 0.24f, 0.30f), new Color(0.03f, 0.14f, 0.19f), new Color(0.35f, 0.88f, 0.88f), 2f, 12f, 12f);
            Txt(f, 18f, 0f, 200f, 56f, el == "" ? "All elements" : ElementName(el), 24, White);
            Txt(f, 214f, 0f, 44f, 56f, "▼", 24, new Color(0.45f, 0.95f, 0.95f), TextAnchor.MiddleCenter);
            Click(f, () => SetMark("menu", 1 - Mark("menu")));

            if (Mark("menu") == 1) ElementMenu(s);
            else if (sel != null && Mark("ways") == 1) ShardWays(sel);
            else if (sel != null && Mark("ask") == 1) ShardAsk(sel);
        }

        private void ElementMenu(RectTransform s)
        {
            const float cw = 164f, ch = 54f;
            var m = Edged(s, W - 4f * cw - 90f, 88f, 4f * cw + 50f, 5f * (ch + 8f) + 30f, new Color(0.03f, 0.13f, 0.18f, 0.98f), new Color(0.35f, 0.88f, 0.88f), 2f);
            Block(Box(m, 0f, 0f, 4f * cw + 46f, 5f * (ch + 8f) + 26f, "Stop"));
            for (int i = 0; i < ShardElements.Length; i++)
            {
                int at = i;
                string e = ShardElements[i];
                var b = Box(m, 14f + i % 4 * (cw + 6f), 14f + i / 4 * (ch + 8f), cw, ch, "Element");
                FeatureWindowStyle.Fill(b.gameObject, i == Mark("el") ? new Color(0.86f, 0.56f, 0.10f) : e == "" ? new Color(0.16f, 0.34f, 0.40f) : ElementTone(e)).pixelsPerUnitMultiplier = 1.6f;
                Txt(b, 6f, 0f, cw - 12f, ch, e == "" ? "All" : ElementName(e), 23, White, TextAnchor.MiddleCenter);
                Click(b, () => { _picked.Remove("sel"); _picked.Remove("page"); SetMark("el", at); });
            }
        }

        private void Heading(Transform p, float y, float w, string text)
        {
            Plate(p, 4f, y, w - 8f, 36f, new Color(0.52f, 0.44f, 0.10f, 0.55f), new Color(0.40f, 0.34f, 0.08f, 0.15f));
            Txt(p, 22f, y, w - 40f, 36f, text, 25, new Color(1f, 0.96f, 0.80f));
        }

        private void ShardPanel(Transform s, float x, float y, float w, float h, ShardMon m)
        {
            var p = Cutout(s, x, y, w, h, new Color(0.04f, 0.24f, 0.36f, 0.97f), new Color(0.02f, 0.11f, 0.20f, 0.97f), new Color(0.32f, 0.86f, 0.98f), 3f, 24f, 24f);
            var roll = RollOf(m);
            var mon = Arrival(m);
            float air = Mathf.Max(0f, h - 826f) / 5f, at = 6f;
            Txt(p, 20f, at, w - 40f, 50f, m.pet.name, 32, White, TextAnchor.MiddleCenter);
            at += 54f;
            Heading(p, at, w, "Total Particular Value");
            at += 42f;
            Panel(p, 22f, at, w - 44f, 38f, new Color(0.96f, 0.86f, 0.42f), 1.6f);
            Bar(p, 25f, at + 3f, w - 50f, 32f, roll.total / (float)m.Limit, new Color(0.93f, 0.74f, 0.22f), new Color(0.07f, 0.17f, 0.36f));
            Txt(p, 22f, at, w - 44f, 38f, $"{roll.total}/{m.Limit}", 25, White, TextAnchor.MiddleCenter);
            at += 42f + air;

            // Radar: what the species can reach in green, today's values in gold
            const float rh = 226f, rw = rh * 1.27f;
            Img(p, (w - rw) / 2f, at, rw, rh, Piece("GameData/Shard/shard_leidatu", 0f), null, true);
            int[] b = BaseOf(m.pet);
            for (int k = 0; k < 2; k++)
            {
                var g = Box(p, (w - rw) / 2f, at, rw, rh, "Radar").gameObject.AddComponent<PokedexRadarGraphic>();
                g.raycastTarget = false;
                if (k == 1)
                {
                    g.FillColor = new Color(0.95f, 0.80f, 0.30f, 0.75f);
                    g.CenterColor = new Color(1f, 0.92f, 0.55f, 0.85f);
                    g.OutlineColor = new Color(1f, 0.93f, 0.60f, 1f);
                }
                float V(int i) => Mathf.Clamp01(b[i] / 170f) * (k == 1 ? roll.share[i] : 1f);
                g.SetStatRatios(V(0), V(1), V(2), V(5), V(4), V(3));
            }
            at += rh - 34f;
            bool free = GameProgress.Today("shardresets") == 0;
            Btn(p, 16f, at, 132f, 58f, "Reset", Look.Yellow, () =>
            {
                if (!free && !PayDiamonds(20)) return;
                GameProgress.Count("shardresets");
                GameProgress.Count("shardreset:" + m.pet.petId);
                Done($"{m.pet.name}: new values, personality and attribute.");
            }, 25);
            Txt(p, 16f, at + 56f, 132f, 26f, free ? "Free today" : "20 Diamonds", 17, free ? Lime : Soft, TextAnchor.MiddleCenter);
            Txt(p, w - 170f, at + 2f, 116f, 28f, "Current", 20, new Color(1f, 0.88f, 0.42f), TextAnchor.MiddleRight);
            Flat(p, w - 46f, at + 7f, 20f, 18f, new Color(0.86f, 0.70f, 0.24f));
            Txt(p, w - 200f, at + 32f, 146f, 28f, "Upper Limit", 20, new Color(0.40f, 0.95f, 0.72f), TextAnchor.MiddleRight);
            Flat(p, w - 46f, at + 37f, 20f, 18f, new Color(0.12f, 0.62f, 0.46f));
            at += 84f;
            Txt(p, 22f, at, w - 44f, 34f, $"Personality  <color=#FFE98A>{roll.nature?.name}</color>   <size=20><color=#7CFFA0>{(roll.nature != null ? NatureNote(roll.nature) : "")}</color></size>", 23, White);
            at += 36f + air;

            Heading(p, at, w, "Skill");
            at += 42f;
            var moves = AuthenticGameDataManager.GetPetSkillSet(m.pet.petId)?.moves ?? new PetMoveSlotDto[0];
            float iz = (w - 44f - 4f * 10f) / 5f;
            for (int i = 0; i < Mathf.Min(5, moves.Length); i++)
            {
                int n = i;
                SkillIcon(p, 22f + i * (iz + 10f), at, iz, moves[i], () => SetMark("tip", Mark("tip") == n + 1 ? 0 : n + 1));
            }
            at += iz + 6f + air;

            Heading(p, at, w, "Attribute");
            at += 42f;
            if (roll.pro != null)
            {
                Img(p, 22f, at, 78f, 78f, Pic(roll.pro.iconKey, "icon_jinengshengji"), null, true);
                Txt(p, 112f, at - 2f, w - 134f, 28f, roll.pro.name, 22, Gold);
                Txt(p, 112f, at + 26f, w - 134f, Mathf.Max(56f, h - 82f - at - 26f), ProText(roll.pro, mon), 19, Soft, TextAnchor.UpperLeft, false, 12);
            }
            Btn(p, w / 2f - 130f, h - 72f, 260f, 60f, "Receiving Ways", Look.Cyan, () => SetMark("ways", 1), 24);

        }

        private void SkillIcon(Transform p, float x, float y, float size, PetMoveSlotDto mv, Action act)
        {
            var c = Edged(p, x, y, size, size, new Color(0.03f, 0.12f, 0.22f), mv.skillType == "EUnique" ? new Color(0.98f, 0.62f, 0.95f) : new Color(0.62f, 0.90f, 1f), 3f, 1.6f);
            Img(c, 3f, 3f, size - 12f, size - 12f, Pic(mv.iconKey, "icon_jinengshengji"), null, true);
            if (act != null) Click(Box(p, x, y, size, size, "Skill"), act);
        }

        private void SkillTip(Transform s, float x, float y, PetMoveSlotDto mv)
        {
            const float w = 560f, h = 270f;
            var t = Edged(s, x, y, w, h, new Color(0.03f, 0.20f, 0.38f, 0.98f), new Color(0.40f, 0.86f, 1f), 3f);
            Img(t, 16f, 14f, 84f, 84f, Pic(mv.iconKey, "icon_jinengshengji"), null, true);
            Txt(t, 116f, 10f, w - 290f, 44f, mv.name, 27, White);
            Txt(t, 116f, 54f, 200f, 36f, "Lv.1", 23, Gold);
            if (!string.IsNullOrEmpty(mv.element)) Pill(t, w - 158f, 18f, 134f, 38f, Array.IndexOf(ShardElements, mv.element) > 0 ? mv.element : "E" + mv.element);
            Txt(t, 18f, 108f, w - 42f, 110f, mv.desc, 21, Soft, TextAnchor.UpperLeft, false, 13);
            if (mv.desc == null || !mv.desc.Contains("Skill Power")) Txt(t, 18f, 222f, w - 42f, 34f, $"Skill Power: <color=#FFD94D>{mv.power}</color>", 22, White);
            Click(Box(t, 0f, 0f, w, h, "Tip"), () => SetMark("tip", 0));
        }

        private void Pill(Transform p, float x, float y, float w, float h, string element)
        {
            Panel(p, x, y, w, h, White, 2f);
            Panel(p, x + 2f, y + 2f, w - 4f, h - 4f, ElementTone(element), 2.2f);
            Txt(p, x + 4f, y, w - 8f, h, ElementName(element), Mathf.RoundToInt(h * 0.62f), White, TextAnchor.MiddleCenter);
        }

        private void ShardCard(Transform s, float x, float y, float w, float h, ShardMon m, ShardMon sel)
        {
            int own = ShardsOf(m), uni = UniversalCost(m);
            bool on = m == sel, ready = uni == 0, can = CanSummon(m);
            if (on) Cutout(s, x - 9f, y - 9f, w + 18f, h + 18f, new Color(0.45f, 1f, 0.30f, 0.35f), new Color(0.45f, 1f, 0.30f, 0.35f), new Color(0.60f, 1f, 0.35f), 5f, 26f, 26f);
            var c = Cutout(s, x, y, w, h, new Color(0.24f, 0.22f, 0.21f), new Color(0.12f, 0.10f, 0.11f), new Color(1f, 0.78f, 0.28f), 5f, 20f, 20f);
            Cover(c, 9f, 9f, w - 18f, h - 18f, Pic(AuthenticGameDataManager.GetPetSkillSet(m.pet.petId)?.iconKey, "icon_chongwu"));
            Plate(c, 9f, h - 118f, w - 18f, 109f, new Color(0f, 0.02f, 0.05f, 0f), new Color(0f, 0.02f, 0.05f, 0.88f));
            for (int i = 0; i < 2; i++) Plate(c, w / 2f - 26f, i == 0 ? 0f : h - 12f, 52f, 12f, new Color(1f, 0.84f, 0.36f), new Color(0.86f, 0.58f, 0.14f), i == 0 ? 0f : 14f, i == 0 ? 0f : 14f, i == 0 ? 14f : 0f, i == 0 ? 14f : 0f);
            var els = m.pet.elements;
            for (int i = 0; els != null && i < Mathf.Min(2, els.Length); i++) Pill(c, w - 122f, 14f + i * 38f, 108f, 34f, els[i].StartsWith("E") ? els[i] : "E" + els[i]);
            Txt(c, 16f, 10f, w - 144f, 60f, m.pet.name, 21, White, TextAnchor.UpperLeft, true, 13);
            if (!ready)
            {
                Plate(c, 9f, h - 98f, w - 18f, 40f, new Color(0.14f, 0.48f, 0.72f, 0.75f), new Color(0.14f, 0.48f, 0.72f, 0.10f));
                Img(c, 16f, h - 98f, 40f, 40f, UniversalIcon, null, true);
                Txt(c, 64f, h - 98f, w - 80f, 40f, $"{P.universalShards}/{uni}", 25, can ? Lime : White);
            }
            Img(c, 16f, h - 55f, 40f, 40f, Pic(m.item.iconKey, "icon_bag"), null, true);
            Txt(c, 64f, h - 55f, w - 80f, 40f, $"{own}/{m.Need}", 25, ready ? Lime : White);
            Click(Box(c, 0f, 0f, w, h, "Card"), () => SetMark("sel", m.pet.petId));

            float bw = Mathf.Min(w - 24f, 210f);
            var b = Btn(s, x + (w - bw) / 2f, y + h + 10f, bw, 62f, "Summon", can ? Look.Yellow : Look.Done, null, 25);
            Click(b, () =>
            {
                _picked["sel"] = m.pet.petId;
                if (!can) { _hud.ShowToastMsg($"{m.Need - own} shards missing. {uni:N0} Universal Shards could replace them."); SetMark("ways", 1); return; }
                if (uni > 0) { SetMark("ask", 1); return; }
                Summon(m);
            });
            if (can) Img(b, bw - 26f, -10f, 32f, 34f, Piece("GameData/MainHUD_Ref/hud_redpoint", 0f), null, true);
        }

        private void Summon(ShardMon m)
        {
            int uni = UniversalCost(m);
            if (uni > P.universalShards) { _hud.ShowToastMsg("Not enough Universal Shards."); return; }
            var mon = Arrival(m);
            if (!GameProgress.AddPokemon(mon)) { _hud.ShowToastMsg("Your storage is full. Release a Pokémon or buy more places."); return; }
            SpendShards(m, m.Need);
            P.universalShards -= uni;
            GameProgress.Count("summon");
            _summoned = mon;
            foreach (string k in new[] { "tip", "ways", "ask", "menu", "page", "sel" }) _picked.Remove(k);
            AuthenticGameDataManager.NotifyPlayerStateChanged();
            GameServerClient.Instance?.SyncPlayerToServer();
            Reopen();
        }

        private RectTransform ShardDialog(float w, float h, string title)
        {
            Click(Flat(_root, 0f, 0f, W, H, new Color(0f, 0f, 0f, 0.62f)).rectTransform, () => SetMark("ways", 0));
            var d = Win(w, h);
            Edged(d, 0f, 0f, w, h, new Color(0.03f, 0.17f, 0.27f), new Color(0.36f, 0.88f, 0.98f), 3f, 0.9f);
            Txt(d, 40f, 10f, w - 160f, 62f, title, 31, White);
            Line(d, 30f, 76f, w - 30f, 76f, 2f, new Color(0.36f, 0.88f, 0.98f, 0.6f));
            var c = Box(d, w - 84f, 6f, 72f, 72f, "Close");
            c.gameObject.AddComponent<Image>().sprite = Piece("Pokedex/UI/pdx_btn_close", 0f);
            Click(c, () => SetMark("ways", 0));
            return d;
        }

        private void ShardAsk(ShardMon m)
        {
            var d = ShardDialog(760f, 420f, "Summon  <size=22><color=#9FF3FF>Triệu Hồi</color></size>");
            int uni = UniversalCost(m), miss = m.Need - ShardsOf(m);
            Slot(d, 120f, 104f, 130f, m.item.iconKey, 5);
            Txt(d, 90f, 236f, 190f, 34f, $"{ShardsOf(m)} own shards", 21, White, TextAnchor.MiddleCenter);
            Txt(d, 300f, 124f, 160f, 90f, "+", 60, Gold, TextAnchor.MiddleCenter);
            Img(d, 510f, 104f, 130f, 130f, UniversalIcon, null, true);
            Txt(d, 460f, 236f, 230f, 34f, $"{uni:N0} Universal", 21, Lime, TextAnchor.MiddleCenter);
            Txt(d, 40f, 276f, 680f, 36f, $"Replace {miss} missing shards of {m.pet.name}? One costs {UniversalPerShard} Universal Shards.", 21, Soft, TextAnchor.MiddleCenter, false);
            Btn(d, 90f, 326f, 260f, 72f, "Cancel", Look.Cyan, () => SetMark("ask", 0), 27);
            Btn(d, 410f, 326f, 260f, 72f, "Confirm", Look.Yellow, () => Summon(m), 27);
        }

        private void ShardWays(ShardMon m)
        {
            (string icon, string name, string note, Action go)[] rows =
            {
                ("icon_maoxian", "Adventure", "Won stages can drop shards of any Pokémon", () => _hud.OpenFeatureWindow("Adventure")),
                ("icon_shilian", "Collect Crystals", "Universal Shards with every run", () => _hud.OpenFeatureWindow("Mode:10001")),
                ("icon_shilian", "Overlord Raids", "5 Universal Shards for every overlord beaten", () => _hud.OpenFeatureWindow("Trial", 2)),
                ("icon_jingjichang", "Head-on Battle", "10 Universal Shards in the challenge chest", () => _hud.OpenFeatureWindow("Mode:10010")),
                ("icon_shilian", "World BOSS", "Shards among the rewards, even without a win", () => _hud.OpenFeatureWindow("Mode:10003")),
                ("icon_beibao", "Item Recycle", "Turns 5 spare items into Universal Shards", () => _hud.OpenFeatureWindow("ItemRecycle"))
            };
            const float rh = 92f;
            var d = ShardDialog(860f, 190f + rows.Length * rh, "Receiving Ways  <size=22><color=#9FF3FF>Nơi Nhận Mảnh</color></size>");
            Img(d, 40f, 88f, 64f, 64f, Pic(m.item.iconKey, "icon_bag"), null, true);
            Txt(d, 120f, 88f, 690f, 64f, $"{m.item.name}  <color=#FFD94D>{ShardsOf(m)}/{m.Need}</color>", 26, White);
            for (int i = 0; i < rows.Length; i++)
            {
                var r = rows[i];
                float y = 164f + i * rh;
                Plate(d, 30f, y, 800f, rh - 10f, new Color(0.05f, 0.30f, 0.42f, 0.95f), new Color(0.03f, 0.20f, 0.30f, 0.95f), 0f, 0f, 26f, 0f);
                Txt(d, 56f, y + 6f, 540f, 38f, r.name, 25, White);
                Txt(d, 56f, y + 42f, 540f, 32f, r.note, 20, Soft, TextAnchor.MiddleLeft, false);
                Btn(d, 640f, y + 12f, 160f, 58f, "Go", Look.Yellow, r.go, 26);
            }
        }

        /// <summary>"You got a new monster": golden light, the Pokémon in 3D, its skills on the right and its later forms on the left.</summary>
        private void NewMonster(OwnedMonsterSlot mon)
        {
            var s = FullScreen(null, White);
            Flat(s, 0f, 0f, W, H, new Color(0.09f, 0.035f, 0.01f));
            LineUp(s, "new:" + mon.petId, -1, () => new List<BattleUnit> { BattleUnit.From(mon, false) }, new[] { 0f }, 1.9f);
            if (_lineStage != null) foreach (var b in _lineStage.bodies.Values) b.yaw = 24f;
            Plate(s, 0f, 0f, W, 150f, new Color(0.05f, 0.015f, 0f, 0.92f), new Color(0.05f, 0.015f, 0f, 0f));
            Txt(s, W / 2f - 460f, 40f, 920f, 90f, "You got a new monster!", 58, new Color(1f, 0.86f, 0.42f), TextAnchor.MiddleCenter);
            float[] sx = { -560f, -510f, -480f, 480f, 520f, 565f }, sy = { 96f, 36f, 116f, 40f, 112f, 66f };
            for (int i = 0; i < 6; i++) Txt(s, W / 2f + sx[i] - 30f, sy[i] - 30f, 60f, 60f, "★", 26 + i * 7 % 16, i % 2 == 0 ? White : Gold, TextAnchor.MiddleCenter);
            Txt(s, W / 2f - 400f, 128f, 800f, 50f, $"{P.trainerName} got  <color=#FF9A4D>[{mon.name}]</color>  <size=22><color=#FFD94D>{mon.rarity}</color></size>", 28, White, TextAnchor.MiddleCenter);

            var gold = new Color(1f, 0.80f, 0.36f);
            var moves = AuthenticGameDataManager.GetPetSkillSet(mon.petId)?.moves ?? new PetMoveSlotDto[0];
            float rx = W - 470f, y = H * 0.24f;
            Txt(s, rx, y, 430f, 40f, "Skill Group", 27, gold, TextAnchor.MiddleRight);
            Line(s, rx - 60f, y + 46f, W - 40f, y + 46f, 3f, gold);
            Line(s, rx - 110f, y + 96f, rx - 60f, y + 46f, 3f, gold);
            for (int i = 0; i < Mathf.Min(4, moves.Length); i++) SkillIcon(s, rx + 6f + i * 106f, y + 60f, 98f, moves[i], null);
            y += 190f;
            var pro = AuthenticGameDataManager.GetProFamily(mon.proFamilyId);
            Txt(s, rx, y, 430f, 40f, "Passive Skill", 27, gold, TextAnchor.MiddleRight);
            Line(s, rx + 90f, y + 46f, W - 40f, y + 46f, 3f, gold);
            if (pro != null)
            {
                Img(s, W - 138f, y + 60f, 98f, 98f, Pic(pro.iconKey, "icon_jinengshengji"), null, true);
                Txt(s, rx + 6f, y + 60f, 310f, 98f, $"{pro.name}\n<size=20>{AuthenticGameDataManager.GetNature(mon.natureId)?.name}</size>", 24, White, TextAnchor.MiddleRight);
            }

            // Later forms
            var pet = PokedexTable.Get(mon.petId);
            var next = PokedexTable.EvolvesInto(mon.name);
            float ly = H * 0.62f;
            Txt(s, 40f, ly, 300f, 40f, "Preview", 27, gold);
            Line(s, 40f, ly + 46f, 380f, ly + 46f, 3f, gold);
            Line(s, 380f, ly + 46f, 430f, ly - 4f, 3f, gold);
            for (int i = 0; i <= Mathf.Min(2, next.Count); i++)
            {
                var q = i == 0 ? pet : next[i - 1];
                if (q == null) continue;
                if (i > 0) Txt(s, 40f + i * 136f - 38f, ly + 60f, 38f, 98f, i == 1 ? "→" : "/", 34, gold, TextAnchor.MiddleCenter);
                Slot(s, 40f + i * 136f, ly + 60f, 98f, AuthenticGameDataManager.GetPetSkillSet(q.petId)?.iconKey, i == 0 ? 5 : 4, "icon_chongwu");
            }
            Txt(s, 40f, ly + 164f, 420f, 34f, next.Count == 0 ? "This is its final form." : "", 20, Soft, TextAnchor.MiddleLeft, false);

            Txt(s, W / 2f - 300f, H - 186f, 600f, 48f, $"<size=22><color=#CFE6FF>POWER</color></size>  {PowerOf(mon):N0}", 38, Gold, TextAnchor.MiddleCenter);
            Btn(s, W / 2f - 140f, H - 124f, 280f, 88f, "OK", Look.Yellow, () => { _summoned = null; Reopen(); }, 40);
        }
    }
}
