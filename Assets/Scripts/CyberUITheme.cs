using UnityEngine;

namespace CyberKnight
{
    /// <summary>
    /// 原生 1:1 物理像素高清赛博 UI 视觉主题库：
    /// - 彻底弃用会导致文字位图拉糊的 GUI.matrix 缩放！所有控件坐标四舍五入对齐物理像素网格，
    ///   所有字号按屏幕分辨率直接原生矢量光栅化（如 2K 屏原生输出 28-32px 字形），锐利度拉满；
    /// - 中文正文与按钮全面采用原生常规字重（禁用 Unity 易导致笔画粘连发糊的伪粗体），
    ///   卡片与按钮内部文字取消重影黑边，重做高对比度深底亮框鼠标悬停态。
    /// </summary>
    public class CyberUITheme
    {
        public float Scale { get; private set; } = 1f;
        private float _lastScale = -1f;

        public Font CrispFont { get; private set; }
        public Texture2D WhiteTex { get; private set; }
        public Texture2D ClearTex { get; private set; }
        public Texture2D PanelGradTex { get; private set; }
        public Texture2D BarSheenTex { get; private set; }
        public Texture2D AdsArcTex { get; private set; }

        public GUIStyle HeroTitleStyle { get; private set; }
        public GUIStyle TitleStyle { get; private set; }
        public GUIStyle SubtitleStyle { get; private set; }
        public GUIStyle SectionStyle { get; private set; }
        public GUIStyle LabelBold { get; private set; }
        public GUIStyle LabelMuted { get; private set; }
        public GUIStyle ValueRightStyle { get; private set; }
        public GUIStyle AmmoLargeStyle { get; private set; }
        public GUIStyle AmmoReserveStyle { get; private set; }
        public GUIStyle BadgeStyle { get; private set; }
        public GUIStyle ButtonLabelStyle { get; private set; }
        public GUIStyle DamageStyle { get; private set; }
        public GUIStyle EmptySliderStyle { get; private set; }

        public CyberUITheme()
        {
            CrispFont = Font.CreateDynamicFontFromOSFont(
                new[] { "Microsoft YaHei UI", "Microsoft YaHei", "Segoe UI", "SimHei" }, 32);

            WhiteTex = MakeSolid(Color.white);
            ClearTex = MakeSolid(new Color(0f, 0f, 0f, 0f));
            PanelGradTex = MakeVerticalGradient(64,
                new Color(0.055f, 0.075f, 0.130f, 0.94f),
                new Color(0.025f, 0.036f, 0.070f, 0.90f));
            BarSheenTex = MakeVerticalGradient(16,
                new Color(1f, 1f, 1f, 1f),
                new Color(0.78f, 0.84f, 0.94f, 0.96f));
            AdsArcTex = MakeHolographicAdsRing(256);
        }

        public int ScaleFont(int baseSize) => Mathf.Max(10, Mathf.RoundToInt(baseSize * Scale));

        public Rect ToPx(Rect r)
        {
            float x1 = Mathf.Round(r.x * Scale);
            float y1 = Mathf.Round(r.y * Scale);
            float x2 = Mathf.Round((r.x + r.width) * Scale);
            float y2 = Mathf.Round((r.y + r.height) * Scale);
            return new Rect(x1, y1, Mathf.Max(1f, x2 - x1), Mathf.Max(1f, y2 - y1));
        }

        public bool IsHovered(Rect virtualRect) => ToPx(virtualRect).Contains(Event.current.mousePosition);

        public void BeginFrame(float scale)
        {
            Scale = Mathf.Clamp(scale, 1.0f, 2.5f);
            EnsureStyles();

            if (Mathf.Abs(_lastScale - Scale) > 0.001f)
            {
                _lastScale = Scale;
                ApplyScaledFontSizes();
            }
        }

