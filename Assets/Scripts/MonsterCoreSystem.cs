using System.Collections.Generic;
using UnityEngine;

namespace CyberKnight
{
    public enum CoreSlotKind
    {
        Mob = 0,
        Elite = 1
    }

    public enum MonsterCoreId
    {
        None = 0,
        // 普通怪核心（低概率掉落 · 轻量化机制改变）
        DroneHoming = 1,     // 悬浮无人机：追踪导航芯
        TurretTriFan = 2,    // 重装炮台：扇形三联芯
        BladerSlash = 3,     // 双刃刀兵：等离子剑气芯
        AegisGunShield = 4,  // 重装盾兵：折跃枪盾芯
        // 精英怪核心（100% 必掉且仅掉 1 颗 · 武器形态质变）
        VoltArcChain = 10,   // 1号厅精英 磁暴幽灵猎手：磁暴折射芯 · VOLT
        VulcanOverheat = 11  // 2号厅精英 重装加特林：伏尔甘转管芯 · VULCAN
    }

    public struct MonsterCoreSpec
    {
        public MonsterCoreId Id;
        public CoreSlotKind Slot;
        public string DisplayName;
        public string ShortTag;
        public string EffectDesc;
        public Color AccentColor;
    }

    public static class MonsterCoreCatalog
    {
        public static MonsterCoreSpec Get(MonsterCoreId id)
        {
            switch (id)
            {
                case MonsterCoreId.DroneHoming:
                    return new MonsterCoreSpec
                    {
                        Id = id, Slot = CoreSlotKind.Mob,
                        DisplayName = "追踪导航芯", ShortTag = "追踪芯",
                        EffectDesc = "准星 6° 内自动偏转锁敌",
                        AccentColor = CyberMaterials.PaletteMagenta
                    };
                case MonsterCoreId.TurretTriFan:
                    return new MonsterCoreSpec
                    {
                        Id = id, Slot = CoreSlotKind.Mob,
                        DisplayName = "扇形三联芯", ShortTag = "三联芯",
                        EffectDesc = "单道射击改为扇形三发齐射",
                        AccentColor = CyberMaterials.PaletteOrange
                    };
                case MonsterCoreId.BladerSlash:
                    return new MonsterCoreSpec
                    {
                        Id = id, Slot = CoreSlotKind.Mob,
                        DisplayName = "等离子剑气芯", ShortTag = "剑气芯",
                        EffectDesc = "换弹/末发斩出穿盾赤红剑气",
                        AccentColor = CyberMaterials.PaletteCrimson
                    };
                case MonsterCoreId.AegisGunShield:
                    return new MonsterCoreSpec
                    {
                        Id = id, Slot = CoreSlotKind.Mob,
                        DisplayName = "折跃枪盾芯", ShortTag = "枪盾芯",
                        EffectDesc = "开镜展开前向能量枪盾挡 2 弹",
                        AccentColor = CyberMaterials.PaletteCyan
                    };
                case MonsterCoreId.VoltArcChain:
                    return new MonsterCoreSpec
                    {
                        Id = id, Slot = CoreSlotKind.Elite,
                        DisplayName = "磁暴折射芯 · VOLT", ShortTag = "VOLT电弧",
                        EffectDesc = "命中折射连锁电弧绕盾 · 冲刺充能强化",
                        AccentColor = new Color(0.28f, 0.92f, 1.0f)
                    };
                case MonsterCoreId.VulcanOverheat:
                    return new MonsterCoreSpec
                    {
                        Id = id, Slot = CoreSlotKind.Elite,
                        DisplayName = "伏尔甘转管芯 · VULCAN", ShortTag = "VULCAN转管",
                        EffectDesc = "无弹匣热能机炮 · 连射越打越快",
                        AccentColor = new Color(1.0f, 0.34f, 0.22f)
                    };
                default:
                    return new MonsterCoreSpec { Id = MonsterCoreId.None, DisplayName = "", ShortTag = "", AccentColor = Color.white };
            }
        }
    }

