using UnityEngine;

namespace CyberKnight
{
    /// <summary>
    /// 纯正硬核 PBR 科幻资产全量注册表（保存在 Assets/Resources/SciFiAssetCatalog.asset）：
    /// 包含全套原生 6m×6m 模块化空间站甲板、双层舱壁、舷窗、玻璃天窗、旋转换气涡轮、液压左右滑门、
    /// 深空星云 Skybox、Unity 官方电影级 4K 赛博机械人 Adam + 高压电击长矛，以及重装变形机甲 Boss。
    /// </summary>
    public class SciFiAssetCatalog : ScriptableObject
    {
        private static SciFiAssetCatalog _cached;
        public static SciFiAssetCatalog Load()
        {
            if (_cached == null) _cached = Resources.Load<SciFiAssetCatalog>("SciFiAssetCatalog");
            return _cached;
        }

        [Header("深空星云天空盒")]
        public Material spaceSkybox;

        [Header("原生 6x6 模块化甲板与天窗顶棚")]
        public GameObject roomFloor3x3;
        public GameObject floorTileA;
        public GameObject floorTileB;
        public GameObject floorPipes;
        public GameObject roofTileA;
        public GameObject roofTileB;
        public GameObject roofGlass;

        [Header("原生 6m 双层空间站舱壁与转角")]
        public GameObject wallSimple1;
        public GameObject wallSimple2;
        public GameObject wallSimple3;
        public GameObject wallSimple5;
        public GameObject wallInvertCoin;
        public GameObject wallInclinedLong;
        public GameObject wallInclinedCoin;
        public GameObject wallPorthole;
        public GameObject wallConsoleLarge;
        public GameObject wallPipesLarge;
        public GameObject wallGearHalf;
        public GameObject simpleColumn;

        [Header("真实机械左右滑动气密防爆门")]
        public GameObject doorwayLarge;
        public GameObject doorLeft;
        public GameObject doorRight;

        [Header("空间站结构与动态设施")]
        public GameObject airingTurbine;
        public GameObject fenceLong;
        public GameObject beamLong;
        public GameObject scifiCrate;
        public GameObject lightCorridor;
        public GameObject lightSide;
        public GameObject intercom;
        public GameObject pipesCluster;
        public GameObject signCaution;
        public GameObject signDanger;
        public GameObject wordZone;
        public GameObject wordDeck;
        public GameObject wordWarning;

        [Header("电影级敌方角色与机甲资产")]
        public GameObject adamModel;
        public AnimationClip adamWalkClip;
        public GameObject guardModel;
        public GameObject guardRifle;
        public AnimationClip luWalkClip;
        public GameObject guardShockPilum;
        public GameObject bossMechPrefab;
        public GameObject turretBaseModel;
        public GameObject turretHeadModel;

        [Header("工作室级实录科幻音效与配乐")]
        public AudioClip[] mgShots;
        public AudioClip[] superTowerShots;
        public AudioClip[] enemyExplosions;
        public AudioClip[] heavyDestructions;
        public AudioClip sfxLaserFire;
        public AudioClip sfxRocketShoot;
        public AudioClip sfxEmpChargeLoop;
        public AudioClip sfxUpgradeLock;
        public AudioClip sfxWeaponPlace1;
        public AudioClip sfxWeaponPlace2;
        public AudioClip sfxMacrossPlace;
        public AudioClip sfxPneumaticDoor;
        public AudioClip sfxBaseAttack;
        public AudioClip sfxZoneEnter;
        public AudioClip sfxEnemyFire;
        public AudioClip sfxUiForward;
        public AudioClip sfxUiBack;
        public AudioClip sfxVictory;
        public AudioClip sfxDefeat;
        public AudioClip bgmCombat;
        public AudioClip bgmMenu;
        public AudioClip bgmStationAmbient;
    }
}
