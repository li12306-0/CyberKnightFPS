using System.Collections.Generic;
using UnityEngine;

namespace CyberKnight
{
    public enum ArenaStage
    {
        TitleScreen = -1,
        InitialRoom = 0,
        CorridorUnlocked = 1,
        SecondRoom = 2,
        SecondCorridorUnlocked = 3,
        BossFight = 4,
        BossDefeated = 5
    }

    /// <summary>
    /// 纯原生 6m×6m 硬核科幻轨道空间站三段式关卡管理器（0 裸露几何方块墙、100% 真实物理碰撞体）：
    /// 1. 轨道主甲板双层机库 (42m × 42m × 8m)：深空星云玻璃天窗、动态旋转换气涡轮、内嵌式不挡路仪表舱壁、
    ///    实体二层检修走道与金属斜坡、重型钢构反应柱与实体战术掩体箱；
    /// 2. 深空观景气密走廊 (6m × 18m × 4m)：两侧太空观景舷窗 + 前后两道真实液压左右滑动气密防爆门；
    /// 3. 核心反应堆处刑室 (42m × 36m × 8m)：4 根窄体钢构反应柱少掩体高压战场 + 3.55m 变形重装机甲 Boss AEGIS-09。
    /// </summary>
    public partial class RoomManager : MonoBehaviour
    {
        private class SlidingAirlock
        {
            public Transform LeftLeaf;
            public Transform RightLeaf;
            public Vector3 LeftClosedLocal;
            public Vector3 RightClosedLocal;
            public Light BeaconLight;
            public Renderer BeaconStrip;
            public bool IsOpen;
            public float OpenBlend;
        }

        public ArenaStage Stage { get; private set; } = ArenaStage.InitialRoom;
        public int CurrentWave { get; private set; }
        public int TotalWaves { get; private set; } = 2;
        public int RemainingEnemies => _aliveEnemies.Count;
        public IReadOnlyList<EnemyBase> AliveEnemies => _aliveEnemies;
        public CyberBoss ActiveBoss { get; private set; }

        public bool IsInTitleScreen => Stage == ArenaStage.TitleScreen;
        public bool IsRoomCleared => Stage >= ArenaStage.CorridorUnlocked;
        public bool IsBossDefeated => Stage == ArenaStage.BossDefeated;
        public bool IsChestOpened { get; private set; }
        public bool IsChestMenuOpen { get; private set; }
        public bool IsNearChest { get; private set; }
        public string LastPickedWeaponName { get; private set; }
        public float RifleBannerTimer { get; private set; }
        public int TotalKills { get; private set; }
        public float RunTime { get; private set; }

        private Transform _player;
        private PlayerHealth _playerHealth;
        private CyberPistol _pistol;
        private readonly List<EnemyBase> _aliveEnemies = new List<EnemyBase>();

        private SlidingAirlock _hangarNorthAirlock;
        private SlidingAirlock _room2SouthAirlock;
        private SlidingAirlock _room2NorthAirlock;
        private SlidingAirlock _bossSouthAirlock;
        private readonly List<Transform> _spinningTurbines = new List<Transform>();

        private GameObject _rewardChest;
        private Transform _chestLid;
        private Quaternion _chestLidBaseRot;
        private float _lidOpenAngle;

        private readonly List<GameObject> _staticBatchTargets = new List<GameObject>();
        private static readonly List<Light> _arenaLights = new List<Light>();
        private static GameObject _detailPropsRoot;

        // 分区动态裁剪根节点：紧闭气密门后的房间自动 SetActive(false)，立减 65% 渲染面数与点光源开销！
        private GameObject _zone1Root;
        private GameObject _zone2CorridorRoot;
        private GameObject _zone2RoomRoot;
        private GameObject _zone2BridgeRoot;
        private GameObject _zone3BossRoot;

