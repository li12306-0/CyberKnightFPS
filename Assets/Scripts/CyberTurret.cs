using UnityEngine;

namespace CyberKnight
{
    /// <summary>
    /// 赛博重装炮台：加载 Blender 三足装甲模型，炮头追踪玩家，发射带拖尾的扇形三连发橙色弹幕。
    /// </summary>
    public class CyberTurret : EnemyBase
    {
        public float fireInterval = 2.4f;
        public float spreadAngle = 14f;

        protected override EnemyVisualTheme VisualTheme => EnemyVisualTheme.TurretOrange;

        private Transform _head;
        private float _fireTimer;
        private float _recoilZ;
        private Vector3 _headBaseLocalPos;

        protected override void BuildModel()
        {
            maxHp = 100;
            CurrentHp = maxHp;
            _fireTimer = Random.Range(0.9f, fireInterval);

            // 整体碰撞盒（底座 + 炮头）
            var boxCol = gameObject.AddComponent<BoxCollider>();
            boxCol.center = new Vector3(0f, 0.85f, 0f);
            boxCol.size = new Vector3(1.15f, 1.65f, 1.15f);

            var cat = SciFiAssetCatalog.Load();
            if (cat != null && cat.turretBaseModel != null && cat.turretHeadModel != null)
            {
                // 使用 Unity 官方硬核科幻激光炮台 L03：清除原版卡通蓝色贴图，赋予硬表面军工做旧钛钢纹理与炽橙轮廓光！
                var baseInst = Instantiate(cat.turretBaseModel, transform);
                baseInst.name = "SciFiTurretBase";
                baseInst.transform.localPosition = Vector3.zero;
                baseInst.transform.localRotation = Quaternion.identity;
                baseInst.transform.localScale = Vector3.one * 0.58f;
                StripCartoonTextures(baseInst);
                foreach (var col in baseInst.GetComponentsInChildren<Collider>(true)) Destroy(col);

                var pivotObj = new GameObject("TurretYawPivot");
                _head = pivotObj.transform;
                _head.SetParent(transform, false);
                _head.localPosition = new Vector3(0f, 0.86f, 0f);
                _headBaseLocalPos = _head.localPosition;

                var tripoHead = CyberModelLoader.InstantiateTripoNormalized(
                    "CyberTurretHead_Tripo", _head,
                    targetSize: 1.25f,
                    matchHeightElseLength: false,
                    alignFeetToZero: false,
                    localOffset: new Vector3(0f, 0.16f, 0f),
                    localEuler: new Vector3(-90f, 0f, 0f));
                if (tripoHead == null)
                {
                    var headInst = Instantiate(cat.turretHeadModel, _head);
                    headInst.name = "SciFiTurretHead";
                    headInst.transform.localPosition = new Vector3(0f, -0.82f, 0f);
                    headInst.transform.localRotation = Quaternion.identity;
                    headInst.transform.localScale = Vector3.one * 0.58f;
                    StripCartoonTextures(headInst);
                    foreach (var col in headInst.GetComponentsInChildren<Collider>(true)) Destroy(col);
                }
            }
            else
            {
                var model = CyberModelLoader.TryInstantiate("CyberTurret", transform, Vector3.zero, Vector3.zero, Vector3.one * 1.12f);
                if (model != null)
                {
                    Transform fbxHead = CyberModelLoader.FindChildRecursive(model.transform, "TurretHead");
                    if (fbxHead != null)
                    {
                        var pivotObj = new GameObject("TurretYawPivot");
                        _head = pivotObj.transform;
                        _head.SetParent(transform, false);
                        _head.position = fbxHead.position;
                        _head.rotation = transform.rotation;
                        fbxHead.SetParent(_head, true);
                        _headBaseLocalPos = _head.localPosition;
                    }
                }
                else
                {
                    CreatePart("Base", PrimitiveType.Cylinder, transform, new Vector3(0f, 0.35f, 0f), new Vector3(1.1f, 0.35f, 1.1f), CyberMaterials.GunBodyMat);
                    CreatePart("BaseRing", PrimitiveType.Cylinder, transform, new Vector3(0f, 0.72f, 0f), new Vector3(0.85f, 0.06f, 0.85f), CyberMaterials.NeonOrange);
                    var headObj = new GameObject("TurretHead");
                    _head = headObj.transform;
                    _head.SetParent(transform, false);
                    _head.localPosition = new Vector3(0f, 1.15f, 0f);
                    _headBaseLocalPos = _head.localPosition;
                    CreatePart("HeadBox", PrimitiveType.Cube, _head, Vector3.zero, new Vector3(0.8f, 0.65f, 0.9f), CyberMaterials.PillarMat);
                    CreatePart("CoreEye", PrimitiveType.Cube, _head, new Vector3(0f, 0.08f, 0.46f), new Vector3(0.45f, 0.16f, 0.06f), CyberMaterials.NeonOrange);
                }
            }

            if (_head != null)
            {
                // 炮头正面核心目镜弱点暴击盒（随炮头同步旋转）
                WeakpointHitbox.Attach(this, _head, new Vector3(0f, 0.08f, 0.46f), 0.34f);

                var lightObj = new GameObject("TurretGlow");
                lightObj.transform.SetParent(_head, false);
                lightObj.transform.localPosition = new Vector3(0f, 0.1f, 0.75f);
                var l = lightObj.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = CyberMaterials.PaletteOrange;
                l.range = 5.5f;
                l.intensity = 1.6f;
            }
        }

        private void Update()
        {
            if (PlayerTarget == null || _head == null) return;

            Vector3 toPlayer = PlayerTarget.position + Vector3.up * 1.0f - _head.position;
            Vector3 flatDir = new Vector3(toPlayer.x, 0f, toPlayer.z);
            if (flatDir.sqrMagnitude > 0.01f)
            {
                Quaternion targetRot = Quaternion.LookRotation(flatDir.normalized);
                _head.rotation = Quaternion.Slerp(_head.rotation, targetRot, Time.deltaTime * 4.8f);
            }

            _recoilZ = Mathf.Lerp(_recoilZ, 0f, Time.deltaTime * 10f);
            _head.localPosition = _headBaseLocalPos + _head.parent.InverseTransformDirection(_head.forward * _recoilZ);

            _fireTimer -= Time.deltaTime;
            if (_fireTimer <= 0f)
            {
                _fireTimer = fireInterval;
                _recoilZ = -0.14f;
                FireFanBarrage();
            }
        }

        private void FireFanBarrage()
        {
            Vector3 shootPos = _head.position + _head.forward * 1.05f;
            Vector3 baseDir = (PlayerTarget.position + Vector3.up * 1.0f - shootPos).normalized;

            float[] angles = { 0f, -spreadAngle, spreadAngle };
            foreach (float angle in angles)
            {
                Vector3 dir = Quaternion.Euler(0f, angle, 0f) * baseDir;
                EnemyProjectile.Spawn(shootPos, dir, speed: 12.5f, damage: 1, isTurret: true);
            }
        }

        private static void StripCartoonTextures(GameObject inst)
        {
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                var clean = new Material[mats.Length];
                for (int i = 0; i < mats.Length; i++)
                {
                    clean[i] = ( i == 1 ) ? CyberMaterials.NeonOrange : CyberMaterials.GunBodyMat;
                }
                r.sharedMaterials = clean;
            }
        }
    }
}
