using System.Collections.Generic;
using UnityEngine;

namespace CyberKnight
{
    public partial class RoomManager
    {
        // =====================================================================
        // 纯原生 6m×6m 科幻空间站三段式立体建筑拼装（100% 真实碰撞体积，0 裸露方块墙！）
        // =====================================================================
        private void BuildOrbitalStationWorld()
        {
            _staticBatchTargets.Clear();
            _arenaLights.Clear();
            _spinningTurbines.Clear();

            var cat = SciFiAssetCatalog.Load();
            var worldRoot = new GameObject("OrbitalSciFiStation").transform;
            _detailPropsRoot = null;

            Color hangarTint = new Color(0.76f, 0.83f, 0.92f);
            Color corridorTint = new Color(0.74f, 0.82f, 0.94f);
            Color coolingDeckTint = new Color(0.88f, 0.78f, 0.66f);
            Color reactorTint = new Color(0.72f, 0.72f, 0.82f);

            // 分区独立合批：每个战区拥有独立的静态网格批处理与子物体，关闭非当前战区即可立省 65%+ 显卡绘制开销！
            _staticBatchTargets.Clear();
            BuildMainHangarZone(worldRoot, null, cat, hangarTint);
            if (_zone1Root != null && _staticBatchTargets.Count > 0)
                StaticBatchingUtility.Combine(_staticBatchTargets.ToArray(), _zone1Root);

            _staticBatchTargets.Clear();
            BuildObservationCorridorZone(worldRoot, null, cat, corridorTint);
            if (_zone2CorridorRoot != null && _staticBatchTargets.Count > 0)
                StaticBatchingUtility.Combine(_staticBatchTargets.ToArray(), _zone2CorridorRoot);

            _staticBatchTargets.Clear();
            BuildCoolingDeckRoom2Zone(worldRoot, null, cat, coolingDeckTint);
            if (_zone2RoomRoot != null && _staticBatchTargets.Count > 0)
                StaticBatchingUtility.Combine(_staticBatchTargets.ToArray(), _zone2RoomRoot);

            _staticBatchTargets.Clear();
            BuildTransferBridgeZone(worldRoot, null, cat, corridorTint);
            if (_zone2BridgeRoot != null && _staticBatchTargets.Count > 0)
                StaticBatchingUtility.Combine(_staticBatchTargets.ToArray(), _zone2BridgeRoot);

            _staticBatchTargets.Clear();
            BuildReactorBossZone(worldRoot, null, cat, reactorTint);
            if (_zone3BossRoot != null && _staticBatchTargets.Count > 0)
                StaticBatchingUtility.Combine(_staticBatchTargets.ToArray(), _zone3BossRoot);

            _staticBatchTargets.Clear();
            UpdateZoneVisibility();
            SetArenaLightsEnabled(true);
            SetDetailPropsEnabled(true);
        }

