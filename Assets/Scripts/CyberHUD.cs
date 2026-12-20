using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using U = CyberKnight.CyberUguiFactory;

namespace CyberKnight
{
    /// <summary>
    /// 100% 原生 UGUI (Canvas) 瓦洛兰特 / Apex 极简高级战术界面系统：
    /// 彻底抛弃上古 IMGUI 与 1px 荧光霓虹边框，全分辨率下文字如印刷品般锐利清晰！
    /// 包含：左对齐电影主菜单、无框暗色渐变战斗 HUD、精简 Boss 血盾条、无字轨道炮细蓄力条、
    /// 宝箱 T2 三选一军械面板、三分页实时亮度预览设置面板、精简结算卡片与零 GC 伤害飘字池。
    /// </summary>
    public class CyberHUD : MonoBehaviour
    {
        public static bool IsRebindingKey => _instance != null && _instance._rebindingSlot != RebindSlot.None;

        private enum RebindSlot
        {
            None, Sprint, Slide, Aim, Reload, Interact, Jump, MuteBgm, Restart
        }

        private class DamagePopupData
        {
            public bool Active;
            public Vector3 WorldPos;
            public float TimeLeft;
            public float MaxTime;
            public Color BaseColor;
            public Text Label;
            public RectTransform Rect;
        }

        private class EnemyBarWidget
        {
            public GameObject Root;
            public RectTransform Rect;
            public Image Fill;
        }

        private class EdgeChevronWidget
        {
            public GameObject Root;
            public RectTransform Rect;
            public Image Img;
        }

        private static CyberHUD _instance;

        private PlayerController _player;
        private PlayerHealth _health;
        private CyberPistol _pistol;
        private RoomManager _room;

        private Canvas _canvas;
        private CanvasScaler _scaler;
        private RectTransform _canvasRt;
        private Camera _uiCam;
        private int _lastScreenH;

        // 全屏受击/闪避微光
        private Image _damageFlashImg;
        private Image _dodgeFlashImg;
        private Text _fpsText;

        // 1. 战斗 HUD 根节点
        private GameObject _combatHudRoot;

        // 左下角极简状态模块（HP / SHIELD / SLIDE）
        private Text _hpNumText;
        private Text _shieldNumText;
        private readonly List<Image> _hpSegs = new List<Image>();
        private readonly List<Image> _shieldSegs = new List<Image>();
        private Text _slideLabelText;
        private Text _slideStateText;
        private Image _slideBarFill;
        private GameObject _bossInterferePill;

        // 右下角极简武器模块
        private GameObject _dualSlotRow;
        private readonly Image[] _slotBgs = new Image[2];
        private readonly Image[] _slotLines = new Image[2];
        private readonly Text[] _slotTexts = new Text[2];
        private Text _weaponTierText;
        private Text _weaponNameText;
        private Text _ammoNumText;
        private Image _ammoBarFill;
        private Image _weaponAccentLine;
        private Text _weaponHintsText;

        // 顶部 Boss 血盾条
        private GameObject _bossBarRoot;
        private Text _bossTitleText;
        private Text _bossShieldText;
        private GameObject _bossPhase2Tag;
        private Image _bossShieldFill;
        private Image _bossHpFill;
        private Text _bossSubText;

        // 中心准星 + ADS 光弧 + 轨道炮无字蓄力条 + 换弹细条
        private GameObject _crosshairRoot;
        private RectTransform _adsRingRt;
        private Image _adsRingImg;
        private RectTransform _chLeft, _chRight, _chTop, _chBot;
        private Image _chLeftImg, _chRightImg, _chTopImg, _chBotImg, _chDotImg;
        private readonly Image[] _hitTicks = new Image[4];
        private GameObject _railBarRoot;
        private Image _railBarFill;
        private GameObject _reloadBarRoot;
        private Image _reloadBarFill;

        // 交互提示 & 顶部提示横幅
        private GameObject _interactPromptRoot;
        private Text _interactPromptText;
        private GameObject _toastRoot;
        private Image _toastAccentLine;
        private Text _toastTitleText;
        private Text _toastSubText;

        // 敌人精简血条池 & 屏幕边缘方向箭头池 & 伤害飘字池
        private readonly List<EnemyBarWidget> _enemyBars = new List<EnemyBarWidget>();
        private readonly List<EdgeChevronWidget> _edgeChevrons = new List<EdgeChevronWidget>();
        private readonly List<DamagePopupData> _popupPool = new List<DamagePopupData>();

        // 2. 主菜单
        private GameObject _titleRoot;

        // 3. 宝箱三选一面板
        private GameObject _chestRoot;
        private Text _chestLoadoutText;
        private readonly WeaponKind[] _chestKinds = { WeaponKind.PulseRifle, WeaponKind.PlasmaShotgun, WeaponKind.RailSniper };
        private readonly GameObject[] _chestCarriedTags = new GameObject[3];
        private readonly Text[] _chestBtnLabels = new Text[3];
        private readonly Image[] _chestBtnBgs = new Image[3];
        private readonly Image[] _chestBtnStrips = new Image[3];

        // 4. 三分页设置/暂停面板
        private GameObject _settingsRoot;
        private Image _settingsBackdrop;
        private Text _settingsHeaderTitle;
        private Text _settingsHeaderHint;
        private readonly GameObject[] _tabPages = new GameObject[3];
        private readonly Image[] _tabBtnBgs = new Image[3];
        private readonly Image[] _tabBtnStrips = new Image[3];
        private readonly Text[] _tabBtnLabels = new Text[3];
        private GameObject _footerTitleRow;
        private GameObject _footerPauseRow;

        // 设置控件引用（用于“恢复默认”同步刷新）
        private Slider _slBright, _slRenderScale, _slFov, _slMaster, _slSfx, _slBgm, _slSens, _slAds;
        private Text _valBright, _valRenderScale, _valFov, _valMaster, _valSfx, _valBgm, _valSens, _valAds;
        private readonly Image[] _qualBgs = new Image[4];
        private readonly Image[] _qualStrips = new Image[4];
        private readonly Text[] _qualLabels = new Text[4];
        private Text _qualSummaryText;
        private Image _tgAntiMsPill, _tgVsyncPill, _tgFpsPill, _tgInvYPill, _tgMarkerPill;
        private RectTransform _tgAntiMsKnob, _tgVsyncKnob, _tgFpsKnob, _tgInvYKnob, _tgMarkerKnob;
        private Text _tgAntiMsTxt, _tgVsyncTxt, _tgFpsTxt, _tgInvYTxt, _tgMarkerTxt;

        private readonly Dictionary<RebindSlot, (Text label, Image bg, Image strip)> _rebindButtons =
            new Dictionary<RebindSlot, (Text, Image, Image)>();
        private Text _sharedKeyTipText;

        // 5. 结算卡片（胜利 / 失败）
        private GameObject _resultRoot;
        private Image _resultTopBar;
        private Text _resultTitleText;
        private Text _resultSubText;
        private Text _resultTimeVal;
        private Text _resultKillVal;
        private Text _resultThirdLabel;
        private Text _resultThirdVal;

        // 运行态
        private bool _titleSettingsOpen;
        private int _settingsTab;
        private float _killMarkerAlpha;
        private float _fpsSmooth = 60f;
        private RebindSlot _rebindingSlot = RebindSlot.None;
        private float _rebindStartTime;
        private bool _wasChestOpen;
        private bool _wasSettingsOpen;

        private static readonly KeyCode[] RebindableKeys = BuildRebindableKeys();

        private static KeyCode[] BuildRebindableKeys()
        {
            var list = new List<KeyCode>
            {
                KeyCode.Escape, KeyCode.Space, KeyCode.Tab, KeyCode.LeftShift, KeyCode.RightShift,
                KeyCode.LeftControl, KeyCode.RightControl, KeyCode.LeftAlt, KeyCode.RightAlt,
                KeyCode.Mouse1, KeyCode.Mouse2, KeyCode.Mouse3, KeyCode.Mouse4,
                KeyCode.BackQuote, KeyCode.Comma, KeyCode.Period
            };
            for (KeyCode k = KeyCode.A; k <= KeyCode.Z; k++) list.Add(k);
            for (KeyCode k = KeyCode.Alpha0; k <= KeyCode.Alpha9; k++) list.Add(k);
            for (KeyCode k = KeyCode.F1; k <= KeyCode.F12; k++) list.Add(k);
            return list.ToArray();
        }

        // ============================================================
        // 外部静态通知接口（100% 兼容现有全部脚本调用）
        // ============================================================
        public static void SpawnDamageNumber(Vector3 worldPos, int damage, bool isCrit = false, bool isShieldBonus = false)
        {
            if (_instance == null) return;
            string txt = isShieldBonus
                ? (isCrit ? $"破盾暴击 -{damage}" : $"破盾×1.5 -{damage}")
                : (isCrit ? $"CRIT -{damage}" : $"-{damage}");
            Color col = isShieldBonus ? U.AccentTeal : (isCrit ? U.AccentAmber : U.TextPrimary);
            _instance.ActivatePopup(worldPos + Random.insideUnitSphere * 0.14f, txt, col, (isCrit || isShieldBonus) ? 26 : 20, (isCrit || isShieldBonus) ? 0.88f : 0.62f);
        }

