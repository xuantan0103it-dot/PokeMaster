using System;
using System.Collections.Generic;
using PokeMaster.Battle;
using PokeMaster.Data;
using PokeMaster.Map;
using UnityEngine;
using UnityEngine.UI;

namespace PokeMaster.UI
{
    /// <summary>
    /// The Pokémon screen with all its side tabs (attributes, skills, PRO, wear, evolve, train), the forge, and the
    /// backpack, training, talent, medal and adventure windows, laid out after footage of the original game.
    /// </summary>
    public partial class AuthenticFeatureWindowBuilder
    {
        #region Pokémon screen

        private const float MonTabW = 104f, MonPanelW = 590f;
        private static readonly string[] MonTabs = { "Attr", "Skill", "PRO", "Train", "Bond", "Wear", "Evolve" };

        /// <summary>
        /// Common part of the Pokémon screen: 3D stage, heads left, name and power, metal side tabs right.
        /// Returns the info panel; <paramref name="cx"/> is the middle of the free stage.
        /// </summary>
        private RectTransform MonScreen(OwnedMonsterSlot mon, int on, string title, out RectTransform s, out float cx, out float ph)
        {
            s = FullScreen(null, White);
            Flat(s, 0f, 0f, W, H, new Color(0.02f, 0.05f, 0.14f));
            cx = 0f;
            ph = H - 124f;
            if (mon == null)
            {
                Txt(s, 0f, H / 2f - 40f, W, 80f, "No Pokémon in your team yet.", 30, White, TextAnchor.MiddleCenter);
                CloseMetal(s, W - 104f, 20f);
                return null;
            }
            Stage(s, 0f, 0f, W, H, mon);

            float hs = Mathf.Min(118f, (H - 60f) / Mathf.Max(6, P.team.Count) - 12f);
            for (int i = 0; i < P.team.Count; i++)
            {
                int idx = i;
                var m = P.team[i];
                bool sel = m == mon;
                var cell = Box(s, 20f, 24f + i * (hs + 12f), hs, hs, "Head");
                Img(cell, 0f, 0f, hs, hs, Piece(sel ? "Pokedex/UI/pdx_frame_gold" : "Pokedex/UI/pdx_frame_blue", 0f));
                Panel(cell, 7f, 7f, hs - 14f, hs - 14f, sel ? new Color(0.45f, 0.32f, 0.05f, 0.85f) : new Color(0.03f, 0.16f, 0.30f, 0.85f));
                Img(cell, 10f, 10f, hs - 20f, hs - 20f, Pic(m.iconKey, "icon_chongwu"), null, true);
                Txt(cell, 8f, hs - 34f, hs - 18f, 26f, $"Lv.{m.level}", 18, White, TextAnchor.MiddleRight);
                Click(cell, () => { _picked.Remove("eq"); Pick("mon", idx); });
            }

            float px = W - MonPanelW - MonTabW - 26f;
            cx = (px + hs + 40f) / 2f;
            Wallet(s, cx - 202f, 20f, new Color(0f, 0.05f, 0.12f, 0.72f));

            // Name bar: level chip, name, types on the right
            Plate(s, cx - 280f, 78f, 560f, 60f, new Color(0.03f, 0.28f, 0.44f, 0.94f), new Color(0.02f, 0.14f, 0.27f, 0.94f), 26f, 26f, 0f, 0f);
            Cutout(s, cx - 236f, 88f, 92f, 40f, new Color(1f, 0.82f, 0.30f), new Color(0.88f, 0.50f, 0.08f), White, 2f, 12f, 12f);
            Txt(s, cx - 236f, 88f, 92f, 40f, $"Lv.{mon.level}", 22, GoldText, TextAnchor.MiddleCenter);
            Txt(s, cx - 138f, 78f, 270f, 60f, mon.name, 28, White, TextAnchor.MiddleCenter);
            var els = FindStagePet(mon.petId)?.elements;
            for (int i = 0; els != null && i < Mathf.Min(2, els.Length); i++)
                Img(s, cx + 136f + i * 50f, 86f, 44f, 44f, Piece("Pokedex/UI/pdx_ele_" + (els[i].StartsWith("E") ? els[i] : "E" + els[i]), 0f), null, true);
            Stars(s, cx - Mathf.Min(12, mon.stars) * 13f, 142f, 27f, Mathf.Clamp(mon.stars, 0, 12), Gold);
            Txt(s, cx - 280f, 142f, 90f, 36f, mon.rarity, 25, Gold, TextAnchor.MiddleCenter);

            var pan = Glass(s, px, 100f, MonPanelW, ph);
            Notch(s, px + MonPanelW / 2f, 100f, 400f, title, null, 54f);

            float th = Mathf.Min(120f, (H - 150f) / MonTabs.Length - 10f);
            SideTabs(s, W - MonTabW - 14f, 118f, MonTabW, th, 10f, MonTabs, on, t =>
            {
                if (t == 5) _hud.OpenFeatureWindow("Accessory");
                else if (t == 6) _hud.OpenFeatureWindow("Evolution");
                else _hud.OpenFeatureWindow("Monster", t);
            }, true);
            CloseMetal(s, W - 104f, 14f);
            return pan;
        }

        private void PowerLine(Transform s, float cx, float y, OwnedMonsterSlot mon)
        {
            Plate(s, cx - 230f, y, 460f, 58f, new Color(0f, 0f, 0f, 0f), new Color(0f, 0.04f, 0.10f, 0.80f), 60f, 60f, 0f, 0f);
            Txt(s, cx - 260f, y - 4f, 520f, 62f, $"<size=23><color=#CFE6FF>POWER</color></size>  {PowerOf(mon):N0}", 46, Gold, TextAnchor.MiddleCenter);
        }

        private void Monster()
        {
            var mon = SelectedMon;
            var pan = MonScreen(mon, _tab, new[] { "Attributes", "Skills", "PRO Ability", "Training", "Bond" }[_tab], out var s, out float cx, out float ph);
            if (pan == null) return;
            PowerLine(s, cx, H - 270f, mon);
            string[] acts = { "Level Up", "Star Up", "Nature" };
            string[] costs = { LevelCost(mon).ToString("N0"), mon.stars >= 12 ? "—" : StarCost(mon).ToString("N0"), "2,000" };
            string[] icons = { "icon_yangchengwanfa", "icon_chongwujinhua", "icon_shouchong1" };
            for (int i = 0; i < 3; i++)
            {
                int a = i;
                var b = Box(s, cx - 246f + i * 172f, H - 196f, 148f, 176f, "Round");
                Medallion(b, 20f, 0f, 108f, Pic(icons[i]), new Color(0.05f, 0.06f, 0.09f), new Color(0.78f, 0.84f, 0.90f));
                Txt(b, 0f, 110f, 148f, 34f, acts[i], 23, White, TextAnchor.MiddleCenter);
                Txt(b, 0f, 142f, 148f, 28f, costs[i] + " Gold", 18, Gold, TextAnchor.MiddleCenter);
                Click(b, () => { if (a == 0) LevelUp(mon); else if (a == 1) StarUp(mon); else WashNature(mon); });
            }
            MonsterPanel(pan, MonPanelW, ph, mon);
        }

        private void MonsterPanel(RectTransform p, float w, float h, OwnedMonsterSlot mon)
        {
            const float top = 72f;
            if (_tab == 0) { Attributes(p, w, h, top, mon); return; }
            if (_tab == 4) { BondPage(p, w, h, top, mon); return; }
            if (_tab == 1)
            {
                // The four battle moves, then the esoteric books that can be learned
                var set = AuthenticGameDataManager.GetPetSkillSet(mon.petId);
                int n = set?.moves != null ? Mathf.Min(4, set.moves.Length) : 0;
                for (int i = 0; i < n; i++)
                {
                    var mv = set.moves[i];
                    var r = Box(p, 22f, top + i * 96f, w - 44f, 88f, "Move");
                    Plate(r, 0f, 0f, w - 44f, 88f, new Color(0f, 0.10f, 0.15f, 0.75f), new Color(0f, 0.10f, 0.15f, 0.75f), 0f, 0f, 26f, 0f);
                    Medallion(r, 6f, 6f, 76f, Pic(mv.iconKey, "icon_jinengshengji"), new Color(0.03f, 0.16f, 0.22f), GlassRim);
                    Txt(r, 94f, 2f, w - 154f, 32f, $"{mv.name}  <size=18><color=#8CE8FF>{mv.element.Replace("E", "")} · {mv.power}</color></size>", 22, White);
                    Txt(r, 94f, 34f, w - 264f, 50f, mv.desc, 16, Soft, TextAnchor.UpperLeft, false, 11);
                    int at = i, lv = mon.moveLv[i], cost = 800 + lv * 400;
                    Txt(r, w - 164f, 2f, 112f, 32f, $"Lv.{lv + 1}", 20, Gold, TextAnchor.MiddleCenter);
                    Btn(r, w - 160f, 36f, 104f, 44f, $"+ {cost:N0}", lv < mon.level && P.skillPoints > 0 ? Look.Yellow : Look.Dark, () =>
                    {
                        if (lv >= mon.level) { _hud.ShowToastMsg("A move cannot be higher than its Pokémon."); return; }
                        if (P.skillPoints <= 0) { _hud.ShowToastMsg("No skill points left. One returns every 5 minutes."); return; }
                        if (!PayGold(cost)) return;
                        P.skillPoints--;
                        mon.moveLv[at]++;
                        GameProgress.Count("skillup");
                        Done($"{mv.name} is now Lv.{lv + 2}. Skill points left: {P.skillPoints}.");
                    }, 17);
                }
                float y = top + n * 96f + 6f;
                Plate(p, 22f, y, w - 44f, 40f, new Color(0.14f, 0.50f, 0.80f), new Color(0.06f, 0.28f, 0.55f), 0f, 0f, 24f, 0f);
                Txt(p, 40f, y, w - 90f, 40f, $"Esoteric Skills  <size=18>Bí Truyện     Skill points {P.skillPoints}/20</size>", 23, White);
                var list = AuthenticGameDataManager.SkillsPro.mizhuan;
                Grid(p, 22f, y + 48f, w - 34f, h - y - 72f, Mathf.Min(120, list?.Length ?? 0), 1, 104f, 8f, (c, i, cw) =>
                {
                    var mz = list[i];
                    PickRow(c, cw, 104f, mz.iconKey, mz.name, mz.desc, mon.esotericSkillId == mz.id ? "Equipped" : P.claimedKeys.Contains("Book_" + mz.id) ? "Equip" : "20,000", () =>
                    {
                        if (!P.claimedKeys.Contains("Book_" + mz.id))
                        {
                            if (!PayGold(20000)) return;
                            P.claimedKeys.Add("Book_" + mz.id);
                        }
                        mon.esotericSkillId = mz.id;
                        Done($"{mon.name} learned Esoteric Skill [{mz.name}]!", false);
                    });
                });
            }
            else if (_tab == 2)
            {
                var cur = AuthenticGameDataManager.GetProFamily(mon.proFamilyId);
                Plate(p, 22f, top, w - 44f, 116f, new Color(0.44f, 0.28f, 0.06f, 0.95f), new Color(0.22f, 0.12f, 0.02f, 0.95f), 0f, 0f, 30f, 0f);
                Txt(p, 34f, top + 8f, 120f, 100f, "PRO", 48, Gold, TextAnchor.MiddleCenter);
                Img(p, 166f, top + 12f, 92f, 92f, Pic(cur?.iconKey, "icon_jinengshengji"), cur == null ? new Color(1f, 1f, 1f, 0.35f) : White, true);
                Txt(p, 274f, top + 10f, w - 320f, 36f, cur != null ? $"{cur.name}  Lv.{mon.proRank}" : "None awakened", 23, White);
                Txt(p, 274f, top + 46f, w - 320f, 62f, cur != null ? ProText(cur, mon) : "Awaken one of the abilities below.", 17, Soft, TextAnchor.UpperLeft, false, 11);
                var list = AuthenticGameDataManager.SkillsPro.proFamilies;
                Grid(p, 22f, top + 128f, w - 34f, h - top - 150f, list?.Length ?? 0, 1, 104f, 8f, (c, i, cw) =>
                {
                    var pf = list[i];
                    PickRow(c, cw, 104f, pf.iconKey, pf.isDream ? $"<color=#FF9CEB>Dream</color> {pf.name}" : pf.name, ProText(pf, mon), mon.proFamilyId == pf.id && mon.proRank >= 10 ? "Maxed" : ProCost(mon, pf).ToString("N0"), () => AwakenPro(mon, pf));
                });
            }
            else
            {
                EffortPage(p, w, h, top, mon);
            }
        }

