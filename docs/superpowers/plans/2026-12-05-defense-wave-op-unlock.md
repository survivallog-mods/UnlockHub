# 防御设施尸潮期操作解锁（UnlockHub v1.13.0）实施计划

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 给 UnlockHub 增加开关 `Defense:UnlockWaveOps`：丧尸进攻期间防御设施也能安装、移动、拆除、维修（含机器人）。

**Architecture:** 调用作用域放行——一个总闸 postfix 改 `TowerWaveManager.IsWaveOperationLocked` 的结果，8 个作用域补丁在各自专用的小函数进出时增减一个进程内计数。官方法子原样执行，零轮询、零定时器。新文件 `WaveOpUnlocker.cs` 放一个状态持有类和 9 个顶层补丁类，补丁类由 `UnlockHubPlugin.Load` 现有的逐类挂载循环自动发现。

**Tech Stack:** BepInEx 6 IL2CPP + HarmonyLib + Il2CppInterop；net6.0；游戏 interop 程序集 `HotUpdate.dll`、`UnityEngine.CoreModule.dll`。

**Spec:** `docs/superpowers/specs/2026-12-04-defense-wave-op-unlock-design.md`（§九为 2026-12-05 更正记录）；决策记录 `docs/adr/0001-call-scoped-wave-operation-bypass.md`

## Global Constraints

- 游戏版本基线：build 27111138（2026-12-05 重验）。事实以 spec 为准，本计划不重复取证。
- 版本号 1.13.0（作者指定）：`SurvivalLog.UnlockHub.csproj` 的 `<Version>`、`UnlockHubPlugin.Version` 常量、`CHANGELOG.md` 的 `## v1.13.0` 节头三处一致。
- 作者规则：不创建 commit；新代码不写注释、不写测试。验证 = 构建门（Task 1–4）+ 作者实机门（Task 5）。
- 零轮询、零定时器、零每帧逻辑。不新增 `Update`、`Ticker`、`SettingChanged` 订阅；开关在每次调用时读取。
- Harmony 补丁方法的参数不得出现 il2cpp 泛型类型；`WaveOpRemove` 的补丁方法不声明任何业务参数。
- 补丁里会做判断或读取游戏对象的逻辑（总闸改写、`IsTowerSlot` 的配置读取）用 try/catch 包住，异常时写警告日志并按官方行为继续；只调用 `Enter` / `Leave` 的一行方法体不用。
- 不改：`RoleTicker`、表线代码、`UnlockHubPlugin` 的类头注释、`DESIGN.md`、README / ReleaseREADME（随发版流程同步）。
- `WaveOpUnlocker.cs` 不超过 300 行。
- `modcenter.json` 保持 `mcSpec: 2`（支持 mcSpec 3 的面板尚未发布），UTF-8 无 BOM。
- 构建命令（套件自带 SDK，PATH 里没有 dotnet）：

```powershell
cd E:\Game\Mod\survivallog-mods\UnlockHub\SurvivalLog.UnlockHub
& "E:\Game\Mod\survivallog-mods\sdk\dotnet\dotnet.exe" build SurvivalLog.UnlockHub.csproj -c Release --nologo
```

通过标准：0 个错误，`bin\Release\SurvivalLog.UnlockHub.dll` 时间戳更新。

## Review Focus

没有自动化测试，以下五点最可能出事，全部由 Task 5 的实机门覆盖，不得跳过：

1. **计数泄漏变成全局放行**——进出不成对时，开关开着期间外出探索也会被放开。→ Task 5 第 5 步。
2. **拆除作用域挂不上**——目标方法带泛型参数，可能挂载失败。只允许"拆除保持锁定"，不得改回包整个点击函数。→ Task 5 第 1、2 步。
3. **维修入口误伤门上探索按钮**——`SlotType` 判定失效时，门上的探索按钮在尸潮中会看起来可点。→ Task 5 第 5 步。
4. **开关运行中关闭不生效**——关闭后仍能操作。→ Task 5 第 6 步。
5. **机器人路径半通**——4 个作用域缺一个，表现为"按钮能点但机器人不来修"。→ Task 5 第 3 步。

---

### Task 1: 开关、状态持有类与总闸

**Files:**
- Create: `SurvivalLog.UnlockHub/WaveOpUnlocker.cs`
- Modify: `SurvivalLog.UnlockHub/UnlockHubPlugin.cs`（字段声明区、`Load()` 里的 `Config.Bind` 段）

