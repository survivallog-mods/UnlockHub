# 可选角色全解锁设计文档

- 日期：2026-12-12
- 状态：已确认并实现（2026-12-12），版本 1.14.0；运行时验证已做（助手经调试通道执行，覆盖范围见 plan Task 4 的执行记录）
- 归属：本 mod（UnlockHub）功能扩展。配置节 `Character`，开关 `Character:UnlockAll`（默认开）
- 适配版本：游戏 build 27111138（2026-12-12 反汇编与表数据实证）。文中 RVA 是该版本的锚点；游戏更新后需重验
- 关联决策：`docs/adr/0002-table-edit-character-unlock.md`

## 一、意图与为什么

官方默认只开放打工仔。大学生、仓库管理员要先在前一个角色的剧情里完成前置（遇见对方，或通关任意结局）才能选，想直接体验某个角色的玩家得先打通别人的线。

本功能让全部可选角色开局即可选。只放开"能不能选"，不动角色各自的剧情、数值与专属内容，也不替玩家完成任何前置。

## 二、目标 / 非目标 / 反目标

**目标**

- 开关打开时，角色表里所有角色在选人页都可直接选；默认开
- 一处表改写覆盖选人页与开局：不挂补丁、不写存档
- `Character:UnlockAll` 与总开关 `General.Enabled` 双重管辖；关闭后未解锁角色恢复官方锁定，已开的存档不受影响
- 对角色表全部行生效，不写死角色编号：官方上新角色时本功能不需要改代码（能否生效取决于官方上线方式，见第六节）

**非目标**

- 不解锁无尽模式角色（另一层锁，读存档，规则是该角色的剧情档到过第 20 天）
- 不改主菜单背景、NEW 标记与解锁提示（它们读存档里的解锁记录，本功能不写）
- 不放出当前版本尚未实装的角色内容（退伍军人见第六节）
- 不改本 mod 其他表线与 Harmony 补丁线

**反目标**（做到就算失败）

- 写存档、改游戏文件
- 新增 Harmony 补丁
- 按角色逐个开关，或靠"场景名是否为空"之类的旁证字段决定放不放行
- 新增常驻轮询、定时器（沿用 `RoleTicker` 现有的 5 秒幂等轮询，不另起）

## 三、官方机制（反汇编实证）

### 3.1 解锁状态存在哪

存档历史文件的 `HistoryData.UnlockedPlayerSelectIds`（跨存档全局）。往里写的只有四处：下表三处，外加游戏内置开发指令 `UnlockPlayerSelect`（调试通道，玩家接触不到）。

| 角色 | ID | 官方解锁条件（任一） | 写入点 |
|---|---|---|---|
| 打工仔 | 1 | 默认解锁（表 `IsUnlocked=true`） | — |
| 大学生 | 2 | ① 打工仔线完成邻居营救（主线事件 30015「女孩的求救」触发）② 通关打工仔任意结局 | `NeighborRescueManager.OnRescueComplete`；结局链 `CharacterUnlockChain.SyncByClearedEndings`（1→2） |
| 仓库管理员 | 3 | ① 大学生线事件 51902「仓管脱困」：计数器 `wh.gift` ≥ 10 ② 通关大学生任意结局 | `DynamicEvent_DoResult.Exit`；结局链（2→3） |
| 退伍军人 | 4 | 无 | 无 |

### 3.2 选人页怎么判锁

`Reducer_Web_SelectPeople.RA_Open`（0x2D08DF0）逐行构建角色条目：

1. 行 `ID == 4` 直接跳过，不进列表（0x2D092CD）。
2. `已解锁 = 行.IsUnlocked || 存档解锁列表.Contains(ID)`（0x2D09444 起先读表字段，为 true 就不再查列表）。
3. `isLocked = !已解锁`；从无尽、挑战入口打开选人页时，再或上一层 `endlessLocked`（0x2D09309 起）。

`Config_PlayerSelect.IsUnlocked`（bool，字段偏移 0x48）：经 `GetAll_Config_PlayerSelect` / `Get_Config_PlayerSelect` 取到角色行的 27 处代码里，只有选人页读这个字段。

### 3.3 开局不二次校验

`RA_StartGame`（0x2D0AAC0）只看条目的 `isLocked`（0x2D0AD0B）；下游 `LogicAdapter.OnSelectPeopleStartGame`、`GameSaveManager.CreateNewGame` 不读解锁状态，只取角色配置的场景与初始数据。前端 `SelectPeople.html` 只渲染后端下发的 `isLocked`，没有针对某个角色的特判。