        /// <summary>Plain two-column stats, a big radar, the nature line and the PRO box.</summary>
        private void Attributes(RectTransform p, float w, float h, float top, OwnedMonsterSlot mon)
        {
            var st = StatsOf(mon);
            for (int i = 0; i < 6; i++)
            {
                float x = 30f + i % 2 * (w / 2f - 12f), y = top + i / 2 * 42f;
                Txt(p, x, y, 110f, 40f, st[i].name, 22, new Color(0.60f, 0.90f, 0.94f));
                Txt(p, x + 100f, y, w / 2f - 150f, 40f, st[i].value.ToString("N0"), 25, White, TextAnchor.MiddleRight);
            }
            float ly = top + 134f;
            var nat = AuthenticGameDataManager.GetNature(mon.natureId);
            Plate(p, 22f, ly, w - 44f, 40f, new Color(0.18f, 0.60f, 0.30f), new Color(0.08f, 0.38f, 0.18f), 0f, 0f, 24f, 0f);
            Txt(p, 40f, ly, w - 100f, 40f, $"Nature: <color=#FFE98A>{nat?.name ?? "Hardy"}</color>   {(nat != null ? NatureNote(nat) : "")}", 21, White);

            const float proH = 118f, goH = 60f;
            float ry = ly + 50f, rad = h - ry - proH - goH - 60f, rw = Mathf.Min(rad * 1.27f, w - 60f);
            rad = rw / 1.27f;
            float free = h - ry - proH - goH - 50f, rx = (w - rw) / 2f;
            ry += (free - rad) / 2f;
            Img(p, rx, ry, rw, rad, Piece("Pokedex/UI/pdx_radar_bg", 0f), null, true);
            var radar = Box(p, rx, ry, rw, rad, "Radar").gameObject.AddComponent<PokedexRadarGraphic>();
            radar.raycastTarget = false;
            radar.SetStatRatios(mon.baseHp / 160f, mon.baseAtk / 160f, mon.baseDef / 160f, mon.baseSpd / 160f, mon.baseSpdef / 160f, mon.baseSpatk / 160f);

            var pf = AuthenticGameDataManager.GetProFamily(mon.proFamilyId);
            var eq = AuthenticGameDataManager.GetEquip(mon.equippedItemId);
            var mz = AuthenticGameDataManager.GetMizhuan(mon.esotericSkillId);
            float y3 = h - proH - goH - 34f;
            (string cap, string val, Action go)[] rows = { ("Wear", eq != null ? eq.name : "Empty", () => _hud.OpenFeatureWindow("Accessory")), ("Esoteric", mz != null ? mz.name : "Empty", () => GoTab(1)) };
            for (int i = 0; i < 2; i++)
            {
                float bw = (w - 54f) / 2f;
                var b = Cutout(p, 22f + i * (bw + 10f), y3, bw, goH, new Color(0.14f, 0.46f, 0.78f), new Color(0.06f, 0.26f, 0.50f), new Color(0.45f, 0.80f, 1f), 2f, 12f, 12f);
                Txt(b, 14f, 0f, 90f, goH, rows[i].cap, 19, Soft);
                Txt(b, 100f, 0f, bw - 114f, goH, rows[i].val, 20, Gold, TextAnchor.MiddleRight, true, 12);
                Click(b, rows[i].go);
            }
            var pro = Box(p, 22f, h - proH - 22f, w - 44f, proH, "Pro");
            Plate(pro, 0f, 0f, w - 44f, proH, new Color(0.44f, 0.28f, 0.06f, 0.95f), new Color(0.22f, 0.12f, 0.02f, 0.95f), 0f, 0f, 30f, 0f);
            Txt(pro, 10f, 8f, 120f, proH - 16f, "PRO", 48, Gold, TextAnchor.MiddleCenter);
            Img(pro, 142f, 12f, proH - 24f, proH - 24f, Pic(pf?.iconKey, "icon_jinengshengji"), pf == null ? new Color(1f, 1f, 1f, 0.35f) : White, true);
            Txt(pro, 250f, 10f, w - 320f, 36f, pf != null ? $"{pf.name}  Lv.{mon.proRank}" : "None awakened", 23, White);
            Txt(pro, 250f, 46f, w - 320f, 64f, pf != null ? ProText(pf, mon) : "Tap to choose an ability.", 17, Soft, TextAnchor.UpperLeft, false, 11);
            Click(pro, () => GoTab(2));
        }

        /// <summary>"Wear" tab: prop detail floating beside the Pokémon, worn slots and the prop bag in the panel.</summary>
        private void Accessory()
        {
            var mon = SelectedMon;
            var p = MonScreen(mon, 5, "Carry Props", out var s, out float cx, out float ph);
            if (p == null) return;
            var all = AuthenticGameDataManager.SkillsPro.equips ?? new EquipItemDto[0];
            var worn = AuthenticGameDataManager.GetEquip(mon.equippedItemId);
            string[] kinds = { null, "Necklace", "Cloth", "Shoe" }, names = { "All", "Necklace", "Clothes", "Shoes" };
            int kind = Picked("kind", 4);
            var eqs = new List<EquipItemDto>();
            foreach (var q in all)
                if (q != null && (kind == 0 || q.sub == kinds[kind]) && eqs.Count < 120) eqs.Add(q);

            // Three worn places; one prop is carried at a time and shows up in the place it belongs to
            const float sz = 118f;
            for (int i = 1; i < 4; i++)
            {
                float x = 66f + (i - 1) * 170f;
                bool here = worn != null && worn.sub == kinds[i];
                Cutout(p, x - 6f, 76f, sz + 12f, sz + 12f, new Color(0f, 0.12f, 0.17f), new Color(0f, 0.08f, 0.12f), here ? Gold : new Color(0.24f, 0.60f, 0.66f), 3f, 14f, 14f);
                if (here) Slot(p, x, 82f, sz, worn.iconKey, worn.quality);
                else Img(p, x + 34f, 116f, 50f, 50f, Piece("GameData/Team/team_plus", 0f), new Color(1f, 1f, 1f, 0.35f), true);
                Txt(p, x - 20f, 82f + sz + 6f, sz + 40f, 30f, names[i], 20, here ? Gold : Soft, TextAnchor.MiddleCenter);
                int k = i;
                Click(Box(p, x, 82f, sz, sz, "Place"), () => { _picked.Remove("eq"); Pick("kind", k); });
            }
            for (int i = 0; i < 4; i++)
            {
                int k = i;
                float bw = (MonPanelW - 44f - 18f) / 4f;
                var b = Plate(p, 22f + i * (bw + 6f), 248f, bw, 48f, i == kind ? new Color(1f, 0.84f, 0.34f) : new Color(0.12f, 0.46f, 0.72f), i == kind ? new Color(0.90f, 0.54f, 0.08f) : new Color(0.05f, 0.24f, 0.44f), 0f, 0f, 14f, 14f);
                Txt(b, 6f, 0f, bw - 12f, 46f, names[i], 21, i == kind ? GoldText : White, TextAnchor.MiddleCenter);
                if (i != kind) Click(b, () => { _picked.Remove("eq"); Pick("kind", k); });
            }
            var e = _picked.ContainsKey("eq") && eqs.Count > 0 ? eqs[Picked("eq", eqs.Count)] : worn ?? (eqs.Count > 0 ? eqs[0] : null);
            Grid(p, 22f, 308f, MonPanelW - 34f, ph - 374f, eqs.Count, 4, 156f, 8f, (c, i, cw) =>
            {
                var q = eqs[i];
                Slot(c, cw / 2f - 56f, 2f, 112f, q.iconKey, q.quality);
                if (q == e) Brackets(c, cw / 2f - 60f, 0f, 120f, 118f, 28f, 5f, Cyan);
                Txt(c, 2f, 118f, cw - 4f, 36f, q.name, 16, q.id == mon.equippedItemId ? Lime : White, TextAnchor.MiddleCenter, true, 11);
                Click(c, () => Pick("eq", i));
            });
            Txt(p, 28f, ph - 56f, MonPanelW - 56f, 36f, $"Props: <color=#FFD94D>{eqs.Count}</color>", 21, Soft);
            PowerLine(s, cx, H - 96f, mon);
            if (e == null) return;

            // Detail popup over the stage, right next to the bag
            const float dw = 370f, dh = 470f;
            var d = Box(s, W - MonPanelW - MonTabW - 26f - dw - 14f, 210f, dw, dh, "Detail");
            Block(d);
            Cutout(d, 0f, 0f, dw, dh, new Color(0.03f, 0.20f, 0.27f, 0.95f), new Color(0.01f, 0.10f, 0.15f, 0.96f), GlassRim, 2f, 16f, 16f);
            bool on = mon.equippedItemId == e.id;
            Slot(d, 20f, 20f, 112f, e.iconKey, e.quality);
            Txt(d, 146f, 18f, dw - 160f, 66f, e.name, 25, Gold, TextAnchor.MiddleLeft, true, 13);
            Txt(d, 146f, 86f, dw - 160f, 46f, e.sub, 21, Cyan);
            Flat(d, 20f, 146f, dw - 40f, 2f, GlassRim);
            Txt(d, 22f, 156f, dw - 44f, 36f, $"Level needed: {e.reqLv}", 21, mon.level >= e.reqLv ? White : new Color(1f, 0.55f, 0.48f));
            Txt(d, 22f, 196f, dw - 44f, dh - 300f, e.desc, 20, Lime, TextAnchor.UpperLeft, false);
            if (on) Btn(d, 60f, dh - 90f, dw - 120f, 68f, "Remove", Look.Cyan, () =>
            {
                mon.equippedItemId = "";
                Done($"Removed {e.name} from {mon.name}.", false);
            }, 26);
            else Btn(d, 60f, dh - 90f, dw - 120f, 68f, P.claimedKeys.Contains("Prop_" + e.id) ? "Equip" : $"Buy · {PropPrice(e):N0}", Look.Yellow, () => EquipProp(mon, e), 26);
        }

