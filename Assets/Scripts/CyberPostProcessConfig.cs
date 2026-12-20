using UnityEngine;
#if UNITY_POST_PROCESSING_STACK_V2
using UnityEngine.Rendering.PostProcessing;
#endif

namespace CyberKnight
{
    /// <summary>
    /// 用于在独立打包 (.exe) 时安全携带 PostProcessResources 资产引用，确保独立版同样拥有 HDR Bloom 与 ACES 色调映射。
    /// </summary>
    public class CyberPostProcessConfig : ScriptableObject
    {
#if UNITY_POST_PROCESSING_STACK_V2
        public PostProcessResources resources;
#endif
    }
}
