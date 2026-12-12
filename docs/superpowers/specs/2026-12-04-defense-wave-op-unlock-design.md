# 防御设施尸潮期操作解锁（安装 / 移动 / 拆除 / 维修）设计文档

- 日期：2026-12-04（2026-12-05 修订：对当前游戏版本重验并更正，见"九"）
- 状态：已确认（作者，2026-12-05），版本 1.13.0；未写代码、未进游戏验证
- 归属：本 mod（UnlockHub）功能扩展。配置节 `Defense`，开关 `Defense:UnlockWaveOps`（默认开）
- 适配版本：游戏 build 27111138（2026-12-05 dump 重验；2026-11-19 首验）。全部按类名 / 方法名挂载，文中 RVA 是 build 27111138 的锚点；游戏更新后需重验
- 关联决策：`docs/adr/0001-call-scoped-wave-operation-bypass.md`

## 一、意图与为什么

官方在丧尸进攻期间锁死防御设施的四类操作：安装、移动、拆除、维修（含派机器人修和机器人自动修）。玩家只能看着防线被咬穿。

本功能让这四类操作在尸潮期间照常可用。只放开"什么时候能操作"，不动波次、刷怪、耐久、维修耗材等任何数值与规则。

## 二、目标 / 非目标 / 反目标

**目标**

- 尸潮期间防御设施可安装、移动、拆除、手动维修、派机器人维修；机器人照常自动接单维修
- 全部由游戏自己的调用触发：无常驻轮询、无定时器、无每帧逻辑，空闲时零开销
- 不重实现官方逻辑：官方法子原样执行，mod 只影响"现在是否处于尸潮锁定"这一次判断
- `Defense:UnlockWaveOps` 与总开关 `General.Enabled` 双重管辖，关闭立即回到官方行为
- 每个挂载点独立生效：挂不上只影响对应操作并写日志，不连坐、不崩游戏

**非目标**

- 不放开尸潮期外出探索（`ExploreManager` 三处判断、门上探索按钮的置灰提示保持官方）
- 不动零星丧尸刷新、紧张度、陌生人救援等同样引用该判断的逻辑
- 不动波次、刷怪、难度弹性、耐久、维修耗材、防御等级与配方门槛
- 不动藤蔓安装与门窗维修（官方本就不锁）
- 不给防御设施补登记危机血条（见 4.4）
- 不强制立即重扫防御设施（沿用官方 2 秒扫描周期）
- 不改本 mod 的表线与 `RoleTicker`

**反目标**（做到就算失败）

- 任何轮询、定时、每帧检查，或"立标记后过 N 毫秒自动清"的时间窗口
- 让总锁恒返回"未锁"
- 包住大函数（如整个选单点击处理 `Reducer_Web_SelectMenu.HandleBtnClick`）来放行
- 补丁方法参数出现 il2cpp 泛型类型
- 写存档、改游戏文件

## 三、官方机制（反汇编实证）

### 3.1 总锁

`TowerWaveManager.IsWaveOperationLocked()`（RVA 0x28F1AF0）= `State != Idle && State != Retreat`。丧尸进攻中锁定，撤退阶段自动解除。

全游戏对它只有直接调用（13 处，分布在 12 个方法），没有内联副本：按 `cmp dword ptr [reg+0x6C], 3` 全量扫描，`GameCore.HotUpdate` 内的命中处下一条都是条件跳转或取字符串，语义是 `State == Retreat`（是否处于撤退阶段），与锁不同；其余命中是别的类里恰好同偏移的字段。

### 3.2 调用方清单

