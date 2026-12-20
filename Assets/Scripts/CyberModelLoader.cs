using System.Collections.Generic;
using UnityEngine;

namespace CyberKnight
{
    /// <summary>
    /// 加载 Assets/Resources/Models 下的轻量化低模 FBX，并自动应用 PBR / 霓虹材质与包围盒归一化。
    /// </summary>
    public static class CyberModelLoader
    {
        private static readonly Dictionary<string, Material> TripoMatCache = new Dictionary<string, Material>();

        public static GameObject TryInstantiate(string modelName, Transform parent, Vector3 localPos, Vector3 localEuler, Vector3 localScale)
        {
            var prefab = Resources.Load<GameObject>($"Models/{modelName}");
            if (prefab == null) return null;

            var instance = Object.Instantiate(prefab, parent);
            instance.name = modelName;
            instance.transform.localPosition = localPos;
            instance.transform.localRotation = Quaternion.Euler(localEuler);
            instance.transform.localScale = localScale;

            foreach (var col in instance.GetComponentsInChildren<Collider>(true))
            {
                Object.Destroy(col);
            }

            CyberMaterials.ApplyCyberMaterialsToHierarchy(instance);
            return instance;
        }

        public static GameObject TryInstantiatePreserveTextures(string modelName, Transform parent, Vector3 localPos, Vector3 localEuler, Vector3 localScale)
        {
            var prefab = Resources.Load<GameObject>($"Models/{modelName}");
            if (prefab == null) return null;

            var instance = Object.Instantiate(prefab, parent);
            instance.name = modelName;
            instance.transform.localPosition = localPos;
            instance.transform.localRotation = Quaternion.Euler(localEuler);
            instance.transform.localScale = localScale;

            foreach (var col in instance.GetComponentsInChildren<Collider>(true))
            {
                Object.Destroy(col);
            }

            return instance;
        }

        /// <summary>
        /// 轻量化 Tripo 低模归一化加载器（约 1.2~1.4 万面 + 共享缓存 PBR/自发光材质，零材质泄漏、零换网开销）。
        /// </summary>
        public static GameObject InstantiateTripoNormalized(
            string modelName, Transform parent,
            float targetSize, bool matchHeightElseLength, bool alignFeetToZero,
            Vector3 localOffset, Vector3 localEuler)
        {
            var prefab = Resources.Load<GameObject>($"Models/{modelName}");
            if (prefab == null)
            {
                Debug.LogWarning($"[CyberModelLoader] 未找到模型: Resources/Models/{modelName}");
                return null;
            }

            var instance = Object.Instantiate(prefab, parent);
            instance.name = modelName;
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.Euler(localEuler);
            instance.transform.localScale = Vector3.one;

            foreach (var col in instance.GetComponentsInChildren<Collider>(true))
            {
                Object.Destroy(col);
            }

            var renderers = instance.GetComponentsInChildren<Renderer>(true);
            Material sharedMat = GetOrCreateTripoMaterial(modelName);
            if (sharedMat != null && renderers.Length > 0)
            {
                for (int i = 0; i < renderers.Length; i++)
                {
                    int slotCount = Mathf.Max(1, renderers[i].sharedMaterials.Length);
                    var arr = new Material[slotCount];
                    for (int s = 0; s < slotCount; s++) arr[s] = sharedMat;
                    renderers[i].sharedMaterials = arr;
                }
            }

            if (renderers.Length > 0 && targetSize > 0.01f)
            {
                Bounds wb = CalculateCombinedBounds(renderers);
                float rawDim = matchHeightElseLength
                    ? wb.size.y
                    : Mathf.Max(wb.size.x, wb.size.y, wb.size.z);

                if (rawDim > 0.0001f)
                {
                    float uniformScale = targetSize / rawDim;
                    instance.transform.localScale = Vector3.one * uniformScale;

                    Bounds scaledBounds = CalculateCombinedBounds(renderers);
                    Vector3 desiredWorldPivot = parent != null ? parent.TransformPoint(localOffset) : localOffset;
                    Vector3 shiftWorld = alignFeetToZero
                        ? new Vector3(
                            desiredWorldPivot.x - scaledBounds.center.x,
                            desiredWorldPivot.y - scaledBounds.min.y,
                            desiredWorldPivot.z - scaledBounds.center.z)
                        : (desiredWorldPivot - scaledBounds.center);
                    instance.transform.position += shiftWorld;
                }
            }

            return instance;
        }

        private static Material GetOrCreateTripoMaterial(string modelName)
        {
            if (TripoMatCache.TryGetValue(modelName, out var cached) && cached != null)
                return cached;

            Texture2D colorTex = Resources.Load<Texture2D>($"Models/TripoTextures/{modelName}/Color");
            if (colorTex == null) return null;

            Texture2D normalTex = Resources.Load<Texture2D>($"Models/TripoTextures/{modelName}/Normal");
            Texture2D emissionTex = Resources.Load<Texture2D>($"Models/TripoTextures/{modelName}/Emission");

            var sh = Shader.Find("Standard");
            var mat = new Material(sh);
            mat.name = $"TripoPBR_{modelName}";
            mat.SetColor("_Color", Color.white);
            mat.SetTexture("_MainTex", colorTex);
            if (normalTex != null)
            {
                mat.SetTexture("_BumpMap", normalTex);
                mat.SetFloat("_BumpScale", 0.90f);
                mat.EnableKeyword("_NORMALMAP");
            }
            if (emissionTex != null)
            {
                mat.SetTexture("_EmissionMap", emissionTex);
                mat.SetColor("_EmissionColor", Color.white * 2.25f);
                mat.EnableKeyword("_EMISSION");
            }
            mat.SetFloat("_Metallic", 0.36f);
            mat.SetFloat("_Glossiness", 0.54f);
            mat.enableInstancing = true;

            TripoMatCache[modelName] = mat;
            return mat;
        }

        private static Bounds CalculateCombinedBounds(Renderer[] renderers)
        {
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
            {
                b.Encapsulate(renderers[i].bounds);
            }
            return b;
        }

        public static Transform FindChildRecursive(Transform root, string exactName)
        {
            if (root == null) return null;
            if (root.name == exactName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                var found = FindChildRecursive(root.GetChild(i), exactName);
                if (found != null) return found;
            }
            return null;
        }
    }
}