        public static void SpawnFloatingBanner(Vector3 worldPos, string text, Color color)
        {
            if (_instance == null) return;
            _instance.ActivatePopup(worldPos, text, color, 30, 1.25f);
        }

        public static void TriggerKillFeedback(Vector3 worldPos)
        {
            if (_instance == null) return;
            _instance._killMarkerAlpha = 1f;
            _instance.ActivatePopup(worldPos, "ELIMINATED", U.AccentCoral, 24, 0.90f);
        }

        private void ActivatePopup(Vector3 worldPos, string text, Color col, int fontSize, float life)
        {
            DamagePopupData chosen = null;
            float lowestRem = float.MaxValue;
            for (int i = 0; i < _popupPool.Count; i++)
            {
                if (!_popupPool[i].Active) { chosen = _popupPool[i]; break; }
                if (_popupPool[i].TimeLeft < lowestRem) { lowestRem = _popupPool[i].TimeLeft; chosen = _popupPool[i]; }
            }
            if (chosen == null) return;

            chosen.Active = true;
            chosen.WorldPos = worldPos;
            chosen.TimeLeft = life;
            chosen.MaxTime = life;
            chosen.BaseColor = col;
            chosen.Label.text = text;
            chosen.Label.fontSize = fontSize;
            chosen.Label.color = col;
            chosen.Label.gameObject.SetActive(true);
        }

        // ============================================================
        // 初始化并构建全套原生 UGUI 层次树
        // ============================================================
        public void Initialize(PlayerController player, PlayerHealth health, CyberPistol pistol, RoomManager room)
        {
            _instance = this;
            _player = player;
            _health = health;
            _pistol = pistol;
            _room = room;

            EnsureEventSystem();
            BuildCanvasRoot();
            BuildFlashLayers();
            BuildCombatHud();
            BuildTitleScreen();
            BuildChestOverlay();
            BuildSettingsOverlay();
            BuildResultOverlay();
            BuildFpsReadout();

            SwitchSettingsTab(0);
            SyncSettingsControlsFromState();
            SetLayerRecursively(_canvas.gameObject, 5);
        }

        private static void SetLayerRecursively(GameObject go, int layer)
        {
            if (go == null) return;
            go.layer = layer;
            Transform t = go.transform;
            for (int i = 0; i < t.childCount; i++)
                SetLayerRecursively(t.GetChild(i).gameObject, layer);
        }