        public void EnsureStyles()
        {
            if (TitleStyle != null) return;

            GUIStyle MakeStyle(int size, FontStyle fs, TextAnchor align, Color col)
            {
                var s = new GUIStyle(GUI.skin.label)
                {
                    font = CrispFont != null ? CrispFont : GUI.skin.font,
                    fontSize = ScaleFont(size),
                    fontStyle = fs,
                    alignment = align,
                    richText = false,
                    wordWrap = false,
                    padding = new RectOffset(0, 0, 0, 0),
                    margin = new RectOffset(0, 0, 0, 0)
                };
                s.normal.textColor = col;
                return s;
            }

            // 大号英文/数字标题使用 Bold；所有中文与中小型界面文字严格使用 Normal 原生字重，笔画锐利零粘连！
            HeroTitleStyle = MakeStyle(46, FontStyle.Bold, TextAnchor.MiddleLeft, Color.white);
            TitleStyle = MakeStyle(24, FontStyle.Normal, TextAnchor.MiddleCenter, Color.white);
            SubtitleStyle = MakeStyle(14, FontStyle.Normal, TextAnchor.MiddleCenter, new Color(0.90f, 0.94f, 1f));
            SectionStyle = MakeStyle(14, FontStyle.Bold, TextAnchor.MiddleLeft, CyberMaterials.PaletteCyan);
            LabelBold = MakeStyle(15, FontStyle.Normal, TextAnchor.MiddleLeft, new Color(0.96f, 0.98f, 1f));
            LabelMuted = MakeStyle(14, FontStyle.Normal, TextAnchor.MiddleLeft, new Color(0.84f, 0.90f, 0.97f));
            ValueRightStyle = MakeStyle(14, FontStyle.Normal, TextAnchor.MiddleRight, new Color(0.94f, 0.97f, 1f));
            AmmoLargeStyle = MakeStyle(34, FontStyle.Bold, TextAnchor.MiddleRight, Color.white);
            AmmoReserveStyle = MakeStyle(16, FontStyle.Normal, TextAnchor.MiddleLeft, new Color(0.68f, 0.78f, 0.90f));
            BadgeStyle = MakeStyle(13, FontStyle.Normal, TextAnchor.MiddleCenter, Color.white);
            ButtonLabelStyle = MakeStyle(15, FontStyle.Normal, TextAnchor.MiddleCenter, Color.white);
            DamageStyle = MakeStyle(18, FontStyle.Bold, TextAnchor.MiddleCenter, CyberMaterials.PaletteCyan);

            EmptySliderStyle = new GUIStyle();
            EmptySliderStyle.normal.background = ClearTex;
            EmptySliderStyle.fixedHeight = Mathf.Round(20f * Scale);
            EmptySliderStyle.fixedWidth = Mathf.Round(14f * Scale);
        }

        private void ApplyScaledFontSizes()
        {
            HeroTitleStyle.fontSize = ScaleFont(46);
            TitleStyle.fontSize = ScaleFont(24);
            SubtitleStyle.fontSize = ScaleFont(14);
            SectionStyle.fontSize = ScaleFont(14);
            LabelBold.fontSize = ScaleFont(15);
            LabelMuted.fontSize = ScaleFont(14);
            ValueRightStyle.fontSize = ScaleFont(14);
            AmmoLargeStyle.fontSize = ScaleFont(34);
            AmmoReserveStyle.fontSize = ScaleFont(16);
            BadgeStyle.fontSize = ScaleFont(13);
            ButtonLabelStyle.fontSize = ScaleFont(15);
            DamageStyle.fontSize = ScaleFont(18);
            EmptySliderStyle.fixedHeight = Mathf.Round(20f * Scale);
            EmptySliderStyle.fixedWidth = Mathf.Round(14f * Scale);
        }

        /// <summary>
        /// 原生 1:1 物理像素超锐利文字（无重影，专用于深色卡片/按钮/徽章内部，极致清晰）。
        /// </summary>
        public void DrawCrispLabel(Rect r, string text, GUIStyle style, Color color)
        {
            Rect px = ToPx(r);
            Color old = style.normal.textColor;
            style.normal.textColor = color;
            GUI.Label(px, text, style);
            style.normal.textColor = old;
        }