        private void BuildMainHangarZone(Transform worldRoot, Transform detailRoot, SciFiAssetCatalog cat, Color tint)
        {
            // 战区 1：42m × 42m × 8m (X: -21..+21, Z: -24..+18, 7x7 个 6m 标准空间站舱段)
            var root = new GameObject("Zone1_OrbitalHangar").transform;
            root.SetParent(worldRoot, false);
            _zone1Root = root.gameObject;
            detailRoot = root;

            const float xMin = -21f, xMax = 21f, zMin = -24f, zMax = 18f;

            // 1. 49 块原生带实体碰撞甲板地坪 + 中轴地下冷却管道格栅槽
            for (int ix = 0; ix < 7; ix++)
            {
                float gx = xMin + ix * 6f;
                for (int iz = 0; iz < 7; iz++)
                {
                    float gz = zMin + iz * 6f;
                    bool centerLane = ix >= 2 && ix <= 4;
                    GameObject tilePf = centerLane ? (cat.floorTileB ?? cat.floorTileA) : (cat.floorTileA ?? cat.floorTileB);
                    SpawnModule(tilePf, root, new Vector3(gx + 6f, 0f, gz), Vector3.zero, Vector3.one, tint, keepColliders: true, batchStatic: true);

                    if (ix == 3 && iz != 3 && cat.floorPipes != null)
                    {
                        SpawnModule(cat.floorPipes, detailRoot, new Vector3(gx + 3.04f, 0f, gz), Vector3.zero, Vector3.one, tint, keepColliders: false, batchStatic: true);
                    }
                }
            }

            // 2. 双层 (Y=0..4m, Y=4..8m) 原生空间站折角装甲舱壁（仪表台与冷却管道完全内嵌于 2m 厚墙槽，带真实碰撞且绝不挡路！）
            for (int i = 0; i < 7; i++)
            {
                float gz = zMin + i * 6f;
                float gx = xMin + i * 6f;

                // 西墙 (X = -21, 朝东 +X) & 东墙 (X = +21, 朝西 -X)：统一采用全封闭实心重装甲舱壁 (Wall_Simple_02 / 03)，杜绝镂空漏出舱外星空！
                GameObject sideLower = (i % 2 == 0) ? cat.wallSimple2 : cat.wallSimple3;
                SpawnModule(sideLower, root, new Vector3(xMin, 0f, gz), Vector3.zero, Vector3.one, tint, true, true);
                SpawnModule(sideLower, root, new Vector3(xMax, 0f, gz + 6f), new Vector3(0f, 180f, 0f), Vector3.one, tint, true, true);

                if (i == 1 || i == 5)
                {
                    SpawnRecessedAlcove(cat.wallPipesLarge, detailRoot, new Vector3(xMin, 0f, gz), Vector3.zero, tint);
                    SpawnRecessedAlcove(cat.wallPipesLarge, detailRoot, new Vector3(xMax, 0f, gz + 6f), new Vector3(0f, 180f, 0f), tint);
                }

                // 二层太空观景舷窗 (Porthole) 与折角倾斜装甲壁 (Inclined)
                GameObject sideUpper = (i == 2 || i == 4) ? (cat.wallPorthole ?? cat.wallInclinedLong) : (cat.wallInclinedLong ?? cat.wallSimple3);
                SpawnModule(sideUpper, root, new Vector3(xMin, 4f, gz), Vector3.zero, Vector3.one, tint, true, true);
                SpawnModule(sideUpper, root, new Vector3(xMax, 4f, gz + 6f), new Vector3(0f, 180f, 0f), Vector3.one, tint, true, true);

                // 南墙 (Z = -24, 朝北 +Z)
                GameObject southLower = (i == 3) ? cat.wallSimple3 : cat.wallSimple2;
                SpawnModule(southLower, root, new Vector3(gx + 6f, 0f, zMin), new Vector3(0f, 270f, 0f), Vector3.one, tint, true, true);
                if (i == 2 || i == 4)
                {
                    SpawnRecessedAlcove(cat.wallConsoleLarge, root, new Vector3(gx + 6f, 0f, zMin), new Vector3(0f, 270f, 0f), tint);
                }
                GameObject southUpper = (i == 3) ? (cat.wallPorthole ?? cat.wallInclinedLong) : cat.wallInclinedLong;
                SpawnModule(southUpper, root, new Vector3(gx + 6f, 4f, zMin), new Vector3(0f, 270f, 0f), Vector3.one, tint, true, true);

                // 北墙 (Z = +18, 朝南 -Z)：中央格 i == 3 (X: -3..+3) 留给真实液压滑动气密防爆门！
                if (i != 3)
                {
                    GameObject northLower = (i == 2 || i == 4) ? cat.wallSimple3 : cat.wallSimple2;
                    SpawnModule(northLower, root, new Vector3(gx, 0f, zMax), new Vector3(0f, 90f, 0f), Vector3.one, tint, true, true);
                    if (i == 2 || i == 4)
                    {
                        SpawnRecessedAlcove(cat.wallConsoleLarge, root, new Vector3(gx, 0f, zMax), new Vector3(0f, 90f, 0f), tint);
                    }
                    else if (i == 1 || i == 5)
                    {
                        SpawnRecessedAlcove(cat.wallGearHalf, detailRoot, new Vector3(gx, 0f, zMax), new Vector3(0f, 90f, 0f), tint);
                    }
                }
                // 北墙二层全幅封闭（包含气密门上方 Y=4..8m！）
                SpawnModule(cat.wallInclinedLong ?? cat.wallSimple2, root, new Vector3(gx, 4f, zMax), new Vector3(0f, 90f, 0f), Vector3.one, tint, true, true);
            }

            // 四个标准圆弧防爆转角（上下两层严丝合缝闭环）
            SpawnRoomCorners(root, cat, xMin, xMax, zMin, zMax, 0f, tint);
            SpawnRoomCorners(root, cat, xMin, xMax, zMin, zMax, 4f, tint);

            // 北侧气密门旁对讲终端（移除轴心偏置伸入门洞的悬挂牌，保持气密门框干净利落）
            if (cat.intercom != null)
            {
                SpawnModule(cat.intercom, detailRoot, new Vector3(-3.45f, 1.45f, zMax - 0.05f), new Vector3(0f, 180f, 0f), Vector3.one, tint, false, true);
            }

            // 3. 真实左右液压滑动气密防爆门 #1 (Z = 18.0m)
            _hangarNorthAirlock = BuildSlidingAirlock(root, cat, new Vector3(0f, 0f, zMax), facingSouth: true, tint);

            // 4. 8m 挑高空间站顶棚 + 3×3 深空星云透明玻璃穹顶天窗 + 2 台动态旋转巨型换气涡轮
            for (int ix = 0; ix < 7; ix++)
            {
                float gx = xMin + ix * 6f;
                for (int iz = 0; iz < 7; iz++)
                {
                    float gz = zMin + iz * 6f;
                    bool skylight = (ix >= 2 && ix <= 4) && (iz >= 2 && iz <= 4);
                    GameObject roofPf = skylight ? (cat.roofGlass ?? cat.roofTileA) : ((ix + iz) % 2 == 0 ? cat.roofTileA : cat.roofTileB);
                    SpawnModule(roofPf, root, new Vector3(gx + 6f, 8.0f, gz), Vector3.zero, Vector3.one, tint, false, true);
                }
            }

            // 封闭顶棚外沿上盖防漏光碰撞顶板
            CreateInvisibleCeilingCollider(root, new Vector3(0f, 8.6f, -3f), new Vector3(44f, 0.8f, 44f));

            // 2 台缓慢旋转的 8.5m 巨型顶棚工业换气涡轮 + 柔和天窗丁达尔空气光束
            if (cat.airingTurbine != null)
            {
                var turbA = SpawnModule(cat.airingTurbine, root, new Vector3(0f, 8.35f, -12f), Vector3.zero, Vector3.one * 0.72f, tint, false, false);
                var turbB = SpawnModule(cat.airingTurbine, root, new Vector3(0f, 8.35f, 6f), Vector3.zero, Vector3.one * 0.72f, tint, false, false);
                if (turbA != null) _spinningTurbines.Add(turbA.transform);
                if (turbB != null) _spinningTurbines.Add(turbB.transform);
            }

            if (cat.lightCorridor != null)
            {
                for (int iz = 1; iz <= 5; iz += 2)
                {
                    float lz = zMin + iz * 6f + 3f;
                    SpawnModule(cat.lightCorridor, detailRoot, new Vector3(-9f, 8.0f, lz), Vector3.zero, Vector3.one, tint, false, true);
                    SpawnModule(cat.lightCorridor, detailRoot, new Vector3(9f, 8.0f, lz), Vector3.zero, Vector3.one, tint, false, true);
                }
            }

            CreateVolumetricShaft(root, "HangarCenterShaft", new Vector3(0f, 4.0f, -3f), 4.8f, 8.0f, new Color(0.28f, 0.82f, 1.0f, 0.055f));
            CreateVolumetricShaft(root, "HangarNorthShaft", new Vector3(0f, 4.0f, 9f), 3.8f, 8.0f, new Color(0.24f, 0.76f, 1.0f, 0.042f));

            // 5. 两侧实体二层科幻检修走道 (Y = 2.4m, Z: -12..+6) + 实体钢构支撑梁 + 护栏 + 双向无卡顿金属斜坡
            BuildElevatedCatwalk(root, cat, isEast: false, tint);
            BuildElevatedCatwalk(root, cat, isEast: true, tint);

            // 6. 4 座原生带实体碰撞的重型钢构反应柱 (Simple_Column_01 双层通顶)
            Vector3[] colPositions =
            {
                new Vector3(-7.8f, 0f, -10.5f),
                new Vector3(7.8f, 0f, -10.5f),
                new Vector3(-7.8f, 0f, 4.5f),
                new Vector3(7.8f, 0f, 4.5f)
            };
            foreach (var cp in colPositions)
            {
                SpawnReactorColumn(root, cat, cp, 0.56f, tint);
            }

            // 7. 具备真实物理碰撞体积的侧翼战术掩体货箱（对称布置于主通道两侧 X=±4.4m，彻底让出恢弘的中轴格栅主视线！）
            SpawnSolidCrateCluster(root, cat, new Vector3(-4.4f, 0f, -6.5f), tint);
            SpawnSolidCrateCluster(root, cat, new Vector3(4.4f, 0f, -6.5f), tint);

            // 8. 高清/极致档空间站冷暖分层环境点光源
            CreateArenaLight(root, new Vector3(0f, 6.8f, -3f), new Color(0.62f, 0.88f, 1.0f), 1.15f, 24f);
            CreateArenaLight(root, new Vector3(-12f, 6.2f, -12f), new Color(0.45f, 0.76f, 1.0f), 0.85f, 20f);
            CreateArenaLight(root, new Vector3(12f, 6.2f, -12f), new Color(0.45f, 0.76f, 1.0f), 0.85f, 20f);
            CreateArenaLight(root, new Vector3(-12f, 6.2f, 8f), new Color(1.0f, 0.72f, 0.42f), 0.78f, 20f);
            CreateArenaLight(root, new Vector3(12f, 6.2f, 8f), new Color(1.0f, 0.72f, 0.42f), 0.78f, 20f);
        }

