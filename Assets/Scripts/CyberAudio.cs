using UnityEngine;

namespace CyberKnight
{
    /// <summary>
    /// 多通道程序化赛博音效与动态 Synthwave 背景音乐系统：
    /// - 10 通道独立 SFX 池（射击、普通命中、金色弱点暴击、怪物爆裂、刀兵挥砍、受击破盾、滑铲等）
    /// - 双轨无缝循环 Synthwave BGM（战斗脉冲电音 / 清房舒缓氛围），支持自动平滑淡入淡出与 M 键静音开关。
    /// </summary>
    public enum CyberMusicState { Combat, Boss, Calm }

    public partial class CyberAudio : MonoBehaviour
    {
        public static CyberAudio Instance { get; private set; }
        public static bool IsBgmMuted { get; private set; }

        private AudioSource[] _pool;
        private int _poolIndex;

        private AudioSource _bgmCombatSrc;
        private AudioSource _bgmBossSrc;
        private AudioSource _bgmCalmSrc;
        private AudioSource _railChargeLoopSrc;
        private CyberMusicState _musicState = CyberMusicState.Combat;
        private const float BgmCombatVol = 0.24f;
        private const float BgmBossVol = 0.28f;
        private const float BgmCalmVol = 0.20f;

        private AudioClip _laserShot;
        private AudioClip _rifleShot;
        private AudioClip _shotgunBlast;
        private AudioClip _railgunFire;
        private AudioClip _railChargeStart;
        private AudioClip _railChargeStage1;
        private AudioClip _railChargeMax;
        private AudioClip _railChargeCancel;
        private AudioClip _weaponSwitch;
        private AudioClip _gateLock;
        private AudioClip _bossShieldBreak;
        private AudioClip _bossOverdrive;
        private AudioClip _droneSummon;
        private AudioClip _stepWalk;
        private AudioClip _stepRun;
        private AudioClip _jumpClip;
        private AudioClip _landNormal;
        private AudioClip _landHeavy;
        private AudioClip _enemyHit;
        private AudioClip _critHit;
        private AudioClip _enemyExplode;
        private AudioClip _bladeSlash;
        private AudioClip _slideWhoosh;
        private AudioClip _dodgeChime;
        private AudioClip _playerHit;
        private AudioClip _shieldBreak;
        private AudioClip _shieldRegen;
        private AudioClip _waveStart;
        private AudioClip _victory;
        private AudioClip _chestOpen;
        private AudioClip _reloadStart;
        private AudioClip _reloadFinish;
        private AudioClip _emptyClick;

        // 工作室实录音频资产池（来自 SciFiAssetCatalog，彻底取代廉价代码波形音！）
        private SciFiAssetCatalog _cat;

        private const int SampleRate = 44100;
        private const int PoolSize = 14;

        public static void EnsureExists()
        {
            if (Instance != null) return;
            var go = new GameObject("CyberAudio");
            Instance = go.AddComponent<CyberAudio>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            CyberSettings.EnsureLoaded();
            AudioListener.volume = CyberSettings.MasterVolume;
            AudioListener.pause = false;

            _pool = new AudioSource[PoolSize];
            for (int i = 0; i < PoolSize; i++)
            {
                var src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                _pool[i] = src;
            }

            SynthesizeAllClips();
            SetupBgmTracks();
        }

        private void Update()
        {
            AudioListener.volume = CyberSettings.MasterVolume;

            if (Time.timeScale > 0f && Input.GetKeyDown(CyberSettings.MuteBgmKey))
            {
                IsBgmMuted = !IsBgmMuted;
            }

            if (_bgmCombatSrc != null && _bgmBossSrc != null && _bgmCalmSrc != null)
            {
                float bgmScale = CyberSettings.BgmVolume;
                float targetCombat = (!IsBgmMuted && _musicState == CyberMusicState.Combat) ? BgmCombatVol * bgmScale : 0f;
                float targetBoss = (!IsBgmMuted && _musicState == CyberMusicState.Boss) ? BgmBossVol * bgmScale : 0f;
                float targetCalm = (!IsBgmMuted && _musicState == CyberMusicState.Calm) ? BgmCalmVol * bgmScale : 0f;
                float dt = Time.unscaledDeltaTime;
                _bgmCombatSrc.volume = Mathf.MoveTowards(_bgmCombatSrc.volume, targetCombat, dt * 0.45f);
                _bgmBossSrc.volume = Mathf.MoveTowards(_bgmBossSrc.volume, targetBoss, dt * 0.45f);
                _bgmCalmSrc.volume = Mathf.MoveTowards(_bgmCalmSrc.volume, targetCalm, dt * 0.45f);
            }
        }