        private void EnsureEventSystem()
        {
            if (FindObjectOfType<EventSystem>() == null)
            {
                var esObj = new GameObject("CyberEventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                esObj.transform.SetParent(transform, false);
            }
        }

        private void BuildCanvasRoot()
        {
            // 专用零后处理 UI 摄像机（完全隔离 Bloom/SSAO/Vignette，且彻底规避 Unity 2022 ScreenSpaceOverlay 在部分分辨率下锁死 640x480 的引擎 Bug！）
            var uiCamObj = new GameObject("CyberUICamera", typeof(Camera));
            _uiCam = uiCamObj.GetComponent<Camera>();
            _uiCam.clearFlags = CameraClearFlags.Depth;
            _uiCam.cullingMask = 1 << 5; // 仅渲染内置 UI 层
            _uiCam.orthographic = true;
            _uiCam.orthographicSize = 5f;
            _uiCam.nearClipPlane = 0.1f;
            _uiCam.farClipPlane = 20f;
            _uiCam.depth = 100f;
            _uiCam.allowHDR = false;
            _uiCam.allowMSAA = false;

            if (_player != null && _player.PlayerCamera != null)
            {
                _player.PlayerCamera.cullingMask &= ~(1 << 5);
            }

            var cObj = new GameObject("CyberHUDCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            cObj.layer = 5;
            _canvas = cObj.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceCamera;
            _canvas.worldCamera = _uiCam;
            _canvas.planeDistance = 5f;
            _canvas.pixelPerfect = true;
            _canvas.sortingOrder = 50;

            var scaler = cObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            scaler.dynamicPixelsPerUnit = 2f;
            _scaler = scaler;
            _lastScreenH = Screen.height;

            _canvasRt = cObj.GetComponent<RectTransform>();
            Canvas.ForceUpdateCanvases();
        }

        private void OnDestroy()
        {
            if (_canvas != null) Destroy(_canvas.gameObject);
            if (_uiCam != null) Destroy(_uiCam.gameObject);
        }

        private void BuildFlashLayers()
        {
            _damageFlashImg = U.CreatePanel("DamageFlash", _canvasRt, new Color(1f, 0.14f, 0.24f, 0f));
            var drt = _damageFlashImg.rectTransform;
            drt.anchorMin = Vector2.zero; drt.anchorMax = Vector2.one; drt.sizeDelta = Vector2.zero;

            _dodgeFlashImg = U.CreatePanel("DodgeFlash", _canvasRt, new Color(0.18f, 0.88f, 0.84f, 0f));
            var frt = _dodgeFlashImg.rectTransform;
            frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one; frt.sizeDelta = Vector2.zero;
        }

        private void BuildFpsReadout()
        {
            // 极简右上角轻量帧率文字（彻底告别刺眼绿色霓虹方框！）
            _fpsText = U.CreateText("FpsText", _canvasRt, "60 FPS", 16, new Color(0.76f, 0.82f, 0.90f, 0.62f), TextAnchor.UpperRight, numeric: true, bold: false, shadow: true);
            var rt = _fpsText.rectTransform;
            rt.anchorMin = new Vector2(1, 1); rt.anchorMax = new Vector2(1, 1); rt.pivot = new Vector2(1, 1);
            rt.anchoredPosition = new Vector2(-24f, -18f);
            rt.sizeDelta = new Vector2(120f, 24f);
        }

        // ============================================================
        // 1. 战斗 HUD（无框暗色渐变布局 + 极简准星 + 精简世界标记）
        // ============================================================
        private void BuildCombatHud()
        {
            var rootRt = U.CreateStretch("CombatHudRoot", _canvasRt);
            _combatHudRoot = rootRt.gameObject;

            // --- 世界空间敌人极简血条池 & 边缘方向箭头池 & 伤害飘字池 ---
            var markersLayer = U.CreateStretch("WorldMarkersLayer", rootRt);
            for (int i = 0; i < 16; i++)
            {
                var barGo = new GameObject($"EnemyBar_{i}", typeof(RectTransform));
                barGo.transform.SetParent(markersLayer, false);
                var brt = barGo.GetComponent<RectTransform>();
                brt.sizeDelta = new Vector2(56f, 4f);
                var bg = U.CreatePanel("Bg", brt, new Color(0.02f, 0.03f, 0.05f, 0.72f));
                bg.rectTransform.anchorMin = Vector2.zero; bg.rectTransform.anchorMax = Vector2.one; bg.rectTransform.sizeDelta = Vector2.zero;
                var fill = U.CreatePanel("Fill", brt, U.AccentCoral);
                fill.rectTransform.anchorMin = Vector2.zero; fill.rectTransform.anchorMax = Vector2.one; fill.rectTransform.sizeDelta = Vector2.zero;
                fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal;
                barGo.SetActive(false);
                _enemyBars.Add(new EnemyBarWidget { Root = barGo, Rect = brt, Fill = fill });

                var chev = U.CreatePanel($"EdgeChev_{i}", markersLayer, new Color(1f, 0.35f, 0.42f, 0.52f), U.ChevronSprite);
                chev.rectTransform.sizeDelta = new Vector2(20f, 20f);
                chev.gameObject.SetActive(false);
                _edgeChevrons.Add(new EdgeChevronWidget { Root = chev.gameObject, Rect = chev.rectTransform, Img = chev });
            }

            var popupLayer = U.CreateStretch("PopupLayer", rootRt);
            for (int i = 0; i < 24; i++)
            {
                var t = U.CreateText($"DmgPopup_{i}", popupLayer, "", 22, U.TextPrimary, TextAnchor.MiddleCenter, numeric: true, bold: true, shadow: true);
                t.rectTransform.sizeDelta = new Vector2(220f, 36f);
                t.gameObject.SetActive(false);
                _popupPool.Add(new DamagePopupData { Active = false, Label = t, Rect = t.rectTransform });
            }

            // --- 左下角无框渐变状态区（HP / SHIELD / SLIDE）---
            var blPanel = U.CreatePanel("BottomLeftStatus", rootRt, new Color(0.035f, 0.048f, 0.072f, 0.78f), U.GradLeftSprite);
            var blRt = blPanel.rectTransform;
            blRt.anchorMin = new Vector2(0, 0); blRt.anchorMax = new Vector2(0, 0); blRt.pivot = new Vector2(0, 0);
            blRt.anchoredPosition = new Vector2(36f, 32f);
            blRt.sizeDelta = new Vector2(400f, 114f);

            var leftBar = U.CreatePanel("LeftAccent", blRt, U.AccentCoral);
            leftBar.rectTransform.anchorMin = new Vector2(0, 0); leftBar.rectTransform.anchorMax = new Vector2(0, 1);
            leftBar.rectTransform.pivot = new Vector2(0, 0.5f); leftBar.rectTransform.sizeDelta = new Vector2(3.5f, 0f);

            // HP 行
            var hpLbl = U.CreateText("HpLbl", blRt, "HP", 14, U.TextMuted, TextAnchor.MiddleLeft, numeric: true, bold: true);
            hpLbl.rectTransform.anchorMin = new Vector2(0, 1); hpLbl.rectTransform.anchorMax = new Vector2(0, 1); hpLbl.rectTransform.pivot = new Vector2(0, 1);
            hpLbl.rectTransform.anchoredPosition = new Vector2(20f, -12f); hpLbl.rectTransform.sizeDelta = new Vector2(40f, 22f);

            _hpNumText = U.CreateText("HpNum", blRt, "6", 30, U.TextPrimary, TextAnchor.MiddleLeft, numeric: true, bold: true);
            _hpNumText.rectTransform.anchorMin = new Vector2(0, 1); _hpNumText.rectTransform.anchorMax = new Vector2(0, 1); _hpNumText.rectTransform.pivot = new Vector2(0, 1);
            _hpNumText.rectTransform.anchoredPosition = new Vector2(54f, -6f); _hpNumText.rectTransform.sizeDelta = new Vector2(56f, 32f);

            for (int i = 0; i < 6; i++)
            {
                var seg = U.CreatePanel($"HpSeg_{i}", blRt, U.AccentCoral);
                seg.rectTransform.anchorMin = new Vector2(0, 1); seg.rectTransform.anchorMax = new Vector2(0, 1); seg.rectTransform.pivot = new Vector2(0, 1);
                seg.rectTransform.anchoredPosition = new Vector2(114f + i * 38f, -20f);
                seg.rectTransform.sizeDelta = new Vector2(33f, 7f);
                _hpSegs.Add(seg);
            }

            // SHIELD 行
            var shLbl = U.CreateText("ShLbl", blRt, "SH", 14, U.TextMuted, TextAnchor.MiddleLeft, numeric: true, bold: true);
            shLbl.rectTransform.anchorMin = new Vector2(0, 1); shLbl.rectTransform.anchorMax = new Vector2(0, 1); shLbl.rectTransform.pivot = new Vector2(0, 1);
            shLbl.rectTransform.anchoredPosition = new Vector2(20f, -50f); shLbl.rectTransform.sizeDelta = new Vector2(40f, 22f);

            _shieldNumText = U.CreateText("ShNum", blRt, "6", 30, U.AccentTeal, TextAnchor.MiddleLeft, numeric: true, bold: true);
            _shieldNumText.rectTransform.anchorMin = new Vector2(0, 1); _shieldNumText.rectTransform.anchorMax = new Vector2(0, 1); _shieldNumText.rectTransform.pivot = new Vector2(0, 1);
            _shieldNumText.rectTransform.anchoredPosition = new Vector2(54f, -44f); _shieldNumText.rectTransform.sizeDelta = new Vector2(56f, 32f);

            for (int i = 0; i < 6; i++)
            {
                var seg = U.CreatePanel($"ShSeg_{i}", blRt, U.AccentTeal);
                seg.rectTransform.anchorMin = new Vector2(0, 1); seg.rectTransform.anchorMax = new Vector2(0, 1); seg.rectTransform.pivot = new Vector2(0, 1);
                seg.rectTransform.anchoredPosition = new Vector2(114f + i * 38f, -58f);
                seg.rectTransform.sizeDelta = new Vector2(33f, 7f);
                _shieldSegs.Add(seg);
            }

            // SLIDE -> DASH 极简底条
            _slideLabelText = U.CreateText("SlideLbl", blRt, "DASH · L-CTRL", 13, U.TextMuted, TextAnchor.MiddleLeft, numeric: false, bold: false);
            _slideLabelText.rectTransform.anchorMin = new Vector2(0, 0); _slideLabelText.rectTransform.anchorMax = new Vector2(0, 0); _slideLabelText.rectTransform.pivot = new Vector2(0, 0);
            _slideLabelText.rectTransform.anchoredPosition = new Vector2(20f, 16f); _slideLabelText.rectTransform.sizeDelta = new Vector2(200f, 20f);

            _slideStateText = U.CreateText("SlideState", blRt, "READY", 13, U.AccentMint, TextAnchor.MiddleRight, numeric: true, bold: true);
            _slideStateText.rectTransform.anchorMin = new Vector2(0, 0); _slideStateText.rectTransform.anchorMax = new Vector2(0, 0); _slideStateText.rectTransform.pivot = new Vector2(1, 0);
            _slideStateText.rectTransform.anchoredPosition = new Vector2(338f, 16f); _slideStateText.rectTransform.sizeDelta = new Vector2(100f, 20f);

            var slideBg = U.CreatePanel("SlideBarBg", blRt, new Color(1f, 1f, 1f, 0.10f));
            slideBg.rectTransform.anchorMin = new Vector2(0, 0); slideBg.rectTransform.anchorMax = new Vector2(0, 0); slideBg.rectTransform.pivot = new Vector2(0, 0);
            slideBg.rectTransform.anchoredPosition = new Vector2(20f, 9f); slideBg.rectTransform.sizeDelta = new Vector2(318f, 3.5f);

            _slideBarFill = U.CreatePanel("SlideBarFill", slideBg.transform, U.AccentMint);
            _slideBarFill.rectTransform.anchorMin = Vector2.zero; _slideBarFill.rectTransform.anchorMax = Vector2.one; _slideBarFill.rectTransform.sizeDelta = Vector2.zero;
            _slideBarFill.type = Image.Type.Filled; _slideBarFill.fillMethod = Image.FillMethod.Horizontal;

            // Boss 干扰力场轻量提示条（仅 Boss 战时浮于状态区上方）
            var intBg = U.CreatePanel("BossInterferePill", blRt, new Color(0.18f, 0.08f, 0.04f, 0.85f), U.GradLeftSprite);
            intBg.rectTransform.anchorMin = new Vector2(0, 1); intBg.rectTransform.anchorMax = new Vector2(0, 1); intBg.rectTransform.pivot = new Vector2(0, 0);
            intBg.rectTransform.anchoredPosition = new Vector2(0f, 8f); intBg.rectTransform.sizeDelta = new Vector2(340f, 28f);
            var intStripe = U.CreatePanel("Stripe", intBg.transform, U.AccentAmber);
            intStripe.rectTransform.anchorMin = new Vector2(0, 0); intStripe.rectTransform.anchorMax = new Vector2(0, 1);
            intStripe.rectTransform.pivot = new Vector2(0, 0.5f); intStripe.rectTransform.sizeDelta = new Vector2(3f, 0f);
            var intTxt = U.CreateText("Txt", intBg.transform, "干扰力场 · 回盾减半 / 冲刺冷却 ×1.5", 14, U.AccentAmber, TextAnchor.MiddleLeft);
            intTxt.rectTransform.anchorMin = Vector2.zero; intTxt.rectTransform.anchorMax = Vector2.one;
            intTxt.rectTransform.offsetMin = new Vector2(14f, 0); intTxt.rectTransform.offsetMax = Vector2.zero;
            _bossInterferePill = intBg.gameObject;
            _bossInterferePill.SetActive(false);

            // --- 右下角无框渐变武器弹药区 ---
            var brPanel = U.CreatePanel("BottomRightWeapon", rootRt, new Color(0.035f, 0.048f, 0.072f, 0.78f), U.GradRightSprite);
            var brRt = brPanel.rectTransform;
            brRt.anchorMin = new Vector2(1, 0); brRt.anchorMax = new Vector2(1, 0); brRt.pivot = new Vector2(1, 0);
            brRt.anchoredPosition = new Vector2(-36f, 32f);
            brRt.sizeDelta = new Vector2(400f, 114f);

            _weaponAccentLine = U.CreatePanel("RightAccent", brRt, U.AccentTeal);
            _weaponAccentLine.rectTransform.anchorMin = new Vector2(1, 0); _weaponAccentLine.rectTransform.anchorMax = new Vector2(1, 1);
            _weaponAccentLine.rectTransform.pivot = new Vector2(1, 0.5f); _weaponAccentLine.rectTransform.sizeDelta = new Vector2(3.5f, 0f);

            // 双武器切换小标签（浮于武器区上方，清爽不占空间）
            var slotRowRt = U.CreateRect("DualSlotRow", brRt, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 0), new Vector2(-18f, 8f), new Vector2(340f, 26f));
            _dualSlotRow = slotRowRt.gameObject;
            for (int s = 0; s < 2; s++)
            {
                var sb = U.CreatePanel($"Slot_{s}", slotRowRt, new Color(0.04f, 0.06f, 0.09f, 0.75f));
                sb.rectTransform.anchorMin = new Vector2(0, 0); sb.rectTransform.anchorMax = new Vector2(0, 1); sb.rectTransform.pivot = new Vector2(0, 0.5f);
                sb.rectTransform.anchoredPosition = new Vector2(s * 174f, 0f); sb.rectTransform.sizeDelta = new Vector2(166f, 0f);
                var sl = U.CreatePanel("Line", sb.transform, U.AccentTeal);
                sl.rectTransform.anchorMin = new Vector2(0, 0); sl.rectTransform.anchorMax = new Vector2(1, 0); sl.rectTransform.pivot = new Vector2(0.5f, 0);
                sl.rectTransform.sizeDelta = new Vector2(0, 2.5f);
                var st = U.CreateText("Txt", sb.transform, "", 13, U.TextPrimary, TextAnchor.MiddleCenter);
                st.rectTransform.anchorMin = Vector2.zero; st.rectTransform.anchorMax = Vector2.one; st.rectTransform.sizeDelta = Vector2.zero;
                _slotBgs[s] = sb; _slotLines[s] = sl; _slotTexts[s] = st;
            }

            _weaponTierText = U.CreateText("Tier", brRt, "T1", 13, U.AccentTeal, TextAnchor.MiddleLeft, numeric: true, bold: true);
            _weaponTierText.rectTransform.anchorMin = new Vector2(0, 1); _weaponTierText.rectTransform.anchorMax = new Vector2(0, 1); _weaponTierText.rectTransform.pivot = new Vector2(0, 1);
            _weaponTierText.rectTransform.anchoredPosition = new Vector2(46f, -18f); _weaponTierText.rectTransform.sizeDelta = new Vector2(36f, 22f);

            _weaponNameText = U.CreateText("Name", brRt, "赛博手枪", 19, U.TextPrimary, TextAnchor.MiddleLeft, bold: true);
            _weaponNameText.rectTransform.anchorMin = new Vector2(0, 1); _weaponNameText.rectTransform.anchorMax = new Vector2(0, 1); _weaponNameText.rectTransform.pivot = new Vector2(0, 1);
            _weaponNameText.rectTransform.anchoredPosition = new Vector2(78f, -16f); _weaponNameText.rectTransform.sizeDelta = new Vector2(180f, 26f);

            _ammoNumText = U.CreateText("AmmoNum", brRt, "12", 52, U.TextPrimary, TextAnchor.MiddleRight, numeric: true, bold: true);
            _ammoNumText.rectTransform.anchorMin = new Vector2(1, 1); _ammoNumText.rectTransform.anchorMax = new Vector2(1, 1); _ammoNumText.rectTransform.pivot = new Vector2(1, 1);
            _ammoNumText.rectTransform.anchoredPosition = new Vector2(-60f, -6f); _ammoNumText.rectTransform.sizeDelta = new Vector2(120f, 56f);

            var infTxt = U.CreateText("AmmoInf", brRt, "/ ∞", 18, U.TextDim, TextAnchor.MiddleLeft, numeric: true);
            infTxt.rectTransform.anchorMin = new Vector2(1, 1); infTxt.rectTransform.anchorMax = new Vector2(1, 1); infTxt.rectTransform.pivot = new Vector2(1, 1);
            infTxt.rectTransform.anchoredPosition = new Vector2(-20f, -26f); infTxt.rectTransform.sizeDelta = new Vector2(36f, 28f);

            var ammoBg = U.CreatePanel("AmmoBarBg", brRt, new Color(1f, 1f, 1f, 0.10f));
            ammoBg.rectTransform.anchorMin = new Vector2(1, 0); ammoBg.rectTransform.anchorMax = new Vector2(1, 0); ammoBg.rectTransform.pivot = new Vector2(1, 0);
            ammoBg.rectTransform.anchoredPosition = new Vector2(-20f, 38f); ammoBg.rectTransform.sizeDelta = new Vector2(334f, 4f);
            _ammoBarFill = U.CreatePanel("AmmoBarFill", ammoBg.transform, U.AccentTeal);
            _ammoBarFill.rectTransform.anchorMin = Vector2.zero; _ammoBarFill.rectTransform.anchorMax = Vector2.one; _ammoBarFill.rectTransform.sizeDelta = Vector2.zero;
            _ammoBarFill.type = Image.Type.Filled; _ammoBarFill.fillMethod = Image.FillMethod.Horizontal;

            _weaponHintsText = U.CreateText("KeyHints", brRt, "右键 瞄准  ·  R 换弹  ·  ESC 设置", 13, U.TextMuted, TextAnchor.MiddleRight);
            _weaponHintsText.rectTransform.anchorMin = new Vector2(1, 0); _weaponHintsText.rectTransform.anchorMax = new Vector2(1, 0); _weaponHintsText.rectTransform.pivot = new Vector2(1, 0);
            _weaponHintsText.rectTransform.anchoredPosition = new Vector2(-20f, 11f); _weaponHintsText.rectTransform.sizeDelta = new Vector2(340f, 20f);

            // --- 顶部电影感 Boss 血盾条（无方框）---
            var bossBg = U.CreatePanel("BossBarRoot", rootRt, new Color(0.03f, 0.04f, 0.07f, 0.72f), U.GradCenterSprite);
            var bossRt = bossBg.rectTransform;
            bossRt.anchorMin = new Vector2(0.5f, 1); bossRt.anchorMax = new Vector2(0.5f, 1); bossRt.pivot = new Vector2(0.5f, 1);
            bossRt.anchoredPosition = new Vector2(0f, -22f);
            bossRt.sizeDelta = new Vector2(760f, 88f);
            _bossBarRoot = bossBg.gameObject;

            _bossTitleText = U.CreateText("Title", bossRt, "AEGIS-09  //  铁幕处刑官", 19, U.TextPrimary, TextAnchor.MiddleLeft, bold: true);
            _bossTitleText.rectTransform.anchorMin = new Vector2(0, 1); _bossTitleText.rectTransform.anchorMax = new Vector2(0, 1); _bossTitleText.rectTransform.pivot = new Vector2(0, 1);
            _bossTitleText.rectTransform.anchoredPosition = new Vector2(56f, -8f); _bossTitleText.rectTransform.sizeDelta = new Vector2(360f, 26f);

            var p2Bg = U.CreatePanel("Phase2Tag", bossRt, U.AccentCoral);
            p2Bg.rectTransform.anchorMin = new Vector2(0.5f, 1); p2Bg.rectTransform.anchorMax = new Vector2(0.5f, 1); p2Bg.rectTransform.pivot = new Vector2(0.5f, 1);
            p2Bg.rectTransform.anchoredPosition = new Vector2(18f, -10f); p2Bg.rectTransform.sizeDelta = new Vector2(126f, 20f);
            var p2Txt = U.CreateText("Txt", p2Bg.transform, "OVERDRIVE", 12, Color.white, TextAnchor.MiddleCenter, numeric: true, bold: true, shadow: false);
            p2Txt.rectTransform.anchorMin = Vector2.zero; p2Txt.rectTransform.anchorMax = Vector2.one; p2Txt.rectTransform.sizeDelta = Vector2.zero;
            _bossPhase2Tag = p2Bg.gameObject;

            _bossShieldText = U.CreateText("Shield", bossRt, "SHIELD 390/390", 15, U.AccentTeal, TextAnchor.MiddleRight, numeric: true, bold: true);
            _bossShieldText.rectTransform.anchorMin = new Vector2(1, 1); _bossShieldText.rectTransform.anchorMax = new Vector2(1, 1); _bossShieldText.rectTransform.pivot = new Vector2(1, 1);
            _bossShieldText.rectTransform.anchoredPosition = new Vector2(-56f, -10f); _bossShieldText.rectTransform.sizeDelta = new Vector2(200f, 24f);

            var bShBg = U.CreatePanel("BossShieldBg", bossRt, new Color(1f, 1f, 1f, 0.10f));
            bShBg.rectTransform.anchorMin = new Vector2(0.5f, 1); bShBg.rectTransform.anchorMax = new Vector2(0.5f, 1); bShBg.rectTransform.pivot = new Vector2(0.5f, 1);
            bShBg.rectTransform.anchoredPosition = new Vector2(0, -38f); bShBg.rectTransform.sizeDelta = new Vector2(648f, 6f);
            _bossShieldFill = U.CreatePanel("Fill", bShBg.transform, U.AccentTeal);
            _bossShieldFill.rectTransform.anchorMin = Vector2.zero; _bossShieldFill.rectTransform.anchorMax = Vector2.one; _bossShieldFill.rectTransform.sizeDelta = Vector2.zero;
            _bossShieldFill.type = Image.Type.Filled; _bossShieldFill.fillMethod = Image.FillMethod.Horizontal;

            var bHpBg = U.CreatePanel("BossHpBg", bossRt, new Color(1f, 1f, 1f, 0.12f));
            bHpBg.rectTransform.anchorMin = new Vector2(0.5f, 1); bHpBg.rectTransform.anchorMax = new Vector2(0.5f, 1); bHpBg.rectTransform.pivot = new Vector2(0.5f, 1);
            bHpBg.rectTransform.anchoredPosition = new Vector2(0, -47f); bHpBg.rectTransform.sizeDelta = new Vector2(648f, 12f);
            _bossHpFill = U.CreatePanel("Fill", bHpBg.transform, U.AccentCoral);
            _bossHpFill.rectTransform.anchorMin = Vector2.zero; _bossHpFill.rectTransform.anchorMax = Vector2.one; _bossHpFill.rectTransform.sizeDelta = Vector2.zero;
            _bossHpFill.type = Image.Type.Filled; _bossHpFill.fillMethod = Image.FillMethod.Horizontal;

            var midTick = U.CreatePanel("MidTick", bHpBg.transform, new Color(1f, 1f, 1f, 0.85f));
            midTick.rectTransform.anchorMin = new Vector2(0.5f, 0.5f); midTick.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            midTick.rectTransform.sizeDelta = new Vector2(2f, 16f);

            _bossSubText = U.CreateText("Sub", bossRt, "HP 1800 / 1800  ·  弱点：胸口能量核 / 战盔头部", 13, U.TextMuted, TextAnchor.MiddleCenter);
            _bossSubText.rectTransform.anchorMin = new Vector2(0.5f, 0); _bossSubText.rectTransform.anchorMax = new Vector2(0.5f, 0); _bossSubText.rectTransform.pivot = new Vector2(0.5f, 0);
            _bossSubText.rectTransform.anchoredPosition = new Vector2(0, 6f); _bossSubText.rectTransform.sizeDelta = new Vector2(640f, 20f);
            _bossBarRoot.SetActive(false);

            // --- 中心动态准星 + 全息 ADS 光弧 + 无字轨道炮细蓄力条 + 换弹条 ---
            var chRoot = U.CreateRect("CrosshairRoot", rootRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            _crosshairRoot = chRoot.gameObject;

            _adsRingImg = U.CreatePanel("AdsRing", chRoot, new Color(1f, 1f, 1f, 0f), U.AdsRingSprite);
            _adsRingRt = _adsRingImg.rectTransform;
            _adsRingRt.sizeDelta = new Vector2(210f, 210f);

            _chLeftImg = MakeChTick("ChL", chRoot, out _chLeft);
            _chRightImg = MakeChTick("ChR", chRoot, out _chRight);
            _chTopImg = MakeChTick("ChT", chRoot, out _chTop);
            _chBotImg = MakeChTick("ChB", chRoot, out _chBot);

            var dotBg = U.CreatePanel("DotOutline", chRoot, new Color(0, 0, 0, 0.80f));
            dotBg.rectTransform.sizeDelta = new Vector2(5f, 5f);
            _chDotImg = U.CreatePanel("DotCore", chRoot, Color.white);
            _chDotImg.rectTransform.sizeDelta = new Vector2(3f, 3f);

            Vector2[] hitPos = { new Vector2(-12, 12), new Vector2(12, 12), new Vector2(-12, -12), new Vector2(12, -12) };
            float[] hitRot = { -45f, 45f, 45f, -45f };
            for (int i = 0; i < 4; i++)
            {
                var ht = U.CreatePanel($"HitTick_{i}", chRoot, new Color(1, 1, 1, 0));
                ht.rectTransform.anchoredPosition = hitPos[i];
                ht.rectTransform.sizeDelta = new Vector2(11f, 2.2f);
                ht.rectTransform.localRotation = Quaternion.Euler(0, 0, hitRot[i]);
                _hitTicks[i] = ht;
            }

            // 轨道炮无字极简蓄力细条（仅 3.5px 进度条 + 1.0s 白色刻度线，零文字！）
            var railBg = U.CreatePanel("RailChargeBar", chRoot, new Color(0.02f, 0.03f, 0.06f, 0.72f));
            railBg.rectTransform.anchoredPosition = new Vector2(0f, -34f);
            railBg.rectTransform.sizeDelta = new Vector2(124f, 4f);
            _railBarFill = U.CreatePanel("Fill", railBg.transform, U.AccentTeal);
            _railBarFill.rectTransform.anchorMin = Vector2.zero; _railBarFill.rectTransform.anchorMax = Vector2.one; _railBarFill.rectTransform.sizeDelta = Vector2.zero;
            _railBarFill.type = Image.Type.Filled; _railBarFill.fillMethod = Image.FillMethod.Horizontal;
            var railTick = U.CreatePanel("ThresholdTick", railBg.transform, new Color(1f, 1f, 1f, 0.92f));
            float tickNorm = CyberPistol.RailMinChargeTime / CyberPistol.RailMaxChargeTime;
            railTick.rectTransform.anchorMin = new Vector2(tickNorm, 0.5f); railTick.rectTransform.anchorMax = new Vector2(tickNorm, 0.5f);
            railTick.rectTransform.sizeDelta = new Vector2(1.8f, 9f);
            _railBarRoot = railBg.gameObject;
            _railBarRoot.SetActive(false);

            // 换弹极简细条
            var relBg = U.CreatePanel("ReloadBar", chRoot, new Color(0.02f, 0.03f, 0.06f, 0.75f));
            relBg.rectTransform.anchoredPosition = new Vector2(0f, -44f);
            relBg.rectTransform.sizeDelta = new Vector2(112f, 4.5f);
            _reloadBarFill = U.CreatePanel("Fill", relBg.transform, U.AccentAmber);
            _reloadBarFill.rectTransform.anchorMin = Vector2.zero; _reloadBarFill.rectTransform.anchorMax = Vector2.one; _reloadBarFill.rectTransform.sizeDelta = Vector2.zero;
            _reloadBarFill.type = Image.Type.Filled; _reloadBarFill.fillMethod = Image.FillMethod.Horizontal;
            _reloadBarRoot = relBg.gameObject;
            _reloadBarRoot.SetActive(false);

            // --- 极简交互提示条（按 [E] 开启军械箱）---
            var ipBg = U.CreatePanel("InteractPrompt", rootRt, new Color(0.04f, 0.055f, 0.085f, 0.85f), U.GradCenterSprite);
            ipBg.rectTransform.anchorMin = new Vector2(0.5f, 0.34f); ipBg.rectTransform.anchorMax = new Vector2(0.5f, 0.34f);
            ipBg.rectTransform.sizeDelta = new Vector2(460f, 42f);
            var ipTop = U.CreatePanel("TopLine", ipBg.transform, U.AccentAmber);
            ipTop.rectTransform.anchorMin = new Vector2(0.2f, 1); ipTop.rectTransform.anchorMax = new Vector2(0.8f, 1);
            ipTop.rectTransform.pivot = new Vector2(0.5f, 1); ipTop.rectTransform.sizeDelta = new Vector2(0, 2f);
            _interactPromptText = U.CreateText("Txt", ipBg.transform, "", 17, U.TextPrimary, TextAnchor.MiddleCenter);
            _interactPromptText.rectTransform.anchorMin = Vector2.zero; _interactPromptText.rectTransform.anchorMax = Vector2.one; _interactPromptText.rectTransform.sizeDelta = Vector2.zero;
            _interactPromptRoot = ipBg.gameObject;
            _interactPromptRoot.SetActive(false);

            // --- 顶部居中轻量通告条 ---
            var toastBg = U.CreatePanel("ToastBanner", rootRt, new Color(0.035f, 0.05f, 0.08f, 0.84f), U.GradCenterSprite);
            toastBg.rectTransform.anchorMin = new Vector2(0.5f, 0.84f); toastBg.rectTransform.anchorMax = new Vector2(0.5f, 0.84f);
            toastBg.rectTransform.sizeDelta = new Vector2(680f, 76f);
            _toastAccentLine = U.CreatePanel("TopAccent", toastBg.transform, U.AccentMint);
            _toastAccentLine.rectTransform.anchorMin = new Vector2(0.22f, 1); _toastAccentLine.rectTransform.anchorMax = new Vector2(0.78f, 1);
            _toastAccentLine.rectTransform.pivot = new Vector2(0.5f, 1); _toastAccentLine.rectTransform.sizeDelta = new Vector2(0, 2.5f);
            _toastTitleText = U.CreateText("Title", toastBg.transform, "", 22, U.AccentMint, TextAnchor.MiddleCenter, bold: true);
            _toastTitleText.rectTransform.anchorMin = new Vector2(0, 1); _toastTitleText.rectTransform.anchorMax = new Vector2(1, 1); _toastTitleText.rectTransform.pivot = new Vector2(0.5f, 1);
            _toastTitleText.rectTransform.anchoredPosition = new Vector2(0, -10f); _toastTitleText.rectTransform.sizeDelta = new Vector2(0, 30f);
            _toastSubText = U.CreateText("Sub", toastBg.transform, "", 15, U.TextPrimary, TextAnchor.MiddleCenter);
            _toastSubText.rectTransform.anchorMin = new Vector2(0, 0); _toastSubText.rectTransform.anchorMax = new Vector2(1, 0); _toastSubText.rectTransform.pivot = new Vector2(0.5f, 0);
            _toastSubText.rectTransform.anchoredPosition = new Vector2(0, 10f); _toastSubText.rectTransform.sizeDelta = new Vector2(0, 24f);
            _toastRoot = toastBg.gameObject;
            _toastRoot.SetActive(false);
        }

        private Image MakeChTick(string name, Transform parent, out RectTransform rt)
        {
            var img = U.CreatePanel(name, parent, Color.white);
            rt = img.rectTransform;
            var sh = img.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, 0.85f);
            sh.effectDistance = new Vector2(1f, -1f);
            return img;
        }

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
        // 4. 清爽三分页 Esc 暂停与设置面板（支持实时拖动预览场景亮度！）
        // ============================================================
        private void BuildSettingsOverlay()
        {
            _settingsBackdrop = U.CreatePanel("SettingsOverlay", _canvasRt, new Color(0.012f, 0.018f, 0.032f, 0.50f), raycast: true);
            _settingsBackdrop.rectTransform.anchorMin = Vector2.zero; _settingsBackdrop.rectTransform.anchorMax = Vector2.one; _settingsBackdrop.rectTransform.sizeDelta = Vector2.zero;
            _settingsRoot = _settingsBackdrop.gameObject;

            var modal = U.CreatePanel("SettingsModal", _settingsBackdrop.transform, U.BgGlassDark);
            var mrt = modal.rectTransform;
            mrt.anchorMin = new Vector2(0.5f, 0.5f); mrt.anchorMax = new Vector2(0.5f, 0.5f);
            mrt.sizeDelta = new Vector2(920f, 680f);
            U.AddHairlineBorder(mrt, U.Hairline, 1f);

            var topStripe = U.CreatePanel("TopStripe", mrt, U.AccentTeal);
            topStripe.rectTransform.anchorMin = new Vector2(0, 1); topStripe.rectTransform.anchorMax = new Vector2(1, 1); topStripe.rectTransform.pivot = new Vector2(0.5f, 1);
            topStripe.rectTransform.sizeDelta = new Vector2(0, 3f);

            _settingsHeaderTitle = U.CreateText("HeaderTitle", mrt, "PAUSED  //  暂停与设置", 26, U.TextPrimary, TextAnchor.MiddleLeft, bold: true);
            _settingsHeaderTitle.rectTransform.anchorMin = new Vector2(0, 1); _settingsHeaderTitle.rectTransform.anchorMax = new Vector2(0.7f, 1); _settingsHeaderTitle.rectTransform.pivot = new Vector2(0, 1);
            _settingsHeaderTitle.rectTransform.anchoredPosition = new Vector2(36f, -22f); _settingsHeaderTitle.rectTransform.sizeDelta = new Vector2(0, 34f);

            _settingsHeaderHint = U.CreateText("HeaderHint", mrt, "按 ESC 返回战斗", 15, U.TextMuted, TextAnchor.MiddleRight);
            _settingsHeaderHint.rectTransform.anchorMin = new Vector2(0.65f, 1); _settingsHeaderHint.rectTransform.anchorMax = new Vector2(1, 1); _settingsHeaderHint.rectTransform.pivot = new Vector2(1, 1);
            _settingsHeaderHint.rectTransform.anchoredPosition = new Vector2(-36f, -26f); _settingsHeaderHint.rectTransform.sizeDelta = new Vector2(0, 26f);

            // 三分页顶栏（画面与亮度 / 音频与操控 / 快捷键绑定）
            string[] tabTitles = { "画面与亮度", "音频与操控", "快捷键绑定" };
            Color[] tabCols = { U.AccentMint, U.AccentTeal, U.AccentViolet };
            float tabW = 272f;
            float tabGap = 16f;
            for (int t = 0; t < 3; t++)
            {
                int idx = t;
                var tb = U.CreateCleanButton($"Tab_{t}", mrt, tabTitles[t], tabCols[t], primary: t == 0, () => SwitchSettingsTab(idx),
                    out _tabBtnLabels[t], out _tabBtnBgs[t], out _tabBtnStrips[t], fontSize: 17);
                var trt = tb.GetComponent<RectTransform>();
                trt.anchorMin = new Vector2(0, 1); trt.anchorMax = new Vector2(0, 1); trt.pivot = new Vector2(0, 1);
                trt.anchoredPosition = new Vector2(36f + t * (tabW + tabGap), -72f);
                trt.sizeDelta = new Vector2(tabW, 44f);
            }

            var sep = U.CreatePanel("Sep", mrt, U.Hairline);
            sep.rectTransform.anchorMin = new Vector2(0, 1); sep.rectTransform.anchorMax = new Vector2(1, 1); sep.rectTransform.pivot = new Vector2(0.5f, 1);
            sep.rectTransform.anchoredPosition = new Vector2(0, -130f); sep.rectTransform.sizeDelta = new Vector2(-72f, 1f);

            float contentW = 848f;
            for (int t = 0; t < 3; t++)
            {
                var p = U.CreateRect($"TabPage_{t}", mrt, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1),
                    new Vector2(36f, -148f), new Vector2(contentW, 434f));
                _tabPages[t] = p.gameObject;
            }

            BuildTabGraphics(_tabPages[0].transform, contentW);
            BuildTabAudioControls(_tabPages[1].transform, contentW);
            BuildTabKeybinds(_tabPages[2].transform, contentW);

            // 底部按钮栏（主菜单版 / 战斗暂停版）
            var sepBot = U.CreatePanel("SepBot", mrt, U.Hairline);
            sepBot.rectTransform.anchorMin = new Vector2(0, 0); sepBot.rectTransform.anchorMax = new Vector2(1, 0); sepBot.rectTransform.pivot = new Vector2(0.5f, 0);
            sepBot.rectTransform.anchoredPosition = new Vector2(0, 82f); sepBot.rectTransform.sizeDelta = new Vector2(-72f, 1f);

            var fTitle = U.CreateRect("FooterTitle", mrt, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 20f), new Vector2(-72f, 48f));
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