        private void BuildObservationCorridorZone(Transform worldRoot, Transform detailRoot, SciFiAssetCatalog cat, Color tint)
        {
            // 战区 2：6m × 18m × 4m 深空观景气密走廊 (X: -3..+3, Z: 18..36)
            var root = new GameObject("Zone2_SpaceObservationCorridor").transform;
            root.SetParent(worldRoot, false);
            _zone2CorridorRoot = root.gameObject;
            detailRoot = root;

            for (int i = 0; i < 3; i++)
            {
                float gz = 18f + i * 6f;
                SpawnModule(cat.floorTileA ?? cat.floorTileB, root, new Vector3(3f, 0f, gz), Vector3.zero, Vector3.one, tint, true, true);
                // 左右两侧全幅深空观景舷窗（玩家在走廊休整回盾时可透过舷窗看到外太空星云！）
                SpawnModule(cat.wallPorthole ?? cat.wallSimple1, root, new Vector3(-3f, 0f, gz), Vector3.zero, Vector3.one, tint, true, true);
                SpawnModule(cat.wallPorthole ?? cat.wallSimple1, root, new Vector3(3f, 0f, gz + 6f), new Vector3(0f, 180f, 0f), Vector3.one, tint, true, true);
                // 顶部星空玻璃廊顶 + 顶灯
                SpawnModule(cat.roofGlass ?? cat.roofTileA, root, new Vector3(3f, 4.0f, gz), Vector3.zero, Vector3.one, tint, false, true);
                if (cat.lightCorridor != null)
                {
                    SpawnModule(cat.lightCorridor, detailRoot, new Vector3(0f, 4.0f, gz + 3f), Vector3.zero, Vector3.one, tint, false, true);
                }
            }

            CreateInvisibleCeilingCollider(root, new Vector3(0f, 4.6f, 27f), new Vector3(7f, 0.6f, 18.5f));
            CreateArenaLight(root, new Vector3(0f, 3.3f, 27f), new Color(0.52f, 0.86f, 1.0f), 1.05f, 15f);
        }