| 调用方 | 用途 | 本功能 |
|---|---|---|
| `InstallPlanManager.IsTowerSlotLockedByWave` | 防御设施位（`SlotType == 10`）选槽与落地时锁安装、移动 | 放开 |
| `TowerDefensePlanBridge.OnQueryWaveOperationLocked` | 拆除防御设施的查询（事件 35007） | 放开 |
| `Furniture.BuildSingleBtnData`（funcId 9121 / 9122 分支） | 维修、派机器人维修按钮置灰，提示 `RepairWaveLocked` | 放开 |
| `RepairChoreManager.TryPickChore` | 锁定时跳过手动队列与自动巡检；门窗维修不受影响 | 放开 |
| `RepairChoreManager.CollectDueShortOfPartDevices` | 锁定时跳过缺零件检测 | 放开 |
| `RobotComponent.TryPushRepairIdleReason` | 锁定时说"尸潮中不修"的闲置台词；只在维修机器人从"有任务"变为"无任务"时触发 | 随上游一起放行，不单独挂 |
| `Furniture.BuildSingleBtnData`（funcId 1002 / 209 分支） | 门上探索按钮置灰 | 保持 |
| `ExploreManager.CanEnterMapPoint` / `IsBlockedByTowerWave` / `OnCheckAndGo` | 尸潮期禁止外出探索 | 保持 |
| `StrayZombieManager.TryRollSpawn` | 尸潮期停刷零星丧尸 | 保持 |
| `TowerTensionHelper.Refresh` | 紧张度 | 保持 |
| `StrangerSupportManager.TickRescue` | 陌生人救援 | 保持 |

### 3.3 各操作链路

- **安装 / 移动**：四个入口全部经过 `IsTowerSlotLockedByWave`——选槽 `OnSelectBuildingPos`、移动 `ExecuteMoveFurniture`、落地执行 `AE_InstallBagFurniture.Run` / `AE_MoveFurniture.Run`。按钮入口本身不锁。
- **拆除**：`HandleBtnClick` 发现点击的是 `SlotType == 10` 家具的 `RemoveFunc` → 发事件 35007 → `TowerDefensePlanBridge.OnQueryWaveOperationLocked` → 锁定则弹 `WaveLocked` 并中断。该事件全游戏只有这一处发出、一处处理（按立即数 `0x88BF` 全量核对）。
- **手动维修 / 派机器人维修**：选菜单由 `Furniture.ProcessSelect` → `BuildBtnDataList` → `BuildSingleBtnData` 生成，按钮置灰是唯一一道锁；点击后的执行（`AE_RepairTowerDevice.Run`、`RepairChoreManager.TryEnqueueManual`）不再判断。快捷操作、智能推荐、心愿单等列表经 `Furniture.GetAvailableFurnitureFuncsForRecommend` 走同一个 `BuildSingleBtnData`。
- **机器人维修**：`RobotComponent.TickRepairWake`（唤醒闲置机器人）与行为树节点 `ACT_RobotHasWork` / `ACT_RobotHasRepairChore` / `ACT_RobotEnqueueRepairChore` 经接口调到 `RepairChoreManager`，锁在 `TryPickChore` 内部。`TryPushRepairIdleReason` 只被 `OnWorkChecked` 调用，且只有 `ACT_RobotHasRepairChore` 以"维修、无任务"调用 `OnWorkChecked` 时才会走到。
- **与尸潮无关、不用动**：防线圈购买、槽位预览锁（`SlotPreviewLock`）走的是防御等级与购买条件。

## 四、方案

### 4.1 选型

**调用作用域放行**：只在一个判断点改结果，放行范围由"一次同步调用"界定。备选与取舍见 ADR-0001。否决项：全局解锁会连带放开探索等无关限制；直接补丁被锁函数要踩泛型参数坑并重写官方内部逻辑；轮询与时间窗口是作者明确不要的做法。

### 4.2 放行标记

- 一个进程内计数器 `Depth`（主线程游戏逻辑，无并发）。
- **进入**：作用域补丁的 prefix 在开关开启且自身条件满足时 `Depth++`。
- **判断**：总闸 postfix 仅在 `Depth > 0` 时把 `IsWaveOperationLocked` 的结果改为 `false`，其余情况原样返回。
- **退出**：同一次调用的 finalizer 把计数减回去。进入与退出必须成对，异常路径也要退出。
- 标记不跨调用、不跨帧、不带时间。作用域内官方法子原样执行。

### 4.3 挂载点

新文件 `WaveOpUnlocker.cs`。每个挂载点一个独立的 Harmony 补丁类（同文件顶层，与 `TradeShelfRefresher` 同构），由 `UnlockHubPlugin.Load` 现有的逐类挂载循环自动发现并隔离挂载。文件与命名空间组织沿 `TradeShelfRefresher` / `RebirthChanceUnlocker`。

