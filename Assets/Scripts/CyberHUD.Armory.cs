using UnityEngine;
using UnityEngine.UI;
using U = CyberKnight.CyberUguiFactory;

namespace CyberKnight
{
    public partial class CyberHUD
    {
        // ============================================================
        // 武器档案页：左侧 3D 可拖动旋转模型 + 右侧完整数值与核心加成
        // ============================================================
        private RawImage _armoryPreviewImage;
        private RectTransform _armoryPreviewRect;
        private CyberArmoryPreview _armoryPreview;
        private Image _armoryCardStripe;
        private Image _armoryGlow;
        private Text _armoryTierText;
        private Text _armoryNameText;
        private Text _armoryRoleText;
        private Text _armoryStatsNote;
        private Text _armoryFooterNote;
        private readonly Text[] _armoryStatLabels = new Text[8];
        private readonly Text[] _armoryStatValues = new Text[8];
        private readonly Image[] _armoryStatBars = new Image[8];
        private readonly Image[] _armorySlotBgs = new Image[2];
        private readonly Image[] _armorySlotStrips = new Image[2];
        private readonly Text[] _armorySlotLabels = new Text[2];
        private readonly GameObject[] _armorySlotButtons = new GameObject[2];
        private readonly Image[] _armoryCoreBars = new Image[2];
        private readonly Text[] _armoryCoreNames = new Text[2];
        private readonly Text[] _armoryCoreDescs = new Text[2];

        private int _armorySelectedSlot;
        private bool _armoryDragging;
        private bool _armoryDirty = true;