续玩与读档路径同样不读解锁状态：解锁列表 `GetUnlockedPlayerSelectIds` 全镜像只有 7 处读取（3.1 的三处写入点、开发指令两处、选人页、主菜单背景 `GetMain3dScenePath`），`IsUnlocked` 只有选人页读。"继续生存"与读取存档用存档自带的 `PlayerSelectId`，不经过这两处——所以关开关后，已开的存牌照常可玩。

### 3.4 RVA 锚点（build 27111138）

| 方法 | RVA |
|---|---|
| `Reducer_Web_SelectPeople.RA_Open` | 0x2D08DF0 |
| `Reducer_Web_SelectPeople.RA_StartGame` | 0x2D0AAC0 |
| `LogicAdapter.OnSelectPeopleStartGame` | 0x2AA2B00 |
| `GameSaveManager.GetUnlockedPlayerSelectIds` | 0x2983650 |
| `GameSaveManager.SaveUnlockedPlayerSelectIds` | 0x298CA90 |
| `LineEndingCatalog.RecordClearedEnding` | 0x27ECA30 |
| `CharacterUnlockChain.SyncByClearedEndings` | 0x2FA4DA0 |
| `DynamicEvent_DoResult.Exit`（事件 51902 分支 0x2763FF1） | 0x2763970 |
| `NeighborRescueManager.OnRescueComplete`（写入 2 的分支 0x281AFBC） | 0x281ADA0 |
| `GameSaveManager.RefreshEndlessCharUnlocks` | 0x2988240 |
| `ReduxUISystem.GetMain3dScenePath` | 0x2ABB4D0 |
| `ConfigManager.ResolveSceneName` | 0x301FE20 |

## 四、方案

### 4.1 选型

**纯表编辑**：把 `Config_PlayerSelect` 每一行的 `IsUnlocked` 置 true。选人页判锁的第一道就是这个字段，开局流程只认选人页的结果，所以一处表改写全链路生效。备选与取舍见 ADR-0002。否决项：写存档历史不可还原；Harmony 补丁要么踩泛型坑，要么实际等于偷偷改存档。

### 4.2 表改写

新文件 `CharacterUnlocker.cs`，一个静态类 `CharacterUnlocker`，由 `RoleTable.Apply` 在属性上限线之后调用；角色表未就绪时整轮返回未就绪重试（与其他表线一致）。

- 遍历 `cm._Config_PlayerSelect_Dict`，按行 `ID` 记下首读的 `IsUnlocked` 作为原值（进程内，不落盘）。
- 目标值 = 开关开 ? true : 原值。当前值不等于目标值才写，重复执行永远按原值推目标态。
- 不写死角色编号，不附加条件：退伍军人那一行同样置 true（当前版本官方选人页跳过该 ID，玩家看不到变化）。

### 4.3 配置与面板

- cfg：`Config.Bind("Character", "UnlockAll", true, …)`。说明写清"只影响能不能选"与"无尽模式不在此列"。
- 开关改动触发 `Rerun`，下一轮立即改写或还原；选人页每次打开都重新读表，无需重进游戏。
- `General.Enabled = false` 时走现有还原路径。
- `modcenter.json` 整体迁到 mcSpec 3（作者决定），同时加入新开关：
  - 迁移按指南 §10.2：`mcSpec` 改 `3`；删顶层 `id`、`en`、`suite`；删分组与条目的 `order`；删条目的 `def` 与普通 `type`。现有数组顺序本来就等于 `order` 顺序，其余分组不动。
  - `Attribute:CapValue` 只留 `step: 1`，范围由 cfg 的 `AcceptableValueRange`（500~9999）提供。
  - 新增配置组「可选角色」作为 `groups` 第一项，只含该开关，`badge: "now"`。
  - `summary` 与 `usage` 补上可选角色这项（要点、提示各一条）。

### 4.4 日志

- 有改动的行：`PlayerSelect 2 大学生 IsUnlocked false -> true（官方 false）`；还原行写"还原官方"。
- 首轮核对清单与"生效"汇总行各加一项，沿用 `RoleTicker` 现有输出，不新增日志通道。

## 五、已知限制

- **不是官方解锁记录**：读存档解锁列表的地方看不到本功能——主菜单背景不随大学生解锁而更换，选人页不出 NEW 标记与解锁提示。
- **无尽模式不覆盖**：从无尽、挑战入口打开选人页，角色仍要满足官方条件。
- **表就绪前有窗口期**：进主菜单后、配置表就绪前（约 15~25 秒）打开的选人页仍是官方状态，重开即新。
- **游戏更新后可能失效**：依赖核对只登记表字段，核不了选人页的判定结构。官方若不再先读 `IsUnlocked`，本功能静默退回官方行为，需人工看一眼选人页。
- **旧版面板只剩启停开关**：mcSpec 3 只有 ModCenter 2.5.0 起认得。更早的面板会忽略整份清单，解锁中心的详情页退化为仅启停——12 个配置项与使用说明都不显示，仍可手改 cfg；更新面板后恢复。（作者获知这一真实后果后重新确认迁 mcSpec 3，见第九节。）