            var fPause = U.CreateRect("FooterPause", mrt, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 20f), new Vector2(-72f, 48f));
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

            _settingsRoot.SetActive(false);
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
            _settingsTab = Mathf.Clamp(tab, 0, 2);
            _rebindingSlot = RebindSlot.None;
            Color[] cols = { U.AccentMint, U.AccentTeal, U.AccentViolet };
            for (int i = 0; i < 3; i++)
            {
                if (_tabPages[i] != null) _tabPages[i].SetActive(i == _settingsTab);
                U.StyleButtonActive(_tabBtnBgs[i], _tabBtnStrips[i], _tabBtnLabels[i], cols[i], active: i == _settingsTab);
            }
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
        private void Update()
        {
            if (_player == null || _health == null || _room == null) return;

            if (_uiCam != null && Screen.height > 100 && Screen.height != _lastScreenH)
            {
                _lastScreenH = Screen.height;
                _uiCam.ResetAspect();
            }

            float dt = Time.unscaledDeltaTime;
            if (dt > 0.0001f) _fpsSmooth = Mathf.Lerp(_fpsSmooth, 1f / dt, 0.12f);
            if (_killMarkerAlpha > 0f) _killMarkerAlpha = Mathf.MoveTowards(_killMarkerAlpha, 0f, Time.deltaTime * 2.4f);

            // 录制快捷键捕获（纯 Input 系统，不依赖 OnGUI）
            if (_rebindingSlot != RebindSlot.None && Time.unscaledTime - _rebindStartTime > 0.18f && Input.anyKeyDown)
            {
                for (int i = 0; i < RebindableKeys.Length; i++)
                {
                    KeyCode k = RebindableKeys[i];
                    if (Input.GetKeyDown(k))
                    {
                        if (k != KeyCode.Escape) ApplyRebind(_rebindingSlot, k);
                        _rebindingSlot = RebindSlot.None;
                        RefreshKeybindLabels();
                        break;
                    }
                }
            }

            // FPS 轻量读数
            if (_fpsText != null)
            {
                _fpsText.gameObject.SetActive(CyberSettings.ShowFps);
                if (CyberSettings.ShowFps) _fpsText.text = $"{Mathf.Clamp(Mathf.RoundToInt(_fpsSmooth), 1, 999)} FPS";
            }

            bool inTitle = _room.IsInTitleScreen;
            bool showSettings = (inTitle && _titleSettingsOpen) || (!inTitle && _player.IsPaused);
            bool showChest = !inTitle && !_player.IsPaused && _room.IsChestMenuOpen;
            bool showResult = !inTitle && !showSettings && !showChest && (_health.IsDead || _room.IsBossDefeated);

            _titleRoot.SetActive(inTitle && !_titleSettingsOpen);
            _combatHudRoot.SetActive(!inTitle);
            _settingsRoot.SetActive(showSettings);
            _chestRoot.SetActive(showChest);
            _resultRoot.SetActive(showResult);

            if (showSettings && !_wasSettingsOpen)
            {
                SyncSettingsControlsFromState();
                _settingsHeaderTitle.text = inTitle ? "SYSTEM SETTINGS  //  系统设置" : "PAUSED  //  暂停与设置";
                _settingsHeaderHint.text = inTitle ? "实时自动保存" : "按 ESC 返回战斗";
                _footerTitleRow.SetActive(inTitle);
                _footerPauseRow.SetActive(!inTitle);
            }
            _wasSettingsOpen = showSettings;

            if (showChest && !_wasChestOpen) RefreshChestOverlayData();
            _wasChestOpen = showChest;

            if (inTitle)
            {
                _damageFlashImg.color = Color.clear;
                _dodgeFlashImg.color = Color.clear;
                return;
            }

            // 受击/闪避全屏微光
            _damageFlashImg.color = new Color(1f, 0.12f, 0.24f, _health.DamageFlashAlpha * 0.30f);
            _dodgeFlashImg.color = new Color(0.18f, 0.88f, 0.84f, _health.DodgeFlashAlpha * 0.20f);

            UpdateStatusCluster();
            UpdateWeaponCluster();
            UpdateBossBar();

            bool overlayActive = showSettings || showChest || showResult;
            _crosshairRoot.SetActive(!overlayActive);
            if (!overlayActive)
            {
                UpdateCrosshair();
                UpdateEnemyMarkers();
                UpdateDamagePopups();
                UpdateInteractAndToast();
            }
            else
            {
                _interactPromptRoot.SetActive(false);
                _toastRoot.SetActive(false);
                HideWorldMarkers();
            }

            if (showResult) UpdateResultCard();
        }

