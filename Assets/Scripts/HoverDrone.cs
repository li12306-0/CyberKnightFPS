using UnityEngine;

namespace CyberKnight
{
    /// <summary>
    /// 悬浮赛博无人机：加载 Blender 精细倒角装甲模型、空中律动、环绕走位、发射发光品红能量弹。
    /// </summary>
    public class HoverDrone : EnemyBase
    {
        public float hoverHeight = 3.2f;
        public float moveSpeed = 4.4f;
        public float preferredDistance = 12.5f;
        public float fireInterval = 1.75f;
        public Vector2 boundsX = new Vector2(-24.5f, 24.5f);
        public Vector2 boundsZ = new Vector2(-24.5f, 24.5f);

        protected override EnemyVisualTheme VisualTheme => EnemyVisualTheme.DroneMagenta;

        private Transform _ring;
        private Quaternion _ringBaseRot;
        private float _fireTimer;
        private float _strafeDir;
        private float _bobOffset;

        protected override void BuildModel()
        {
            maxHp = 60;
            CurrentHp = maxHp;
            _strafeDir = Random.value > 0.5f ? 1f : -1f;
            _bobOffset = Random.Range(0f, Mathf.PI * 2f);
            _fireTimer = Random.Range(0.7f, fireInterval);

            // 命中碰撞体 + 正面独眼弱点暴击盒
            var hitCol = gameObject.AddComponent<SphereCollider>();
            hitCol.radius = 0.62f;
            WeakpointHitbox.Attach(this, transform, new Vector3(0f, 0.02f, 0.42f), 0.28f);

            // 优先加载 Tripo Pro 2K PBR 高精度无人机模型（四档画质动态面数），缺失时回退 Blender 模型
            var tripoModel = CyberModelLoader.InstantiateTripoNormalized(
                "HoverDrone_Tripo", transform,
                targetSize: 1.55f,
                matchHeightElseLength: false,
                alignFeetToZero: false,
                localOffset: Vector3.zero,
                localEuler: new Vector3(-90f, 0f, 0f));
            if (tripoModel == null)
            {
                var model = CyberModelLoader.TryInstantiate("HoverDrone", transform, Vector3.zero, Vector3.zero, Vector3.one * 1.15f);
                if (model != null)
                {
                    _ring = CyberModelLoader.FindChildRecursive(model.transform, "HoverRing");
                    if (_ring != null) _ringBaseRot = _ring.localRotation;
                }
                else
                {
                    CreatePart("Core", PrimitiveType.Sphere, transform, Vector3.zero, new Vector3(0.85f, 0.85f, 0.85f), CyberMaterials.GunBodyMat);
                    CreatePart("Eye", PrimitiveType.Sphere, transform, new Vector3(0f, 0f, 0.38f), new Vector3(0.32f, 0.32f, 0.2f), CyberMaterials.NeonMagenta);
                    var ringObj = new GameObject("HoverRing");
                    _ring = ringObj.transform;
                    _ring.SetParent(transform, false);
                    CreatePart("WingL", PrimitiveType.Cube, _ring, new Vector3(-0.68f, 0f, 0f), new Vector3(0.35f, 0.1f, 0.55f), CyberMaterials.PillarMat);
                    CreatePart("WingR", PrimitiveType.Cube, _ring, new Vector3(0.68f, 0f, 0f), new Vector3(0.35f, 0.1f, 0.55f), CyberMaterials.PillarMat);
                }
            }

            // 无人机品红核心点光源（增强赛博立体光影）
            var lightObj = new GameObject("DroneGlow");
            lightObj.transform.SetParent(transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 0f, 0.5f);
            var l = lightObj.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = CyberMaterials.PaletteMagenta;
            l.range = 4.5f;
            l.intensity = 1.6f;
        }

        private void Update()
        {
            if (PlayerTarget == null) return;

            Vector3 toPlayer = PlayerTarget.position + Vector3.up * 1.1f - transform.position;
            Vector3 flatToPlayer = new Vector3(toPlayer.x, 0f, toPlayer.z);
            float dist = flatToPlayer.magnitude;

            if (flatToPlayer.sqrMagnitude > 0.01f)
            {
                Quaternion targetRot = Quaternion.LookRotation(flatToPlayer.normalized);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * 6f);
            }

            Vector3 move = Vector3.zero;
            if (dist > preferredDistance + 1.5f)
                move += flatToPlayer.normalized;
            else if (dist < preferredDistance - 2.0f)
                move -= flatToPlayer.normalized;

            Vector3 strafe = Vector3.Cross(Vector3.up, flatToPlayer.normalized) * _strafeDir;
            move += strafe * 0.65f;

            Vector3 pos = transform.position + move.normalized * (moveSpeed * Time.deltaTime);
            pos.x = Mathf.Clamp(pos.x, boundsX.x, boundsX.y);
            pos.z = Mathf.Clamp(pos.z, boundsZ.x, boundsZ.y);
            pos.y = hoverHeight + Mathf.Sin(Time.time * 2.8f + _bobOffset) * 0.32f;
            transform.position = pos;

            if (_ring != null)
            {
                float bank = Mathf.Sin(Time.time * 3.5f + _bobOffset) * 10f;
                _ring.localRotation = _ringBaseRot * Quaternion.Euler(0f, 0f, bank);
            }

            _fireTimer -= Time.deltaTime;
            if (_fireTimer <= 0f)
            {
                _fireTimer = fireInterval;
                Vector3 shootPos = transform.position + transform.forward * 0.6f + Vector3.down * 0.2f;
                Vector3 aimDir = (PlayerTarget.position + Vector3.up * 1.0f - shootPos).normalized;
                EnemyProjectile.Spawn(shootPos, aimDir, speed: 14.5f, damage: 1, isTurret: false);
            }
        }
    }
}