        private void UpdateZoneVisibility()
        {
            if (_zone1Root == null) return;
            switch (Stage)
            {
                case ArenaStage.TitleScreen:
                case ArenaStage.InitialRoom:
                    _zone1Root.SetActive(true);
                    if (_zone2CorridorRoot != null) _zone2CorridorRoot.SetActive(false);
                    if (_zone2RoomRoot != null) _zone2RoomRoot.SetActive(false);
                    if (_zone2BridgeRoot != null) _zone2BridgeRoot.SetActive(false);
                    if (_zone3BossRoot != null) _zone3BossRoot.SetActive(false);
                    break;
                case ArenaStage.CorridorUnlocked:
                    _zone1Root.SetActive(true);
                    if (_zone2CorridorRoot != null) _zone2CorridorRoot.SetActive(true);
                    if (_zone2RoomRoot != null) _zone2RoomRoot.SetActive(true);
                    if (_zone2BridgeRoot != null) _zone2BridgeRoot.SetActive(false);
                    if (_zone3BossRoot != null) _zone3BossRoot.SetActive(false);
                    break;
                case ArenaStage.SecondRoom:
                    _zone1Root.SetActive(false);
                    if (_zone2CorridorRoot != null) _zone2CorridorRoot.SetActive(false);
                    if (_zone2RoomRoot != null) _zone2RoomRoot.SetActive(true);
                    if (_zone2BridgeRoot != null) _zone2BridgeRoot.SetActive(false);
                    if (_zone3BossRoot != null) _zone3BossRoot.SetActive(false);
                    break;
                case ArenaStage.SecondCorridorUnlocked:
                    _zone1Root.SetActive(false);
                    if (_zone2CorridorRoot != null) _zone2CorridorRoot.SetActive(false);
                    if (_zone2RoomRoot != null) _zone2RoomRoot.SetActive(true);
                    if (_zone2BridgeRoot != null) _zone2BridgeRoot.SetActive(true);
                    if (_zone3BossRoot != null) _zone3BossRoot.SetActive(true);
                    break;
                case ArenaStage.BossFight:
                case ArenaStage.BossDefeated:
                    _zone1Root.SetActive(false);
                    if (_zone2CorridorRoot != null) _zone2CorridorRoot.SetActive(false);
                    if (_zone2RoomRoot != null) _zone2RoomRoot.SetActive(false);
                    if (_zone2BridgeRoot != null) _zone2BridgeRoot.SetActive(false);
                    if (_zone3BossRoot != null) _zone3BossRoot.SetActive(true);
                    break;
            }
        }

        public static void SetArenaLightsEnabled(bool enabled)
        {
            for (int i = _arenaLights.Count - 1; i >= 0; i--)
            {
                if (_arenaLights[i] == null) { _arenaLights.RemoveAt(i); continue; }
                _arenaLights[i].enabled = enabled;
            }
        }

        public static void SetDetailPropsEnabled(bool enabled)
        {
            if (_detailPropsRoot != null) _detailPropsRoot.SetActive(enabled);
        }

        public void Initialize(Transform player, PlayerHealth playerHealth, CyberPistol pistol, bool startInTitleScreen = false)
        {
            _player = player;
            _playerHealth = playerHealth;
            _pistol = pistol;

            BuildOrbitalStationWorld();

            if (startInTitleScreen)
                EnterTitleScreen();
            else
                StartNewRun();
        }

        public void EnterTitleScreen()
        {
            ClearAllCombatEntities();
            Stage = ArenaStage.TitleScreen;
            IsChestMenuOpen = false;
            IsNearChest = false;

            SetAirlockOpen(_hangarNorthAirlock, false, instant: true);
            SetAirlockOpen(_room2SouthAirlock, true, instant: true);
            SetAirlockOpen(_room2NorthAirlock, false, instant: true);
            SetAirlockOpen(_bossSouthAirlock, true, instant: true);

            var pc = _player != null ? _player.GetComponent<PlayerController>() : null;
            if (pc != null)
            {
                pc.SetSkillCooldownSlowed(false);
                pc.SetTitleCameraMode(true);
            }
            CyberAudio.SetMusicState(CyberMusicState.Calm);
        }

        public void StartGameFromTitle()
        {
            var pc = _player != null ? _player.GetComponent<PlayerController>() : null;
            if (pc != null) pc.SetTitleCameraMode(false);
            StartNewRun();
        }

