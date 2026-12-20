using UnityEngine;

namespace CyberKnight
{
    /// <summary>
    /// 真·HDR 等离子流光弹幕：
    /// 炽白内核 + 柔和等离子光晕外壳 + CyberEnergyAdd 渐变羽化能量拖尾（彻底根治纯黄死板三角纸片！）。
    /// </summary>
    public class EnemyProjectile : MonoBehaviour
    {
        private Vector3 _direction;
        private float _speed;
        private int _damage;
        private float _lifeTime = 8.0f;

        public static void Spawn(Vector3 position, Vector3 direction, float speed = 11.5f, int damage = 1, bool isTurret = false)
        {
            var root = new GameObject("EnemyEnergyOrb");
            root.transform.position = position;

            float coreScale = isTurret ? 0.22f : 0.18f;
            var col = root.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = isTurret ? 0.20f : 0.17f;

            var rb = root.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.isKinematic = true;

            // 1. 高能炽白等离子内核
            var core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            core.name = "PlasmaCore";
            Destroy(core.GetComponent<Collider>());
            core.transform.SetParent(root.transform, false);
            core.transform.localScale = Vector3.one * coreScale;
            var coreRend = core.GetComponent<Renderer>();
            coreRend.sharedMaterial = CyberMaterials.PlasmaCoreMat;
            coreRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            coreRend.receiveShadows = false;

            // 2. 柔光半透明外层电离光晕球
            Color auraCol = isTurret
                ? new Color(1.0f, 0.42f, 0.08f, 0.62f)
                : new Color(1.0f, 0.12f, 0.46f, 0.62f);
            var aura = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            aura.name = "PlasmaAura";
            Destroy(aura.GetComponent<Collider>());
            aura.transform.SetParent(root.transform, false);
            aura.transform.localScale = Vector3.one * (coreScale * 2.15f);
            var auraRend = aura.GetComponent<Renderer>();
            auraRend.sharedMaterial = CyberMaterials.GetVolumetricBeamMat(auraCol, edgeFade: 1.45f, topFade: 0.01f, bottomFade: 0.01f);
            auraRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            auraRend.receiveShadows = false;

            // 3. 真·HDR 半透明渐变等离子流光拖尾（中心亮白、边缘丝滑羽化、尾部透明消散！）
            Color hdrTrailCol = isTurret
                ? new Color(2.2f, 0.72f, 0.14f, 0.90f)
                : new Color(2.2f, 0.18f, 0.85f, 0.90f);
            var trail = root.AddComponent<TrailRenderer>();
            trail.time = 0.20f;
            trail.startWidth = isTurret ? 0.26f : 0.20f;
            trail.endWidth = 0.02f;
            trail.numCapVertices = 4;
            trail.material = CyberMaterials.GetEnergyBeamMat(hdrTrailCol, coreBoost: 1.25f);
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.receiveShadows = false;

            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(isTurret ? CyberMaterials.PaletteOrange : CyberMaterials.PaletteMagenta, 0.45f), new GradientColorKey(isTurret ? CyberMaterials.PaletteCrimson : CyberMaterials.PaletteViolet, 1f) },
                new[] { new GradientAlphaKey(0.92f, 0f), new GradientAlphaKey(0.45f, 0.5f), new GradientAlphaKey(0f, 1f) }
            );
            trail.colorGradient = grad;

            var proj = root.AddComponent<EnemyProjectile>();
            proj._direction = direction.normalized;
            proj._speed = speed;
            proj._damage = damage;
        }

        private void Update()
        {
            transform.position += _direction * (_speed * Time.deltaTime);
            _lifeTime -= Time.deltaTime;
            if (_lifeTime <= 0f)
            {
                Destroy(gameObject);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<EnemyBase>() != null) return;
            if (other.GetComponentInParent<EnemyProjectile>() != null) return;

            var playerHealth = other.GetComponentInParent<PlayerHealth>();
            if (playerHealth != null)
            {
                playerHealth.TakeDamage(_damage);
                Destroy(gameObject);
                return;
            }

            if (!other.isTrigger)
            {
                Destroy(gameObject);
            }
        }
    }
}