        /// <summary>"Evolve" tab: the chain of star forms runs under the 3D Pokémon, the gain and the price sit in the panel.</summary>
        private void Evolution()
        {
            var mon = SelectedMon;
            var p = MonScreen(mon, 6, "Evolution", out var s, out float cx, out float ph);
            if (p == null) return;
            bool full = mon.stars >= 12;
            PowerLine(s, cx, H - 270f, mon);

            int first = Mathf.Clamp(mon.stars - 1, 0, 9);
            const float d = 104f, step = 150f;
            float x0 = cx - (3f * step + d) / 2f;
            Plate(s, x0 - 50f, H - 200f, 3f * step + d + 100f, 176f, new Color(0f, 0.08f, 0.14f, 0.80f), new Color(0f, 0.05f, 0.10f, 0.88f), 30f, 30f, 0f, 0f);
            for (int i = 0; i < 4; i++)
            {
                int stars = first + i;
                bool now = stars == mon.stars, past = stars < mon.stars;
                float x = x0 + i * step;
                Cutout(s, x, H - 184f, d, d, new Color(0.10f, 0.40f, 0.52f), new Color(0.03f, 0.18f, 0.26f), now ? Gold : GlassRim, now ? 5f : 2f, 14f, 14f);
                Img(s, x + 8f, H - 176f, d - 16f, d - 16f, Pic(mon.iconKey, "icon_chongwu"), now || past ? White : new Color(0.25f, 0.32f, 0.42f), true);
                Txt(s, x - 20f, H - 74f, d + 40f, 36f, $"★ {stars}", 25, now ? Gold : past ? White : Soft, TextAnchor.MiddleCenter);
                if (i < 3) Img(s, x + d + 8f, H - 150f, 30f, 40f, Piece("GameData/Team/team_jiantou_01", 0f), past ? White : new Color(1f, 1f, 1f, 0.45f), true);
            }

            var a = StatsOf(mon);
            var b = StatsOf(mon, full ? 0 : 1);
            for (int i = 0; i < 6; i++)
            {
                float y = 80f + i * 50f;
                if (i % 2 == 0) Flat(p, 22f, y, MonPanelW - 44f, 50f, new Color(0f, 0.08f, 0.12f, 0.5f));
                Txt(p, 40f, y, 130f, 50f, a[i].name, 23, new Color(0.60f, 0.90f, 0.94f));
                Txt(p, 170f, y, 140f, 50f, a[i].value.ToString("N0"), 25, White, TextAnchor.MiddleRight);
                Txt(p, 316f, y, 60f, 50f, "→", 28, Gold, TextAnchor.MiddleCenter);
                Txt(p, 380f, y, 170f, 50f, $"{b[i].value:N0} <size=19><color=#58FF88>+{b[i].value - a[i].value}</color></size>", 25, White);
            }
            EvolveBox(p, 392f, MonPanelW, ph - 392f - 176f, mon);
            Price(p, 40f, ph - 162f, MonPanelW - 80f, 46f, "icon_jinbi", full ? "—" : StarCost(mon).ToString("N0") + (StarShards(mon) > 0 ? $" + {StarShards(mon)} Shards" : ""), 31, P.gold >= StarCost(mon) && P.universalShards >= StarShards(mon) ? White : new Color(1f, 0.5f, 0.45f));
            Btn(p, MonPanelW / 2f - 180f, ph - 108f, 360f, 84f, full ? "Maxed" : "Star Up", Look.Yellow, () => StarUp(mon), 33);
        }

        /// <summary>Enhance: glass forge. Abilities with their gold breakthrough buttons left, ten locked steps right.</summary>
        private void Enhance()
        {
            const float ww = 1460f, hh = 900f;
            var w = Win(ww, hh);
            Glass(w, 0f, 0f, ww, hh);
            Notch(w, ww / 2f, 0f, 460f, "Enhance", "Đột Phá PRO");
            CloseMetal(w, ww - 62f, -26f, 88f);
            var mon = SelectedMon;
            var pros = AuthenticGameDataManager.SkillsPro.proFamilies;
            if (mon == null || pros == null || pros.Length == 0) return;
            HeadStrip(w, 36f, 78f, 96f, Gold, new Color(0.24f, 0.60f, 0.66f));
            Txt(w, ww - 560f, 84f, 520f, 44f, $"{mon.name}   Lv.{mon.level}", 30, White, TextAnchor.MiddleRight);
            Txt(w, ww - 560f, 128f, 520f, 38f, $"Power  <color=#FFD94D>{PowerOf(mon):N0}</color>", 25, Soft, TextAnchor.MiddleRight);

            var cur = AuthenticGameDataManager.GetProFamily(mon.proFamilyId);
            int sel = _picked.ContainsKey("pro") ? Picked("pro", pros.Length) : Mathf.Max(0, Array.IndexOf(pros, cur));
            Grid(w, 34f, 192f, 760f, hh - 222f, pros.Length, 1, 116f, 10f, (c, i, cw) =>
            {
                var f = pros[i];
                bool on = i == sel, mine = f.id == mon.proFamilyId;
                Plate(c, 0f, 0f, cw, 116f, on ? new Color(0.14f, 0.54f, 0.64f) : new Color(0.04f, 0.25f, 0.32f), on ? new Color(0.06f, 0.34f, 0.43f) : new Color(0.02f, 0.16f, 0.21f));
                if (on) Brackets(c, 0f, 0f, cw, 116f, 26f, 5f, White);
                Medallion(c, 14f, 10f, 96f, Pic(f.iconKey, "icon_jinengshengji"), new Color(0.02f, 0.13f, 0.18f), mine ? Gold : GlassRim);
                Txt(c, 126f, 12f, cw - 360f, 46f, f.name, 27, White);
                Txt(c, 126f, 60f, cw - 360f, 40f, mine ? $"Active  {mon.proRank}/10" : f.isDream ? "Dream ability" : f.rangeLabel, 20, mine ? Lime : Soft);
                Btn(c, cw - 226f, 24f, 210f, 68f, mine && mon.proRank >= 10 ? "Maxed" : (mine ? "Up · " : "Awaken · ") + ProCost(mon, f).ToString("N0"), mine ? Look.Yellow : Look.Cyan, () => { _picked["pro"] = i; AwakenPro(mon, f); }, 23);
                Click(c, () => Pick("pro", i));
            });

            var pf = pros[sel];
            int rank = pf.id == mon.proFamilyId ? mon.proRank : 0;
            const float rx = 816f, rw = ww - rx - 36f;
            Cutout(w, rx, 192f, rw, hh - 222f, new Color(0f, 0.13f, 0.18f, 0.85f), new Color(0f, 0.09f, 0.13f, 0.85f), new Color(0.18f, 0.55f, 0.62f), 2f, 16f, 16f);
            Txt(w, rx + 24f, 202f, rw - 48f, 46f, $"{pf.name}  <color=#FFD94D>{rank}/10</color>", 30, White, TextAnchor.MiddleCenter);
            Txt(w, rx + 28f, 250f, rw - 56f, 84f, ProText(pf, mon), 20, Soft, TextAnchor.UpperCenter, false);
            float bh = (hh - 222f - 160f) / 10f;
            for (int i = 0; i < 10; i++)
            {
                bool open = i < rank;
                float y = 344f + i * bh;
                Plate(w, rx + 24f, y, rw - 48f, bh - 8f, open ? new Color(0.92f, 0.62f, 0.16f) : new Color(0.10f, 0.28f, 0.34f), open ? new Color(0.66f, 0.34f, 0.04f) : new Color(0.05f, 0.17f, 0.22f), 0f, 0f, 20f, 0f);
                Txt(w, rx + 46f, y, 240f, bh - 8f, $"Rank {i + 1}", 22, open ? White : Soft);
                if (open) Txt(w, rx + rw - 230f, y, 170f, bh - 8f, "Open", 20, White, TextAnchor.MiddleRight);
                else Img(w, rx + rw - 90f, y + 4f, bh - 16f, bh - 16f, Piece("GameData/Team/team_lock_02", 0f), null, true);
            }
        }

