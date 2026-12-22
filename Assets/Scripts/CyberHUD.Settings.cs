using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using U = CyberKnight.CyberUguiFactory;

namespace CyberKnight
{
    public partial class CyberHUD
    {
        // ============================================================
        // 4. 清爽三分页 Esc 暂停与设置面板（支持实时拖动预览场景亮度！）
        // ============================================================
        private void BuildSettingsOverlay()
        {
            _settingsBackdrop = U.CreatePanel("SettingsOverlay", _canvasRt, new Color(0.012f, 0.018f, 0.032f, 0.50f), raycast: true);
            _settingsBackdrop.rectTransform.anchorMin = Vector2.zero; _settingsBackdrop.rectTransform.anchorMax = Vector2.one; _settingsBackdrop.rectTransform.sizeDelta = Vector2.zero;
            _settingsRoot = _settingsBackdrop.gameObject;

            const float pad = 44f;
            const float modalW = 1200f;
            const float modalH = 780f;
            const float contentW = modalW - pad * 2f;   // 1112
            const float contentH = 500f;
            const float tabsY = -94f;
            const float tabsH = 46f;
            const float tabGap = 12f;
            float tabW = (contentW - tabGap * 3f) / 4f;

            var modal = U.CreatePanel("SettingsModal", _settingsBackdrop.transform, U.BgGlassDark);
            var mrt = modal.rectTransform;
            mrt.anchorMin = new Vector2(0.5f, 0.5f); mrt.anchorMax = new Vector2(0.5f, 0.5f);
            mrt.sizeDelta = new Vector2(modalW, modalH);
            U.AddHairlineBorder(mrt, U.Hairline, 1f);

            // 顶部柔和渐变光带，让终端面板更有空间层次
            var headerGlow = U.CreatePanel("HeaderGlow", mrt, new Color(0.18f, 0.88f, 0.84f, 0.055f), U.GradLeftSprite);
            headerGlow.rectTransform.anchorMin = new Vector2(0f, 1f); headerGlow.rectTransform.anchorMax = new Vector2(1f, 1f);
            headerGlow.rectTransform.pivot = new Vector2(0.5f, 1f);
            headerGlow.rectTransform.anchoredPosition = Vector2.zero;
            headerGlow.rectTransform.sizeDelta = new Vector2(0f, 118f);

            var topStripe = U.CreatePanel("TopStripe", mrt, U.AccentTeal);
            topStripe.rectTransform.anchorMin = new Vector2(0, 1); topStripe.rectTransform.anchorMax = new Vector2(1, 1); topStripe.rectTransform.pivot = new Vector2(0.5f, 1);
            topStripe.rectTransform.sizeDelta = new Vector2(0, 3f);

            var kicker = U.CreateText("Kicker", mrt, "CYBERKNIGHT  //  SYSTEM CONSOLE", 12, new Color(0.18f, 0.88f, 0.84f, 0.85f), TextAnchor.MiddleLeft, numeric: true, shadow: false);
            kicker.rectTransform.anchorMin = new Vector2(0, 1); kicker.rectTransform.anchorMax = new Vector2(0, 1); kicker.rectTransform.pivot = new Vector2(0, 1);
            kicker.rectTransform.anchoredPosition = new Vector2(pad, -14f); kicker.rectTransform.sizeDelta = new Vector2(600f, 16f);

            _settingsHeaderTitle = U.CreateText("HeaderTitle", mrt, "PAUSED  //  暂停与设置", 28, U.TextPrimary, TextAnchor.MiddleLeft, bold: true);
            _settingsHeaderTitle.rectTransform.anchorMin = new Vector2(0, 1); _settingsHeaderTitle.rectTransform.anchorMax = new Vector2(0.7f, 1); _settingsHeaderTitle.rectTransform.pivot = new Vector2(0, 1);
            _settingsHeaderTitle.rectTransform.anchoredPosition = new Vector2(pad, -32f); _settingsHeaderTitle.rectTransform.sizeDelta = new Vector2(0, 38f);

            _settingsHeaderHint = U.CreateText("HeaderHint", mrt, "按 ESC 返回战斗", 14, U.TextMuted, TextAnchor.MiddleRight);
            _settingsHeaderHint.rectTransform.anchorMin = new Vector2(0.65f, 1); _settingsHeaderHint.rectTransform.anchorMax = new Vector2(1, 1); _settingsHeaderHint.rectTransform.pivot = new Vector2(1, 1);
            _settingsHeaderHint.rectTransform.anchoredPosition = new Vector2(-pad, -44f); _settingsHeaderHint.rectTransform.sizeDelta = new Vector2(0, 26f);

            // 四分页顶栏（画面与亮度 / 音频与操控 / 快捷键绑定 / 武器档案）
            var tabBarBg = U.CreatePanel("TabBarBg", mrt, new Color(1f, 1f, 1f, 0.022f));
            tabBarBg.rectTransform.anchorMin = new Vector2(0, 1); tabBarBg.rectTransform.anchorMax = new Vector2(0, 1); tabBarBg.rectTransform.pivot = new Vector2(0, 1);
            tabBarBg.rectTransform.anchoredPosition = new Vector2(pad, tabsY); tabBarBg.rectTransform.sizeDelta = new Vector2(contentW, tabsH);
            U.AddHairlineBorder(tabBarBg.transform, U.Hairline, 1f);

            string[] tabTitles = { "画面与亮度", "音频与操控", "快捷键绑定", "武器档案" };
            Color[] tabCols = { U.AccentMint, U.AccentTeal, U.AccentViolet, U.AccentAmber };
            for (int t = 0; t < 4; t++)
            {
                int idx = t;
                var tb = U.CreateCleanButton($"Tab_{t}", mrt, $"0{t + 1}  {tabTitles[t]}", tabCols[t], primary: t == 0, () => SwitchSettingsTab(idx),
                    out _tabBtnLabels[t], out _tabBtnBgs[t], out _tabBtnStrips[t], fontSize: 16);
                var trt = tb.GetComponent<RectTransform>();
                trt.anchorMin = new Vector2(0, 1); trt.anchorMax = new Vector2(0, 1); trt.pivot = new Vector2(0, 1);
                trt.anchoredPosition = new Vector2(pad + t * (tabW + tabGap), tabsY);
                trt.sizeDelta = new Vector2(tabW, tabsH);
            }

            var sep = U.CreatePanel("Sep", mrt, U.Hairline);
            sep.rectTransform.anchorMin = new Vector2(0, 1); sep.rectTransform.anchorMax = new Vector2(1, 1); sep.rectTransform.pivot = new Vector2(0.5f, 1);
            sep.rectTransform.anchoredPosition = new Vector2(0, -152f); sep.rectTransform.sizeDelta = new Vector2(-pad * 2f, 1f);

            for (int t = 0; t < 4; t++)
            {
                var p = U.CreateRect($"TabPage_{t}", mrt, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1),
                    new Vector2(pad, -170f), new Vector2(contentW, contentH));
                _tabPages[t] = p.gameObject;
                var pageBg = U.CreatePanel("PageBg", p, new Color(1f, 1f, 1f, 0.022f));
                pageBg.rectTransform.anchorMin = Vector2.zero; pageBg.rectTransform.anchorMax = Vector2.one; pageBg.rectTransform.sizeDelta = Vector2.zero;
                U.AddHairlineBorder(p, U.Hairline, 1f);
            }