        /// <summary>
        /// 带 1px 物理像素克制投影的清晰文字（用于浮在 3D 场景上的 HUD/伤害数字/提示条）。
        /// </summary>
        public void DrawShadowLabel(Rect r, string text, GUIStyle style, Color color)
        {
            Rect px = ToPx(r);
            Color old = style.normal.textColor;
            style.normal.textColor = new Color(0f, 0f, 0f, color.a * 0.58f);
            GUI.Label(new Rect(px.x + 1f, px.y + 1f, px.width, px.height), text, style);
            style.normal.textColor = color;
            GUI.Label(px, text, style);
            style.normal.textColor = old;
        }

        public void DrawTexture(Rect rect, Texture tex, Color color)
        {
            Color prev = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(ToPx(rect), tex);
            GUI.color = prev;
        }

        public void DrawRect(Rect rect, Color color)
        {
            Color prev = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(ToPx(rect), WhiteTex);
            GUI.color = prev;
        }

        private void DrawRectPx(Rect pxRect, Color color)
        {
            Color prev = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(pxRect, WhiteTex);
            GUI.color = prev;
        }

        public void DrawSheenBar(Rect rect, float fill, Color color, Color bgColor)
        {
            Rect px = ToPx(rect);
            if (bgColor.a > 0.001f) DrawRectPx(px, bgColor);

            float w = Mathf.Round(px.width * Mathf.Clamp01(fill));
            if (w >= 1f)
            {
                Color prev = GUI.color;
                GUI.color = color;
                GUI.DrawTexture(new Rect(px.x, px.y, w, px.height), BarSheenTex);
                GUI.color = new Color(1f, 1f, 1f, 0.34f);
                GUI.DrawTexture(new Rect(px.x, px.y, w, Mathf.Max(1f, Mathf.Round(Scale))), WhiteTex);
                GUI.color = prev;
            }
        }

        public void DrawSegmentedSheenBar(Rect rect, int current, int max, Color fillColor)
        {
            if (max <= 0) return;
            float gap = 4f;
            float segW = (rect.width - gap * (max - 1)) / max;
            Color emptyCol = new Color(1f, 1f, 1f, 0.08f);
            Color borderCol = new Color(1f, 1f, 1f, 0.18f);

            for (int i = 0; i < max; i++)
            {
                Rect seg = new Rect(rect.x + i * (segW + gap), rect.y, segW, rect.height);
                if (i < current)
                    DrawSheenBar(seg, 1f, fillColor, emptyCol);
                else
                {
                    DrawRect(seg, emptyCol);
                    DrawBorder(seg, borderCol, 1f);
                }
            }
        }

        public void DrawBorder(Rect r, Color color, float t = 1f)
        {
            Rect px = ToPx(r);
            float pt = Mathf.Max(1f, Mathf.Round(t * Scale));
            DrawRectPx(new Rect(px.x, px.y, px.width, pt), color);
            DrawRectPx(new Rect(px.x, px.yMax - pt, px.width, pt), color);
            DrawRectPx(new Rect(px.x, px.y, pt, px.height), color);
            DrawRectPx(new Rect(px.xMax - pt, px.y, pt, px.height), color);
        }

        public void DrawCyberCard(Rect r, Color accent, bool corners = true, float alphaMult = 1f)
        {
            Rect px = ToPx(r);
            Color prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alphaMult);
            GUI.DrawTexture(px, PanelGradTex);
            GUI.color = prev;

            DrawBorder(r, new Color(accent.r, accent.g, accent.b, 0.28f * alphaMult), 1f);
            float topH = Mathf.Max(2f, Mathf.Round(2.5f * Scale));
            DrawRectPx(new Rect(px.x, px.y, px.width, topH), new Color(accent.r, accent.g, accent.b, 0.90f * alphaMult));