        private void Update()
        {
            // 顶棚巨型工业换气涡轮持续动态旋转（赋予空间站真实运转生命力）
            for (int i = 0; i < _spinningTurbines.Count; i++)
            {
                if (_spinningTurbines[i] != null)
                {
                    float speed = (i == _spinningTurbines.Count - 1) ? 46f : 24f;
                    _spinningTurbines[i].Rotate(Vector3.up, speed * Time.deltaTime, Space.Self);
                }
            }

            UpdateAirlockAnimation(_hangarNorthAirlock);
            UpdateAirlockAnimation(_room2SouthAirlock);
            UpdateAirlockAnimation(_room2NorthAirlock);
            UpdateAirlockAnimation(_bossSouthAirlock);

            if (Stage == ArenaStage.TitleScreen) return;
            if (Time.timeScale == 0f) return;

            if (IsChestMenuOpen)
            {
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(CyberSettings.InteractKey))
                {
                    CloseChestMenu();
                }
                return;
            }

            bool endScreenRestart = (_playerHealth != null && _playerHealth.IsDead) || IsBossDefeated;
            if (Input.GetKeyDown(CyberSettings.RestartKey) || (endScreenRestart && Input.GetKeyDown(KeyCode.Return)))
            {
                StartNewRun();
                return;
            }

            if (RifleBannerTimer > 0f)
                RifleBannerTimer = Mathf.Max(0f, RifleBannerTimer - Time.deltaTime);

            if (!IsBossDefeated && (_playerHealth == null || !_playerHealth.IsDead))
            {
                RunTime += Time.deltaTime;
            }

            // 怪物核心掉落检测：靠近按 E 直接现场拔取插进当前手持武器导轨！
            MonsterCorePickup.RefreshNearest(_player);
            if (MonsterCorePickup.NearestToPlayer != null && Input.GetKeyDown(CyberSettings.InteractKey))
            {
                var pickup = MonsterCorePickup.NearestToPlayer;
                if (_pistol != null) _pistol.EquipCore(pickup.CoreId);
                Destroy(pickup.gameObject);
                return;
            }

            if (_rewardChest != null)
            {
                if (!IsChestOpened)
                {
                    _rewardChest.transform.Rotate(Vector3.up, 36f * Time.deltaTime);
                }
                else if (_chestLid != null)
                {
                    _lidOpenAngle = Mathf.Lerp(_lidOpenAngle, -105f, Time.deltaTime * 6f);
                    _chestLid.localRotation = _chestLidBaseRot * Quaternion.Euler(_lidOpenAngle, 0f, 0f);
                }

                if (_player != null && Stage == ArenaStage.CorridorUnlocked)
                {
                    float dist = Vector3.Distance(_player.position, _rewardChest.transform.position);
                    IsNearChest = dist <= 3.8f;
                    if (IsNearChest && Input.GetKeyDown(CyberSettings.InteractKey))
                    {
                        OpenChestMenu();
                    }
                }
                else
                {
                    IsNearChest = false;
                }
            }
            else
            {
                IsNearChest = false;
            }

            // 玩家穿过 1 号观景气密走廊踏入 2 号琥珀三线冷却甲板（z >= 39.5m）→ 锁死南门，开启 2 号厅战斗！
            if (Stage == ArenaStage.CorridorUnlocked && _player != null && _player.position.z >= 39.5f)
            {
                EnterSecondRoom();
            }
            // 玩家穿过转接气密桥踏入核心反应室（z >= 81.5m）→ 液压防爆门轰然锁死，开启 Boss 战！
            else if (Stage == ArenaStage.SecondCorridorUnlocked && _player != null && _player.position.z >= 81.5f)
            {
                StartBossFight();
            }
        }

        private static void SetAirlockOpen(SlidingAirlock door, bool open, bool instant = false)
        {
            if (door == null) return;
            door.IsOpen = open;
            if (instant) door.OpenBlend = open ? 1f : 0f;

            Color c = open ? new Color(0.12f, 1.0f, 0.58f) : CyberMaterials.PaletteCrimson;
            if (door.BeaconLight != null) door.BeaconLight.color = c;
            if (door.BeaconStrip != null)
            {
                door.BeaconStrip.sharedMaterial = open ? CyberMaterials.NeonCyan : CyberMaterials.NeonCrimson;
            }
        }

        private static void UpdateAirlockAnimation(SlidingAirlock door)
        {
            if (door == null || door.LeftLeaf == null || door.RightLeaf == null) return;
            float target = door.IsOpen ? 1f : 0f;
            door.OpenBlend = Mathf.MoveTowards(door.OpenBlend, target, Time.deltaTime * 1.85f);
            float slide = Mathf.SmoothStep(0f, 2.48f, door.OpenBlend);
            door.LeftLeaf.localPosition = door.LeftClosedLocal + Vector3.left * slide;
            door.RightLeaf.localPosition = door.RightClosedLocal + Vector3.right * slide;
        }

