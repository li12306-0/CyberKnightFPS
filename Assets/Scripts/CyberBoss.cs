using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace CyberKnight
{
    /// <summary>
    /// 新手 Boss「AEGIS-09 · 铁幕处刑官」（3.6m Blender 蒙皮骨骼重装巨像）：
    /// 4 大核心机制（2 通用 Boss 特征 + 2 专精技能）：
    /// - 通用 1：少掩体高压反应室
    /// - 通用 2：无人机召唤（1 阶段每次 1~2 架/上限 2；2 阶段翻倍，每次 2~4 架/上限 4）
    /// - 专精 1：电磁干扰力场（玩家在 Boss 房内护盾回复延迟拉长且速度减半）
    /// - 专精 2：Boss 自带能量护盾（260 盾，4.5 秒不受击则缓慢回盾，逼迫玩家用步枪持续压制！）
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class CyberBoss : EnemyBase
    {
        public string BossTitle = "AEGIS-09 · 铁幕处刑官";
        public int maxShield = 390;          // 护盾翻 1.5 倍（260 -> 390）
        public float shieldRegenDelay = 4.0f;
        public float shieldRegenRate = 34f;  // 脱战后较明显缓回，逼迫持续压制

        public int CurrentBossHp => Mathf.Max(0, CurrentHp);
        public int CurrentBossShield => Mathf.CeilToInt(_currentShield);
        public float HpNormalized => maxHp > 0 ? Mathf.Clamp01((float)CurrentHp / maxHp) : 0f;
        public float ShieldNormalized => maxShield > 0 ? Mathf.Clamp01(_currentShield / maxShield) : 0f;
        public bool IsPhase2 { get; private set; }
        public bool IsShieldRegenerating { get; private set; }

        public override Vector3 HealthBarWorldPos => transform.position + Vector3.up * 4.1f;
        protected override EnemyVisualTheme VisualTheme => EnemyVisualTheme.BossShielded;

        private bool _showingEnragedVisual;

        public event Action<HoverDrone> OnDroneSummoned;

        private enum BossState { Approach, Barrage, Slash, Summon, Overdrive }
        private BossState _state = BossState.Approach;
        private float _stateTimer;
        private float _attackCooldown = 1.2f;
        private float _summonCooldown = 3.5f;
        private bool _actionFired;
        private bool _secondVolleyFired;
        private float _barrageAimBlend;

        private float _currentShield;
        private float _lastDamagedTime = -99f;
        private float _verticalVelocity;
        private float _steerSign = 1f;

        private CharacterController _cc;
        private Animation _anim;
        private Animator _mechAnimator;
        private PlayableGraph _bossGraph;
        private AnimationClipPlayable _bossWalkPlayable;
        private Transform _bossRightUpperArm, _bossRightLowerArm, _bossRightHand;
        private Transform _bossLeftUpperArm, _bossLeftLowerArm, _bossLeftHand;
        private Transform _cannonHolder, _halberdHolder;
        private Light _shotgunFlashLight;
        private Renderer _reactorCoreRenderer;
        private string _walkClip, _barrageClip, _slashClip, _overdriveClip;
        private Light _coreLight;
        private Transform _launcherPoint;
        private readonly List<HoverDrone> _summonedDrones = new List<HoverDrone>();

        private Vector2 _bossBoundsX = new Vector2(-21f, 21f);
        private Vector2 _bossBoundsZ = new Vector2(45f, 87f);

        public void SetArenaBounds(Vector2 bx, Vector2 bz)
        {
            _bossBoundsX = bx;
            _bossBoundsZ = bz;
        }

        protected override void BuildModel()
        {
            maxHp = 1800; // 血量翻倍（900 -> 1800）
            CurrentHp = maxHp;
            _currentShield = maxShield;
            IsPhase2 = false;
            _steerSign = UnityEngine.Random.value > 0.5f ? 1f : -1f;

            _cc = GetComponent<CharacterController>();
            _cc.height = 3.6f;
            _cc.radius = 1.1f;
            _cc.center = new Vector3(0f, 1.8f, 0f);
            _cc.slopeLimit = 45f;
            _cc.stepOffset = 0.5f;

            Transform spineBone = null;
            Transform headBone = null;
            Transform leftArmBone = null;

            var cat = SciFiAssetCatalog.Load();
            if (cat != null && cat.guardModel != null)
            {
                // 搭载 Unity 官方电影级 4K 重装装甲统帅 Guard.FBX（原生高 1.84m × 1.92 = 精准 3.53m 魁梧重装巨像！）
                var commander = Instantiate(cat.guardModel, transform);
                commander.name = "BossDreadnoughtCommander";
                commander.transform.localPosition = Vector3.zero;
                commander.transform.localRotation = Quaternion.identity;
                commander.transform.localScale = Vector3.one * 1.92f;

                _mechAnimator = commander.GetComponentInChildren<Animator>(true);
                if (_mechAnimator != null)
                {
                    _mechAnimator.applyRootMotion = false;
                    spineBone = _mechAnimator.GetBoneTransform(HumanBodyBones.UpperChest) ?? _mechAnimator.GetBoneTransform(HumanBodyBones.Chest);
                    headBone = _mechAnimator.GetBoneTransform(HumanBodyBones.Head);
                    _bossRightUpperArm = _mechAnimator.GetBoneTransform(HumanBodyBones.RightUpperArm);
                    _bossRightLowerArm = _mechAnimator.GetBoneTransform(HumanBodyBones.RightLowerArm);
                    _bossRightHand = _mechAnimator.GetBoneTransform(HumanBodyBones.RightHand);
                    _bossLeftUpperArm = _mechAnimator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                    _bossLeftLowerArm = _mechAnimator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                    _bossLeftHand = _mechAnimator.GetBoneTransform(HumanBodyBones.LeftHand);

                    AnimationClip walk = cat.luWalkClip != null ? cat.luWalkClip : cat.adamWalkClip;
                    if (walk != null)
                    {
                        _bossGraph = PlayableGraph.Create("BossDreadnoughtGraph");
                        _bossGraph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
                        _bossWalkPlayable = AnimationClipPlayable.Create(_bossGraph, walk);
                        _bossWalkPlayable.SetSpeed(1.15f);
                        var output = AnimationPlayableOutput.Create(_bossGraph, "BossAnimOut", _mechAnimator);
                        output.SetSourcePlayable(_bossWalkPlayable);
                        _bossGraph.Play();
                    }
                }

                // 右手持 Tripo Pro 2K PBR 纯科幻重型等离子霰弹枪 (BossShotgunHeavy_Tripo，合手比例 1.45m 不盖过身材！)
                _cannonHolder = new GameObject("BossHeavyShotgun").transform;
                _cannonHolder.SetParent(transform, false);
                _cannonHolder.localPosition = new Vector3(0.76f, 1.98f, 0.50f);

                var shotgun = CyberModelLoader.InstantiateTripoNormalized(
                    "BossShotgunHeavy_Tripo", _cannonHolder,
                    targetSize: 1.45f,
                    matchHeightElseLength: false,
                    alignFeetToZero: false,
                    localOffset: new Vector3(0f, -0.04f, 0.42f),
                    localEuler: new Vector3(-90f, 0f, 0f));
                if (shotgun == null)
                {
                    shotgun = CyberModelLoader.TryInstantiate("CyberShotgun", _cannonHolder, new Vector3(0f, -0.06f, 0.25f), Vector3.zero, Vector3.one * 2.75f);
                }
                if (shotgun == null && cat.guardRifle != null)
                {
                    var gun = Instantiate(cat.guardRifle, _cannonHolder);
                    gun.transform.localPosition = new Vector3(0f, 0f, 0.35f);
                    gun.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                    gun.transform.localScale = Vector3.one * 1.95f;
                }

                var muzObj = new GameObject("BossShotgunMuzzlePoint");
                muzObj.transform.SetParent(_cannonHolder, false);
                muzObj.transform.localPosition = new Vector3(0f, 0.08f, 1.85f);
                _launcherPoint = muzObj.transform;

                var flashObj = new GameObject("BossShotgunFlashLight");
                flashObj.transform.SetParent(muzObj.transform, false);
                _shotgunFlashLight = flashObj.AddComponent<Light>();
                _shotgunFlashLight.type = LightType.Point;
                _shotgunFlashLight.color = new Color(1.0f, 0.62f, 0.18f);
                _shotgunFlashLight.range = 10f;
                _shotgunFlashLight.intensity = 0f;
                _shotgunFlashLight.shadows = LightShadows.None;

                leftArmBone = _cannonHolder;

                // 左手持巨型高压等离子处刑战戟 (WPN_Guard_ShockPilum)
                if (cat.guardShockPilum != null)
                {
                    _halberdHolder = new GameObject("BossPlasmaHalberd").transform;
                    _halberdHolder.SetParent(transform, false);
                    _halberdHolder.localPosition = new Vector3(-0.82f, 2.0f, 0.45f);
                    var halb = Instantiate(cat.guardShockPilum, _halberdHolder);
                    halb.transform.localPosition = Vector3.zero;
                    halb.transform.localRotation = Quaternion.identity;
                    halb.transform.localScale = Vector3.one * 1.48f;

                    var bladeGlow = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    bladeGlow.name = "HalberdCrimsonEdge";
                    Destroy(bladeGlow.GetComponent<Collider>());
                    bladeGlow.transform.SetParent(_halberdHolder, false);
                    bladeGlow.transform.localPosition = new Vector3(0f, 0f, 1.35f);
                    bladeGlow.transform.localScale = new Vector3(0.06f, 0.16f, 1.25f);
                    var br = bladeGlow.GetComponent<Renderer>();
                    br.sharedMaterial = CyberMaterials.NeonCrimson;
                    br.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }

                // 胸甲嵌入式反应堆弱点能量核（紧贴胸口装甲板，不再悬空！）
                var coreOrb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                coreOrb.name = "BossReactorCoreGlow";
                Destroy(coreOrb.GetComponent<Collider>());
                if (spineBone != null)
                {
                    coreOrb.transform.SetParent(spineBone, false);
                    coreOrb.transform.localPosition = new Vector3(0f, 0.12f, 0.19f);
                    coreOrb.transform.localScale = new Vector3(0.14f, 0.14f, 0.07f);
                }
                else
                {
                    coreOrb.transform.SetParent(transform, false);
                    coreOrb.transform.localPosition = new Vector3(0f, 2.38f, 0.34f);
                    coreOrb.transform.localScale = new Vector3(0.26f, 0.26f, 0.12f);
                }
                _reactorCoreRenderer = coreOrb.GetComponent<Renderer>();
                _reactorCoreRenderer.sharedMaterial = CyberMaterials.NeonCyan;
                _reactorCoreRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            else
            {
                var model = CyberModelLoader.TryInstantiate("CyberBoss", transform, Vector3.zero, Vector3.zero, Vector3.one);
                if (model != null)
                {
                    spineBone = CyberModelLoader.FindChildRecursive(model.transform, "Spine");
                    headBone = CyberModelLoader.FindChildRecursive(model.transform, "Head");
                    leftArmBone = CyberModelLoader.FindChildRecursive(model.transform, "LowerArm_L");

                    _anim = model.GetComponent<Animation>();
                    if (_anim != null)
                    {
                        foreach (AnimationState st in _anim)
                        {
                            string lower = st.name.ToLowerInvariant();
                            if (lower.Contains("walk")) { _walkClip = st.name; st.wrapMode = WrapMode.Loop; st.speed = 1.0f; }
                            else if (lower.Contains("barrage")) { _barrageClip = st.name; st.wrapMode = WrapMode.Once; }
                            else if (lower.Contains("slash")) { _slashClip = st.name; st.wrapMode = WrapMode.Once; }
                            else if (lower.Contains("overdrive")) { _overdriveClip = st.name; st.wrapMode = WrapMode.Once; }
                        }
                        if (!string.IsNullOrEmpty(_walkClip)) _anim.Play(_walkClip);
                    }
                }
            }

            // 巨大胸口反应堆核心弱点（2 倍金色暴击靶心！）+ 头部护目镜次级弱点
            if (spineBone != null)
                WeakpointHitbox.Attach(this, spineBone, new Vector3(0f, 0.65f, 0.48f), 0.48f);
            else
                WeakpointHitbox.Attach(this, transform, new Vector3(0f, 2.58f, 0.55f), 0.48f);

            if (headBone != null)
                WeakpointHitbox.Attach(this, headBone, new Vector3(0f, 0.30f, 0.22f), 0.36f);

            // 发射巢挂点
            var lp = new GameObject("BossLauncherPoint");
            _launcherPoint = lp.transform;
            _launcherPoint.SetParent(leftArmBone != null ? leftArmBone : transform, false);
            _launcherPoint.localPosition = leftArmBone != null ? new Vector3(0f, 0.45f, 0.5f) : new Vector3(-1.0f, 1.9f, 0.9f);

            // 胸口反应堆动态点光源（有护盾偏青蓝，破盾/二阶段转炽红橙）
            var lightObj = new GameObject("BossCoreLight");
            lightObj.transform.SetParent(spineBone != null ? spineBone : transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 0.65f, 0.7f);
            _coreLight = lightObj.AddComponent<Light>();
            _coreLight.type = LightType.Point;
            _coreLight.color = CyberMaterials.PaletteCyan;
            _coreLight.range = 12f;
            _coreLight.intensity = 2.6f;
        }

        public override bool HasActiveShield => _currentShield > 0.01f;

        public override void TakeDamage(int amount)
        {
            TakeDamage(amount, 1f);
        }

        public override int TakeDamage(int amount, float shieldMultiplier)
        {
            if (IsDead) return 0;
            // 二阶段过载变身瞬间短暂免伤演出
            if (_state == BossState.Overdrive) return 0;

            _lastDamagedTime = Time.time;
            IsShieldRegenerating = false;
            TriggerHitFlash();

            float mult = Mathf.Max(1f, shieldMultiplier);
            float baseRem = amount;
            float displayedTotal = 0f;

            if (_currentShield > 0f)
            {
                float prevShield = _currentShield;
                float shieldPower = baseRem * mult;
                float absorbed = Mathf.Min(_currentShield, shieldPower);
                _currentShield -= absorbed;
                displayedTotal += absorbed;

                // 溢出到红血的部分按 1.0x 原始伤害结算，不白嫖破盾倍率
                float consumedBase = absorbed / mult;
                baseRem = Mathf.Max(0f, baseRem - consumedBase);

                if (prevShield > 0f && _currentShield <= 0.01f)
                {
                    _currentShield = 0f;
                    CyberAudio.PlayBossShieldBreak();
                    CyberHUD.SpawnFloatingBanner(transform.position + Vector3.up * 3.2f, "SHIELD BROKEN!", CyberMaterials.PaletteCyan);
                    if (PlayerTarget != null)
                    {
                        var pc = PlayerTarget.GetComponent<PlayerController>();
                        if (pc != null) pc.AddShake(0.14f);
                    }
                }
            }

            if (baseRem > 0.01f)
            {
                int hpDmg = Mathf.CeilToInt(baseRem);
                CurrentHp -= hpDmg;
                displayedTotal += hpDmg;
            }

            // 触发二阶段狂暴过载（血量 <= 50%）
            if (!IsPhase2 && CurrentHp > 0 && CurrentHp <= maxHp / 2)
            {
                EnterPhase2();
                return Mathf.RoundToInt(displayedTotal);
            }

            if (CurrentHp <= 0)
            {
                Die();
            }

            return Mathf.RoundToInt(displayedTotal);
        }

        private void EnterPhase2()
        {
            IsPhase2 = true;
            _state = BossState.Overdrive;
            _stateTimer = 0f;
            _actionFired = false;

            // 二阶段重装过载：回复 50% 护盾并加快移动与技能节奏
            _currentShield = Mathf.Max(_currentShield, maxShield * 0.5f);
            CyberAudio.PlayBossOverdrive();
            CyberHUD.SpawnFloatingBanner(transform.position + Vector3.up * 3.5f, "PHASE 2 · OVERDRIVE!", CyberMaterials.PaletteMagenta);

            if (PlayerTarget != null)
            {
                var pc = PlayerTarget.GetComponent<PlayerController>();
                if (pc != null) pc.AddShake(0.22f);
            }

            if (_anim != null && !string.IsNullOrEmpty(_overdriveClip))
            {
                _anim.CrossFade(_overdriveClip, 0.12f);
            }
        }

        private void Update()
        {
            if (IsDead || PlayerTarget == null || _cc == null) return;

            CleanupDeadDrones();
            UpdateBossShieldRegen();
            UpdateCoreLight();

            Vector3 toPlayer = PlayerTarget.position - transform.position;
            Vector3 flatToPlayer = new Vector3(toPlayer.x, 0f, toPlayer.z);
            float dist = flatToPlayer.magnitude;
            Vector3 dirToPlayer = dist > 0.01f ? flatToPlayer / dist : transform.forward;

            if (_cc.isGrounded && _verticalVelocity < 0f) _verticalVelocity = -2f;
            _verticalVelocity -= 24f * Time.deltaTime;

            Vector3 moveHoriz = Vector3.zero;
            float speedScale = IsPhase2 ? 1.25f : 1.0f;

            switch (_state)
            {
                case BossState.Approach:
                    FaceDirection(dirToPlayer, 5.5f * speedScale);
                    _attackCooldown -= Time.deltaTime;
                    _summonCooldown -= Time.deltaTime;

                    // 保持 4.8m 安全压迫距离，绝不穿进玩家摄像机
                    if (dist > 5.0f)
                    {
                        Vector3 steer = ComputeSteeredDirection(dirToPlayer);
                        moveHoriz = steer * (4.6f * speedScale);
                    }
                    else if (dist < 3.8f)
                    {
                        moveHoriz = -dirToPlayer * 2.5f;
                    }

                    if (_anim != null && !string.IsNullOrEmpty(_walkClip) && !_anim.IsPlaying(_walkClip))
                    {
                        _anim.CrossFade(_walkClip, 0.2f);
                    }

                    int droneCap = IsPhase2 ? 4 : 2;
                    if (_summonCooldown <= 0f && _summonedDrones.Count < droneCap)
                    {
                        StartSummonDrones();
                    }
                    else if (_attackCooldown <= 0f)
                    {
                        if (dist <= 11.5f && UnityEngine.Random.value < 0.55f)
                            StartSlash();
                        else
                            StartBarrage();
                    }
                    break;

                case BossState.Barrage:
                    FaceDirection(dirToPlayer, 9.0f);
                    _stateTimer += Time.deltaTime;
                    _barrageAimBlend = Mathf.MoveTowards(_barrageAimBlend, 1f, Time.deltaTime * 5.0f);

                    if (!_actionFired && _stateTimer >= 0.30f)
                    {
                        _actionFired = true;
                        FirePlasmaBarrage(IsPhase2 ? 7 : 5, IsPhase2 ? 23.5f : 19.5f);
                        CyberAudio.PlayShotgunBlast();
                        if (_shotgunFlashLight != null) _shotgunFlashLight.intensity = 7.0f;
                    }
                    // 第二发交错宽扇形重型霰弹轰击，逼迫玩家把握战术冲刺时机！
                    if (!_secondVolleyFired && _stateTimer >= 0.54f)
                    {
                        _secondVolleyFired = true;
                        FirePlasmaBarrage(IsPhase2 ? 7 : 4, IsPhase2 ? 25.0f : 20.5f, angleOffset: IsPhase2 ? 5.5f : 6.0f);
                        CyberAudio.PlayShotgunBlast();
                        if (_shotgunFlashLight != null) _shotgunFlashLight.intensity = 7.0f;
                    }

                    if (_stateTimer >= 0.80f)
                    {
                        _state = BossState.Approach;
                        _attackCooldown = IsPhase2 ? 0.82f : 1.25f;
                    }
                    break;

                case BossState.Slash:
                    _stateTimer += Time.deltaTime;
                    if (_stateTimer < 0.38f)
                    {
                        FaceDirection(dirToPlayer, 10f);
                        if (_coreLight != null) _coreLight.intensity = Mathf.Lerp(3f, 10f, _stateTimer / 0.38f);
                    }
                    else if (!_actionFired)
                    {
                        _actionFired = true;
                        CyberAudio.PlayBladeSlash();
                        FireBossSlashWave();
                    }

                    if (_stateTimer >= 0.38f && _stateTimer <= 0.56f && dist > 4.4f)
                    {
                        moveHoriz = transform.forward * (8.0f * speedScale);
                    }

                    if (_stateTimer >= 0.86f)
                    {
                        _state = BossState.Approach;
                        _attackCooldown = IsPhase2 ? 0.72f : 1.15f;
                    }
                    break;

                case BossState.Summon:
                    FaceDirection(dirToPlayer, 5f);
                    _stateTimer += Time.deltaTime;
                    if (!_actionFired && _stateTimer >= 0.36f)
                    {
                        _actionFired = true;
                        ExecuteDroneSummon();
                    }
                    if (_stateTimer >= 0.78f)
                    {
                        _state = BossState.Approach;
                        _summonCooldown = IsPhase2 ? 7.5f : 9.5f;
                        _attackCooldown = 0.75f;
                    }
                    break;

                case BossState.Overdrive:
                    FaceDirection(dirToPlayer, 6f);
                    _stateTimer += Time.deltaTime;
                    if (!_actionFired && _stateTimer >= 0.48f)
                    {
                        _actionFired = true;
                        ExecuteDroneSummon();
                        FirePlasmaBarrage(9, 20.0f);
                    }
                    if (_stateTimer >= 1.10f)
                    {
                        _state = BossState.Approach;
                        _attackCooldown = 0.85f;
                        _summonCooldown = 7.5f;
                    }
                    break;
            }

            Vector3 total = moveHoriz + Vector3.up * _verticalVelocity;
            MoveControllerSafe(_cc, total * Time.deltaTime);

            // 严格限制在 Boss 房内
            Vector3 p = transform.position;
            p.x = Mathf.Clamp(p.x, _bossBoundsX.x, _bossBoundsX.y);
            p.z = Mathf.Clamp(p.z, _bossBoundsZ.x, _bossBoundsZ.y);
            transform.position = p;

            if (_bossWalkPlayable.IsValid())
            {
                float moveMag = new Vector2(moveHoriz.x, moveHoriz.z).magnitude;
                _bossWalkPlayable.SetSpeed(moveMag > 0.3f ? (IsPhase2 ? 1.55f : 1.22f) : 0.35f);
            }

            if (_state != BossState.Barrage)
            {
                _barrageAimBlend = Mathf.MoveTowards(_barrageAimBlend, 0f, Time.deltaTime * 3.5f);
            }
            if (_shotgunFlashLight != null && _shotgunFlashLight.intensity > 0.01f)
            {
                _shotgunFlashLight.intensity = Mathf.MoveTowards(_shotgunFlashLight.intensity, 0f, Time.deltaTime * 60f);
            }
        }

        private void OnDestroy()
        {
            if (_bossGraph.IsValid()) _bossGraph.Destroy();
        }

        private void LateUpdate()
        {
            if (_mechAnimator == null) return;

            // 右臂随扫射平滑抬起六管加特林瞄准玩家，左臂持处刑战戟随技能蓄力劈砍！
            float aimPitch = Mathf.Lerp(-32f, -72f, _barrageAimBlend);
            if (_bossRightUpperArm != null) _bossRightUpperArm.localRotation *= Quaternion.Euler(aimPitch, Mathf.Lerp(12f, 4f, _barrageAimBlend), -14f);
            if (_bossRightLowerArm != null) _bossRightLowerArm.localRotation *= Quaternion.Euler(Mathf.Lerp(-32f, -14f, _barrageAimBlend), 0f, 0f);

            Quaternion halberdRot = Quaternion.Euler(-48f, 12f, -18f);
            if (_state == BossState.Slash)
            {
                if (_stateTimer < 0.38f)
                {
                    float t = Mathf.SmoothStep(0f, 1f, _stateTimer / 0.38f);
                    if (_bossLeftUpperArm != null) _bossLeftUpperArm.localRotation *= Quaternion.Euler(Mathf.Lerp(-28f, -118f, t), 0f, Mathf.Lerp(15f, -28f, t));
                    halberdRot = Quaternion.Slerp(Quaternion.Euler(-48f, 12f, -18f), Quaternion.Euler(-85f, -20f, 25f), t);
                }
                else
                {
                    float t = Mathf.Clamp01((_stateTimer - 0.38f) / 0.18f);
                    if (_bossLeftUpperArm != null) _bossLeftUpperArm.localRotation *= Quaternion.Euler(Mathf.Lerp(-118f, 38f, t), 0f, Mathf.Lerp(-28f, 35f, t));
                    halberdRot = Quaternion.Slerp(Quaternion.Euler(-85f, -20f, 25f), Quaternion.Euler(24f, 35f, -45f), t);
                }
            }
            else if (_bossLeftUpperArm != null)
            {
                _bossLeftUpperArm.localRotation *= Quaternion.Euler(-28f, -14f, 16f);
            }

            if (_cannonHolder != null && _bossRightHand != null)
            {
                _cannonHolder.position = _bossRightHand.position;
                float kickPitch = (_shotgunFlashLight != null && _shotgunFlashLight.intensity > 1f) ? -6.5f : 0f;
                float cannonPitch = Mathf.Lerp(14f, -2f, _barrageAimBlend) + kickPitch;
                _cannonHolder.rotation = transform.rotation * Quaternion.Euler(cannonPitch, -3f, 0f);
            }
            if (_halberdHolder != null && _bossLeftHand != null)
            {
                _halberdHolder.position = _bossLeftHand.position;
                _halberdHolder.rotation = transform.rotation * halberdRot;
            }
        }

        private void UpdateBossShieldRegen()
        {
            if (_currentShield < maxShield && Time.time - _lastDamagedTime >= shieldRegenDelay)
            {
                IsShieldRegenerating = true;
                _currentShield = Mathf.Min(maxShield, _currentShield + shieldRegenRate * Time.deltaTime);
            }
            else
            {
                IsShieldRegenerating = false;
            }
        }

        private void UpdateCoreLight()
        {
            bool shouldBeEnraged = IsPhase2 || _currentShield <= 0.01f;
            if (shouldBeEnraged != _showingEnragedVisual)
            {
                _showingEnragedVisual = shouldBeEnraged;
                ApplyVisualTheme(shouldBeEnraged ? EnemyVisualTheme.BossEnraged : EnemyVisualTheme.BossShielded);
                if (_reactorCoreRenderer != null)
                    _reactorCoreRenderer.sharedMaterial = shouldBeEnraged ? CyberMaterials.NeonCrimson : CyberMaterials.NeonCyan;
            }

            if (_coreLight == null || _state == BossState.Slash) return;
            Color targetCol = _currentShield > 0f && !IsPhase2
                ? CyberMaterials.PaletteCyan
                : (IsPhase2 ? CyberMaterials.PaletteCrimson : CyberMaterials.PaletteOrange);
            _coreLight.color = Color.Lerp(_coreLight.color, targetCol, Time.deltaTime * 6f);
            _coreLight.intensity = Mathf.Lerp(_coreLight.intensity, IsPhase2 ? 3.8f : 2.5f, Time.deltaTime * 5f);
        }

        private void StartBarrage()
        {
            _state = BossState.Barrage;
            _stateTimer = 0f;
            _actionFired = false;
            _secondVolleyFired = false;
            if (_anim != null && !string.IsNullOrEmpty(_barrageClip)) _anim.CrossFade(_barrageClip, 0.12f);
        }

        private void StartSlash()
        {
            _state = BossState.Slash;
            _stateTimer = 0f;
            _actionFired = false;
            if (_anim != null && !string.IsNullOrEmpty(_slashClip)) _anim.CrossFade(_slashClip, 0.12f);
        }

        private void StartSummonDrones()
        {
            _state = BossState.Summon;
            _stateTimer = 0f;
            _actionFired = false;
            if (_anim != null && !string.IsNullOrEmpty(_barrageClip)) _anim.CrossFade(_barrageClip, 0.12f);
        }

        private void FirePlasmaBarrage(int count, float speed, float angleOffset = 0f)
        {
            Vector3 origin = _launcherPoint != null ? _launcherPoint.position : (transform.position + Vector3.up * 2.0f + transform.forward * 1.2f);
            Vector3 baseDir = (PlayerTarget.position + Vector3.up * 1.0f - origin).normalized;
            float spreadStep = 11f;
            float startAngle = -spreadStep * (count - 1) * 0.5f + angleOffset;

            for (int i = 0; i < count; i++)
            {
                Vector3 dir = Quaternion.Euler(0f, startAngle + i * spreadStep, 0f) * baseDir;
                EnemyProjectile.Spawn(origin, dir, speed: speed, damage: 1, isTurret: true);
            }
        }

        private void FireBossSlashWave()
        {
            Vector3 origin = transform.position + Vector3.up * 1.25f + transform.forward * 1.8f;
            Vector3 flatDir = (PlayerTarget.position - transform.position);
            flatDir.y = 0f;
            Vector3 dir = flatDir.sqrMagnitude > 0.01f ? flatDir.normalized : transform.forward;

            // Boss 高速宽幅月牙剑气波（二阶段三连高速扇形月牙斩）
            PlasmaSlashWave.Spawn(origin, dir, speed: 23.5f, damage: 2);
            if (IsPhase2)
            {
                PlasmaSlashWave.Spawn(origin, Quaternion.Euler(0f, -18f, 0f) * dir, speed: 22.0f, damage: 2);
                PlasmaSlashWave.Spawn(origin, Quaternion.Euler(0f, 18f, 0f) * dir, speed: 22.0f, damage: 2);
            }
        }

        private void ExecuteDroneSummon()
        {
            CleanupDeadDrones();
            int cap = IsPhase2 ? 4 : 2;
            int available = cap - _summonedDrones.Count;
            if (available <= 0) return;

            // 1 阶段每次召唤 1~2 架（上限 2）；2 阶段翻倍，每次召唤 2~4 架（上限 4）
            int desired = IsPhase2 ? UnityEngine.Random.Range(2, 5) : UnityEngine.Random.Range(1, 3);
            int toSpawn = Mathf.Min(desired, available);

            CyberAudio.PlayDroneSummon();

            for (int i = 0; i < toSpawn; i++)
            {
                float angle = (360f / Mathf.Max(1, toSpawn)) * i + UnityEngine.Random.Range(-20f, 20f);
                Vector3 offset = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * 5.2f;
                Vector3 spawnPos = transform.position + offset;
                spawnPos.x = Mathf.Clamp(spawnPos.x, _bossBoundsX.x + 2f, _bossBoundsX.y - 2f);
                spawnPos.z = Mathf.Clamp(spawnPos.z, _bossBoundsZ.x + 2f, _bossBoundsZ.y - 2f);
                spawnPos.y = 3.8f;

                var go = new GameObject("BossSummonedDrone");
                go.transform.position = spawnPos;
                var drone = go.AddComponent<HoverDrone>();
                drone.boundsX = _bossBoundsX;
                drone.boundsZ = _bossBoundsZ;
                drone.hoverHeight = 3.6f;
                drone.fireInterval = IsPhase2 ? 1.25f : 1.45f;
                drone.moveSpeed = 5.0f;
                drone.Initialize(PlayerTarget);

                _summonedDrones.Add(drone);
                OnDroneSummoned?.Invoke(drone);
            }
        }

        private void CleanupDeadDrones()
        {
            for (int i = _summonedDrones.Count - 1; i >= 0; i--)
            {
                if (_summonedDrones[i] == null) _summonedDrones.RemoveAt(i);
            }
        }

        private Vector3 ComputeSteeredDirection(Vector3 desiredDir)
        {
            Vector3 probeOrigin = transform.position + Vector3.up * 1.4f;
            if (Physics.Raycast(probeOrigin, desiredDir, out RaycastHit hit, 3.2f))
            {
                if (hit.collider.GetComponentInParent<PlayerHealth>() == null &&
                    hit.collider.GetComponentInParent<EnemyBase>() == null &&
                    !hit.collider.isTrigger)
                {
                    Vector3 side = Vector3.Cross(Vector3.up, desiredDir) * _steerSign;
                    return (desiredDir * 0.35f + side * 0.95f).normalized;
                }
            }
            return desiredDir;
        }

        private void FaceDirection(Vector3 flatDir, float speed)
        {
            if (flatDir.sqrMagnitude < 0.001f) return;
            Quaternion targetRot = Quaternion.LookRotation(flatDir);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * speed);
        }

        protected override void Die()
        {
            // Boss 死亡时连环三段震撼爆裂，并清除所有召唤无人机！
            Vector3 center = transform.position + Vector3.up * 1.8f;
            EnemyDeathEffect.Spawn(center, true);
            EnemyDeathEffect.Spawn(center + new Vector3(1.1f, 0.8f, 0.5f), false);
            EnemyDeathEffect.Spawn(center + new Vector3(-1.1f, -0.4f, -0.5f), true);

            foreach (var d in _summonedDrones)
            {
                if (d != null) Destroy(d.gameObject);
            }
            _summonedDrones.Clear();

            base.Die();
        }
    }
}