## 六、退伍军人

- **当前版本解不了**。选人页跳过 ID 4；表里灾前、灾后场景名全空（`ResolveSceneName` 对空场景名打一条错误日志并回退到章节默认场景），开场视频与灾变演出为空；他自己的剧情事件 0 条。「遇见他」的救助任务已实装（仓库管理员线 Story 1515 → 任务 61102 → 送物资累计 N 天），但走完没有解锁写入。
- **官方上线后（作者告知预计下周）大概率零改动生效**。上线要补的正是场景、剧情与那行跳过；判锁结构不变，本功能自动把他也解锁。
- **上线后核对三项**：① `RA_Open` 是否还跳过 ID 4；② `IsUnlocked` 是否仍是第一判定；③ 用退伍军人开局跑一段主线，看是否缺"已遇见"类前置标记（缺了会剧情不连贯，不影响能不能选）。
- **若官方改用别的门控**（版本号、日期、系统锁），表编辑绕不过，届时另行设计，不在本设计范围。

## 七、验收（需进游戏，由作者执行）

1. 首跑日志三行迁移：`PlayerSelect 2 大学生 … false -> true`、`PlayerSelect 3 仓库管理员 …`、`PlayerSelect 4 退伍军人 …`；打工仔一行只有等值清单，无迁移行。
2. 选人页：大学生、仓库管理员可选，分别能开局进入各自场景；退伍军人不在列表。
3. 无尽模式入口：两角色仍按官方条件锁定（没有到过第 20 天的剧情档时）。
4. 关闭开关后重开选人页：两角色恢复锁定并显示官方解锁提示；再打开恢复可选。
5. 官方解锁途径照常：已有解锁记录的存档不受影响。
6. 存档文件无本 mod 写入痕迹。
7. ModCenter 面板：解锁中心详情页是定制页，「可选角色」组排最前，开关可切换且立即生效；日志有 `清单(tp) com.local.survivallog.unlockhub: 命中资源 …——mcSpec 3 定制页生效（8 组）`，无「mcSpec 不识别」「清单缺失」。
8. 已开的存档不受影响：用大学生开一个档 → 关闭开关 → 再关总开关 → 读该档、过一次图、存一次档都正常；重新打开开关同样正常。

## 八、交给实现者

- `RoleTable.Apply` 增一个 `unlockCharacters` 参数并调用 `CharacterUnlocker.Apply`；`RoleTicker` 传 `on && UnlockHubPlugin.UnlockCharacters.Value`。日志、异常处理、首读快照的写法对齐 `RoleTable` 现有表线。
- 依赖登记：`suite/tools/gamekb/moddeps.json` 的 UnlockHub `configFields` 追加 `_Config_PlayerSelect_Dict`（`IsUnlocked`、`Name_Local`）。
- 清单迁移按套件 `survivallog-manifest` 的验证工作流走（构建 → 部署 → 面板逐项核对 → 日志断言）；文件保持 UTF-8 无 BOM。

## 九、更正记录（2026-12-12，独立审查后）

- **更正旧版面板的退化后果**：原写"退回通用页"（照套件指南 §10.2 的说法），实际是详情页退化为仅启停。ModCenter v2.4.0 源码实证：`SpecKnown` 只认 1 / 2，mcSpec 3 整单忽略；名单内的套件 mod 不进第三方通用页，详情页只剩启停开关。作者获知真实后果后重新确认迁 mcSpec 3。
- **补验收项**：第 3.3 节补上续玩与读档路径的证据；第七节加第 8 项（已开的存档在关开关后照常可玩）——原验收清单漏了这条目标。
- 文档同步：`DESIGN.md`（功能表、配置表、新机制节、维护清单）与 `CHANGELOG.md` 随本次改动；`README.md`、`ReleaseREADME.md` 随发版流程同步。
- 工作树现有未提交的尸潮期功能改动（v1.13.0 预览），本功能叠加其上，提交时与之分开。
- 版本号 1.14.0（作者指定，2026-12-12；v1.13.0 预览只含尸潮期功能，不并入）。csproj `<Version>`、插件 `Version` 常量、CHANGELOG 节头三处一致。
