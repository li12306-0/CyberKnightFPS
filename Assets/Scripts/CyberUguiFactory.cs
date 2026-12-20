using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace CyberKnight
{
    /// <summary>
    /// 瓦洛兰特 / Apex 极简高级战术风 UGUI 控件工厂：
    /// 彻底抛弃上古 IMGUI 与 1px 荧光霓虹边框，基于原生 Canvas + 高清动态字体 + 程序化柔和渐变贴图，
    /// 打造 1080p/2K/4K 全分辨率下像素级锐利的 Steam 精品独立 FPS 界面！
    /// </summary>
    public static class CyberUguiFactory
    {
        // 高端克制配色体系（90% 纯白 + 深曜石黑 + 冷灰层级，主题强调色仅用于关键提示）
        public static readonly Color BgGlassDark = new Color(0.045f, 0.060f, 0.088f, 0.90f);
        public static readonly Color BgCardSubtle = new Color(0.065f, 0.085f, 0.120f, 0.78f);
        public static readonly Color SurfaceBtn = new Color(1f, 1f, 1f, 0.065f);
        public static readonly Color SurfaceBtnHover = new Color(1f, 1f, 1f, 0.145f);
        public static readonly Color SurfaceBtnPress = new Color(1f, 1f, 1f, 0.22f);
        public static readonly Color Hairline = new Color(1f, 1f, 1f, 0.095f);

        public static readonly Color TextPrimary = new Color(0.965f, 0.972f, 0.985f, 1f);
        public static readonly Color TextMuted = new Color(0.70f, 0.76f, 0.84f, 1f);
        public static readonly Color TextDim = new Color(0.54f, 0.60f, 0.68f, 1f);

        public static readonly Color AccentCoral = new Color(1.00f, 0.275f, 0.345f, 1f);  // 生命 / 瓦洛兰特高光红
        public static readonly Color AccentTeal = new Color(0.18f, 0.88f, 0.84f, 1f);    // 护盾 / 主交互青
        public static readonly Color AccentAmber = new Color(0.96f, 0.74f, 0.26f, 1f);   // 暴击 / 宝箱 / 轨道炮
        public static readonly Color AccentMint = new Color(0.24f, 0.92f, 0.60f, 1f);    // 就绪 / 正向状态
        public static readonly Color AccentViolet = new Color(0.68f, 0.48f, 1.00f, 1f);  // 脉冲步枪 / 键位

        private static Font _uiFont;
        private static Font _numFont;
        private static Sprite _whiteSprite;
        private static Sprite _gradLeftSprite;
        private static Sprite _gradRightSprite;
        private static Sprite _gradCenterSprite;
        private static Sprite _adsRingSprite;
        private static Sprite _chevronSprite;

        public static Font UiFont
        {
            get
            {
                if (_uiFont == null)
                {
                    _uiFont = Font.CreateDynamicFontFromOSFont(
                        new[] { "Microsoft YaHei UI", "Microsoft YaHei", "Segoe UI Semibold", "PingFang SC", "Arial" }, 36);
                    if (_uiFont == null) _uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    if (_uiFont != null && _uiFont.material != null && _uiFont.material.mainTexture != null)
                    {
                        _uiFont.material.mainTexture.anisoLevel = 4;
                    }
                }
                return _uiFont;
            }
        }

        public static Font NumFont
        {
            get
            {
                if (_numFont == null)
                {
                    _numFont = Font.CreateDynamicFontFromOSFont(
                        new[] { "Bahnschrift", "Segoe UI Semibold", "DIN Alternate", "Microsoft YaHei UI", "Arial" }, 56);
                    if (_numFont == null) _numFont = UiFont;
                    if (_numFont != null && _numFont.material != null && _numFont.material.mainTexture != null)
                    {
                        _numFont.material.mainTexture.anisoLevel = 4;
                    }
                }
                return _numFont;
            }
        }

        public static Sprite WhiteSprite
        {
            get
            {
                if (_whiteSprite == null)
                {
                    var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                    var px = new Color[16];
                    for (int i = 0; i < 16; i++) px[i] = Color.white;
                    tex.SetPixels(px);
                    tex.Apply();
                    _whiteSprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
                }
                return _whiteSprite;
            }
        }

        public static Sprite GradLeftSprite => _gradLeftSprite ?? (_gradLeftSprite = BuildHorizontalGradSprite(leftToRight: true));
        public static Sprite GradRightSprite => _gradRightSprite ?? (_gradRightSprite = BuildHorizontalGradSprite(leftToRight: false));
        public static Sprite GradCenterSprite => _gradCenterSprite ?? (_gradCenterSprite = BuildCenterGradSprite());
        public static Sprite AdsRingSprite => _adsRingSprite ?? (_adsRingSprite = BuildAdsRingSprite());
        public static Sprite ChevronSprite => _chevronSprite ?? (_chevronSprite = BuildChevronSprite());

        private static Sprite BuildHorizontalGradSprite(bool leftToRight)
        {
            const int w = 128;
            var tex = new Texture2D(w, 2, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < w; x++)
            {
                float t = x / (float)(w - 1);
                float a = leftToRight ? Mathf.Pow(1f - t, 1.45f) : Mathf.Pow(t, 1.45f);
                Color c = new Color(1f, 1f, 1f, a);
                tex.SetPixel(x, 0, c);
                tex.SetPixel(x, 1, c);
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, 2), new Vector2(0.5f, 0.5f));
        }

        private static Sprite BuildCenterGradSprite()
        {
            const int w = 128;
            var tex = new Texture2D(w, 2, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < w; x++)
            {
                float d = Mathf.Abs((x / (float)(w - 1)) * 2f - 1f);
                float a = Mathf.SmoothStep(1f, 0f, Mathf.Pow(d, 1.8f));
                Color c = new Color(1f, 1f, 1f, a);
                tex.SetPixel(x, 0, c);
                tex.SetPixel(x, 1, c);
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, 2), new Vector2(0.5f, 0.5f));
        }

        private static Sprite BuildAdsRingSprite()
        {
            const int s = 256;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float half = (s - 1) * 0.5f;
            float rOuter = half - 10f;
            float rInner = rOuter - 2.4f;

            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = x - half;
                    float dy = y - half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Abs(Mathf.Atan2(dy, dx) * Mathf.Rad2Deg);

                    // 极简左右对称战术光弧（上下留白通透不挡视野）
                    bool inArc = (ang < 48f || ang > 132f);
                    float alpha = 0f;
                    if (inArc)
                    {
                        float aaOut = Mathf.Clamp01((rOuter + 1.2f - d) / 1.8f);
                        float aaIn = Mathf.Clamp01((d - (rInner - 1.2f)) / 1.8f);
                        alpha = aaOut * aaIn;
                    }

                    // 4 个微小刻度线
                    if (Mathf.Abs(dy) < 1.3f && d > rOuter - 12f && d < rOuter + 6f)
                        alpha = Mathf.Max(alpha, 0.92f);
                    if (Mathf.Abs(dx) < 1.3f && d > rOuter - 10f && d < rOuter + 2f)
                        alpha = Mathf.Max(alpha, 0.65f);

                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
        }

        private static Sprite BuildChevronSprite()
        {
            const int s = 64;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    // 朝上的极简锐利三角形箭头
                    float nx = (x - 31.5f) / 26f;
                    float ny = (y - 14f) / 38f;
                    float edge = 1f - Mathf.Abs(nx) * 1.35f;
                    bool inside = ny >= 0.12f && ny <= edge && ny >= (edge - 0.34f);
                    tex.SetPixel(x, y, inside ? Color.white : Color.clear);
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f));
        }

        public static RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform CreateStretch(string name, Transform parent, float padL = 0, float padB = 0, float padR = 0, float padT = 0)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padL, padB);
            rt.offsetMax = new Vector2(-padR, -padT);
            return rt;
        }

        public static Image CreatePanel(string name, Transform parent, Color color, Sprite sprite = null, bool raycast = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite != null ? sprite : WhiteSprite;
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        public static void AddHairlineBorder(Transform parent, Color color, float thickness = 1f)
        {
            // 极淡 1px 玻璃边缘线（绝非刺眼霓虹边框）
            MakeEdge("EdgeTop", parent, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, thickness), color);
            MakeEdge("EdgeBot", parent, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(0, thickness), color);
            MakeEdge("EdgeL", parent, new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), Vector2.zero, new Vector2(thickness, 0), color);
            MakeEdge("EdgeR", parent, new Vector2(1, 0), new Vector2(1, 1), new Vector2(1, 0.5f), Vector2.zero, new Vector2(thickness, 0), color);
        }

        private static void MakeEdge(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size, Color col)
        {
            var img = CreatePanel(name, parent, col);
            var rt = img.rectTransform;
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        public static Text CreateText(string name, Transform parent, string text, int fontSize, Color color,
            TextAnchor align = TextAnchor.MiddleLeft, bool numeric = false, bool bold = false, bool shadow = true)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = numeric ? NumFont : UiFont;
            t.text = text;
            // 保底最小字号 15，杜绝中文小字在窗口化/720p 下发糊发虚
            t.fontSize = Mathf.Max(15, fontSize);
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;

            if (shadow)
            {
                var sh = go.AddComponent<Shadow>();
                sh.effectColor = new Color(0f, 0f, 0f, 0.85f);
                sh.effectDistance = new Vector2(1.25f, -1.25f);
            }
            return t;
        }

        public static Button CreateCleanButton(string name, Transform parent, string label, Color accent, bool primary, UnityAction onClick,
            out Text labelOut, out Image bgOut, out Image accentStripOut, int fontSize = 18)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);

            var bg = go.GetComponent<Image>();
            bg.sprite = WhiteSprite;
            bg.color = primary ? new Color(accent.r, accent.g, accent.b, 0.92f) : SurfaceBtn;
            bg.raycastTarget = true;

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = bg;
            var cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = primary ? new Color(1.08f, 1.08f, 1.08f, 1f) : new Color(1.55f, 1.55f, 1.55f, 1f);
            cb.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            cb.selectedColor = Color.white;
            cb.fadeDuration = 0.08f;
            btn.colors = cb;

            // 左侧 3px 精简强调条（非主按钮时提供优雅层次）
            var strip = CreatePanel("AccentStrip", go.transform, primary ? Color.white : accent);
            var srt = strip.rectTransform;
            srt.anchorMin = new Vector2(0, 0);
            srt.anchorMax = new Vector2(0, 1);
            srt.pivot = new Vector2(0, 0.5f);
            srt.anchoredPosition = Vector2.zero;
            srt.sizeDelta = new Vector2(primary ? 4f : 3f, 0f);
            strip.color = primary ? new Color(1f, 1f, 1f, 0.85f) : new Color(accent.r, accent.g, accent.b, 0.75f);

            if (!primary) AddHairlineBorder(go.transform, Hairline, 1f);

            var txt = CreateText("Label", go.transform, label, fontSize,
                primary ? new Color(0.03f, 0.05f, 0.08f, 1f) : TextPrimary,
                TextAnchor.MiddleCenter, numeric: false, bold: primary, shadow: !primary);
            var trt = txt.rectTransform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(12, 0);
            trt.offsetMax = new Vector2(-12, 0);

            btn.onClick.AddListener(() =>
            {
                CyberAudio.PlayUiClick();
                onClick?.Invoke();
            });

            labelOut = txt;
            bgOut = bg;
            accentStripOut = strip;
            return btn;
        }

        public static void StyleButtonActive(Image bg, Image strip, Text label, Color accent, bool active)
        {
            if (bg != null) bg.color = active ? new Color(accent.r, accent.g, accent.b, 0.92f) : SurfaceBtn;
            if (strip != null) strip.color = active ? new Color(1f, 1f, 1f, 0.85f) : new Color(accent.r, accent.g, accent.b, 0.65f);
            if (label != null)
            {
                label.color = active ? new Color(0.03f, 0.05f, 0.08f, 1f) : TextPrimary;
                label.fontStyle = active ? FontStyle.Bold : FontStyle.Normal;
            }
        }

        public static Slider CreateSliderRow(Transform parent, float yTop, float width, string label, float min, float max, float initial,
            Color accent, Func<float, string> formatter, Action<float> onChanged, out Text valueText)
        {
            var row = CreateRect("SliderRow_" + label, parent, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(0, -yTop), new Vector2(width, 52f));

            var lbl = CreateText("Label", row, label, 18, TextPrimary, TextAnchor.MiddleLeft, bold: false, shadow: false);
            lbl.rectTransform.anchorMin = new Vector2(0, 1);
            lbl.rectTransform.anchorMax = new Vector2(0.75f, 1);
            lbl.rectTransform.pivot = new Vector2(0, 1);
            lbl.rectTransform.anchoredPosition = new Vector2(0, 0);
            lbl.rectTransform.sizeDelta = new Vector2(0, 24f);

            var val = CreateText("Value", row, formatter(initial), 18, accent, TextAnchor.MiddleRight, numeric: true, bold: true, shadow: false);
            val.rectTransform.anchorMin = new Vector2(0.72f, 1);
            val.rectTransform.anchorMax = new Vector2(1, 1);
            val.rectTransform.pivot = new Vector2(1, 1);
            val.rectTransform.anchoredPosition = new Vector2(0, 0);
            val.rectTransform.sizeDelta = new Vector2(0, 24f);
            valueText = val;

            var sliderGo = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
            sliderGo.transform.SetParent(row, false);
            var srt = sliderGo.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0, 0);
            srt.anchorMax = new Vector2(1, 0);
            srt.pivot = new Vector2(0.5f, 0);
            srt.anchoredPosition = new Vector2(0, 6f);
            srt.sizeDelta = new Vector2(0, 20f);

            // 轨道底槽
            var trackBg = CreatePanel("TrackBg", sliderGo.transform, new Color(1f, 1f, 1f, 0.12f), raycast: true);
            trackBg.rectTransform.anchorMin = new Vector2(0, 0.5f);
            trackBg.rectTransform.anchorMax = new Vector2(1, 0.5f);
            trackBg.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            trackBg.rectTransform.sizeDelta = new Vector2(0, 5f);

            var fillArea = CreateRect("FillArea", sliderGo.transform, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-10f, 5f));
            var fill = CreatePanel("Fill", fillArea, accent);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.sizeDelta = Vector2.zero;

            var handleArea = CreateRect("HandleArea", sliderGo.transform, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(-14f, 0f));
            var handle = CreatePanel("Handle", handleArea, Color.white, raycast: true);
            handle.rectTransform.sizeDelta = new Vector2(14f, 18f);

            var slider = sliderGo.GetComponent<Slider>();
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = initial;
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;

            Text capturedVal = val;
            slider.onValueChanged.AddListener(v =>
            {
                capturedVal.text = formatter(v);
                onChanged?.Invoke(v);
            });

            return slider;
        }

        public static Button CreateToggleRow(Transform parent, float yTop, float width, string label, bool initial, Color accent,
            Action<bool> onChanged, out Image pillBg, out RectTransform knobRt, out Text stateTxt)
        {
            var go = new GameObject("ToggleRow_" + label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(0, -yTop);
            rt.sizeDelta = new Vector2(width, 40f);

            var rowBg = go.GetComponent<Image>();
            rowBg.sprite = WhiteSprite;
            rowBg.color = new Color(1f, 1f, 1f, 0.025f);
            rowBg.raycastTarget = true;

            var lbl = CreateText("Label", rt, label, 17, TextPrimary, TextAnchor.MiddleLeft, shadow: false);
            lbl.rectTransform.anchorMin = new Vector2(0, 0);
            lbl.rectTransform.anchorMax = new Vector2(1, 1);
            lbl.rectTransform.offsetMin = new Vector2(10, 0);
            lbl.rectTransform.offsetMax = new Vector2(-96, 0);

            var pill = CreatePanel("SwitchPill", rt, initial ? accent : new Color(1f, 1f, 1f, 0.14f));
            pill.rectTransform.anchorMin = new Vector2(1, 0.5f);
            pill.rectTransform.anchorMax = new Vector2(1, 0.5f);
            pill.rectTransform.pivot = new Vector2(1, 0.5f);
            pill.rectTransform.anchoredPosition = new Vector2(-10, 0);
            pill.rectTransform.sizeDelta = new Vector2(52f, 24f);

            var knob = CreatePanel("Knob", pill.transform, Color.white);
            knob.rectTransform.anchorMin = new Vector2(0, 0.5f);
            knob.rectTransform.anchorMax = new Vector2(0, 0.5f);
            knob.rectTransform.pivot = new Vector2(0, 0.5f);
            knob.rectTransform.sizeDelta = new Vector2(18f, 18f);
            knob.rectTransform.anchoredPosition = new Vector2(initial ? 31f : 3f, 0);

            var st = CreateText("State", rt, initial ? "ON" : "OFF", 14, initial ? accent : TextDim, TextAnchor.MiddleRight, numeric: true, bold: true, shadow: false);
            st.rectTransform.anchorMin = new Vector2(1, 0.5f);
            st.rectTransform.anchorMax = new Vector2(1, 0.5f);
            st.rectTransform.pivot = new Vector2(1, 0.5f);
            st.rectTransform.anchoredPosition = new Vector2(-70f, 0);
            st.rectTransform.sizeDelta = new Vector2(40f, 24f);

            pillBg = pill;
            knobRt = knob.rectTransform;
            stateTxt = st;

            bool current = initial;
            Image cPill = pill;
            RectTransform cKnob = knob.rectTransform;
            Text cSt = st;
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = rowBg;
            btn.onClick.AddListener(() =>
            {
                current = !current;
                CyberAudio.PlayUiClick();
                UpdateToggleVisual(cPill, cKnob, cSt, current, accent);
                onChanged?.Invoke(current);
            });
            return btn;
        }

        public static void UpdateToggleVisual(Image pill, RectTransform knob, Text stateTxt, bool value, Color accent)
        {
            if (pill != null) pill.color = value ? accent : new Color(1f, 1f, 1f, 0.14f);
            if (knob != null) knob.anchoredPosition = new Vector2(value ? 31f : 3f, 0);
            if (stateTxt != null)
            {
                stateTxt.text = value ? "ON" : "OFF";
                stateTxt.color = value ? accent : TextDim;
            }
        }
    }
}