            if (corners)
            {
                float c = Mathf.Round(10f * Scale);
                float ct = Mathf.Max(2f, Mathf.Round(2f * Scale));
                Color cc = new Color(accent.r, accent.g, accent.b, 0.95f * alphaMult);
                DrawRectPx(new Rect(px.x, px.y, c, ct), cc);
                DrawRectPx(new Rect(px.x, px.y, ct, c), cc);
                DrawRectPx(new Rect(px.xMax - c, px.y, c, ct), cc);
                DrawRectPx(new Rect(px.xMax - ct, px.y, ct, c), cc);
                DrawRectPx(new Rect(px.x, px.yMax - ct, c, ct), cc);
                DrawRectPx(new Rect(px.x, px.yMax - c, ct, c), cc);
                DrawRectPx(new Rect(px.xMax - c, px.yMax - ct, c, ct), cc);
                DrawRectPx(new Rect(px.xMax - ct, px.yMax - c, ct, c), cc);
            }
        }

        public void DrawBadge(Rect r, string text, Color accent)
        {
            // 深底高对比徽章 + 原生锐利字形（彻底解决“按 ESC 返回战斗”模糊发虚）
            Color fill = Color.Lerp(new Color(0.05f, 0.08f, 0.14f, 0.95f), accent, 0.15f);
            fill.a = 0.95f;
            DrawRect(r, fill);
            DrawBorder(r, new Color(accent.r, accent.g, accent.b, 0.80f), 1f);
            Color textCol = Color.Lerp(accent, Color.white, 0.45f);
            DrawCrispLabel(r, text, BadgeStyle, textCol);
        }

        public bool DrawCyberButton(Rect r, string text, Color accent, bool primary = false, bool pulsing = false)
        {
            Rect px = ToPx(r);
            bool hover = px.Contains(Event.current.mousePosition);
            float pulse = pulsing ? (0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 8f)) : 1f;

            // 高对比度深色底 + 锐利亮框悬停态（绝不把底色变浅冲淡白字，悬停时文字反而更锐利！）
            Color darkBase = new Color(0.06f, 0.09f, 0.15f, 0.96f);
            Color bg;
            if (pulsing)
                bg = Color.Lerp(darkBase, accent, 0.22f * pulse);
            else if (primary)
                bg = hover ? Color.Lerp(darkBase, accent, 0.28f) : Color.Lerp(darkBase, accent, 0.18f);
            else
                bg = hover ? Color.Lerp(darkBase, accent, 0.20f) : new Color(0.08f, 0.11f, 0.18f, 0.95f);
            bg.a = 0.96f;

            DrawRectPx(px, bg);

            Color borderCol = (hover || pulsing)
                ? Color.Lerp(accent, Color.white, 0.28f)
                : (primary ? new Color(accent.r, accent.g, accent.b, 0.92f) : new Color(accent.r, accent.g, accent.b, 0.44f));
            DrawBorder(r, borderCol, (hover || primary || pulsing) ? 1.5f : 1f);

            if (primary || hover)
            {
                float barW = Mathf.Max(3f, Mathf.Round(3.5f * Scale));
                DrawRectPx(new Rect(px.x, px.y, barW, px.height), hover ? Color.white : accent);
            }

            Color textCol = (primary || hover || pulsing) ? Color.white : new Color(0.88f, 0.93f, 1f);
            DrawCrispLabel(r, text, ButtonLabelStyle, textCol);

