using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace CyberKnight
{
    /// <summary>
    /// 2.4m 电影级 4K 赛博机械处刑兵（搭载 Unity 官方《Adam》骷髅面具机械人 + 2.5m 高压等离子电击长戟）：
    /// - 驱动原生 Humanoid 骨骼步伐（PlayableGraph 播放 Adam_Walk）+ LateUpdate 右臂蓄力高举与狂暴斜劈骨骼姿态；
    /// - 完整保留 4K 机械胸腔活塞与金属面具 PBR 贴图 + 猩红敌方 Fresnel 边缘轮廓光；
    /// - 头部骷髅白面具绑定 2 倍弱点暴击盒，绝不贴脸穿模。
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class CyberBlader : EnemyBase
    {
        public float chaseSpeed = 7.4f;
        public float stopDistance = 3.1f;
        public float attackTriggerRange = 4.6f;
        public int slashDamage = 2;
        private Vector2 _boundsX = new Vector2(-19.5f, 19.5f);
        private Vector2 _boundsZ = new Vector2(-22.5f, 16.5f);

        public override Vector3 HealthBarWorldPos => transform.position + Vector3.up * 2.65f;
        protected override EnemyVisualTheme VisualTheme => EnemyVisualTheme.BladerCrimson;

        private enum State { Chase, Attacking, Recover }
        private State _state = State.Chase;
        private float _stateTimer;
        private bool _hasFiredSlashWave;
        private float _verticalVelocity;
        private float _steerSign = 1f;

        private CharacterController _cc;
        private Animation _legacyAnim;
        private string _runClipName;
        private string _slashClipName;

        // Adam Humanoid PlayableGraph & 挥砍骨骼控制
        private Animator _adamAnimator;
        private PlayableGraph _playableGraph;
        private AnimationClipPlayable _walkPlayable;
        private Transform _boneSpine;
        private Transform _boneRightUpperArm;
        private Transform _boneRightLowerArm;
        private Transform _boneRightHand;
        private Transform _glaiveWorldHolder;
        private Light _bladeLight;

        protected override void BuildModel()
        {
            maxHp = 140;
            CurrentHp = maxHp;
            _steerSign = Random.value > 0.5f ? 1f : -1f;

            _cc = GetComponent<CharacterController>();
            _cc.height = 2.42f;
            _cc.radius = 0.65f;
            _cc.center = new Vector3(0f, 1.21f, 0f);
            _cc.slopeLimit = 48f;
            _cc.stepOffset = 0.45f;

            Transform headBone = null;
            Transform weaponParent = null;

            var cat = SciFiAssetCatalog.Load();
            if (cat != null && cat.adamModel != null)
            {
                // 实例化 Unity 官方电影级 4K 赛博机械人 Adam（1.83m × 1.32 = 2.41m 压迫感精英处刑官！）
                var adam = Instantiate(cat.adamModel, transform);
                adam.name = "AdamCyberEnforcer";
                adam.transform.localPosition = Vector3.zero;
                adam.transform.localRotation = Quaternion.identity;
                adam.transform.localScale = Vector3.one * 1.32f;

                _adamAnimator = adam.GetComponentInChildren<Animator>(true);
                if (_adamAnimator != null)
                {
                    _adamAnimator.applyRootMotion = false;
                    headBone = _adamAnimator.GetBoneTransform(HumanBodyBones.Head);
                    _boneSpine = _adamAnimator.GetBoneTransform(HumanBodyBones.UpperChest) ?? _adamAnimator.GetBoneTransform(HumanBodyBones.Chest);
                    _boneRightUpperArm = _adamAnimator.GetBoneTransform(HumanBodyBones.RightUpperArm);
                    _boneRightLowerArm = _adamAnimator.GetBoneTransform(HumanBodyBones.RightLowerArm);
                    _boneRightHand = _adamAnimator.GetBoneTransform(HumanBodyBones.RightHand);
                    weaponParent = _boneRightHand;

                    if (cat.adamWalkClip != null)
                    {
                        _playableGraph = PlayableGraph.Create("AdamEnforcerWalkGraph");
                        _playableGraph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
                        _walkPlayable = AnimationClipPlayable.Create(_playableGraph, cat.adamWalkClip);
                        _walkPlayable.SetSpeed(2.15f);
                        var output = AnimationPlayableOutput.Create(_playableGraph, "AnimOut", _adamAnimator);
                        output.SetSourcePlayable(_walkPlayable);
                        _playableGraph.Play();
                    }
                }

                // 挂载官方 Guard 高压电击长戟 + 等离子红热刃锋（采用角色世界空间同步手部坐标，100% 免疫 FBX 手指骨骼怪异局部轴向！）
                var glaiveHolder = new GameObject("ShockPilumHolder").transform;
                glaiveHolder.SetParent(transform, false);
                glaiveHolder.localPosition = new Vector3(0.42f, 1.25f, 0.35f);
                _glaiveWorldHolder = glaiveHolder;

                if (cat.guardShockPilum != null)
                {
                    var pilum = Instantiate(cat.guardShockPilum, glaiveHolder);
                    pilum.transform.localPosition = new Vector3(0f, 0f, 0.25f);
                    pilum.transform.localRotation = Quaternion.identity;
                    pilum.transform.localScale = Vector3.one * 0.92f;
                }

                var plasmaEdge = GameObject.CreatePrimitive(PrimitiveType.Cube);
                plasmaEdge.name = "CrimsonBladeCore";
                Destroy(plasmaEdge.GetComponent<Collider>());
                plasmaEdge.transform.SetParent(glaiveHolder, false);
                plasmaEdge.transform.localPosition = new Vector3(0f, 0f, 0.95f);
                plasmaEdge.transform.localScale = new Vector3(0.032f, 0.095f, 0.85f);
                var er = plasmaEdge.GetComponent<Renderer>();
                er.sharedMaterial = CyberMaterials.NeonCrimson;
                er.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                weaponParent = glaiveHolder;
            }
            else
            {
                var model = CyberModelLoader.TryInstantiate("CyberBlader", transform, Vector3.zero, Vector3.zero, Vector3.one);
                if (model != null)
                {
                    headBone = CyberModelLoader.FindChildRecursive(model.transform, "Head");
                    weaponParent = CyberModelLoader.FindChildRecursive(model.transform, "LowerArm_R");
                    _legacyAnim = model.GetComponent<Animation>();
                    if (_legacyAnim != null)
                    {
                        foreach (AnimationState st in _legacyAnim)
                        {
                            string lower = st.name.ToLowerInvariant();
                            if (lower.Contains("run")) { _runClipName = st.name; st.wrapMode = WrapMode.Loop; st.speed = 1.25f; }
                            else if (lower.Contains("slash")) { _slashClipName = st.name; st.wrapMode = WrapMode.Once; }
                        }
                        if (!string.IsNullOrEmpty(_runClipName)) _legacyAnim.Play(_runClipName);
                    }
                }
            }

            if (headBone != null)
                WeakpointHitbox.Attach(this, headBone, new Vector3(0f, 0.10f, 0.04f), 0.28f);
            else
                WeakpointHitbox.Attach(this, transform, new Vector3(0f, 2.15f, 0f), 0.34f);

            var lightObj = new GameObject("BladeGlowLight");
            lightObj.transform.SetParent(weaponParent != null ? weaponParent : transform, false);
            lightObj.transform.localPosition = weaponParent != null ? new Vector3(0f, 0.25f, 0.55f) : new Vector3(0.55f, 1.4f, 0.8f);
            _bladeLight = lightObj.AddComponent<Light>();
            _bladeLight.type = LightType.Point;
            _bladeLight.color = CyberMaterials.PaletteCrimson;
            _bladeLight.range = 6.5f;
            _bladeLight.intensity = 1.8f;
        }

        private void OnDestroy()
        {
            if (_playableGraph.IsValid())
            {
                _playableGraph.Destroy();
            }
        }

        private void Update()
        {
            if (PlayerTarget == null || _cc == null) return;

            Vector3 toPlayer = PlayerTarget.position - transform.position;
            Vector3 flatToPlayer = new Vector3(toPlayer.x, 0f, toPlayer.z);
            float dist = flatToPlayer.magnitude;
            Vector3 dirToPlayer = dist > 0.01f ? flatToPlayer / dist : transform.forward;

            if (_cc.isGrounded && _verticalVelocity < 0f) _verticalVelocity = -2f;
            _verticalVelocity -= 24f * Time.deltaTime;

            Vector3 moveHoriz = Vector3.zero;

            switch (_state)
            {
                case State.Chase:
                    FaceDirection(dirToPlayer, 8.5f);
                    if (dist > stopDistance)
                    {
                        Vector3 moveDir = ComputeSteeredDirection(dirToPlayer);
                        moveHoriz = moveDir * chaseSpeed;
                    }
                    else if (dist < stopDistance - 0.8f)
                    {
                        moveHoriz = -dirToPlayer * 3.5f;
                    }

                    if (_walkPlayable.IsValid()) _walkPlayable.SetSpeed(moveHoriz.sqrMagnitude > 0.5f ? 2.15f : 0.4f);
                    if (_legacyAnim != null && !string.IsNullOrEmpty(_runClipName) && !_legacyAnim.IsPlaying(_runClipName))
                        _legacyAnim.CrossFade(_runClipName, 0.15f);

                    if (_bladeLight != null) _bladeLight.intensity = Mathf.Lerp(_bladeLight.intensity, 1.8f, Time.deltaTime * 8f);

                    if (dist <= attackTriggerRange && Mathf.Abs(toPlayer.y) < 2.6f)
                    {
                        StartSlashAttack();
                    }
                    break;

                case State.Attacking:
                    _stateTimer += Time.deltaTime;
                    if (_walkPlayable.IsValid()) _walkPlayable.SetSpeed(0.35f);

                    if (_stateTimer < 0.40f)
                    {
                        FaceDirection(dirToPlayer, 10f);
                        if (_bladeLight != null) _bladeLight.intensity = Mathf.Lerp(2.2f, 9.5f, _stateTimer / 0.40f);
                    }
                    else if (!_hasFiredSlashWave)
                    {
                        _hasFiredSlashWave = true;
                        CyberAudio.PlayBladeSlash();
                        SpawnPlasmaSlashWave();
                    }

                    if (_stateTimer >= 0.40f && _stateTimer <= 0.58f && dist > stopDistance - 0.3f)
                    {
                        moveHoriz = transform.forward * 5.0f;
                    }

                    if (_stateTimer >= 0.92f)
                    {
                        _state = State.Recover;
                        _stateTimer = 0.40f;
                    }
                    break;

                case State.Recover:
                    FaceDirection(dirToPlayer, 5f);
                    _stateTimer -= Time.deltaTime;
                    if (_bladeLight != null) _bladeLight.intensity = Mathf.Lerp(_bladeLight.intensity, 1.8f, Time.deltaTime * 8f);

                    if (_stateTimer <= 0f)
                    {
                        _state = State.Chase;
                        if (_legacyAnim != null && !string.IsNullOrEmpty(_runClipName))
                            _legacyAnim.CrossFade(_runClipName, 0.18f);
                    }
                    break;
            }

            moveHoriz += ComputeAllySeparation();
            MoveControllerSafe(_cc, (moveHoriz + Vector3.up * _verticalVelocity) * Time.deltaTime);
            Vector3 pos = transform.position;
            pos.x = Mathf.Clamp(pos.x, _boundsX.x, _boundsX.y);
            pos.z = Mathf.Clamp(pos.z, _boundsZ.x, _boundsZ.y);
            transform.position = pos;
        }

        public void SetArenaBounds(Vector2 bx, Vector2 bz)
        {
            _boundsX = bx;
            _boundsZ = bz;
        }

        private void LateUpdate()
        {
            if (_adamAnimator == null || _boneRightUpperArm == null || _boneRightLowerArm == null) return;

            Quaternion glaiveLocalRot = Quaternion.Euler(-28f, -10f, 12f);

            if (_state == State.Chase)
            {
                _boneRightUpperArm.localRotation *= Quaternion.Euler(-28f, 18f, -15f);
                _boneRightLowerArm.localRotation *= Quaternion.Euler(-32f, 0f, 0f);
                glaiveLocalRot = Quaternion.Euler(-32f, -8f, 14f);
            }
            else if (_state == State.Attacking)
            {
                if (_stateTimer < 0.40f)
                {
                    float t = Mathf.SmoothStep(0f, 1f, _stateTimer / 0.40f);
                    if (_boneSpine != null) _boneSpine.localRotation *= Quaternion.Euler(Mathf.Lerp(0f, -16f, t), Mathf.Lerp(0f, 22f, t), 0f);
                    _boneRightUpperArm.localRotation *= Quaternion.Euler(Mathf.Lerp(-28f, -115f, t), Mathf.Lerp(18f, -20f, t), Mathf.Lerp(-15f, 32f, t));
                    _boneRightLowerArm.localRotation *= Quaternion.Euler(Mathf.Lerp(-32f, -18f, t), 0f, 0f);
                    glaiveLocalRot = Quaternion.Slerp(Quaternion.Euler(-32f, -8f, 14f), Quaternion.Euler(-78f, 18f, -25f), t);
                }
                else
                {
                    float t = Mathf.Clamp01((_stateTimer - 0.40f) / 0.18f);
                    float ease = 1f - Mathf.Pow(1f - t, 3f);
                    if (_boneSpine != null) _boneSpine.localRotation *= Quaternion.Euler(Mathf.Lerp(-16f, 20f, ease), Mathf.Lerp(22f, -28f, ease), 0f);
                    _boneRightUpperArm.localRotation *= Quaternion.Euler(Mathf.Lerp(-115f, 42f, ease), Mathf.Lerp(-20f, 38f, ease), Mathf.Lerp(32f, -40f, ease));
                    _boneRightLowerArm.localRotation *= Quaternion.Euler(Mathf.Lerp(-18f, -8f, ease), 0f, 0f);
                    glaiveLocalRot = Quaternion.Slerp(Quaternion.Euler(-78f, 18f, -25f), Quaternion.Euler(22f, -38f, 48f), ease);
                }
            }
            else if (_state == State.Recover)
            {
                float t = Mathf.Clamp01(1f - _stateTimer / 0.40f);
                _boneRightUpperArm.localRotation *= Quaternion.Euler(Mathf.Lerp(42f, -28f, t), Mathf.Lerp(38f, 18f, t), Mathf.Lerp(-40f, -15f, t));
                _boneRightLowerArm.localRotation *= Quaternion.Euler(Mathf.Lerp(-8f, -32f, t), 0f, 0f);
                glaiveLocalRot = Quaternion.Slerp(Quaternion.Euler(22f, -38f, 48f), Quaternion.Euler(-32f, -8f, 14f), t);
            }

            if (_glaiveWorldHolder != null && _boneRightHand != null)
            {
                _glaiveWorldHolder.position = _boneRightHand.position;
                _glaiveWorldHolder.rotation = transform.rotation * glaiveLocalRot;
            }
        }

        private void StartSlashAttack()
        {
            _state = State.Attacking;
            _stateTimer = 0f;
            _hasFiredSlashWave = false;
            if (_legacyAnim != null && !string.IsNullOrEmpty(_slashClipName))
            {
                _legacyAnim[_slashClipName].time = 0f;
                _legacyAnim.CrossFade(_slashClipName, 0.08f);
            }
        }

        private void SpawnPlasmaSlashWave()
        {
            Vector3 origin = transform.position + Vector3.up * 1.15f + transform.forward * 1.35f;
            Vector3 flatDir = PlayerTarget.position - transform.position;
            flatDir.y = 0f;
            Vector3 dir = flatDir.sqrMagnitude > 0.01f ? flatDir.normalized : transform.forward;
            PlasmaSlashWave.Spawn(origin, dir, speed: 19.5f, damage: slashDamage);
        }

        private Vector3 ComputeSteeredDirection(Vector3 desiredDir)
        {
            Vector3 probe = transform.position + Vector3.up * 1.1f;
            if (Physics.Raycast(probe, desiredDir, out RaycastHit hit, 2.4f))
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

        private Vector3 ComputeAllySeparation()
        {
            Vector3 push = Vector3.zero;
            foreach (var other in FindObjectsOfType<CyberBlader>())
            {
                if (other == this) continue;
                Vector3 diff = transform.position - other.transform.position;
                diff.y = 0f;
                float d = diff.magnitude;
                if (d > 0.01f && d < 2.3f)
                {
                    push += (diff / d) * ((2.3f - d) * 4.5f);
                }
            }
            return push;
        }

        private void FaceDirection(Vector3 flatDir, float turnSpeed)
        {
            if (flatDir.sqrMagnitude < 0.001f) return;
            Quaternion targetRot = Quaternion.LookRotation(flatDir);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * turnSpeed);
        }
    }

    /// <summary>
    /// 真·HDR 半透明渐变等离子月牙刀芒（使用 CyberEnergyAdd 着色器 + 柔光流尾，彻底告别不透明硬块）。
    /// </summary>
    public class PlasmaSlashWave : MonoBehaviour
    {
        private Vector3 _dir;
        private float _speed;
        private int _damage;
        private float _life = 0.44f;
        private bool _hitPlayer;

        public static void Spawn(Vector3 position, Vector3 direction, float speed, int damage)
        {
            var root = new GameObject("PlasmaSlashWave");
            root.transform.position = position;
            root.transform.rotation = Quaternion.LookRotation(direction);

            Material coreBladeMat = CyberMaterials.GetEnergyBeamMat(new Color(2.6f, 0.22f, 0.38f, 0.95f), coreBoost: 1.8f);
            Material wingBladeMat = CyberMaterials.GetEnergyBeamMat(new Color(2.2f, 0.48f, 0.12f, 0.85f), coreBoost: 1.2f);

            BuildBladeSegment(root.transform, Vector3.zero, Vector3.zero, new Vector3(1.65f, 0.10f, 0.42f), coreBladeMat);
            BuildBladeSegment(root.transform, new Vector3(-1.12f, 0f, -0.28f), new Vector3(0f, 24f, 0f), new Vector3(1.15f, 0.08f, 0.30f), wingBladeMat);
            BuildBladeSegment(root.transform, new Vector3(1.12f, 0f, -0.28f), new Vector3(0f, -24f, 0f), new Vector3(1.15f, 0.08f, 0.30f), wingBladeMat);

            var trail = root.AddComponent<TrailRenderer>();
            trail.time = 0.16f;
            trail.startWidth = 2.4f;
            trail.endWidth = 0.2f;
            trail.material = CyberMaterials.GetEnergyBeamMat(new Color(1.8f, 0.14f, 0.28f, 0.55f), coreBoost: 0.4f);
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var col = root.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.size = new Vector3(3.1f, 0.85f, 0.85f);

            var rb = root.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.isKinematic = true;

            var l = root.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = CyberMaterials.PaletteCrimson;
            l.range = 6.5f;
            l.intensity = 2.8f;

            var wave = root.AddComponent<PlasmaSlashWave>();
            wave._dir = direction.normalized;
            wave._speed = speed;
            wave._damage = damage;
        }

        private static void BuildBladeSegment(Transform parent, Vector3 pos, Vector3 euler, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        private void Update()
        {
            transform.position += _dir * (_speed * Time.deltaTime);
            transform.localScale = Vector3.Lerp(transform.localScale, new Vector3(1.38f, 0.55f, 1.1f), Time.deltaTime * 4f);
            _life -= Time.deltaTime;
            if (_life <= 0f) Destroy(gameObject);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<EnemyBase>() != null) return;
            if (other.GetComponentInParent<EnemyProjectile>() != null || other.GetComponent<PlasmaSlashWave>() != null) return;

            var ph = other.GetComponentInParent<PlayerHealth>();
            if (ph != null && !_hitPlayer)
            {
                _hitPlayer = true;
                ph.TakeDamage(_damage);
                Destroy(gameObject);
                return;
            }

            if (!other.isTrigger) Destroy(gameObject);
        }
    }
}
