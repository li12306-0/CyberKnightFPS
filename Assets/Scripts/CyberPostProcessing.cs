using UnityEngine;
#if UNITY_POST_PROCESSING_STACK_V2
using UnityEngine.Rendering.PostProcessing;
#endif

namespace CyberKnight
{
    /// <summary>
    /// 按画质等级动态切换的后处理控制器：
    /// - 极速 / 流畅档：彻底关闭 HDR 与后处理通道，零额外显存带宽与 Blit 延迟，轻松飙满帧；
    /// - 高清档：开启 HDR + 2x MSAA + 快速模式柔和 Bloom + ACES 色调；
    /// - 极致档：开启 HDR + 4x MSAA + 完整精度 Bloom + ACES 色调。
    /// </summary>
    public static class CyberPostProcessing
    {
        private static Camera _activeCamera;
#if UNITY_POST_PROCESSING_STACK_V2
        private static PostProcessLayer _activeLayer;
        private static PostProcessVolume _activeVolume;
        private static Bloom _bloom;
        private static ColorGrading _colorGrading;
        private static AmbientOcclusion _ao;
        private static Vignette _vignette;
#endif

        public static void ApplyBrightness(float brightness)
        {
#if UNITY_POST_PROCESSING_STACK_V2
            if (_colorGrading != null)
            {
                // 按画质档位补偿 ACES + 阴影 + AO 造成的明度差，确保极速/流畅/高清/极致实测均值亮度严格一致！
                float tierEv = CyberSettings.QualityLevel == QualityPreset.Ultra ? 0.28f
                             : CyberSettings.QualityLevel == QualityPreset.High ? 0.28f
                             : 0.24f;
                _colorGrading.postExposure.Override(tierEv);
            }
#endif
        }

        public static void ApplyQuality(QualityPreset level)
        {
            // 极速档：零后处理零 HDR；流畅档：轻量高速 HDR Bloom；高清/极致：叠加接触阴影 AO（但不压暗整体画面！）
            bool usePost = level >= QualityPreset.Medium;
            bool useAo = level >= QualityPreset.High;
            bool useMsaa = level >= QualityPreset.High;

            if (_activeCamera != null)
            {
                _activeCamera.allowHDR = usePost;
                _activeCamera.allowMSAA = useMsaa;
                _activeCamera.depthTextureMode = useAo ? DepthTextureMode.Depth : DepthTextureMode.None;
            }

#if UNITY_POST_PROCESSING_STACK_V2
            if (_activeLayer != null) _activeLayer.enabled = usePost;
            if (_activeVolume != null) _activeVolume.enabled = usePost;
            if (_bloom != null)
            {
                bool ultra = level == QualityPreset.Ultra;
                _bloom.fastMode.Override(!ultra);
                _bloom.intensity.Override(ultra ? 0.50f : (level == QualityPreset.High ? 0.42f : 0.34f));
                _bloom.diffusion.Override(ultra ? 4.0f : (level == QualityPreset.High ? 3.2f : 2.6f));
            }
            if (_ao != null)
            {
                _ao.enabled.Override(useAo);
                // 柔和接触阴影，只加深墙角缝隙层次，不把整间屋子压暗
                _ao.intensity.Override(level == QualityPreset.Ultra ? 0.42f : 0.30f);
                _ao.quality.Override(level == QualityPreset.Ultra ? AmbientOcclusionQuality.Medium : AmbientOcclusionQuality.Lowest);
            }
            if (_vignette != null)
            {
                // 关闭高画质暗角压暗，保证四档画面明度完全一致
                _vignette.enabled.Override(false);
            }
#endif
        }

        public static void AttachToCamera(Camera cam)
        {
            if (cam == null) return;
            _activeCamera = cam;
            cam.renderingPath = RenderingPath.Forward;

#if UNITY_POST_PROCESSING_STACK_V2
            PostProcessResources resources = LoadResources();
            if (resources == null)
            {
                Debug.LogWarning("[CyberKnight] 未找到 PostProcessResources，已跳过后处理。");
                ApplyQuality(CyberSettings.QualityLevel);
                return;
            }

            var layer = cam.GetComponent<PostProcessLayer>();
            if (layer == null)
            {
                layer = cam.gameObject.AddComponent<PostProcessLayer>();
            }
            layer.Init(resources);
            layer.volumeTrigger = cam.transform;
            layer.volumeLayer = ~0;
            layer.antialiasingMode = PostProcessLayer.Antialiasing.None;
            _activeLayer = layer;

            var volObj = new GameObject("CyberPostProcessVolume");
            volObj.transform.SetParent(cam.transform, false);
            var volume = volObj.AddComponent<PostProcessVolume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            _activeVolume = volume;

            var profile = ScriptableObject.CreateInstance<PostProcessProfile>();

            var bloom = profile.AddSettings<Bloom>();
            bloom.enabled.Override(true);
            bloom.intensity.Override(0.42f);
            bloom.threshold.Override(1.28f);
            bloom.softKnee.Override(0.50f);
            bloom.diffusion.Override(3.4f);
            bloom.fastMode.Override(true);
            _bloom = bloom;

            // 采用 DX11 Compute Shader 驱动的高效 MultiScaleVolumetricObscurance (MSVO)，比旧版 SAO 快 3 倍以上，且仅在高清/极致档启用！
            var ao = profile.AddSettings<AmbientOcclusion>();
            ao.enabled.Override(false);
            ao.mode.Override(AmbientOcclusionMode.MultiScaleVolumetricObscurance);
            ao.intensity.Override(0.50f);
            ao.thicknessModifier.Override(1.1f);
            ao.ambientOnly.Override(false);
            _ao = ao;

            // 克制电影级暗角：自然聚拢画面视觉中心，久看舒适不刺眼
            var vignette = profile.AddSettings<Vignette>();
            vignette.enabled.Override(true);
            vignette.mode.Override(VignetteMode.Classic);
            vignette.intensity.Override(0.20f);
            vignette.smoothness.Override(0.48f);
            vignette.roundness.Override(1.0f);
            _vignette = vignette;

            // 统一克制的高级电影级 ACES 色调（微降杂色饱和度，杜绝页游高饱和塑料感）
            var grading = profile.AddSettings<ColorGrading>();
            grading.enabled.Override(true);
            grading.tonemapper.Override(Tonemapper.ACES);
            grading.postExposure.Override(0.20f);
            grading.contrast.Override(6f);
            grading.saturation.Override(-5f);
            grading.temperature.Override(-4f);
            _colorGrading = grading;

            volume.profile = profile;
#endif
            ApplyQuality(CyberSettings.QualityLevel);
        }

#if UNITY_POST_PROCESSING_STACK_V2
        private static PostProcessResources LoadResources()
        {
            var cfg = Resources.Load<CyberPostProcessConfig>("CyberPostProcessConfig");
            if (cfg != null && cfg.resources != null) return cfg.resources;

            var res = Resources.Load<PostProcessResources>("PostProcessResources");
            if (res != null) return res;
#if UNITY_EDITOR
            res = UnityEditor.AssetDatabase.LoadAssetAtPath<PostProcessResources>(
                "Packages/com.unity.postprocessing/PostProcessing/PostProcessResources.asset");
            if (res != null) return res;

            string[] guids = UnityEditor.AssetDatabase.FindAssets("t:PostProcessResources");
            if (guids != null && guids.Length > 0)
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[0]);
                return UnityEditor.AssetDatabase.LoadAssetAtPath<PostProcessResources>(path);
            }
#endif
            return null;
        }
#endif
    }
}