        /// <summary>Training: small popup in the lower right corner with round icons; the world stays in view.</summary>
        private void Cultivation()
        {
            const float ww = 860f;
            float hh = Mathf.Min(760f, H - 180f);
            var w = Box(_root, W - ww - 40f, H - hh - 34f, ww, hh, "Window");
            Block(w);
            Glass(w, 0f, 0f, ww, hh);
            Notch(w, ww / 2f, 0f, 420f, "Training", "Dưỡng Thành");
            CloseGold(w, ww - 70f, 12f, 54f);
            var mon = SelectedMon;
            if (mon == null) return;
            HeadStrip(w, 34f, 78f, 88f, Gold, new Color(0.24f, 0.60f, 0.66f));
            Txt(w, 34f, 170f, ww - 68f, 40f, $"{mon.name}   Lv.{mon.level}   <color=#FFD94D>Power {PowerOf(mon):N0}</color>", 24, White);
            Flat(w, 34f, 214f, ww - 68f, 2f, new Color(0.30f, 0.84f, 0.90f, 0.5f));
            var list = AuthenticGameDataManager.Menu.cultivations;
            Grid(w, 34f, 226f, ww - 56f, hh - 248f, list?.Length ?? 0, 5, 154f, 8f, (c, i, cw) => TrainCard(c, cw, 154f, list[i], mon));
        }

        private void TrainCard(RectTransform c, float w, float h, CultivationCfgDto t, OwnedMonsterSlot mon)
        {
            float d = h - 56f;
            Medallion(c, (w - d) / 2f, 0f, d, Pic(CultivationIcon(t.sub), "icon_yangchengwanfa"), new Color(0.06f, 0.32f, 0.44f), new Color(0.55f, 0.92f, 0.98f));
            Txt(c, 0f, d + 2f, w, 28f, t.sub, 20, White, TextAnchor.MiddleCenter, true, 12);
            Txt(c, 0f, d + 28f, w, 24f, t.title, 15, Soft, TextAnchor.MiddleCenter, false, 10);
            Click(c, () =>
            {
                OpenTraining(t.sub);
            });
        }

        #endregion

        #region Backpack, talent, medals

        /// <summary>Two floating glass cards over the game world: item detail left, bag grid with side tabs right.</summary>
        private void Backpack()
        {
            string want = new[] { null, "Item", "Gift", "Hidden Skill Machine", "Other" }[_tab];
            var list = new List<BagItemDto>();
            var all = AuthenticGameDataManager.Bag.items;
            int Owned(BagItemDto it) => P.bagCounts.TryGetValue(it.uid, out int n) ? n : 0;
            if (all != null)
            {
                foreach (var it in all)
                    if (it != null && (want == null || it.bagTab == want) && Owned(it) > 0) list.Add(it);
                foreach (var it in all)
                {
                    if (list.Count >= 150) break;
                    if (it != null && (want == null || it.bagTab == want) && !string.IsNullOrEmpty(it.iconKey) && Owned(it) == 0) list.Add(it);
                }
            }
            float ph = Mathf.Min(900f, H - 90f);
            const float lw = 480f, rw = 800f;
            var left = Win(lw, ph * 0.86f, -440f, -ph * 0.07f);
            float lh = ph * 0.86f;
            Glass(left, 0f, 0f, lw, lh);
            var right = Win(rw, ph, 216f);
            Glass(right, 0f, 0f, rw, ph);
            Notch(right, rw / 2f, 0f, 360f, "Bag", "Túi Đồ");
            CloseMetal(right, rw - 60f, -26f, 88f);
            SideTabs(right, rw - 4f, 100f, 88f, 138f, 10f, GetTabsForFeature("Backpack"), _tab, GoTab);
            if (list.Count == 0)
            {
                Txt(right, 0f, 100f, rw, 200f, "Nothing here yet.", 26, Soft, TextAnchor.MiddleCenter);
                return;
            }

            int sel = Picked("bag", list.Count);
            Grid(right, 36f, 84f, rw - 56f, ph - 150f, list.Count, 4, 186f, 14f, (c, i, cw) =>
            {
                var it = list[i];
                int n = Owned(it);
                float x = cw / 2f - 66f;
                Slot(c, x, 4f, 132f, it.iconKey, it.quality);
                if (n == 0) Panel(c, x, 4f, 132f, 132f, new Color(0.02f, 0.12f, 0.17f, 0.60f));
                else Txt(c, x + 6f, 100f, 116f, 32f, n.ToString(), 24, White, TextAnchor.MiddleRight);
                if (i == sel) Brackets(c, x - 6f, -1f, 144f, 142f, 34f, 6f, Cyan);
                Txt(c, 2f, 140f, cw - 4f, 42f, it.name, 19, i == sel ? Cyan : White, TextAnchor.MiddleCenter, true, 12);
                Click(c, () => Pick("bag", i));
            });
            int kinds = 0;
            foreach (var it in list) if (Owned(it) > 0) kinds++;
            Txt(right, 40f, ph - 58f, rw - 80f, 40f, $"Owned kinds: <color=#FFD94D>{kinds}</color>", 22, Soft);

            var s = list[sel];
            int have = Owned(s);
            Slot(left, 32f, 34f, 132f, s.iconKey, s.quality);
            Txt(left, 180f, 34f, lw - 206f, 82f, s.name, 28, Gold);
            Txt(left, 180f, 118f, lw - 206f, 46f, $"Owned <color=#58FF88>{have}</color>", 24, White);
            var pool = AuthenticGameDataManager.GetChestPool(s.id);
            bool chest = pool?.drops != null && pool.drops.Length > 0;
            float boxH = lh - 310f - (chest ? 176f : 0f);
            Plate(left, 30f, 188f, lw - 60f, boxH, new Color(0f, 0.09f, 0.13f, 0.75f), new Color(0f, 0.09f, 0.13f, 0.75f));
            Txt(left, 46f, 200f, lw - 92f, boxH - 24f, s.desc, 22, White, TextAnchor.UpperLeft, false);
            if (chest)
            {
                float cy = 194f + boxH;
                Txt(left, 32f, cy, lw - 64f, 32f, "May contain", 21, Cyan);
                for (int i = 0; i < Mathf.Min(4, pool.drops.Length); i++)
                {
                    var d = pool.drops[i];
                    Slot(left, 32f + i * 107f, cy + 34f, 92f, AuthenticGameDataManager.GetBagItem(d.itemId)?.iconKey, 3);
                    Txt(left, 27f + i * 107f, cy + 126f, 102f, 38f, $"{d.name} x{d.count}", 15, Soft, TextAnchor.MiddleCenter, false, 10);
                }
            }
            int worth = 100 * Mathf.Max(1, s.quality) * Mathf.Max(1, s.quality);
            float hw = (lw - 80f) / 2f;
            Btn(left, 32f, lh - 104f, hw, 78f, $"Sell · {worth:N0}", have > 0 ? Look.Cyan : Look.Dark, () =>
            {
                if (have <= 0) { _hud.ShowToastMsg("You do not own this item."); return; }
                P.bagCounts[s.uid] = have - 1;
                P.gold += worth;
                Done($"Sold {s.name} for {worth:N0} Gold.");
            }, 24);
            Btn(left, 48f + hw, lh - 104f, hw, 78f, have <= 0 ? "Get more" : chest ? "Open" : "Use", Look.Yellow, () =>
            {
                if (have <= 0) { _hud.OpenFeatureWindow("Store"); return; }
                if (chest)
                {
                    P.bagCounts[s.uid] = have - 1;
                    var d = PickDrop(pool.drops);
                    AddToBag(d.itemId, d.count);
                    _gifts.Clear();
                    _gifts.Add((AuthenticGameDataManager.GetBagItem(d.itemId)?.iconKey, d.name, d.count));
                    _wonIn = _feature;
                    Done($"Opened {s.name}: Obtained {d.name} x{d.count}!");
                    return;
                }
                UseItem(s, have);
            }, 26);
        }

        private static ChestDropItemDto PickDrop(ChestDropItemDto[] drops)
        {
            int sum = 0;
            foreach (var d in drops) sum += Mathf.Max(1, d.weight);
            int r = UnityEngine.Random.Range(0, sum);
            foreach (var d in drops) { r -= Mathf.Max(1, d.weight); if (r < 0) return d; }
            return drops[0];
        }

