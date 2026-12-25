using System;
using UnityEngine;
using UnityEngine.UI;

namespace PokeMaster.UI
{
    /// <summary>Colours, rounded sprites and buttons shared by every tab of the feature window.</summary>
    public static class FeatureWindowStyle
    {
        public static readonly Color Window = new Color(0.055f, 0.090f, 0.155f, 0.985f);
        public static readonly Color Header = new Color(0.085f, 0.165f, 0.290f, 1f);
        public static readonly Color Content = new Color(0.035f, 0.060f, 0.110f, 1f);
        public static readonly Color Card = new Color(0.095f, 0.155f, 0.255f, 1f);
        public static readonly Color CardSelected = new Color(0.130f, 0.300f, 0.500f, 1f);
        public static readonly Color Tile = new Color(0.060f, 0.105f, 0.185f, 1f);
        public static readonly Color Gold = new Color(1f, 0.80f, 0.27f, 1f);
        public static readonly Color GoldText = new Color(1f, 0.88f, 0.50f, 1f);
        public static readonly Color TextMain = new Color(0.96f, 0.98f, 1f, 1f);
        public static readonly Color TextSoft = new Color(0.74f, 0.83f, 0.93f, 1f);
        public static readonly Color TextMuted = new Color(0.56f, 0.66f, 0.78f, 1f);
        private static readonly Color Blue = new Color(0.12f, 0.47f, 0.86f, 1f);
        private static readonly Color Slate = new Color(0.16f, 0.23f, 0.34f, 1f);
        private static readonly Color DarkText = new Color(0.17f, 0.10f, 0.01f, 1f);

        public enum ButtonKind { Primary, Gold, Neutral, Disabled }

        private static Sprite _rounded;

        /// <summary>White 9-sliced rounded rectangle, so any colour can tint it cleanly.</summary>
        public static Sprite Rounded
        {
            get
            {
                if (_rounded != null) return _rounded;
                const int n = 48;
                const float r = 14f;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                {
                    for (int x = 0; x < n; x++)
                    {
                        float dx = Mathf.Max(r - (x + 0.5f), (x + 0.5f) - (n - r), 0f);
                        float dy = Mathf.Max(r - (y + 0.5f), (y + 0.5f) - (n - r), 0f);
                        float a = Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                        px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                    }
                }
                tex.SetPixels32(px);
                tex.Apply(false, true);
                _rounded = Sprite.Create(tex, new Rect(0f, 0f, n, n), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(16f, 16f, 16f, 16f));
                _rounded.hideFlags = HideFlags.HideAndDontSave;
                return _rounded;
            }
        }

        public static Image Fill(GameObject go, Color color)
        {
            var img = go.GetComponent<Image>();
            if (img == null) img = go.AddComponent<Image>();
            img.sprite = Rounded;
            img.type = Image.Type.Sliced;
            img.color = color;
            return img;
        }

        /// <summary>Paints a button and returns the colour its label must use to stay readable.</summary>
        public static Color PaintButton(GameObject go, ButtonKind kind, Action onClick)
        {
            Color bg = kind == ButtonKind.Gold ? Gold : (kind == ButtonKind.Primary ? Blue : Slate);
            var img = Fill(go, bg);
            if (onClick != null && kind != ButtonKind.Disabled)
            {
                var btn = go.AddComponent<Button>();
                btn.targetGraphic = img;
                var cb = btn.colors;
                cb.highlightedColor = new Color(0.86f, 0.92f, 1f, 1f);
                cb.pressedColor = new Color(0.66f, 0.74f, 0.86f, 1f);
                cb.selectedColor = Color.white;
                btn.colors = cb;
                btn.onClick.AddListener(() => onClick());
            }
            return kind == ButtonKind.Gold ? DarkText : (kind == ButtonKind.Disabled ? TextMuted : Color.white);
        }

        /// <summary>Label of an action that is already finished and can no longer be used.</summary>
        public static bool IsDoneLabel(string label)
        {
            switch (label)
            {
                case "Claimed":
                case "Completed":
                case "Signed":
                case "Equipped":
                case "Maxed":
                    return true;
                default:
                    return false;
            }
        }
    }
}
