# 资产说明

## 运行时实际使用的第三方资产

| 目录 | 用途 | 体积 |
|---|---|---|
| `Assets/_Creepy_Cat/_3D Scifi Kit Starter Kit_HD/` | 三个大厅的墙体、地板、门、灯光、天空盒与部分音效 | 约 600 MB |
| `Assets/UnityTechnologies/Adam Character Pack/` | 刀兵（Adam）、Boss（Guard）骨骼与动画 | 约 1.0 GB（含源 TIF 贴图） |
| `Assets/UnityTechnologies/TowerDefenseTemplate/Audio/` | 枪声、爆炸、UI 与 BGM 音频 | 约 19 MB |
| `Assets/UnityTechnologies/TowerDefenseTemplate/Models/Towers/Laser/` | 炮台底座与炮台头模型 | 约 37 MB |
| `Assets/TransformingRobot/` | Boss 机甲模型 | 约 39 MB |
| `Assets/Resources/Models/` | Tripo 轻量化模型与 2K 贴图（入库） | 约 34 MB |

这些路径被 `Assets/Editor/SciFiAssetCatalogBuilder.cs` 硬编码引用；该工具可通过菜单 `CyberKnight → Rebuild Sci-Fi Asset Catalog` 重新生成资产目录。

## 2026-12-20 瘦身记录

在删除前已把整个工程（Assets / ProjectSettings / Packages / Build / Build.zip）备份到：

```
D:\CyberKnightFPS\_Backup_20261220\
```

本次只删除 **确认没有任何现存引用、且未来大概率不用** 的内容，共约 1.18 GB：

| 删除内容 | 体积 | 原因 |
|---|---|---|
| `_Creepy_Cat/3D Scifi Kit Starter Kit_HDRP.unitypackage` | 311 MB | HDRP 版压缩包，工程是 Built-in RP，且只是未解压的重复归档 |
| `_Creepy_Cat/3D Scifi Kit Starter Kit_BUILT IN.unitypackage` | 15 MB | Built-in 版压缩包，内容已导入到 `_3D Scifi Kit Starter Kit_HD/` |
| `RPG_FPS_game_assets_industrial/` | 458 MB | 与工程实际使用的 `_Creepy_Cat` 风格不同的废土工业包，资产目录与脚本均未引用 |
| `TowerDefenseTemplate/` 中除 `Audio` 与 `Models/Towers/Laser` 外的全部内容 | 约 385 MB | 塔防模板的场景、预制体、脚本、特效、UI、其他塔模型与示例文档都没有被引用 |
| `Adam Character Pack/Scenes/` | 11 MB | 示例场景，没有引用；其中两个场景引用了已删除的塔防模板后处理脚本 |

保留：`_Creepy_Cat` 整包、`Adam Character Pack` 整包、`TransformingRobot` 整包、`TowerDefenseTemplate/Audio`、`TowerDefenseTemplate/Models/Towers/Laser`、塔防模板的 `Third-Party Notices.txt`。

删除后已做引用检查：资产目录、场景、脚本和工程配置中引用的 GUID 均能解析；未发现保留文件仍然引用被删资产。

## 删除后的验证（请人工确认一次）

1. 用 Unity 2022.3.62f1c1 打开工程，等待重新导入。
2. 检查 Console 无 `Missing` / `找不到` 相关报错。
3. 打开 `Assets/Scenes/CyberRoomDemo.unity` 运行：主菜单 → 1 号厅 → 宝箱 → 2 号厅 → Boss 房。
4. 菜单 `CyberKnight → Rebuild Sci-Fi Asset Catalog` 不应产生 "未找到资产/音频" 警告。
5. 如需恢复任何删除内容：关闭 Unity，从 `_Backup_20261220/Assets/` 对应目录拷回即可。

## 备份说明

`_Backup_20261220` 约 4.3 GB，包含瘦身前完整 `Assets`、`ProjectSettings`、`Packages`、`Build`、`Build.zip` 与设计文档，已被 `.gitignore` 排除，不会进入 git 仓库。确认新版构建稳定后可自行删除。