| # | 目标方法 | 补丁 | 进入条件 | 放开什么 |
|---|---|---|---|---|
| 总闸 | `TowerWaveManager.IsWaveOperationLocked()` | postfix | — | `Depth > 0` 时结果改 `false` |
| 1 | `InstallPlanManager.IsTowerSlotLockedByWave(string)` | prefix + finalizer | 开关开 | 安装、移动（选槽与落地） |
| 2 | `TowerDefensePlanBridge.OnQueryWaveOperationLocked(Action<bool>)` | prefix + finalizer | 开关开 | 拆除 |
| 3 | `Furniture.ProcessSelect(long, Vector3, long, Vector3, Quaternion)` | prefix + finalizer | 开关开 且 本家具 `SlotType == 10` | 选菜单里的维修、派机器人维修按钮 |
| 4 | `Furniture.GetAvailableFurnitureFuncsForRecommend()` | prefix + finalizer | 同上 | 快捷操作、推荐等列表里的维修 |
| 5 | `ACT_RobotHasWork.Run(ThinkingBtArgs)` | prefix + finalizer | 开关开 | 机器人认定有活可干 |
| 6 | `ACT_RobotHasRepairChore.Run(ThinkingBtArgs)` | prefix + finalizer | 开关开 | 机器人认定有维修任务、缺零件检测 |
| 7 | `ACT_RobotEnqueueRepairChore.Run(ThinkingBtArgs)` | prefix + finalizer | 开关开 | 机器人领维修任务 |
| 8 | `RobotComponent.TickRepairWake(BaseAgent, float)` | prefix + finalizer | 开关开 | 唤醒闲置机器人去修 |

| 方法 | RVA（build 27111138） |
|---|---|
| `IsWaveOperationLocked` | 0x28F1AF0 |
| `IsTowerSlotLockedByWave` | 0x278B7C0 |
| `OnQueryWaveOperationLocked` | 0x29245C0 |
| `Furniture.ProcessSelect` | 0x31762E0 |
| `GetAvailableFurnitureFuncsForRecommend` | 0x31642F0 |
| `ACT_RobotHasWork.Run` | 0x3251820 |
| `ACT_RobotHasRepairChore.Run` | 0x32514E0 |
| `ACT_RobotEnqueueRepairChore.Run` | 0x324E970 |
| `TickRepairWake` | 0x3102EE0 |

约定：

- #2 的目标方法带泛型参数 `Action<bool>`，补丁方法**不声明任何参数**，只做进出标记。
- #3、#4 的 `SlotType` 取自家具配置（`Furniture.AgentConfigId` → `Config_Furniture.SlotType`），读取方式沿套件既有做法（`BaseSingleton<ConfigManager>.Instance.Get_Config_Furniture(id)`，EndlessGuard 先例）。限定 `SlotType == 10` 是为了不让门上探索按钮（funcId 1002 / 209）在同一作用域里被放行。
- 所有 prefix / postfix / finalizer 全程 try/catch，任何异常都退回官方行为。

### 4.4 不给防御设施补危机血条

官方的"危机血条"只针对门窗（`SlotType == 8 / 9`）：开波时由 `TowerWaveManager.ApplyWaveStructureBars(true)` 登记、收波时注销；动态危机事件登记血条走的 `DynamicEventManager.ApplyCrisisHeadBar`，危机表 `Config_Crisis` 的登记名单里也只有门窗。

针对防御设施的 `TowerWaveManager.ApplyDeviceCrisisBars` 在 2026-11-19 与 build 27111138 两个版本里都没有任何调用方。防御设施的耐久靠悬停头条（`FurnitureHeadBar.ShowHp`）和受伤时的血条显隐逻辑显示，与安装时间无关。

所以中途新装的设施和其他设施表现一致，本功能不做任何血条补登记。补了反而会让新装的设施独占一条危机血条，而且没有官方代码会把它注销。

### 4.5 配置与面板

- cfg：`Config.Bind("Defense", "UnlockWaveOps", true, …)`，说明写清四类操作与"难度会下降"。
- 开关在每次调用时读取，不改挂载状态：关闭立即生效，无需重进游戏。
- `General.Enabled = false` 时 `Load` 在挂补丁前就已返回（现有行为），本功能整体不加载。
- `modcenter.json`：新增配置组"尸潮期操作"（`order: 7`），放入该开关，`badge: "now"`；同步更新 `summary` 与 `usage`。清单保持 mcSpec 2：套件规定改写清单应使用 mcSpec 3，但支持它的面板版本尚未发布（已发布为 2.4.0），现在迁移会让玩家的配置页退回通用页。

