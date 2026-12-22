using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CyberKnight
{
    /// <summary>
    /// 4 武器池 / 最多携带 2 把武器控制系统（滚轮或 1/2 丝滑切换）：
    /// - T1 赛博小手枪：精准均衡单点；
    /// - T2 赛博脉冲步枪：30 发高速连发、瞄准零散射；
    /// - T2 等离子霰弹枪：7 颗弹丸近距爆发、瞄准收束弹道、专克近战刀兵与 Boss 护盾；
    /// - T2 电磁轨炮：高伤穿透激光、瞄准高倍放大、爆头/核心弱点毁灭级单发伤害！
    /// </summary>
    public partial class CyberPistol : MonoBehaviour
    {
        public static WeaponSpec GetSpec(WeaponKind kind) => WeaponCatalog.GetSpec(kind);

        // 最多携带 2 把武器槽位
        private readonly WeaponKind[] _slots = { WeaponKind.Pistol, WeaponKind.Pistol };
        private int _carriedCount = 1;
        private int _activeSlot = 0;

        private readonly Dictionary<WeaponKind, int> _ammoMap = new Dictionary<WeaponKind, int>();
        private readonly Dictionary<WeaponKind, GameObject> _modelRoots = new Dictionary<WeaponKind, GameObject>();
        private readonly Dictionary<WeaponKind, Transform> _magMap = new Dictionary<WeaponKind, Transform>();
        private readonly Dictionary<WeaponKind, Vector3> _magBaseMap = new Dictionary<WeaponKind, Vector3>();
        private readonly Dictionary<WeaponKind, Transform> _muzzleMap = new Dictionary<WeaponKind, Transform>();
        private readonly Dictionary<WeaponKind, Transform> _leftArmMap = new Dictionary<WeaponKind, Transform>();
        private readonly Dictionary<WeaponKind, Vector3> _leftArmBaseMap = new Dictionary<WeaponKind, Vector3>();

        public WeaponKind ActiveWeapon => _slots[_activeSlot];
        public WeaponSpec ActiveSpec => GetSpec(ActiveWeapon);
        public int CarriedCount => _carriedCount;
        public int ActiveSlotIndex => _activeSlot;
        public bool HasSecondWeapon => _carriedCount >= 2;
        public bool HasRifle => HasWeapon(WeaponKind.PulseRifle);

        public string ActiveWeaponName => $"{ActiveSpec.CodeName}  [{ActiveSpec.TierTag}]";
        public int CurrentAmmo => _ammoMap.TryGetValue(ActiveWeapon, out int a) ? a : ActiveSpec.MaxAmmo;
        public int MaxAmmo => ActiveSpec.MaxAmmo;
        public int maxAmmo => MaxAmmo;
        public bool IsReloading { get; private set; }
        public float ReloadProgress => IsReloading ? Mathf.Clamp01(_reloadTimer / ActiveSpec.ReloadDuration) : 0f;
        public float AdsBlend => _adsBlend;
        public float HitMarkerAlpha { get; private set; }
        public float CritMarkerAlpha { get; private set; }

        // 电磁轨炮蓄力系统：长按 1.0s 激活贯穿，3.0s 满蓄过载（可保持至松手发射，滑铲/换弹/切枪打断重置）
        public const float RailMinChargeTime = 1.0f;
        public const float RailMaxChargeTime = 3.0f;
        public bool IsChargingRail { get; private set; }
        public float RailChargeTime { get; private set; }
        public float RailChargeNormalized => Mathf.Clamp01(RailChargeTime / RailMaxChargeTime);
        public int RailChargeStage => !IsChargingRail ? 0
            : (RailChargeTime >= RailMaxChargeTime - 0.001f ? 2
            : (RailChargeTime >= RailMinChargeTime ? 1 : 0));

        private Camera _cam;
        private PlayerController _controller;
        private PlayerHealth _health;
        private Transform _weaponPivot;
        private Light _muzzleLight;
        private ParticleSystem _railChargeVortex;
        private ParticleSystemRenderer _railChargeVortexRenderer;
        private readonly List<Material> _railEmissiveMats = new List<Material>();
        private int _railPrevStage;
        private int _reloadAudioStage;
        private bool _wasAiming;

        private Vector3 _recoilOffset;
        private float _recoilPitch;
        private float _equipDrop;
        private float _adsBlend;
        private float _nextFireTime;
        private float _reloadTimer;
        private float _swayX;
        private float _swayY;
        private float _lagYaw;
        private float _lagPitch;
        private float _strafeRoll;
        private float _sprintBlend;
        private bool _visible = true;

        public WeaponKind GetSlotWeapon(int index)
        {
            if (index < 0 || index >= _carriedCount) return WeaponKind.Pistol;
            return _slots[index];
        }

        public bool HasWeapon(WeaponKind kind)
        {
            for (int i = 0; i < _carriedCount; i++)
            {
                if (_slots[i] == kind) return true;
            }
            return false;
        }

        public void Initialize(Camera playerCam, PlayerHealth health)
        {
            _cam = playerCam;
            _health = health;
            _controller = GetComponent<PlayerController>();

            BuildAllWeaponModels();
            ResetWeaponsForNewRun();
        }

        public void SetWeaponVisible(bool visible)
        {
            _visible = visible;
            if (_weaponPivot != null) _weaponPivot.gameObject.SetActive(visible);
        }

        public void ResetWeaponsForNewRun()
        {
            _slots[0] = WeaponKind.Pistol;
            _slots[1] = WeaponKind.Pistol;
            _carriedCount = 1;
            _activeSlot = 0;

            foreach (WeaponKind k in System.Enum.GetValues(typeof(WeaponKind)))
            {
                _ammoMap[k] = GetSpec(k).MaxAmmo;
            }

            IsReloading = false;
            _reloadTimer = 0f;
            CancelRailCharge(playSfx: false);
            _equipDrop = 0f;
            _adsBlend = 0f;
            ResetAllCores();
            RefreshActiveModel();
        }

        public void ResetAmmo()
        {
            IsReloading = false;
            _reloadTimer = 0f;
            foreach (WeaponKind k in System.Enum.GetValues(typeof(WeaponKind)))
            {
                _ammoMap[k] = GetSpec(k).MaxAmmo;
            }
            ResetAllMagTransforms();
        }

        public void AddAmmoInstant(int count)
        {
            if (IsReloading)
            {
                IsReloading = false;
                _reloadTimer = 0f;
                ResetAllMagTransforms();
            }
            _ammoMap[ActiveWeapon] = Mathf.Clamp(CurrentAmmo + count, 0, MaxAmmo);
        }

        /// <summary>
        /// 从宝箱拾取武器（严格遵守最多携带 2 把规则）：
        /// - 已有该武器则直接切过去；
        /// - 当前仅 1 把武器则放入 2 号槽并立即装备；
        /// - 已满 2 把武器则替换当前手持槽位并立即装备！
        /// </summary>
        public void AcquireWeaponFromChest(WeaponKind kind)
        {
            for (int i = 0; i < _carriedCount; i++)
            {
                if (_slots[i] == kind)
                {
                    SwitchToSlot(i);
                    return;
                }
            }

            if (_carriedCount < 2)
            {
                _slots[1] = kind;
                _carriedCount = 2;
                _ammoMap[kind] = GetSpec(kind).MaxAmmo;
                SwitchToSlot(1);
            }
            else
            {
                _slots[_activeSlot] = kind;
                _ammoMap[kind] = GetSpec(kind).MaxAmmo;
                IsReloading = false;
                _reloadTimer = 0f;
                ResetAllMagTransforms();
                _equipDrop = -0.20f;
                RefreshActiveModel();
                CyberAudio.PlayWeaponSwitch();
            }
        }

        public void SwitchToSlot(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= _carriedCount) return;
            if (_activeSlot == slotIndex && _modelRoots.TryGetValue(_slots[slotIndex], out var r) && r != null && r.activeSelf)
                return;

            IsReloading = false;
            _reloadTimer = 0f;
            CancelRailCharge(playSfx: false);
            ResetAllMagTransforms();

            _activeSlot = slotIndex;
            _equipDrop = -0.18f;
            RefreshActiveModel();
            CyberAudio.PlayWeaponSwitch();
        }

        private void RefreshActiveModel()
        {
            foreach (var kv in _modelRoots)
            {
                if (kv.Value != null) kv.Value.SetActive(kv.Key == ActiveWeapon);
            }

            if (_muzzleLight != null && _muzzleMap.TryGetValue(ActiveWeapon, out var muz) && muz != null)
            {
                _muzzleLight.color = ActiveSpec.AccentColor;
                _muzzleLight.transform.SetParent(muz, false);
                _muzzleLight.transform.localPosition = Vector3.zero;
            }
            RefreshCoreRailVisuals();
        }

        public void CancelRailCharge(bool playSfx)
        {
            if (!IsChargingRail) return;
            IsChargingRail = false;
            RailChargeTime = 0f;
            _railPrevStage = 0;
            CyberAudio.UpdateRailChargeLoop(false, 0f, 0);
            if (_railChargeVortex != null)
            {
                _railChargeVortex.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            ResetRailBodyEmission();
            if (playSfx) CyberAudio.PlayRailChargeCancel();
        }

        private void Update()
        {
            if (_cam == null || _weaponPivot == null || !_visible) return;
            if (_controller != null && (_controller.IsPaused || _controller.IsInMenuOverlay))
            {
                if (IsChargingRail) CancelRailCharge(playSfx: false);
                return;
            }

            if (HitMarkerAlpha > 0f)
                HitMarkerAlpha = Mathf.MoveTowards(HitMarkerAlpha, 0f, Time.deltaTime * 4.5f);
            if (CritMarkerAlpha > 0f)
                CritMarkerAlpha = Mathf.MoveTowards(CritMarkerAlpha, 0f, Time.deltaTime * 3.2f);
            if (_muzzleLight != null && _muzzleLight.intensity > 0f)
                _muzzleLight.intensity = Mathf.MoveTowards(_muzzleLight.intensity, 0f, Time.deltaTime * 52f);

            UpdateCoreTimers();

            bool canAct = (_health == null || !_health.IsDead) && Cursor.lockState == CursorLockMode.Locked;
            bool isAiming = canAct && _controller != null && _controller.IsAiming;
            if (isAiming != _wasAiming)
            {
                _wasAiming = isAiming;
                CyberAudio.PlayAdsToggle(isAiming);
            }
            _adsBlend = Mathf.Lerp(_adsBlend, isAiming ? 1f : 0f, Time.deltaTime * 15f);

            // 鼠标滚轮 & 1/2 键在最多 2 个武器槽间丝滑切换
            if (canAct && _carriedCount >= 2)
            {
                float scroll = Input.GetAxis("Mouse ScrollWheel");
                if (Mathf.Abs(scroll) > 0.01f)
                {
                    SwitchToSlot(_activeSlot == 0 ? 1 : 0);
                }
                else if (Input.GetKeyDown(KeyCode.Alpha1))
                {
                    SwitchToSlot(0);
                }
                else if (Input.GetKeyDown(KeyCode.Alpha2))
                {
                    SwitchToSlot(1);
                }
            }

            if (canAct && Input.GetKeyDown(CyberSettings.ReloadKey) && !IsReloading && CurrentAmmo < MaxAmmo)
            {
                StartReload();
            }

            Vector3 reloadPosOffset = Vector3.zero;
            Vector3 reloadRotOffset = Vector3.zero;
            if (IsReloading)
            {
                if (IsChargingRail) CancelRailCharge(playSfx: false);
                float dur = ActiveSpec.ReloadDuration;
                _reloadTimer += Time.deltaTime;
                float t = Mathf.Clamp01(_reloadTimer / dur);

                float tilt = Mathf.Sin(t * Mathf.PI);
                reloadRotOffset = new Vector3(14f * tilt, -16f * tilt, 30f * tilt);
                reloadPosOffset = new Vector3(-0.03f * tilt, -0.04f * tilt, -0.015f * tilt);

                // 按换弹进度精确触发分武器三段式科幻换弹音效（拔匣 -> 插匣/塞弹 -> 拉栓就绪）
                if (ActiveWeapon == WeaponKind.PlasmaShotgun)
                {
                    if (_reloadAudioStage < 1 && t >= 0.30f) { _reloadAudioStage = 1; CyberAudio.PlayReloadStage(ActiveWeapon, 1); }
                    else if (_reloadAudioStage < 2 && t >= 0.52f) { _reloadAudioStage = 2; CyberAudio.PlayReloadStage(ActiveWeapon, 1); }
                    else if (_reloadAudioStage < 3 && t >= 0.72f) { _reloadAudioStage = 3; CyberAudio.PlayReloadStage(ActiveWeapon, 2); }
                }
                else
                {
                    if (_reloadAudioStage < 1 && t >= 0.48f) { _reloadAudioStage = 1; CyberAudio.PlayReloadStage(ActiveWeapon, 1); }
                    else if (_reloadAudioStage < 2 && t >= 0.72f) { _reloadAudioStage = 2; CyberAudio.PlayReloadStage(ActiveWeapon, 2); }
                }

                if (_magMap.TryGetValue(ActiveWeapon, out var mag) && mag != null)
                {
                    Vector3 magBase = _magBaseMap[ActiveWeapon];
                    if (ActiveWeapon == WeaponKind.PlasmaShotgun)
                    {
                        // 霰弹枪前后泵动拉栓动画（左手装甲护手同步拉动护木！）
                        float pump = Mathf.Sin(t * Mathf.PI * 2f) * 0.055f;
                        mag.localPosition = magBase + new Vector3(0f, 0f, -Mathf.Abs(pump));
                        if (_leftArmMap.TryGetValue(ActiveWeapon, out var la) && la != null)
                            la.localPosition = _leftArmBaseMap[ActiveWeapon] + new Vector3(0f, 0f, -Mathf.Abs(pump) * 1.15f);
                    }
                    else
                    {
                        float drop = t < 0.45f ? Mathf.SmoothStep(0f, 1f, t / 0.45f)
                                   : t < 0.65f ? 1f
                                   : Mathf.SmoothStep(1f, 0f, (t - 0.65f) / 0.35f);
                        mag.localPosition = magBase + new Vector3(0f, -0.15f * drop, -0.03f * drop);
                        if (_leftArmMap.TryGetValue(ActiveWeapon, out var la) && la != null)
                            la.localPosition = _leftArmBaseMap[ActiveWeapon] + new Vector3(0.02f * drop, -0.11f * drop, -0.06f * drop);
                    }
                }

                if (_reloadTimer >= dur)
                {
                    FinishReload();
                }
            }
            else if (ActiveWeapon == WeaponKind.RailSniper)
            {
                // 轨道炮专属蓄力机制：短按(<1s)快速点射(55伤不贯穿)；长按 1s~3s 蓄力贯穿(115~260伤，每穿1敌-10%)；滑铲立即打断重置！
                if (IsChargingRail)
                {
                    if (_controller != null && _controller.IsSliding)
                    {
                        CancelRailCharge(playSfx: true);
                    }
                    else if (!canAct)
                    {
                        CancelRailCharge(playSfx: false);
                    }
                    else if (Input.GetMouseButton(0))
                    {
                        RailChargeTime = Mathf.Min(RailMaxChargeTime, RailChargeTime + Time.deltaTime);
                        int curStage = RailChargeStage;
                        if (curStage == 1 && _railPrevStage < 1)
                        {
                            CyberAudio.PlayRailChargeStage1();
                            if (_muzzleLight != null) _muzzleLight.intensity = 4.6f;
                        }
                        else if (curStage == 2 && _railPrevStage < 2)
                        {
                            CyberAudio.PlayRailChargeMax();
                            if (_muzzleLight != null) _muzzleLight.intensity = 6.8f;
                        }
                        _railPrevStage = curStage;
                        UpdateRailChargeVisuals();
                    }
                    else
                    {
                        float chargeTime = RailChargeTime;
                        int stage = RailChargeStage;
                        CancelRailCharge(playSfx: false);
                        if (CurrentAmmo > 0)
                        {
                            Fire(chargeTime, stage);
                        }
                    }
                }
                else if (canAct && Input.GetMouseButtonDown(0) && Time.time >= _nextFireTime)
                {
                    if (CurrentAmmo > 0)
                    {
                        if (_controller != null && _controller.IsSliding)
                        {
                            // 滑铲中仅允许直接点射，不可蓄力
                            Fire(0f, 0);
                        }
                        else
                        {
                            IsChargingRail = true;
                            RailChargeTime = 0f;
                            _railPrevStage = 0;
                            CyberAudio.PlayRailChargeStart();
                            UpdateRailChargeVisuals();
                        }
                    }
                    else
                    {
                        CyberAudio.PlayEmptyClick();
                        StartReload();
                    }
                }
            }
            else if (canAct && Input.GetMouseButton(0) && Time.time >= _nextFireTime)
            {
                if (CurrentAmmo > 0)
                {
                    Fire(0f, 0);
                }
                else
                {
                    CyberAudio.PlayEmptyClick();
                    StartReload();
                }
            }

            _equipDrop = Mathf.Lerp(_equipDrop, 0f, Time.deltaTime * 14f);
            float comfortScale = CyberSettings.AntiMotionSickness ? 0.35f : 1.0f;
            float adsDamp = Mathf.Lerp(1f, 0.25f, _adsBlend);
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                float mx = Input.GetAxisRaw("Mouse X");
                float my = Input.GetAxisRaw("Mouse Y");
                _swayX = Mathf.Lerp(_swayX, Mathf.Clamp(-mx * 0.008f * comfortScale, -0.018f, 0.018f), Time.deltaTime * 12f);
                _swayY = Mathf.Lerp(_swayY, Mathf.Clamp(-my * 0.008f * comfortScale, -0.018f, 0.018f), Time.deltaTime * 12f);
                _lagYaw = Mathf.Lerp(_lagYaw, Mathf.Clamp(-mx * 1.45f * comfortScale * adsDamp, -5.5f, 5.5f), Time.deltaTime * 10f);
                _lagPitch = Mathf.Lerp(_lagPitch, Mathf.Clamp(my * 1.15f * comfortScale * adsDamp, -4.2f, 4.2f), Time.deltaTime * 10f);
            }
            float horizInput = canAct ? Input.GetAxisRaw("Horizontal") : 0f;
            _strafeRoll = Mathf.Lerp(_strafeRoll, -horizInput * 2.4f * comfortScale * adsDamp, Time.deltaTime * 9f);
            bool sprintingNow = _controller != null && _controller.IsSprinting && !IsReloading && !IsChargingRail;
            _sprintBlend = Mathf.Lerp(_sprintBlend, sprintingNow ? 1f : 0f, Time.deltaTime * 10f);

            _recoilOffset = Vector3.Lerp(_recoilOffset, Vector3.zero, Time.deltaTime * 18f);
            _recoilPitch = Mathf.Lerp(_recoilPitch, 0f, Time.deltaTime * 18f);

            float bobScale = Mathf.Lerp(1f, 0.20f, _adsBlend) * comfortScale;
            float bobSpeed = sprintingNow ? 10.5f : 2.6f;
            float bobAmp = (sprintingNow ? 0.012f : 0.0038f) * bobScale;
            float bobY = Mathf.Sin(Time.time * bobSpeed) * bobAmp;
            float bobX = Mathf.Cos(Time.time * bobSpeed * 0.5f) * bobAmp * 0.6f;

            Vector3 basePos = Vector3.Lerp(GetHipPos(ActiveWeapon), GetAdsPos(ActiveWeapon), _adsBlend);
            Vector3 sprintPosOff = new Vector3(-0.045f, -0.032f, -0.02f) * _sprintBlend * (1f - _adsBlend);
            Vector3 sway = new Vector3(_swayX, _swayY, 0f) * bobScale;
            Vector3 chargeJitter = Vector3.zero;
            if (IsChargingRail)
            {
                float jitterAmp = (RailChargeStage == 2 ? 0.0042f : (RailChargeStage == 1 ? 0.0024f : 0.0010f)) * comfortScale;
                chargeJitter = new Vector3(
                    Mathf.Sin(Time.time * 58f) * jitterAmp,
                    Mathf.Cos(Time.time * 73f) * jitterAmp,
                    -0.015f * RailChargeNormalized);
            }
            _weaponPivot.localPosition = basePos + sprintPosOff + _recoilOffset + reloadPosOffset + sway + chargeJitter + new Vector3(bobX, bobY + _equipDrop, 0f);
            _weaponPivot.localRotation = Quaternion.Euler(
                _recoilPitch + _lagPitch + reloadRotOffset.x - _equipDrop * 80f + 7f * _sprintBlend,
                _lagYaw + reloadRotOffset.y - 16f * _sprintBlend,
                _strafeRoll + reloadRotOffset.z + 10f * _sprintBlend);
        }

        public void StartReload()
        {
            if (IsVulcanMode) return; // 伏尔甘转管形态无需换弹
            if (IsReloading || CurrentAmmo >= MaxAmmo) return;
            CancelRailCharge(playSfx: false);
            IsReloading = true;
            _reloadTimer = 0f;
            _reloadAudioStage = 0;
            CyberAudio.PlayReloadStage(ActiveWeapon, 0);
            TriggerBladerSlashWave();
        }

        private void FinishReload()
        {
            IsReloading = false;
            _reloadTimer = 0f;
            _ammoMap[ActiveWeapon] = MaxAmmo;
            ResetAllMagTransforms();
            if (_muzzleLight != null) _muzzleLight.intensity = 2.4f;
        }

        private void Fire(float railChargeTime = 0f, int railChargeStage = 0)
        {
            if (IsVulcanMode && IsVulcanOverheated)
            {
                CyberAudio.PlayEmptyClick();
                _nextFireTime = Time.time + 0.18f;
                return;
            }

            WeaponSpec spec = ActiveSpec;
            bool isAiming = _controller != null && _controller.IsAiming;
            float recoilMult = isAiming ? 0.58f : 1.0f;

            // 伏尔甘转管芯：持续射击射速最高飙升 +72%，不消耗弹匣而是累加过热槽！
            float activeRate = spec.FireRate;
            if (IsVulcanMode)
            {
                activeRate *= Mathf.Lerp(1.0f, 0.58f, _vulcanHeat);
                float heatPerShot = ActiveWeapon == WeaponKind.PulseRifle ? 0.032f
                                  : ActiveWeapon == WeaponKind.Pistol ? 0.065f : 0.14f;
                _vulcanHeat = Mathf.Min(1f, _vulcanHeat + heatPerShot);
                if (_vulcanHeat >= 0.999f)
                {
                    _vulcanVentTimer = 1.2f;
                    CyberAudio.PlayRailChargeCancel();
                }
            }
            else
            {
                _ammoMap[ActiveWeapon] = Mathf.Max(0, CurrentAmmo - 1);
                if (CurrentAmmo == 0) TriggerBladerSlashWave();
            }
            _nextFireTime = Time.time + activeRate;

            // 4 把武器的差异化后坐力、震屏与专属震撼音效
            switch (ActiveWeapon)
            {
                case WeaponKind.PulseRifle:
                    _recoilOffset = new Vector3(Random.Range(-0.003f, 0.003f), 0.008f, -0.042f) * recoilMult;
                    _recoilPitch = -5.2f * recoilMult;
                    if (_controller != null) _controller.AddShake(0.016f * recoilMult);
                    CyberAudio.PlayRifleShot();
                    StartCoroutine(EjectShellCasing(ActiveWeapon));
                    break;
                case WeaponKind.PlasmaShotgun:
                    _recoilOffset = new Vector3(0f, 0.026f, -0.105f) * recoilMult;
                    _recoilPitch = -17f * recoilMult;
                    if (_controller != null) _controller.AddShake(0.085f * recoilMult);
                    CyberAudio.PlayShotgunBlast();
                    StartCoroutine(EjectShellCasing(ActiveWeapon));
                    break;
                case WeaponKind.RailSniper:
                    float chargeKick = railChargeStage >= 2 ? 1.35f : (railChargeStage == 1 ? 1.08f : 0.72f);
                    _recoilOffset = new Vector3(0f, 0.022f, -0.115f) * recoilMult * chargeKick;
                    _recoilPitch = -15f * recoilMult * chargeKick;
                    if (_controller != null) _controller.AddShake(0.075f * recoilMult * chargeKick);
                    CyberAudio.PlayRailgunFire(railChargeStage);
                    break;
                default:
                    _recoilOffset = new Vector3(0f, 0.013f, -0.058f) * recoilMult;
                    _recoilPitch = -10.5f * recoilMult;
                    if (_controller != null) _controller.AddShake(0.025f * recoilMult);
                    CyberAudio.PlayLaserShot();
                    StartCoroutine(EjectShellCasing(ActiveWeapon));
                    break;
            }

            if (_muzzleLight != null)
            {
                _muzzleLight.color = ActiveWeapon == WeaponKind.RailSniper && railChargeStage >= 2
                    ? new Color(1f, 0.96f, 0.76f)
                    : spec.AccentColor;
                _muzzleLight.intensity = (ActiveWeapon == WeaponKind.PlasmaShotgun || ActiveWeapon == WeaponKind.RailSniper)
                    ? (railChargeStage >= 2 ? 8.2f : 6.0f)
                    : 4.0f;
            }

            float spread = isAiming ? spec.AdsSpread : spec.HipSpread;
            Transform muzzle = _muzzleMap[ActiveWeapon];

            // 轨道炮动态伤害计算：短按(<1s) 55不贯穿；蓄力 1s~3s 从 115 线性飙升至 260（满蓄爆头弱点 520）并开启贯穿
            int baseDamage = spec.DamagePerPellet;
            bool isPiercingShot = spec.Piercing;
            if (ActiveWeapon == WeaponKind.RailSniper)
            {
                if (railChargeStage >= 1)
                {
                    float chargeFrac = Mathf.Clamp01((railChargeTime - RailMinChargeTime) / (RailMaxChargeTime - RailMinChargeTime));
                    baseDamage = Mathf.RoundToInt(Mathf.Lerp(115f, 260f, chargeFrac));
                    isPiercingShot = true;
                }
                else
                {
                    baseDamage = 55;
                    isPiercingShot = false;
                }
            }

            bool anyHit = false;
            bool anyCrit = false;
            float shieldMult = (spec.Kind == WeaponKind.PlasmaShotgun) ? 1.5f : 1.0f;
            var damagedTotals = new Dictionary<EnemyBase, (int dmg, bool crit, Vector3 pos)>();
            var shieldHitTotals = new Dictionary<CyberAegisGuard, (float dmg, Vector3 pos)>();

            // 扇形三联芯：单发武器变为 3 道水平扇形齐射（48%×3），霰弹枪额外 +2 颗弹丸
            bool triFan = ActiveMobCore == MonsterCoreId.TurretTriFan;
            int totalPellets = triFan ? (spec.PelletCount == 1 ? 3 : spec.PelletCount + 2) : spec.PelletCount;
            int perPelletDmg = (triFan && spec.PelletCount == 1) ? Mathf.Max(4, Mathf.RoundToInt(baseDamage * 0.48f)) : baseDamage;

            for (int p = 0; p < totalPellets; p++)
            {
                Vector3 vp = new Vector3(0.5f, 0.5f, 0f);
                if (triFan && spec.PelletCount == 1)
                {
                    vp.x += (p - 1) * 0.036f; // 左/中/右三联扇射
                }
                else if (spread > 0f)
                {
                    if (totalPellets > 1 && p > 0)
                    {
                        float angle = (360f / (totalPellets - 1)) * (p - 1) + Random.Range(-15f, 15f);
                        float rad = Random.Range(spread * 0.45f, spread);
                        vp.x += Mathf.Cos(angle * Mathf.Deg2Rad) * rad;
                        vp.y += Mathf.Sin(angle * Mathf.Deg2Rad) * rad;
                    }
                    else if (totalPellets == 1)
                    {
                        vp.x += Random.Range(-spread, spread);
                        vp.y += Random.Range(-spread, spread);
                    }
                }

                Ray ray = ApplyDroneHoming(_cam.ViewportPointToRay(vp));
                Vector3 endPoint = ray.origin + ray.direction * 115f;
                bool pelletCrit = false;

                FireSingleRay(ray, spec, perPelletDmg, isPiercingShot, shieldMult, ref endPoint, ref pelletCrit, damagedTotals, shieldHitTotals);
                if (pelletCrit) anyCrit = true;

                StartCoroutine(SpawnTracer(muzzle.position, endPoint, pelletCrit, ActiveWeapon, railChargeStage));
            }

            // 结算被盾兵正面能量盾格挡的伤害（霰弹枪享 1.5x 破盾重击，合并弹字！）
            foreach (var skv in shieldHitTotals)
            {
                if (skv.Key == null) continue;
                anyHit = true;
                int dealt = skv.Key.DamageFrontShield(skv.Value.dmg);
                if (dealt > 0)
                {
                    CyberHUD.SpawnFloatingBanner(skv.Value.pos + Vector3.up * 0.2f,
                        shieldMult > 1.01f ? $"破盾×1.5 -{dealt}" : $"SHIELD -{dealt}",
                        shieldMult > 1.01f ? CyberUguiFactory.AccentTeal : CyberUguiFactory.AccentAmber);
                }
            }

            // 汇总结算每名受击敌人伤害（霰弹多颗命中同一敌人合并弹字，清爽不卡屏！）
            bool arcTriggered = false;
            foreach (var kv in damagedTotals)
            {
                if (kv.Key == null) continue;
                anyHit = true;
                if (kv.Value.crit) anyCrit = true;
                bool hadShield = kv.Key.HasActiveShield;
                int actualDealt = kv.Key.TakeDamage(kv.Value.dmg, shieldMult);
                CyberHUD.SpawnDamageNumber(kv.Value.pos + Vector3.up * 0.25f, actualDealt, kv.Value.crit,
                    isShieldBonus: hadShield && shieldMult > 1.01f);

                if (!arcTriggered)
                {
                    arcTriggered = true;
                    TriggerVoltArcChain(kv.Key, kv.Value.pos, baseDamage);
                }
            }

            if (anyCrit)
            {
                CritMarkerAlpha = 1f;
                CyberAudio.PlayCritHit();
            }
            else if (anyHit)
            {
                HitMarkerAlpha = 1f;
                CyberAudio.PlayEnemyHit();
            }

            if (CurrentAmmo <= 0)
            {
                StartReload();
            }
        }

        private void FireSingleRay(Ray ray, WeaponSpec spec, int baseDamage, bool isPiercing, float shieldMult, ref Vector3 endPoint, ref bool outCrit,
            Dictionary<EnemyBase, (int dmg, bool crit, Vector3 pos)> damagedTotals,
            Dictionary<CyberAegisGuard, (float dmg, Vector3 pos)> shieldHitTotals)
        {
            RaycastHit[] hits = Physics.RaycastAll(ray, 115f, ~0, QueryTriggerInteraction.Collide);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            var hitOrder = new List<EnemyBase>();
            var hitMap = new Dictionary<EnemyBase, (bool crit, float mult, Vector3 pt, Vector3 norm)>();
            Vector3 wallPt = endPoint;
            Vector3 wallNorm = -ray.direction;
            bool hitWall = false;

            for (int i = 0; i < hits.Length; i++)
            {
                var h = hits[i];
                if (h.collider.GetComponentInParent<PlayerHealth>() != null) continue;
                if (h.collider.GetComponent<EnemyProjectile>() != null) continue;
                if (h.collider.GetComponent<PlasmaSlashWave>() != null) continue;

                // 重装能量盾兵正面定向防暴盾判定：蓄力轨道炮无视盾面直接贯穿，普通火力被格挡并削盾！
                var aegisShield = h.collider.GetComponent<AegisShieldHitbox>();
                if (aegisShield != null && aegisShield.owner != null && aegisShield.owner.IsFrontShieldActive)
                {
                    if (isPiercing)
                    {
                        SpawnImpactBurst(h.point, h.normal, true, spec.Kind, 3);
                        continue;
                    }
                    else
                    {
                        float sDmg = baseDamage * shieldMult;
                        if (shieldHitTotals.TryGetValue(aegisShield.owner, out var prevS))
                            shieldHitTotals[aegisShield.owner] = (prevS.dmg + sDmg, h.point);
                        else
                            shieldHitTotals[aegisShield.owner] = (sDmg, h.point);
                        SpawnImpactBurst(h.point, h.normal, false, WeaponKind.PlasmaShotgun, spec.PelletCount > 1 ? 1 : 3);
                        endPoint = h.point;
                        break;
                    }
                }

                var wp = h.collider.GetComponent<WeakpointHitbox>();
                if (wp != null && wp.owner != null)
                {
                    if (isPiercing || hitMap.Count == 0 || hitMap.ContainsKey(wp.owner))
                    {
                        if (!hitMap.ContainsKey(wp.owner)) hitOrder.Add(wp.owner);
                        hitMap[wp.owner] = (true, wp.critMultiplier, h.point, h.normal);
                        if (!isPiercing)
                        {
                            endPoint = h.point;
                            break;
                        }
                        continue;
                    }
                }

                var enemy = h.collider.GetComponentInParent<EnemyBase>();
                if (enemy != null)
                {
                    if (!hitMap.ContainsKey(enemy) && (isPiercing || hitMap.Count == 0))
                    {
                        hitOrder.Add(enemy);
                        hitMap[enemy] = (false, 1f, h.point, h.normal);
                        if (!isPiercing) endPoint = h.point;
                    }
                    continue;
                }

                if (!h.collider.isTrigger)
                {
                    wallPt = h.point;
                    wallNorm = h.normal;
                    hitWall = true;
                    break;
                }
            }

            if (isPiercing || hitMap.Count == 0)
            {
                if (hitWall) endPoint = wallPt;
            }

            // 按由近及远顺序结算贯穿伤害：每贯穿一名敌人伤害衰减 10%（100% -> 90% -> 81%...）
            for (int idx = 0; idx < hitOrder.Count; idx++)
            {
                EnemyBase enemy = hitOrder[idx];
                var info = hitMap[enemy];
                float pierceDecay = isPiercing ? Mathf.Pow(0.90f, idx) : 1.0f;
                int dmg = Mathf.Max(1, Mathf.RoundToInt(baseDamage * info.mult * pierceDecay));
                if (info.crit) outCrit = true;

                if (damagedTotals.TryGetValue(enemy, out var prev))
                    damagedTotals[enemy] = (prev.dmg + dmg, prev.crit || info.crit, info.pt);
                else
                    damagedTotals[enemy] = (dmg, info.crit, info.pt);

                SpawnImpactBurst(info.pt, info.norm, info.crit, spec.Kind, spec.PelletCount > 1 ? 1 : 4);
            }

            if (hitWall && (isPiercing || hitMap.Count == 0))
            {
                SpawnImpactBurst(wallPt, wallNorm, false, spec.Kind, spec.PelletCount > 1 ? 1 : 3);
            }
        }

    }
}
