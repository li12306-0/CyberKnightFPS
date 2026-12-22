using UnityEngine;

namespace CyberKnight
{
    public enum QualityPreset
    {
        Low = 0,      // 极速：最高帧率（900p上限 / 无阴影 / 无后处理 / 关法线）
        Medium = 1,   // 流畅：默认推荐（1080p上限 / 轻量阴影 / 无后处理 / 高帧稳态）
        High = 2,     // 高清：原生分辨率 / 2x MSAA / 柔阴影 / 轻量赛博辉光与色调
        Ultra = 3     // 极致：原生分辨率 / 4x MSAA / 高精度阴影 / 完整辉光与全场景点光
    }

    /// <summary>
    /// 全局持久化设置与快捷键配置中心（自动保存在 PlayerPrefs）：
    /// 支持总音量/音效/音乐、鼠标灵敏度、瞄准灵敏度倍率、基础 FOV、防晕 3D 舒适模式、
    /// 四档实时画质等级（极速/流畅/高清/极致）、VSync 与全部操作快捷键。
    /// </summary>
    public static class CyberSettings
    {
        private static bool _loaded;

        // 音量设置 (0..1)
        public static float MasterVolume = 1.0f;
        public static float SfxVolume = 1.0f;
        public static float BgmVolume = 0.8f;

        // 视角与防晕 3D 舒适设置（垂直 60° ≈ 横屏 90° 黄金无畸变视野）
        public static float MouseSensitivity = 1.3f;
        public static float AdsSensitivityMultiplier = 0.55f;
        public static float BaseFov = 60f;
        public static bool InvertMouseY = false;
        public static bool ShowEnemyMarkers = true;
        public static bool AntiMotionSickness = true;

        // 画质与帧率设置（默认关闭 VSync 避免 60Hz 屏掉帧锁死 30 FPS；默认「流畅」档确保高帧丝滑）
        public static bool VSyncEnabled = false;
        public static QualityPreset QualityLevel = QualityPreset.Medium;
        public static float EnvironmentBrightness = 1.15f; // 0.60 .. 1.80 实时环境亮度调节
        public static float RenderScale = 1.00f;           // 0.60 .. 1.00 3D动态渲染精度（UI永远100%原生清晰）
        public static bool ShowFps = true;

        // 快捷键设置（默认：右键瞄准、Ctrl 滑铲、Shift 快跑；支持设为同一键实现长按跑/双按滑铲）
        public static KeyCode SprintKey = KeyCode.LeftShift;
        public static KeyCode SlideKey = KeyCode.LeftControl;
        public static KeyCode AimKey = KeyCode.Mouse1;
        public static KeyCode ReloadKey = KeyCode.R;
        public static KeyCode InteractKey = KeyCode.E;
        public static KeyCode JumpKey = KeyCode.Space;
        public static KeyCode MuteBgmKey = KeyCode.M;
        public static KeyCode RestartKey = KeyCode.F5;

        public static bool IsSprintSlideSharedKey => SprintKey == SlideKey;

        public static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;

            MasterVolume = PlayerPrefs.GetFloat("CK_MasterVol", 1.0f);
            SfxVolume = PlayerPrefs.GetFloat("CK_SfxVol", 1.0f);
            BgmVolume = PlayerPrefs.GetFloat("CK_BgmVol", 0.8f);

            MouseSensitivity = PlayerPrefs.GetFloat("CK_MouseSens_v2", 1.3f);
            AdsSensitivityMultiplier = PlayerPrefs.GetFloat("CK_AdsSensMult", 0.55f);
            BaseFov = PlayerPrefs.GetFloat("CK_BaseFov_v2", 60f);
            InvertMouseY = PlayerPrefs.GetInt("CK_InvertY", 0) == 1;
            ShowEnemyMarkers = PlayerPrefs.GetInt("CK_ShowMarkers", 1) == 1;
            AntiMotionSickness = PlayerPrefs.GetInt("CK_AntiMotionSickness", 1) == 1;
            VSyncEnabled = PlayerPrefs.GetInt("CK_VSync_v2", 0) == 1;
            QualityLevel = (QualityPreset)Mathf.Clamp(PlayerPrefs.GetInt("CK_QualityLevel", (int)QualityPreset.Medium), 0, 3);
            EnvironmentBrightness = Mathf.Clamp(PlayerPrefs.GetFloat("CK_EnvBrightness", 1.15f), 0.60f, 1.80f);
            RenderScale = Mathf.Clamp(PlayerPrefs.GetFloat("CK_RenderScale", 1.00f), 0.60f, 1.00f);
            ShowFps = PlayerPrefs.GetInt("CK_ShowFps", 1) == 1;