### 4.6 日志

- 挂载失败：沿用现有循环的 `patch 挂载失败 <类名>` 警告。
- 首次放行：总闸第一次把锁定改成放行时打一条确认日志，之后静默。作为"补丁确实生效"的锚点，不轮询、不重复。

## 五、运行时兼容性（已核实）

- **新装、修好、移位的设施被认到**：`OnFurnitureInstalled` 与 `NotifyDeviceRepaired` 都会清掉"已扫描"标记；`TowerCombatManager.Update` 每 2.0 秒执行 `EnsureDeviceScan` → `RefreshDeviceBounds` → `RebuildFinalCandidates`，新设施进入阻挡、可攻击与射击登记，丧尸候选目标随之重建。
- **中途拆除**：`AgentManager.RemoveFurniture` → `TowerCombatManager.OnFurnitureRemoved` → 移出登记并递增拓扑版本，与官方"设施被咬爆"走同一条路径。
- **修好被咬坏的设施**：`AE_RepairTowerDevice.Run` 内含恢复供电与 `NotifyDeviceRepaired`，是官方流程。

## 六、已知限制与风险

- **难度下降**：设施能边被打边修，有耗材就很难被攻破。
- **约 2 秒空档**：新装或移位的设施在下一次扫描前不被当作障碍。
- **未实测**：人物穿过丧尸去安装、维修时会不会被打断；机器人维修途中设施被咬爆的表现。代码上丧尸撕咬只对设施与门窗结算伤害。
- **#2 能否挂上**：目标方法带泛型参数，补丁不声明参数。按本仓已有失败记录（失败均因补丁参数含泛型）判断可挂，需首跑看日志确认。挂不上则只有拆除保持锁定，不退回包整个点击函数的做法。
- **计数泄漏即全局放行**：放行计数只增不减时，开关开着期间所有调用方都会被放行，包括外出探索。进出必须严格成对，验收第 5 项专门覆盖。
- **游戏更新**：按方法名挂载，官方改名或新增锁点时对应项退回官方行为并写日志。

## 七、验收（需进游戏，由作者执行）

1. 启动日志无 `patch 挂载失败 WaveOpUnlocker`。
2. 尸潮中各做一次：安装、移动、拆除、手动维修、派机器人维修，均成功；出现首次放行日志。
3. 机器人尸潮中自动接单维修；缺零件提示正常。
4. 新装或移位的设施约 2 秒内被丧尸当作障碍并攻击。
5. 做完第 2、3 步之后，尸潮中外出探索仍被拒；门上探索按钮仍置灰。
6. 关闭开关后立刻重做第 2 步，全部被拒并出官方提示。

## 八、交给实现者

- `BattleLogicWorld`（`BaseSingleton<BattleLogicWorld>.Instance._TowerWaveManager`）、组件读取的托管写法，参照本仓与套件既有代码。
- finalizer 与 prefix 的成对实现方式（如 `__state`）。
- 版本号只由作者定（套件硬规则：助手不得自定或推断），动手实现前先要准数。csproj `<Version>`、插件 `Version` 常量、CHANGELOG 节头三处一致，`release.ps1` 有硬闸。
- CHANGELOG 条目可代写；README、发版物料（截图需作者进游戏自办）按本仓发版流程同步。

## 九、更正记录（2026-12-05，对 build 27111138 重验）

- 锁的全部事实不变：总锁逻辑、13 处直接调用、无内联副本、事件 35007 单一收发、各挂载点的函数体与签名、机器人调用路径、2 秒扫描周期。字段偏移全部未变。
- **删除"中途新装设施补血条"**（原挂载点 #9）：原设计称"官方只在开波时给当时已有的防御设施登记危机血条"，这是把门窗血条函数的调用方误记成了设施血条函数。实际是官方从不对防御设施登记危机血条，该补登记没有前提，且会造成无人注销的常驻血条。挂载点由 10 个减为 9 个。
- **修正闲置台词的触发路径表述**：`TryPushRepairIdleReason` 只经 `ACT_RobotHasRepairChore` 到达，结论（不单独挂）不变。
