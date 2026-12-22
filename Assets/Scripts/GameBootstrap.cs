using UnityEngine;

namespace CyberKnight
{
    /// <summary>
    /// 场景一键引导器：
    /// 负责初始化四档画质预设、分辨率上限控制、清透三段式环境光、玩家与关卡系统。
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        private static bool _initialized;
        private static Light _dirLight;
        private static float _baseDirLightIntensity = 1.00f;
        private static float _qualityAmbientMult = 1.00f;
        private static readonly Color BaseAmbientSky = new Color(0.24f, 0.30f, 0.40f);
        private static readonly Color BaseAmbientEquator = new Color(0.16f, 0.20f, 0.27f);
        private static readonly Color BaseAmbientGround = new Color(0.08f, 0.10f, 0.14f);
        private static int _nativeW;
        private static int _nativeH;
        private static int _currentCapH = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoLaunchOnPlay()
        {
            _initialized = false;
            if (FindObjectOfType<GameBootstrap>() == null)
            {
                var bootObj = new GameObject("GameBootstrap");
                bootObj.AddComponent<GameBootstrap>();
            }
        }

        private void Start()
        {
            if (_initialized) return;
            _initialized = true;

            _nativeW = Display.main != null && Display.main.systemWidth > 0 ? Display.main.systemWidth : Screen.currentResolution.width;
            _nativeH = Display.main != null && Display.main.systemHeight > 0 ? Display.main.systemHeight : Screen.currentResolution.height;
            _currentCapH = -1;

            CyberSettings.EnsureLoaded();

            if (!Application.isEditor)
            {
                Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
                Screen.fullScreen = true;
            }

            foreach (var cam in FindObjectsOfType<Camera>())
            {
                cam.gameObject.SetActive(false);
            }

            CyberAudio.EnsureExists();
            SetupLightingAndAtmosphere();

            var playerObj = new GameObject("Player");
            playerObj.transform.position = new Vector3(0f, 0.2f, -19.5f);
            var controller = playerObj.AddComponent<PlayerController>();
            var health = playerObj.AddComponent<PlayerHealth>();
            var pistol = playerObj.AddComponent<CyberPistol>();
            pistol.Initialize(controller.PlayerCamera, health);

            var cat = SciFiAssetCatalog.Load();
            if (cat != null && cat.spaceSkybox != null)
            {
                RenderSettings.skybox = cat.spaceSkybox;
                controller.PlayerCamera.clearFlags = CameraClearFlags.Skybox;
            }
            controller.PlayerCamera.farClipPlane = 135f;

            CyberPostProcessing.AttachToCamera(controller.PlayerCamera);
            CyberRenderScale.AttachTo(controller.PlayerCamera);
            CyberJuice.AttachTo(controller);

            var roomObj = new GameObject("RoomManager");
            var roomManager = roomObj.AddComponent<RoomManager>();
            roomManager.Initialize(playerObj.transform, health, pistol, startInTitleScreen: true);

            var hudObj = new GameObject("CyberHUD");
            var hud = hudObj.AddComponent<CyberHUD>();
            hud.Initialize(controller, health, pistol, roomManager);

            // 全部系统就绪后统一应用当前画质等级（确保灯光、后处理、分辨率一步到位）
            CyberSettings.ApplyQualityPreset();
        }

        public static void ApplyDirectionalLightQuality(LightShadows shadowMode, float intensity, float shadowStrength = 0.45f, float ambientTierMult = 1.0f)
        {
            _baseDirLightIntensity = intensity;
            _qualityAmbientMult = ambientTierMult;
            if (_dirLight == null) return;
            _dirLight.shadows = shadowMode;
            _dirLight.shadowStrength = shadowStrength;
            _dirLight.intensity = intensity * Mathf.Lerp(0.72f, 1.35f, Mathf.InverseLerp(0.60f, 1.80f, CyberSettings.EnvironmentBrightness));
        }

        public static void ApplyEnvironmentBrightness(float brightness)
        {
            float b = Mathf.Clamp(brightness, 0.60f, 1.80f);
            float amb = b * _qualityAmbientMult;
            RenderSettings.ambientSkyColor = BaseAmbientSky * amb;
            RenderSettings.ambientEquatorColor = BaseAmbientEquator * amb;
            RenderSettings.ambientGroundColor = BaseAmbientGround * Mathf.Lerp(0.75f, 1.55f, Mathf.InverseLerp(0.60f, 1.80f, b)) * _qualityAmbientMult;
            RenderSettings.reflectionIntensity = Mathf.Clamp(0.88f * Mathf.Lerp(0.75f, 1.25f, Mathf.InverseLerp(0.60f, 1.80f, b)) * _qualityAmbientMult, 0.50f, 1.25f);
            if (_dirLight != null)
            {
                _dirLight.intensity = _baseDirLightIntensity * Mathf.Lerp(0.72f, 1.35f, Mathf.InverseLerp(0.60f, 1.80f, b));
            }
        }

        /// <summary>
        /// 在独立 EXE 中按画质等级智能限制最高渲染高度（保持屏幕原始比例，0 表示使用原生分辨率），
        /// 避免 2K/4K 笔记本集显在流畅/极速档承受 400 万+像素的无效填充负担。
        /// </summary>
        public static void ApplyResolutionCap(int maxHeight)
        {
            if (Application.isEditor || _nativeW <= 0 || _nativeH <= 0) return;
            if (_currentCapH == maxHeight) return;
            _currentCapH = maxHeight;

            int targetW = _nativeW;
            int targetH = _nativeH;

            if (maxHeight > 0 && _nativeH > maxHeight)
            {
                float ratio = (float)_nativeW / _nativeH;
                targetH = maxHeight;
                targetW = Mathf.RoundToInt(targetH * ratio);
                // 对齐偶数像素
                targetW = (targetW / 2) * 2;
            }

            if (Screen.width != targetW || Screen.height != targetH)
            {
                Screen.SetResolution(targetW, targetH, FullScreenMode.FullScreenWindow);
            }
        }

        private void SetupLightingAndAtmosphere()
        {
            // 轨道空间站硬核冷暖对比底光（暗部深蓝通透不死黑，高光金属锐利）
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.24f, 0.30f, 0.40f);
            RenderSettings.ambientEquatorColor = new Color(0.16f, 0.20f, 0.27f);
            RenderSettings.ambientGroundColor = new Color(0.08f, 0.10f, 0.14f);

            RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = CyberMaterials.StudioCubemap;
            RenderSettings.reflectionIntensity = 0.92f;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.038f, 0.052f, 0.082f);
            RenderSettings.fogDensity = 0.0085f;

            Light dirLight = null;
            foreach (var l in FindObjectsOfType<Light>())
            {
                if (l.type == LightType.Directional)
                {
                    dirLight = l;
                    break;
                }
            }

            if (dirLight == null)
            {
                var lightObj = new GameObject("CyberDirectionalLight");
                dirLight = lightObj.AddComponent<Light>();
                dirLight.type = LightType.Directional;
            }

            dirLight.color = new Color(0.80f, 0.90f, 1.00f);
            dirLight.intensity = 1.00f;
            dirLight.shadows = LightShadows.Hard;
            dirLight.shadowStrength = 0.65f;
            dirLight.shadowBias = 0.04f;
            dirLight.shadowNormalBias = 0.35f;
            dirLight.transform.rotation = Quaternion.Euler(48f, -36f, 0f);
            _dirLight = dirLight;
        }
    }
}