        private void UpdateStatusCluster()
        {
            _hpNumText.text = _health.CurrentHp.ToString();
            _hpNumText.color = _health.CurrentHp <= 2 ? U.AccentCoral : U.TextPrimary;
            for (int i = 0; i < _hpSegs.Count; i++)
                _hpSegs[i].color = i < _health.CurrentHp ? U.AccentCoral : new Color(1f, 1f, 1f, 0.10f);

            _shieldNumText.text = _health.CurrentShield.ToString();
            for (int i = 0; i < _shieldSegs.Count; i++)
                _shieldSegs[i].color = i < _health.CurrentShield ? U.AccentTeal : new Color(1f, 1f, 1f, 0.10f);

            string slideKey = CyberSettings.IsSprintSlideSharedKey
                ? $"双击 {CyberSettings.FormatKey(CyberSettings.SlideKey)}"
                : CyberSettings.FormatKey(CyberSettings.SlideKey);
            bool ready = !_player.IsSliding && _player.SlideCooldownRemaining <= 0f;
            Color sc = _player.IsSliding ? U.AccentTeal : (ready ? U.AccentMint : U.AccentAmber);

            _slideLabelText.text = $"DASH · {slideKey}";
            _slideStateText.text = _player.IsSliding ? "INVULN" : (ready ? "READY" : $"{_player.SlideCooldownRemaining:F1}s");
            _slideStateText.color = sc;
            _slideBarFill.fillAmount = _player.SlideCooldownNormalized;
            _slideBarFill.color = sc;

            _bossInterferePill.SetActive(_health.IsShieldInterfered);
        }

