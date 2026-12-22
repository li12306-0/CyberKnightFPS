using UnityEngine;

namespace CyberKnight
{
    /// <summary>
    /// 武器档案页左侧的 3D 武器预览：
    /// 独立预览摄像机 + 透明 RenderTexture 渲染，自动缓慢旋转，也支持鼠标/触摸拖动旋转。
    /// 预览物体放在独立图层并远离主场景（Y=-300），主摄像机与主场景灯光完全不受干扰。
    /// </summary>
    public class CyberArmoryPreview : MonoBehaviour
    {
        private const int PreviewLayer = 30;
        private const float StageY = -300f;
        private const float TargetSize = 1.42f;

        private Camera _cam;
        private RenderTexture _rt;
        private Transform _pivot;
        private GameObject _model;
        private WeaponKind _kind = (WeaponKind)(-1);
        private float _yaw = 132f;
        private float _pitch = 10f;
        private bool _dragging;
        private bool _visible;

        public Texture Texture => _rt;
        public bool IsVisible => _visible;

        public static CyberArmoryPreview Create(Transform parent)
        {
            var go = new GameObject("CyberArmoryPreviewRig");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, StageY, 0f);
            var rig = go.AddComponent<CyberArmoryPreview>();
            rig.Setup();
            return rig;
        }

        private void Setup()
        {
            var pivotGo = new GameObject("WeaponPreviewPivot");
            _pivot = pivotGo.transform;
            _pivot.SetParent(transform, false);
            _pivot.localPosition = Vector3.zero;
            _pivot.localRotation = Quaternion.identity;
            _pivot.localScale = Vector3.one;

            var camGo = new GameObject("WeaponPreviewCamera");
            camGo.transform.SetParent(transform, false);
            camGo.transform.localPosition = new Vector3(0f, 0.02f, -3.4f);
            camGo.transform.localRotation = Quaternion.identity;
            camGo.layer = PreviewLayer;
            _cam = camGo.AddComponent<Camera>();
            _cam.clearFlags = CameraClearFlags.SolidColor;
            _cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            _cam.cullingMask = 1 << PreviewLayer;
            _cam.orthographic = false;
            _cam.fieldOfView = 28f;
            _cam.nearClipPlane = 0.05f;
            _cam.farClipPlane = 20f;
            _cam.allowHDR = false;
            _cam.allowMSAA = true;
            _cam.useOcclusionCulling = false;
            _cam.depth = 0f;

            _rt = new RenderTexture(1024, 736, 24, RenderTextureFormat.ARGB32)
            {
                name = "CyberArmoryPreviewRT",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                antiAliasing = 4,
                useMipMap = false,
                autoGenerateMips = false
            };
            _rt.Create();
            _cam.targetTexture = _rt;
            _cam.enabled = false;

            // 三点式冷暖棚拍灯：主光偏冷白，轮廓光偏青，辅以暖橙与冷青补光，突出金属高光与科技质感
            AddDirectionalLight("KeyLight", new Vector3(28f, -34f, 0f), new Color(0.84f, 0.93f, 1.0f), 1.25f);
            AddDirectionalLight("RimLight", new Vector3(12f, 148f, 0f), new Color(0.28f, 0.86f, 1.0f), 0.95f);
            AddPointLight("WarmFill", new Vector3(1.55f, 0.9f, -1.7f), new Color(1.0f, 0.62f, 0.36f), 1.9f, 6.5f);
            AddPointLight("CoolFill", new Vector3(-1.55f, 0.35f, -1.4f), new Color(0.48f, 0.78f, 1.0f), 1.25f, 5.5f);
        }

        private void AddDirectionalLight(string name, Vector3 euler, Color color, float intensity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localRotation = Quaternion.Euler(euler);
            go.layer = PreviewLayer;
            var l = go.AddComponent<Light>();
            l.type = LightType.Directional;
            l.color = color;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
            l.cullingMask = 1 << PreviewLayer;
        }

        private void AddPointLight(string name, Vector3 localPos, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;
            go.layer = PreviewLayer;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            l.cullingMask = 1 << PreviewLayer;
        }