        private void ClearAllCombatEntities()
        {
            foreach (var e in _aliveEnemies)
            {
                if (e != null) Destroy(e.gameObject);
            }
            _aliveEnemies.Clear();
            ActiveBoss = null;

            foreach (var proj in FindObjectsOfType<EnemyProjectile>()) Destroy(proj.gameObject);
            foreach (var wave in FindObjectsOfType<PlasmaSlashWave>()) Destroy(wave.gameObject);
            foreach (var pWave in FindObjectsOfType<PlayerSlashWave>()) Destroy(pWave.gameObject);
            MonsterCorePickup.ClearAll();

            if (_rewardChest != null)
            {
                Destroy(_rewardChest);
                _rewardChest = null;
                _chestLid = null;
            }
        }

        public void StartNewRun()
        {
            ClearAllCombatEntities();

            if (_player != null)
            {
                var cc = _player.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                _player.position = new Vector3(0f, 0.2f, -19.5f);
                _player.rotation = Quaternion.identity;
                if (cc != null) cc.enabled = true;
            }

            if (_playerHealth != null) _playerHealth.ResetHealth();
            if (_pistol != null) _pistol.ResetWeaponsForNewRun();
            var resetPc = _player != null ? _player.GetComponent<PlayerController>() : null;
            if (resetPc != null)
            {
                resetPc.ResetMotionState();
                resetPc.SetSkillCooldownSlowed(false);
                resetPc.SetTitleCameraMode(false);
                resetPc.SetMenuOverlay(false);
                resetPc.SetPaused(false);
            }

            Stage = ArenaStage.InitialRoom;
            IsChestOpened = false;
            IsChestMenuOpen = false;
            IsNearChest = false;
            RifleBannerTimer = 0f;
            _lidOpenAngle = 0f;
            TotalKills = 0;
            RunTime = 0f;
            CurrentWave = 1;

            SetAirlockOpen(_hangarNorthAirlock, false, instant: true);
            SetAirlockOpen(_room2SouthAirlock, true, instant: true);
            SetAirlockOpen(_room2NorthAirlock, false, instant: true);
            SetAirlockOpen(_bossSouthAirlock, true, instant: true);
            UpdateZoneVisibility();

            SpawnWave(CurrentWave);
            CyberAudio.SetMusicState(CyberMusicState.Combat);
            CyberAudio.PlayWaveStart();
        }

        private void SpawnWave(int wave)
        {
            if (wave == 1)
            {
                SpawnDrone(new Vector3(-9.5f, 3.2f, 3.5f), isBossRoom: false);
                SpawnDrone(new Vector3(0f, 3.6f, 11.5f), isBossRoom: false);
                SpawnDrone(new Vector3(9.5f, 3.2f, 3.5f), isBossRoom: false);
                SpawnTurret(new Vector3(-5.2f, 0f, 12.0f));
                SpawnTurret(new Vector3(5.2f, 0f, 12.0f));
            }
            else
            {
                // 1 号厅第 2 波新增镇场精英「磁暴幽灵猎手」（必掉精英核心 VOLT）+ 双刃刀兵 + 无人机 + 二层高台炮台
                SpawnVoltStalker(new Vector3(0f, 0.15f, 12.5f));
                SpawnBlader(new Vector3(-8.5f, 0.15f, 11.0f));
                SpawnBlader(new Vector3(8.5f, 0.15f, 11.0f));
                SpawnDrone(new Vector3(-11.5f, 3.5f, 6.5f), isBossRoom: false);
                SpawnDrone(new Vector3(11.5f, 3.5f, 6.5f), isBossRoom: false);
                // 二层两侧实体检修高台重装激光炮塔！
                SpawnTurret(new Vector3(-17.8f, 2.4f, -3.0f));
                SpawnTurret(new Vector3(17.8f, 2.4f, -3.0f));
                CyberHUD.SpawnFloatingBanner(new Vector3(0f, 3.0f, 11.0f), "⚠ 警告 · 1号厅精英「磁暴幽灵猎手」登场", CyberUguiFactory.AccentTeal);
            }
        }