**Interfaces:**
- Produces（后续任务全部依赖）:
  - `UnlockHubPlugin.UnlockWaveOps`：`internal static ConfigEntry<bool>`
  - `WaveOpUnlocker`（`internal static class`）的成员:
    - `Enter(ref bool state)`：`internal static void`，两个开关都开时 `_depth++` 并置 `state = true`；否则不做任何事
    - `Leave(ref bool state)`：`internal static void`，`state` 为 true 时 `_depth--`
    - `_depth`：`private static int`

- [x] **Step 1: 绑定开关**

在 `UnlockHubPlugin` 中紧随 `ShareDefenseRecipes` 的字段声明与 `Config.Bind` 之后，各加一行：

字段：`internal static ConfigEntry<bool> UnlockWaveOps;`
绑定：`UnlockWaveOps = Config.Bind("Defense", "UnlockWaveOps", true, "<说明>");`

说明文字（逐字）：`尸潮期操作解锁：丧尸进攻期间也能安装、移动、拆除、维修防御设施（含派机器人修），机器人照常自动接单维修。注意会降低难度——设施可以边被打边修；尸潮期间不能外出探索等其余限制不变。false=改回游戏原样。`

不订阅 `SettingChanged`。

- [x] **Step 2: 新建 `WaveOpUnlocker.cs`**

`using` 与 `TradeShelfRefresher.cs` 相同。文件内先写 `WaveOpUnlocker`（成员见 Interfaces；`Enter` 里对两个开关的判断写法同 `TradeShelfRefresher.Postfix` 的开关判断），再写补丁类 `WaveOpGate`：`internal static class`，带 `[HarmonyPatch]`。

- `TargetMethod()`：`AccessTools.Method(typeof(GameCore.HotUpdate.Battle.Logic.TowerWaveManager), "IsWaveOperationLocked", Type.EmptyTypes)`
- `Postfix(ref bool __result)`：`_depth` 不大于 0 或 `__result` 已为 false 时直接返回；否则置 `__result = false`，并仅在进程内第一次时写一条日志。

日志文字（逐字）：`[WaveOpUnlock] 首次放行：官方判定为尸潮锁定，已改为放行（后续静默）`

"是否已记录"用 `WaveOpUnlocker` 里的一个 `private static bool` 保存。

- [x] **Step 3: 构建**

运行 Global Constraints 的构建命令。Expected：0 个错误。
此时功能尚无行为变化（没有作用域），Task 5 之前不做实机验证。

---

### Task 2: 玩家侧作用域（安装 / 移动、拆除、维修）

**Files:**
- Modify: `SurvivalLog.UnlockHub/WaveOpUnlocker.cs`

**Interfaces:**
- Consumes: Task 1 的 `Enter` / `Leave`
- Produces: `WaveOpUnlocker.IsTowerSlot(GameCore.HotUpdate.Battle.Logic.Furniture f)`：`internal static bool`

- [x] **Step 1: 加 `IsTowerSlot`**

`f` 为空返回 false；取 `GameCore.HotUpdate.BaseSingleton<GameCore.HotUpdate.ConfigManager>.Instance?.Get_Config_Furniture(f.AgentConfigId)`，配置为空返回 false，否则返回 `SlotType == 10`；读取过程 try/catch，异常返回 false。

- [x] **Step 2: 加 4 个作用域补丁类**

都是 `WaveOpUnlocker.cs` 里的顶层 `internal static class`，带 `[HarmonyPatch]`，各有 `Prefix` 与 `Finalizer`，两者都声明 `ref bool __state`。无条件的作用域方法体只有一行：`WaveOpUnlocker.Enter(ref __state)` / `WaveOpUnlocker.Leave(ref __state)`。有进入条件的，在 `Prefix` 里先判断，条件为真才调用 `Enter`。