        private void BuildArmoryTab(Transform parent, float w, float h)
        {
            const float leftW = 520f;
            const float gap = 20f;
            const float rightW = 572f;

            // ---------------- 左侧：3D 预览卡片 ----------------
            var left = U.CreatePanel("ArmoryPreviewCard", parent, U.BgCardSubtle);
            var lrt = left.rectTransform;
            lrt.anchorMin = lrt.anchorMax = new Vector2(0f, 1f);
            lrt.pivot = new Vector2(0f, 1f);
            lrt.anchoredPosition = Vector2.zero;
            lrt.sizeDelta = new Vector2(leftW, h);
            U.AddHairlineBorder(lrt, U.Hairline, 1f);

            _armoryCardStripe = U.CreatePanel("AccentStripe", lrt, U.AccentTeal);
            var stRt = _armoryCardStripe.rectTransform;
            stRt.anchorMin = new Vector2(0f, 1f); stRt.anchorMax = new Vector2(1f, 1f);
            stRt.pivot = new Vector2(0.5f, 1f);
            stRt.anchoredPosition = Vector2.zero;
            stRt.sizeDelta = new Vector2(0f, 2.5f);

            _armoryGlow = U.CreatePanel("Glow", lrt, new Color(0.18f, 0.88f, 0.84f, 0.14f), U.GradCenterSprite);
            var grt = _armoryGlow.rectTransform;
            grt.anchorMin = grt.anchorMax = new Vector2(0.5f, 0.5f);
            grt.pivot = new Vector2(0.5f, 0.5f);
            grt.anchoredPosition = new Vector2(0f, 42f);
            grt.sizeDelta = new Vector2(540f, 320f);

            var previewHint = U.CreateText("PreviewHint", lrt, "LIVE 3D PREVIEW  ·  拖动旋转", 12, U.TextMuted, TextAnchor.MiddleLeft, shadow: false);
            previewHint.rectTransform.anchorMin = previewHint.rectTransform.anchorMax = new Vector2(0f, 1f);
            previewHint.rectTransform.pivot = new Vector2(0f, 1f);
            previewHint.rectTransform.anchoredPosition = new Vector2(22f, -12f);
            previewHint.rectTransform.sizeDelta = new Vector2(360f, 18f);

            _armoryTierText = U.CreateText("TierText", lrt, "T1", 13, U.AccentTeal, TextAnchor.MiddleRight, numeric: true, bold: true, shadow: false);
            _armoryTierText.rectTransform.anchorMin = _armoryTierText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _armoryTierText.rectTransform.pivot = new Vector2(1f, 1f);
            _armoryTierText.rectTransform.anchoredPosition = new Vector2(-22f, -12f);
            _armoryTierText.rectTransform.sizeDelta = new Vector2(280f, 18f);

            var rawGo = new GameObject("ArmoryModelView", typeof(RectTransform), typeof(RawImage));
            rawGo.transform.SetParent(lrt, false);
            _armoryPreviewRect = rawGo.GetComponent<RectTransform>();
            _armoryPreviewRect.anchorMin = _armoryPreviewRect.anchorMax = new Vector2(0f, 1f);
            _armoryPreviewRect.pivot = new Vector2(0f, 1f);
            _armoryPreviewRect.anchoredPosition = new Vector2(20f, -40f);
            _armoryPreviewRect.sizeDelta = new Vector2(480f, 345f);
            _armoryPreviewImage = rawGo.GetComponent<RawImage>();
            _armoryPreviewImage.raycastTarget = false;
            _armoryPreviewImage.color = Color.white;
            U.AddHairlineBorder(_armoryPreviewRect, U.Hairline, 1f);

            _armoryPreview = CyberArmoryPreview.Create(transform);
            _armoryPreviewImage.texture = _armoryPreview.Texture;

            _armoryNameText = U.CreateText("WeaponName", lrt, "", 26, U.TextPrimary, TextAnchor.MiddleLeft, bold: true, shadow: false);
            _armoryNameText.rectTransform.anchorMin = _armoryNameText.rectTransform.anchorMax = new Vector2(0f, 1f);
            _armoryNameText.rectTransform.pivot = new Vector2(0f, 1f);
            _armoryNameText.rectTransform.anchoredPosition = new Vector2(22f, -396f);
            _armoryNameText.rectTransform.sizeDelta = new Vector2(476f, 36f);

            _armoryRoleText = U.CreateText("WeaponRole", lrt, "", 13, U.TextMuted, TextAnchor.MiddleLeft, shadow: false);
            _armoryRoleText.rectTransform.anchorMin = _armoryRoleText.rectTransform.anchorMax = new Vector2(0f, 1f);
            _armoryRoleText.rectTransform.pivot = new Vector2(0f, 1f);
            _armoryRoleText.rectTransform.anchoredPosition = new Vector2(22f, -432f);
            _armoryRoleText.rectTransform.sizeDelta = new Vector2(476f, 22f);

            for (int s = 0; s < 2; s++)
            {
                int slotIdx = s;
                var sb = U.CreateCleanButton($"ArmorySlot_{s}", lrt, "", U.AccentTeal, false, () => OnArmorySlotClicked(slotIdx),
                    out Text sLabel, out Image sBg, out Image sStrip, fontSize: 15);
                var srt = sb.GetComponent<RectTransform>();
                srt.anchorMin = srt.anchorMax = new Vector2(0f, 1f);
                srt.pivot = new Vector2(0f, 1f);
                srt.anchoredPosition = new Vector2(20f + s * 244f, -454f);
                srt.sizeDelta = new Vector2(232f, 38f);
                _armorySlotButtons[s] = sb.gameObject;
                _armorySlotLabels[s] = sLabel;
                _armorySlotBgs[s] = sBg;
                _armorySlotStrips[s] = sStrip;
            }

            // ---------------- 右侧：基础数值卡片 ----------------
            var stats = U.CreatePanel("ArmoryStatsCard", parent, U.BgCardSubtle);
            var srt2 = stats.rectTransform;
            srt2.anchorMin = srt2.anchorMax = new Vector2(0f, 1f);
            srt2.pivot = new Vector2(0f, 1f);
            srt2.anchoredPosition = new Vector2(leftW + gap, 0f);
            srt2.sizeDelta = new Vector2(rightW, 318f);
            U.AddHairlineBorder(srt2, U.Hairline, 1f);

            var statsTitle = U.CreateText("StatsTitle", srt2, "基础数值  //  BASE STATS", 14, U.TextPrimary, TextAnchor.MiddleLeft, bold: true, shadow: false);
            statsTitle.rectTransform.anchorMin = statsTitle.rectTransform.anchorMax = new Vector2(0f, 1f);
            statsTitle.rectTransform.pivot = new Vector2(0f, 1f);
            statsTitle.rectTransform.anchoredPosition = new Vector2(18f, -10f);
            statsTitle.rectTransform.sizeDelta = new Vector2(300f, 22f);

            _armoryStatsNote = U.CreateText("StatsNote", srt2, "当前无核心加成", 12, U.TextDim, TextAnchor.MiddleRight, shadow: false);
            _armoryStatsNote.rectTransform.anchorMin = _armoryStatsNote.rectTransform.anchorMax = new Vector2(1f, 1f);
            _armoryStatsNote.rectTransform.pivot = new Vector2(1f, 1f);
            _armoryStatsNote.rectTransform.anchoredPosition = new Vector2(-18f, -11f);
            _armoryStatsNote.rectTransform.sizeDelta = new Vector2(240f, 20f);

            var statsDivider = U.CreatePanel("StatsDivider", srt2, U.Hairline);
            statsDivider.rectTransform.anchorMin = new Vector2(0f, 1f); statsDivider.rectTransform.anchorMax = new Vector2(1f, 1f);
            statsDivider.rectTransform.pivot = new Vector2(0.5f, 1f);
            statsDivider.rectTransform.anchoredPosition = new Vector2(0f, -34f);
            statsDivider.rectTransform.sizeDelta = new Vector2(-32f, 1f);

            for (int i = 0; i < 8; i++)
            {
                int col = i % 2;
                int row = i / 2;
                var tile = U.CreateRect($"ArmoryStat_{i}", srt2, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(18f + col * 274f, -42f - row * 58f), new Vector2(262f, 54f));

                var tileBg = U.CreatePanel("TileBg", tile, new Color(1f, 1f, 1f, 0.028f));
                tileBg.rectTransform.anchorMin = Vector2.zero; tileBg.rectTransform.anchorMax = Vector2.one; tileBg.rectTransform.sizeDelta = Vector2.zero;

                var bar = U.CreatePanel("Bar", tile, U.AccentTeal);
                bar.rectTransform.anchorMin = new Vector2(0f, 0f); bar.rectTransform.anchorMax = new Vector2(0f, 1f);
                bar.rectTransform.pivot = new Vector2(0f, 0.5f); bar.rectTransform.anchoredPosition = Vector2.zero;
                bar.rectTransform.sizeDelta = new Vector2(2f, 0f);
                _armoryStatBars[i] = bar;

                var lbl = U.CreateText($"Lbl{i}", tile, "", 12, U.TextMuted, TextAnchor.MiddleLeft, shadow: false);
                lbl.rectTransform.anchorMin = lbl.rectTransform.anchorMax = new Vector2(0f, 1f);
                lbl.rectTransform.pivot = new Vector2(0f, 1f);
                lbl.rectTransform.anchoredPosition = new Vector2(10f, -3f);
                lbl.rectTransform.sizeDelta = new Vector2(242f, 18f);
                _armoryStatLabels[i] = lbl;

                var val = U.CreateText($"Val{i}", tile, "", 21, U.TextPrimary, TextAnchor.MiddleLeft, bold: true, shadow: false);
                val.rectTransform.anchorMin = val.rectTransform.anchorMax = new Vector2(0f, 1f);
                val.rectTransform.pivot = new Vector2(0f, 1f);
                val.rectTransform.anchoredPosition = new Vector2(10f, -22f);
                val.rectTransform.sizeDelta = new Vector2(242f, 30f);
                _armoryStatValues[i] = val;
            }

            _armoryFooterNote = U.CreateText("FooterNote", srt2, "", 12, U.TextMuted, TextAnchor.MiddleLeft, shadow: false);
            _armoryFooterNote.rectTransform.anchorMin = _armoryFooterNote.rectTransform.anchorMax = new Vector2(0f, 1f);
            _armoryFooterNote.rectTransform.pivot = new Vector2(0f, 1f);
            _armoryFooterNote.rectTransform.anchoredPosition = new Vector2(18f, -286f);
            _armoryFooterNote.rectTransform.sizeDelta = new Vector2(536f, 20f);

            // ---------------- 右下：核心模组卡片 ----------------
            var coreCard = U.CreatePanel("ArmoryCoreCard", parent, U.BgCardSubtle);
            var crt = coreCard.rectTransform;
            crt.anchorMin = crt.anchorMax = new Vector2(0f, 1f);
            crt.pivot = new Vector2(0f, 1f);
            crt.anchoredPosition = new Vector2(leftW + gap, -330f);
            crt.sizeDelta = new Vector2(rightW, 170f);
            U.AddHairlineBorder(crt, U.Hairline, 1f);

            var coreTitle = U.CreateText("CoreTitle", crt, "核心模组  //  CORE MODULES", 14, U.TextPrimary, TextAnchor.MiddleLeft, bold: true, shadow: false);
            coreTitle.rectTransform.anchorMin = coreTitle.rectTransform.anchorMax = new Vector2(0f, 1f);
            coreTitle.rectTransform.pivot = new Vector2(0f, 1f);
            coreTitle.rectTransform.anchoredPosition = new Vector2(18f, -10f);
            coreTitle.rectTransform.sizeDelta = new Vector2(320f, 22f);

            var coreRightHint = U.CreateText("CoreHint", crt, "每把武器独立 · 小怪槽 + 精英槽", 12, U.TextDim, TextAnchor.MiddleRight, shadow: false);
            coreRightHint.rectTransform.anchorMin = coreRightHint.rectTransform.anchorMax = new Vector2(1f, 1f);
            coreRightHint.rectTransform.pivot = new Vector2(1f, 1f);
            coreRightHint.rectTransform.anchoredPosition = new Vector2(-18f, -11f);
            coreRightHint.rectTransform.sizeDelta = new Vector2(320f, 20f);

            var coreDivider = U.CreatePanel("CoreDivider", crt, U.Hairline);
            coreDivider.rectTransform.anchorMin = new Vector2(0f, 1f); coreDivider.rectTransform.anchorMax = new Vector2(1f, 1f);
            coreDivider.rectTransform.pivot = new Vector2(0.5f, 1f);
            coreDivider.rectTransform.anchoredPosition = new Vector2(0f, -36f);
            coreDivider.rectTransform.sizeDelta = new Vector2(-32f, 1f);

            for (int i = 0; i < 2; i++)
            {
                var row = U.CreateRect($"CoreRow_{i}", crt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(18f, -40f - i * 62f), new Vector2(536f, 58f));

                var rowBg = U.CreatePanel("RowBg", row, new Color(1f, 1f, 1f, 0.028f));
                rowBg.rectTransform.anchorMin = Vector2.zero; rowBg.rectTransform.anchorMax = Vector2.one; rowBg.rectTransform.sizeDelta = Vector2.zero;

                var bar = U.CreatePanel("Bar", row, U.AccentTeal);
                bar.rectTransform.anchorMin = new Vector2(0f, 0f); bar.rectTransform.anchorMax = new Vector2(0f, 1f);
                bar.rectTransform.pivot = new Vector2(0f, 0.5f); bar.rectTransform.anchoredPosition = Vector2.zero;
                bar.rectTransform.sizeDelta = new Vector2(3f, 0f);
                _armoryCoreBars[i] = bar;

                var slot = U.CreateText($"CoreSlot_{i}", row, i == 0 ? "小怪核心槽" : "精英核心槽", 11,
                    i == 0 ? U.AccentTeal : U.AccentAmber, TextAnchor.MiddleLeft, shadow: false);
                slot.rectTransform.anchorMin = slot.rectTransform.anchorMax = new Vector2(0f, 1f);
                slot.rectTransform.pivot = new Vector2(0f, 1f);
                slot.rectTransform.anchoredPosition = new Vector2(12f, -4f);
                slot.rectTransform.sizeDelta = new Vector2(88f, 18f);

                var name = U.CreateText("Name", row, "空槽", 16, U.TextPrimary, TextAnchor.MiddleLeft, bold: true, shadow: false);
                name.rectTransform.anchorMin = name.rectTransform.anchorMax = new Vector2(0f, 1f);
                name.rectTransform.pivot = new Vector2(0f, 1f);
                name.rectTransform.anchoredPosition = new Vector2(104f, -3f);
                name.rectTransform.sizeDelta = new Vector2(420f, 22f);
                _armoryCoreNames[i] = name;

                var desc = U.CreateText("Desc", row, "", 12, U.TextDim, TextAnchor.MiddleLeft, shadow: false);
                desc.rectTransform.anchorMin = desc.rectTransform.anchorMax = new Vector2(0f, 1f);
                desc.rectTransform.pivot = new Vector2(0f, 1f);
                desc.rectTransform.anchoredPosition = new Vector2(12f, -27f);
                desc.rectTransform.sizeDelta = new Vector2(512f, 18f);
                _armoryCoreDescs[i] = desc;
            }
        }