            BuildTabGraphics(_tabPages[0].transform, contentW);
            BuildTabAudioControls(_tabPages[1].transform, contentW);
            BuildTabKeybinds(_tabPages[2].transform, contentW);
            BuildArmoryTab(_tabPages[3].transform, contentW, contentH);

            // 底部按钮栏背景与分离线（主菜单版 / 战斗暂停版）
            var footerBg = U.CreatePanel("FooterBg", mrt, new Color(0f, 0f, 0f, 0.18f));
            footerBg.rectTransform.anchorMin = new Vector2(0, 0); footerBg.rectTransform.anchorMax = new Vector2(1, 0); footerBg.rectTransform.pivot = new Vector2(0.5f, 0);
            footerBg.rectTransform.anchoredPosition = Vector2.zero; footerBg.rectTransform.sizeDelta = new Vector2(0, 92f);

            var sepBot = U.CreatePanel("SepBot", mrt, U.Hairline);
            sepBot.rectTransform.anchorMin = new Vector2(0, 0); sepBot.rectTransform.anchorMax = new Vector2(1, 0); sepBot.rectTransform.pivot = new Vector2(0.5f, 0);
            sepBot.rectTransform.anchoredPosition = new Vector2(0, 92f); sepBot.rectTransform.sizeDelta = new Vector2(-pad * 2f, 1f);