| 类名 | `TargetMethod()` | Prefix 签名 | 进入条件 |
|---|---|---|---|
| `WaveOpInstallMove` | `typeof(InstallPlanManager)`, `"IsTowerSlotLockedByWave"`, `new[] { typeof(string) }` | `Prefix(ref bool __state)` | 无 |
| `WaveOpRemove` | `typeof(TowerDefensePlanBridge)`, `"OnQueryWaveOperationLocked"`（不给参数类型） | `Prefix(ref bool __state)` | 无 |
| `WaveOpRepairMenu` | `typeof(Furniture)`, `"ProcessSelect"`, `new[] { typeof(long), typeof(UnityEngine.Vector3), typeof(long), typeof(UnityEngine.Vector3), typeof(UnityEngine.Quaternion) }` | `Prefix(Furniture __instance, ref bool __state)` | `IsTowerSlot(__instance)` |
| `WaveOpRepairRecommend` | `typeof(Furniture)`, `"GetAvailableFurnitureFuncsForRecommend"`, `Type.EmptyTypes` | `Prefix(Furniture __instance, ref bool __state)` | `IsTowerSlot(__instance)` |

类型所在命名空间均为 `GameCore.HotUpdate.Battle.Logic`。

- [x] **Step 3: 构建**

运行构建命令。Expected：0 个错误。

---

### Task 3: 机器人侧作用域

**Files:**
- Modify: `SurvivalLog.UnlockHub/WaveOpUnlocker.cs`

**Interfaces:**
- Consumes: Task 1 的 `Enter` / `Leave`

- [x] **Step 1: 加 4 个作用域补丁类**

写法与 Task 2 的无条件作用域相同（顶层 `internal static class`，`Prefix(ref bool __state)` / `Finalizer(ref bool __state)`）。

| 类名 | `TargetMethod()` |
|---|---|
| `WaveOpRobotWork` | `typeof(ACT_RobotHasWork)`, `"Run"`, `new[] { typeof(ThinkingBtArgs) }` |
| `WaveOpRobotRepairChore` | `typeof(ACT_RobotHasRepairChore)`, `"Run"`, `new[] { typeof(ThinkingBtArgs) }` |
| `WaveOpRobotEnqueueRepair` | `typeof(ACT_RobotEnqueueRepairChore)`, `"Run"`, `new[] { typeof(ThinkingBtArgs) }` |
| `WaveOpRobotRepairWake` | `typeof(RobotComponent)`, `"TickRepairWake"`, `new[] { typeof(BaseAgent), typeof(float) }` |

类型所在命名空间均为 `GameCore.HotUpdate.Battle.Logic`。

- [x] **Step 2: 构建**

运行构建命令。Expected：0 个错误。
确认 `WaveOpUnlocker.cs` 不超过 300 行，文件内共 9 个带 `[HarmonyPatch]` 的类。

---

### Task 4: 版本号、变更日志、面板清单

**Files:**
- Modify: `SurvivalLog.UnlockHub/SurvivalLog.UnlockHub.csproj`
- Modify: `SurvivalLog.UnlockHub/UnlockHubPlugin.cs`（`Version` 常量、`Load()` 末尾的 loaded 日志）
- Modify: `SurvivalLog.UnlockHub/CHANGELOG.md`
- Modify: `SurvivalLog.UnlockHub/modcenter.json`

- [x] **Step 1: 版本号**

csproj：`<Version>1.12.2</Version>` → `<Version>1.13.0</Version>`。
插件：`public const string Version = "1.12.2";` → `"1.13.0"`。

- [x] **Step 2: loaded 日志**

`Load()` 末尾 `Log.LogInfo("[UnlockHub] loaded：…")` 的字符串里，在"叠层 200 同步放开）"之后、"（表线纯内存编辑"之前插入：` + 尸潮期操作解锁（防御设施安装/移动/拆除/维修）`

- [x] **Step 3: CHANGELOG**

在文件头部的引用块之后、`## v1.12.2` 之前新增：

```markdown
## v1.13.0（2026-12-05）

- **尸潮期操作解锁**（`Defense:UnlockWaveOps`）：丧尸进攻期间防御设施也能安装、移动、拆除、维修（含派机器人修），机器人照常自动接单维修。会降低难度——设施可以边被打边修；尸潮期间不能外出探索等其余限制不变。
```

- [x] **Step 4: modcenter.json**

保持 `mcSpec`、`id`、`en`、`suite` 不动，改四处：