        /// <summary>What an item does; things that belong to another window lead there.</summary>
        private void UseItem(BagItemDto s, int have)
        {
            var mon = P.team.Count > 0 ? P.team[0] : null;
            void Spend(int n = 1) => P.bagCounts[s.uid] = have - n;
            string use = s.usageType ?? "";
            if (mon != null && (s.name.Contains("Exp Shard") || use == "EUsageType_IncExpPool" || use == "EUsageType_PetBiggestExp"))
            {
                Spend();
                int exp = Mathf.Max(50, s.attr1), up = GameProgress.GainMonExp(mon, exp);
                Done($"{mon.name}: +{exp:N0} EXP{(up > 0 ? $", now Lv.{mon.level}" : "")}.");
                return;
            }
            if (mon != null && (use == "EUsageType_FettersExpUp" || s.category == "the_huu_nghi" || s.name.Contains(" Berry")))
            {
                Spend();
                int pts = use == "EUsageType_FettersExpUp" ? Mathf.Clamp(s.attr1, 10, 600) : 10 * Mathf.Max(1, s.quality);
                mon.intimacy += pts;
                Done($"{mon.name}: Bond +{pts}.");
                return;
            }
            if (use == "EUsageType_IncCoin") { Spend(); int g = Mathf.Max(1000, s.attr1); P.gold += g; Done($"+{g:N0} Gold."); return; }
            if (use == "EUsageType_IncRMB") { Spend(); int g = Mathf.Clamp(s.attr1, 10, 1000); P.diamonds += g; Done($"+{g:N0} Diamonds."); return; }
            if (use == "EUsageType_IncStrength") { Spend(); int g = Mathf.Clamp(s.attr1, 20, 200); P.stamina += g; Done($"+{g} stamina."); return; }
            if (s.category == "manh_pokemon" && s.name.EndsWith(" Shard"))
            {
                var pet = PokedexTable.Find(s.name.Substring(0, s.name.Length - 6));
                if (pet != null && ShardMons.Exists(x => x.pet == pet))
                {
                    _shardFocus = pet.petId;
                    _hud.OpenFeatureWindow("Shard");
                    return;
                }
                if (pet != null)
                {
                    int need = 10 + PokedexTable.RarityRank(pet.rarity) * 10;
                    if (have < need) { _hud.ShowToastMsg($"{need} shards call {pet.name}. You have {have}."); return; }
                    if (!GameProgress.AddPokemon(PokedexTable.Make(pet, Mathf.Max(5, P.level - 5), 0))) { _hud.ShowToastMsg("Your storage is full."); return; }
                    Spend(need);
                    Done($"{pet.name} answered the call!");
                    return;
                }
            }
            if (s.category == "da_tien_hoa" || s.category == "da_sao_uoc") { _hud.OpenFeatureWindow("Evolution"); return; }
            if (s.category == "trang_bi" || s.category == "ngoc_bo_tro") { _hud.OpenFeatureWindow("Accessory"); return; }
            if (s.category == "bi_truyen" || s.category == "dia_bi_truyen") { _hud.OpenFeatureWindow("Monster", 1); return; }
            if (s.quality <= 0 && s.category != "tieu_hao") { _hud.ShowToastMsg("This item is kept for exchanges. You can recycle or sell it."); return; }
            Spend();
            int gain = Mathf.Clamp(s.attr1, 60, 500);
            GameProgress.GainExp(gain);
            Done($"Used {s.name}: +{gain} trainer EXP.");
        }

        /// <summary>Talent: blue strip, hexagon tabs on a line, and one row per branch where hexagons follow each other by arrows.</summary>
        private void Talent()
        {
            var s = FullScreen(null, White);
            Plate(s, 0f, 0f, W, H, new Color(0.08f, 0.26f, 0.66f), new Color(0.34f, 0.12f, 0.58f));
            Cover(s, 0f, 90f, W, H - 90f, Art("4229073851"), new Color(1f, 1f, 1f, 0.35f));
            BlueHead(s, "TALENT", "Thiên Phú");
            Thread(s, 122f, 240f, Mathf.Min(250f, (H - 460f) / 2f), GetTabsForFeature("Talent"), new[] { "icon_tianfu", "icon_jinengshengji", "icon_guanjunlianmeng" }, true);

            var nodes = new List<TechNodeDto>();
            foreach (var n in AuthenticGameDataManager.CharacterExtra.techNodes ?? new TechNodeDto[0])
                if (n != null && n.branch / 100 == _tab + 1) nodes.Add(n);
            if (nodes.Count == 0) return;
            var rows = new List<int>();
            foreach (var n in nodes) if (!rows.Contains(n.branch)) rows.Add(n.branch);
            int Rank(TechNodeDto n) => P.techRanks.TryGetValue(n.id, out int r) ? r : 0;

            const float gx = 250f, infoW = 430f;
            float gw = W - gx - infoW - 56f, gh = H - 236f;
            Cutout(s, gx, 122f, gw, gh, new Color(0.06f, 0.42f, 0.56f, 0.62f), new Color(0.04f, 0.24f, 0.42f, 0.70f), new Color(0.45f, 0.90f, 1f), 3f, 24f, 24f);
            int sel = Picked("node" + _tab, nodes.Count);
            float rowH = Mathf.Max(206f, (gh - 32f - 12f * (rows.Count - 1)) / rows.Count);
            string[] label = { "Root", "Attack", "Defence", "Accuracy" };
            Grid(s, gx + 18f, 138f, gw - 22f, gh - 32f, rows.Count, 1, rowH, 12f, (c, r, cw) =>
            {
                var line = nodes.FindAll(n => n.branch == rows[r]);
                Plate(c, 0f, 0f, cw, rowH, new Color(0f, 0.10f, 0.22f, 0.45f), new Color(0f, 0.10f, 0.22f, 0.45f));
                // Diamond with the branch name
                Cutout(c, 14f, rowH / 2f - 70f, 140f, 140f, new Color(0.36f, 0.72f, 1f), new Color(0.12f, 0.34f, 0.80f), White, 3f, 70f, 70f);
                string cap = _tab == 0 && rows[r] % 100 < label.Length ? new[] { "Root", "Attack", "Defence", "Accuracy" }[rows[r] % 100] : _tab == 1 ? new[] { "Root", "Defence", "Attack" }[Mathf.Min(2, rows[r] % 100)] : rows[r] == 301 ? "Camp" : "Transport";
                Txt(c, 32f, rowH / 2f - 30f, 104f, 60f, cap, 22, White, TextAnchor.MiddleCenter, true, 11);
                float step = Mathf.Min(230f, (cw - 170f) / Mathf.Max(3, line.Count)), hx = Mathf.Min(116f, step - 74f), ny = (rowH - hx - 62f) / 2f;
                for (int i = 0; i < line.Count; i++)
                {
                    var n = line[i];
                    int idx = nodes.IndexOf(n), rk = Rank(n);
                    float x = 170f + i * step;
                    Plate(c, x, ny + hx / 2f - 8f, 26f, 16f, new Color(1f, 0.66f, 0.20f), new Color(0.95f, 0.45f, 0.08f));
                    Plate(c, x + 24f, ny + hx / 2f - 19f, 26f, 19f, new Color(1f, 0.66f, 0.20f), new Color(1f, 0.56f, 0.14f), 0f, 26f, 0f, 0f);
                    Plate(c, x + 24f, ny + hx / 2f, 26f, 19f, new Color(1f, 0.56f, 0.14f), new Color(0.95f, 0.45f, 0.08f), 0f, 0f, 26f, 0f);
                    var b = Box(c, x + 56f, ny, hx, hx + 62f, "Node");
                    Color rim = idx == sel ? Gold : rk > 0 ? Cyan : new Color(0.50f, 0.62f, 0.76f);
                    Cutout(b, 0f, 0f, hx, hx, rk > 0 ? new Color(0.12f, 0.44f, 0.78f) : new Color(0.16f, 0.22f, 0.36f), rk > 0 ? new Color(0.05f, 0.18f, 0.44f) : new Color(0.08f, 0.11f, 0.20f), rim, idx == sel ? 7f : 4f, hx / 2f, hx / 4f);
                    Img(b, hx * 0.22f, hx * 0.22f, hx * 0.56f, hx * 0.56f, Pic(n.iconKey, "icon_jinengshengji"), rk > 0 ? White : new Color(0.75f, 0.80f, 0.88f), true);
                    Txt(b, 0f, hx + 2f, hx, 28f, $"{rk}/{n.maxRank}", 22, rk > 0 ? Lime : White, TextAnchor.MiddleCenter);
                    Txt(b, -34f, hx + 30f, hx + 68f, 30f, n.name, 18, White, TextAnchor.MiddleCenter, true, 11);
                    Click(b, () => Pick("node" + _tab, idx));
                }
            });

            var t = nodes[sel];
            int rank = Rank(t);
            float ix = W - infoW - 28f;
            Cutout(s, ix, 122f, infoW, gh, new Color(0.10f, 0.20f, 0.52f, 0.92f), new Color(0.10f, 0.08f, 0.34f, 0.94f), new Color(0.55f, 0.80f, 1f), 3f, 24f, 24f);
            Cutout(s, ix + infoW / 2f - 80f, 150f, 160f, 160f, new Color(0.12f, 0.44f, 0.78f), new Color(0.05f, 0.18f, 0.44f), Gold, 6f, 80f, 40f);
            Img(s, ix + infoW / 2f - 46f, 184f, 92f, 92f, Pic(t.iconKey, "icon_jinengshengji"), null, true);
            Txt(s, ix + 20f, 322f, infoW - 40f, 46f, t.name, 31, Gold, TextAnchor.MiddleCenter);
            Txt(s, ix + 30f, 372f, infoW - 60f, 74f, t.desc, 22, White, TextAnchor.UpperCenter, false);
            Bar(s, ix + 40f, 456f, infoW - 80f, 24f, rank / (float)Mathf.Max(1, t.maxRank), Cyan, new Color(0.02f, 0.08f, 0.24f));
            Txt(s, ix + 40f, 486f, infoW - 80f, 36f, $"Rank {rank} / {t.maxRank}", 23, White, TextAnchor.MiddleCenter);
            Txt(s, ix + 40f, 526f, infoW - 80f, 36f, $"At max rank: +{t.maxVal}", 21, Lime, TextAnchor.MiddleCenter);
            var need = nodes.Find(m => m.id == t.preId);
            if (need != null) Txt(s, ix + 40f, 564f, infoW - 80f, 36f, $"Follows: {need.name}", 20, Soft, TextAnchor.MiddleCenter, false);
            int cost = t.maxCost * 200;
            float by = 122f + gh - 166f;
            Price(s, ix + 30f, by, infoW - 60f, 44f, "icon_jinbi", rank >= t.maxRank ? "—" : cost.ToString("N0"), 29, P.gold >= cost ? White : new Color(1f, 0.5f, 0.45f));
            Btn(s, ix + 60f, by + 56f, infoW - 120f, 82f, rank >= t.maxRank ? "Maxed" : "Talent +", Look.Yellow, () =>
            {
                if (rank >= t.maxRank) { _hud.ShowToastMsg("This talent is complete."); return; }
                if (need != null && Rank(need) < Mathf.Max(1, Mathf.Min(t.preRank, need.maxRank))) { _hud.ShowToastMsg($"First raise {need.name} to rank {Mathf.Max(1, Mathf.Min(t.preRank, need.maxRank))}."); return; }
                if (!PayGold(cost)) return;
                P.techRanks[t.id] = Mathf.Min(t.maxRank, rank + 1);
                Done($"Upgraded Tech [{t.name}] to Rank {P.techRanks[t.id]}!");
            }, 32);

            int spent = 0, most = 0;
            foreach (var n in nodes) { spent += Rank(n); most += n.maxRank; }
            Txt(s, gx + 20f, H - 92f, gw - 40f, 60f, $"Ranks learned in this tree: <color=#FFD94D>{spent}</color> / {most}", 26, White);
        }

