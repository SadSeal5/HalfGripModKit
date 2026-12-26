using System.Collections.Generic;
using UnityEngine;

namespace HalfGrip.ModLoader
{
    public static class ImGuiTheme
    {
        public static readonly Color BgWindow = new Color(0.09f, 0.10f, 0.13f, 0.96f);
        public static readonly Color BgPanel = new Color(0.13f, 0.15f, 0.19f, 0.95f);
        public static readonly Color BgHeader = new Color(0.16f, 0.18f, 0.23f, 1.0f);
        public static readonly Color BgButton = new Color(0.20f, 0.23f, 0.29f, 1.0f);
        public static readonly Color BgButtonHover = new Color(0.27f, 0.31f, 0.39f, 1.0f);
        public static readonly Color BgAccent = new Color(0.88f, 0.42f, 0.15f, 1.0f);
        public static readonly Color BgAccentHover = new Color(0.96f, 0.50f, 0.22f, 1.0f);
        public static readonly Color BgActive = new Color(0.18f, 0.56f, 0.35f, 1.0f);
        public static readonly Color BgDanger = new Color(0.68f, 0.20f, 0.20f, 1.0f);
        public static readonly Color BgDangerHover = new Color(0.82f, 0.26f, 0.26f, 1.0f);
        public static readonly Color TextMain = new Color(0.93f, 0.94f, 0.96f, 1.0f);
        public static readonly Color TextMuted = new Color(0.66f, 0.70f, 0.76f, 1.0f);
        public static readonly Color TextGood = new Color(0.45f, 0.92f, 0.58f, 1.0f);
        public static readonly Color TextWarn = new Color(0.98f, 0.78f, 0.32f, 1.0f);
        public static readonly Color TextBad = new Color(0.96f, 0.42f, 0.42f, 1.0f);

        private static readonly Dictionary<Color32, Texture2D> TexCache = new Dictionary<Color32, Texture2D>();

        public static GUIStyle Window { get; private set; }
        public static GUIStyle Box { get; private set; }
        public static GUIStyle Header { get; private set; }
        public static GUIStyle Label { get; private set; }
        public static GUIStyle MutedLabel { get; private set; }
        public static GUIStyle BoldLabel { get; private set; }
        public static GUIStyle Button { get; private set; }
        public static GUIStyle AccentButton { get; private set; }
        public static GUIStyle ActiveButton { get; private set; }
        public static GUIStyle DangerButton { get; private set; }
        public static GUIStyle TabButton { get; private set; }
        public static GUIStyle TabButtonActive { get; private set; }
        public static GUIStyle TextField { get; private set; }
        public static GUIStyle SmallLabel { get; private set; }

        private static bool _built;

        public static Texture2D SolidTex(Color color)
        {
            Color32 key = color;
            if (TexCache.TryGetValue(key, out var existing) && existing != null)
            {
                return existing;
            }
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.HideAndDontSave;
            var px = new Color32[] { key, key, key, key };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            TexCache[key] = tex;
            return tex;
        }

        public static void Ensure()
        {
            if (_built && Window != null && Window.normal.background != null)
            {
                return;
            }

            _built = true;
            var winTex = SolidTex(BgWindow);
            var panelTex = SolidTex(BgPanel);
            var headerTex = SolidTex(BgHeader);
            var btnTex = SolidTex(BgButton);
            var btnHover = SolidTex(BgButtonHover);
            var accentTex = SolidTex(BgAccent);
            var accentHover = SolidTex(BgAccentHover);
            var activeTex = SolidTex(BgActive);
            var dangerTex = SolidTex(BgDanger);
            var dangerHover = SolidTex(BgDangerHover);
            var fieldTex = SolidTex(new Color(0.06f, 0.07f, 0.09f, 1.0f));

            Window = new GUIStyle(GUI.skin.window)
            {
                padding = new RectOffset(10, 10, 26, 10),
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.UpperLeft
            };
            Window.normal.background = winTex;
            Window.onNormal.background = winTex;
            Window.focused.background = winTex;
            Window.onFocused.background = winTex;
            Window.normal.textColor = TextMain;
            Window.onNormal.textColor = TextMain;

            Box = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(8, 8, 6, 6),
                margin = new RectOffset(0, 0, 3, 3)
            };
            Box.normal.background = panelTex;
            Box.normal.textColor = TextMain;

            Header = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                padding = new RectOffset(4, 4, 2, 2),
                margin = new RectOffset(0, 0, 4, 2)
            };
            Header.normal.textColor = new Color(0.98f, 0.62f, 0.32f, 1.0f);
            Header.normal.background = headerTex;

            Label = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                wordWrap = true
            };
            Label.normal.textColor = TextMain;

            MutedLabel = new GUIStyle(Label)
            {
                fontSize = 11
            };
            MutedLabel.normal.textColor = TextMuted;

            SmallLabel = new GUIStyle(Label)
            {
                fontSize = 10,
                wordWrap = false
            };

            BoldLabel = new GUIStyle(Label)
            {
                fontStyle = FontStyle.Bold
            };

            Button = MakeButton(btnTex, btnHover, TextMain, 12, FontStyle.Normal);
            AccentButton = MakeButton(accentTex, accentHover, Color.white, 12, FontStyle.Bold);
            ActiveButton = MakeButton(activeTex, new Color(0.22f, 0.66f, 0.42f, 1f).ToTex(), Color.white, 12, FontStyle.Bold);
            DangerButton = MakeButton(dangerTex, dangerHover, Color.white, 12, FontStyle.Bold);

            TabButton = MakeButton(btnTex, btnHover, TextMuted, 12, FontStyle.Bold);
            TabButton.fixedHeight = 28;
            TabButtonActive = MakeButton(accentTex, accentHover, Color.white, 12, FontStyle.Bold);
            TabButtonActive.fixedHeight = 28;

            TextField = new GUIStyle(GUI.skin.textField)
            {
                fontSize = 12,
                padding = new RectOffset(6, 6, 4, 4),
                fixedHeight = 24
            };
            TextField.normal.background = fieldTex;
            TextField.focused.background = fieldTex;
            TextField.hover.background = fieldTex;
            TextField.normal.textColor = TextMain;
            TextField.focused.textColor = Color.white;
        }

        private static Texture2D ToTex(this Color color) => SolidTex(color);

        private static GUIStyle MakeButton(Texture2D normal, Texture2D hover, Color textColor, int fontSize, FontStyle style)
        {
            var s = new GUIStyle(GUI.skin.button)
            {
                fontSize = fontSize,
                fontStyle = style,
                padding = new RectOffset(8, 8, 4, 4),
                margin = new RectOffset(2, 2, 2, 2),
                alignment = TextAnchor.MiddleCenter
            };
            s.normal.background = normal;
            s.hover.background = hover;
            s.active.background = hover;
            s.focused.background = normal;
            s.normal.textColor = textColor;
            s.hover.textColor = Color.white;
            s.active.textColor = Color.white;
            s.focused.textColor = textColor;
            return s;
        }

        public static void SectionTitle(string text)
        {
            GUILayout.Space(4);
            GUILayout.Label("  " + text, Header);
        }

        public static bool ToggleButton(string label, bool value, params GUILayoutOption[] options)
        {
            var style = value ? ActiveButton : Button;
            return GUILayout.Button(value ? ("● " + label) : ("○ " + label), style, options);
        }

        public static void StatusPill(string text, Color color)
        {
            var prev = GUI.color;
            GUI.color = color;
            GUILayout.Label(text, BoldLabel, GUILayout.ExpandWidth(false));
            GUI.color = prev;
        }
    }
}