        private void OnArmorySlotClicked(int slotIndex)
        {
            if (_pistol == null) return;
            if (slotIndex < 0 || slotIndex >= Mathf.Clamp(_pistol.CarriedCount, 1, 2)) return;
            _armorySelectedSlot = slotIndex;
            RefreshArmoryPage();
        }

        /// <summary>
        /// 由 CyberHUD.Update 每帧调用：控制预览相机开关与鼠标拖拽旋转。
        /// </summary>
        private void UpdateArmoryPreview(bool visible)
        {
            if (_armoryPreview == null) return;

            if (!visible)
            {
                _armoryDragging = false;
                _armoryPreview.SetDragging(false);
                _armoryPreview.SetVisible(false);
                return;
            }

            if (_armoryDirty)
            {
                _armoryDirty = false;
                RefreshArmoryPage();
            }

            bool overPreview = _armoryPreviewRect != null &&
                RectTransformUtility.RectangleContainsScreenPoint(_armoryPreviewRect, Input.mousePosition, _uiCam);
            if (Input.GetMouseButtonDown(0) && overPreview) _armoryDragging = true;
            if (!Input.GetMouseButton(0)) _armoryDragging = false;

            _armoryPreview.SetDragging(_armoryDragging);
            if (_armoryDragging)
            {
                _armoryPreview.RotateBy(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
            }
            _armoryPreview.SetVisible(true);
        }

        private void RefreshArmoryPage()
        {
            if (_pistol == null || _armoryNameText == null) return;

            int carried = Mathf.Clamp(_pistol.CarriedCount, 1, 2);
            _armorySelectedSlot = Mathf.Clamp(_armorySelectedSlot, 0, carried - 1);

            WeaponKind kind = _pistol.GetSlotWeapon(_armorySelectedSlot);
            WeaponSpec spec = CyberPistol.GetSpec(kind);
            MonsterCoreId mobCore = _pistol.GetMobCore(kind);
            MonsterCoreId eliteCore = _pistol.GetEliteCore(kind);
            Color accent = spec.AccentColor;

            _armoryPreview.Show(kind);

            _armoryCardStripe.color = accent;
            _armoryGlow.color = new Color(accent.r, accent.g, accent.b, 0.16f);
            _armoryTierText.text = $"{spec.TierTag}  //  {spec.CodeName}";
            _armoryTierText.color = accent;
            _armoryNameText.text = spec.DisplayName;
            _armoryRoleText.text = spec.RoleSummary;

            // 栏位切换按钮（只展示当前携带的 1~2 把枪）
            for (int s = 0; s < 2; s++)
            {
                bool exists = s < carried;
                _armorySlotButtons[s].SetActive(exists);
                if (!exists) continue;
                WeaponKind wk = _pistol.GetSlotWeapon(s);
                WeaponSpec ws = CyberPistol.GetSpec(wk);
                _armorySlotLabels[s].text = $"0{s + 1}  {ws.DisplayName}";
                U.StyleButtonActive(_armorySlotBgs[s], _armorySlotStrips[s], _armorySlotLabels[s], ws.AccentColor, active: s == _armorySelectedSlot);
            }

            // ---- 计算实际数值（核心效果计入）----
            bool vulcan = eliteCore == MonsterCoreId.VulcanOverheat;
            bool triFan = mobCore == MonsterCoreId.TurretTriFan;

            int dmg = spec.DamagePerPellet;
            int pellets = spec.PelletCount;
            if (triFan)
            {
                if (spec.PelletCount == 1)
                {
                    dmg = Mathf.Max(4, Mathf.RoundToInt(spec.DamagePerPellet * 0.48f));
                    pellets = 3;
                }
                else
                {
                    pellets = spec.PelletCount + 2;
                }
            }

            float baseRate = 1f / Mathf.Max(0.01f, spec.FireRate);
            float fireRate = vulcan ? baseRate / 0.58f : baseRate;
            float hipDeg = Mathf.Atan(spec.HipSpread) * Mathf.Rad2Deg;
            float adsDeg = Mathf.Atan(spec.AdsSpread) * Mathf.Rad2Deg;
            float shieldMult = spec.Kind == WeaponKind.PlasmaShotgun ? 1.5f : 1.0f;

            string[] labels = new string[8];
            string[] values = new string[8];
            Color[] valueCols = new Color[8];
            for (int i = 0; i < 8; i++) valueCols[i] = U.TextPrimary;

            bool railSpecial = spec.Kind == WeaponKind.RailSniper && !vulcan && !triFan;
            if (railSpecial)
            {
                labels[0] = "单发伤害（点射 / 满蓄）"; values[0] = "55 / 260";
                labels[1] = "蓄力时间"; values[1] = "1.0s → 3.0s";
                labels[2] = "射速"; values[2] = $"{baseRate:F2} 发/秒";
                labels[3] = "弹匣容量"; values[3] = $"{spec.MaxAmmo} 发";
                labels[4] = "换弹时间"; values[4] = $"{spec.ReloadDuration:F2}s";
                labels[5] = "散布（腰 / 镜）"; values[5] = $"{hipDeg:F1}° / {adsDeg:F1}°";
                labels[6] = "破盾倍率"; values[6] = $"{shieldMult:F1}×";
                labels[7] = "贯穿衰减"; values[7] = "每穿 1 敌  −10%";
            }
            else
            {
                labels[0] = "单发伤害"; values[0] = dmg.ToString();
                labels[1] = "弹丸 / 发"; values[1] = pellets.ToString();
                labels[2] = "射速"; values[2] = $"{fireRate:F1} 发/秒";
                labels[3] = "爆发 DPS"; values[3] = Mathf.RoundToInt(dmg * pellets * fireRate).ToString();
                labels[4] = "弹匣容量"; values[4] = vulcan ? "热能槽" : $"{spec.MaxAmmo} 发";
                labels[5] = "换弹时间"; values[5] = vulcan ? "自动泄压" : $"{spec.ReloadDuration:F2}s";
                labels[6] = "散布（腰 / 镜）"; values[6] = $"{hipDeg:F1}° / {adsDeg:F1}°";
                labels[7] = "破盾倍率"; values[7] = $"{shieldMult:F1}×";

                if (triFan)
                {
                    valueCols[0] = accent;
                    valueCols[1] = accent;
                    valueCols[3] = accent;
                }
                if (vulcan)
                {
                    valueCols[2] = accent;
                    valueCols[3] = accent;
                    valueCols[4] = accent;
                    valueCols[5] = accent;
                }
            }

            for (int i = 0; i < 8; i++)
            {
                _armoryStatLabels[i].text = labels[i];
                _armoryStatValues[i].text = values[i];
                _armoryStatValues[i].color = valueCols[i];
                _armoryStatBars[i].color = accent;
            }

            _armoryFooterNote.text = kind == WeaponKind.RailSniper
                ? "蓄力 1–3 秒：伤害 115–260 · 贯穿 · 每穿 1 名敌人 −10%"
                : kind == WeaponKind.PulseRifle
                    ? "全自动压制 · 开镜零散射 · 持续打断 Boss 回盾"
                    : kind == WeaponKind.PlasmaShotgun
                        ? "7 颗散射弹丸 · 对护盾 1.5× · 开镜收束弹道"
                        : "轻量精准初始配枪 · 稳定点射";

            // ---- 核心槽显示 ----
            MonsterCoreId[] cores = { mobCore, eliteCore };
            bool anyCore = mobCore != MonsterCoreId.None || eliteCore != MonsterCoreId.None;
            for (int i = 0; i < 2; i++)
            {
                MonsterCoreId core = cores[i];
                bool empty = core == MonsterCoreId.None;
                if (empty)
                {
                    _armoryCoreBars[i].color = new Color(1f, 1f, 1f, 0.10f);
                    _armoryCoreNames[i].text = "空槽";
                    _armoryCoreNames[i].color = U.TextDim;
                    _armoryCoreDescs[i].text = i == 0
                        ? "击杀普通怪有 18%–22% 概率掉落小怪核心"
                        : "击败精英怪必定掉落精英核心";
                    _armoryCoreDescs[i].color = U.TextDim;
                }
                else
                {
                    var cs = MonsterCoreCatalog.Get(core);
                    _armoryCoreBars[i].color = cs.AccentColor;
                    _armoryCoreNames[i].text = cs.DisplayName;
                    _armoryCoreNames[i].color = Color.Lerp(U.TextPrimary, cs.AccentColor, 0.35f);
                    _armoryCoreDescs[i].text = CoreEffectText(core);
                    _armoryCoreDescs[i].color = U.TextMuted;
                }
            }

            _armoryStatsNote.text = anyCore ? "已计入核心加成" : "当前无核心加成";
            _armoryStatsNote.color = anyCore ? U.AccentTeal : U.TextDim;
        }

        private static string CoreEffectText(MonsterCoreId core)
        {
            switch (core)
            {
                case MonsterCoreId.DroneHoming:
                    return "准星 6° 内自动偏转锁敌";
                case MonsterCoreId.TurretTriFan:
                    return "单发 → 扇形三连（48% × 3）；霰弹额外 +2 弹丸";
                case MonsterCoreId.BladerSlash:
                    return "换弹 / 末发斩出 72 伤害穿盾剑气";
                case MonsterCoreId.AegisGunShield:
                    return "开镜展开枪盾硬挡 2 弹（4 秒充能）";
                case MonsterCoreId.VoltArcChain:
                    return "命中弹射 2 跳（65%）；冲刺后 2.5s 强化为 3 跳 90%";
                case MonsterCoreId.VulcanOverheat:
                    return "无弹匣热能机炮：射速最高 +72%，过热 1.2s 泄压";
                default:
                    return "";
            }
        }
    }
}