        private static readonly string[] Gyms = { "3614761665", "1523711390", "2729442060", "884564411", "959425639", "976239386", "2292482950", "26095209" };

        /// <summary>Medals: slot list, a ring of light with the medal in the middle, medal bag right. Second page: gym challenges.</summary>
        private void Medal()
        {
            if (_tab == 1) { GymSkills(); return; }
            const float ww = 1480f, hh = 900f;
            var w = Win(ww, hh);
            Glass(w, 0f, 0f, ww, hh);
            Notch(w, ww / 2f, 0f, 460f, "Trainer Medals", "Huy Chương", 62f);
            CloseMetal(w, ww - 62f, -26f, 88f);
            var ms = AuthenticGameDataManager.CharacterExtra.medals;
            if (ms == null || ms.Length == 0) return;
            int sel = Picked("medal", ms.Length);
            int Lv(TrainerMedalDto m) => P.medalRanks.TryGetValue(m.id, out int l) ? l : 1;
            for (int i = 0; i < ms.Length; i++)
            {
                int idx = i;
                bool on = i == sel;
                var b = Cutout(w, 32f, 92f + i * 128f, 300f, 114f, on ? new Color(1f, 0.86f, 0.38f) : new Color(0.12f, 0.48f, 0.56f), on ? new Color(0.88f, 0.52f, 0.08f) : new Color(0.05f, 0.27f, 0.34f), on ? White : GlassRim, 3f, 16f, 16f);
                Img(b, 14f, 12f, 90f, 90f, Pic(ms[i].iconKey, "icon_huizhang"), null, true);
                Txt(b, 114f, 14f, 174f, 50f, ms[i].name, 23, on ? GoldText : White);
                Txt(b, 114f, 62f, 174f, 36f, $"Lv.{Lv(ms[i])}", 22, on ? GoldText : Gold);
                Click(b, () => Pick("medal", idx));
            }
            Btn(w, 32f, hh - 110f, 300f, 78f, "Gym Skills", Look.Cyan, () => GoTab(1), 28);

            var m = ms[sel];
            int lv = Lv(m);
            const float cx = 640f, cy = 400f;
            Img(w, cx - 290f, cy - 290f, 580f, 580f, Disc, new Color(0.02f, 0.30f, 0.38f, 0.55f));
            Img(w, cx - 290f, cy - 290f, 580f, 580f, Ring, new Color(0.35f, 0.95f, 1f, 0.35f));
            Img(w, cx - 222f, cy - 222f, 444f, 444f, Ring, new Color(0.35f, 0.95f, 1f, 0.7f));
            Medallion(w, cx - 130f, cy - 130f, 260f, Pic(m.iconKey, "icon_huizhang"), new Color(0.03f, 0.18f, 0.25f), Gold);
            // The six nodes light up one after the other on the way to Lv.100
            for (int i = 0; i < 6; i++)
            {
                float a = (i * 60f - 90f) * Mathf.Deg2Rad, nx = cx + Mathf.Cos(a) * 236f, ny = cy + Mathf.Sin(a) * 236f;
                int at = i == 0 ? 1 : i * 20;
                bool lit = lv >= at;
                Cutout(w, nx - 46f, ny - 46f, 92f, 92f, lit ? new Color(0.98f, 0.66f, 0.18f) : new Color(0.08f, 0.26f, 0.33f), lit ? new Color(0.70f, 0.34f, 0.04f) : new Color(0.03f, 0.14f, 0.19f), lit ? White : GlassRim, 4f, 46f, 23f);
                Txt(w, nx - 40f, ny - 30f, 80f, 60f, at.ToString(), 28, lit ? White : Soft, TextAnchor.MiddleCenter);
            }
            Txt(w, 380f, 704f, 520f, 40f, $"Attribute  +{m.attrExt * lv}  <color=#58FF88>→ +{m.attrExt * (lv + 1)}</color>", 25, White, TextAnchor.MiddleCenter);
            Price(w, 440f, 748f, 400f, 38f, "icon_jinbi", "5,000", 26, P.gold >= 5000 ? White : new Color(1f, 0.5f, 0.45f));
            Btn(w, cx - 170f, 792f, 340f, 80f, lv >= 100 ? "Maxed" : "Polish", Look.Yellow, () =>
            {
                if (!PayGold(5000)) return;
                P.medalRanks[m.id] = lv + 1;
                Done($"{m.name} upgraded to Lv.{lv + 1}!", false);
            }, 32);

            const float bx = 966f, bw = ww - bx - 34f;
            Cutout(w, bx, 92f, bw, hh - 124f, new Color(0f, 0.13f, 0.18f, 0.85f), new Color(0f, 0.09f, 0.13f, 0.85f), new Color(0.18f, 0.55f, 0.62f), 2f, 16f, 16f);
            Plate(w, bx + 60f, 92f, bw - 120f, 56f, new Color(1f, 0.84f, 0.36f), new Color(0.90f, 0.52f, 0.08f), 0f, 0f, 30f, 30f);
            Txt(w, bx + 90f, 92f, bw - 180f, 54f, "Medal Case", 27, GoldText, TextAnchor.MiddleCenter);
            float sl = (bw - 80f) / 3f;
            for (int i = 0; i < 6; i++)
            {
                float x = bx + 24f + i % 3 * (sl + 16f), y = 166f + i / 3 * (sl + 48f);
                if (i >= ms.Length) { Cutout(w, x, y, sl, sl, new Color(0f, 0.10f, 0.14f), new Color(0f, 0.06f, 0.10f), new Color(0.16f, 0.42f, 0.48f), 2f, 12f, 12f); continue; }
                int idx = i;
                var b = Box(w, x, y, sl, sl + 38f, "Case");
                Slot(b, 0f, 0f, sl, ms[i].iconKey, ms[i].rarity + 2, "icon_huizhang");
                if (i == sel) Brackets(b, -4f, -4f, sl + 8f, sl + 8f, 30f, 5f, Cyan);
                Txt(b, -6f, sl + 4f, sl + 12f, 32f, $"Lv.{Lv(ms[i])}", 20, White, TextAnchor.MiddleCenter);
                Click(b, () => Pick("medal", idx));
            }
            float ty = 166f + 2f * (sl + 48f) + 6f;
            Txt(w, bx + 24f, ty, bw - 48f, 42f, m.name, 28, Gold);
            Txt(w, bx + 24f, ty + 46f, bw - 48f, hh - ty - 92f, m.desc, 22, White, TextAnchor.UpperLeft, false);
        }

        private void GymSkills()
        {
            var s = FullScreen(null, White);
            Plate(s, 0f, 0f, W, H, new Color(0.08f, 0.26f, 0.66f), new Color(0.34f, 0.12f, 0.58f));
            Cover(s, 0f, 90f, W, H - 90f, Art("4229073851"), new Color(1f, 1f, 1f, 0.35f));
            BlueHead(s, "GYM SKILLS", "Khiêu Chiến Võ Đài");
            var gs = AuthenticGameDataManager.Menu.gymSkills;
            if (gs == null || gs.Length == 0) return;
            const int per = 4;
            int pages = (gs.Length + per - 1) / per, page = Picked("gym", pages);

            float d = Mathf.Min(W * 0.33f, H - 420f), cx = W * 0.215f, cy = H / 2f - 10f, hw = d * 0.9f;
            Cutout(s, cx - hw / 2f - 14f, cy - d / 2f - 16f, hw + 28f, d + 32f, new Color(0.60f, 0.86f, 1f), new Color(0.22f, 0.44f, 0.92f), White, 3f, (hw + 28f) / 2f, (d + 32f) / 4f);
            var cut = Cutout(s, cx - hw / 2f, cy - d / 2f, hw, d, White, White, White, 0f, hw / 2f, d / 4f);
            cut.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            Cover(cut, 0f, 0f, hw, d, Art(Gyms[page % Gyms.Length]));
            Plate(s, cx - 210f, cy + d / 2f - 46f, 420f, 72f, new Color(0.06f, 0.16f, 0.46f, 0.95f), new Color(0.03f, 0.08f, 0.28f, 0.95f), 0f, 0f, 36f, 36f);
            Txt(s, cx - 170f, cy + d / 2f - 46f, 340f, 70f, $"Gym {page + 1}", 38, Gold, TextAnchor.MiddleCenter);
            Arrow(s, cx - hw / 2f - 84f, cy - 50f, 74f, 100f, false, page > 0 ? () => Pick("gym", page - 1) : (Action)null);
            Arrow(s, cx + hw / 2f + 10f, cy - 50f, 74f, 100f, true, page < pages - 1 ? () => Pick("gym", page + 1) : (Action)null);
            Txt(s, cx - 260f, cy + d / 2f + 34f, 520f, 40f, $"{page + 1} / {pages}", 25, White, TextAnchor.MiddleCenter);
            Btn(s, cx - 150f, H - 116f, 300f, 78f, "Medals", Look.Cyan, () => GoTab(0), 28);

            float x = W * 0.43f, w = W - x - 40f, h = (H - 150f - 3f * 18f) / per;
            for (int i = 0; i < per && page * per + i < gs.Length; i++)
            {
                var g = gs[page * per + i];
                float y = 122f + i * (h + 18f);
                Cutout(s, x, y, w, h, new Color(0.14f, 0.40f, 0.86f, 0.94f), new Color(0.12f, 0.14f, 0.50f, 0.95f), new Color(0.55f, 0.82f, 1f), 3f, 18f, 18f);
                float ic = Mathf.Min(h - 44f, 150f);
                Medallion(s, x + 24f, y + (h - ic) / 2f, ic, Pic("icon_daoguanjineng"), new Color(0.05f, 0.12f, 0.38f), Gold);
                float tx = x + ic + 50f;
                int glv = GameProgress.Total("gymskill:" + g.id), gcost = g.coin * (glv + 1);
                Txt(s, tx, y + 16f, 420f, 46f, $"Rank {g.rank}   <size=24><color=#FFD94D>Lv.{glv}/10</color></size>", 33, White);
                Stars(s, tx, y + 62f, 28f, i + 1, Gold);
                var parts = new List<string>();
                foreach (var (n, v) in new[] { ("HP", g.hp), ("ATK", g.atk), ("DEF", g.def), ("SP.ATK", g.spatk), ("SP.DEF", g.spdef), ("Speed", g.spd) })
                    if (v > 0) parts.Add($"{n} <color=#58FF88>+{v:N0}</color>");
                Txt(s, tx, y + h - 78f, w - ic - 330f, 44f, string.Join("   ", parts), 26, White);
                Price(s, x + w - 270f, y + h / 2f - 74f, 240f, 44f, "icon_jinbi", glv >= 10 ? "—" : gcost.ToString("N0"), 28, P.gold >= gcost ? White : new Color(1f, 0.5f, 0.45f));
                Btn(s, x + w - 262f, y + h / 2f - 14f, 230f, 78f, glv >= 10 ? "Maxed" : "Study", GameProgress.Total("gymwin") >= page ? Look.Yellow : Look.Dark, () =>
                {
                    if (GameProgress.Total("gymwin") < page) { _hud.ShowToastMsg($"Win {page} gym badge(s) first."); return; }
                    if (glv >= 10) { _hud.ShowToastMsg("This gym skill is complete."); return; }
                    if (!PayGold(gcost)) return;
                    GameProgress.Count("gymskill:" + g.id);
                    Done($"Gym skill rank {g.rank} is now Lv.{glv + 1}.");
                }, 31);
            }
        }

