using UnityEngine;

namespace CyberKnight
{
    /// <summary>
    /// 敌人弱点暴击碰撞盒（无人机独眼、炮台核心目镜、刀兵头部）：
    /// 命中触发 2 倍金色暴击伤害与专属暴击音效。
    /// </summary>
    public class WeakpointHitbox : MonoBehaviour
    {
        public EnemyBase owner;
        public float critMultiplier = 2.0f;

        public static WeakpointHitbox Attach(EnemyBase owner, Transform parent, Vector3 localPos, float radius)
        {
            var go = new GameObject("WeakpointHitbox");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;

            var col = go.AddComponent<SphereCollider>();
            col.radius = radius;
            col.isTrigger = true; // 不影响物理碰撞，专供 RaycastAll 精准检测弱点

            var wp = go.AddComponent<WeakpointHitbox>();
            wp.owner = owner;
            return wp;
        }
    }
}