        private void BuildCoolingDeckRoom2Zone(Transform worldRoot, Transform detailRoot, SciFiAssetCatalog cat, Color tint)
        {
            // 战区 2B（全新非雷同关卡）：30m × 36m × 8m 暖琥珀三线反应堆冷却甲板 (X: -15..+15, Z: 36..72)
            // 核心差异：从 1 号厅的“冷蓝开阔大机库”切换为“暖琥珀窄体三线战术通道”，配备两条重装分隔舱壁、架空工业管道与三段横向绕后穿插口！
            var root = new GameObject("Zone2B_AmberCoolingDeck").transform;
            root.SetParent(worldRoot, false);
            _zone2RoomRoot = root.gameObject;
            detailRoot = root;

            const float xMin = -15f, xMax = 15f, zMin = 36f, zMax = 72f;

            // 1. 30 块工业甲板地坪 + 中轴冷却管道槽
            for (int ix = 0; ix < 5; ix++)
            {
                float gx = xMin + ix * 6f;
                for (int iz = 0; iz < 6; iz++)
                {
                    float gz = zMin + iz * 6f;
                    bool centerTrench = ix == 2;
                    SpawnModule(centerTrench ? (cat.floorTileB ?? cat.floorTileA) : (cat.floorTileA ?? cat.floorTileB),
                        root, new Vector3(gx + 6f, 0f, gz), Vector3.zero, Vector3.one, tint, true, true);
                    if (centerTrench && cat.floorPipes != null)
                    {
                        SpawnModule(cat.floorPipes, detailRoot, new Vector3(gx + 3.04f, 0f, gz), Vector3.zero, Vector3.one, tint, false, true);
                    }
                }
            }

            // 2. 双层暖工业全封闭实心外墙（内嵌机械齿轮与重型管道槽）
            for (int iz = 0; iz < 6; iz++)
            {
                float gz = zMin + iz * 6f;
                GameObject sideWall = (iz % 2 == 0) ? cat.wallSimple3 : cat.wallSimple2;
                SpawnModule(sideWall, root, new Vector3(xMin, 0f, gz), Vector3.zero, Vector3.one, tint, true, true);
                SpawnModule(sideWall, root, new Vector3(xMax, 0f, gz + 6f), new Vector3(0f, 180f, 0f), Vector3.one, tint, true, true);

                if (iz == 1 || iz == 4)
                {
                    SpawnRecessedAlcove(cat.wallGearHalf ?? cat.wallPipesLarge, detailRoot, new Vector3(xMin, 0f, gz), Vector3.zero, tint);
                    SpawnRecessedAlcove(cat.wallGearHalf ?? cat.wallPipesLarge, detailRoot, new Vector3(xMax, 0f, gz + 6f), new Vector3(0f, 180f, 0f), tint);
                }

                SpawnModule(cat.wallInclinedLong ?? cat.wallSimple3, root, new Vector3(xMin, 4f, gz), Vector3.zero, Vector3.one, tint, true, true);
                SpawnModule(cat.wallInclinedLong ?? cat.wallSimple3, root, new Vector3(xMax, 4f, gz + 6f), new Vector3(0f, 180f, 0f), Vector3.one, tint, true, true);
            }

            for (int ix = 0; ix < 5; ix++)
            {
                float gx = xMin + ix * 6f;
                if (ix != 2) // 中央 ix == 2 为出入气密门洞 X: [-3..+3]
                {
                    SpawnModule(cat.wallSimple2 ?? cat.wallSimple3, root, new Vector3(gx + 6f, 0f, zMin), new Vector3(0f, 270f, 0f), Vector3.one, tint, true, true);
                    SpawnModule(cat.wallSimple3 ?? cat.wallSimple2, root, new Vector3(gx, 0f, zMax), new Vector3(0f, 90f, 0f), Vector3.one, tint, true, true);
                }
                SpawnModule(cat.wallInclinedLong ?? cat.wallSimple2, root, new Vector3(gx + 6f, 4f, zMin), new Vector3(0f, 270f, 0f), Vector3.one, tint, true, true);
                SpawnModule(cat.wallInclinedLong ?? cat.wallSimple3, root, new Vector3(gx, 4f, zMax), new Vector3(0f, 90f, 0f), Vector3.one, tint, true, true);
            }

            SpawnRoomCorners(root, cat, xMin, xMax, zMin, zMax, 0f, tint);
            SpawnRoomCorners(root, cat, xMin, xMax, zMin, zMax, 4f, tint);

            // 3. 原生硬核科幻三线重型反应柱 + 实体低矮掩体箱 + 空中管道桥架（彻底替代粗糙灰色方块挡墙！）
            float[] dividerZs = { 48.0f, 60.0f };
            foreach (float dz in dividerZs)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float dx = side * 5.8f;
                    SpawnReactorColumn(root, cat, new Vector3(dx, 0f, dz), 0.56f, tint);
                    SpawnSolidCrateCluster(root, cat, new Vector3(dx, 0f, dz + 2.6f), tint);
                }

                // 上方跨槽工业重型管道桥架（增强工业压迫感与纵深层次）
                if (cat.pipesCluster != null)
                {
                    SpawnModule(cat.pipesCluster, detailRoot, new Vector3(0f, 6.0f, dz), new Vector3(0f, 90f, 0f), new Vector3(1.1f, 1.0f, 1.6f), tint, false, true);
                }
            }

            // 4. 顶棚密封 + 狭长中央天窗带
            for (int ix = 0; ix < 5; ix++)
            {
                float gx = xMin + ix * 6f;
                for (int iz = 0; iz < 6; iz++)
                {
                    float gz = zMin + iz * 6f;
                    bool centerStrip = ix == 2 && (iz == 1 || iz == 2 || iz == 3 || iz == 4);
                    SpawnModule(centerStrip ? cat.roofGlass : cat.roofTileA, root, new Vector3(gx + 6f, 8.0f, gz), Vector3.zero, Vector3.one, tint, false, true);
                }
            }
            CreateInvisibleCeilingCollider(root, new Vector3(0f, 8.6f, 54f), new Vector3(32f, 0.8f, 38f));

            // 暖琥珀冷却蒸汽光柱
            CreateVolumetricShaft(root, "AmberSteamShaft_S", new Vector3(0f, 4.0f, 45f), 4.6f, 8.0f, new Color(1.0f, 0.62f, 0.22f, 0.055f));
            CreateVolumetricShaft(root, "AmberSteamShaft_N", new Vector3(0f, 4.0f, 63f), 4.6f, 8.0f, new Color(1.0f, 0.62f, 0.22f, 0.055f));

            // 5. 2 号厅南/北双液压气密防爆滑门
            _room2SouthAirlock = BuildSlidingAirlock(root, cat, new Vector3(0f, 0f, zMin), facingSouth: false, tint);
            _room2NorthAirlock = BuildSlidingAirlock(root, cat, new Vector3(0f, 0f, zMax), facingSouth: true, tint);