            return GUI.Button(px, GUIContent.none, GUIStyle.none);
        }

        public bool DrawCyberSliderRow(float x, ref float y, float w, string label, ref float value, float min, float max, string valueText, Color accent)
        {
            DrawCrispLabel(new Rect(x, y, w - 74f, 22f), label, LabelMuted, new Color(0.86f, 0.91f, 0.98f));
            DrawCrispLabel(new Rect(x + w - 74f, y, 74f, 22f), valueText, ValueRightStyle, Color.Lerp(accent, Color.white, 0.2f));
            y += 22f;

            Rect sliderRect = new Rect(x, y, w, 18f);
            Rect sliderPx = ToPx(sliderRect);
            float norm = Mathf.InverseLerp(min, max, value);
            bool hover = sliderPx.Contains(Event.current.mousePosition);

            Rect track = new Rect(x, y + 6f, w, 5.5f);
            DrawRect(track, new Color(1f, 1f, 1f, 0.14f));
            DrawSheenBar(track, norm, accent, new Color(0f, 0f, 0f, 0f));

            float knobX = x + norm * (w - 11f);
            Rect knob = new Rect(knobX, y + 1f, 11f, 16f);
            DrawRect(knob, hover ? Color.white : accent);
            DrawBorder(knob, Color.white, 1f);

            float newVal = GUI.HorizontalSlider(sliderPx, value, min, max, EmptySliderStyle, EmptySliderStyle);
            y += 24f;

            if (Mathf.Abs(newVal - value) > 0.0005f)
            {
                value = newVal;
                return true;
            }
            return false;
        }

        public bool DrawCyberToggleRow(float x, ref float y, float w, string label, ref bool value, Color accent)
        {
            Rect row = new Rect(x, y, w, 28f);
            Rect rowPx = ToPx(row);
            bool hover = rowPx.Contains(Event.current.mousePosition);
            if (hover) DrawRectPx(rowPx, new Color(1f, 1f, 1f, 0.06f));

            DrawCrispLabel(new Rect(x + 2f, y + 2f, w - 60f, 24f), label, LabelMuted, hover ? Color.white : new Color(0.86f, 0.91f, 0.98f));

            Rect pill = new Rect(x + w - 48f, y + 4f, 46f, 20f);
            DrawRect(pill, value ? Color.Lerp(new Color(0.06f, 0.10f, 0.16f, 0.95f), accent, 0.30f) : new Color(0.10f, 0.13f, 0.20f, 0.95f));
            DrawBorder(pill, value ? accent : new Color(1f, 1f, 1f, 0.28f), 1f);

            float knobX = value ? (pill.xMax - 17f) : (pill.x + 2f);
            DrawRect(new Rect(knobX, pill.y + 2f, 15f, 16f), value ? accent : new Color(0.62f, 0.69f, 0.79f));

            y += 31f;
            if (GUI.Button(rowPx, GUIContent.none, GUIStyle.none))
            {
                value = !value;
                return true;
            }
            return false;
        }

        private static Texture2D MakeSolid(Color c)
        {
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.SetPixel(0, 0, c);
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeVerticalGradient(int height, Color top, Color bottom)
        {
            var tex = new Texture2D(1, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < height; y++)
            {
                float t = (float)y / (height - 1);
                tex.SetPixel(0, y, Color.Lerp(bottom, top, t));
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeHolographicAdsRing(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            float half = size * 0.5f;
            float outerR = size * 0.42f;
            float innerR = size * 0.402f;

            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half;
                    float dy = y - half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Abs(Mathf.Atan2(dy, dx) * Mathf.Rad2Deg);

                    bool inArc = (ang < 46f) || (ang > 134f);
                    float alpha = 0f;

                    if (inArc && r >= innerR - 1.5f && r <= outerR + 1.5f)
                    {
                        float distToBand = r < innerR ? (innerR - r) : (r > outerR ? (r - outerR) : 0f);
                        alpha = Mathf.Clamp01(1f - distToBand / 1.5f) * 0.85f;
                    }

                    if (Mathf.Abs(dy) <= 1.2f && r > outerR + 4f && r < outerR + 14f)
                    {
                        alpha = Mathf.Max(alpha, 0.72f);
                    }

                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            tex.SetPixels(pixels);
            tex.Apply();
            return tex;
        }
    }
}