        private void SpawnVoltStalker(Vector3 pos)
        {
            var go = new GameObject("CyberVoltStalker_Elite");
            go.transform.position = pos;
            var elite = go.AddComponent<CyberVoltStalker>();
            elite.Initialize(_player);
            elite.OnDied += HandleEnemyDied;
            _aliveEnemies.Add(elite);
        }

        private void SpawnBlader(Vector3 pos)
        {
            var go = new GameObject("CyberBlader_Adam");
            go.transform.position = pos;
            var blader = go.AddComponent<CyberBlader>();
            // 与盾兵/加特林精英一致，把近战刀兵也限制在当前房间内部，防止任何情况下被挤到墙外
            if (pos.z > 30f) blader.SetArenaBounds(new Vector2(-13.8f, 13.8f), new Vector2(37.5f, 70.5f));
            else blader.SetArenaBounds(new Vector2(-19.5f, 19.5f), new Vector2(-22.5f, 16.5f));
            blader.Initialize(_player);
            blader.OnDied += HandleEnemyDied;
            _aliveEnemies.Add(blader);
        }

        private void SpawnDrone(Vector3 pos, bool isBossRoom, bool isRoom2 = false)
        {
            var go = new GameObject("HoverDrone");
            go.transform.position = pos;
            var drone = go.AddComponent<HoverDrone>();
            if (isRoom2)
            {
                drone.boundsX = new Vector2(-13.2f, 13.2f);
                drone.boundsZ = new Vector2(38.0f, 70.0f);
            }
            else if (isBossRoom)
            {
                drone.boundsX = new Vector2(-18.2f, 18.2f);
                drone.boundsZ = new Vector2(81.0f, 111.2f);
            }
            else
            {
                drone.boundsX = new Vector2(-18.2f, 18.2f);
                drone.boundsZ = new Vector2(-21.5f, 15.5f);
            }
            drone.Initialize(_player);
            drone.OnDied += HandleEnemyDied;
            _aliveEnemies.Add(drone);
        }

        private void SpawnAegisGuard(Vector3 pos)
        {
            var go = new GameObject("CyberAegisGuard");
            go.transform.position = pos;
            var guard = go.AddComponent<CyberAegisGuard>();
            guard.SetArenaBounds(new Vector2(-13.2f, 13.2f), new Vector2(38.0f, 70.0f));
            guard.Initialize(_player);
            guard.OnDied += HandleEnemyDied;
            _aliveEnemies.Add(guard);
        }

        private void SpawnGatlingElite(Vector3 pos)
        {
            var go = new GameObject("CyberGatlingElite_Vulcan");
            go.transform.position = pos;
            var elite = go.AddComponent<CyberGatlingElite>();
            elite.SetArenaBounds(new Vector2(-13.2f, 13.2f), new Vector2(38.0f, 70.0f));
            elite.Initialize(_player);
            elite.OnDied += HandleEnemyDied;
            _aliveEnemies.Add(elite);
        }

        private void EnterSecondRoom()
        {
            Stage = ArenaStage.SecondRoom;
            CurrentWave = 1;
            IsNearChest = false;
            SetAirlockOpen(_room2SouthAirlock, false);
            UpdateZoneVisibility();
            CyberAudio.PlayGateLock();
            CyberAudio.SetMusicState(CyberMusicState.Combat);
            SpawnRoom2Wave(CurrentWave);
            CyberAudio.PlayWaveStart();
        }

        private void SpawnRoom2Wave(int wave)
        {
            if (wave == 1)
            {
                // 中央反应沟槽推进 1 名 Tripo 重装盾兵 + 东翼迂回 1 名盾兵 + 空中压制无人机 + 北端炮台
                SpawnAegisGuard(new Vector3(0f, 0.15f, 58.0f));
                SpawnAegisGuard(new Vector3(10.0f, 0.15f, 54.0f));
                SpawnDrone(new Vector3(-10.0f, 3.6f, 55.0f), isBossRoom: false, isRoom2: true);
                SpawnDrone(new Vector3(0f, 3.8f, 64.0f), isBossRoom: false, isRoom2: true);
                SpawnTurret(new Vector3(-10.0f, 0f, 66.0f));
            }
            else
            {
                // 第二波镇场高潮：重装六管加特林精英登场 + 侧翼盾兵 + 刀兵突袭 + 双无人机掩护！
                SpawnGatlingElite(new Vector3(0f, 0.15f, 63.0f));
                SpawnAegisGuard(new Vector3(-10.0f, 0.15f, 56.0f));
                SpawnBlader(new Vector3(10.2f, 0.15f, 58.0f));
                SpawnDrone(new Vector3(-9.5f, 3.8f, 63.0f), isBossRoom: false, isRoom2: true);
                SpawnDrone(new Vector3(9.5f, 3.8f, 63.0f), isBossRoom: false, isRoom2: true);
                CyberHUD.SpawnFloatingBanner(new Vector3(0f, 3.2f, 60f), "⚠ 警告 · 重装加特林精英登场", CyberUguiFactory.AccentCoral);
            }
        }