            SprintKey = (KeyCode)PlayerPrefs.GetInt("CK_Key_Sprint", (int)KeyCode.LeftShift);
            SlideKey = (KeyCode)PlayerPrefs.GetInt("CK_Key_Slide", (int)KeyCode.LeftControl);
            AimKey = (KeyCode)PlayerPrefs.GetInt("CK_Key_Aim", (int)KeyCode.Mouse1);
            ReloadKey = (KeyCode)PlayerPrefs.GetInt("CK_Key_Reload", (int)KeyCode.R);
            InteractKey = (KeyCode)PlayerPrefs.GetInt("CK_Key_Interact", (int)KeyCode.E);
            JumpKey = (KeyCode)PlayerPrefs.GetInt("CK_Key_Jump", (int)KeyCode.Space);
            MuteBgmKey = (KeyCode)PlayerPrefs.GetInt("CK_Key_MuteBgm", (int)KeyCode.M);
            RestartKey = (KeyCode)PlayerPrefs.GetInt("CK_Key_Restart", (int)KeyCode.F5);

            AudioListener.volume = MasterVolume;
            ApplyQualityPreset();
        }

        public static void Save()
        {
            AudioListener.volume = MasterVolume;
            ApplyQualityPreset();

            PlayerPrefs.SetFloat("CK_MasterVol", MasterVolume);
            PlayerPrefs.SetFloat("CK_SfxVol", SfxVolume);
            PlayerPrefs.SetFloat("CK_BgmVol", BgmVolume);

            PlayerPrefs.SetFloat("CK_MouseSens_v2", MouseSensitivity);
            PlayerPrefs.SetFloat("CK_AdsSensMult", AdsSensitivityMultiplier);
            PlayerPrefs.SetFloat("CK_BaseFov_v2", BaseFov);
            PlayerPrefs.SetInt("CK_InvertY", InvertMouseY ? 1 : 0);
            PlayerPrefs.SetInt("CK_ShowMarkers", ShowEnemyMarkers ? 1 : 0);
            PlayerPrefs.SetInt("CK_AntiMotionSickness", AntiMotionSickness ? 1 : 0);
            PlayerPrefs.SetInt("CK_VSync_v2", VSyncEnabled ? 1 : 0);
            PlayerPrefs.SetInt("CK_QualityLevel", (int)QualityLevel);
            PlayerPrefs.SetFloat("CK_EnvBrightness", EnvironmentBrightness);
            PlayerPrefs.SetFloat("CK_RenderScale", RenderScale);
            PlayerPrefs.SetInt("CK_ShowFps", ShowFps ? 1 : 0);

            PlayerPrefs.SetInt("CK_Key_Sprint", (int)SprintKey);
            PlayerPrefs.SetInt("CK_Key_Slide", (int)SlideKey);
            PlayerPrefs.SetInt("CK_Key_Aim", (int)AimKey);
            PlayerPrefs.SetInt("CK_Key_Reload", (int)ReloadKey);
            PlayerPrefs.SetInt("CK_Key_Interact", (int)InteractKey);
            PlayerPrefs.SetInt("CK_Key_Jump", (int)JumpKey);
            PlayerPrefs.SetInt("CK_Key_MuteBgm", (int)MuteBgmKey);
            PlayerPrefs.SetInt("CK_Key_Restart", (int)RestartKey);
            PlayerPrefs.Save();
        }

