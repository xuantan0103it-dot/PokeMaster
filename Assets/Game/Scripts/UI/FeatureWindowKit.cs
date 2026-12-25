using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using PokeMaster.Data;
using PokeMaster.Network;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PokeMaster.UI
{
    /// <summary>
    /// Four-sided shape with a vertical gradient. Each corner can be pulled inwards, which gives the slanted plates,
    /// notched titles and light beams of the original windows without needing a picture for each.
    /// </summary>
    public class SlantedPlate : MaskableGraphic
    {
        public Color bottomColor = Color.white;
        /// <summary>Horizontal inset of the top-left, top-right, bottom-right and bottom-left corner.</summary>
        public Vector4 insets;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = GetPixelAdjustedRect();
            vh.AddVert(new Vector3(r.xMin + insets.w, r.yMin), bottomColor, Vector2.zero);
            vh.AddVert(new Vector3(r.xMin + insets.x, r.yMax), color, Vector2.up);
            vh.AddVert(new Vector3(r.xMax - insets.y, r.yMax), color, Vector2.one);
            vh.AddVert(new Vector3(r.xMax - insets.z, r.yMin), bottomColor, Vector2.right);
            vh.AddTriangle(0, 1, 2);
            vh.AddTriangle(2, 3, 0);
        }
    }

    /// <summary>Forwards horizontal drags, used to turn the 3D Pokémon.</summary>
    public class DragSpinner : MonoBehaviour, IDragHandler
    {
        public Action<float> onDrag;
        public void OnDrag(PointerEventData e) => onDrag?.Invoke(e.delta.x);
    }

    /// <summary>
    /// Drawing kit for <see cref="AuthenticFeatureWindowBuilder"/>. Everything is placed from the top-left corner of its
    /// parent, so a window can be laid out directly on top of the original artwork.
    /// </summary>
    public partial class AuthenticFeatureWindowBuilder
    {
        private static readonly Color White = Color.white;
        private static readonly Color Ink = new Color(0.22f, 0.13f, 0.08f);
        private static readonly Color Soft = new Color(0.78f, 0.87f, 0.96f);
        private static readonly Color Gold = new Color(1f, 0.85f, 0.35f);
        private static readonly Color Cyan = new Color(0.45f, 0.93f, 1f);
        private static readonly Color Lime = new Color(0.50f, 1f, 0.55f);

        private enum Look { Yellow, Cyan, Orange, Green, Red, Purple, Blue, Dark, Done }

        private static readonly Dictionary<string, Sprite> _art = new Dictionary<string, Sprite>();
        private static Sprite _disc, _ring;

        #region Sprites

        /// <summary>Original full-window artwork, stored under its original package id.</summary>
        private static Sprite Art(string id) => Piece("GameData/Windows/" + id, 0f);

        /// <summary>Loads a sprite; with a border it is cut into nine parts so it can stretch.</summary>
        private static Sprite Piece(string path, float border)
        {
            string key = path + "|" + border;
            if (_art.TryGetValue(key, out var sp) && sp != null) return sp;
            var tex = Resources.Load<Texture2D>(path);
            if (tex == null) return null;
            sp = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, Vector4.one * border);
            _art[key] = sp;
            return sp;
        }

        private static Sprite Crop(string id, float x, float y, float w, float h)
        {
            string key = $"{id}|{x},{y},{w},{h}";
            if (_art.TryGetValue(key, out var sp) && sp != null) return sp;
            var tex = Resources.Load<Texture2D>("GameData/Windows/" + id);
            if (tex == null) return null;
            sp = Sprite.Create(tex, new Rect(x, tex.height - y - h, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            _art[key] = sp;
            return sp;
        }

        private static Sprite Disc => _disc != null ? _disc : (_disc = Round(0f));
        private static Sprite Ring => _ring != null ? _ring : (_ring = Round(0.86f));

        private static Sprite Round(float hole)
        {
            const int n = 256;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            var px = new Color32[n * n];
            const float r = n / 2f - 1f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - n / 2f) * (x + 0.5f - n / 2f) + (y + 0.5f - n / 2f) * (y + 0.5f - n / 2f));
                    float a = Mathf.Clamp01(r - d + 0.5f);
                    if (hole > 0f) a *= Mathf.Clamp01(d - r * hole + 0.5f);
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            var sp = Sprite.Create(tex, new Rect(0f, 0f, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sp.hideFlags = HideFlags.HideAndDontSave;
            return sp;
        }

        private Sprite Pic(string key, string fallback = "icon_huodong")
        {
            Sprite sp = string.IsNullOrEmpty(key) ? null : AuthenticGameDataManager.GetSprite(key) ?? _hud.GetSprite(key);
            return sp != null ? sp : _hud.GetSprite(fallback);
        }

        #endregion

        #region Boxes, pictures and text

        private static RectTransform Box(Transform p, float x, float y, float w, float h, string name = "Box")
        {
            var go = new GameObject(name);
            go.transform.SetParent(p, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        private static Image Img(Transform p, float x, float y, float w, float h, Sprite sp, Color? tint = null, bool keepShape = false)
        {
            var img = Box(p, x, y, w, h, "Image").gameObject.AddComponent<Image>();
            img.sprite = sp;
            img.color = sp == null && tint == null ? Color.clear : (tint ?? White);
            img.preserveAspect = keepShape;
            img.raycastTarget = false;
            return img;
        }

        /// <summary>Picture that fills the box completely; whatever does not fit is cut off.</summary>
        private static void Cover(Transform p, float x, float y, float w, float h, Sprite sp, Color? tint = null)
        {
            var mask = Box(p, x, y, w, h, "Cover");
            mask.gameObject.AddComponent<RectMask2D>();
            if (sp == null) return;
            float k = Mathf.Max(w / sp.rect.width, h / sp.rect.height);
            float iw = sp.rect.width * k, ih = sp.rect.height * k;
            Img(mask, (w - iw) / 2f, (h - ih) / 2f, iw, ih, sp, tint);
        }

        private static RectTransform Panel(Transform p, float x, float y, float w, float h, Color c, float corner = 1f)
        {
            var rt = Box(p, x, y, w, h, "Panel");
            var img = FeatureWindowStyle.Fill(rt.gameObject, c);
            img.pixelsPerUnitMultiplier = corner;
            img.raycastTarget = false;
            return rt;
        }

        /// <summary>Panel with a coloured outline.</summary>
        private static RectTransform Edged(Transform p, float x, float y, float w, float h, Color fill, Color edge, float line = 3f, float corner = 1f)
        {
            Panel(p, x, y, w, h, edge, corner);
            return Panel(p, x + line, y + line, w - 2f * line, h - 2f * line, fill, corner * 1.1f);
        }

        private static Image Flat(Transform p, float x, float y, float w, float h, Color c)
        {
            var img = Box(p, x, y, w, h, "Flat").gameObject.AddComponent<Image>();
            img.color = c;
            img.raycastTarget = false;
            return img;
        }

        private static RectTransform Plate(Transform p, float x, float y, float w, float h, Color top, Color bottom, float tl = 0f, float tr = 0f, float br = 0f, float bl = 0f)
        {
            var rt = Box(p, x, y, w, h, "Plate");
            var g = rt.gameObject.AddComponent<SlantedPlate>();
            g.color = top;
            g.bottomColor = bottom;
            g.insets = new Vector4(tl, tr, br, bl);
            g.raycastTarget = false;
            return rt;
        }

        private static void Line(Transform p, float x1, float y1, float x2, float y2, float thick, Color c)
        {
            float len = Vector2.Distance(new Vector2(x1, y1), new Vector2(x2, y2));
            var rt = Flat(p, x1, y1, len, thick, c).rectTransform;
            rt.pivot = new Vector2(0f, 0.5f);
            rt.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Atan2(y2 - y1, x2 - x1) * Mathf.Rad2Deg);
        }

        private Text Txt(Transform p, float x, float y, float w, float h, string text, int size, Color c, TextAnchor align = TextAnchor.MiddleLeft, bool bold = true, int min = 14)
        {
            var go = Box(p, x, y, w, h, "Label").gameObject;
            var t = go.AddComponent<Text>();
            t.font = _font;
            t.text = SpaceOutColourTags(text).Replace(" <N>", " ").Replace("<N> ", " ").Replace("<N>", " ");
            t.fontSize = size;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.alignment = align;
            t.color = c;
            t.raycastTarget = false;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = Mathf.Min(min, size);
            t.resizeTextMaxSize = size;
            // Light text gets a dark shadow; dark text sits on pale paper and needs none
            if (c.grayscale > 0.45f)
            {
                var sh = go.AddComponent<Shadow>();
                sh.effectColor = new Color(0f, 0f, 0f, 0.7f);
                sh.effectDistance = new Vector2(1.4f, -1.4f);
            }
            return t;
        }

        /// <summary>The original texts glue coloured words to their neighbours ("DealFire-typeP.ATKdamage").</summary>
        private static string SpaceOutColourTags(string s)
        {
            if (string.IsNullOrEmpty(s) || s.IndexOf("<color", StringComparison.Ordinal) < 0) return s ?? "";
            s = Regex.Replace(s, @"([\p{L}\p{N},.;:])(<color)", "$1 $2");
            s = Regex.Replace(s, @"(</color>)([\p{L}\p{N}])", "$1 $2");
            return Regex.Replace(s, @"(</color>)(<color)", "$1 $2");
        }

        /// <summary>Item icon on its quality frame.</summary>
        private void Slot(Transform p, float x, float y, float size, string iconKey, int quality = 3, string fallback = "icon_bag")
        {
            Img(p, x, y, size, size, AuthenticGameDataManager.GetQualityFrameSprite(quality));
            float m = size * 0.11f;
            Img(p, x + m, y + m, size - 2f * m, size - 2f * m, Pic(iconKey, fallback), null, true);
        }

        /// <summary>Icon in a round medallion.</summary>
        private void Medallion(Transform p, float x, float y, float size, Sprite icon, Color fill, Color rim)
        {
            Img(p, x, y, size, size, Disc, rim);
            float m = size * 0.06f;
            Img(p, x + m, y + m, size - 2f * m, size - 2f * m, Disc, fill);
            if (icon == null) return;
            // Drawn icons already have an outline; portraits and item pictures are square and get cut round
            if (icon.name.StartsWith("icon_") || icon.name.StartsWith("Action_"))
            {
                m = size * 0.17f;
                Img(p, x + m, y + m, size - 2f * m, size - 2f * m, icon, null, true);
                return;
            }
            m = size * 0.08f;
            var cut = Img(p, x + m, y + m, size - 2f * m, size - 2f * m, Disc, White);
            cut.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            Img(cut.transform, 0f, 0f, size - 2f * m, size - 2f * m, icon, null, true);
        }

        private static void Bar(Transform p, float x, float y, float w, float h, float value, Color fill, Color back)
        {
            Panel(p, x, y, w, h, back, 2.4f);
            float f = Mathf.Clamp01(value) * w;
            if (f > 1f) Panel(p, x, y, Mathf.Max(f, h), h, fill, 2.4f);
        }

        private void Stars(Transform p, float x, float y, float size, int count, Color c)
        {
            Txt(p, x, y, size * 0.95f * count + 10f, size * 1.3f, new string('★', count), Mathf.RoundToInt(size), c);
        }

        #endregion

        #region Buttons and lists

        private static void Click(RectTransform rt, Action act)
        {
            var g = rt.GetComponent<Graphic>();
            if (g == null)
            {
                g = rt.gameObject.AddComponent<Image>();
                g.color = Color.clear;
            }
            g.raycastTarget = true;
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = g;
            var cb = b.colors;
            cb.highlightedColor = new Color(0.90f, 0.95f, 1f);
            cb.pressedColor = new Color(0.70f, 0.76f, 0.86f);
            cb.selectedColor = White;
            b.colors = cb;
            b.onClick.AddListener(() => act());
        }

        private RectTransform Btn(Transform p, float x, float y, float w, float h, string label, Look look, Action act, int size = 24)
        {
            var rt = Box(p, x, y, w, h, "Btn");
            Color text = White;
            Sprite sp = null;
            Color fill = White;
            if (look != Look.Done && FeatureWindowStyle.IsDoneLabel(label)) look = Look.Done;
            switch (look)
            {
                case Look.Yellow: sp = Piece("GameData/Shard/shard_button_quedingup", 38f); text = new Color(0.25f, 0.13f, 0f); break;
                case Look.Cyan: sp = Piece("GameData/Team/team_button_blue", 22f); text = new Color(0.01f, 0.20f, 0.27f); break;
                case Look.Purple: fill = new Color(0.60f, 0.25f, 0.86f); break;
                case Look.Orange: fill = new Color(0.94f, 0.43f, 0.10f); break;
                case Look.Green: fill = new Color(0.15f, 0.62f, 0.30f); break;
                case Look.Red: fill = new Color(0.82f, 0.17f, 0.20f); break;
                case Look.Blue: fill = new Color(0.13f, 0.47f, 0.88f); break;
                case Look.Dark: fill = new Color(0.10f, 0.13f, 0.20f, 0.92f); break;
                default: fill = new Color(0.36f, 0.39f, 0.44f, 0.95f); text = new Color(0.86f, 0.88f, 0.91f); break;
            }
            if (sp != null)
            {
                var img = rt.gameObject.AddComponent<Image>();
                img.sprite = sp;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = Mathf.Max(1f, sp.rect.height / h);
            }
            else
            {
                FeatureWindowStyle.Fill(rt.gameObject, fill).pixelsPerUnitMultiplier = 1.2f;
                if (look != Look.Done && look != Look.Dark)
                    Panel(rt, 4f, 3f, w - 8f, h * 0.42f, new Color(1f, 1f, 1f, 0.20f), 1.5f);
            }
            float side = sp != null ? h * 0.28f : 10f;
            var t = Txt(rt, side, 2f, w - 2f * side, h - 4f, label, size, text, TextAnchor.MiddleCenter);
            if (text.grayscale > 0.45f) t.GetComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.5f);
            if (act != null && look != Look.Done) Click(rt, act);
            return rt;
        }

        private void CloseX(Transform p, float x, float y, float size, Color fill, Color cross, bool round = true)
        {
            var rt = Box(p, x, y, size, size, "Close");
            if (round) rt.gameObject.AddComponent<Image>().sprite = Disc;
            else FeatureWindowStyle.Fill(rt.gameObject, fill);
            rt.GetComponent<Image>().color = fill;
            float a = size * 0.29f, b = size * 0.71f, th = size * 0.11f;
            Line(rt, a, a, b, b, th, cross);
            Line(rt, a, b, b, a, th, cross);
            Click(rt, _hud.CloseModalWindow);
        }

        /// <summary>The cyan metal close button of the original full-screen windows.</summary>
        private void CloseMetal(Transform p, float x, float y, float size = 84f)
        {
            var rt = Box(p, x, y, size, size, "Close");
            rt.gameObject.AddComponent<Image>().sprite = Piece("Pokedex/UI/pdx_btn_close", 0f);
            Click(rt, _hud.CloseModalWindow);
        }

        /// <summary>
        /// Scrolling area. Its position is remembered while the same page is rebuilt after a click.
        /// </summary>
        private RectTransform Scroll(Transform p, float x, float y, float w, float h, float length, bool sideways = false)
        {
            var view = Box(p, x, y, w, h, "Scroll");
            view.gameObject.AddComponent<Image>().color = Color.clear;
            view.gameObject.AddComponent<RectMask2D>();
            var content = sideways ? Box(view, 0f, 0f, Mathf.Max(length, w), h, "Content") : Box(view, 0f, 0f, w, Mathf.Max(length, h), "Content");

            var sr = view.gameObject.AddComponent<ScrollRect>();
            sr.viewport = view;
            sr.content = content;
            sr.horizontal = sideways;
            sr.vertical = !sideways;
            sr.scrollSensitivity = 60f;
            sr.movementType = ScrollRect.MovementType.Clamped;

            float view1 = sideways ? w : h;
            if (length > view1 + 1f)
            {
                const float th = 8f;
                var bar = sideways ? Box(view, 0f, h - th, w, th, "Scrollbar") : Box(view, w - th, 0f, th, h, "Scrollbar");
                FeatureWindowStyle.Fill(bar.gameObject, new Color(0f, 0f, 0f, 0.28f)).pixelsPerUnitMultiplier = 4f;
                var handle = new GameObject("Handle").AddComponent<RectTransform>();
                handle.SetParent(bar, false);
                handle.offsetMin = handle.offsetMax = Vector2.zero;
                var hi = FeatureWindowStyle.Fill(handle.gameObject, new Color(1f, 1f, 1f, 0.72f));
                hi.pixelsPerUnitMultiplier = 4f;
                var sb = bar.gameObject.AddComponent<Scrollbar>();
                sb.handleRect = handle;
                sb.targetGraphic = hi;
                sb.direction = sideways ? Scrollbar.Direction.LeftToRight : Scrollbar.Direction.BottomToTop;
                if (sideways) sr.horizontalScrollbar = sb; else sr.verticalScrollbar = sb;
            }

            string key = _page + "/" + _scrollCount++;
            if (_scrollPos.TryGetValue(key, out var pos))
            {
                float max = Mathf.Max(0f, length - view1);
                content.anchoredPosition = sideways ? new Vector2(Mathf.Clamp(pos.x, -max, 0f), 0f) : new Vector2(0f, Mathf.Clamp(pos.y, 0f, max));
            }
            sr.onValueChanged.AddListener(_ => _scrollPos[key] = content.anchoredPosition);
            return content;
        }

        /// <summary>Scrolling grid; <paramref name="draw"/> receives an empty cell, its index and its width.</summary>
        private void Grid(Transform p, float x, float y, float w, float h, int count, int cols, float cellH, float gap, Action<RectTransform, int, float> draw)
        {
            int rows = (count + cols - 1) / cols;
            float cw = (w - 16f - gap * (cols - 1)) / cols;
            var c = Scroll(p, x, y, w, h, rows * (cellH + gap) - gap + 4f);
            for (int i = 0; i < count; i++)
                draw(Box(c, i % cols * (cw + gap), i / cols * (cellH + gap), cw, cellH, "Cell"), i, cw);
        }

        private void Strip(Transform p, float x, float y, float w, float h, int count, float cellW, float gap, Action<RectTransform, int, float> draw)
        {
            var c = Scroll(p, x, y, w, h, count * (cellW + gap) - gap, true);
            for (int i = 0; i < count; i++)
                draw(Box(c, i * (cellW + gap), 0f, cellW, h - 14f, "Cell"), i, h - 14f);
        }

        #endregion

        #region Windows and state

        private RectTransform _root;
        private float W, H;
        private string _feature, _page = "";
        private int _tab, _scrollCount;
        private readonly Dictionary<string, Vector2> _scrollPos = new Dictionary<string, Vector2>();
        private readonly Dictionary<string, int> _picked = new Dictionary<string, int>();

        private static PlayerSessionState P => AuthenticGameDataManager.Player;

        private int Picked(string key, int count) => count <= 0 ? 0 : Mathf.Clamp(_picked.TryGetValue(key, out int v) ? v : 0, 0, count - 1);

        private void Pick(string key, int value)
        {
            _picked[key] = value;
            Reopen();
        }

        private void Reopen() => _hud.OpenFeatureWindow(_feature, _tab);
        private void GoTab(int t) => _hud.OpenFeatureWindow(_feature, t);

        /// <summary>Centred window; taps inside it do not reach the backdrop behind, which would close it.</summary>
        private RectTransform Win(float w, float h, float dx = 0f, float dy = 0f)
        {
            var rt = Box(_root, (W - w) / 2f + dx, (H - h) / 2f + dy, w, h, "Window");
            Block(rt);
            return rt;
        }

        /// <summary>Window that is exactly one piece of original artwork, enlarged <paramref name="k"/> times.</summary>
        private RectTransform ArtWin(string id, float w, float h, float k)
        {
            var win = Win(w * k, h * k);
            Img(win, 0f, 0f, w * k, h * k, Art(id));
            return win;
        }

        private RectTransform FullScreen(Sprite art, Color tint)
        {
            var rt = Box(_root, 0f, 0f, W, H, "Screen");
            Block(rt);
            Cover(rt, 0f, 0f, W, H, art, tint);
            return rt;
        }

        private static void Block(RectTransform rt)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.color = Color.clear;
            rt.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;
        }

        private void Wallet(Transform p, float x, float y, Color back, bool gold = true, bool diamonds = true)
        {
            void Chip(string icon, string value)
            {
                Panel(p, x, y, 196f, 44f, back, 1.2f);
                Img(p, x + 8f, y + 4f, 36f, 36f, _hud.GetSprite(icon), null, true);
                Txt(p, x + 50f, y, 138f, 44f, value, 23, White, TextAnchor.MiddleRight);
                x += 208f;
            }
            if (diamonds) Chip("icon_zuanshi", P.diamonds.ToString("N0"));
            if (gold) Chip("icon_jinbi", P.gold.ToString("N0"));
        }

        /// <summary>Saves a change, tells the player and redraws the page.</summary>
        private void Done(string msg, bool sync = true)
        {
            AuthenticGameDataManager.NotifyPlayerStateChanged();
            if (sync) GameServerClient.Instance?.SyncPlayerToServer();
            _hud.ShowToastMsg(msg);
            Reopen();
        }

        private bool PayDiamonds(int cost)
        {
            if (P.diamonds < cost) { _hud.ShowToastMsg($"Need {cost:N0} Diamonds."); return false; }
            P.diamonds -= cost;
            return true;
        }

        private bool PayGold(int cost)
        {
            if (P.gold < cost) { _hud.ShowToastMsg($"Need {cost:N0} Gold."); return false; }
            P.gold -= cost;
            return true;
        }

        private static void AddToBag(int itemId, int n)
        {
            string uid = itemId.ToString();
            P.bagCounts[uid] = (P.bagCounts.TryGetValue(uid, out int c) ? c : 0) + n;
        }

        private static string Cut(string s, int max) => string.IsNullOrEmpty(s) || s.Length <= max ? s ?? "" : s.Substring(0, max - 1) + "…";

        #endregion
    }
}
