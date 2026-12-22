using System.Collections;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace CyberKnight
{
    /// <summary>
    /// 盾兵前方定向能量盾受击碰撞体：
    /// 普通武器会被正面格挡并削盾，霰弹枪 1.5x 破盾，蓄力轨道炮直接穿透，冲刺绕后打背部核心享 2.0x 暴击！
    /// </summary>
    public class AegisShieldHitbox : MonoBehaviour
    {
        public CyberAegisGuard owner;
    }

    /// <summary>
    /// 全新机制精英敌人「AEGIS 重装能量盾兵」：
    /// - 持厚重正面定向能量盾稳步推进，正面格挡手枪/步枪火力；
    /// - 三大反制解法：
    ///   1. 霰弹枪 1.5x 破盾重击（碎盾触发硬直 0.9s）；
    ///   2. 蓄力电磁轨炮（>=1.0s）无视盾面直接贯穿！
    ///   3. 战术冲刺绕后点射背部暴露的 2.0x 能量核心弱点（或高精爆头）！
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class CyberAegisGuard : EnemyBase
    {
        public int maxFrontShield = 110;
        public float moveSpeed = 3.2f;
        public float fireInterval = 1.85f;
        public Vector2 boundsX = new Vector2(-14f, 14f);
        public Vector2 boundsZ = new Vector2(37.5f, 70.5f);

        public bool IsFrontShieldActive => !IsDead && _frontShieldHp > 0.01f;
        public override bool HasActiveShield => IsFrontShieldActive;
        public override bool UsesShield => true;
        public override float ShieldNormalized => maxFrontShield > 0 ? Mathf.Clamp01(_frontShieldHp / maxFrontShield) : 0f;
        public override Vector3 HealthBarWorldPos => transform.position + Vector3.up * 2.55f;
        protected override EnemyVisualTheme VisualTheme => EnemyVisualTheme.TurretOrange;

        private float _frontShieldHp;
        private float _staggerTimer;
        private float _fireTimer;
        private float _verticalVelocity;
        private bool _isFiringBurst;

        private CharacterController _cc;
        private Animator _animator;
        private PlayableGraph _graph;
        private AnimationClipPlayable _walkPlayable;
        private GameObject _shieldRoot;
        private Collider _shieldCollider;
        private Transform _muzzlePoint;
        private Transform _visualRoot;
        private Vector3 _visualBasePos;
        private Quaternion _visualBaseRot = Quaternion.Euler(-90f, 90f, 0f);
        private float _walkPhase;
        private float _steerSign = 1f;

        public void SetArenaBounds(Vector2 bx, Vector2 bz)
        {
            boundsX = bx;
            boundsZ = bz;
        }

        protected override void BuildModel()
        {
            maxHp = 135;
            CurrentHp = maxHp;
            _frontShieldHp = maxFrontShield;
            _fireTimer = UnityEngine.Random.Range(0.75f, 1.4f);

            _cc = GetComponent<CharacterController>();
            _cc.height = 2.15f;
            _cc.radius = 0.55f;
            _cc.center = new Vector3(0f, 1.075f, 0f);
            _cc.slopeLimit = 45f;
            _cc.stepOffset = 0.4f;

            var cat = SciFiAssetCatalog.Load();
            Transform headBone = null;

            // 优先使用玩家 Tripo 3D 定制生成的重装盾兵身体 (CyberAegisGuardBody.fbx，实测包围盒自动归一化 2.28m 贴地！)
            var tripoBody = CyberModelLoader.InstantiateTripoNormalized(
                "CyberAegisGuardBody", transform,
                targetSize: 2.28f,
                matchHeightElseLength: true,
                alignFeetToZero: true,
                localOffset: Vector3.zero,
                localEuler: new Vector3(-90f, 90f, 0f));

            if (tripoBody != null)
            {
                _visualRoot = tripoBody.transform;
                _visualBasePos = tripoBody.transform.localPosition;
                _visualBaseRot = tripoBody.transform.localRotation;
                _steerSign = UnityEngine.Random.value > 0.5f ? 1f : -1f;
            }
            else if (cat != null && cat.guardModel != null)
            {
                var model = Instantiate(cat.guardModel, transform);
                model.name = "AegisGuardVisual";
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                model.transform.localScale = Vector3.one * 1.18f;

                _animator = model.GetComponent<Animator>();
                if (_animator != null)
                {
                    _animator.applyRootMotion = false;
                    if (_animator.isHuman)
                    {
                        headBone = _animator.GetBoneTransform(HumanBodyBones.Head);
                    }
                    AnimationClip walkClip = cat.luWalkClip != null ? cat.luWalkClip : cat.adamWalkClip;
                    if (walkClip != null)
                    {
                        _graph = PlayableGraph.Create("AegisGuardGraph");
                        _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
                        _walkPlayable = AnimationClipPlayable.Create(_graph, walkClip);
                        _walkPlayable.SetSpeed(0.92f);
                        var output = AnimationPlayableOutput.Create(_graph, "AegisAnimOut", _animator);
                        output.SetSourcePlayable(_walkPlayable);
                        _graph.Play();
                    }
                }
            }
            else
            {
                CreatePart("BodyFallback", PrimitiveType.Capsule, transform, new Vector3(0f, 1.05f, 0f), new Vector3(0.95f, 1.0f, 0.95f), CyberMaterials.PillarMat, keepCollider: true);
            }

            // 头部弱点（露在盾牌上缘，高手可精准爆头！）
            WeakpointHitbox headWp = headBone != null
                ? WeakpointHitbox.Attach(this, headBone, new Vector3(0f, 0.14f, 0.05f), 0.24f)
                : WeakpointHitbox.Attach(this, transform, new Vector3(0f, 2.02f, 0.06f), 0.24f);
            headWp.critMultiplier = 1.8f;

            // 背部暴露的 2.0x 过载能量核心弱点（贴合肩背动力背包反应堆，鼓励战术冲刺绕后处决！）
            var backCore = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            backCore.name = "AegisBackCoreGlow";
            Destroy(backCore.GetComponent<Collider>());
            backCore.transform.SetParent(transform, false);
            backCore.transform.localPosition = new Vector3(0f, 1.54f, -0.56f);
            backCore.transform.localScale = new Vector3(0.28f, 0.28f, 0.16f);
            var bcr = backCore.GetComponent<Renderer>();
            bcr.sharedMaterial = CyberMaterials.NeonOrange;
            bcr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var backWp = WeakpointHitbox.Attach(this, transform, new Vector3(0f, 1.54f, -0.58f), 0.34f);
            backWp.critMultiplier = 2.0f;

            // 右侧重型枪口点
            var muzzleObj = new GameObject("AegisMuzzle");
            muzzleObj.transform.SetParent(transform, false);
            muzzleObj.transform.localPosition = new Vector3(0.62f, 1.35f, 0.65f);
            _muzzlePoint = muzzleObj.transform;

            // 前方厚重定向能量防暴盾（独立碰撞体挂 AegisShieldHitbox）
            BuildDirectionalFrontShield();
        }

        private void BuildDirectionalFrontShield()
        {
            _shieldRoot = new GameObject("AegisFrontShield");
            _shieldRoot.transform.SetParent(transform, false);
            _shieldRoot.transform.localPosition = new Vector3(0f, 1.06f, 0.78f);

            // 半透明琥珀青能量盾面
            var panel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            panel.name = "EnergyShieldPanel";
            panel.transform.SetParent(_shieldRoot.transform, false);
            panel.transform.localPosition = Vector3.zero;
            panel.transform.localScale = new Vector3(1.52f, 1.72f, 0.08f);

            var panelRend = panel.GetComponent<Renderer>();
            Material shieldMat = CyberMaterials.GetEnergyBeamMat(new Color(1.0f, 0.56f, 0.16f, 0.34f), coreBoost: 0.9f);
            panelRend.sharedMaterial = shieldMat;
            panelRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var bc = panel.GetComponent<BoxCollider>();
            bc.isTrigger = false;
            _shieldCollider = bc;

            var hb = panel.AddComponent<AegisShieldHitbox>();
            hb.owner = this;

            // 钛合金防暴盾边框（强化重甲剪影）
            CreatePart("ShieldFrameTop", PrimitiveType.Cube, _shieldRoot.transform, new Vector3(0f, 0.88f, 0f), new Vector3(1.58f, 0.08f, 0.12f), CyberMaterials.PillarMat);
            CreatePart("ShieldFrameBot", PrimitiveType.Cube, _shieldRoot.transform, new Vector3(0f, -0.88f, 0f), new Vector3(1.58f, 0.08f, 0.12f), CyberMaterials.PillarMat);
            CreatePart("ShieldFrameL", PrimitiveType.Cube, _shieldRoot.transform, new Vector3(-0.78f, 0f, 0f), new Vector3(0.08f, 1.78f, 0.12f), CyberMaterials.PillarMat);
            CreatePart("ShieldFrameR", PrimitiveType.Cube, _shieldRoot.transform, new Vector3(0.78f, 0f, 0f), new Vector3(0.08f, 1.78f, 0.12f), CyberMaterials.PillarMat);
        }

        public int DamageFrontShield(float scaledDamage)
        {
            if (!IsFrontShieldActive) return 0;

            int dealt = Mathf.Max(1, Mathf.RoundToInt(scaledDamage));
            _frontShieldHp -= dealt;
            if (_frontShieldHp <= 0f)
            {
                _frontShieldHp = 0f;
                _staggerTimer = 0.92f;
                if (_shieldRoot != null) _shieldRoot.SetActive(false);
                if (_shieldCollider != null) _shieldCollider.enabled = false;
                CyberAudio.PlayBossShieldBreak();
                CyberHUD.SpawnFloatingBanner(transform.position + Vector3.up * 2.35f, "SHIELD SHATTERED!", CyberUguiFactory.AccentTeal);
            }
            else
            {
                CyberAudio.PlayEnemyHit();
            }
            return dealt;
        }

        private void Update()
        {
            if (IsDead || PlayerTarget == null || _cc == null) return;

            if (_cc.isGrounded && _verticalVelocity < 0f) _verticalVelocity = -2f;
            _verticalVelocity -= 24f * Time.deltaTime;

            Vector3 moveHoriz = Vector3.zero;
            if (_staggerTimer > 0f)
            {
                _staggerTimer -= Time.deltaTime;
                if (_walkPlayable.IsValid()) _walkPlayable.SetSpeed(0.1f);
            }
            else
            {
                Vector3 toPlayer = PlayerTarget.position - transform.position;
                Vector3 flat = new Vector3(toPlayer.x, 0f, toPlayer.z);
                float dist = flat.magnitude;
                Vector3 dir = dist > 0.01f ? flat / dist : transform.forward;

                // 缓慢稳重转身，让玩家有机会用战术冲刺绕到侧面/背后攻击弱点！
                float turnSpeed = IsFrontShieldActive ? 2.6f : 4.2f;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * turnSpeed);

                if (dist > 6.5f)
                {
                    moveHoriz = ComputeSteeredDirection(dir) * moveSpeed;
                }
                else if (dist < 4.2f)
                {
                    moveHoriz = ComputeSteeredDirection(-dir) * (moveSpeed * 0.4f);
                }

                float speedMag = new Vector2(moveHoriz.x, moveHoriz.z).magnitude;
                if (_walkPlayable.IsValid())
                {
                    _walkPlayable.SetSpeed(speedMag > 0.2f ? 0.95f : 0.22f);
                }
                if (_visualRoot != null)
                {
                    if (speedMag > 0.2f)
                    {
                        _walkPhase += Time.deltaTime * 6.5f;
                        _visualRoot.localPosition = _visualBasePos + new Vector3(0f, Mathf.Abs(Mathf.Sin(_walkPhase)) * 0.06f, 0f);
                        _visualRoot.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_walkPhase) * 2.8f) * _visualBaseRot;
                    }
                    else
                    {
                        _visualRoot.localPosition = Vector3.Lerp(_visualRoot.localPosition, _visualBasePos, Time.deltaTime * 8f);
                        _visualRoot.localRotation = Quaternion.Slerp(_visualRoot.localRotation, _visualBaseRot, Time.deltaTime * 8f);
                    }
                }

                _fireTimer -= Time.deltaTime;
                if (_fireTimer <= 0f && !_isFiringBurst && dist < 34f)
                {
                    _fireTimer = fireInterval;
                    StartCoroutine(FireThreeRoundBurst());
                }
            }

            MoveControllerSafe(_cc, (moveHoriz + Vector3.up * _verticalVelocity) * Time.deltaTime);

            Vector3 p = transform.position;
            p.x = Mathf.Clamp(p.x, boundsX.x, boundsX.y);
            p.z = Mathf.Clamp(p.z, boundsZ.x, boundsZ.y);
            transform.position = p;
        }

        private IEnumerator FireThreeRoundBurst()
        {
            _isFiringBurst = true;
            for (int i = 0; i < 3; i++)
            {
                if (IsDead || _staggerTimer > 0f || PlayerTarget == null) break;
                Vector3 origin = _muzzlePoint != null ? _muzzlePoint.position : (transform.position + Vector3.up * 1.35f + transform.forward * 0.7f);
                Vector3 aimDir = (PlayerTarget.position + Vector3.up * 1.0f - origin).normalized;
                EnemyProjectile.Spawn(origin, aimDir, speed: 18.5f, damage: 1, isTurret: true);
                CyberAudio.PlayRifleShot();
                yield return new WaitForSeconds(0.14f);
            }
            _isFiringBurst = false;
        }

        private Vector3 ComputeSteeredDirection(Vector3 desiredDir)
        {
            Vector3 probeOrigin = transform.position + Vector3.up * 1.1f;
            if (Physics.Raycast(probeOrigin, desiredDir, out RaycastHit hit, 2.6f))
            {
                if (hit.collider.GetComponentInParent<PlayerHealth>() == null &&
                    hit.collider.GetComponentInParent<EnemyBase>() == null &&
                    !hit.collider.isTrigger)
                {
                    Vector3 side = Vector3.Cross(Vector3.up, desiredDir) * _steerSign;
                    return (desiredDir * 0.3f + side * 0.95f).normalized;
                }
            }
            return desiredDir;
        }

        private void OnDestroy()
        {
            if (_graph.IsValid()) _graph.Destroy();
        }
    }
}