        private void OnSecondRoomCleared()
        {
            Stage = ArenaStage.SecondCorridorUnlocked;
            SetAirlockOpen(_room2NorthAirlock, true);
            SetAirlockOpen(_bossSouthAirlock, true);
            UpdateZoneVisibility();
            if (_playerHealth != null) _playerHealth.RestoreFull();
            CyberAudio.SetMusicState(CyberMusicState.Calm);
            CyberAudio.PlayVictory();
        }

        private void SpawnTurret(Vector3 pos)
        {
            var go = new GameObject("CyberTurret");
            go.transform.position = pos;
            var turret = go.AddComponent<CyberTurret>();
            turret.Initialize(_player);
            turret.OnDied += HandleEnemyDied;
            _aliveEnemies.Add(turret);
        }

        private void HandleEnemyDied(EnemyBase enemy)
        {
            _aliveEnemies.Remove(enemy);
            TotalKills++;

            if (Stage == ArenaStage.InitialRoom && _aliveEnemies.Count == 0)
            {
                if (CurrentWave < TotalWaves)
                {
                    CurrentWave++;
                    SpawnWave(CurrentWave);
                    CyberAudio.PlayWaveStart();
                }
                else
                {
                    OnInitialRoomCleared();
                }
            }
            else if (Stage == ArenaStage.SecondRoom && _aliveEnemies.Count == 0)
            {
                if (CurrentWave < TotalWaves)
                {
                    CurrentWave++;
                    SpawnRoom2Wave(CurrentWave);
                    CyberAudio.PlayWaveStart();
                }
                else
                {
                    OnSecondRoomCleared();
                }
            }
            else if (Stage == ArenaStage.BossFight && enemy == ActiveBoss)
            {
                OnBossDefeated();
            }
        }

        private void OnInitialRoomCleared()
        {
            Stage = ArenaStage.CorridorUnlocked;
            // 液压气密防爆门向两侧滑开，打通深空观景走廊！
            SetAirlockOpen(_hangarNorthAirlock, true);
            UpdateZoneVisibility();
            SpawnWeaponChest();
            CyberAudio.SetMusicState(CyberMusicState.Calm);
            CyberAudio.PlayVictory();
        }

        private void StartBossFight()
        {
            Stage = ArenaStage.BossFight;

            // 锁死 Boss 房入口气密防爆滑门并裁剪前序房间，Boss 战满血满帧！
            SetAirlockOpen(_bossSouthAirlock, false);
            UpdateZoneVisibility();
            CyberAudio.PlayGateLock();

            if (_playerHealth != null) _playerHealth.SetShieldInterference(true);
            var bossPc = _player != null ? _player.GetComponent<PlayerController>() : null;
            if (bossPc != null) bossPc.SetSkillCooldownSlowed(true);

            var bossObj = new GameObject("CyberBoss_AEGIS09");
            bossObj.transform.position = new Vector3(0f, 0.05f, 102.5f);
            bossObj.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            var boss = bossObj.AddComponent<CyberBoss>();
            boss.SetArenaBounds(new Vector2(-18.2f, 18.2f), new Vector2(81.0f, 111.2f));
            boss.Initialize(_player);
            boss.OnDied += HandleEnemyDied;
            boss.OnDroneSummoned += HandleBossSummonedDrone;

            ActiveBoss = boss;
            _aliveEnemies.Add(boss);

            CyberAudio.SetMusicState(CyberMusicState.Boss);
            CyberAudio.PlayBossOverdrive();

            if (bossPc != null) bossPc.AddShake(0.18f);
        }