1. `summary`：在"；关闭即还原官方门槛"之前插入 ` + 尸潮期操作解锁（防御设施安装/移动/拆除/维修）`
2. `usage.intro`：在字符串末尾（最后的句号之后）追加 `尸潮期间也能给防御设施安装、移动、拆除、维修。`
3. `usage.sections`："怎么用"的 `bullets` 末尾加 `尸潮期操作解锁：丧尸进攻期间防御设施照样能装、能挪、能拆、能修（含机器人）；注意会降低难度`；"提示"的 `bullets` 末尾加 `尸潮期操作解锁不改外出探索等其余尸潮限制，关闭开关立即还原`
4. `groups` 末尾（"属性上限解锁"组之后）加一组：

```json
    {
      "title": "尸潮期操作",
      "order": 7,
      "items": [
        {
          "key": "Defense:UnlockWaveOps",
          "label": "尸潮期操作解锁（防御设施安装 / 移动 / 拆除 / 维修）",
          "badge": "now",
          "type": "bool",
          "def": true,
          "order": 10,
          "note": "会降低难度：设施可以边被打边修；尸潮期间不能外出探索等其余限制不变"
        }
      ]
    }
```

- [x] **Step 5: 校验清单文件**

在 `SurvivalLog.UnlockHub` 目录下：

```powershell
$b = [IO.File]::ReadAllBytes('modcenter.json'); '{0:X2} {1:X2} {2:X2}' -f $b[0],$b[1],$b[2]
Get-Content modcenter.json -Raw -Encoding UTF8 | ConvertFrom-Json | Select-Object -ExpandProperty groups | Select-Object title
```

Expected：第一行以 `7B` 开头（不是 `EF BB BF`）；分组列表最后一项为"尸潮期操作"。

- [x] **Step 6: 构建**

运行构建命令。Expected：0 个错误。
`Select-String -Path CHANGELOG.md -Pattern '^## v1.13.0\b'` 有且仅有一条匹配（`release.ps1` 的硬闸）。

---

### Task 5: 实机验收（作者执行）

**Files:** 无代码改动。

- [ ] **Step 1: 部署**

退出游戏后：

```powershell
copy E:\Game\Mod\survivallog-mods\UnlockHub\SurvivalLog.UnlockHub\bin\Release\SurvivalLog.UnlockHub.dll "E:\SteamLibrary\steamapps\common\Survival Log\BepInEx\plugins\"
```

启动游戏，打开 `E:\SteamLibrary\steamapps\common\Survival Log\BepInEx\LogOutput.log`。

Expected：没有任何含 `patch 挂载失败 WaveOp` 的行；出现 `UnlockHub 1.13.0` 的加载行和带"尸潮期操作解锁"的 loaded 日志。
出现 `WaveOpRemove` 挂载失败：记下来并继续，此时只有拆除保持锁定，不改用其他挂法。

- [ ] **Step 2: 玩家操作**（覆盖 Review Focus 2）

进入存档，在尸潮进攻期间依次做：安装一个防御设施、移动一个防御设施、拆除一个防御设施、手动维修、派机器人维修。

Expected：五项都成功；日志出现一次 `[WaveOpUnlock] 首次放行`；新装或移位的设施约 2 秒内被丧尸攻击。

- [ ] **Step 3: 机器人**（覆盖 Review Focus 5）

Expected：尸潮期间机器人自动接单维修；缺零件时提示正常。

- [ ] **Step 4: 面板**

主菜单「Mod 管理中心」→ 解锁中心详情页。

Expected：出现"尸潮期操作"分组与开关；日志有含 `SurvivalLog.UnlockHub.modcenter.json` 的清单命中行，无"清单缺失 / 解析失败"。

- [ ] **Step 5: 没有误伤**（覆盖 Review Focus 1、3）

在第 2、3 步反复操作十次以上之后，仍在尸潮中：

Expected：外出探索被拒并出官方提示；门上的探索按钮仍然置灰。

- [ ] **Step 6: 开关即时生效**（覆盖 Review Focus 4）

在面板里关闭"尸潮期操作解锁"，不重进游戏，重做第 2 步的五项操作。

Expected：全部被拒并出官方提示。再打开开关，恢复可用。

- [ ] **Step 7: 非尸潮回归**

在没有尸潮的时段重做第 2、3 步的操作。

Expected：与官方一致——安装、移动、拆除、维修照常可用，机器人照常维修；日志里没有 `WaveOpUnlock` 的异常行。

- [ ] **Step 8: 回报**

不通过的项目，把对应的日志行和复现步骤原样发给助手。全部通过后进入发版流程（README、ReleaseREADME、发版物料在那时同步）。