        public static void SetCombatMusic(bool inCombat)
        {
            SetMusicState(inCombat ? CyberMusicState.Combat : CyberMusicState.Calm);
        }

        public static void SetMusicState(CyberMusicState state)
        {
            if (Instance == null) return;
            Instance._musicState = state;
        }

        private void SetupBgmTracks()
        {
            _cat = SciFiAssetCatalog.Load();

            _bgmCombatSrc = gameObject.AddComponent<AudioSource>();
            _bgmCombatSrc.clip = (_cat != null && _cat.bgmCombat != null) ? _cat.bgmCombat : CreateSynthwaveCombatLoop();
            _bgmCombatSrc.loop = true;
            _bgmCombatSrc.spatialBlend = 0f;
            _bgmCombatSrc.volume = IsBgmMuted ? 0f : BgmCombatVol;
            _bgmCombatSrc.Play();

            _bgmBossSrc = gameObject.AddComponent<AudioSource>();
            _bgmBossSrc.clip = (_cat != null && _cat.bgmCombat != null) ? _cat.bgmCombat : CreateBossSynthwaveLoop();
            _bgmBossSrc.pitch = (_cat != null && _cat.bgmCombat != null) ? 1.12f : 1.0f;
            _bgmBossSrc.loop = true;
            _bgmBossSrc.spatialBlend = 0f;
            _bgmBossSrc.volume = 0f;
            _bgmBossSrc.Play();

            _bgmCalmSrc = gameObject.AddComponent<AudioSource>();
            _bgmCalmSrc.clip = (_cat != null && _cat.bgmMenu != null) ? _cat.bgmMenu : CreateAmbientCalmLoop();
            _bgmCalmSrc.loop = true;
            _bgmCalmSrc.spatialBlend = 0f;
            _bgmCalmSrc.volume = 0f;
            _bgmCalmSrc.Play();

            // 轨道炮连续电磁电容蓄能音轨：优先使用真实工作室实录 TD EMP Idle.wav，音高随蓄力实时平滑攀升！
            _railChargeLoopSrc = gameObject.AddComponent<AudioSource>();
            _railChargeLoopSrc.clip = (_cat != null && _cat.sfxEmpChargeLoop != null) ? _cat.sfxEmpChargeLoop : CreateRailChargeLoopClip();
            _railChargeLoopSrc.loop = true;
            _railChargeLoopSrc.spatialBlend = 0f;
            _railChargeLoopSrc.playOnAwake = false;
            _railChargeLoopSrc.volume = 0f;
        }

        public static void UpdateRailChargeLoop(bool active, float normalizedCharge, int stage)
        {
            if (Instance == null || Instance._railChargeLoopSrc == null) return;
            var src = Instance._railChargeLoopSrc;
            if (!active)
            {
                if (src.isPlaying) src.Stop();
                src.volume = 0f;
                return;
            }
            if (!src.isPlaying) src.Play();
            float targetPitch = Mathf.Lerp(0.68f, 1.92f, Mathf.Pow(Mathf.Clamp01(normalizedCharge), 0.85f));
            if (stage >= 2) targetPitch += Mathf.Sin(Time.time * 24f) * 0.045f;
            src.pitch = targetPitch;
            float baseVol = stage >= 2 ? 0.62f : Mathf.Lerp(0.24f, 0.54f, normalizedCharge);
            src.volume = baseVol * CyberSettings.SfxVolume;
        }

        private static AudioClip PickRandom(AudioClip[] arr, AudioClip fallback)
        {
            if (arr != null && arr.Length > 0)
            {
                var c = arr[Random.Range(0, arr.Length)];
                if (c != null) return c;
            }
            return fallback;
        }

        private static void PlayClipDirect(AudioClip clip, float volume, float pitch)
        {
            if (Instance == null || Instance._pool == null || clip == null) return;
            var src = Instance._pool[Instance._poolIndex];
            Instance._poolIndex = (Instance._poolIndex + 1) % Instance._pool.Length;
            src.pitch = pitch;
            src.volume = volume * CyberSettings.SfxVolume;
            src.clip = clip;
            src.Play();
        }