        private void HandleBossSummonedDrone(HoverDrone drone)
        {
            if (drone == null) return;
            drone.OnDied += HandleEnemyDied;
            _aliveEnemies.Add(drone);
        }

        private void OnBossDefeated()
        {
            Stage = ArenaStage.BossDefeated;
            ActiveBoss = null;

            if (_playerHealth != null) _playerHealth.SetShieldInterference(false);
            var clearPc = _player != null ? _player.GetComponent<PlayerController>() : null;
            if (clearPc != null) clearPc.SetSkillCooldownSlowed(false);
            SetAirlockOpen(_bossSouthAirlock, true);

            for (int i = _aliveEnemies.Count - 1; i >= 0; i--)
            {
                if (_aliveEnemies[i] == null) _aliveEnemies.RemoveAt(i);
            }
            foreach (var proj in FindObjectsOfType<EnemyProjectile>()) Destroy(proj.gameObject);
            foreach (var wave in FindObjectsOfType<PlasmaSlashWave>()) Destroy(wave.gameObject);
            foreach (var pWave in FindObjectsOfType<PlayerSlashWave>()) Destroy(pWave.gameObject);
            MonsterCorePickup.ClearAll();

            CyberAudio.SetMusicState(CyberMusicState.Calm);
            CyberAudio.PlayVictory();
        }

        private void SpawnWeaponChest()
        {
            _rewardChest = new GameObject("CyberWeaponChest");
            _rewardChest.transform.position = new Vector3(0f, 0.08f, -3.0f);

            var tripoChest = CyberModelLoader.InstantiateTripoNormalized(
                "CyberChest_Tripo", _rewardChest.transform,
                targetSize: 1.55f,
                matchHeightElseLength: false,
                alignFeetToZero: true,
                localOffset: Vector3.zero,
                localEuler: new Vector3(-90f, 0f, 0f));
            if (tripoChest == null)
            {
                var model = CyberModelLoader.TryInstantiate("CyberChest", _rewardChest.transform, Vector3.zero, Vector3.zero, Vector3.one * 1.18f);
                if (model != null)
                {
                    _chestLid = CyberModelLoader.FindChildRecursive(model.transform, "ChestLid");
                    if (_chestLid != null) _chestLidBaseRot = _chestLid.localRotation;
                }
            }

            var lightObj = new GameObject("ChestLight");
            lightObj.transform.SetParent(_rewardChest.transform, false);
            lightObj.transform.localPosition = Vector3.up * 1.2f;
            var l = lightObj.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = CyberMaterials.PaletteGold;
            l.range = 10f;
            l.intensity = 2.4f;
        }

        public void OpenChestMenu()
        {
            if (IsChestMenuOpen) return;
            IsChestMenuOpen = true;

            if (!IsChestOpened)
            {
                IsChestOpened = true;
                CyberAudio.PlayChestOpen();
                SpawnChestBurst();
            }

            var pc = _player != null ? _player.GetComponent<PlayerController>() : null;
            if (pc != null) pc.SetMenuOverlay(true);
        }

        public void SelectChestWeapon(WeaponKind kind)
        {
            if (_pistol != null)
            {
                _pistol.AcquireWeaponFromChest(kind);
                LastPickedWeaponName = CyberPistol.GetSpec(kind).DisplayName;
                RifleBannerTimer = 3.6f;
            }
            CloseChestMenu();
        }

        public void CloseChestMenu()
        {
            IsChestMenuOpen = false;
            var pc = _player != null ? _player.GetComponent<PlayerController>() : null;
            if (pc != null) pc.SetMenuOverlay(false);
        }

        private void SpawnChestBurst()
        {
            var burstObj = new GameObject("ChestUpgradeBurst");
            burstObj.transform.position = new Vector3(0f, 0.75f, -3.0f);
            var ps = burstObj.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 0.8f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 11f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
            main.startColor = CyberMaterials.PaletteGold;
            main.gravityModifier = 0.45f;
            main.maxParticles = 45;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 36) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.35f;

            var psr = burstObj.GetComponent<ParticleSystemRenderer>();
            psr.material = CyberMaterials.GetEnergyBeamMat(CyberMaterials.PaletteGold * 2.2f);
            ps.Play();
            Destroy(burstObj, 1.5f);
        }

    }
}