        private void UpdateWeaponCluster()
        {
            WeaponSpec spec = _pistol != null ? _pistol.ActiveSpec : CyberPistol.GetSpec(WeaponKind.Pistol);
            _weaponAccentLine.color = spec.AccentColor;
            _weaponTierText.text = spec.TierTag;
            _weaponTierText.color = spec.AccentColor;
            _weaponNameText.text = spec.DisplayName;

            int cur = _pistol != null ? _pistol.CurrentAmmo : 0;
            int max = _pistol != null ? _pistol.MaxAmmo : 12;
            bool low = cur <= Mathf.Max(2, max / 4);
            Color ammoCol = (_pistol != null && _pistol.IsReloading) ? U.AccentAmber : (low ? U.AccentCoral : U.TextPrimary);

            _ammoNumText.text = cur.ToString();
            _ammoNumText.color = ammoCol;
            _ammoBarFill.fillAmount = max > 0 ? (float)cur / max : 0f;
            _ammoBarFill.color = low ? U.AccentCoral : spec.AccentColor;

            bool hasDual = _pistol != null && _pistol.CarriedCount >= 2;
            _dualSlotRow.SetActive(hasDual);
            if (hasDual)
            {
                for (int s = 0; s < 2; s++)
                {
                    WeaponSpec ss = CyberPistol.GetSpec(_pistol.GetSlotWeapon(s));
                    bool active = s == _pistol.ActiveSlotIndex;
                    _slotBgs[s].color = active ? new Color(0.08f, 0.11f, 0.16f, 0.88f) : new Color(0.03f, 0.04f, 0.07f, 0.55f);
                    _slotLines[s].color = active ? ss.AccentColor : new Color(1f, 1f, 1f, 0.08f);
                    _slotTexts[s].text = $"0{s + 1}  {ss.DisplayName}";
                    _slotTexts[s].color = active ? U.TextPrimary : U.TextDim;
                }
            }

            string mid = hasDual ? "滚轮 切枪" : $"{CyberSettings.FormatKey(CyberSettings.ReloadKey)} 换弹";
            _weaponHintsText.text = $"{CyberSettings.FormatKey(CyberSettings.AimKey)} 瞄准  ·  {mid}  ·  ESC 设置";
        }