    /// <summary>
    /// 怪物死亡后原地掉落的悬浮发光核心模块：玩家靠近按 E 直接拔取并插进当前手持枪械导轨。
    /// </summary>
    public class MonsterCorePickup : MonoBehaviour
    {
        public static readonly List<MonsterCorePickup> ActivePickups = new List<MonsterCorePickup>();
        public static MonsterCorePickup NearestToPlayer { get; private set; }

        public MonsterCoreId CoreId { get; private set; }
        public MonsterCoreSpec Spec => MonsterCoreCatalog.Get(CoreId);

        private Transform _visual;
        private float _baseY;
        private float _spawnTime;

        public static void Spawn(Vector3 worldPos, MonsterCoreId id)
        {
            if (id == MonsterCoreId.None) return;
            var spec = MonsterCoreCatalog.Get(id);

            var go = new GameObject($"CorePickup_{id}");
            float y = Mathf.Max(0.85f, worldPos.y + 0.55f);
            go.transform.position = new Vector3(worldPos.x, y, worldPos.z);

            var pickup = go.AddComponent<MonsterCorePickup>();
            pickup.CoreId = id;
            pickup._baseY = y;
            pickup._spawnTime = Time.time;
            pickup.BuildVisual(spec);
            ActivePickups.Add(pickup);

            string tier = spec.Slot == CoreSlotKind.Elite ? "★ 精英核心掉落" : "核心掉落";
            CyberHUD.SpawnFloatingBanner(go.transform.position + Vector3.up * 0.7f, $"{tier} · {spec.DisplayName}", spec.AccentColor);
        }

        public static void ClearAll()
        {
            for (int i = ActivePickups.Count - 1; i >= 0; i--)
            {
                if (ActivePickups[i] != null) Destroy(ActivePickups[i].gameObject);
            }
            ActivePickups.Clear();
            NearestToPlayer = null;
        }

        public static void RefreshNearest(Transform player)
        {
            NearestToPlayer = null;
            if (player == null) return;
            float bestDist = 3.8f;
            for (int i = ActivePickups.Count - 1; i >= 0; i--)
            {
                var p = ActivePickups[i];
                if (p == null) { ActivePickups.RemoveAt(i); continue; }
                float d = Vector3.Distance(player.position + Vector3.up * 0.9f, p.transform.position);
                if (d < bestDist)
                {
                    bestDist = d;
                    NearestToPlayer = p;
                }
            }
        }

