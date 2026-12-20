using UnityEngine;

namespace CyberKnight
{
    /// <summary>
    /// 3D 动态渲染精度控制器（Steam 大作同款 RenderScale）：
    /// 仅对 3D 场景主摄像机按 60%~100% 缩放渲染并高速回写到屏幕，
    /// 而独立 CyberUICamera 始终以 100% 原生屏幕分辨率叠加渲染——
    /// 核显用户拉到 70%~80% 即可大幅提帧，同时所有文字、准星与 UI 依然保持 100% 印刷级锐利！
    /// </summary>
    public class CyberRenderScale : MonoBehaviour
    {
        private static CyberRenderScale _instance;

        private Camera _mainCam;
        private Camera _blitCam;
        private BlitPresenter _presenter;
        private RenderTexture _rt;
        private int _rtW;
        private int _rtH;
        private bool _rtHdr;

        public static void AttachTo(Camera mainCam)
        {
            if (mainCam == null) return;
            var existing = mainCam.GetComponent<CyberRenderScale>();
            _instance = existing != null ? existing : mainCam.gameObject.AddComponent<CyberRenderScale>();
            _instance._mainCam = mainCam;
            _instance.EnsureBlitCamera();
            _instance.ApplyNow();
        }

        public static void Refresh()
        {
            if (_instance != null) _instance.ApplyNow();
        }

        private void EnsureBlitCamera()
        {
            if (_blitCam != null) return;
            var go = new GameObject("CyberRenderScaleBlitCam", typeof(Camera));
            _blitCam = go.GetComponent<Camera>();
            _blitCam.clearFlags = CameraClearFlags.Nothing;
            _blitCam.cullingMask = 0;
            _blitCam.depth = 50f; // 位于主 3D 摄像机(0)之后、原生 UI 摄像机(100)之前！
            _blitCam.allowHDR = false;
            _blitCam.allowMSAA = false;
            _blitCam.useOcclusionCulling = false;
            _presenter = go.AddComponent<BlitPresenter>();
            _blitCam.enabled = false;
        }

        private void LateUpdate()
        {
            ApplyNow();
        }

        public void ApplyNow()
        {
            if (_mainCam == null) return;
            float scale = Mathf.Clamp(CyberSettings.RenderScale, 0.60f, 1.0f);

            if (scale >= 0.99f || Screen.width < 100 || Screen.height < 100)
            {
                if (_mainCam.targetTexture != null) _mainCam.targetTexture = null;
                if (_blitCam != null && _blitCam.enabled) _blitCam.enabled = false;
                ReleaseRt();
                return;
            }

            int targetW = Mathf.Max(320, (Mathf.RoundToInt(Screen.width * scale) / 2) * 2);
            int targetH = Mathf.Max(180, (Mathf.RoundToInt(Screen.height * scale) / 2) * 2);
            bool needHdr = _mainCam.allowHDR;

            if (_rt == null || _rtW != targetW || _rtH != targetH || _rtHdr != needHdr)
            {
                ReleaseRt();
                var fmt = needHdr ? RenderTextureFormat.DefaultHDR : RenderTextureFormat.Default;
                _rt = new RenderTexture(targetW, targetH, 24, fmt);
                _rt.filterMode = FilterMode.Bilinear;
                _rt.antiAliasing = 1;
                _rt.Create();
                _rtW = targetW;
                _rtH = targetH;
                _rtHdr = needHdr;
            }

            if (_mainCam.targetTexture != _rt) _mainCam.targetTexture = _rt;
            if (_presenter != null) _presenter.SourceRt = _rt;
            if (_blitCam != null && !_blitCam.enabled) _blitCam.enabled = true;
        }

        private void ReleaseRt()
        {
            if (_rt != null)
            {
                if (_mainCam != null && _mainCam.targetTexture == _rt) _mainCam.targetTexture = null;
                _rt.Release();
                Destroy(_rt);
                _rt = null;
            }
        }

        private void OnDestroy()
        {
            ReleaseRt();
            if (_blitCam != null) Destroy(_blitCam.gameObject);
        }

        private class BlitPresenter : MonoBehaviour
        {
            public RenderTexture SourceRt;
            private void OnRenderImage(RenderTexture src, RenderTexture dest)
            {
                if (SourceRt != null)
                    Graphics.Blit(SourceRt, dest);
                else
                    Graphics.Blit(src, dest);
            }
        }
    }
}