        private void UpdateBossBar()
        {
            var boss = _room.ActiveBoss;
            bool active = boss != null;
            _bossBarRoot.SetActive(active);
            if (!active) return;

            _bossTitleText.text = boss.BossTitle;
            _bossPhase2Tag.SetActive(boss.IsPhase2);
            _bossShieldText.text = boss.IsShieldRegenerating ? "回盾中..." : $"SHIELD {boss.CurrentBossShield} / {boss.maxShield}";
            _bossShieldFill.fillAmount = boss.ShieldNormalized;
            _bossHpFill.fillAmount = boss.HpNormalized;
            _bossHpFill.color = boss.IsPhase2 ? U.AccentCoral : new Color(0.92f, 0.24f, 0.30f, 1f);
            _bossSubText.text = $"HP {boss.CurrentBossHp} / {boss.maxHp}   ·   弱点：胸口能量核 / 战盔头部";
        }

        private void UpdateCrosshair()
        {
            WeaponSpec spec = _pistol != null ? _pistol.ActiveSpec : CyberPistol.GetSpec(WeaponKind.Pistol);
            float ads = _pistol != null ? _pistol.AdsBlend : 0f;
            bool reloading = _pistol != null && _pistol.IsReloading;

            // 全息 ADS 光弧
            if (ads > 0.02f)
            {
                float targetSize = spec.Kind == WeaponKind.RailSniper ? 240f : 190f;
                float size = Mathf.Lerp(targetSize + 44f, targetSize, ads);
                _adsRingRt.sizeDelta = new Vector2(size, size);
                _adsRingImg.color = new Color(spec.AccentColor.r, spec.AccentColor.g, spec.AccentColor.b, ads * 0.72f);
            }
            else
            {
                _adsRingImg.color = Color.clear;
            }

            // 极简高对比准星（纯白主色 + 黑色描边，瓦洛兰特同款清爽准星）
            Color chCol = reloading ? U.AccentAmber : new Color(1f, 1f, 1f, Mathf.Lerp(0.94f, 0.75f, ads));
            float hipGap = spec.Kind == WeaponKind.PlasmaShotgun ? 18f : (spec.Kind == WeaponKind.PulseRifle ? 9f : 7f);
            float adsGap = spec.Kind == WeaponKind.PlasmaShotgun ? 10f : 5f;
            float gap = reloading ? 13f : Mathf.Lerp(hipGap, adsGap, ads);
            float len = Mathf.Lerp(9f, 6.5f, ads);
            float thick = 2f;

            _chLeft.anchoredPosition = new Vector2(-(gap + len * 0.5f), 0f); _chLeft.sizeDelta = new Vector2(len, thick);
            _chRight.anchoredPosition = new Vector2(gap + len * 0.5f, 0f); _chRight.sizeDelta = new Vector2(len, thick);
            _chTop.anchoredPosition = new Vector2(0f, gap + len * 0.5f); _chTop.sizeDelta = new Vector2(thick, len);
            _chBot.anchoredPosition = new Vector2(0f, -(gap + len * 0.5f)); _chBot.sizeDelta = new Vector2(thick, len);
            _chLeftImg.color = _chRightImg.color = _chTopImg.color = _chBotImg.color = chCol;
            _chDotImg.color = ads > 0.5f ? spec.AccentColor : Color.white;

            // 命中/暴击/击杀确认 X 刻度
            Color hitCol = Color.clear;
            if (_killMarkerAlpha > 0.01f) hitCol = new Color(U.AccentCoral.r, U.AccentCoral.g, U.AccentCoral.b, _killMarkerAlpha);
            else if (_pistol != null && _pistol.CritMarkerAlpha > 0.01f) hitCol = new Color(U.AccentAmber.r, U.AccentAmber.g, U.AccentAmber.b, _pistol.CritMarkerAlpha);
            else if (_pistol != null && _pistol.HitMarkerAlpha > 0.01f) hitCol = new Color(1f, 1f, 1f, _pistol.HitMarkerAlpha * 0.9f);
            for (int i = 0; i < 4; i++) _hitTicks[i].color = hitCol;

            // 轨道炮无字极简蓄力细条
            bool charging = _pistol != null && _pistol.IsChargingRail;
            _railBarRoot.SetActive(charging);
            if (charging)
            {
                int stage = _pistol.RailChargeStage;
                _railBarFill.fillAmount = _pistol.RailChargeNormalized;
                _railBarFill.color = stage >= 2
                    ? Color.Lerp(U.AccentAmber, Color.white, 0.5f + 0.5f * Mathf.Sin(Time.time * 24f))
                    : (stage == 1 ? U.AccentAmber : U.AccentTeal);
            }

            // 换弹细条
            _reloadBarRoot.SetActive(reloading);
            if (reloading) _reloadBarFill.fillAmount = _pistol.ReloadProgress;
        }

