using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace CyberKnight
{
    /// <summary>
    /// 1 号厅第 2 波精英怪「磁暴幽灵猎手 · VOLT STALKER」（体型 1.45x ≈ 2.6m）：
    /// - 具备 110 点可恢复电磁护盾（霰弹枪享 1.5x 破盾）；
    /// - 核心机制：周期性横向电磁闪现突进（Volt Blink）+ 双连高压电弧弹；
    /// - 击杀 100% 必掉 1 颗精英核心「磁暴折射芯 · VOLT」！
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class CyberVoltStalker : EnemyBase
    {
        public int maxShield = 110;
        public float moveSpeed = 5.4f;
        public Vector2 boundsX = new Vector2(-18.5f, 18.5f);
        public Vector2 boundsZ = new Vector2(-21.5f, 15.5f);

        public override bool HasActiveShield => _currentShield > 0.01f;
        public override bool UsesShield => true;
        public override float ShieldNormalized => maxShield > 0 ? Mathf.Clamp01(_currentShield / maxShield) : 0f;
        public override Vector3 HealthBarWorldPos => transform.position + Vector3.up * 2.9f;
        protected override EnemyVisualTheme VisualTheme => EnemyVisualTheme.BossShielded;

        private CharacterController _cc;
        private PlayableGraph _graph;
        private float _currentShield;
        private float _lastDamagedTime = -99f;
        private float _verticalVelocity;
        private float _blinkTimer = 2.6f;
        private float _fireTimer = 1.4f;
        private float _strafeSign = 1f;

        protected override void BuildModel()
        {
            maxHp = 260;
            CurrentHp = maxHp;
            _currentShield = maxShield;
            _strafeSign = Random.value > 0.5f ? 1f : -1f;

            _cc = GetComponent<CharacterController>();
            _cc.height = 2.65f;
            _cc.radius = 0.65f;
            _cc.center = new Vector3(0f, 1.325f, 0f);
            _cc.slopeLimit = 45f;
            _cc.stepOffset = 0.45f;

            var cat = SciFiAssetCatalog.Load();
            Transform headBone = null;
            // 优先加载 Tripo Pro 定制轻量化低模（1.2 万面，自动归一化 2.55m 高、脚底贴地，缺失时回退 Adam）
            var tripoBody = CyberModelLoader.InstantiateTripoNormalized(
                "CyberVoltStalker_Tripo", transform,
                targetSize: 2.55f,
                matchHeightElseLength: true,
                alignFeetToZero: true,
                localOffset: Vector3.zero,
                localEuler: new Vector3(-90f, 0f, 0f));

            if (tripoBody == null && cat != null && cat.adamModel != null)
            {
                var model = Instantiate(cat.adamModel, transform);
                model.name = "VoltStalkerBody";
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                model.transform.localScale = Vector3.one * 1.45f;

                var anim = model.GetComponent<Animator>();
                if (anim != null)
                {
                    anim.applyRootMotion = false;
                    if (anim.isHuman) headBone = anim.GetBoneTransform(HumanBodyBones.Head);
                    if (cat.adamWalkClip != null)
                    {
                        _graph = PlayableGraph.Create("VoltStalkerGraph");
                        _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
                        var walk = AnimationClipPlayable.Create(_graph, cat.adamWalkClip);
                        walk.SetSpeed(1.35f);
                        var output = AnimationPlayableOutput.Create(_graph, "VoltAnimOut", anim);
                        output.SetSourcePlayable(walk);
                        _graph.Play();
                    }
                }
            }
            else if (tripoBody == null)
            {
                CreatePart("VoltFallback", PrimitiveType.Capsule, transform, new Vector3(0f, 1.3f, 0f), new Vector3(0.95f, 1.3f, 0.95f), CyberMaterials.PillarMat, keepCollider: true);
            }

            // 肩部高压电弧核心光环（一眼识别为 1 号厅磁暴精英！）
            var core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            core.name = "VoltBackCoreGlow";
            Destroy(core.GetComponent<Collider>());
            core.transform.SetParent(transform, false);
            core.transform.localPosition = new Vector3(0f, 2.05f, 0.18f);
            core.transform.localScale = new Vector3(0.32f, 0.32f, 0.32f);
            var cr = core.GetComponent<Renderer>();
            cr.sharedMaterial = CyberMaterials.NeonCyan;
            cr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var wp = headBone != null
                ? WeakpointHitbox.Attach(this, headBone, new Vector3(0f, 0.12f, 0.08f), 0.28f)
                : WeakpointHitbox.Attach(this, transform, new Vector3(0f, 2.35f, 0.12f), 0.28f);
            wp.critMultiplier = 2.0f;

            var lObj = new GameObject("VoltBeaconLight");
            lObj.transform.SetParent(transform, false);
            lObj.transform.localPosition = new Vector3(0f, 2.25f, 0.35f);
            var l = lObj.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = CyberMaterials.PaletteCyan;
            l.range = 8.0f;
            l.intensity = 2.2f;
            l.shadows = LightShadows.None;
        }

        public override void TakeDamage(int amount) => TakeDamage(amount, 1f);

        public override int TakeDamage(int amount, float shieldMultiplier)
        {
            if (IsDead) return 0;
            _lastDamagedTime = Time.time;
            TriggerHitFlash();

            float mult = Mathf.Max(1f, shieldMultiplier);
            float baseRem = amount;
            float shown = 0f;

            if (_currentShield > 0f)
            {
                float prev = _currentShield;
                float absorbed = Mathf.Min(_currentShield, baseRem * mult);
                _currentShield -= absorbed;
                shown += absorbed;
                baseRem = Mathf.Max(0f, baseRem - absorbed / mult);
                if (prev > 0f && _currentShield <= 0.01f)
                {
                    _currentShield = 0f;
                    CyberAudio.PlayBossShieldBreak();
                    CyberHUD.SpawnFloatingBanner(transform.position + Vector3.up * 2.7f, "ELITE SHIELD BROKEN!", CyberUguiFactory.AccentTeal);
                }
            }

            if (baseRem > 0.01f)
            {
                int hpDmg = Mathf.CeilToInt(baseRem);
                CurrentHp -= hpDmg;
                shown += hpDmg;
            }

            if (CurrentHp <= 0) Die();
            return Mathf.RoundToInt(shown);
        }

        private bool IsBlinkPathBlocked(Vector3 from, Vector3 to)
        {
            Vector3 a = from + Vector3.up * 1.15f;
            Vector3 b = to + Vector3.up * 1.15f;
            Vector3 delta = b - a;
            float dist = delta.magnitude;
            if (dist < 0.05f) return false;

            var hits = Physics.SphereCastAll(a, 0.55f, delta / dist, dist, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length; i++)
            {
                var col = hits[i].collider;
                if (col == null) continue;
                if (col.GetComponentInParent<EnemyBase>() != null) continue;   // 自己 / 其他敌人
                if (col.GetComponentInParent<PlayerHealth>() != null) continue; // 玩家
                return true; // 墙体 / 掩体 / 立柱 / 门
            }
            return false;
        }

        private void Update()
        {
            if (IsDead || PlayerTarget == null || _cc == null) return;

            if (_currentShield < maxShield && Time.time - _lastDamagedTime >= 5.0f)
                _currentShield = Mathf.Min(maxShield, _currentShield + 18f * Time.deltaTime);

            if (_cc.isGrounded && _verticalVelocity < 0f) _verticalVelocity = -2f;
            _verticalVelocity -= 24f * Time.deltaTime;

            Vector3 toPlayer = PlayerTarget.position - transform.position;
            Vector3 flat = new Vector3(toPlayer.x, 0f, toPlayer.z);
            float dist = flat.magnitude;
            Vector3 dir = dist > 0.01f ? flat / dist : transform.forward;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 7f);

            // 周期性电磁横向闪现（Volt Blink）
            _blinkTimer -= Time.deltaTime;
            if (_blinkTimer <= 0f)
            {
                _blinkTimer = Random.Range(3.6f, 4.8f);
                _strafeSign = -_strafeSign;
                Vector3 side = Vector3.Cross(Vector3.up, dir) * _strafeSign;
                Vector3 blinkTarget = transform.position + side * 4.5f + dir * (dist > 14f ? 2.0f : -1.0f);
                blinkTarget.x = Mathf.Clamp(blinkTarget.x, boundsX.x, boundsX.y);
                blinkTarget.z = Mathf.Clamp(blinkTarget.z, boundsZ.x, boundsZ.y);
                // 闪现路径上若有墙体/掩体/立柱就取消本次闪现，绝不穿墙！
                if (!IsBlinkPathBlocked(transform.position, blinkTarget))
                {
                    MoveControllerSafe(_cc, blinkTarget - transform.position);
                    CyberAudio.PlayDodge();
                }
            }

            Vector3 strafe = Vector3.Cross(Vector3.up, dir) * (_strafeSign * 0.65f);
            Vector3 horiz = (dist > 11.5f ? dir : (dist < 6.5f ? -dir * 0.5f : Vector3.zero)) + strafe;
            if (horiz.sqrMagnitude > 0.01f) horiz = horiz.normalized * moveSpeed;

            MoveControllerSafe(_cc, (horiz + Vector3.up * _verticalVelocity) * Time.deltaTime);
            Vector3 pos = transform.position;
            pos.x = Mathf.Clamp(pos.x, boundsX.x, boundsX.y);
            pos.z = Mathf.Clamp(pos.z, boundsZ.x, boundsZ.y);
            transform.position = pos;

            // 发射双连高压电弧能量弹
            _fireTimer -= Time.deltaTime;
            if (_fireTimer <= 0f)
            {
                _fireTimer = 1.65f;
                Vector3 shootPos = transform.position + Vector3.up * 1.85f + transform.forward * 0.65f;
                Vector3 aimDir = (PlayerTarget.position + Vector3.up * 1.0f - shootPos).normalized;
                EnemyProjectile.Spawn(shootPos, Quaternion.Euler(0f, -3.5f, 0f) * aimDir, speed: 19.5f, damage: 1, isTurret: false);
                EnemyProjectile.Spawn(shootPos, Quaternion.Euler(0f, 3.5f, 0f) * aimDir, speed: 19.5f, damage: 1, isTurret: false);
                CyberAudio.PlayLaserShot();
            }
        }

        private void OnDestroy()
        {
            if (_graph.IsValid()) _graph.Destroy();
        }
    }
}
