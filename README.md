# 从画面另一边回来

SWE 305 ASG2 小组项目。玩家在固定画面的 2D 关卡里从一侧穿到另一侧，拿到钥匙后打开出口。

## 打开 Unity 项目

1. 用 GitHub Desktop 克隆本仓库，先更新 `main`。
2. 在 Unity Hub 选择 **Add project from disk**，打开仓库里的 [`wraparound/`](wraparound/) 文件夹，版本选 **Unity 2022.3.62f1**。
3. 在 Unity 的 Project 面板打开 `Assets/Scenes/Template.unity`。按 Play 试玩共用角色。已有自己的关卡场景时，把角色预制件拖进自己的场景继续搭图。

## 试玩共用角色

- **A / D** 或 **← / →** 左右移动，**空格 / W** 跳跃，**R** 回到出生点。跌出场景也会回到出生点。放有 LevelFlow 的场景重开时会恢复钥匙、门和进度。
- 在 Game 视图选 **16:9** 试跑。从左边界出去会在右边出现，再沿右侧台阶跳过去，从左侧高台回来。穿边保留高度和速度。
- 各关使用 [PrototypePlayer](wraparound/Assets/Prefabs/PrototypePlayer.prefab) 预制件和标记为 MainCamera 的固定正交相机。地面和平台加 Box Collider 2D，边界的对面留出角色出现的空间。
- Template 已摆好钥匙和门。先从左侧穿边到右侧地面拿钥匙，沿右侧台阶爬高，再从右向左穿回门台。碰开启的门会在 Console 显示试玩通关。按 R 验证角色、钥匙和门全部恢复。

## 在关卡里放钥匙、门和重开组件

- 每个关卡场景放一个 [LevelFlow](wraparound/Assets/Prefabs/LevelFlow.prefab)、一把 [LevelKey](wraparound/Assets/Prefabs/LevelKey.prefab) 和一扇 [LevelExit](wraparound/Assets/Prefabs/LevelExit.prefab)。先摆好共用角色和 MainCamera，再从地面上方检查钥匙与门的 Trigger 能覆盖玩家路线。
- 每个场景只放一套。默认会找到场景里的玩家和 LevelFlow，有多个候选对象时在 Inspector 指定引用。
- 在 LevelFlow 的 **Next Scene Name** 填下一关。Level01 填 Level02，Level02 填 Level03，Level03 填 Ending，并在 **File → Build Settings** 加入这些场景。留空会停在当前关并记录试玩通关。
- HUD 读取 LevelFlow 的 `HasKey`，订阅 `KeyStateChanged` 刷新钥匙状态。暂停菜单的重试按钮可以调用 `RestartLevel()`；完成状态可通过 `IsComplete` 和 `CompletionChanged` 读取。
- 钥匙和门的颜色与轮廓沿用美术分支的参考风格。正式素材可以直接替换 SpriteRenderer 使用的图，门的 Lock/Open 两张图保持相同尺寸。

## 五人提交位置

下列 `Assets/` 路径都在 `wraparound/` 内。每位关卡负责人编辑自己的场景，可用方块同时开工。

| 分工 | 提交位置 | 可试玩的交付物 |
| --- | --- | --- |
| 第一关 | `Assets/Scenes/Level01.unity` | 从地面穿边拿钥匙，从高处跳回出口。 |
| 第二关 | `Assets/Scenes/Level02.unity` | 两次空中穿边，先到中层拿钥匙，再回到高处出口。 |
| 第三关 | `Assets/Scenes/Level03.unity` | 按地面、中层和高层完成三次穿边。 |
| 角色与场景组件 | [`Assets/Sprites/`](wraparound/Assets/Sprites/)、[`Assets/Art/`](wraparound/Assets/Art/)、[`Assets/Prefabs/`](wraparound/Assets/Prefabs/)、[`Assets/Audio/`](wraparound/Assets/Audio/) | 角色、平台、墙、钥匙、门和边界标记。留存外部素材的来源和授权，再随改动提交。 |
| 菜单与 UI | [`Assets/UI/`](wraparound/Assets/UI/)、`Assets/Scenes/MainMenu.unity`、`Assets/Scenes/Ending.unity` | 菜单、暂停、HUD 和结局。先用测试状态，在合版时接入关卡编号和钥匙状态。 |

共用脚本放在 [`Assets/Scripts/`](wraparound/Assets/Scripts/)，共用预制件放在 [`Assets/Prefabs/`](wraparound/Assets/Prefabs/)。涉及共享移动、碰撞和穿边参数的改动，先在组内讲清楚，再复测三关。

## 提交与合版

1. 从最新版 `main` 建自己的分支，例如 `level-01`、`level-02`、`level-03` 或 `ui`。美术已有 `Character-and-Scene-Components` 分支，可以继续用。
2. 在 Unity 保存并试玩。在 GitHub Desktop 检查文件清单，素材和场景对应的 `.meta` 一起提交。Windows 导出包放到组内约定的共享目录。
3. 执行 **Commit → Push → Create Pull Request**，目标选 `main`。在 PR 写清改了什么、从哪打开、怎么验证。通过试玩后再合入。
4. 在组内共享的 **ASG2 Team Development Log** 里填一行，写 `Date`、`Member`、`Task`、`Status`、`Evidence`。Evidence 可以填 PR 链接、Unity 文件名或带日期的试玩记录。

**12 月 12 日首次合版。** 试玩流程按 `MainMenu → Level01 → Level02 → Level03 → Ending` 串联。每关请另一位组员从起点玩到出口，并试一次重试。`Template.unity` 留作开发样板。

## Shared wrap and hazard cues

- Use [PrototypePlayer](wraparound/Assets/Prefabs/PrototypePlayer.prefab) with the existing [ScreenWrap2D](wraparound/Assets/Scripts/ScreenWrap2D.cs). Keep the orthographic level camera tagged MainCamera, check both screen edges at 16:9, and leave space at the re-entry point. Wrap preserves height and velocity.
- **Safe** · teal `#75BCB8`, emitters only. **Warning** · amber `#FFD291`, dashed or pulsing beam, [warning clip](wraparound/Assets/Audio/HazardWarning.wav) once on entry. **Active** · coral `#FF9179`, continuous bright beam, [hit clip](wraparound/Assets/Audio/HazardHit.wav) only on an actual hit. Level 3 uses a 0.6-second warning. Keep the states distinguishable by line style and sound as well as color.
- [Industrial platform sprite](wraparound/Assets/Sprites/IndustrialPlatform.png) · assign to a SpriteRenderer and align the pale top edge with the top of the BoxCollider2D. Use your scene's own platform dimensions and background.
