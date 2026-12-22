using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace CyberKnight
{
    /// <summary>
    /// 2 号厅镇场精英怪「VULCAN 重装加特林精英」（体型 1.52x ≈ 2.78m，明显高于普通怪、略小于 Boss）：
    /// - 右手持玩家 Tripo 3D 定制生成的重型六管加特林 BossMinigunHeavy.fbx；
    /// - 拥有 150 点可恢复能量护盾（霰弹枪享 1.5x 破盾倍率！）；
    /// - 战斗节奏：稳步压进至中距 -> 抬枪预热 0.40s -> 10 发全自动加特林横扫连射！
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class CyberGatlingElite : EnemyBase
    {
        public int maxShield = 150;
        public float shieldRegenDelay = 5.0f;
        public float shieldRegenRate = 22f;
        public float moveSpeed = 3.1f;
        public Vector2 boundsX = new Vector2(-13.2f, 13.2f);
        public Vector2 boundsZ = new Vector2(38.0f, 70.0f);

        public override bool HasActiveShield => _currentShield > 0.01f;
        public override bool UsesShield => true;
        public override float ShieldNormalized => maxShield > 0 ? Mathf.Clamp01(_currentShield / maxShield) : 0f;
        public override Vector3 HealthBarWorldPos => transform.position + Vector3.up * 3.15f;
        protected override EnemyVisualTheme VisualTheme => EnemyVisualTheme.BladerCrimson;

        private enum EliteState { Advance, SpinUpSweep }
        private EliteState _state = EliteState.Advance;
        private float _stateTimer;
        private float _attackCooldown = 1.6f;
        private float _shotTimer;
        private int _shotsFired;
        private bool _spinCuePlayed;
        private float _aimBlend;

        private float _currentShield;
        private float _lastDamagedTime = -99f;
        private float _verticalVelocity;
        private float _steerSign = 1f;

        private CharacterController _cc;
        private Animator _animator;
        private PlayableGraph _graph;
        private AnimationClipPlayable _walkPlayable;
        private Transform _rightUpperArm, _rightLowerArm, _rightHand;
        private Transform _gunHolder;
        private Transform _muzzlePoint;
        private Light _muzzleLight;
        private Light _eliteBeaconLight;

        public void SetArenaBounds(Vector2 bx, Vector2 bz)
        {
            boundsX = bx;
            boundsZ = bz;
        }

        protected override void BuildModel()
        {
            maxHp = 360;
            CurrentHp = maxHp;
            _currentShield = maxShield;

            _cc = GetComponent<CharacterController>();
            _cc.height = 2.85f;
            _cc.radius = 0.78f;
            _cc.center = new Vector3(0f, 1.425f, 0f);
            _cc.slopeLimit = 45f;
            _cc.stepOffset = 0.45f;

            var cat = SciFiAssetCatalog.Load();
            Transform spineBone = null;
            Transform headBone = null;

            if (cat != null && cat.guardModel != null)
            {
                var model = Instantiate(cat.guardModel, transform);
                model.name = "GatlingEliteBody";
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                // 显著高于普通怪（1.18~1.32x），但小于 Boss AEGIS-09（1.92x）
                model.transform.localScale = Vector3.one * 1.52f;

                _animator = model.GetComponent<Animator>();
                if (_animator != null)
                {
                    _animator.applyRootMotion = false;
                    if (_animator.isHuman)
                    {
                        spineBone = _animator.GetBoneTransform(HumanBodyBones.Chest) ?? _animator.GetBoneTransform(HumanBodyBones.Spine);
                        headBone = _animator.GetBoneTransform(HumanBodyBones.Head);
                        _rightUpperArm = _animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
                        _rightLowerArm = _animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
                        _rightHand = _animator.GetBoneTransform(HumanBodyBones.RightHand);
                    }

                    AnimationClip walkClip = cat.luWalkClip != null ? cat.luWalkClip : cat.adamWalkClip;
                    if (walkClip != null)
                    {
                        _graph = PlayableGraph.Create("GatlingEliteGraph");
                        _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
                        _walkPlayable = AnimationClipPlayable.Create(_graph, walkClip);
                        _walkPlayable.SetSpeed(0.95f);
                        var output = AnimationPlayableOutput.Create(_graph, "EliteAnimOut", _animator);
                        output.SetSourcePlayable(_walkPlayable);
                        _graph.Play();
                    }
                }
            }
            else
            {
                CreatePart("BodyFallback", PrimitiveType.Capsule, transform, new Vector3(0f, 1.4f, 0f), new Vector3(1.1f, 1.35f, 1.1f), CyberMaterials.PillarMat, keepCollider: true);
            }

            // 挂载玩家 Tripo 3D 定制生成的重型六管加特林 (BossMinigunHeavy.fbx，实测包围盒自动归一化 1.95m 长！)
            _gunHolder = new GameObject("EliteHeavyMinigunHolder").transform;
            _gunHolder.SetParent(transform, false);
            _gunHolder.localPosition = new Vector3(0.68f, 1.62f, 0.42f);
            _steerSign = UnityEngine.Random.value > 0.5f ? 1f : -1f;

            var tripoGun = CyberModelLoader.InstantiateTripoNormalized(
                "BossMinigunHeavy", _gunHolder,
                targetSize: 1.95f,
                matchHeightElseLength: false,
                alignFeetToZero: false,
                localOffset: new Vector3(0f, -0.05f, 0.55f),
                localEuler: new Vector3(180f, -90f, 0f));

            if (tripoGun == null)
            {
                CyberModelLoader.TryInstantiate("BossMinigun", _gunHolder, new Vector3(0f, -0.05f, 0.28f), Vector3.zero, Vector3.one * 1.18f);
            }

            var muzObj = new GameObject("EliteMinigunMuzzle");
            muzObj.transform.SetParent(_gunHolder, false);
            muzObj.transform.localPosition = new Vector3(0f, 0.04f, 1.45f);
            _muzzlePoint = muzObj.transform;

            var flObj = new GameObject("EliteMinigunFlash");
            flObj.transform.SetParent(muzObj.transform, false);
            _muzzleLight = flObj.AddComponent<Light>();
            _muzzleLight.type = LightType.Point;
            _muzzleLight.color = new Color(1.0f, 0.56f, 0.14f);
            _muzzleLight.range = 8.5f;
            _muzzleLight.intensity = 0f;
            _muzzleLight.shadows = LightShadows.None;

            // 胸甲与头部双 2.0x 暴击弱点
            var chestWp = spineBone != null
                ? WeakpointHitbox.Attach(this, spineBone, new Vector3(0f, 0.20f, 0.22f), 0.34f)
                : WeakpointHitbox.Attach(this, transform, new Vector3(0f, 1.85f, 0.42f), 0.34f);
            chestWp.critMultiplier = 2.0f;

            var headWp = headBone != null
                ? WeakpointHitbox.Attach(this, headBone, new Vector3(0f, 0.12f, 0.08f), 0.26f)
                : WeakpointHitbox.Attach(this, transform, new Vector3(0f, 2.52f, 0.14f), 0.26f);
            headWp.critMultiplier = 2.0f;

            // 精英专属肩背赤红警示光点（一眼分辨为 2 号厅重装精英！）
            var beaconObj = new GameObject("EliteShoulderBeacon");
            beaconObj.transform.SetParent(transform, false);
            beaconObj.transform.localPosition = new Vector3(-0.38f, 2.55f, -0.18f);
            _eliteBeaconLight = beaconObj.AddComponent<Light>();
            _eliteBeaconLight.type = LightType.Point;
            _eliteBeaconLight.color = CyberMaterials.PaletteCrimson;
            _eliteBeaconLight.range = 7.5f;
            _eliteBeaconLight.intensity = 2.1f;
            _eliteBeaconLight.shadows = LightShadows.None;
        }

        public override void TakeDamage(int amount)
        {
            TakeDamage(amount, 1f);
        }

        public override int TakeDamage(int amount, float shieldMultiplier)
        {
            if (IsDead) return 0;

            _lastDamagedTime = Time.time;
            TriggerHitFlash();

            float mult = Mathf.Max(1f, shieldMultiplier);
            float baseRem = amount;
            float displayedTotal = 0f;

            if (_currentShield > 0f)
            {
                float prevShield = _currentShield;
                float absorbed = Mathf.Min(_currentShield, baseRem * mult);
                _currentShield -= absorbed;
                displayedTotal += absorbed;
                baseRem = Mathf.Max(0f, baseRem - absorbed / mult);

                if (prevShield > 0f && _currentShield <= 0.01f)
                {
                    _currentShield = 0f;
                    CyberAudio.PlayBossShieldBreak();
                    CyberHUD.SpawnFloatingBanner(transform.position + Vector3.up * 2.85f, "ELITE SHIELD BROKEN!", CyberUguiFactory.AccentTeal);
                }
            }

            if (baseRem > 0.01f)
            {
                int hpDmg = Mathf.CeilToInt(baseRem);
                CurrentHp -= hpDmg;
                displayedTotal += hpDmg;
            }

            if (CurrentHp <= 0)
            {
                Die();
            }

            return Mathf.RoundToInt(displayedTotal);
        }

        private void Update()
        {
            if (IsDead || PlayerTarget == null || _cc == null) return;

            if (_currentShield < maxShield && Time.time - _lastDamagedTime >= shieldRegenDelay)
            {
                _currentShield = Mathf.Min(maxShield, _currentShield + shieldRegenRate * Time.deltaTime);
            }

            if (_cc.isGrounded && _verticalVelocity < 0f) _verticalVelocity = -2f;
            _verticalVelocity -= 24f * Time.deltaTime;

            Vector3 toPlayer = PlayerTarget.position - transform.position;
            Vector3 flat = new Vector3(toPlayer.x, 0f, toPlayer.z);
            float dist = flat.magnitude;
            Vector3 dir = dist > 0.01f ? flat / dist : transform.forward;

            Vector3 moveHoriz = Vector3.zero;

            if (_state == EliteState.Advance)
            {
                _aimBlend = Mathf.MoveTowards(_aimBlend, 0f, Time.deltaTime * 3.5f);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 4.6f);

                if (dist > 14.5f) moveHoriz = ComputeSteeredDirection(dir) * moveSpeed;
                else if (dist < 7.5f) moveHoriz = ComputeSteeredDirection(-dir) * (moveSpeed * 0.45f);

                _attackCooldown -= Time.deltaTime;
                if (_attackCooldown <= 0f && dist < 36f)
                {
                    _state = EliteState.SpinUpSweep;
                    _stateTimer = 0f;
                    _shotTimer = 0f;
                    _shotsFired = 0;
                    _spinCuePlayed = false;
                }
            }
            else // SpinUpSweep
            {
                _stateTimer += Time.deltaTime;
                _aimBlend = Mathf.MoveTowards(_aimBlend, 1f, Time.deltaTime * 4.8f);
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 7.5f);

                if (!_spinCuePlayed && _stateTimer >= 0.04f)
                {
                    _spinCuePlayed = true;
                    CyberAudio.PlayRailChargeStart();
                }

                const int totalShots = 10;
                const float interval = 0.095f;
                if (_stateTimer >= 0.40f && _shotsFired < totalShots)
                {
                    _shotTimer -= Time.deltaTime;
                    if (_shotTimer <= 0f)
                    {
                        _shotTimer = interval;
                        FireMinigunSweepRound(_shotsFired, totalShots);
                        _shotsFired++;
                    }
                }

                if (_stateTimer >= 0.40f + totalShots * interval + 0.25f)
                {
                    _state = EliteState.Advance;
                    _attackCooldown = 2.8f;
                }
            }

            if (_walkPlayable.IsValid())
            {
                float speedMag = new Vector2(moveHoriz.x, moveHoriz.z).magnitude;
                _walkPlayable.SetSpeed(speedMag > 0.2f ? 1.0f : 0.25f);
            }

            if (_muzzleLight != null && _muzzleLight.intensity > 0.01f)
            {
                _muzzleLight.intensity = Mathf.MoveTowards(_muzzleLight.intensity, 0f, Time.deltaTime * 64f);
            }

            MoveControllerSafe(_cc, (moveHoriz + Vector3.up * _verticalVelocity) * Time.deltaTime);

            Vector3 p = transform.position;
            p.x = Mathf.Clamp(p.x, boundsX.x, boundsX.y);
            p.z = Mathf.Clamp(p.z, boundsZ.x, boundsZ.y);
            transform.position = p;
        }

        private void LateUpdate()
        {
            if (_animator == null) return;

            float aimPitch = Mathf.Lerp(-30f, -68f, _aimBlend);
            if (_rightUpperArm != null) _rightUpperArm.localRotation *= Quaternion.Euler(aimPitch, Mathf.Lerp(10f, 3f, _aimBlend), -12f);
            if (_rightLowerArm != null) _rightLowerArm.localRotation *= Quaternion.Euler(Mathf.Lerp(-30f, -14f, _aimBlend), 0f, 0f);

            if (_gunHolder != null && _rightHand != null)
            {
                _gunHolder.position = _rightHand.position;
                float kickPitch = (_muzzleLight != null && _muzzleLight.intensity > 1f) ? -2.4f : 0f;
                float gunPitch = Mathf.Lerp(12f, -2f, _aimBlend) + kickPitch;
                _gunHolder.rotation = transform.rotation * Quaternion.Euler(gunPitch, -2f, 0f);
            }
        }

        private void FireMinigunSweepRound(int shotIndex, int totalShots)
        {
            Vector3 origin = _muzzlePoint != null ? _muzzlePoint.position : (transform.position + Vector3.up * 1.75f + transform.forward * 1.4f);
            Vector3 baseDir = (PlayerTarget.position + Vector3.up * 1.0f - origin).normalized;
            float norm = totalShots > 1 ? (float)shotIndex / (totalShots - 1) : 0.5f;
            float sweepYaw = Mathf.Sin(norm * Mathf.PI * 2f) * 5.5f + UnityEngine.Random.Range(-1.5f, 1.5f);
            float jitterPitch = UnityEngine.Random.Range(-1.0f, 1.0f);
            Vector3 dir = Quaternion.Euler(jitterPitch, sweepYaw, 0f) * baseDir;

            EnemyProjectile.Spawn(origin, dir, speed: 24.0f, damage: 1, isTurret: true);
            CyberAudio.PlayBossMinigunShot();
            if (_muzzleLight != null) _muzzleLight.intensity = 5.5f;
        }

        protected override void Die()
        {
            Vector3 center = transform.position + Vector3.up * 1.4f;
            EnemyDeathEffect.Spawn(center, true);
            EnemyDeathEffect.Spawn(center + new Vector3(0.6f, 0.4f, 0.3f), false);
            base.Die();
        }

        private Vector3 ComputeSteeredDirection(Vector3 desiredDir)
        {
            Vector3 probeOrigin = transform.position + Vector3.up * 1.2f;
            if (Physics.Raycast(probeOrigin, desiredDir, out RaycastHit hit, 2.8f))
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
