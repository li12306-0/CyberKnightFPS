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
    public partial class CyberHUD : MonoBehaviour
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
            public Image ShieldFill;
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

        // 4. 四分页设置/暂停面板
        private GameObject _settingsRoot;
        private Image _settingsBackdrop;
        private Text _settingsHeaderTitle;
        private Text _settingsHeaderHint;
        private readonly GameObject[] _tabPages = new GameObject[4];
        private readonly Image[] _tabBtnBgs = new Image[4];
        private readonly Image[] _tabBtnStrips = new Image[4];
        private readonly Text[] _tabBtnLabels = new Text[4];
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
            if (_armoryPreview != null) Destroy(_armoryPreview.gameObject);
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
                brt.sizeDelta = new Vector2(60f, 7f);
                var bg = U.CreatePanel("Bg", brt, new Color(0.02f, 0.03f, 0.05f, 0.72f));
                bg.rectTransform.anchorMin = Vector2.zero; bg.rectTransform.anchorMax = Vector2.one; bg.rectTransform.sizeDelta = Vector2.zero;
                // 下层青色细条：护盾值（仅带盾敌人显示），上层珊瑚色：生命值
                var shieldFill = U.CreatePanel("ShieldFill", brt, U.AccentTeal);
                var srt = shieldFill.rectTransform;
                srt.anchorMin = new Vector2(0f, 0f); srt.anchorMax = new Vector2(1f, 0.34f);
                srt.offsetMin = Vector2.zero; srt.offsetMax = Vector2.zero;
                shieldFill.type = Image.Type.Filled; shieldFill.fillMethod = Image.FillMethod.Horizontal;
                shieldFill.fillAmount = 0f;
                var fill = U.CreatePanel("Fill", brt, U.AccentCoral);
                var frt = fill.rectTransform;
                frt.anchorMin = new Vector2(0f, 0.42f); frt.anchorMax = new Vector2(1f, 1f);
                frt.offsetMin = Vector2.zero; frt.offsetMax = Vector2.zero;
                fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Horizontal;
                barGo.SetActive(false);
                _enemyBars.Add(new EnemyBarWidget { Root = barGo, Rect = brt, Fill = fill, ShieldFill = shieldFill });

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
                if (CyberSettings.ShowFps)
                {
                    _fpsRefreshTimer -= Time.unscaledDeltaTime;
                    if (_fpsRefreshTimer <= 0f)
                    {
                        _fpsRefreshTimer = 0.25f;
                        SetTextIfChanged(_fpsText, $"{Mathf.Clamp(Mathf.RoundToInt(_fpsSmooth), 1, 999)} FPS");
                    }
                }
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
                _armoryDirty = true;
                if (_pistol != null) _armorySelectedSlot = Mathf.Clamp(_pistol.ActiveSlotIndex, 0, 1);
            }
            _wasSettingsOpen = showSettings;

            // 武器档案页的 3D 预览：页面隐藏时关闭预览相机，只在本页显示时渲染
            UpdateArmoryPreview(showSettings && _settingsTab == 3);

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

        private float _fpsRefreshTimer;
        private int _lastDisplayedHp = -1;
        private int _lastDisplayedShield = -1;
        private int _lastDisplayedAmmo = -1;
        private WeaponKind _lastAmmoWeapon = (WeaponKind)(-1);
        private string _lastSlideLabel;
        private string _lastSlideState;
        private string _lastHintsText;

        private static void SetTextIfChanged(Text t, string value)
        {
            if (t != null && t.text != value) t.text = value;
        }

        private void UpdateStatusCluster()
        {
            int curHp = _health.CurrentHp;
            if (curHp != _lastDisplayedHp)
            {
                _lastDisplayedHp = curHp;
                _hpNumText.text = curHp.ToString();
                _hpNumText.color = curHp <= 2 ? U.AccentCoral : U.TextPrimary;
                for (int i = 0; i < _hpSegs.Count; i++)
                    _hpSegs[i].color = i < curHp ? U.AccentCoral : new Color(1f, 1f, 1f, 0.10f);
            }

            int curSh = _health.CurrentShield;
            if (curSh != _lastDisplayedShield)
            {
                _lastDisplayedShield = curSh;
                _shieldNumText.text = curSh.ToString();
                for (int i = 0; i < _shieldSegs.Count; i++)
                    _shieldSegs[i].color = i < curSh ? U.AccentTeal : new Color(1f, 1f, 1f, 0.10f);
            }

            string slideKey = CyberSettings.IsSprintSlideSharedKey
                ? $"双击 {CyberSettings.FormatKey(CyberSettings.SlideKey)}"
                : CyberSettings.FormatKey(CyberSettings.SlideKey);
            bool ready = !_player.IsSliding && _player.SlideCooldownRemaining <= 0f;
            Color sc = _player.IsSliding ? U.AccentTeal : (ready ? U.AccentMint : U.AccentAmber);

            string sLabel = $"DASH · {slideKey}";
            if (sLabel != _lastSlideLabel) { _lastSlideLabel = sLabel; _slideLabelText.text = sLabel; }
            string sState = _player.IsSliding ? "INVULN" : (ready ? "READY" : $"{_player.SlideCooldownRemaining:F1}s");
            if (sState != _lastSlideState) { _lastSlideState = sState; _slideStateText.text = sState; }
            _slideStateText.color = sc;
            _slideBarFill.fillAmount = _player.SlideCooldownNormalized;
            _slideBarFill.color = sc;

            _bossInterferePill.SetActive(_health.IsShieldInterfered);
        }

        private void UpdateWeaponCluster()
        {
            WeaponSpec spec = _pistol != null ? _pistol.ActiveSpec : CyberPistol.GetSpec(WeaponKind.Pistol);
            _weaponAccentLine.color = spec.AccentColor;
            SetTextIfChanged(_weaponTierText, spec.TierTag);
            _weaponTierText.color = spec.AccentColor;
            SetTextIfChanged(_weaponNameText, spec.DisplayName);

            int cur = _pistol != null ? _pistol.CurrentAmmo : 0;
            int max = _pistol != null ? _pistol.MaxAmmo : 12;
            bool low = cur <= Mathf.Max(2, max / 4);
            Color ammoCol = (_pistol != null && _pistol.IsReloading) ? U.AccentAmber : (low ? U.AccentCoral : U.TextPrimary);

            WeaponKind activeWeapon = _pistol != null ? _pistol.ActiveWeapon : WeaponKind.Pistol;
            bool vulcan = _pistol != null && _pistol.IsVulcanMode;
            if (vulcan)
            {
                int heatPct = Mathf.RoundToInt(_pistol.VulcanHeatNormalized * 100f);
                SetTextIfChanged(_ammoNumText, _pistol.IsVulcanOverheated ? "VENT" : $"{heatPct}%");
                _ammoNumText.color = _pistol.IsVulcanOverheated || heatPct >= 75 ? U.AccentCoral : U.AccentAmber;
                _ammoBarFill.fillAmount = _pistol.VulcanHeatNormalized;
                _ammoBarFill.color = _pistol.IsVulcanOverheated ? U.AccentCoral : U.AccentAmber;
                // 热量显示不是弹药数字：清掉弹药缓存，切回普通武器时强制重新写入子弹数
                _lastDisplayedAmmo = -1;
                _lastAmmoWeapon = activeWeapon;
            }
            else
            {
                if (cur != _lastDisplayedAmmo || activeWeapon != _lastAmmoWeapon)
                {
                    _lastDisplayedAmmo = cur;
                    _lastAmmoWeapon = activeWeapon;
                    _ammoNumText.text = cur.ToString();
                }
                _ammoNumText.color = ammoCol;
                _ammoBarFill.fillAmount = max > 0 ? (float)cur / max : 0f;
                _ammoBarFill.color = low ? U.AccentCoral : spec.AccentColor;
            }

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
                    SetTextIfChanged(_slotTexts[s], $"0{s + 1}  {ss.DisplayName}");
                    _slotTexts[s].color = active ? U.TextPrimary : U.TextDim;
                }
            }

            string coreStr = _pistol != null ? _pistol.GetActiveCoreSummary() : "";
            string mid = hasDual ? "滚轮 切枪" : $"{CyberSettings.FormatKey(CyberSettings.ReloadKey)} 换弹";
            string hints = string.IsNullOrEmpty(coreStr)
                ? $"{CyberSettings.FormatKey(CyberSettings.AimKey)} 瞄准  ·  {mid}  ·  ESC 设置"
                : $"核心: {coreStr}";
            if (hints != _lastHintsText) { _lastHintsText = hints; _weaponHintsText.text = hints; }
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

    }
}