        #endregion

        #region Adventure

        /// <summary>Adventure: the region fills the screen; stage list with gold stars left, stage sheet right.</summary>
        private void Adventure()
        {
            string[] tabs = GetTabsForFeature("Adventure");
            var chs = new List<StoryChapterDto>();
            var trips = AuthenticGameDataManager.StoryQuests.legendTrips;
            int sel = 0;
            if (_jump != null)
            {
                _picked["ch" + _jump.Value.tab] = _jump.Value.at;
                _picked["st" + _jump.Value.chapter] = _jump.Value.stage;
                _jump = null;
            }
            if (_tab < 2)
            {
                foreach (var c in AuthenticGameDataManager.StoryQuests.chapters ?? new StoryChapterDto[0])
                    if (c != null && c.chapterNum <= 14 == (_tab == 0)) chs.Add(c);
                sel = Picked("ch" + _tab, chs.Count);
            }
            else if (_tab == 2) sel = Picked("ch2", trips?.Length ?? 0);

            var s = FullScreen(Art(Scenes[(sel + _tab * 5) % Scenes.Length]), White);
            Plate(s, 0f, H - 190f, W, 190f, Color.clear, new Color(0f, 0f, 0f, 0.75f));
            float sheetW = Mathf.Min(680f, W - 780f), x = W - sheetW - 46f;
            const float y = 104f, lx = 34f, lw = 560f;
            float h = H - 232f;
            Glass(s, lx, y, lw, h);
            Glass(s, x, y, sheetW, h);
            void Fact(int row, string cap, string val)
            {
                Plate(s, x + 34f, y + 92f + row * 60f, sheetW - 68f, 52f, new Color(0f, 0.09f, 0.14f, 0.75f), new Color(0f, 0.09f, 0.14f, 0.75f), 0f, 0f, 22f, 0f);
                Txt(s, x + 52f, y + 92f + row * 60f, 230f, 52f, cap, 22, Soft);
                Txt(s, x + 250f, y + 92f + row * 60f, sheetW - 310f, 52f, val, 24, White, TextAnchor.MiddleRight);
            }

            if (_tab < 2 && chs.Count > 0) Chapter(s, chs, sel, lx, y, lw, h, x, sheetW);
            else
            {
                int count = _tab == 2 ? trips?.Length ?? 0 : CityMaps.Length;
                Notch(s, lx + lw / 2f, y, 420f, tabs[_tab]);
                Grid(s, lx + 26f, y + 84f, lw - 40f, h - 110f, count, 1, 100f, 10f, (c, i, cw) =>
                {
                    bool on = _tab == 2 && i == sel;
                    StageRow(c, cw, 100f, on);
                    Txt(c, 20f, 0f, 70f, 100f, (i + 1).ToString(), 40, on ? Gold : Soft, TextAnchor.MiddleCenter);
                    Txt(c, 104f, 12f, cw - 126f, 44f, _tab == 2 ? trips[i].name : CityMaps[i].name, 26, White);
                    Txt(c, 104f, 56f, cw - 126f, 32f, _tab == 2 ? $"Movie {trips[i].chapterNum}" : CityMaps[i].note, 19, Soft, TextAnchor.MiddleLeft, false);
                    if (_tab == 3) Click(c, () => MapSceneLoader.LoadMap(CityMaps[i].scene));
                    else Click(c, () => Pick("ch2", i));
                });
                if (_tab == 2 && count > 0)
                {
                    var mv = trips[sel];
                    Notch(s, x + sheetW / 2f, y, sheetW - 120f, mv.name);
                    Txt(s, x + 38f, y + 86f, sheetW - 76f, h - 340f, mv.desc, 24, White, TextAnchor.UpperLeft, false);
                    Txt(s, x + 38f, y + h - 246f, sheetW - 76f, 36f, $"Rewards     <size=20><color=#CFE6EC>Suggested power {40000 + sel * 14000:N0}   ·   12 stamina{(GameProgress.Total("trip:" + mv.id) > 0 ? "   ·   Finished" : "")}</color></size>", 24, Cyan);
                    Slot(s, x + 38f, y + h - 206f, 92f, "icon_zuanshi", 5);
                    Txt(s, x + 140f, y + h - 206f, 120f, 92f, "x50", 26, White);
                    Slot(s, x + 260f, y + h - 206f, 92f, "icon_jinbi", 4);
                    Txt(s, x + 362f, y + h - 206f, 180f, 92f, "x20,000", 26, White);
                    Btn(s, x + sheetW / 2f - 180f, y + h - 100f, 360f, 78f, "Enter Story", Look.Yellow, () =>
                    {
                        int at = sel, need = 40000 + at * 14000;
                        bool first = GameProgress.Total("trip:" + mv.id) == 0;
                        if (at > 0 && GameProgress.Total("trip:" + trips[at - 1].id) == 0) { _hud.ShowToastMsg("Finish the movie before this one first."); return; }
                        if (P.stamina < 12) { _hud.OpenFeatureWindow("Stamina"); return; }
                        P.stamina -= 12;
                        Fight(Encounters.Waves(mv.name, mv.id, need, 3, Mathf.Min(3, 1 + at / 9), 1 + at % 8), e =>
                        {
                            if (!e.win) return new Loot { gold = 1500 };
                            GameProgress.Count("trip:" + mv.id);
                            var l = new Loot { gold = 20000, diamonds = first ? 50 : 0, exp = 260, monExp = 400 + at * 40 };
                            Drops(l, new System.Random(), 2, 4);
                            return l;
                        });
                    }, 31);
                }
                else if (_tab == 3)
                {
                    Vector3 pos = _player != null ? _player.transform.position : Vector3.zero;
                    Notch(s, x + sheetW / 2f, y, 420f, "You are here");
                    Fact(0, "City", _mapName);
                    Fact(1, "Position", $"{pos.x:F1}, {pos.y:F1}, {pos.z:F1}");
                    Txt(s, x + 38f, y + 240f, sheetW - 76f, 170f, "Choose a city on the left to travel there. Tap any character in the city to talk and accept quests.", 24, White, TextAnchor.UpperLeft, false);
                    Btn(s, x + sheetW / 2f - 180f, y + h - 100f, 360f, 78f, "Reset Camera", Look.Cyan, () =>
                    {
                        if (_camera != null) _camera.ResetZoom();
                        _hud.ShowToastMsg("Camera reset to original UE3 default.");
                    }, 27);
                }
            }

            for (int i = 0; i < tabs.Length; i++)
            {
                int t = i;
                bool on = i == _tab;
                var b = Plate(s, 34f + i * 266f, H - 100f, 274f, 76f, on ? new Color(1f, 0.86f, 0.38f) : new Color(0.12f, 0.50f, 0.58f), on ? new Color(0.88f, 0.52f, 0.08f) : new Color(0.05f, 0.27f, 0.34f), 28f, 0f, 28f, 0f);
                Txt(b, 28f, 0f, 218f, 76f, tabs[i], 27, on ? GoldText : White, TextAnchor.MiddleCenter);
                if (!on) Click(b, () => GoTab(t));
            }
            Wallet(s, W - 540f, 26f, new Color(0f, 0.08f, 0.14f, 0.8f));
            CloseMetal(s, W - 108f, 10f, 88f);
        }

        private static void StageRow(RectTransform c, float w, float h, bool on)
        {
            Plate(c, 0f, 0f, w, h, on ? new Color(0.16f, 0.58f, 0.68f) : new Color(0.03f, 0.22f, 0.29f), on ? new Color(0.07f, 0.36f, 0.46f) : new Color(0.02f, 0.14f, 0.19f));
            if (!on) return;
            Img(c, 2f, h / 2f - 32f, 26f, 64f, Piece("GameData/Team/team_kuohao", 0f));
            Img(c, w - 28f, h / 2f - 32f, 26f, 64f, Piece("GameData/Team/team_kuohao02", 0f));
        }