        public void SetVisible(bool visible)
        {
            _visible = visible;
            if (_cam != null && _cam.enabled != visible) _cam.enabled = visible;
            if (!visible) _dragging = false;
        }

        public void SetDragging(bool dragging)
        {
            _dragging = dragging;
        }

        public void RotateBy(float dx, float dy)
        {
            _yaw += dx * 6.5f;
            _pitch = Mathf.Clamp(_pitch - dy * 5.0f, -58f, 58f);
        }

        public void Show(WeaponKind kind)
        {
            if (_model != null && _kind == kind) return;

            if (_model != null)
            {
                Destroy(_model);
                _model = null;
            }
            _kind = kind;

            _pivot.localScale = Vector3.one;
            _pivot.localRotation = Quaternion.identity;
            _pivot.localPosition = Vector3.zero;

            string modelName;
            switch (kind)
            {
                case WeaponKind.PulseRifle: modelName = "CyberRifle"; break;
                case WeaponKind.PlasmaShotgun: modelName = "CyberShotgun"; break;
                case WeaponKind.RailSniper: modelName = "CyberRailgun"; break;
                default: modelName = "CyberPistol"; break;
            }

            _model = CyberModelLoader.TryInstantiate(modelName, _pivot, Vector3.zero, Vector3.zero, Vector3.one);
            if (_model == null)
            {
                Debug.LogWarning($"[CyberArmoryPreview] 找不到武器模型 Resources/Models/{modelName}");
                return;
            }

            // 清理无关组件，只保留网格与材质
            foreach (var ps in _model.GetComponentsInChildren<ParticleSystem>(true)) ps.gameObject.SetActive(false);
            foreach (var anim in _model.GetComponentsInChildren<Animator>(true)) anim.enabled = false;
            foreach (var src in _model.GetComponentsInChildren<AudioSource>(true)) Destroy(src);
            foreach (var l in _model.GetComponentsInChildren<Light>(true)) Destroy(l);
            foreach (var c in _model.GetComponentsInChildren<Collider>(true)) Destroy(c);

            SetLayerRecursively(_model, PreviewLayer);

            // 以完整包围盒居中并归一化到便于展示的尺寸，不管原 FBX 的朝向与大小
            var allRenderers = _model.GetComponentsInChildren<Renderer>(true);
            var renderers = new System.Collections.Generic.List<Renderer>();
            for (int i = 0; i < allRenderers.Length; i++)
            {
                var r = allRenderers[i];
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderers.Add(r);
            }
            if (renderers.Count == 0) return;

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Count; i++) bounds.Encapsulate(renderers[i].bounds);

            Vector3 centerLocal = _pivot.InverseTransformPoint(bounds.center);
            _model.transform.localPosition -= centerLocal;

            float maxDim = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z));
            if (maxDim > 0.0001f)
            {
                _pivot.localScale = Vector3.one * (TargetSize / maxDim);
            }

            _yaw = 132f;
            _pitch = 10f;
            ApplyRotation();
        }

        private static void SetLayerRecursively(GameObject go, int layer)
        {
            if (go == null) return;
            go.layer = layer;
            var t = go.transform;
            for (int i = 0; i < t.childCount; i++) SetLayerRecursively(t.GetChild(i).gameObject, layer);
        }

        private void ApplyRotation()
        {
            if (_pivot != null) _pivot.localRotation = Quaternion.Euler(_pitch, _yaw, 0f);
        }

        private void Update()
        {
            if (_cam == null || !_cam.enabled || _pivot == null) return;
            if (!_dragging)
            {
                _yaw += 24f * Time.unscaledDeltaTime;
                if (_yaw > 360f) _yaw -= 360f;
            }
            // 拖动期间也要应用旋转；自动旋转则在松手后继续
            ApplyRotation();
            // 极轻微的悬浮呼吸感，让模型不呆板
            _pivot.localPosition = new Vector3(0f, Mathf.Sin(Time.unscaledTime * 1.15f) * 0.018f, 0f);
        }

        private void OnDestroy()
        {
            if (_cam != null) _cam.targetTexture = null;
            if (_rt != null)
            {
                _rt.Release();
                Destroy(_rt);
                _rt = null;
            }
        }
    }
}
