using UnityEngine;

namespace CyberKnight
{
    /// <summary>
    /// 怪物死亡震撼爆裂特效：
    /// 膨胀能量冲击波球 + 横向光环 + 高亮爆闪点光源 + 36 颗赛博粒子火花 + 14 块弹跳装甲碎片。
    /// </summary>
    public class EnemyDeathEffect : MonoBehaviour
    {
        private Transform _flashCore;
        private Transform _shockRing;
        private Light _flashLight;
        private Material _ringMat;
        private Material _coreMat;
        private Color _accentColor;
        private float _elapsed;
        private const float Duration = 0.48f;

        public static void Spawn(Vector3 position, bool isTurret)
        {
            var go = new GameObject("EnemyDeathExplosion");
            go.transform.position = position;
            var fx = go.AddComponent<EnemyDeathEffect>();
            fx.Init(isTurret ? CyberMaterials.PaletteOrange : CyberMaterials.PaletteMagenta);
        }

        private void Init(Color accent)
        {
            _accentColor = accent;
            Material accentMat = CyberMaterials.CreateEmissive(accent, accent, 4.5f);
            _coreMat = CyberMaterials.CreateEmissive(Color.white, accent, 5.5f);
            _ringMat = accentMat;

            // 1. 中心能量核爆球
            var core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(core.GetComponent<Collider>());
            core.transform.SetParent(transform, false);
            core.transform.localScale = Vector3.one * 0.5f;
            core.GetComponent<Renderer>().sharedMaterial = _coreMat;
            _flashCore = core.transform;

            // 2. 横向高速扩散冲击波圆环（压扁圆柱模拟高能光环）
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(ring.GetComponent<Collider>());
            ring.transform.SetParent(transform, false);
            ring.transform.localScale = new Vector3(0.6f, 0.04f, 0.6f);
            ring.GetComponent<Renderer>().sharedMaterial = _ringMat;
            _shockRing = ring.transform;

            // 3. 瞬时高能爆闪点光源（照亮周边地板和掩体）
            var lightObj = new GameObject("ExplosionFlashLight");
            lightObj.transform.SetParent(transform, false);
            _flashLight = lightObj.AddComponent<Light>();
            _flashLight.type = LightType.Point;
            _flashLight.color = accent;
            _flashLight.range = 18f;
            _flashLight.intensity = 14f;

            // 4. Unity 原生粒子系统爆裂火花（36 颗高速发光粒子）
            var psObj = new GameObject("ExplosionSparks");
            psObj.transform.SetParent(transform, false);
            var ps = psObj.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.duration = 0.5f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.75f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(6f, 16f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.30f);
            main.startColor = new ParticleSystem.MinMaxGradient(accent, CyberMaterials.PaletteCyan);
            main.gravityModifier = 0.85f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.enabled = true;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 36) });
            emission.rateOverTime = 0f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.35f;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            var psRenderer = psObj.GetComponent<ParticleSystemRenderer>();
            psRenderer.material = accentMat;
            psRenderer.renderMode = ParticleSystemRenderMode.Mesh;
            psRenderer.mesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            ps.Play();

            // 5. 14 块带物理弹跳的装甲残骸与发光碎片
            for (int i = 0; i < 14; i++)
            {
                var shard = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(shard.GetComponent<Collider>());
                shard.transform.position = transform.position + Random.insideUnitSphere * 0.45f;
                shard.transform.rotation = Random.rotation;
                float s = Random.Range(0.12f, 0.32f);
                shard.transform.localScale = new Vector3(s, s * Random.Range(0.4f, 1.2f), s * Random.Range(0.5f, 1.5f));

                Material m = (i % 3 == 0) ? accentMat : (i % 3 == 1 ? CyberMaterials.GunAccentMat : CyberMaterials.GunBodyMat);
                shard.GetComponent<Renderer>().sharedMaterial = m;

                var rb = shard.AddComponent<Rigidbody>();
                rb.AddForce((Random.insideUnitSphere + Vector3.up * 0.75f) * Random.Range(6.5f, 13f), ForceMode.Impulse);
                rb.AddTorque(Random.insideUnitSphere * 16f, ForceMode.Impulse);
                Destroy(shard, Random.Range(0.75f, 1.25f));
            }

            Destroy(gameObject, 1.4f);
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / Duration);

            if (_flashCore != null)
            {
                // 先急剧膨胀闪光，后迅速坍缩消失
                float coreScale = t < 0.25f
                    ? Mathf.Lerp(0.5f, 2.4f, t / 0.25f)
                    : Mathf.Lerp(2.4f, 0.01f, (t - 0.25f) / 0.75f);
                _flashCore.localScale = Vector3.one * coreScale;
                if (t >= 0.98f) _flashCore.gameObject.SetActive(false);
            }

            if (_shockRing != null)
            {
                float ringRadius = Mathf.Lerp(0.6f, 6.2f, 1f - Mathf.Pow(1f - t, 3f));
                float ringHeight = Mathf.Lerp(0.08f, 0.005f, t);
                _shockRing.localScale = new Vector3(ringRadius, ringHeight, ringRadius);
                if (_ringMat != null)
                {
                    _ringMat.SetColor("_EmissionColor", _accentColor * Mathf.Lerp(4.5f, 0f, t));
                }
                if (t >= 0.98f) _shockRing.gameObject.SetActive(false);
            }

            if (_flashLight != null)
            {
                _flashLight.intensity = Mathf.Lerp(14f, 0f, Mathf.Pow(t, 0.6f));
            }
        }
    }
}