        private void BuildVisual(MonsterCoreSpec spec)
        {
            var visObj = new GameObject("CoreCrystal");
            _visual = visObj.transform;
            _visual.SetParent(transform, false);

            bool isElite = spec.Slot == CoreSlotKind.Elite;
            float sz = isElite ? 0.58f : 0.42f;

            // 优先加载 Tripo Pro 轻量化科幻核心模块（6K 低模），缺失时回退发光棱晶
            var tripoPod = CyberModelLoader.InstantiateTripoNormalized(
                "MonsterCorePod_Tripo", _visual,
                targetSize: sz,
                matchHeightElseLength: false,
                alignFeetToZero: false,
                localOffset: Vector3.zero,
                localEuler: new Vector3(-90f, 0f, 0f));
            if (tripoPod != null)
            {
                foreach (var r in tripoPod.GetComponentsInChildren<Renderer>(true))
                {
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    // 用对应核心的专属强调色微调自发光，一眼区分青/紫/红/橙/品红核心！
                    var m = new Material(r.sharedMaterial);
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", spec.AccentColor * (isElite ? 2.6f : 1.9f));
                    r.sharedMaterial = m;
                }
            }
            else
            {
                float csz = isElite ? 0.34f : 0.24f;
                var crystal = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(crystal.GetComponent<Collider>());
                crystal.transform.SetParent(_visual, false);
                crystal.transform.localScale = new Vector3(csz, csz * 1.45f, csz);
                crystal.transform.localRotation = Quaternion.Euler(35f, 45f, 35f);
                var mat = CyberMaterials.GetEnergyBeamMat(spec.AccentColor * (isElite ? 2.4f : 1.9f), coreBoost: 2.0f);
                var cr = crystal.GetComponent<Renderer>();
                cr.sharedMaterial = mat;
                cr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            // 垂直光柱信标（一眼在战场中找到掉落核心！）
            var beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(beam.GetComponent<Collider>());
            beam.transform.SetParent(transform, false);
            beam.transform.localPosition = new Vector3(0f, isElite ? 1.5f : 0.9f, 0f);
            beam.transform.localScale = new Vector3(isElite ? 0.14f : 0.08f, isElite ? 1.8f : 1.1f, isElite ? 0.14f : 0.08f);
            var br = beam.GetComponent<Renderer>();
            br.sharedMaterial = CyberMaterials.GetVolumetricBeamMat(new Color(spec.AccentColor.r, spec.AccentColor.g, spec.AccentColor.b, isElite ? 0.26f : 0.18f), 1.8f, 0.2f, 0.3f, true);
            br.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var lObj = new GameObject("CoreLight");
            lObj.transform.SetParent(transform, false);
            var l = lObj.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = spec.AccentColor;
            l.range = isElite ? 7.5f : 5.0f;
            l.intensity = isElite ? 2.2f : 1.4f;
            l.shadows = LightShadows.None;
        }

        private void Update()
        {
            if (_visual != null)
            {
                _visual.Rotate(Vector3.up, 95f * Time.deltaTime, Space.World);
                Vector3 p = transform.position;
                p.y = _baseY + Mathf.Sin((Time.time - _spawnTime) * 3.4f) * 0.16f;
                transform.position = p;
            }
        }

        private void OnDestroy()
        {
            ActivePickups.Remove(this);
            if (NearestToPlayer == this) NearestToPlayer = null;
        }
    }

    /// <summary>
    /// 玩家装配「等离子剑气芯」后换弹/末发斩出的友方穿盾月牙剑气波！
    /// </summary>
    public class PlayerSlashWave : MonoBehaviour
    {
        private Vector3 _dir;
        private float _speed = 28f;
        private int _damage = 68;
        private float _life = 0.65f;
        private readonly HashSet<EnemyBase> _hitSet = new HashSet<EnemyBase>();

        public static void Spawn(Vector3 origin, Vector3 direction, int damage)
        {
            var go = new GameObject("PlayerPlasmaSlashWave");
            go.transform.position = origin;
            go.transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);

            var arc = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(arc.GetComponent<Collider>());
            arc.transform.SetParent(go.transform, false);
            arc.transform.localScale = new Vector3(2.8f, 0.14f, 0.55f);
            var r = arc.GetComponent<Renderer>();
            r.sharedMaterial = CyberMaterials.GetEnergyBeamMat(CyberMaterials.PaletteCrimson * 2.4f, coreBoost: 2.2f);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var wave = go.AddComponent<PlayerSlashWave>();
            wave._dir = direction.normalized;
            wave._damage = damage;
        }

        private void Update()
        {
            float step = _speed * Time.deltaTime;
            transform.position += _dir * step;
            _life -= Time.deltaTime;

            var hits = Physics.OverlapBox(transform.position, new Vector3(1.55f, 0.65f, 0.65f), transform.rotation);
            for (int i = 0; i < hits.Length; i++)
            {
                var enemy = hits[i].GetComponentInParent<EnemyBase>();
                if (enemy == null || _hitSet.Contains(enemy)) continue;
                _hitSet.Add(enemy);
                int dealt = enemy.TakeDamage(_damage, 1.5f);
                CyberAudio.PlayEnemyHit();
                CyberHUD.SpawnDamageNumber(enemy.transform.position + Vector3.up * 1.4f, dealt, isCrit: true);
            }

            if (_life <= 0f) Destroy(gameObject);
        }
    }
}