            // 6. 暖琥珀分层工业点光源
            CreateArenaLight(root, new Vector3(0f, 6.6f, 45f), new Color(1.0f, 0.66f, 0.28f), 1.25f, 22f);
            CreateArenaLight(root, new Vector3(0f, 6.6f, 63f), new Color(1.0f, 0.62f, 0.24f), 1.25f, 22f);
            CreateArenaLight(root, new Vector3(-10f, 5.6f, 54f), new Color(1.0f, 0.54f, 0.22f), 0.90f, 18f);
            CreateArenaLight(root, new Vector3(10f, 5.6f, 54f), new Color(1.0f, 0.54f, 0.22f), 0.90f, 18f);
        }

        private void BuildTransferBridgeZone(Transform worldRoot, Transform detailRoot, SciFiAssetCatalog cat, Color tint)
        {
            // 转接气密桥：6m × 6m × 4m (X: -3..+3, Z: 72..78)，无缝连接 2 号冷却甲板与 Boss 核心反应室！
            var root = new GameObject("Zone2C_BossTransferAirlock").transform;
            root.SetParent(worldRoot, false);
            _zone2BridgeRoot = root.gameObject;
            detailRoot = root;

            const float gz = 72f;
            SpawnModule(cat.floorTileA ?? cat.floorTileB, root, new Vector3(3f, 0f, gz), Vector3.zero, Vector3.one, tint, true, true);
            SpawnModule(cat.wallPorthole ?? cat.wallSimple1, root, new Vector3(-3f, 0f, gz), Vector3.zero, Vector3.one, tint, true, true);
            SpawnModule(cat.wallPorthole ?? cat.wallSimple1, root, new Vector3(3f, 0f, gz + 6f), new Vector3(0f, 180f, 0f), Vector3.one, tint, true, true);
            SpawnModule(cat.roofGlass ?? cat.roofTileA, root, new Vector3(3f, 4.0f, gz), Vector3.zero, Vector3.one, tint, false, true);
            if (cat.lightCorridor != null)
            {
                SpawnModule(cat.lightCorridor, detailRoot, new Vector3(0f, 4.0f, gz + 3f), Vector3.zero, Vector3.one, tint, false, true);
            }
            CreateInvisibleCeilingCollider(root, new Vector3(0f, 4.6f, 75f), new Vector3(7f, 0.6f, 6.5f));
            CreateArenaLight(root, new Vector3(0f, 3.3f, 75f), new Color(1.0f, 0.42f, 0.48f), 1.0f, 12f);
        }

        private void BuildReactorBossZone(Transform worldRoot, Transform detailRoot, SciFiAssetCatalog cat, Color tint)
        {
            // 战区 3：42m × 36m × 8m 核心反应堆处刑室 (X: -21..+21, Z: 78..114, 中心 Z = 96)
            var root = new GameObject("Zone3_ReactorExecutionChamber").transform;
            root.SetParent(worldRoot, false);
            _zone3BossRoot = root.gameObject;
            detailRoot = root;

            const float xMin = -21f, xMax = 21f, zMin = 78f, zMax = 114f;

            // 1. 42 块重型反应堆甲板地坪
            for (int ix = 0; ix < 7; ix++)
            {
                float gx = xMin + ix * 6f;
                for (int iz = 0; iz < 6; iz++)
                {
                    float gz = zMin + iz * 6f;
                    GameObject tilePf = (ix >= 2 && ix <= 4 && iz >= 1 && iz <= 4) ? cat.floorTileB : cat.floorTileA;
                    SpawnModule(tilePf, root, new Vector3(gx + 6f, 0f, gz), Vector3.zero, Vector3.one, tint, true, true);
                }
            }

            // 2. 双层全封闭重装反应堆屏蔽舱壁（全部使用实心 Wall_Simple_02/03，彻底封死一楼外墙孔洞！）
            for (int iz = 0; iz < 6; iz++)
            {
                float gz = zMin + iz * 6f;
                GameObject reactorWall = (iz % 2 == 0) ? cat.wallSimple2 : cat.wallSimple3;
                SpawnModule(reactorWall, root, new Vector3(xMin, 0f, gz), Vector3.zero, Vector3.one, tint, true, true);
                SpawnModule(reactorWall, root, new Vector3(xMax, 0f, gz + 6f), new Vector3(0f, 180f, 0f), Vector3.one, tint, true, true);

                if (iz == 2 || iz == 3)
                {
                    SpawnRecessedAlcove(cat.wallPipesLarge, detailRoot, new Vector3(xMin, 0f, gz), Vector3.zero, tint);
                    SpawnRecessedAlcove(cat.wallPipesLarge, detailRoot, new Vector3(xMax, 0f, gz + 6f), new Vector3(0f, 180f, 0f), tint);
                }

                SpawnModule(cat.wallInclinedLong ?? cat.wallSimple3, root, new Vector3(xMin, 4f, gz), Vector3.zero, Vector3.one, tint, true, true);
                SpawnModule(cat.wallInclinedLong ?? cat.wallSimple3, root, new Vector3(xMax, 4f, gz + 6f), new Vector3(0f, 180f, 0f), Vector3.one, tint, true, true);
            }

            for (int ix = 0; ix < 7; ix++)
            {
                float gx = xMin + ix * 6f;
                // 南墙 (Z = 36)：中央 ix == 3 为 Boss 反应室液压锁死防爆门！
                if (ix != 3)
                {
                    SpawnModule(cat.wallSimple2 ?? cat.wallSimple3, root, new Vector3(gx + 6f, 0f, zMin), new Vector3(0f, 270f, 0f), Vector3.one, tint, true, true);
                }
                SpawnModule(cat.wallInclinedLong ?? cat.wallSimple2, root, new Vector3(gx + 6f, 4f, zMin), new Vector3(0f, 270f, 0f), Vector3.one, tint, true, true);

                // 北墙 (Z = 72)：全封闭主控反应堆背景墙
                SpawnModule(cat.wallSimple3 ?? cat.wallSimple2, root, new Vector3(gx, 0f, zMax), new Vector3(0f, 90f, 0f), Vector3.one, tint, true, true);
                if (ix >= 2 && ix <= 4)
                {
                    SpawnRecessedAlcove(cat.wallConsoleLarge, root, new Vector3(gx, 0f, zMax), new Vector3(0f, 90f, 0f), tint);
                }
                SpawnModule(cat.wallInclinedLong ?? cat.wallSimple3, root, new Vector3(gx, 4f, zMax), new Vector3(0f, 90f, 0f), Vector3.one, tint, true, true);
            }

            SpawnRoomCorners(root, cat, xMin, xMax, zMin, zMax, 0f, tint);
            SpawnRoomCorners(root, cat, xMin, xMax, zMin, zMax, 4f, tint);

            // 3. 真实液压滑动气密防爆门 #2 (Z = 36.0m，进入 Boss 房瞬间轰然关闭锁死！)
            _bossSouthAirlock = BuildSlidingAirlock(root, cat, new Vector3(0f, 0f, zMin), facingSouth: false, tint);

            // 4. 反应室顶棚 + 中央高速旋转巨型辐射排气涡轮 + 赤红反应堆体积光柱
            for (int ix = 0; ix < 7; ix++)
            {
                float gx = xMin + ix * 6f;
                for (int iz = 0; iz < 6; iz++)
                {
                    float gz = zMin + iz * 6f;
                    bool centerGlass = (ix >= 2 && ix <= 4) && (iz >= 2 && iz <= 3);
                    SpawnModule(centerGlass ? cat.roofGlass : cat.roofTileB, root, new Vector3(gx + 6f, 8.0f, gz), Vector3.zero, Vector3.one, tint, false, true);
                }
            }
            CreateInvisibleCeilingCollider(root, new Vector3(0f, 8.6f, 96f), new Vector3(44f, 0.8f, 38f));

            if (cat.airingTurbine != null)
            {
                var bossTurb = SpawnModule(cat.airingTurbine, root, new Vector3(0f, 8.3f, 96f), Vector3.zero, Vector3.one * 1.0f, tint, false, false);
                if (bossTurb != null) _spinningTurbines.Add(bossTurb.transform);
            }
            CreateVolumetricShaft(root, "ReactorCoreShaft", new Vector3(0f, 4.0f, 96f), 6.0f, 8.0f, new Color(1.0f, 0.22f, 0.36f, 0.065f));

            // 5. 仅 4 根偏窄实体钢构反应柱（少掩体高压 Boss 战场，100% 真实碰撞）
            Vector3[] bossCols =
            {
                new Vector3(-8.5f, 0f, 88.0f),
                new Vector3(8.5f, 0f, 88.0f),
                new Vector3(-8.5f, 0f, 104.0f),
                new Vector3(8.5f, 0f, 104.0f)
            };
            foreach (var bc in bossCols)
            {
                SpawnReactorColumn(root, cat, bc, 0.50f, tint);
            }

            CreateArenaLight(root, new Vector3(0f, 6.8f, 96f), new Color(1.0f, 0.42f, 0.52f), 1.35f, 28f);
            CreateArenaLight(root, new Vector3(-13f, 6.2f, 87f), new Color(1.0f, 0.68f, 0.38f), 0.85f, 22f);
            CreateArenaLight(root, new Vector3(13f, 6.2f, 87f), new Color(1.0f, 0.68f, 0.38f), 0.85f, 22f);
            CreateArenaLight(root, new Vector3(-13f, 6.2f, 105f), new Color(0.55f, 0.75f, 1.0f), 0.85f, 22f);
            CreateArenaLight(root, new Vector3(13f, 6.2f, 105f), new Color(0.55f, 0.75f, 1.0f), 0.85f, 22f);
        }

        private void SpawnRoomCorners(Transform parent, SciFiAssetCatalog cat, float xMin, float xMax, float zMin, float zMax, float y, Color tint)
        {
            if (cat.wallInvertCoin == null) return;
            SpawnModule(cat.wallInvertCoin, parent, new Vector3(xMin, y, zMin - 2f), Vector3.zero, Vector3.one, tint, true, true);
            SpawnModule(cat.wallInvertCoin, parent, new Vector3(xMin - 2f, y, zMax), new Vector3(0f, 90f, 0f), Vector3.one, tint, true, true);
            SpawnModule(cat.wallInvertCoin, parent, new Vector3(xMax, y, zMax + 2f), new Vector3(0f, 180f, 0f), Vector3.one, tint, true, true);
            SpawnModule(cat.wallInvertCoin, parent, new Vector3(xMax + 2f, y, zMin), new Vector3(0f, 270f, 0f), Vector3.one, tint, true, true);
        }

        private void SpawnRecessedAlcove(GameObject alcovePrefab, Transform parent, Vector3 pos, Vector3 euler, Color tint)
        {
            if (alcovePrefab == null) return;
            var go = SpawnModule(alcovePrefab, parent, pos, euler, Vector3.one, tint, keepColliders: false, batchStatic: true);
            if (go != null)
            {
                // 在墙槽内侧 (-0.85m..0m) 补齐齐平的实体碰撞盒：子弹击中迸发金属火花，且 0 凸出绝不挡玩家走位！
                var bc = go.AddComponent<BoxCollider>();
                bc.center = new Vector3(-0.75f, 2.0f, 3.0f);
                bc.size = new Vector3(1.45f, 3.6f, 5.6f);
            }
        }

        private SlidingAirlock BuildSlidingAirlock(Transform parent, SciFiAssetCatalog cat, Vector3 centerPos, bool facingSouth, Color tint)
        {
            var airlockRoot = new GameObject("MechanicalSlidingAirlock").transform;
            airlockRoot.SetParent(parent, false);
            airlockRoot.position = centerPos;
            airlockRoot.rotation = Quaternion.Euler(0f, facingSouth ? 0f : 180f, 0f);

            // DoorWay_01_Large 在 local (2.5, 0, 0.5) 处正好居中覆盖 X: [-2.5..+2.5] 门洞
            SpawnModule(cat.doorwayLarge, airlockRoot, new Vector3(2.5f, 0f, 0.5f), Vector3.zero, Vector3.one, tint, true, true);

            // 封堵 6m 舱段左右各 0.5m 的钢梁门框边柱（带实体碰撞）
            if (cat.beamLong != null)
            {
                SpawnModule(cat.beamLong, airlockRoot, new Vector3(-2.75f, 0f, 0f), Vector3.zero, new Vector3(2.2f, 1.0f, 0.35f), tint, true, true);
                SpawnModule(cat.beamLong, airlockRoot, new Vector3(2.75f, 0f, 0f), Vector3.zero, new Vector3(2.2f, 1.0f, 0.35f), tint, true, true);
            }

            var airlock = new SlidingAirlock();

            if (cat.doorLeft != null && cat.doorRight != null)
            {
                var leftGo = SpawnModule(cat.doorLeft, airlockRoot, new Vector3(0.15f, 0f, -0.48f), Vector3.zero, Vector3.one, tint, keepColliders: true, batchStatic: false);
                var rightGo = SpawnModule(cat.doorRight, airlockRoot, new Vector3(-0.15f, 0f, -0.48f), Vector3.zero, Vector3.one, tint, keepColliders: true, batchStatic: false);
                airlock.LeftLeaf = leftGo.transform;
                airlock.RightLeaf = rightGo.transform;
                airlock.LeftClosedLocal = leftGo.transform.localPosition;
                airlock.RightClosedLocal = rightGo.transform.localPosition;
            }

            // 门楣动态门禁状态灯条 + 点光源（红=封锁，青绿=解锁通行）
            var beaconBar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            beaconBar.name = "AirlockStatusBar";
            Destroy(beaconBar.GetComponent<Collider>());
            beaconBar.transform.SetParent(airlockRoot, false);
            beaconBar.transform.localPosition = new Vector3(0f, 3.82f, -0.58f);
            beaconBar.transform.localScale = new Vector3(3.4f, 0.10f, 0.08f);
            airlock.BeaconStrip = beaconBar.GetComponent<Renderer>();
            airlock.BeaconStrip.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var lObj = new GameObject("AirlockBeaconLight");
            lObj.transform.SetParent(airlockRoot, false);
            lObj.transform.localPosition = new Vector3(0f, 3.4f, -0.9f);
            var l = lObj.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = 7.5f;
            l.intensity = 1.6f;
            airlock.BeaconLight = l;

            return airlock;
        }

        private void BuildElevatedCatwalk(Transform parent, SciFiAssetCatalog cat, bool isEast, Color tint)
        {
            var cwRoot = new GameObject(isEast ? "EastElevatedCatwalk" : "WestElevatedCatwalk").transform;
            cwRoot.SetParent(parent, false);

            float tileRightX = isEast ? 21f : -15f;
            float innerEdgeX = isEast ? 15.12f : -15.12f;
            float centerDeckX = isEast ? 18.0f : -18.0f;

            // 3 块原生重型带碰撞甲板 (Z: -12..+6, 宽 6m, 顶高 Y = 2.4m)
            for (int i = 0; i < 3; i++)
            {
                float gz = -12f + i * 6f;
                SpawnModule(cat.floorTileB ?? cat.floorTileA, cwRoot, new Vector3(tileRightX, 2.4f, gz), Vector3.zero, Vector3.one, tint, true, true);
            }

            // 实体工业底板 + 承重横梁（彻底修复从高台下方抬头看因单面网格背面剔除导致的穿模透视！）
            var underside = GameObject.CreatePrimitive(PrimitiveType.Cube);
            underside.name = "CatwalkUndersideDeck";
            underside.transform.SetParent(cwRoot, false);
            underside.transform.position = new Vector3(centerDeckX, 2.24f, -3.0f);
            underside.transform.localScale = new Vector3(5.96f, 0.24f, 18.04f);
            underside.GetComponent<Renderer>().sharedMaterial = CyberMaterials.PillarMat;
            _staticBatchTargets.Add(underside);

            float[] ribZs = { -11.6f, -6.0f, 0.0f, 5.6f };
            foreach (float rz in ribZs)
            {
                var rib = GameObject.CreatePrimitive(PrimitiveType.Cube);
                rib.name = "CatwalkSupportRib";
                rib.transform.SetParent(cwRoot, false);
                rib.transform.position = new Vector3(centerDeckX, 2.04f, rz);
                rib.transform.localScale = new Vector3(5.88f, 0.22f, 0.34f);
                rib.GetComponent<Renderer>().sharedMaterial = CyberMaterials.PillarMat;
                _staticBatchTargets.Add(rib);
            }

            // 封死高台/斜坡与左右侧墙之间的狭窄夹角缝隙，杜绝玩家卡入墙缝！
            var wallGapBlocker = new GameObject("CatwalkWallGapBlocker");
            wallGapBlocker.transform.SetParent(cwRoot, false);
            wallGapBlocker.transform.position = new Vector3(isEast ? 20.35f : -20.35f, 2.2f, -3.0f);
            var gapCol = wallGapBlocker.AddComponent<BoxCollider>();
            gapCol.size = new Vector3(1.55f, 4.6f, 30.2f);

            // 下方工字钢承重立柱 (Beam_01，真实碰撞)
            if (cat.beamLong != null)
            {
                float[] beamZs = { -11.6f, -3.0f, 5.6f };
                foreach (float bz in beamZs)
                {
                    SpawnModule(cat.beamLong, cwRoot, new Vector3(innerEdgeX, 0f, bz), Vector3.zero, new Vector3(1.4f, 0.58f, 0.12f), tint, true, true);
                }
            }

            // 内侧实体护栏（两端护栏 + 中央留出 6m 战术射击/跳台豁口）
            if (cat.fenceLong != null)
            {
                float rotY = isEast ? 180f : 0f;
                float zOffsetL = isEast ? -6f : -12f;
                float zOffsetR = isEast ? 6f : 0f;
                SpawnModule(cat.fenceLong, cwRoot, new Vector3(innerEdgeX, 2.4f, zOffsetL), new Vector3(0f, rotY, 0f), Vector3.one, tint, true, true);
                SpawnModule(cat.fenceLong, cwRoot, new Vector3(innerEdgeX, 2.4f, zOffsetR), new Vector3(0f, rotY, 0f), Vector3.one, tint, true, true);
            }

            // 南北双向全宽防滑金属斜坡（6.0m 满宽紧贴外墙，0 夹角缝隙，平滑 24° 倾角！）
            BuildWalkableSteelRamp(cwRoot, new Vector3(centerDeckX, 1.18f, -14.7f), climbNorth: true);
            BuildWalkableSteelRamp(cwRoot, new Vector3(centerDeckX, 1.18f, 8.7f), climbNorth: false);
        }

        private void BuildWalkableSteelRamp(Transform parent, Vector3 midPos, bool climbNorth)
        {
            // 水平跨度 5.4m，抬升 2.4m -> 斜面长 6.08m，宽度 5.96m 紧贴墙面消除夹角缝隙
            float pitch = climbNorth ? -23.96f : 23.96f;
            var ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ramp.name = "SteelCatwalkRamp";
            ramp.transform.SetParent(parent, false);
            ramp.transform.position = midPos;
            ramp.transform.rotation = Quaternion.Euler(pitch, 0f, 0f);
            ramp.transform.localScale = new Vector3(5.96f, 0.28f, 6.08f);
            ramp.GetComponent<Renderer>().sharedMaterial = CyberMaterials.FloorMat;
            _staticBatchTargets.Add(ramp);
        }

        private void SpawnReactorColumn(Transform parent, SciFiAssetCatalog cat, Vector3 pos, float xzScale, Color tint)
        {
            if (cat.simpleColumn == null) return;
            // 双层通顶 (0..4m + 4..8m)，保留预制体内全部 20 个原生碰撞体！
            SpawnModule(cat.simpleColumn, parent, pos, Vector3.zero, new Vector3(xzScale, 1.0f, xzScale), tint, true, true);
            SpawnModule(cat.simpleColumn, parent, pos + Vector3.up * 4.0f, Vector3.zero, new Vector3(xzScale, 1.0f, xzScale), tint, true, true);
        }

        private void SpawnSolidCrateCluster(Transform parent, SciFiAssetCatalog cat, Vector3 centerPos, Color tint)
        {
            if (cat.scifiCrate == null) return;
            for (int side = -1; side <= 1; side += 2)
            {
                var c = SpawnModule(cat.scifiCrate, parent, centerPos + new Vector3(side * 1.08f, 0f, 0f), new Vector3(0f, 90f, 0f), new Vector3(1.15f, 1.45f, 1.05f), tint, false, true);
                if (c != null)
                {
                    var bc = c.AddComponent<BoxCollider>();
                    bc.center = new Vector3(0f, 0.38f, 0f);
                    bc.size = new Vector3(1.02f, 0.76f, 2.02f);
                }
            }
        }

        private GameObject SpawnModule(GameObject prefab, Transform parent, Vector3 pos, Vector3 euler, Vector3 scale, Color tint, bool keepColliders, bool batchStatic)
        {
            if (prefab == null) return null;

            var inst = Instantiate(prefab, parent);
            inst.name = prefab.name;
            inst.transform.localPosition = pos;
            inst.transform.localRotation = Quaternion.Euler(euler);
            inst.transform.localScale = scale;

            if (!keepColliders)
            {
                foreach (var col in inst.GetComponentsInChildren<Collider>(true)) Destroy(col);
            }
            foreach (var l in inst.GetComponentsInChildren<Light>(true)) Destroy(l);
            foreach (var anim in inst.GetComponentsInChildren<Animator>(true)) Destroy(anim);

            bool isFlatFloorOrRoof = prefab.name.StartsWith("Floor_") || prefab.name.StartsWith("Roof_") || prefab.name.StartsWith("Room_Floor");
            CyberMaterials.HarmonizeEnvironmentHierarchy(inst, tint, disableShadows: !keepColliders || isFlatFloorOrRoof);

            if (batchStatic)
            {
                foreach (var mf in inst.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf != null && mf.gameObject != null) _staticBatchTargets.Add(mf.gameObject);
                }
            }
            return inst;
        }

        private static void CreateInvisibleCeilingCollider(Transform parent, Vector3 center, Vector3 size)
        {
            var go = new GameObject("CeilingBoundsCollider");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            var bc = go.AddComponent<BoxCollider>();
            bc.size = size;
        }

        private void CreateVolumetricShaft(Transform parent, string name, Vector3 pos, float diameter, float height, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = new Vector3(diameter, height * 0.5f, diameter);
            var rend = go.GetComponent<Renderer>();
            rend.sharedMaterial = CyberMaterials.GetVolumetricBeamMat(color, edgeFade: 2.1f, topFade: 0.16f, bottomFade: 0.52f, hideCaps: true);
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.receiveShadows = false;
        }

        private void CreateArenaLight(Transform parent, Vector3 pos, Color color, float intensity, float range)
        {
            var go = new GameObject("StationPointLight");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            _arenaLights.Add(l);
        }
    }
}
