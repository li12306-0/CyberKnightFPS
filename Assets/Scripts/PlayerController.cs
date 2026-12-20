using UnityEngine;

namespace CyberKnight
{
    /// <summary>
    /// 第一人称控制器（含 Blender 玩家骨骼动画、真暂停、右键瞄准、类原神同键长按跑/双按滑铲、走/跑/跳/高空落地音效）。
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("移动参数")]
        public float walkSpeed = 7.5f;
        public float sprintSpeed = 12.0f;
        public float adsMoveMultiplier = 0.72f;
        public float gravity = -24f;
        public float jumpHeight = 1.6f;

        [Header("战术冲刺参数")]
        public float slideSpeed = 21.5f;
        public float slideDuration = 0.24f;
        public float slideCooldown = 1.35f;
        public float normalHeight = 1.8f;
        public float slideHeight = 1.8f;

        [Header("视角参数")]
        public float slideTiltAngle = 7.5f;

        public Camera PlayerCamera { get; private set; }
        public bool IsPaused { get; private set; }
        public bool IsInMenuOverlay { get; private set; }
        public bool IsTitleCameraMode { get; private set; }
        public bool IsSliding { get; private set; }
        public bool IsSprinting { get; private set; }
        public bool IsAiming { get; private set; }
        public bool IsInvulnerable => IsSliding;
        public bool IsSkillCooldownSlowed { get; private set; }
        public float ActiveSlideCooldown => IsSkillCooldownSlowed ? slideCooldown * 1.5f : slideCooldown;
        public float SlideCooldownRemaining => Mathf.Max(0f, _slideCooldownTimer);
        public float SlideCooldownNormalized => ActiveSlideCooldown > 0f ? 1f - Mathf.Clamp01(_slideCooldownTimer / ActiveSlideCooldown) : 1f;

        private CharacterController _cc;
        private CyberPistol _weapon;
        private Transform _camHolder;
        private GameObject _playerBodyObj;
        private Animation _bodyAnim;
        private float _titleOrbitAngle;
        private string _idleClip, _walkClip, _runClip, _jumpClipName, _slideClip;

        private float _pitch;
        private Vector3 _velocity;
        private Vector3 _slideDir;
        private float _slideTimer;
        private float _slideCooldownTimer;
        private float _currentTilt;
        private float _shakeIntensity;
        private bool _isAlive = true;

        // 类原神同键长按跑 / 双按滑铲检测
        private float _lastSharedTapTime = -99f;
        private const float DoubleTapWindow = 0.32f;

        // 走/跑/高空落地音效追踪
        private float _stepTimer;
        private bool _wasGrounded = true;
        private float _airbornePeakY;
        private float _minAirVelY;

        private void Awake()
        {
            CyberSettings.EnsureLoaded();

            _cc = GetComponent<CharacterController>();
            _cc.height = normalHeight;
            _cc.radius = 0.4f;
            _cc.center = new Vector3(0f, normalHeight * 0.5f, 0f);

            var holderObj = new GameObject("CameraHolder");
            _camHolder = holderObj.transform;
            _camHolder.SetParent(transform, false);
            _camHolder.localPosition = new Vector3(0f, 1.55f, 0f);

            var camObj = new GameObject("PlayerCamera");
            camObj.tag = "MainCamera";
            camObj.transform.SetParent(_camHolder, false);
            PlayerCamera = camObj.AddComponent<Camera>();
            PlayerCamera.fieldOfView = CyberSettings.BaseFov;
            PlayerCamera.nearClipPlane = 0.05f;
            PlayerCamera.clearFlags = CameraClearFlags.SolidColor;
            PlayerCamera.backgroundColor = new Color(0.05f, 0.07f, 0.11f);
            camObj.AddComponent<AudioListener>();

            MountPlayerSkeleton();
        }

        private void MountPlayerSkeleton()
        {
            // 加载 Blender 玩家赛博骑士骨骼模型（略微后移 0.14m，低头可见自己奔跑/滑铲的装甲腿部，永不遮挡视线）
            var body = CyberModelLoader.TryInstantiate("CyberPlayer", transform, new Vector3(0f, 0f, -0.14f), Vector3.zero, Vector3.one);
            if (body == null) return;
            _playerBodyObj = body;

            _bodyAnim = body.GetComponent<Animation>();
            if (_bodyAnim != null)
            {
                foreach (AnimationState st in _bodyAnim)
                {
                    string lower = st.name.ToLowerInvariant();
                    if (lower.Contains("idle")) { _idleClip = st.name; st.wrapMode = WrapMode.Loop; }
                    else if (lower.Contains("walk")) { _walkClip = st.name; st.wrapMode = WrapMode.Loop; st.speed = 1.25f; }
                    else if (lower.Contains("run")) { _runClip = st.name; st.wrapMode = WrapMode.Loop; st.speed = 1.35f; }
                    else if (lower.Contains("jump")) { _jumpClipName = st.name; st.wrapMode = WrapMode.Loop; }
                    else if (lower.Contains("slide")) { _slideClip = st.name; st.wrapMode = WrapMode.Loop; }
                }
                if (!string.IsNullOrEmpty(_idleClip)) _bodyAnim.Play(_idleClip);
            }
        }

        private void Start()
        {
            _weapon = GetComponent<CyberPistol>();
            SetPaused(false);
            _airbornePeakY = transform.position.y;
        }

        public void SetAlive(bool alive)
        {
            _isAlive = alive;
            if (!alive)
            {
                IsSliding = false;
                IsSprinting = false;
                IsAiming = false;
                _slideTimer = 0f;
                _velocity = Vector3.zero;
                _shakeIntensity = 0f;
                CyberJuice.ResetTimeEffects();
                if (!IsPaused) Time.timeScale = 1f;
            }
        }

        public void ResetMotionState()
        {
            IsSliding = false;
            IsSprinting = false;
            IsAiming = false;
            _slideTimer = 0f;
            _slideCooldownTimer = 0f;
            _velocity = Vector3.zero;
            _shakeIntensity = 0f;
            _currentTilt = 0f;
            _pitch = 0f;
            _wasGrounded = true;
            _airbornePeakY = transform.position.y;
            _minAirVelY = 0f;
            CyberJuice.ResetTimeEffects();
            Time.timeScale = 1f;
        }

        public void AddShake(float intensity)
        {
            float scale = CyberSettings.AntiMotionSickness ? 0.18f : 1.0f;
            _shakeIntensity = Mathf.Min(0.45f, _shakeIntensity + intensity * scale);
        }

        public void SetSkillCooldownSlowed(bool slowed)
        {
            IsSkillCooldownSlowed = slowed;
        }

        public void SetMenuOverlay(bool open)
        {
            IsInMenuOverlay = open;
            if (open)
            {
                IsAiming = false;
                IsSliding = false;
                IsSprinting = false;
                _slideTimer = 0f;
                LockCursor(false);
            }
            else if (!IsPaused && !IsTitleCameraMode)
            {
                LockCursor(true);
            }
        }

        public void SetTitleCameraMode(bool active)
        {
            IsTitleCameraMode = active;
            IsInMenuOverlay = active;
            IsPaused = false;
            Time.timeScale = 1f;
            LockCursor(!active);

            if (_weapon == null) _weapon = GetComponent<CyberPistol>();
            if (_playerBodyObj != null) _playerBodyObj.SetActive(!active);
            if (_weapon != null) _weapon.SetWeaponVisible(!active);

            if (!active)
            {
                _camHolder.SetParent(transform, false);
                _camHolder.localPosition = new Vector3(0f, 1.55f, 0f);
                _camHolder.localRotation = Quaternion.identity;
                _pitch = 0f;
            }
        }

        public void SetPaused(bool paused)
        {
            if (IsTitleCameraMode) return;
            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
            LockCursor(!paused && !IsInMenuOverlay);
            if (paused) IsAiming = false;
        }

        public void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private void Update()
        {
            // 主菜单 3D 电影环绕镜头模式（在 42m 双层轨道空间站机库内平滑巡航，仰望星云玻璃天窗与巨型换气涡轮）
            if (IsTitleCameraMode)
            {
                _titleOrbitAngle += Time.deltaTime * 10f;
                float rad = _titleOrbitAngle * Mathf.Deg2Rad;
                Vector3 orbitPos = new Vector3(Mathf.Sin(rad) * 11.5f, 4.1f + Mathf.Sin(Time.time * 0.6f) * 0.35f, -3.0f + Mathf.Cos(rad) * 13.0f);
                _camHolder.position = orbitPos;
                _camHolder.LookAt(new Vector3(0f, 2.3f, -3.0f));
                PlayerCamera.fieldOfView = Mathf.Lerp(PlayerCamera.fieldOfView, 60f, Time.deltaTime * 4f);
                return;
            }

            // Esc 触发真暂停（正在录制改键或打开宝箱选枪时先处理关闭）
            if (Input.GetKeyDown(KeyCode.Escape) && !CyberHUD.IsRebindingKey)
            {
                if (!IsInMenuOverlay)
                {
                    SetPaused(!IsPaused);
                }
                return;
            }

            if (IsPaused || IsInMenuOverlay || !_isAlive) return;

            // 更新右键（或自定义键）瞄准状态
            IsAiming = Cursor.lockState == CursorLockMode.Locked
                    && !IsSliding
                    && (_weapon == null || !_weapon.IsReloading)
                    && Input.GetKey(CyberSettings.AimKey);

            if (Cursor.lockState == CursorLockMode.Locked)
            {
                HandleLook();
            }

            HandleMovement();
            UpdateCameraEffects();
        }

        private void HandleLook()
        {
            // 使用 GetAxisRaw 零平滑延迟原始输入，彻底消除甩鼠标发飘发晕感！
            float sens = CyberSettings.MouseSensitivity * (IsAiming ? CyberSettings.AdsSensitivityMultiplier : 1f);
            float mouseX = Input.GetAxisRaw("Mouse X") * sens;
            float mouseY = Input.GetAxisRaw("Mouse Y") * sens * (CyberSettings.InvertMouseY ? -1f : 1f);

            transform.Rotate(Vector3.up * mouseX);

            _pitch -= mouseY;
            _pitch = Mathf.Clamp(_pitch, -82f, 82f);
        }

        private void HandleMovement()
        {
            if (_slideCooldownTimer > 0f)
            {
                _slideCooldownTimer -= Time.deltaTime;
            }

            bool grounded = _cc.isGrounded;

            // 落地检测：区分普通落地与高空坠落重落地音效！
            if (grounded && !_wasGrounded)
            {
                float fallDrop = _airbornePeakY - transform.position.y;
                if (fallDrop >= 1.95f || _minAirVelY <= -11.5f)
                {
                    CyberAudio.PlayLandHeavy();
                    AddShake(0.11f);
                }
                else if (fallDrop >= 0.35f || _minAirVelY <= -4.5f)
                {
                    CyberAudio.PlayLandNormal();
                }
                _minAirVelY = 0f;
            }
            else if (!grounded)
            {
                if (_wasGrounded)
                {
                    _airbornePeakY = transform.position.y;
                    _minAirVelY = _velocity.y;
                }
                else
                {
                    if (transform.position.y > _airbornePeakY) _airbornePeakY = transform.position.y;
                    if (_velocity.y < _minAirVelY) _minAirVelY = _velocity.y;
                }
            }
            _wasGrounded = grounded;

            if (grounded && _velocity.y < 0f)
            {
                _velocity.y = -2f;
            }

            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");
            Vector3 inputDir = (transform.right * h + transform.forward * v).normalized;
            bool isMoving = inputDir.sqrMagnitude > 0.01f;

            // 检测快跑与滑铲：如果两者绑定了同一个按键，自动切换为【长按=跑，双按=滑铲（类原神）】！
            bool slideTriggered = false;
            if (CyberSettings.IsSprintSlideSharedKey)
            {
                if (Input.GetKeyDown(CyberSettings.SprintKey))
                {
                    if (Time.time - _lastSharedTapTime <= DoubleTapWindow)
                    {
                        slideTriggered = true;
                        _lastSharedTapTime = -99f;
                    }
                    else
                    {
                        _lastSharedTapTime = Time.time;
                    }
                }
            }
            else
            {
                slideTriggered = Input.GetKeyDown(CyberSettings.SlideKey);
            }

            if (slideTriggered && !IsSliding && _slideCooldownTimer <= 0f)
            {
                StartSlide(inputDir);
            }

            Vector3 horizontalMove;

            if (IsSliding)
            {
                _slideTimer -= Time.deltaTime;
                float t = Mathf.Clamp01(_slideTimer / slideDuration);
                float currentDashSpeed = Mathf.Lerp(walkSpeed * 1.15f, slideSpeed, t);
                horizontalMove = _slideDir * currentDashSpeed;

                if (_slideTimer <= 0f)
                {
                    EndSlide();
                }
            }
            else
            {
                bool chargingRail = _weapon != null && _weapon.IsChargingRail;
                bool wantsSprint = !IsAiming && !chargingRail && Input.GetKey(CyberSettings.SprintKey) && v > 0.1f;
                IsSprinting = wantsSprint && grounded;
                float speed = wantsSprint ? sprintSpeed
                            : (IsAiming ? walkSpeed * adsMoveMultiplier
                            : (chargingRail ? walkSpeed * 0.72f : walkSpeed));
                horizontalMove = inputDir * speed;
            }

            // 跳跃音效与起跳
            if (Input.GetKeyDown(CyberSettings.JumpKey) && grounded)
            {
                if (IsSliding) EndSlide();
                _velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
                _airbornePeakY = transform.position.y;
                CyberAudio.PlayJump();
            }

            // 走与跑的不同脚步声
            if (grounded && isMoving && !IsSliding)
            {
                _stepTimer -= Time.deltaTime;
                if (_stepTimer <= 0f)
                {
                    if (IsSprinting)
                    {
                        CyberAudio.PlayFootstepRun();
                        _stepTimer = 0.29f;
                    }
                    else
                    {
                        CyberAudio.PlayFootstepWalk();
                        _stepTimer = IsAiming ? 0.56f : 0.46f;
                    }
                }
            }
            else
            {
                _stepTimer = 0.08f;
            }

            _velocity.y += gravity * Time.deltaTime;
            Vector3 totalMove = horizontalMove + new Vector3(0f, _velocity.y, 0f);
            _cc.Move(totalMove * Time.deltaTime);

            UpdateBodyAnimation(grounded, isMoving);
        }

        private void UpdateBodyAnimation(bool grounded, bool isMoving)
        {
            if (_bodyAnim == null) return;

            string target = _idleClip;
            // 战术冲刺为站立高速推进，不再播放丑陋的滑铲伸腿动作
            if (IsSliding && !string.IsNullOrEmpty(_runClip)) target = _runClip;
            else if (!grounded && !string.IsNullOrEmpty(_jumpClipName)) target = _jumpClipName;
            else if (IsSprinting && !string.IsNullOrEmpty(_runClip)) target = _runClip;
            else if (isMoving && !string.IsNullOrEmpty(_walkClip)) target = _walkClip;

            if (!string.IsNullOrEmpty(target) && !_bodyAnim.IsPlaying(target))
            {
                _bodyAnim.CrossFade(target, 0.12f);
            }
        }

        private void StartSlide(Vector3 inputDir)
        {
            IsSliding = true;
            IsSprinting = false;
            IsAiming = false;
            _slideTimer = slideDuration;
            _slideCooldownTimer = ActiveSlideCooldown;
            _slideDir = inputDir.sqrMagnitude > 0.01f ? inputDir : transform.forward;

            // 站立式全向战术冲刺：保持站立身高与摄像机平视高度，不蹲下不伸腿！
            _cc.height = normalHeight;
            _cc.center = new Vector3(0f, normalHeight * 0.5f, 0f);
            if (_playerBodyObj != null) _playerBodyObj.SetActive(false);
            CyberAudio.PlaySlide();
        }

        private void EndSlide()
        {
            IsSliding = false;
            _cc.height = normalHeight;
            _cc.center = new Vector3(0f, normalHeight * 0.5f, 0f);
            if (_playerBodyObj != null && !IsTitleCameraMode) _playerBodyObj.SetActive(true);
        }

        private void UpdateCameraEffects()
        {
            float targetCamY = 1.55f;
            Vector3 pos = _camHolder.localPosition;
            pos.y = Mathf.Lerp(pos.y, targetCamY, Time.deltaTime * 14f);

            if (_shakeIntensity > 0.001f)
            {
                Vector3 shakeOffset = Random.insideUnitSphere * _shakeIntensity;
                pos.x = shakeOffset.x;
                pos.z = shakeOffset.z;
                pos.y += shakeOffset.y * 0.5f;
                _shakeIntensity = Mathf.MoveTowards(_shakeIntensity, 0f, Time.deltaTime * 1.8f);
            }
            else
            {
                pos.x = 0f;
                pos.z = 0f;
            }
            _camHolder.localPosition = pos;

            // 动态 FOV 与防晕 3D 稳视野模式：
            // 开启防晕模式后，快跑和滑铲不再剧烈拉扯广角畸变，且关闭滑铲镜头侧倾！
            float baseFov = CyberSettings.BaseFov;
            float adsDrop = _weapon != null ? _weapon.ActiveSpec.AdsFovDrop : 12f;
            float targetFov;
            if (IsAiming)
            {
                targetFov = Mathf.Max(34f, baseFov - (CyberSettings.AntiMotionSickness ? adsDrop * 0.72f : adsDrop));
            }
            else if (CyberSettings.AntiMotionSickness)
            {
                targetFov = baseFov;
            }
            else
            {
                targetFov = IsSliding ? (baseFov + 5.5f) : (IsSprinting ? baseFov + 4f : baseFov);
            }
            PlayerCamera.fieldOfView = Mathf.Lerp(PlayerCamera.fieldOfView, targetFov, Time.deltaTime * 12f);

            float targetTilt = 0f;
            _currentTilt = Mathf.Lerp(_currentTilt, targetTilt, Time.deltaTime * 12f);
            _camHolder.localRotation = Quaternion.Euler(_pitch, 0f, _currentTilt);
        }
    }
}