        public static void PlayLaserShot()
        {
            if (Instance == null) return;
            // T1 赛博能量手枪：清脆高频等离子脉冲 + 轻量化科技尾音
            var clip = (Instance._cat != null && Instance._cat.sfxLaserFire != null) ? Instance._cat.sfxLaserFire : Instance._laserShot;
            PlayClipDirect(clip, 0.56f, Random.Range(1.22f, 1.34f));
            PlayClipDirect(Instance._laserShot, 0.28f, Random.Range(1.12f, 1.24f));
        }

        public static void PlayRifleShot()
        {
            if (Instance == null) return;
            // T2 赛博脉冲步枪：清脆机械脉冲打击 + 高频科幻离子束叠层（告别传统火药机枪声！）
            var punch = PickRandom(Instance._cat != null ? Instance._cat.mgShots : null, Instance._rifleShot);
            PlayClipDirect(punch, 0.44f, Random.Range(1.16f, 1.28f));
            var sci = (Instance._cat != null && Instance._cat.sfxLaserFire != null) ? Instance._cat.sfxLaserFire : Instance._rifleShot;
            PlayClipDirect(sci, 0.34f, Random.Range(1.42f, 1.56f));
        }

        public static void PlayBossMinigunShot()
        {
            if (Instance == null) return;
            var clip = PickRandom(Instance._cat != null ? Instance._cat.mgShots : null, Instance._rifleShot);
            PlayClipDirect(clip, 0.78f, Random.Range(0.72f, 0.82f));
        }

        public static void PlayShotgunBlast()
        {
            if (Instance == null) return;
            // T2 等离子霰弹枪：重低音能量轰击 + 等离子撕裂高频扩散
            var main = (Instance._cat != null && Instance._cat.sfxRocketShoot != null) ? Instance._cat.sfxRocketShoot : Instance._shotgunBlast;
            PlayClipDirect(main, 0.84f, Random.Range(0.84f, 0.94f));
            PlayClipDirect(Instance._shotgunBlast, 0.46f, Random.Range(0.95f, 1.06f));
            if (Instance._cat != null && Instance._cat.sfxLaserFire != null)
            {
                PlayClipDirect(Instance._cat.sfxLaserFire, 0.36f, Random.Range(0.72f, 0.82f));
            }
        }

        public static void PlayReloadStage(WeaponKind kind, int stage)
        {
            if (Instance == null) return;
            // 分武器定制三段式科幻换弹音效：stage 0=拔匣/退芯, stage 1=插匣/装弹, stage 2=拉栓/充能就绪
            float basePitch = kind == WeaponKind.Pistol ? 1.28f
                            : kind == WeaponKind.PulseRifle ? 1.06f
                            : kind == WeaponKind.PlasmaShotgun ? 0.84f
                            : 0.74f; // RailSniper 低沉厚重

            if (stage == 0)
            {
                var c = (Instance._cat != null && Instance._cat.sfxUiBack != null) ? Instance._cat.sfxUiBack : Instance._reloadStart;
                PlayClipDirect(c, 0.48f, basePitch * Random.Range(0.96f, 1.04f));
                PlayClipDirect(Instance._reloadStart, 0.34f, basePitch * 0.95f);
            }
            else if (stage == 1)
            {
                var c = (Instance._cat != null && Instance._cat.sfxWeaponPlace1 != null) ? Instance._cat.sfxWeaponPlace1 : Instance._reloadFinish;
                PlayClipDirect(c, 0.56f, basePitch * Random.Range(1.02f, 1.12f));
            }
            else
            {
                var c = (Instance._cat != null && Instance._cat.sfxUpgradeLock != null && kind == WeaponKind.RailSniper)
                    ? Instance._cat.sfxUpgradeLock
                    : ((Instance._cat != null && Instance._cat.sfxWeaponPlace2 != null) ? Instance._cat.sfxWeaponPlace2 : Instance._reloadFinish);
                PlayClipDirect(c, 0.62f, basePitch * Random.Range(1.06f, 1.16f));
                PlayClipDirect(Instance._reloadFinish, 0.32f, basePitch * 1.10f);
            }
        }

        public static void PlayAdsToggle(bool entering)
        {
            if (Instance == null) return;
            var c = entering
                ? (Instance._cat != null && Instance._cat.sfxUiForward != null ? Instance._cat.sfxUiForward : Instance._weaponSwitch)
                : (Instance._cat != null && Instance._cat.sfxUiBack != null ? Instance._cat.sfxUiBack : Instance._reloadStart);
            PlayClipDirect(c, 0.24f, entering ? 1.48f : 1.18f);
        }