        /// <summary>Stage list of one chapter and the sheet of the chosen stage.</summary>
        private void Chapter(RectTransform s, List<StoryChapterDto> chs, int sel, float lx, float y, float lw, float h, float x, float sheetW)
        {
            var ch = chs[sel];
            string Key(int n) => $"Stage_{ch.id}_{n}";
            int cleared = 0;
            while (cleared < ch.totalStages && P.claimedKeys.Contains(Key(cleared + 1))) cleared++;
            int st = _picked.ContainsKey("st" + ch.id) ? Picked("st" + ch.id, ch.totalStages) : Mathf.Min(cleared, ch.totalStages - 1);
            string Kind(int n) => n < ch.normalCount ? "Normal" : n < ch.normalCount + ch.eliteCount ? "Elite" : "Master";

            Arrow(s, lx + 22f, y + 16f, 44f, 62f, false, sel > 0 ? () => Pick("ch" + _tab, sel - 1) : (Action)null);
            Arrow(s, lx + lw - 66f, y + 16f, 44f, 62f, true, sel < chs.Count - 1 ? () => Pick("ch" + _tab, sel + 1) : (Action)null);
            Txt(s, lx + 80f, y + 10f, lw - 160f, 46f, $"Chapter {ch.chapterNum}: {ch.name}", 29, Gold, TextAnchor.MiddleCenter);
            Txt(s, lx + 80f, y + 54f, lw - 160f, 30f, $"Unlocks at Lv.{ch.unlockLevel}", 20, P.level >= ch.unlockLevel ? Soft : new Color(1f, 0.55f, 0.48f), TextAnchor.MiddleCenter, false);
            // Chest bar of the chapter
            Bar(s, lx + 34f, y + 108f, lw - 150f, 24f, cleared / (float)Mathf.Max(1, ch.totalStages), Gold, new Color(0f, 0.08f, 0.12f));
            Txt(s, lx + 34f, y + 107f, lw - 150f, 26f, $"{cleared} / {ch.totalStages}", 20, White, TextAnchor.MiddleCenter);
            string box = $"Chest_{ch.id}";
            bool full = cleared >= ch.totalStages, taken = P.claimedKeys.Contains(box);
            var chest = Box(s, lx + lw - 108f, y + 82f, 78f, 78f, "Chest");
            Img(chest, 0f, 0f, 78f, 78f, _hud.GetSprite("icon_dalibao"), full && !taken ? White : new Color(0.55f, 0.60f, 0.68f), true);
            Click(chest, () =>
            {
                if (!full || taken) { _hud.ShowToastMsg(taken ? "Chapter chest already opened." : "Clear every stage to open the chapter chest."); return; }
                P.claimedKeys.Add(box);
                P.diamonds += ch.rewardRmb * 5;
                Done($"Chapter chest: +{ch.rewardRmb * 5} Diamonds!");
            });
            Grid(s, lx + 26f, y + 168f, lw - 40f, h - 194f, ch.totalStages, 1, 84f, 8f, (c, i, cw) =>
            {
                bool on = i == st, ok = i < cleared, open = i <= cleared;
                StageRow(c, cw, 84f, on);
                Txt(c, 40f, 0f, 180f, 84f, $"Stage {i + 1}", 27, open ? White : new Color(0.55f, 0.66f, 0.72f));
                Txt(c, 206f, 0f, 90f, 84f, Kind(i), 19, Kind(i) == "Normal" ? Soft : Kind(i) == "Elite" ? new Color(0.80f, 0.60f, 1f) : new Color(1f, 0.62f, 0.40f), TextAnchor.MiddleCenter, false);
                int st4 = GameProgress.Stars(ch.id, i + 1);
                if (open) Txt(c, cw - 186f, 0f, 160f, 84f, $"<color=#FFD94D>{new string('★', Mathf.Min(4, st4))}</color><color=#52687A>{new string('★', 4 - Mathf.Min(4, st4))}</color>", 33, White, TextAnchor.MiddleRight);
                else Img(c, cw - 80f, 22f, 40f, 40f, Piece("GameData/Team/team_lock_02", 0f), null, true);
                Click(c, () => Pick("st" + ch.id, i));
            });

            bool done = st < cleared;
            bool may = st <= cleared && P.level >= ch.unlockLevel;
            var foes = Encounters.Stage(ch, st + 1);
            int enemy = Encounters.PowerOf(foes[foes.Count - 1]);
            bool hard = Kind(st) != "Normal";
            string tries = $"stage:{ch.id}:{st + 1}";
            int left = 5 - GameProgress.Today(tries);
            Notch(s, x + sheetW / 2f, y, 360f, $"Stage {st + 1}");
            Txt(s, x + 38f, y + 76f, sheetW - 76f, 40f, $"{Kind(st)} stage of {ch.name}   ·   Enemy power <color={(Encounters.MyPower() >= enemy ? "#58FF88" : "#FF8A80")}>{enemy:N0}</color>", 23, White, TextAnchor.MiddleCenter);
            Plate(s, x + 34f, y + 128f, sheetW - 68f, 104f, new Color(0f, 0.09f, 0.14f, 0.75f), new Color(0f, 0.09f, 0.14f, 0.75f));
            Txt(s, x + 50f, y + 132f, 130f, 96f, "Team", 25, Cyan);
            float hd = Mathf.Min(80f, (sheetW - 230f) / 6f - 6f);
            for (int i = 0; i < Mathf.Min(6, P.team.Count); i++)
                Medallion(s, x + 160f + i * (hd + 6f), y + 180f - hd / 2f, hd, Pic(P.team[i].iconKey, "icon_chongwu"), new Color(0.03f, 0.16f, 0.22f), Gold);
            float ry = y + 246f;
            Txt(s, x + 38f, ry, 300f, 38f, done ? "Rewards" : "First clear", 25, Cyan);
            Slot(s, x + 38f, ry + 44f, 104f, "icon_jinbi", 4);
            Txt(s, x + 28f, ry + 150f, 124f, 30f, "x15,000", 21, White, TextAnchor.MiddleCenter);
            Slot(s, x + 162f, ry + 44f, 104f, "icon_exp", 3);
            Txt(s, x + 152f, ry + 150f, 124f, 30f, "x350", 21, White, TextAnchor.MiddleCenter);
            if (!done)
            {
                Slot(s, x + 286f, ry + 44f, 104f, "icon_zuanshi", 5);
                Txt(s, x + 276f, ry + 150f, 124f, 30f, $"x{ch.rewardRmb}", 21, White, TextAnchor.MiddleCenter);
            }
            if (!string.IsNullOrEmpty(ch.rewardPetName))
            {
                Slot(s, x + 410f, ry + 44f, 104f, PetIcon(ch.rewardPetName), 6, "icon_chongwu");
                Txt(s, x + 392f, ry + 150f, 140f, 30f, ch.rewardPetName, 20, Gold, TextAnchor.MiddleCenter);
            }
            float py = y + h - 236f;
            Plate(s, x + 34f, py, sheetW - 68f, 58f, new Color(0f, 0.09f, 0.14f, 0.75f), new Color(0f, 0.09f, 0.14f, 0.75f));
            Txt(s, x + 50f, py, sheetW - 290f, 58f, $"Battle power  <color=#FFD94D>{Encounters.MyPower():N0}</color>", 25, White);
            Btn(s, x + sheetW - 220f, py - 4f, 180f, 66f, "Team", Look.Cyan, () => _hud.OpenFeatureWindow("Team"), 26);
            Img(s, x + 38f, y + h - 166f, 44f, 44f, Pic("icon_NengLiangJieJing", "icon_exp"), null, true);
            Txt(s, x + 90f, y + h - 166f, sheetW - 130f, 44f, $"Stamina  <color=#58FF88>{P.stamina}</color>   ·   6 a battle{(hard ? $"   ·   {left}/5 today" : "")}", 23, White);

            void Fight(int times)
            {
                if (times > 1 && !done) { _hud.ShowToastMsg("Clear the stage once before sweeping it."); return; }
                if (!may) { _hud.ShowToastMsg(P.level < ch.unlockLevel ? $"Requires Trainer Lv.{ch.unlockLevel}." : "Clear the earlier stages first."); return; }
                if (hard && left < times) { _hud.ShowToastMsg($"{left} attempts left today on this stage."); return; }
                if (P.stamina < 6 * times) { _hud.OpenFeatureWindow("Stamina"); return; }
                P.stamina -= 6 * times;
                if (hard) GameProgress.Count(tries, times);
                int n = st + 1, grade = Kind(st) == "Normal" ? 2 : Kind(st) == "Elite" ? 3 : 4;
                Loot One(bool firstTime)
                {
                    GameProgress.Count("stage");
                    if (grade == 3) GameProgress.Count("elite");
                    if (grade == 4) GameProgress.Count("master");
                    var l = new Loot { gold = 15000, exp = 350, monExp = 60 + Encounters.StageLevel(ch, n) * 12, diamonds = firstTime ? ch.rewardRmb : 0 };
                    Drops(l, new System.Random(UnityEngine.Random.Range(1, 1 << 28)), 1, grade);
                    return l;
                }
                if (times > 1)
                {
                    var all = new List<Loot>();
                    for (int i = 0; i < times; i++) all.Add(One(false));
                    GameProgress.Count("sweep", times);
                    ShowSweep(all, $"{ch.name} {n}");
                    return;
                }
                AuthenticFeatureWindowBuilder self = this;
                self.Fight(Encounters.StageBattle(ch, n), e =>
                {
                    if (!e.win) return new Loot { gold = 1000, note = "Stage not cleared" };
                    bool firstTime = !P.claimedKeys.Contains(Key(n));
                    P.claimedKeys.Add(Key(n));
                    GameProgress.Best("star:" + GameProgress.StageKey(ch.id, n), e.Stars);
                    var l = One(firstTime);
                    _picked.Remove("st" + ch.id);
                    if (firstTime && n == ch.totalStages)
                    {
                        var pet = PokedexTable.Find(ch.rewardPetName);
                        if (pet != null) l.caught = PokedexTable.Make(pet, Mathf.Max(5, P.level - 5), 1);
                    }
                    if (n < ch.totalStages)
                    {
                        l.nextLabel = "Next stage";
                        l.next = () => { _picked["st" + ch.id] = n; Reopen(); };
                    }
                    return l;
                });
            }
            float bw = (sheetW - 96f) / 3.4f;
            Btn(s, x + 34f, y + h - 102f, bw, 78f, "Sweep x10", done ? Look.Cyan : Look.Dark, () => Fight(10), 25);
            Btn(s, x + 48f + bw, y + h - 102f, bw, 78f, "Sweep x3", done ? Look.Cyan : Look.Dark, () => Fight(3), 25);
            Btn(s, x + 62f + 2f * bw, y + h - 102f, bw * 1.4f, 78f, "Enter", may ? Look.Yellow : Look.Dark, () => Fight(1), 33);
        }

        #endregion
    }
}