            var fTitle = U.CreateRect("FooterTitle", mrt, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 22f), new Vector2(-pad * 2f, 50f));
            _footerTitleRow = fTitle.gameObject;
            var bBackTitle = U.CreateCleanButton("BtnBackTitle", fTitle, "返回主菜单", U.AccentTeal, true, () =>
            {
                _rebindingSlot = RebindSlot.None;
                _titleSettingsOpen = false;
            }, out _, out _, out _, 17);
            SetRowBtn(bBackTitle.GetComponent<RectTransform>(), 0, 2, 16f);
            var bResetTitle = U.CreateCleanButton("BtnResetTitle", fTitle, "恢复默认设置", U.AccentAmber, false, () =>
            {
                _rebindingSlot = RebindSlot.None;
                CyberSettings.ResetDefaults();
                SyncSettingsControlsFromState();
            }, out _, out _, out _, 17);
            SetRowBtn(bResetTitle.GetComponent<RectTransform>(), 1, 2, 16f);

            var fPause = U.CreateRect("FooterPause", mrt, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 22f), new Vector2(-pad * 2f, 50f));
            _footerPauseRow = fPause.gameObject;
            var bResume = U.CreateCleanButton("BtnResume", fPause, "继续战斗", U.AccentTeal, true, () =>
            {
                _rebindingSlot = RebindSlot.None;
                _player.SetPaused(false);
            }, out _, out _, out _, 17);
            SetRowBtn(bResume.GetComponent<RectTransform>(), 0, 4, 14f);

            var bRestart = U.CreateCleanButton("BtnRestart", fPause, "重新开始", U.AccentAmber, false, () =>
            {
                _rebindingSlot = RebindSlot.None;
                _room.StartNewRun();
            }, out _, out _, out _, 17);
            SetRowBtn(bRestart.GetComponent<RectTransform>(), 1, 4, 14f);

            var bMain = U.CreateCleanButton("BtnMainMenu", fPause, "返回主菜单", U.TextMuted, false, () =>
            {
                _rebindingSlot = RebindSlot.None;
                _room.EnterTitleScreen();
            }, out _, out _, out _, 17);
            SetRowBtn(bMain.GetComponent<RectTransform>(), 2, 4, 14f);

            var bQuit = U.CreateCleanButton("BtnQuitPause", fPause, "退出游戏", U.AccentCoral, false, QuitGame, out _, out _, out _, 17);
            SetRowBtn(bQuit.GetComponent<RectTransform>(), 3, 4, 14f);

            AddCornerBrackets(mrt, new Color(0.18f, 0.88f, 0.84f, 0.55f), 10f, 22f, 1.5f);

            _settingsRoot.SetActive(false);
        }

        private static void AddCornerBrackets(Transform parent, Color color, float inset, float length, float thickness)
        {
            for (int c = 0; c < 4; c++)
            {
                float ax = (c & 1) == 0 ? 0f : 1f;
                float ay = c < 2 ? 1f : 0f;
                Vector2 anchor = new Vector2(ax, ay);
                Vector2 pos = new Vector2(ax == 0f ? inset : -inset, ay == 1f ? -inset : inset);

                var h = U.CreatePanel($"CornerH_{c}", parent, color);
                h.rectTransform.anchorMin = h.rectTransform.anchorMax = anchor;
                h.rectTransform.pivot = anchor;
                h.rectTransform.anchoredPosition = pos;
                h.rectTransform.sizeDelta = new Vector2(length, thickness);

                var v = U.CreatePanel($"CornerV_{c}", parent, color);
                v.rectTransform.anchorMin = v.rectTransform.anchorMax = anchor;
                v.rectTransform.pivot = anchor;
                v.rectTransform.anchoredPosition = pos;
                v.rectTransform.sizeDelta = new Vector2(thickness, length);
            }
        }

        private static void SetRowBtn(RectTransform rt, int idx, int count, float gap)
        {
            float frac = 1f / count;
            rt.anchorMin = new Vector2(idx * frac, 0);
            rt.anchorMax = new Vector2((idx + 1) * frac, 1);
            rt.offsetMin = new Vector2(idx == 0 ? 0f : gap * 0.5f, 0f);
            rt.offsetMax = new Vector2(idx == count - 1 ? 0f : -gap * 0.5f, 0f);
        }

        private void BuildTabGraphics(Transform parent, float w)
        {
            float y = 0f;
            _slBright = U.CreateSliderRow(parent, y, w, "场景环境亮度（拖动实时预览背后空间站明暗）", 0.60f, 1.80f, CyberSettings.EnvironmentBrightness,
                U.AccentAmber, v => $"{Mathf.RoundToInt(v * 100f)}%", v =>
                {
                    CyberSettings.EnvironmentBrightness = v;
                    CyberSettings.ApplyBrightnessNow();
                    CyberSettings.Save();
                }, out _valBright);
            y += 54f;

            _slRenderScale = U.CreateSliderRow(parent, y, w, "3D 动态渲染精度（核显提帧神器 · 文字永远 100% 锐利）", 0.60f, 1.00f, CyberSettings.RenderScale,
                U.AccentMint, v => $"{Mathf.RoundToInt(v * 100f)}%", v =>
                {
                    CyberSettings.RenderScale = v;
                    CyberRenderScale.Refresh();
                    CyberSettings.Save();
                }, out _valRenderScale);
            y += 56f;

            var qLbl = U.CreateText("QLbl", parent, "四档实时画质预设", 16, U.TextPrimary, TextAnchor.MiddleLeft, shadow: false);
            qLbl.rectTransform.anchorMin = new Vector2(0, 1); qLbl.rectTransform.anchorMax = new Vector2(1, 1); qLbl.rectTransform.pivot = new Vector2(0, 1);
            qLbl.rectTransform.anchoredPosition = new Vector2(0, -y); qLbl.rectTransform.sizeDelta = new Vector2(0, 22f);
            y += 26f;

            string[] qNames = { "极速 (Low)", "流畅 (Med)", "高清 (High)", "极致 (Ultra)" };
            Color[] qCols = { U.AccentMint, U.AccentTeal, U.AccentAmber, U.AccentCoral };
            float qGap = 12f;
            float qW = (w - qGap * 3f) / 4f;
            for (int qi = 0; qi < 4; qi++)
            {
                QualityPreset preset = (QualityPreset)qi;
                var qb = U.CreateCleanButton($"Qual_{qi}", parent, qNames[qi], qCols[qi], primary: CyberSettings.QualityLevel == preset, () =>
                {
                    CyberSettings.QualityLevel = preset;
                    CyberSettings.Save();
                    RefreshQualityButtons();
                }, out _qualLabels[qi], out _qualBgs[qi], out _qualStrips[qi], fontSize: 16);
                var qrt = qb.GetComponent<RectTransform>();
                qrt.anchorMin = new Vector2(0, 1); qrt.anchorMax = new Vector2(0, 1); qrt.pivot = new Vector2(0, 1);
                qrt.anchoredPosition = new Vector2(qi * (qW + qGap), -y);
                qrt.sizeDelta = new Vector2(qW, 38f);
            }
            y += 42f;

            _qualSummaryText = U.CreateText("QSum", parent, CyberSettings.GetQualitySummary(CyberSettings.QualityLevel), 14, U.TextMuted, TextAnchor.MiddleLeft, shadow: false);
            _qualSummaryText.rectTransform.anchorMin = new Vector2(0, 1); _qualSummaryText.rectTransform.anchorMax = new Vector2(1, 1); _qualSummaryText.rectTransform.pivot = new Vector2(0, 1);
            _qualSummaryText.rectTransform.anchoredPosition = new Vector2(2f, -y); _qualSummaryText.rectTransform.sizeDelta = new Vector2(0, 20f);
            y += 28f;

            _slFov = U.CreateSliderRow(parent, y, w, "基础视野（垂直 FOV）", 55f, 80f, CyberSettings.BaseFov,
                U.AccentTeal, v => $"{Mathf.RoundToInt(v)}°", v =>
                {
                    CyberSettings.BaseFov = v;
                    CyberSettings.Save();
                }, out _valFov);
            y += 56f;

            U.CreateToggleRow(parent, y, w, "防晕 3D 舒适模式（稳视野 / 去倾斜 / 减晃动）", CyberSettings.AntiMotionSickness, U.AccentMint, v =>
            {
                CyberSettings.AntiMotionSickness = v; CyberSettings.Save();
            }, out _tgAntiMsPill, out _tgAntiMsKnob, out _tgAntiMsTxt);
            y += 42f;

            U.CreateToggleRow(parent, y, w, "垂直同步稳帧（VSync，消除画面撕裂）", CyberSettings.VSyncEnabled, U.AccentTeal, v =>
            {
                CyberSettings.VSyncEnabled = v; CyberSettings.Save();
            }, out _tgVsyncPill, out _tgVsyncKnob, out _tgVsyncTxt);
            y += 42f;

            U.CreateToggleRow(parent, y, w, "右上角显示轻量实时帧率 (FPS)", CyberSettings.ShowFps, U.AccentMint, v =>
            {
                CyberSettings.ShowFps = v; CyberSettings.Save();
            }, out _tgFpsPill, out _tgFpsKnob, out _tgFpsTxt);
        }

        private void BuildTabAudioControls(Transform parent, float w)
        {
            float y = 0f;
            _slMaster = U.CreateSliderRow(parent, y, w, "总音量 (Master)", 0f, 1f, CyberSettings.MasterVolume,
                U.AccentTeal, v => $"{Mathf.RoundToInt(v * 100f)}%", v => { CyberSettings.MasterVolume = v; CyberSettings.Save(); }, out _valMaster);
            y += 62f;

            _slSfx = U.CreateSliderRow(parent, y, w, "战斗音效 (SFX)", 0f, 1f, CyberSettings.SfxVolume,
                U.AccentTeal, v => $"{Mathf.RoundToInt(v * 100f)}%", v => { CyberSettings.SfxVolume = v; CyberSettings.Save(); }, out _valSfx);
            y += 62f;

            _slBgm = U.CreateSliderRow(parent, y, w, "背景音乐 (BGM)", 0f, 1f, CyberSettings.BgmVolume,
                U.AccentTeal, v => $"{Mathf.RoundToInt(v * 100f)}%", v => { CyberSettings.BgmVolume = v; CyberSettings.Save(); }, out _valBgm);
            y += 72f;

            _slSens = U.CreateSliderRow(parent, y, w, "鼠标灵敏度", 0.3f, 4.5f, CyberSettings.MouseSensitivity,
                U.AccentAmber, v => $"{v:F2}", v => { CyberSettings.MouseSensitivity = v; CyberSettings.Save(); }, out _valSens);
            y += 62f;

            _slAds = U.CreateSliderRow(parent, y, w, "右键瞄准灵敏度倍率", 0.2f, 1.0f, CyberSettings.AdsSensitivityMultiplier,
                U.AccentAmber, v => $"{v:F2}x", v => { CyberSettings.AdsSensitivityMultiplier = v; CyberSettings.Save(); }, out _valAds);
            y += 66f;

            U.CreateToggleRow(parent, y, w, "反转鼠标 Y 轴", CyberSettings.InvertMouseY, U.AccentTeal, v =>
            {
                CyberSettings.InvertMouseY = v; CyberSettings.Save();
            }, out _tgInvYPill, out _tgInvYKnob, out _tgInvYTxt);
            y += 46f;

            U.CreateToggleRow(parent, y, w, "显示受损敌人血条与屏幕边缘方向箭头", CyberSettings.ShowEnemyMarkers, U.AccentTeal, v =>
            {
                CyberSettings.ShowEnemyMarkers = v; CyberSettings.Save();
            }, out _tgMarkerPill, out _tgMarkerKnob, out _tgMarkerTxt);
        }

        private void BuildTabKeybinds(Transform parent, float w)
        {
            var hint = U.CreateText("KbHint", parent, "点击右侧按键框后按任意键位完成绑定（支持鼠标侧键/右键，Esc 取消）", 15, U.TextMuted, TextAnchor.MiddleLeft, shadow: false);
            hint.rectTransform.anchorMin = new Vector2(0, 1); hint.rectTransform.anchorMax = new Vector2(1, 1); hint.rectTransform.pivot = new Vector2(0, 1);
            hint.rectTransform.anchoredPosition = new Vector2(0, 0); hint.rectTransform.sizeDelta = new Vector2(0, 24f);

            float colGap = 36f;
            float colW = (w - colGap) * 0.5f;

            var leftSlots = new (string name, RebindSlot slot)[]
            {
                ("快跑 (Sprint)", RebindSlot.Sprint),
                ("战术冲刺 (Dash)", RebindSlot.Slide),
                ("精确瞄准 (Aim)", RebindSlot.Aim),
                ("换子弹 (Reload)", RebindSlot.Reload),
            };
            var rightSlots = new (string name, RebindSlot slot)[]
            {
                ("开启宝箱 (Interact)", RebindSlot.Interact),
                ("跳跃 (Jump)", RebindSlot.Jump),
                ("静音音乐 (Mute BGM)", RebindSlot.MuteBgm),
                ("重开本局 (Restart)", RebindSlot.Restart),
            };

            for (int i = 0; i < 4; i++)
            {
                BuildKeybindRow(parent, 0f, 44f + i * 58f, colW, leftSlots[i].name, leftSlots[i].slot);
                BuildKeybindRow(parent, colW + colGap, 44f + i * 58f, colW, rightSlots[i].name, rightSlots[i].slot);
            }

            _sharedKeyTipText = U.CreateText("SharedTip", parent, "", 15, U.TextMuted, TextAnchor.MiddleLeft, shadow: false);
            _sharedKeyTipText.rectTransform.anchorMin = new Vector2(0, 1); _sharedKeyTipText.rectTransform.anchorMax = new Vector2(1, 1); _sharedKeyTipText.rectTransform.pivot = new Vector2(0, 1);
            _sharedKeyTipText.rectTransform.anchoredPosition = new Vector2(0, -296f); _sharedKeyTipText.rectTransform.sizeDelta = new Vector2(0, 28f);

            var resetBtn = U.CreateCleanButton("BtnResetKb", parent, "恢复全部默认键位与设置", U.AccentAmber, false, () =>
            {
                _rebindingSlot = RebindSlot.None;
                CyberSettings.ResetDefaults();
                SyncSettingsControlsFromState();
            }, out _, out _, out _, 16);
            var rrt = resetBtn.GetComponent<RectTransform>();
            rrt.anchorMin = new Vector2(1, 1); rrt.anchorMax = new Vector2(1, 1); rrt.pivot = new Vector2(1, 1);
            rrt.anchoredPosition = new Vector2(0, -342f); rrt.sizeDelta = new Vector2(240f, 44f);
        }

        private void BuildKeybindRow(Transform parent, float x, float y, float w, string label, RebindSlot slot)
        {
            var row = U.CreateRect($"Kb_{slot}", parent, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1),
                new Vector2(x, -y), new Vector2(w, 44f));

            var lbl = U.CreateText("Lbl", row, label, 16, U.TextPrimary, TextAnchor.MiddleLeft, shadow: false);
            lbl.rectTransform.anchorMin = new Vector2(0, 0); lbl.rectTransform.anchorMax = new Vector2(0.58f, 1); lbl.rectTransform.sizeDelta = Vector2.zero;

            var btn = U.CreateCleanButton("Btn", row, "", U.AccentTeal, false, () =>
            {
                _rebindingSlot = _rebindingSlot == slot ? RebindSlot.None : slot;
                _rebindStartTime = Time.unscaledTime;
                RefreshKeybindLabels();
            }, out Text btnLbl, out Image btnBg, out Image btnStrip, fontSize: 15);
            var brt = btn.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(1, 0.5f); brt.anchorMax = new Vector2(1, 0.5f); brt.pivot = new Vector2(1, 0.5f);
            brt.anchoredPosition = Vector2.zero; brt.sizeDelta = new Vector2(152f, 38f);

            _rebindButtons[slot] = (btnLbl, btnBg, btnStrip);
        }

        private void SwitchSettingsTab(int tab)
        {
            _settingsTab = Mathf.Clamp(tab, 0, 3);
            _rebindingSlot = RebindSlot.None;
            Color[] cols = { U.AccentMint, U.AccentTeal, U.AccentViolet, U.AccentAmber };
            for (int i = 0; i < 4; i++)
            {
                if (_tabPages[i] != null) _tabPages[i].SetActive(i == _settingsTab);
                U.StyleButtonActive(_tabBtnBgs[i], _tabBtnStrips[i], _tabBtnLabels[i], cols[i], active: i == _settingsTab);
            }
            if (_settingsTab == 3) _armoryDirty = true;
            if (_armoryPreview != null && _settingsTab != 3) _armoryPreview.SetVisible(false);
            if (_settingsBackdrop != null)
            {
                _settingsBackdrop.color = new Color(0.012f, 0.018f, 0.032f, _settingsTab == 0 ? 0.36f : 0.72f);
            }
            RefreshKeybindLabels();
        }

        private void SyncSettingsControlsFromState()
        {
            if (_slBright != null) { _slBright.SetValueWithoutNotify(CyberSettings.EnvironmentBrightness); _valBright.text = $"{Mathf.RoundToInt(CyberSettings.EnvironmentBrightness * 100f)}%"; }
            if (_slRenderScale != null) { _slRenderScale.SetValueWithoutNotify(CyberSettings.RenderScale); _valRenderScale.text = $"{Mathf.RoundToInt(CyberSettings.RenderScale * 100f)}%"; }
            if (_slFov != null) { _slFov.SetValueWithoutNotify(CyberSettings.BaseFov); _valFov.text = $"{Mathf.RoundToInt(CyberSettings.BaseFov)}°"; }
            if (_slMaster != null) { _slMaster.SetValueWithoutNotify(CyberSettings.MasterVolume); _valMaster.text = $"{Mathf.RoundToInt(CyberSettings.MasterVolume * 100f)}%"; }
            if (_slSfx != null) { _slSfx.SetValueWithoutNotify(CyberSettings.SfxVolume); _valSfx.text = $"{Mathf.RoundToInt(CyberSettings.SfxVolume * 100f)}%"; }
            if (_slBgm != null) { _slBgm.SetValueWithoutNotify(CyberSettings.BgmVolume); _valBgm.text = $"{Mathf.RoundToInt(CyberSettings.BgmVolume * 100f)}%"; }
            if (_slSens != null) { _slSens.SetValueWithoutNotify(CyberSettings.MouseSensitivity); _valSens.text = $"{CyberSettings.MouseSensitivity:F2}"; }
            if (_slAds != null) { _slAds.SetValueWithoutNotify(CyberSettings.AdsSensitivityMultiplier); _valAds.text = $"{CyberSettings.AdsSensitivityMultiplier:F2}x"; }

            U.UpdateToggleVisual(_tgAntiMsPill, _tgAntiMsKnob, _tgAntiMsTxt, CyberSettings.AntiMotionSickness, U.AccentMint);
            U.UpdateToggleVisual(_tgVsyncPill, _tgVsyncKnob, _tgVsyncTxt, CyberSettings.VSyncEnabled, U.AccentTeal);
            U.UpdateToggleVisual(_tgFpsPill, _tgFpsKnob, _tgFpsTxt, CyberSettings.ShowFps, U.AccentMint);
            U.UpdateToggleVisual(_tgInvYPill, _tgInvYKnob, _tgInvYTxt, CyberSettings.InvertMouseY, U.AccentTeal);
            U.UpdateToggleVisual(_tgMarkerPill, _tgMarkerKnob, _tgMarkerTxt, CyberSettings.ShowEnemyMarkers, U.AccentTeal);

            RefreshQualityButtons();
            RefreshKeybindLabels();
        }

        private void RefreshQualityButtons()
        {
            Color[] qCols = { U.AccentMint, U.AccentTeal, U.AccentAmber, U.AccentCoral };
            for (int i = 0; i < 4; i++)
            {
                U.StyleButtonActive(_qualBgs[i], _qualStrips[i], _qualLabels[i], qCols[i], active: (int)CyberSettings.QualityLevel == i);
            }
            if (_qualSummaryText != null) _qualSummaryText.text = CyberSettings.GetQualitySummary(CyberSettings.QualityLevel);
        }

        private void RefreshKeybindLabels()
        {
            foreach (var kv in _rebindButtons)
            {
                bool waiting = _rebindingSlot == kv.Key;
                kv.Value.label.text = waiting ? "请按新键..." : CyberSettings.FormatKey(GetKeyForSlot(kv.Key));
                U.StyleButtonActive(kv.Value.bg, kv.Value.strip, kv.Value.label, waiting ? U.AccentAmber : U.AccentTeal, active: waiting);
            }
            if (_sharedKeyTipText != null)
            {
                _sharedKeyTipText.text = CyberSettings.IsSprintSlideSharedKey
                    ? "✓ 同键模式已激活：长按快跑 / 双击冲刺"
                    : "提示：将「快跑」与「冲刺」设为同一按键即可启用 长按快跑 / 双击冲刺";
                _sharedKeyTipText.color = CyberSettings.IsSprintSlideSharedKey ? U.AccentMint : U.TextMuted;
            }
        }

        private static KeyCode GetKeyForSlot(RebindSlot slot)
        {
            switch (slot)
            {
                case RebindSlot.Sprint: return CyberSettings.SprintKey;
                case RebindSlot.Slide: return CyberSettings.SlideKey;
                case RebindSlot.Aim: return CyberSettings.AimKey;
                case RebindSlot.Reload: return CyberSettings.ReloadKey;
                case RebindSlot.Interact: return CyberSettings.InteractKey;
                case RebindSlot.Jump: return CyberSettings.JumpKey;
                case RebindSlot.MuteBgm: return CyberSettings.MuteBgmKey;
                case RebindSlot.Restart: return CyberSettings.RestartKey;
                default: return KeyCode.None;
            }
        }

        private void ApplyRebind(RebindSlot slot, KeyCode key)
        {
            switch (slot)
            {
                case RebindSlot.Sprint: CyberSettings.SprintKey = key; break;
                case RebindSlot.Slide: CyberSettings.SlideKey = key; break;
                case RebindSlot.Aim: CyberSettings.AimKey = key; break;
                case RebindSlot.Reload: CyberSettings.ReloadKey = key; break;
                case RebindSlot.Interact: CyberSettings.InteractKey = key; break;
                case RebindSlot.Jump: CyberSettings.JumpKey = key; break;
                case RebindSlot.MuteBgm: CyberSettings.MuteBgmKey = key; break;
                case RebindSlot.Restart: CyberSettings.RestartKey = key; break;
            }
            CyberSettings.Save();
            RefreshKeybindLabels();
        }

    }
}