        public static void PlayRailgunFire(int chargeStage = 1)
        {
            if (Instance == null) return;
            var heavy = PickRandom(Instance._cat != null ? Instance._cat.superTowerShots : null, Instance._railgunFire);
            float vol = chargeStage >= 2 ? 0.98f : (chargeStage == 1 ? 0.86f : 0.65f);
            float pitch = chargeStage >= 2 ? Random.Range(0.82f, 0.88f)
                        : (chargeStage == 1 ? Random.Range(0.96f, 1.04f) : Random.Range(1.18f, 1.28f));
            PlayClipDirect(heavy, vol, pitch);
            if (chargeStage >= 1 && Instance._cat != null && Instance._cat.sfxLaserFire != null)
            {
                PlayClipDirect(Instance._cat.sfxLaserFire, chargeStage >= 2 ? 0.72f : 0.48f, chargeStage >= 2 ? 0.76f : 0.95f);
            }
        }

        public static void PlayRailChargeStart()
        {
            if (Instance == null) return;
            var c = (Instance._cat != null && Instance._cat.sfxWeaponPlace1 != null) ? Instance._cat.sfxWeaponPlace1 : Instance._railChargeStart;
            PlayClipDirect(c, 0.42f, 1.25f);
        }

        public static void PlayRailChargeStage1()
        {
            if (Instance == null) return;
            var c = (Instance._cat != null && Instance._cat.sfxWeaponPlace2 != null) ? Instance._cat.sfxWeaponPlace2 : Instance._railChargeStage1;
            PlayClipDirect(c, 0.76f, 1.15f);
        }

        public static void PlayRailChargeMax()
        {
            if (Instance == null) return;
            var c = (Instance._cat != null && Instance._cat.sfxUpgradeLock != null) ? Instance._cat.sfxUpgradeLock : Instance._railChargeMax;
            PlayClipDirect(c, 0.85f, 1.08f);
        }

        public static void PlayRailChargeCancel()
        {
            if (Instance == null) return;
            var c = (Instance._cat != null && Instance._cat.sfxUiBack != null) ? Instance._cat.sfxUiBack : Instance._railChargeCancel;
            PlayClipDirect(c, 0.58f, 0.82f);
        }

        public static void PlayUiHover() => PlayClipDirect(Instance != null && Instance._cat != null ? Instance._cat.sfxUiForward : null, 0.22f, 1.35f);
        public static void PlayUiClick() => PlayClipDirect(Instance != null && Instance._cat != null ? Instance._cat.sfxUiForward : null, 0.52f, 1.02f);
        public static void PlayUiBack() => PlayClipDirect(Instance != null && Instance._cat != null ? Instance._cat.sfxUiBack : null, 0.48f, 1.0f);

        public static void PlayWeaponSwitch()
        {
            if (Instance == null) return;
            var c = (Instance._cat != null && Instance._cat.sfxWeaponPlace1 != null) ? Instance._cat.sfxWeaponPlace1 : Instance._weaponSwitch;
            PlayClipDirect(c, 0.65f, 1.18f);
        }

        public static void PlayGateLock()
        {
            if (Instance == null) return;
            var c = (Instance._cat != null && Instance._cat.sfxPneumaticDoor != null) ? Instance._cat.sfxPneumaticDoor : Instance._gateLock;
            PlayClipDirect(c, 0.90f, 0.88f);
        }

        public static void PlayBossShieldBreak()
        {
            if (Instance == null) return;
            var c = PickRandom(Instance._cat != null ? Instance._cat.heavyDestructions : null, Instance._bossShieldBreak);
            PlayClipDirect(c, 0.95f, 0.92f);
        }

        public static void PlayBossOverdrive()
        {
            if (Instance == null) return;
            var c = (Instance._cat != null && Instance._cat.sfxBaseAttack != null) ? Instance._cat.sfxBaseAttack : Instance._bossOverdrive;
            PlayClipDirect(c, 0.90f, 0.85f);
        }

        public static void PlayDroneSummon()
        {
            if (Instance == null) return;
            var c = (Instance._cat != null && Instance._cat.sfxMacrossPlace != null) ? Instance._cat.sfxMacrossPlace : Instance._droneSummon;
            PlayClipDirect(c, 0.72f, 1.12f);
        }

