# CyberKnightFPS

轻量化、强战斗手感的 3D 硬核科幻第一人称 Roguelike 射击原型。

- **引擎**：Unity 2022.3.62f1c1（Built-in RP + PostProcessing Stack v2）
- **入口场景**：`Assets/Scenes/CyberRoomDemo.unity`
- **内容**：三厅太空站（2 波战斗 × 2 + Boss 房）、4 把武器、5 种普通/精英敌人 + Boss、动态 BGM 与完整 UGUI 设置/键位面板
- **玩法特色**：战术冲刺 + 极限闪避子弹时间 + 弱点暴击 + 下一阶段规划中的「拔取怪物核心、改变枪械形态」

详细的现状、设计与后续路线见 [GAME_DESIGN_AND_ROADMAP.md](GAME_DESIGN_AND_ROADMAP.md)。

## 打开工程

1. 用 Unity Hub 添加本目录，使用 **2022.3.62f1c1** 打开。
2. 打开 `Assets/Scenes/CyberRoomDemo.unity`，点击 Play。
3. 打包：菜单 `CyberKnight → Build Windows EXE (D:\CyberKnightFPS\Build)`。

## 仓库说明（重要）

本仓库只跟踪 **代码、场景、工程配置与 `Assets/Resources`（Tripo 轻量化模型、材质、Shader、资产目录）**。

为避免仓库超过 GitHub 推荐体积，以下大型第三方资产包（约 1.7 GB）**未入库**，只保留在本地：

- `Assets/_Creepy_Cat/`（太空站场景套件，约 600 MB）
- `Assets/UnityTechnologies/`（Adam 角色包 + 塔防模板音频/炮台模型，约 1.1 GB）
- `Assets/TransformingRobot/`（Boss 机甲，约 39 MB）

在新机器上克隆后，需要从本地备份 `_Backup_20261220/Assets/` 把这三个目录拷回 `Assets/` 才能运行；否则场景和资产目录（`SciFiAssetCatalog.asset`）会出现缺失引用。详细信息见 `ASSETS.md`。

## 目录

| 路径 | 内容 |
|---|---|
| `Assets/Scripts/` | 全部运行时代码（27 个脚本，约 10k 行） |
| `Assets/Editor/` | 一键构建、资产目录生成、模型导入工具 |
| `Assets/Resources/` | 运行时加载的 Tripo 模型、Shader、资产目录与后处理配置 |
| `Assets/Scenes/` | 入口场景（内容主要由 `GameBootstrap` 运行时生成） |
| `GAME_DESIGN_AND_ROADMAP.md` | 设计现状与路线图 |
