#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace CyberKnight.Editor
{
    public static class SciFiAssetCatalogBuilder
    {
        private const string CatalogPath = "Assets/Resources/SciFiAssetCatalog.asset";

        [MenuItem("CyberKnight/Rebuild Sci-Fi Asset Catalog")]
        public static SciFiAssetCatalog BuildOrUpdateCatalog()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");

            var cat = AssetDatabase.LoadAssetAtPath<SciFiAssetCatalog>(CatalogPath);
            if (cat == null)
            {
                cat = ScriptableObject.CreateInstance<SciFiAssetCatalog>();
                AssetDatabase.CreateAsset(cat, CatalogPath);
            }

            const string ccBase = "Assets/_Creepy_Cat/_3D Scifi Kit Starter Kit_HD/";
            const string cc = ccBase + "_Prefabs/";

            cat.spaceSkybox = AssetDatabase.LoadAssetAtPath<Material>(ccBase + "_Textures/_Skybox/Skybox.mat");

            cat.roomFloor3x3 = LoadGo(cc + "Floors/Room_Floor_3x3.prefab");
            cat.floorTileA = LoadGo(cc + "Floors/Floor_Squared_01_6x6.prefab");
            cat.floorTileB = LoadGo(cc + "Floors/Floor_Squared_02_6x6.prefab");
            cat.floorPipes = LoadGo(cc + "Floors/Floor_Pipes_01.prefab");
            cat.roofTileA = LoadGo(cc + "Roofs/Roof_Squared_01_6x6.prefab");
            cat.roofTileB = LoadGo(cc + "Roofs/Roof_Squared_02_6x6.prefab");
            cat.roofGlass = LoadGo(cc + "Roofs/Roof_Glass_01_6x6.prefab");

            cat.wallSimple1 = LoadGo(cc + "Walls/Wall_Simple_01_Long.prefab");
            cat.wallSimple2 = LoadGo(cc + "Walls/Wall_Simple_02_Long.prefab");
            cat.wallSimple3 = LoadGo(cc + "Walls/Wall_Simple_03_Long.prefab");
            cat.wallSimple5 = LoadGo(cc + "Walls/Wall_Simple_05_Long.prefab");
            cat.wallInvertCoin = LoadGo(cc + "Walls/Wall_Simple_01_InvertCoin.prefab");
            cat.wallInclinedLong = LoadGo(cc + "Walls/Wall_Inclined_01_Long.prefab");
            cat.wallInclinedCoin = LoadGo(cc + "Walls/Wall_Inclined_01_Coin.prefab");
            cat.wallPorthole = LoadGo(cc + "Walls/Porthole_01_Long.prefab");
            cat.wallConsoleLarge = LoadGo(cc + "Walls/Wall_Console_01_Large.prefab");
            cat.wallPipesLarge = LoadGo(cc + "Walls/Wall_Pipes_01_Large.prefab");
            cat.wallGearHalf = LoadGo(cc + "Walls/Wall_Gear_02_Half.prefab");
            cat.simpleColumn = LoadGo(ccBase + "_Your_Hown_Prefabs/Simple_Column_01.prefab");

            cat.doorwayLarge = LoadGo(cc + "Doors/DoorWay_01_Large.prefab");
            cat.doorLeft = LoadGo(cc + "Doors/Door_Left_01.prefab");
            cat.doorRight = LoadGo(cc + "Doors/Door_Right_01.prefab");

            cat.airingTurbine = LoadGo(cc + "Props/Airing_01.prefab");
            cat.fenceLong = LoadGo(cc + "Fences/Fence_Long_01.prefab");
            cat.beamLong = LoadGo(cc + "Stuff/Beam_01.prefab");
            cat.scifiCrate = LoadGo(cc + "Props/Crate_01.prefab");
            cat.lightCorridor = LoadGo(cc + "Lights/Light_Corridor_01.prefab");
            cat.lightSide = LoadGo(cc + "Lights/Light_SideLight_01.prefab");
            cat.intercom = LoadGo(cc + "Stuff/Intercom_01.prefab");
            cat.pipesCluster = LoadGo(cc + "Stuff/Pipes_02.prefab");
            cat.signCaution = LoadGo(cc + "Symbols/Sign_Caution_01.prefab");
            cat.signDanger = LoadGo(cc + "Symbols/Sign_Danger_01.prefab");
            cat.wordZone = LoadGo(cc + "Symbols/Word_Zone.prefab");
            cat.wordDeck = LoadGo(cc + "Symbols/Word_Deck.prefab");
            cat.wordWarning = LoadGo(cc + "Symbols/Word_Warning.prefab");

            cat.adamModel = LoadGo("Assets/UnityTechnologies/Adam Character Pack/Adam/Adam.FBX");
            cat.adamWalkClip = LoadClipFromFbx("Assets/UnityTechnologies/Adam Character Pack/Adam/Adam_Walk.FBX", "Adam_Walk");
            cat.guardModel = LoadGo("Assets/UnityTechnologies/Adam Character Pack/Guard/Guard.FBX");
            cat.guardRifle = LoadGo("Assets/UnityTechnologies/Adam Character Pack/Guard/Rifle.FBX");
            cat.luWalkClip = LoadClipFromFbx("Assets/UnityTechnologies/Adam Character Pack/Lu/Lu_Walk.FBX", "Lu_Walk");
            cat.guardShockPilum = LoadGo("Assets/UnityTechnologies/Adam Character Pack/Guard/WPN_Guard_ShockPilum.fbx");
            cat.bossMechPrefab = LoadGo("Assets/TransformingRobot/Prefab/TransformingRobot.prefab");
            cat.turretBaseModel = LoadGo("Assets/UnityTechnologies/TowerDefenseTemplate/Models/Towers/Laser/LaserTower_BASE_L03.fbx");
            cat.turretHeadModel = LoadGo("Assets/UnityTechnologies/TowerDefenseTemplate/Models/Towers/Laser/LaserTower_TURRET_L03.fbx");

            // 工作室级实录科幻音效与配乐（彻底取代廉价代码波形合成音！）
            const string tdAudio = "Assets/UnityTechnologies/TowerDefenseTemplate/Audio/";
            const string ccAudio = ccBase + "_Sounds/";

            var mgList = new System.Collections.Generic.List<AudioClip>();
            for (int i = 1; i <= 14; i++)
            {
                var c = LoadAudio($"{tdAudio}SFX/Towers/MachineGun/MG {i}.wav");
                if (c != null) mgList.Add(c);
            }
            cat.mgShots = mgList.ToArray();

            var superList = new System.Collections.Generic.List<AudioClip>();
            for (int i = 1; i <= 7; i++)
            {
                var c = LoadAudio($"{tdAudio}SFX/Towers/SuperTower/Super Tower Shot {i}.wav");
                if (c != null) superList.Add(c);
            }
            cat.superTowerShots = superList.ToArray();

            var expList = new System.Collections.Generic.List<AudioClip>();
            var destList = new System.Collections.Generic.List<AudioClip>();
            for (int i = 1; i <= 5; i++)
            {
                var e = LoadAudio($"{tdAudio}SFX/Enemies Exploding/Enemies Exploding {i}.wav");
                if (e != null) expList.Add(e);
                var d = LoadAudio($"{tdAudio}SFX/Tower Destruction/Destruction {i}.wav");
                if (d != null) destList.Add(d);
            }
            cat.enemyExplosions = expList.ToArray();
            cat.heavyDestructions = destList.ToArray();

            cat.sfxLaserFire = LoadAudio(tdAudio + "SFX/Towers/Laser/LaserFire.wav");
            cat.sfxRocketShoot = LoadAudio(tdAudio + "SFX/Towers/RocketLauncher/Rocket Tower Shoot.wav");
            cat.sfxEmpChargeLoop = LoadAudio(tdAudio + "UI/TD EMP Idle.wav");
            cat.sfxUpgradeLock = LoadAudio(tdAudio + "UI/TD Tower Upgrade.wav");
            cat.sfxWeaponPlace1 = LoadAudio(tdAudio + "SFX/Weapon Placement 1.wav");
            cat.sfxWeaponPlace2 = LoadAudio(tdAudio + "SFX/Weapon Placement 2.wav");
            cat.sfxMacrossPlace = LoadAudio(tdAudio + "SFX/Macross Placement.wav");
            cat.sfxPneumaticDoor = LoadAudio(ccAudio + "Pneumatic-door.wav");
            cat.sfxBaseAttack = LoadAudio(tdAudio + "SFX/Base Attack/base_attack.wav");
            cat.sfxZoneEnter = LoadAudio(tdAudio + "SFX/Base Attack/zone_enter.wav");
            cat.sfxEnemyFire = LoadAudio(tdAudio + "SFX/Enemy Fire.wav");
            cat.sfxUiForward = LoadAudio(tdAudio + "UI/ui_sound_forward.mp3");
            cat.sfxUiBack = LoadAudio(tdAudio + "UI/ui_sound_back.mp3");
            cat.sfxVictory = LoadAudio(tdAudio + "UI/TD Victory.wav");
            cat.sfxDefeat = LoadAudio(tdAudio + "UI/TD Defeat .wav");
            cat.bgmCombat = LoadAudio(tdAudio + "Music/Game Music.mp3");
            cat.bgmMenu = LoadAudio(tdAudio + "Music/Menu Music.mp3");
            cat.bgmStationAmbient = LoadAudio(ccAudio + "Ambiant_Loop.wav");

            // 统一将全部保留的轻量化低模 Tripo 资产设为平滑法线 + 压缩网格，贴图限至 1024 兼顾核显显存与安装包瘦身
            EnsureAllTripoSourceFbxImported();
            // 将 1.5GB 的 4K 空间站/角色环境贴图统一压缩至 1024（天空盒保持 2048，UI 字体 0 压缩），大幅降低核显显存带宽并显著提帧！
            OptimizeEnvironmentAndCharacterTextures();

            EditorUtility.SetDirty(cat);
            AssetDatabase.SaveAssets();
            Debug.Log("[SciFiAssetCatalogBuilder] 已成功生成全量轻量化低模空间站、角色与工作室实录音效资产目录！");
            return cat;
        }

        private static void OptimizeEnvironmentAndCharacterTextures()
        {
            string[] folders =
            {
                "Assets/_Creepy_Cat/_3D Scifi Kit Starter Kit_HD/_Textures",
                "Assets/UnityTechnologies/Adam Character Pack"
            };
            int updated = 0;
            foreach (string folder in folders)
            {
                if (!AssetDatabase.IsValidFolder(folder)) continue;
                foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (path.ToLowerInvariant().Contains("skybox")) continue;
                    var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (ti == null) continue;
                    bool ch = false;
                    if (ti.maxTextureSize > 1024) { ti.maxTextureSize = 1024; ch = true; }
                    if (ti.textureCompression == TextureImporterCompression.Uncompressed)
                    {
                        ti.textureCompression = TextureImporterCompression.Compressed;
                        ch = true;
                    }
                    if (ch)
                    {
                        ti.SaveAndReimport();
                        updated++;
                    }
                }
            }
            if (updated > 0)
            {
                Debug.Log($"[SciFiAssetCatalogBuilder] 已将 {updated} 张 4K 场景/角色贴图压缩限至 1024，大幅减轻核显带宽负担！");
            }
        }

        private static void EnsureAllTripoSourceFbxImported()
        {
            const string modelsDir = "Assets/Resources/Models";
            if (!System.IO.Directory.Exists(modelsDir)) return;

            var extraSet = new System.Collections.Generic.HashSet<string>(System.StringComparer.OrdinalIgnoreCase)
            {
                "BossMinigunHeavy.fbx",
                "CyberAegisGuardBody.fbx"
            };

            foreach (string fullPath in System.IO.Directory.GetFiles(modelsDir, "*.fbx", System.IO.SearchOption.TopDirectoryOnly))
            {
                string fname = System.IO.Path.GetFileName(fullPath);
                if (extraSet.Contains(fname) || fname.EndsWith("_Tripo.fbx", System.StringComparison.OrdinalIgnoreCase))
                {
                    EnsureTripoFbxTexturesImported(modelsDir + "/" + fname);
                }
            }
        }

        private static void EnsureTripoFbxTexturesImported(string fbxAssetPath)
        {
            var importer = AssetImporter.GetAtPath(fbxAssetPath) as ModelImporter;
            if (importer == null) return;

            const string texRoot = "Assets/Resources/Models/TripoTextures";
            string stem = System.IO.Path.GetFileNameWithoutExtension(fbxAssetPath);
            string texDir = texRoot + "/" + stem;

            bool changed = false;
            if (importer.materialImportMode != ModelImporterMaterialImportMode.None)
            {
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                changed = true;
            }
            if (importer.useFileScale) { importer.useFileScale = false; changed = true; }
            if (importer.importAnimation) { importer.importAnimation = false; changed = true; }
            if (importer.meshCompression != ModelImporterMeshCompression.Medium) { importer.meshCompression = ModelImporterMeshCompression.Medium; changed = true; }
            if (importer.importNormals != ModelImporterNormals.Calculate) { importer.importNormals = ModelImporterNormals.Calculate; changed = true; }
            if (importer.normalCalculationMode != ModelImporterNormalCalculationMode.AreaAndAngleWeighted) { importer.normalCalculationMode = ModelImporterNormalCalculationMode.AreaAndAngleWeighted; changed = true; }
            if (Mathf.Abs(importer.normalSmoothingAngle - 60f) > 0.1f) { importer.normalSmoothingAngle = 60f; changed = true; }

            if (changed)
            {
                importer.SaveAndReimport();
            }

            if (!AssetDatabase.IsValidFolder(texDir)) return;

            // 将保留的低模贴图统一限至 1024，并确保 Normal 标记为 NormalMap
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { texDir }))
            {
                string texPath = AssetDatabase.GUIDToAssetPath(guid);
                var ti = AssetImporter.GetAtPath(texPath) as TextureImporter;
                if (ti == null) continue;
                bool tiChanged = false;
                if (ti.maxTextureSize > 1024) { ti.maxTextureSize = 1024; tiChanged = true; }
                string lowerName = System.IO.Path.GetFileName(texPath).ToLowerInvariant();
                if (lowerName.Contains("normal") && ti.textureType != TextureImporterType.NormalMap)
                {
                    ti.textureType = TextureImporterType.NormalMap;
                    tiChanged = true;
                }
                if (tiChanged) ti.SaveAndReimport();
            }
        }

        private static AudioClip LoadAudio(string path)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null) Debug.LogWarning($"[SciFiAssetCatalogBuilder] 未找到音频: {path}");
            return clip;
        }

        private static GameObject LoadGo(string path)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go == null) Debug.LogWarning($"[SciFiAssetCatalogBuilder] 未找到资产: {path}");
            return go;
        }

        private static AnimationClip LoadClipFromFbx(string fbxPath, string preferredName)
        {
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(fbxPath))
            {
                if (obj is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                {
                    if (string.IsNullOrEmpty(preferredName) || clip.name.Contains(preferredName))
                        return clip;
                }
            }
            return null;
        }
    }
}
#endif