        public static void PlayFootstepWalk() => Play(_ => _._stepWalk, 0.46f, Random.Range(0.92f, 1.08f));
        public static void PlayFootstepRun() => Play(_ => _._stepRun, 0.68f, Random.Range(0.94f, 1.08f));
        public static void PlayJump() => Play(_ => _._jumpClip, 0.62f, Random.Range(0.96f, 1.06f));
        public static void PlayLandNormal() => Play(_ => _._landNormal, 0.68f, Random.Range(0.94f, 1.05f));
        public static void PlayLandHeavy() => Play(_ => _._landHeavy, 0.92f, Random.Range(0.92f, 1.02f));
        public static void PlayEnemyHit() => Play(_ => _._enemyHit, 0.88f, Random.Range(0.96f, 1.08f));
        public static void PlayCritHit() => Play(_ => _._critHit, 0.98f, Random.Range(0.98f, 1.06f));

        public static void PlayEnemyExplode()
        {
            if (Instance == null) return;
            var c = PickRandom(Instance._cat != null ? Instance._cat.enemyExplosions : null, Instance._enemyExplode);
            PlayClipDirect(c, 0.88f, Random.Range(0.92f, 1.08f));
        }

        public static void PlayBladeSlash() => Play(_ => _._bladeSlash, 0.88f, Random.Range(0.92f, 1.08f));
        public static void PlaySlide()
        {
            if (Instance == null) return;
            var c = (Instance._cat != null && Instance._cat.sfxPneumaticDoor != null) ? Instance._cat.sfxPneumaticDoor : Instance._slideWhoosh;
            PlayClipDirect(c, 0.48f, Random.Range(1.42f, 1.56f));
        }
        public static void PlayDodge() => Play(_ => _._dodgeChime, 0.80f, 1.05f);
        public static void PlayPlayerHit(bool shieldBroken)
        {
            if (Instance == null) return;
            if (shieldBroken)
            {
                var c = PickRandom(Instance._cat != null ? Instance._cat.heavyDestructions : null, Instance._shieldBreak);
                PlayClipDirect(c, 0.85f, 1.15f);
            }
            else
            {
                var c = (Instance._cat != null && Instance._cat.sfxBaseAttack != null) ? Instance._cat.sfxBaseAttack : Instance._playerHit;
                PlayClipDirect(c, 0.78f, Random.Range(1.05f, 1.15f));
            }
        }
        public static void PlayShieldRegen() => Play(_ => _._shieldRegen, 0.56f, 1f);
        public static void PlayWaveStart()
        {
            if (Instance == null) return;
            var c = (Instance._cat != null && Instance._cat.sfxZoneEnter != null) ? Instance._cat.sfxZoneEnter : Instance._waveStart;
            PlayClipDirect(c, 0.76f, 1.0f);
        }
        public static void PlayVictory()
        {
            if (Instance == null) return;
            var c = (Instance._cat != null && Instance._cat.sfxVictory != null) ? Instance._cat.sfxVictory : Instance._victory;
            PlayClipDirect(c, 0.36f, 1.0f);
        }
        public static void PlayChestOpen()
        {
            if (Instance == null) return;
            var c = (Instance._cat != null && Instance._cat.sfxUpgradeLock != null) ? Instance._cat.sfxUpgradeLock : Instance._chestOpen;
            PlayClipDirect(c, 0.88f, 0.96f);
        }
        public static void PlayReloadStart()
        {
            if (Instance == null) return;
            var c = (Instance._cat != null && Instance._cat.sfxWeaponPlace1 != null) ? Instance._cat.sfxWeaponPlace1 : Instance._reloadStart;
            PlayClipDirect(c, 0.62f, 0.88f);
        }
        public static void PlayReloadFinish()
        {
            if (Instance == null) return;
            var c = (Instance._cat != null && Instance._cat.sfxWeaponPlace2 != null) ? Instance._cat.sfxWeaponPlace2 : Instance._reloadFinish;
            PlayClipDirect(c, 0.78f, 1.05f);
        }
        public static void PlayEmptyClick() => Play(_ => _._emptyClick, 0.60f, 1f);

        private static void Play(System.Func<CyberAudio, AudioClip> getter, float volume, float pitch)
        {
            if (Instance == null || Instance._pool == null) return;
            var clip = getter(Instance);
            if (clip == null) return;

            var src = Instance._pool[Instance._poolIndex];
            Instance._poolIndex = (Instance._poolIndex + 1) % Instance._pool.Length;
            src.pitch = pitch;
            src.volume = volume * CyberSettings.SfxVolume;
            src.clip = clip;
            src.Play();
        }

    }
}
