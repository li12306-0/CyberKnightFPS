using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CyberKnight
{
    public partial class CyberPistol
    {
        // 每把武器独立拥有 [1 个小怪核心槽] + [1 个精英核心槽]
        private readonly Dictionary<WeaponKind, MonsterCoreId> _mobCores = new Dictionary<WeaponKind, MonsterCoreId>();
        private readonly Dictionary<WeaponKind, MonsterCoreId> _eliteCores = new Dictionary<WeaponKind, MonsterCoreId>();

        // 枪身左右导轨实体发光核心模块 + 开镜折跃枪盾实体网格
        private GameObject _mobRailModule;
        private Renderer _mobRailRenderer;
        private GameObject _eliteRailModule;
        private Renderer _eliteRailRenderer;
        private GameObject _aegisGunShieldObj;

        // 伏尔甘转管芯（热能槽）、磁暴折射芯（冲刺充能）、折跃枪盾芯（2次格挡+4s充能）状态
        private float _vulcanHeat;
        private float _vulcanVentTimer;
        private float _voltDashBuffTimer;
        private bool _wasSlidingForVolt;
        private int _aegisBlocksLeft = 2;
        private float _aegisRechargeTimer;

        public MonsterCoreId ActiveMobCore => _mobCores.TryGetValue(ActiveWeapon, out var c) ? c : MonsterCoreId.None;
        public MonsterCoreId ActiveEliteCore => _eliteCores.TryGetValue(ActiveWeapon, out var c) ? c : MonsterCoreId.None;

        // 供武器档案页查询任意一把武器（包括未手持的副武器）的核心
        public MonsterCoreId GetMobCore(WeaponKind kind) => _mobCores.TryGetValue(kind, out var c) ? c : MonsterCoreId.None;
        public MonsterCoreId GetEliteCore(WeaponKind kind) => _eliteCores.TryGetValue(kind, out var c) ? c : MonsterCoreId.None;
        public bool IsVulcanMode => ActiveEliteCore == MonsterCoreId.VulcanOverheat;
        public bool IsVulcanOverheated => _vulcanVentTimer > 0f;
        public float VulcanHeatNormalized => Mathf.Clamp01(_vulcanHeat);

        public void ResetAllCores()
        {
            _mobCores.Clear();
            _eliteCores.Clear();
            _vulcanHeat = 0f;
            _vulcanVentTimer = 0f;
            _voltDashBuffTimer = 0f;
            _aegisBlocksLeft = 2;
            _aegisRechargeTimer = 0f;
            RefreshCoreRailVisuals();
        }

        public void EquipCore(MonsterCoreId id)
        {
            if (id == MonsterCoreId.None) return;
            var spec = MonsterCoreCatalog.Get(id);
            if (spec.Slot == CoreSlotKind.Mob)
                _mobCores[ActiveWeapon] = id;
            else
                _eliteCores[ActiveWeapon] = id;

            if (id == MonsterCoreId.VulcanOverheat)
            {
                _vulcanHeat = 0f;
                _vulcanVentTimer = 0f;
                IsReloading = false;
                _reloadTimer = 0f;
            }
            if (id == MonsterCoreId.AegisGunShield)
            {
                _aegisBlocksLeft = 2;
                _aegisRechargeTimer = 0f;
            }

            RefreshCoreRailVisuals();
            CyberAudio.PlayWeaponSwitch();
            CyberAudio.PlayDodge();
            if (_cam != null)
            {
                CyberHUD.SpawnFloatingBanner(_cam.transform.position + _cam.transform.forward * 4f,
                    $"已插入【{spec.DisplayName}】→ {ActiveSpec.DisplayName}", spec.AccentColor);
            }
        }

        public string GetActiveCoreSummary()
        {
            var mob = ActiveMobCore;
            var elite = ActiveEliteCore;
            if (mob == MonsterCoreId.None && elite == MonsterCoreId.None) return "";
            string s = "";
            if (mob != MonsterCoreId.None) s += $"[{MonsterCoreCatalog.Get(mob).ShortTag}]";
            if (elite != MonsterCoreId.None) s += (s.Length > 0 ? " + " : "") + $"★[{MonsterCoreCatalog.Get(elite).ShortTag}]";
            if (IsVulcanMode)
                s += IsVulcanOverheated ? " · 过热泄压!" : $" · 热量 {Mathf.RoundToInt(_vulcanHeat * 100f)}%";
            return s;
        }

        private void EnsureCoreRailVisualsBuilt()
        {
            if (_weaponPivot == null) return;

            if (_mobRailModule == null)
            {
                _mobRailModule = GameObject.CreatePrimitive(PrimitiveType.Cube);
                _mobRailModule.name = "LeftRailMobCoreModule";
                Destroy(_mobRailModule.GetComponent<Collider>());
                _mobRailModule.transform.SetParent(_weaponPivot, false);
                _mobRailModule.transform.localPosition = new Vector3(-0.048f, 0.025f, 0.14f);
                _mobRailModule.transform.localScale = new Vector3(0.018f, 0.024f, 0.068f);
                _mobRailRenderer = _mobRailModule.GetComponent<Renderer>();
                _mobRailRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            if (_eliteRailModule == null)
            {
                _eliteRailModule = GameObject.CreatePrimitive(PrimitiveType.Cube);
                _eliteRailModule.name = "RightRailEliteCoreModule";
                Destroy(_eliteRailModule.GetComponent<Collider>());
                _eliteRailModule.transform.SetParent(_weaponPivot, false);
                _eliteRailModule.transform.localPosition = new Vector3(0.048f, 0.028f, 0.16f);
                _eliteRailModule.transform.localScale = new Vector3(0.022f, 0.028f, 0.088f);
                _eliteRailRenderer = _eliteRailModule.GetComponent<Renderer>();
                _eliteRailRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            if (_aegisGunShieldObj == null)
            {
                _aegisGunShieldObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                _aegisGunShieldObj.name = "AegisAdsGunShield";
                Destroy(_aegisGunShieldObj.GetComponent<Collider>());
                _aegisGunShieldObj.transform.SetParent(_weaponPivot, false);
                _aegisGunShieldObj.transform.localPosition = new Vector3(0f, 0.06f, 0.34f);
                _aegisGunShieldObj.transform.localScale = new Vector3(0.36f, 0.24f, 0.008f);
                var sr = _aegisGunShieldObj.GetComponent<Renderer>();
                sr.sharedMaterial = CyberMaterials.GetVolumetricBeamMat(new Color(0.18f, 0.88f, 1.0f, 0.24f), 1.4f, 0.1f, 0.1f, false);
                sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _aegisGunShieldObj.SetActive(false);
            }
        }

        private void RefreshCoreRailVisuals()
        {
            EnsureCoreRailVisualsBuilt();
            if (_mobRailModule != null)
            {
                var m = ActiveMobCore;
                _mobRailModule.SetActive(m != MonsterCoreId.None);
                if (m != MonsterCoreId.None && _mobRailRenderer != null)
                    _mobRailRenderer.sharedMaterial = CyberMaterials.GetEnergyBeamMat(MonsterCoreCatalog.Get(m).AccentColor * 2.2f, 2.0f);
            }
            if (_eliteRailModule != null)
            {
                var e = ActiveEliteCore;
                _eliteRailModule.SetActive(e != MonsterCoreId.None);
                if (e != MonsterCoreId.None && _eliteRailRenderer != null)
                    _eliteRailRenderer.sharedMaterial = CyberMaterials.GetEnergyBeamMat(MonsterCoreCatalog.Get(e).AccentColor * 2.5f, 2.2f);
            }
        }

        private void UpdateCoreTimers()
        {
            // 1. 磁暴折射芯：冲刺瞬间给核心充能 2.5 秒
            bool sliding = _controller != null && _controller.IsSliding;
            if (sliding && !_wasSlidingForVolt && ActiveEliteCore == MonsterCoreId.VoltArcChain)
            {
                _voltDashBuffTimer = 2.5f;
            }
            _wasSlidingForVolt = sliding;
            if (_voltDashBuffTimer > 0f) _voltDashBuffTimer = Mathf.Max(0f, _voltDashBuffTimer - Time.deltaTime);

            // 2. 伏尔甘转管芯：松手快速散热 / 过热 1.2s 泄压
            if (_vulcanVentTimer > 0f)
            {
                _vulcanVentTimer -= Time.deltaTime;
                _vulcanHeat = Mathf.Clamp01(_vulcanVentTimer / 1.2f);
            }
            else if (_vulcanHeat > 0f && !Input.GetMouseButton(0))
            {
                _vulcanHeat = Mathf.Max(0f, _vulcanHeat - Time.deltaTime * 0.52f);
            }

            // 3. 折跃枪盾芯：开镜展开前向枪盾、破盾后 4s 充能
            if (_aegisBlocksLeft <= 0)
            {
                _aegisRechargeTimer -= Time.deltaTime;
                if (_aegisRechargeTimer <= 0f)
                {
                    _aegisBlocksLeft = 2;
                    CyberAudio.PlayShieldRegen();
                }
            }
            if (_aegisGunShieldObj != null)
            {
                bool showShield = ActiveMobCore == MonsterCoreId.AegisGunShield && _adsBlend > 0.45f && _aegisBlocksLeft > 0;
                if (_aegisGunShieldObj.activeSelf != showShield)
                    _aegisGunShieldObj.SetActive(showShield);
            }
        }

        public bool TryBlockWithGunShield()
        {
            if (ActiveMobCore != MonsterCoreId.AegisGunShield) return false;
            if (_adsBlend <= 0.45f || _aegisBlocksLeft <= 0) return false;

            _aegisBlocksLeft--;
            if (_aegisBlocksLeft <= 0) _aegisRechargeTimer = 4.0f;
            CyberAudio.PlayDodge();
            if (_cam != null)
            {
                CyberHUD.SpawnFloatingBanner(_cam.transform.position + _cam.transform.forward * 3.5f,
                    _aegisBlocksLeft > 0 ? "枪盾格挡！" : "枪盾充能中 (4s)", CyberMaterials.PaletteCyan);
            }
            return true;
        }

        private Ray ApplyDroneHoming(Ray baseRay)
        {
            if (ActiveMobCore != MonsterCoreId.DroneHoming) return baseRay;
            EnemyBase best = null;
            float bestDot = Mathf.Cos(6.5f * Mathf.Deg2Rad); // 6.5° 追踪扇区
            Vector3 bestTargetPos = Vector3.zero;

            var enemies = FindObjectsOfType<EnemyBase>();
            for (int i = 0; i < enemies.Length; i++)
            {
                var e = enemies[i];
                if (e == null) continue;
                Vector3 tp = e.transform.position + Vector3.up * (e is HoverDrone ? 0f : 1.15f);
                Vector3 toE = tp - baseRay.origin;
                float dist = toE.magnitude;
                if (dist < 0.8f || dist > 65f) continue;
                float dot = Vector3.Dot(baseRay.direction, toE / dist);
                if (dot > bestDot)
                {
                    bestDot = dot;
                    best = e;
                    bestTargetPos = tp;
                }
            }
            if (best != null)
            {
                return new Ray(baseRay.origin, (bestTargetPos - baseRay.origin).normalized);
            }
            return baseRay;
        }

        private void TriggerBladerSlashWave()
        {
            if (ActiveMobCore != MonsterCoreId.BladerSlash || _cam == null) return;
            Vector3 origin = _cam.transform.position + _cam.transform.forward * 1.1f + Vector3.down * 0.15f;
            PlayerSlashWave.Spawn(origin, _cam.transform.forward, damage: 72);
            CyberAudio.PlayBladeSlash();
        }

        private void TriggerVoltArcChain(EnemyBase firstHit, Vector3 hitPos, int baseDmg)
        {
            if (ActiveEliteCore != MonsterCoreId.VoltArcChain) return;
            bool empowered = _voltDashBuffTimer > 0f;
            if (empowered) _voltDashBuffTimer = 0f;

            int maxJumps = empowered ? 3 : 2;
            float dmgRatio = empowered ? 0.90f : 0.65f;
            int arcDmg = Mathf.Max(8, Mathf.RoundToInt(baseDmg * dmgRatio));

            var visited = new HashSet<EnemyBase>();
            if (firstHit != null) visited.Add(firstHit);

            var all = FindObjectsOfType<EnemyBase>();
            Vector3 curPos = hitPos;
            for (int jump = 0; jump < maxJumps; jump++)
            {
                EnemyBase next = null;
                float bestD = 9.5f;
                for (int i = 0; i < all.Length; i++)
                {
                    var e = all[i];
                    if (e == null || visited.Contains(e)) continue;
                    float d = Vector3.Distance(curPos, e.transform.position + Vector3.up * 1.0f);
                    if (d < bestD)
                    {
                        bestD = d;
                        next = e;
                    }
                }
                if (next == null) break;
                visited.Add(next);
                Vector3 nextPos = next.transform.position + Vector3.up * (next is HoverDrone ? 0f : 1.1f);
                int dealt = next.TakeDamage(arcDmg, 1.4f); // 绕过正面护盾，对能量盾 1.4x！
                CyberHUD.SpawnDamageNumber(nextPos + Vector3.up * 0.4f, dealt, isCrit: empowered);
                StartCoroutine(SpawnVoltArcVisual(curPos, nextPos, empowered));
                curPos = nextPos;
            }
        }

        private IEnumerator SpawnVoltArcVisual(Vector3 a, Vector3 b, bool empowered)
        {
            var go = new GameObject("VoltArcBolt");
            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount = 4;
            Vector3 mid1 = Vector3.Lerp(a, b, 0.33f) + Random.insideUnitSphere * 0.35f;
            Vector3 mid2 = Vector3.Lerp(a, b, 0.66f) + Random.insideUnitSphere * 0.35f;
            lr.SetPosition(0, a);
            lr.SetPosition(1, mid1);
            lr.SetPosition(2, mid2);
            lr.SetPosition(3, b);
            lr.startWidth = empowered ? 0.10f : 0.065f;
            lr.endWidth = 0.03f;
            lr.material = CyberMaterials.GetEnergyBeamMat(new Color(0.28f, 0.94f, 1.0f) * (empowered ? 3.0f : 2.2f), 2.4f);
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            yield return new WaitForSeconds(0.11f);
            Destroy(go);
        }
    }
}
