using UnityEditor;

namespace CyberKnight.Editor
{
    /// <summary>
    /// 自动配置 Blender 导出的骨骼角色模型（CyberBlader.fbx 与 CyberBoss.fbx）：
    /// 启用 Legacy 动画并设置循环/单次播放模式，让 Unity 直接播放 Blender 骨骼动画。
    /// </summary>
    public class CyberBladerImporter : AssetPostprocessor
    {
        private bool IsRiggedCharacter =>
            assetPath.EndsWith("CyberBlader.fbx")
            || assetPath.EndsWith("CyberBoss.fbx")
            || assetPath.EndsWith("CyberPlayer.fbx");

        private void OnPreprocessModel()
        {
            if (!IsRiggedCharacter) return;

            var importer = assetImporter as ModelImporter;
            if (importer == null) return;

            importer.animationType = ModelImporterAnimationType.Legacy;
            importer.importAnimation = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        }

        private void OnPreprocessAnimation()
        {
            if (!IsRiggedCharacter) return;

            var importer = assetImporter as ModelImporter;
            if (importer == null) return;

            var clips = importer.defaultClipAnimations;
            if (clips != null && clips.Length > 0)
            {
                for (int i = 0; i < clips.Length; i++)
                {
                    string lower = clips[i].name.ToLowerInvariant();
                    if (lower.Contains("run") || lower.Contains("walk") || lower.Contains("idle") || lower.Contains("jump") || lower.Contains("slide"))
                    {
                        clips[i].loopTime = true;
                        clips[i].wrapMode = UnityEngine.WrapMode.Loop;
                    }
                    else
                    {
                        clips[i].loopTime = false;
                        clips[i].wrapMode = UnityEngine.WrapMode.Once;
                    }
                }
                importer.clipAnimations = clips;
            }
        }
    }
}