        public static void ApplyQualityPreset()
        {
            QualitySettings.vSyncCount = VSyncEnabled ? 1 : 0;
            // 取消软件帧率上限，避免 144Hz 屏幕在 DWM 下与软件限帧产生半频锁死（如固定 72 FPS）
            Application.targetFrameRate = -1;
            QualitySettings.maxQueuedFrames = 1;
            QualitySettings.globalTextureMipmapLimit = 0;

            switch (QualityLevel)
            {
                case QualityPreset.Low:
                    // 极速档：无实时阴影与 ACES 压暗，因此自动下调室内直射/环境光倍率，让亮度与高画质严格一致；同时关闭点光像素通道与后处理冲刺满帧！
                    QualitySettings.antiAliasing = 0;
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
                    QualitySettings.shadows = ShadowQuality.Disable;
                    QualitySettings.shadowCascades = 0;
                    QualitySettings.shadowDistance = 0f;
                    QualitySettings.pixelLightCount = 0;
                    CyberMaterials.SetNormalMapsEnabled(false);
                    RoomManager.SetArenaLightsEnabled(false);
                    GameBootstrap.ApplyDirectionalLightQuality(LightShadows.None, 0.62f, 0.42f, 0.84f);
                    GameBootstrap.ApplyResolutionCap(0);
                    break;

                case QualityPreset.Medium:
                    // 流畅档（默认推荐）：开启法线与轻量辉光，关闭实时阴影与点光像素通道；通过精准环境光+曝光补偿与其余三档严格对齐亮度！
                    QualitySettings.antiAliasing = 0;
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
                    QualitySettings.shadows = ShadowQuality.Disable;
                    QualitySettings.shadowCascades = 0;
                    QualitySettings.shadowDistance = 0f;
                    QualitySettings.pixelLightCount = 1;
                    CyberMaterials.SetNormalMapsEnabled(true);
                    RoomManager.SetArenaLightsEnabled(false);
                    GameBootstrap.ApplyDirectionalLightQuality(LightShadows.None, 0.96f, 0.42f, 1.08f);
                    GameBootstrap.ApplyResolutionCap(0);
                    break;

                case QualityPreset.High:
                    // 高清档：2x MSAA + 单级联硬阴影（柔化阴影强度 0.42 + 提升环境补光，避免室内因顶棚/墙体阴影变暗！）
                    QualitySettings.antiAliasing = 2;
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
                    QualitySettings.shadows = ShadowQuality.HardOnly;
                    QualitySettings.shadowResolution = ShadowResolution.Medium;
                    QualitySettings.shadowCascades = 0;
                    QualitySettings.shadowDistance = 42f;
                    QualitySettings.pixelLightCount = 2;
                    CyberMaterials.SetNormalMapsEnabled(true);
                    RoomManager.SetArenaLightsEnabled(true);
                    GameBootstrap.ApplyDirectionalLightQuality(LightShadows.Hard, 1.10f, 0.42f, 1.12f);
                    GameBootstrap.ApplyResolutionCap(0);
                    break;

                case QualityPreset.Ultra:
                    // 极致档：4x MSAA + 双级联柔阴影 + 柔和接触阴影 AO（亮度与极速/流畅/高清严格对齐！）
                    QualitySettings.antiAliasing = 4;
                    QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
                    QualitySettings.shadows = ShadowQuality.All;
                    QualitySettings.shadowResolution = ShadowResolution.High;
                    QualitySettings.shadowCascades = 2;
                    QualitySettings.shadowDistance = 72f;
                    QualitySettings.pixelLightCount = 4;
                    CyberMaterials.SetNormalMapsEnabled(true);
                    RoomManager.SetArenaLightsEnabled(true);
                    GameBootstrap.ApplyDirectionalLightQuality(LightShadows.Soft, 1.12f, 0.45f, 1.12f);
                    GameBootstrap.ApplyResolutionCap(0);
                    break;
            }

            CyberPostProcessing.ApplyQuality(QualityLevel);
            ApplyBrightnessNow();
            CyberRenderScale.Refresh();
            // 严禁按画质隐藏场景物体，确保四档画质看到的建筑与物件 100% 一致！
            RoomManager.SetDetailPropsEnabled(true);
        }

        public static void ApplyBrightnessNow()
        {
            EnvironmentBrightness = Mathf.Clamp(EnvironmentBrightness, 0.60f, 1.80f);
            GameBootstrap.ApplyEnvironmentBrightness(EnvironmentBrightness);
            CyberPostProcessing.ApplyBrightness(EnvironmentBrightness);
        }

        public static string GetQualitySummary(QualityPreset level)
        {
            switch (level)
            {
                case QualityPreset.Low: return "原生清晰分辨率 · 轻量化低模 · 零阴影零后处理极速满帧";
                case QualityPreset.Medium: return "原生清晰分辨率 · 轻量化低模 · 保留赛博辉光兼顾高帧";
                case QualityPreset.High: return "原生分辨率 · 2x抗锯齿 · 单级联阴影 · 高效MSAO遮蔽";
                case QualityPreset.Ultra: return "原生分辨率 · 4x抗锯齿 · 双级联柔阴影 · 满配光效";
                default: return "";
            }
        }

        public static void ResetDefaults()
        {
            MasterVolume = 1.0f;
            SfxVolume = 1.0f;
            BgmVolume = 0.8f;

            MouseSensitivity = 1.3f;
            AdsSensitivityMultiplier = 0.55f;
            BaseFov = 60f;
            InvertMouseY = false;
            ShowEnemyMarkers = true;
            AntiMotionSickness = true;
            VSyncEnabled = false;
            QualityLevel = QualityPreset.Medium;
            EnvironmentBrightness = 1.15f;
            RenderScale = 1.00f;
            ShowFps = true;

            SprintKey = KeyCode.LeftShift;
            SlideKey = KeyCode.LeftControl;
            AimKey = KeyCode.Mouse1;
            ReloadKey = KeyCode.R;
            InteractKey = KeyCode.E;
            JumpKey = KeyCode.Space;
            MuteBgmKey = KeyCode.M;
            RestartKey = KeyCode.F5;

            Save();
        }

        public static string FormatKey(KeyCode key)
        {
            switch (key)
            {
                case KeyCode.Mouse0: return "鼠标左键";
                case KeyCode.Mouse1: return "鼠标右键";
                case KeyCode.Mouse2: return "鼠标中键";
                case KeyCode.Mouse3: return "鼠标侧键1";
                case KeyCode.Mouse4: return "鼠标侧键2";
                case KeyCode.LeftShift: return "L-Shift";
                case KeyCode.RightShift: return "R-Shift";
                case KeyCode.LeftControl: return "L-Ctrl";
                case KeyCode.RightControl: return "R-Ctrl";
                case KeyCode.LeftAlt: return "L-Alt";
                case KeyCode.Space: return "Space";
                default: return key.ToString();
            }
        }
    }
}