        private void HideWorldMarkers()
        {
            for (int i = 0; i < _enemyBars.Count; i++) _enemyBars[i].Root.SetActive(false);
            for (int i = 0; i < _edgeChevrons.Count; i++) _edgeChevrons[i].Root.SetActive(false);
        }

        private void UpdateEnemyMarkers()
        {
            Camera cam = _player.PlayerCamera;
            if (!CyberSettings.ShowEnemyMarkers || cam == null || _room.AliveEnemies == null)
            {
                HideWorldMarkers();
                return;
            }

            float cw = _canvasRt.rect.width;
            float ch = _canvasRt.rect.height;
            int barIdx = 0;
            int chevIdx = 0;

            for (int i = 0; i < _room.AliveEnemies.Count; i++)
            {
                EnemyBase enemy = _room.AliveEnemies[i];
                if (enemy == null) continue;
                bool isBoss = enemy is CyberBoss;

                Vector3 sp = cam.WorldToScreenPoint(enemy.HealthBarWorldPos);
                float nx = sp.x / Screen.width;
                float ny = sp.y / Screen.height;
                bool onScreen = sp.z > 0f && nx > 0.04f && nx < 0.96f && ny > 0.05f && ny < 0.95f;

                if (onScreen)
                {
                    // 仅在普通敌人受伤后显示极简 4px 血条（画面零冗余杂物！）
                    if (!isBoss && enemy.IsDamaged && barIdx < _enemyBars.Count)
                    {
                        var b = _enemyBars[barIdx++];
                        b.Root.SetActive(true);
                        b.Rect.anchoredPosition = new Vector2((nx - 0.5f) * cw, (ny - 0.5f) * ch + 12f);
                        b.Fill.fillAmount = enemy.HealthNormalized;
                        b.Fill.color = U.AccentCoral;
                    }
                }
                else if (chevIdx < _edgeChevrons.Count)
                {
                    // 屏幕外敌人仅用极简低饱和小箭头指示方位，无丑陋矩形贴纸！
                    Vector3 localDir = _player.transform.InverseTransformPoint(enemy.transform.position);
                    Vector2 dir2D = new Vector2(localDir.x, localDir.z).normalized;
                    if (dir2D.sqrMagnitude < 0.001f) dir2D = Vector2.down;

                    float rx = cw * 0.44f;
                    float ry = ch * 0.42f;
                    float sc = Mathf.Min(
                        Mathf.Abs(dir2D.x) > 0.001f ? rx / Mathf.Abs(dir2D.x) : 9999f,
                        Mathf.Abs(dir2D.y) > 0.001f ? ry / Mathf.Abs(dir2D.y) : 9999f);

                    var c = _edgeChevrons[chevIdx++];
                    c.Root.SetActive(true);
                    c.Rect.anchoredPosition = new Vector2(dir2D.x * sc, dir2D.y * sc);
                    float ang = Mathf.Atan2(dir2D.y, dir2D.x) * Mathf.Rad2Deg - 90f;
                    c.Rect.localRotation = Quaternion.Euler(0, 0, ang);
                    c.Img.color = isBoss ? new Color(U.AccentAmber.r, U.AccentAmber.g, U.AccentAmber.b, 0.85f)
                                         : new Color(U.AccentCoral.r, U.AccentCoral.g, U.AccentCoral.b, 0.46f);
                }
            }

            for (int i = barIdx; i < _enemyBars.Count; i++) _enemyBars[i].Root.SetActive(false);
            for (int i = chevIdx; i < _edgeChevrons.Count; i++) _edgeChevrons[i].Root.SetActive(false);
        }

        private void UpdateDamagePopups()
        {
            Camera cam = _player.PlayerCamera;
            if (cam == null) return;
            float cw = _canvasRt.rect.width;
            float ch = _canvasRt.rect.height;

            for (int i = 0; i < _popupPool.Count; i++)
            {
                var p = _popupPool[i];
                if (!p.Active) continue;

                p.TimeLeft -= Time.deltaTime;
                p.WorldPos += Vector3.up * (1.25f * Time.deltaTime);
                if (p.TimeLeft <= 0f)
                {
                    p.Active = false;
                    p.Label.gameObject.SetActive(false);
                    continue;
                }

                Vector3 sp = cam.WorldToScreenPoint(p.WorldPos);
                if (sp.z <= 0f)
                {
                    p.Label.enabled = false;
                    continue;
                }

                p.Label.enabled = true;
                float a = Mathf.Clamp01(p.TimeLeft / p.MaxTime);
                p.Label.color = new Color(p.BaseColor.r, p.BaseColor.g, p.BaseColor.b, a);
                p.Rect.anchoredPosition = new Vector2((sp.x / Screen.width - 0.5f) * cw, (sp.y / Screen.height - 0.5f) * ch);
            }
        }

        private void UpdateInteractAndToast()
        {
            bool nearChest = _room.IsNearChest;
            _interactPromptRoot.SetActive(nearChest);
            if (nearChest)
            {
                string key = CyberSettings.FormatKey(CyberSettings.InteractKey);
                _interactPromptText.text = _room.IsChestOpened
                    ? $"按  [{key}]  重开军械箱 · 更换 T2 武器"
                    : $"按  [{key}]  开启军械箱 · T2 武器三选一";
            }

            if (_room.RifleBannerTimer > 0f && !string.IsNullOrEmpty(_room.LastPickedWeaponName))
            {
                _toastRoot.SetActive(true);
                Color ac = _pistol.ActiveSpec.AccentColor;
                _toastAccentLine.color = ac;
                _toastTitleText.color = ac;
                _toastTitleText.text = $"已装备  ·  {_room.LastPickedWeaponName} [T2]";
                _toastSubText.text = "滚轮随时切换武器 · 穿过北侧观景走廊进入 2 号琥珀冷却甲板";
            }
            else if (_room.Stage == ArenaStage.SecondCorridorUnlocked)
            {
                _toastRoot.SetActive(true);
                _toastAccentLine.color = U.AccentAmber;
                _toastTitleText.color = U.AccentAmber;
                _toastTitleText.text = "DECK 2 CLEARED  //  护盾与生命已补满";
                _toastSubText.text = "穿过北侧气密门进入核心反应堆厅，迎战 AEGIS-09！";
            }
            else if (_room.Stage == ArenaStage.CorridorUnlocked && !_room.IsChestOpened)
            {
                _toastRoot.SetActive(true);
                _toastAccentLine.color = U.AccentMint;
                _toastTitleText.color = U.AccentMint;
                _toastTitleText.text = "ROOM 1 CLEARED  //  北侧气密门已解锁";
                _toastSubText.text = "前往大厅中央开启军械补给箱，领取 T2 高阶武器后前往 2 号冷却甲板";
            }
            else
            {
                _toastRoot.SetActive(false);
            }
        }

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
