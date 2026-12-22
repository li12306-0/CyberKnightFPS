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
        // 2. 瓦洛兰特 / 泰坦陨落风 3D 实景主菜单（左对齐极简构图）
        // ============================================================
        private void BuildTitleScreen()
        {
            var root = U.CreateStretch("TitleScreenRoot", _canvasRt);
            _titleRoot = root.gameObject;

            var scrim = U.CreatePanel("LeftScrim", root, new Color(0.025f, 0.036f, 0.058f, 0.88f), U.GradLeftSprite);
            scrim.rectTransform.anchorMin = new Vector2(0, 0); scrim.rectTransform.anchorMax = new Vector2(0.55f, 1);
            scrim.rectTransform.sizeDelta = Vector2.zero;

            var col = U.CreateRect("TitleColumn", root, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f),
                new Vector2(96f, 18f), new Vector2(540f, 520f));

            var tag = U.CreateText("SectorTag", col, "ORBITAL SECTOR 09  //  TACTICAL SCI-FI FPS", 15, U.AccentTeal, TextAnchor.MiddleLeft, numeric: true, bold: true);
            tag.rectTransform.anchorMin = new Vector2(0, 1); tag.rectTransform.anchorMax = new Vector2(1, 1); tag.rectTransform.pivot = new Vector2(0, 1);
            tag.rectTransform.anchoredPosition = new Vector2(0, 0); tag.rectTransform.sizeDelta = new Vector2(0, 24f);

            var hero = U.CreateText("HeroTitle", col, "CYBER KNIGHT", 72, U.TextPrimary, TextAnchor.MiddleLeft, numeric: true, bold: true);
            hero.rectTransform.anchorMin = new Vector2(0, 1); hero.rectTransform.anchorMax = new Vector2(1, 1); hero.rectTransform.pivot = new Vector2(0, 1);
            hero.rectTransform.anchoredPosition = new Vector2(-3f, -28f); hero.rectTransform.sizeDelta = new Vector2(0, 86f);

            var line1 = U.CreatePanel("AccentLine1", col, U.AccentCoral);
            line1.rectTransform.anchorMin = new Vector2(0, 1); line1.rectTransform.anchorMax = new Vector2(0, 1); line1.rectTransform.pivot = new Vector2(0, 1);
            line1.rectTransform.anchoredPosition = new Vector2(0, -122f); line1.rectTransform.sizeDelta = new Vector2(110f, 4f);
            var line2 = U.CreatePanel("AccentLine2", col, U.AccentTeal);
            line2.rectTransform.anchorMin = new Vector2(0, 1); line2.rectTransform.anchorMax = new Vector2(0, 1); line2.rectTransform.pivot = new Vector2(0, 1);
            line2.rectTransform.anchoredPosition = new Vector2(118f, -122f); line2.rectTransform.sizeDelta = new Vector2(46f, 4f);

            var desc = U.CreateText("Desc", col, "高机动第一人称硬核科幻肉鸽 · 滑铲闪避 · 双武器构筑 · AEGIS-09 Boss 战", 17, U.TextMuted, TextAnchor.MiddleLeft);
            desc.rectTransform.anchorMin = new Vector2(0, 1); desc.rectTransform.anchorMax = new Vector2(1, 1); desc.rectTransform.pivot = new Vector2(0, 1);
            desc.rectTransform.anchoredPosition = new Vector2(0, -142f); desc.rectTransform.sizeDelta = new Vector2(0, 28f);

            // 三个高端极简按钮
            var btnPlay = U.CreateCleanButton("BtnPlay", col, "开始行动   //   DEPLOY", U.AccentCoral, primary: true, () =>
            {
                _titleSettingsOpen = false;
                _room.StartGameFromTitle();
            }, out _, out _, out _, fontSize: 20);
            PlaceLeftBtn(btnPlay.GetComponent<RectTransform>(), -218f, 340f, 58f);

            var btnSet = U.CreateCleanButton("BtnSettings", col, "系统与键位设置   //   SETTINGS", U.AccentTeal, primary: false, () =>
            {
                _titleSettingsOpen = true;
                SyncSettingsControlsFromState();
            }, out _, out _, out _, fontSize: 18);
            PlaceLeftBtn(btnSet.GetComponent<RectTransform>(), -292f, 340f, 54f);

            var btnQuit = U.CreateCleanButton("BtnQuit", col, "退出游戏   //   EXIT", U.TextMuted, primary: false, QuitGame, out _, out _, out _, fontSize: 18);
            PlaceLeftBtn(btnQuit.GetComponent<RectTransform>(), -362f, 340f, 54f);

            var foot = U.CreateText("Footer", root, "T1 赛博手枪  ·  T2 军械三选一（脉冲步枪 / 等离子霰弹枪 / 电磁轨炮）  ·  Boss: AEGIS-09", 14, U.TextDim, TextAnchor.MiddleLeft);
            foot.rectTransform.anchorMin = new Vector2(0, 0); foot.rectTransform.anchorMax = new Vector2(0, 0); foot.rectTransform.pivot = new Vector2(0, 0);
            foot.rectTransform.anchoredPosition = new Vector2(96f, 34f); foot.rectTransform.sizeDelta = new Vector2(720f, 24f);
        }

        private static void PlaceLeftBtn(RectTransform rt, float y, float w, float h)
        {
            rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(0, y);
            rt.sizeDelta = new Vector2(w, h);
        }

        // ============================================================
        // 3. 宝箱 T2 军械三选一毛玻璃卡片面板
        // ============================================================
        private void BuildChestOverlay()
        {
            var backdrop = U.CreatePanel("ChestOverlay", _canvasRt, new Color(0.015f, 0.022f, 0.038f, 0.78f), raycast: true);
            backdrop.rectTransform.anchorMin = Vector2.zero; backdrop.rectTransform.anchorMax = Vector2.one; backdrop.rectTransform.sizeDelta = Vector2.zero;
            _chestRoot = backdrop.gameObject;

            var modal = U.CreatePanel("Modal", backdrop.transform, U.BgGlassDark);
            var mrt = modal.rectTransform;
            mrt.anchorMin = new Vector2(0.5f, 0.5f); mrt.anchorMax = new Vector2(0.5f, 0.5f);
            mrt.sizeDelta = new Vector2(1060f, 560f);
            U.AddHairlineBorder(mrt, U.Hairline, 1f);

            var topBar = U.CreatePanel("TopBar", mrt, U.AccentAmber);
            topBar.rectTransform.anchorMin = new Vector2(0, 1); topBar.rectTransform.anchorMax = new Vector2(1, 1); topBar.rectTransform.pivot = new Vector2(0.5f, 1);
            topBar.rectTransform.sizeDelta = new Vector2(0, 3f);

            var title = U.CreateText("Title", mrt, "军械补给箱  //  T2 武器三选一", 28, U.TextPrimary, TextAnchor.MiddleLeft, bold: true);
            title.rectTransform.anchorMin = new Vector2(0, 1); title.rectTransform.anchorMax = new Vector2(1, 1); title.rectTransform.pivot = new Vector2(0, 1);
            title.rectTransform.anchoredPosition = new Vector2(38f, -24f); title.rectTransform.sizeDelta = new Vector2(-76f, 36f);

            _chestLoadoutText = U.CreateText("Loadout", mrt, "", 16, U.TextMuted, TextAnchor.MiddleLeft);
            _chestLoadoutText.rectTransform.anchorMin = new Vector2(0, 1); _chestLoadoutText.rectTransform.anchorMax = new Vector2(1, 1); _chestLoadoutText.rectTransform.pivot = new Vector2(0, 1);
            _chestLoadoutText.rectTransform.anchoredPosition = new Vector2(38f, -64f); _chestLoadoutText.rectTransform.sizeDelta = new Vector2(-76f, 26f);

            float cardW = 310f;
            float cardGap = 24f;
            float startX = -cardW - cardGap;

            for (int i = 0; i < 3; i++)
            {
                WeaponSpec spec = CyberPistol.GetSpec(_chestKinds[i]);
                var card = U.CreatePanel($"Card_{i}", mrt, U.BgCardSubtle);
                var crt = card.rectTransform;
                crt.anchorMin = new Vector2(0.5f, 0.5f); crt.anchorMax = new Vector2(0.5f, 0.5f);
                crt.anchoredPosition = new Vector2(startX + i * (cardW + cardGap), -12f);
                crt.sizeDelta = new Vector2(cardW, 356f);
                U.AddHairlineBorder(crt, U.Hairline, 1f);

                var cTop = U.CreatePanel("AccentTop", crt, spec.AccentColor);
                cTop.rectTransform.anchorMin = new Vector2(0, 1); cTop.rectTransform.anchorMax = new Vector2(1, 1); cTop.rectTransform.pivot = new Vector2(0.5f, 1);
                cTop.rectTransform.sizeDelta = new Vector2(0, 3f);

                var code = U.CreateText("Code", crt, $"{spec.TierTag} · {spec.CodeName}", 13, spec.AccentColor, TextAnchor.MiddleLeft, numeric: true, bold: true);
                code.rectTransform.anchorMin = new Vector2(0, 1); code.rectTransform.anchorMax = new Vector2(1, 1); code.rectTransform.pivot = new Vector2(0, 1);
                code.rectTransform.anchoredPosition = new Vector2(22f, -20f); code.rectTransform.sizeDelta = new Vector2(-44f, 20f);

                var carried = U.CreatePanel("CarriedTag", crt, new Color(0.14f, 0.45f, 0.30f, 0.9f));
                carried.rectTransform.anchorMin = new Vector2(1, 1); carried.rectTransform.anchorMax = new Vector2(1, 1); carried.rectTransform.pivot = new Vector2(1, 1);
                carried.rectTransform.anchoredPosition = new Vector2(-18f, -18f); carried.rectTransform.sizeDelta = new Vector2(68f, 22f);
                var cTxt = U.CreateText("Txt", carried.transform, "已携带", 12, U.AccentMint, TextAnchor.MiddleCenter, bold: true, shadow: false);
                cTxt.rectTransform.anchorMin = Vector2.zero; cTxt.rectTransform.anchorMax = Vector2.one; cTxt.rectTransform.sizeDelta = Vector2.zero;
                _chestCarriedTags[i] = carried.gameObject;

                var wName = U.CreateText("WName", crt, spec.DisplayName, 24, U.TextPrimary, TextAnchor.MiddleLeft, bold: true);
                wName.rectTransform.anchorMin = new Vector2(0, 1); wName.rectTransform.anchorMax = new Vector2(1, 1); wName.rectTransform.pivot = new Vector2(0, 1);
                wName.rectTransform.anchoredPosition = new Vector2(22f, -44f); wName.rectTransform.sizeDelta = new Vector2(-44f, 32f);

                var wDesc = U.CreateText("WDesc", crt, spec.RoleSummary, 15, U.TextMuted, TextAnchor.UpperLeft, shadow: false);
                wDesc.horizontalOverflow = HorizontalWrapMode.Wrap;
                wDesc.rectTransform.anchorMin = new Vector2(0, 1); wDesc.rectTransform.anchorMax = new Vector2(1, 1); wDesc.rectTransform.pivot = new Vector2(0, 1);
                wDesc.rectTransform.anchoredPosition = new Vector2(22f, -84f); wDesc.rectTransform.sizeDelta = new Vector2(-44f, 48f);

                // 三项属性精简条
                int burstDmg = spec.Kind == WeaponKind.RailSniper ? 260 : spec.DamagePerPellet * spec.PelletCount;
                string dmgStr = spec.Kind == WeaponKind.RailSniper ? "55 ~ 260"
                              : (spec.PelletCount > 1 ? $"{spec.DamagePerPellet} × {spec.PelletCount}" : $"{spec.DamagePerPellet}");
                BuildWeaponStatMiniBar(crt, 148f, "单次火力", dmgStr, Mathf.Clamp01(burstDmg / 140f), spec.AccentColor);
                BuildWeaponStatMiniBar(crt, 194f, "射击频率", $"{(1f / spec.FireRate):F1}/秒", Mathf.Clamp01((1f / spec.FireRate) / 12f), spec.AccentColor);
                BuildWeaponStatMiniBar(crt, 240f, "弹匣容量", $"{spec.MaxAmmo} / ∞", Mathf.Clamp01(spec.MaxAmmo / 30f), spec.AccentColor);

                WeaponKind capturedKind = spec.Kind;
                var btn = U.CreateCleanButton($"Pick_{i}", crt, "装备", spec.AccentColor, primary: true, () =>
                {
                    _room.SelectChestWeapon(capturedKind);
                }, out _chestBtnLabels[i], out _chestBtnBgs[i], out _chestBtnStrips[i], fontSize: 16);
                var brt = btn.GetComponent<RectTransform>();
                brt.anchorMin = new Vector2(0, 0); brt.anchorMax = new Vector2(1, 0); brt.pivot = new Vector2(0.5f, 0);
                brt.anchoredPosition = new Vector2(0, 18f); brt.sizeDelta = new Vector2(-36f, 44f);
            }

            var closeBtn = U.CreateCleanButton("BtnCloseChest", mrt, "暂不更换 / 返回  (Esc)", U.TextMuted, primary: false, () =>
            {
                _room.CloseChestMenu();
            }, out _, out _, out _, fontSize: 16);
            var clRt = closeBtn.GetComponent<RectTransform>();
            clRt.anchorMin = new Vector2(0.5f, 0); clRt.anchorMax = new Vector2(0.5f, 0); clRt.pivot = new Vector2(0.5f, 0);
            clRt.anchoredPosition = new Vector2(0, 22f); clRt.sizeDelta = new Vector2(260f, 44f);

            _chestRoot.SetActive(false);
        }

        private void BuildWeaponStatMiniBar(Transform parent, float yTop, string label, string val, float norm, Color accent)
        {
            var l = U.CreateText("L_" + label, parent, label, 14, U.TextMuted, TextAnchor.MiddleLeft, shadow: false);
            l.rectTransform.anchorMin = new Vector2(0, 1); l.rectTransform.anchorMax = new Vector2(0.55f, 1); l.rectTransform.pivot = new Vector2(0, 1);
            l.rectTransform.anchoredPosition = new Vector2(22f, -yTop); l.rectTransform.sizeDelta = new Vector2(0, 20f);

            var v = U.CreateText("V_" + label, parent, val, 14, U.TextPrimary, TextAnchor.MiddleRight, numeric: true, bold: true, shadow: false);
            v.rectTransform.anchorMin = new Vector2(0.45f, 1); v.rectTransform.anchorMax = new Vector2(1, 1); v.rectTransform.pivot = new Vector2(1, 1);
            v.rectTransform.anchoredPosition = new Vector2(-22f, -yTop); v.rectTransform.sizeDelta = new Vector2(0, 20f);

            var bg = U.CreatePanel("Bg_" + label, parent, new Color(1f, 1f, 1f, 0.10f));
            bg.rectTransform.anchorMin = new Vector2(0, 1); bg.rectTransform.anchorMax = new Vector2(1, 1); bg.rectTransform.pivot = new Vector2(0.5f, 1);
            bg.rectTransform.anchoredPosition = new Vector2(0, -(yTop + 24f)); bg.rectTransform.sizeDelta = new Vector2(-44f, 5f);

            var fill = U.CreatePanel("Fill", bg.transform, accent);
            fill.rectTransform.anchorMin = Vector2.zero; fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(norm), 1f); fill.rectTransform.sizeDelta = Vector2.zero;
        }

        private void RefreshChestOverlayData()
        {
            string slot0 = CyberPistol.GetSpec(_pistol.GetSlotWeapon(0)).DisplayName;
            string slot1 = _pistol.CarriedCount >= 2 ? CyberPistol.GetSpec(_pistol.GetSlotWeapon(1)).DisplayName : "空槽位（可直接收入）";
            string m0 = _pistol.ActiveSlotIndex == 0 ? "★ " : "";
            string m1 = (_pistol.CarriedCount >= 2 && _pistol.ActiveSlotIndex == 1) ? "★ " : "";
            _chestLoadoutText.text = $"最多携带 2 把武器   |   槽位 1：{m0}{slot0}   |   槽位 2：{m1}{slot1}";

            for (int i = 0; i < 3; i++)
            {
                WeaponSpec spec = CyberPistol.GetSpec(_chestKinds[i]);
                bool carried = _pistol.HasWeapon(spec.Kind);
                _chestCarriedTags[i].SetActive(carried);
                string btnTxt = carried ? "立即切出该武器"
                              : (_pistol.CarriedCount < 2 ? "收入 2 号槽并装备" : $"替换手持 [{_pistol.ActiveSpec.DisplayName}]");
                _chestBtnLabels[i].text = btnTxt;
                U.StyleButtonActive(_chestBtnBgs[i], _chestBtnStrips[i], _chestBtnLabels[i], spec.AccentColor, active: !carried);
            }
        }

        // ============================================================
        // 5. 极简高级结算卡片（胜利 / 挑战失败）
        // ============================================================
        private void BuildResultOverlay()
        {
            var bg = U.CreatePanel("ResultOverlay", _canvasRt, new Color(0.015f, 0.022f, 0.038f, 0.62f), raycast: true);
            bg.rectTransform.anchorMin = Vector2.zero; bg.rectTransform.anchorMax = Vector2.one; bg.rectTransform.sizeDelta = Vector2.zero;
            _resultRoot = bg.gameObject;

            var card = U.CreatePanel("ResultCard", bg.transform, U.BgGlassDark);
            var crt = card.rectTransform;
            crt.anchorMin = new Vector2(0.5f, 0.5f); crt.anchorMax = new Vector2(0.5f, 0.5f);
            crt.sizeDelta = new Vector2(680f, 340f);
            U.AddHairlineBorder(crt, U.Hairline, 1f);

            _resultTopBar = U.CreatePanel("TopBar", crt, U.AccentAmber);
            _resultTopBar.rectTransform.anchorMin = new Vector2(0, 1); _resultTopBar.rectTransform.anchorMax = new Vector2(1, 1); _resultTopBar.rectTransform.pivot = new Vector2(0.5f, 1);
            _resultTopBar.rectTransform.sizeDelta = new Vector2(0, 3.5f);

            _resultTitleText = U.CreateText("Title", crt, "VICTORY", 36, U.AccentAmber, TextAnchor.MiddleCenter, numeric: true, bold: true);
            _resultTitleText.rectTransform.anchorMin = new Vector2(0, 1); _resultTitleText.rectTransform.anchorMax = new Vector2(1, 1); _resultTitleText.rectTransform.pivot = new Vector2(0.5f, 1);
            _resultTitleText.rectTransform.anchoredPosition = new Vector2(0, -24f); _resultTitleText.rectTransform.sizeDelta = new Vector2(0, 44f);

            _resultSubText = U.CreateText("Sub", crt, "", 16, U.TextMuted, TextAnchor.MiddleCenter);
            _resultSubText.rectTransform.anchorMin = new Vector2(0, 1); _resultSubText.rectTransform.anchorMax = new Vector2(1, 1); _resultSubText.rectTransform.pivot = new Vector2(0.5f, 1);
            _resultSubText.rectTransform.anchoredPosition = new Vector2(0, -72f); _resultSubText.rectTransform.sizeDelta = new Vector2(0, 26f);

            BuildResultTile(crt, -206f, "总用时", out _, out _resultTimeVal, U.AccentTeal);
            BuildResultTile(crt, 0f, "击杀数", out _, out _resultKillVal, U.AccentAmber);
            BuildResultTile(crt, 206f, "战术评级", out _resultThirdLabel, out _resultThirdVal, U.AccentCoral);

            var tip = U.CreateText("Tip", crt, "按 [Enter] 或 [F5] 立即重开  ·  按 [Esc] 打开菜单", 14, U.TextDim, TextAnchor.MiddleCenter);
            tip.rectTransform.anchorMin = new Vector2(0, 0); tip.rectTransform.anchorMax = new Vector2(1, 0); tip.rectTransform.pivot = new Vector2(0.5f, 0);
            tip.rectTransform.anchoredPosition = new Vector2(0, 20f); tip.rectTransform.sizeDelta = new Vector2(0, 24f);

            _resultRoot.SetActive(false);
        }

        private void BuildResultTile(Transform parent, float x, string label, out Text lblOut, out Text valOut, Color accent)
        {
            var tile = U.CreatePanel("Tile_" + label, parent, new Color(1f, 1f, 1f, 0.035f));
            var trt = tile.rectTransform;
            trt.anchorMin = new Vector2(0.5f, 0.5f); trt.anchorMax = new Vector2(0.5f, 0.5f);
            trt.anchoredPosition = new Vector2(x, -16f); trt.sizeDelta = new Vector2(184f, 108f);
            U.AddHairlineBorder(trt, U.Hairline, 1f);

            lblOut = U.CreateText("L", trt, label, 14, U.TextMuted, TextAnchor.MiddleCenter, shadow: false);
            lblOut.rectTransform.anchorMin = new Vector2(0, 1); lblOut.rectTransform.anchorMax = new Vector2(1, 1); lblOut.rectTransform.pivot = new Vector2(0.5f, 1);
            lblOut.rectTransform.anchoredPosition = new Vector2(0, -16f); lblOut.rectTransform.sizeDelta = new Vector2(0, 22f);

            valOut = U.CreateText("V", trt, "0", 36, accent, TextAnchor.MiddleCenter, numeric: true, bold: true);
            valOut.rectTransform.anchorMin = new Vector2(0, 0); valOut.rectTransform.anchorMax = new Vector2(1, 0); valOut.rectTransform.pivot = new Vector2(0.5f, 0);
            valOut.rectTransform.anchoredPosition = new Vector2(0, 16f); valOut.rectTransform.sizeDelta = new Vector2(0, 48f);
        }

        // ============================================================
        // 每帧驱动原生 UGUI 状态（零 IMGUI / 零 GC）
        // ============================================================
        private void UpdateResultCard()
        {
            bool win = _room.IsBossDefeated;
            Color ac = win ? U.AccentAmber : U.AccentCoral;
            _resultTopBar.color = ac;
            _resultTitleText.color = ac;
            _resultTitleText.text = win ? "VICTORY  //  BOSS DEFEATED" : "MISSION FAILED";
            _resultSubText.text = win ? "已成功击破 铁幕处刑官 AEGIS-09" : "挑战失败 · 调整节奏再战一次";
            _resultTimeVal.text = $"{_room.RunTime:F1}s";
            _resultKillVal.text = _room.TotalKills.ToString();
            if (win)
            {
                _resultThirdLabel.text = $"战术评级 (受击 {_health.TimesHit})";
                _resultThirdVal.text = _health.TimesHit <= 3 ? "S" : (_health.TimesHit <= 8 ? "A" : "B");
                _resultThirdVal.color = U.AccentAmber;
            }
            else
            {
                _resultThirdLabel.text = "受击次数";
                _resultThirdVal.text = _health.TimesHit.ToString();
                _resultThirdVal.color = U.AccentCoral;
            }
        }

        private static void QuitGame()
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
