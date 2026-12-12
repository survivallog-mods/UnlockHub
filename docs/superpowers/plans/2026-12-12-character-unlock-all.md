# 可选角色全解锁（UnlockHub）实施计划

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 给 UnlockHub 加开关 `Character:UnlockAll`（默认开）：角色表里所有角色在选人页直接可选，不做前置剧情；同次把面板清单整体迁到 mcSpec 3，并补齐尸潮期功能欠下的设计文档与依赖登记。

**Architecture:** 纯表编辑——把 `Config_PlayerSelect` 每行的 `IsUnlocked` 置 true，原值取进程内首读快照，关开关按快照写回。新文件 `CharacterUnlocker.cs` 放一个静态类，由 `RoleTable.Apply` 在现有轮询里调用；不挂补丁、不写存档。

**Tech Stack:** BepInEx 6 IL2CPP + Il2CppInterop；net6.0；游戏 interop 程序集 `HotUpdate.dll`。

**Spec:** `docs/superpowers/specs/2026-12-12-character-unlock-all-design.md`；决策记录 `docs/adr/0002-table-edit-character-unlock.md`

## Global Constraints

- 游戏版本基线：build 27111138。事实以 spec 为准，本计划不重复取证。
- 版本号：**1.14.0**（作者指定，2026-12-12）。csproj `<Version>`、`UnlockHubPlugin.Version` 常量、CHANGELOG 节头三处一致。
- 作者规则：不创建 commit；新代码不写注释、不写测试。验证 = 构建门（Task 1–3）+ 作者实机门（Task 4）。
- 零新增 Harmony 补丁、零存档写入；沿用 `RoleTicker` 现有轮询，不新增定时器。
- 工作树里有未提交的尸潮期功能改动（v1.13.0 预览）：只改本计划列出的位置。尸潮期功能只补文档与依赖登记，不动 `WaveOpUnlocker.cs`、`UnlockHubPlugin` 的类头注释和任何带 `WaveOps` 的代码行。
- `CharacterUnlocker.cs` 不超过 300 行；`UnlockHubPlugin.cs` 只做 Task 1 列出的几处小改。
- `modcenter.json`：`mcSpec: 3`，UTF-8 无 BOM；不写 `id`、`en`、`suite`、`order`、`def` 和普通 `type`。
- 退伍军人上线后的三项核对（spec 第六节）不在本计划内，游戏更新后另做。
- 构建命令（套件自带 SDK，PATH 里没有 dotnet）：

```powershell
cd E:\Game\Mod\survivallog-mods\UnlockHub\SurvivalLog.UnlockHub
& "E:\Game\Mod\survivallog-mods\sdk\dotnet\dotnet.exe" build SurvivalLog.UnlockHub.csproj -c Release --nologo
```

通过标准：0 个错误，`bin\Release\SurvivalLog.UnlockHub.dll` 时间戳更新。

## Review Focus

没有自动化测试，以下五点最可能出事，全部由 Task 4 的实机门覆盖，不得跳过：

1. **关了开关不还原**——首读快照被自己的写入污染，关闭后角色仍可选。→ Task 4 第 4 步。
2. **配置表重载后改写丢失**——读档或切场景后官方表值回来，下一轮轮询要补写。→ Task 4 第 5 步。
3. **清单写错导致整页退化**——mcSpec 3 的 JSON 有任何解析问题，面板会忽略整份清单而不报错。→ Task 2 第 3 步、Task 4 第 6 步。
4. **和官方解锁记录并存**——已经官方解锁大学生的存档，开关开、关两种状态下都要正常。→ Task 4 第 4、7 步。
5. **表就绪前的窗口期**——主菜单刚出现就开选人页，应表现为官方状态且不报错，重开后解锁。→ Task 4 第 1、3 步。

---

### Task 1: 开关、表线与接线

**Files:**
- Create: `SurvivalLog.UnlockHub/CharacterUnlocker.cs`
- Modify: `SurvivalLog.UnlockHub/UnlockHubPlugin.cs`（字段声明区；`Load()` 里的 `Config.Bind` 段、`SettingChanged` 订阅段、loaded 日志；`RoleTable.Apply` 的签名与末尾；`RoleTicker.Update` 的调用与"生效"日志）

**Interfaces:**
- Produces:
  - `UnlockHubPlugin.UnlockCharacters`：`internal static ConfigEntry<bool>`
  - `CharacterUnlocker`（`internal static class`）的 `Apply(GameCore.HotUpdate.ConfigManager cm, bool enabled, bool verbose, bool listAll, List<string> lines)`：`internal static bool`，角色表未就绪时返回 false
  - `RoleTable.Apply` 增加参数 `bool unlockCharacters`，位置在 `bool unlockDailyOnce` 之后、`int attrCap` 之前

- [x] **Step 1: 绑定开关**

字段声明紧随 `Enabled` 之后：`internal static ConfigEntry<bool> UnlockCharacters;`

`Config.Bind` 紧随 `General.Enabled` 那一条之后：`UnlockCharacters = Config.Bind("Character", "UnlockAll", true, "<说明>");`

说明文字（逐字）：`可选角色全解锁：不用做前置剧情，大学生、仓库管理员这些角色开局就能直接选（官方要先遇到或通关前一个角色才解锁）。只影响选人页能不能选，无尽模式的角色不在此列。false=改回游戏原样。`

在 `SettingChanged` 订阅段加一行：`UnlockCharacters.SettingChanged += reload;`

- [x] **Step 2: 新建 `CharacterUnlocker.cs`**

`using System;`、`using System.Collections.Generic;`，命名空间 `SurvivalLog.UnlockHub`。类内一个原值表：`private static readonly Dictionary<int, bool> OrigUnlocked = new();`

`Apply` 的行为：

- 取 `cm._Config_PlayerSelect_Dict`；读取异常、为空或 `Count == 0` 时返回 false。
- 遍历整体包在 try/catch 里（同 `RoleTable.ApplyTalents`），异常不向外抛。
- 逐行读 `ID`、`Name_Local`（null 当空串）、`IsUnlocked`，任一读取异常就跳过该行。
- `OrigUnlocked` 里没有该 `ID` 时，把当前值记为原值。
- 目标值 `want = enabled || orig`。当前值不等于 `want`：写 `row.IsUnlocked = want` 并追加一条日志；否则在 `verbose || listAll` 时追加一条等值日志。
- 返回 true。

日志文字（逐字，布尔值小写）：

- 改写：`PlayerSelect {id} {name} IsUnlocked {cur} -> true（官方 {orig}）`
- 还原：`PlayerSelect {id} {name} IsUnlocked {cur} -> 还原官方 {orig}`
- 等值：`PlayerSelect {id} {name} IsUnlocked = {cur}（官方 {orig}）`

- [x] **Step 3: 接入 `RoleTable.Apply`**

签名按 Interfaces 加参数。在 `ApplyAttrCap` 那一行之后加：

`if (!CharacterUnlocker.Apply(cm, unlockCharacters, verbose, listAll, lines)) return null;`

- [x] **Step 4: 接入 `RoleTicker` 与日志**

`RoleTicker.Update` 调用 `RoleTable.Apply` 时，在 `unlockDailyOnce` 实参之后传入 `on && UnlockHubPlugin.UnlockCharacters.Value`。

"生效"日志：在 `。配置改动后自动重写/还原` 之前插入 `，可选角色全解锁={开|关}`，取值方式同该行的其他开关。

loaded 日志：在 `（表线纯内存编辑` 之前插入 ` + 可选角色全解锁（跳过剧情前置）`。

- [x] **Step 5: 构建**

运行 Global Constraints 的构建命令。Expected：0 个错误；`CharacterUnlocker.cs` 不超过 300 行且不含 `[HarmonyPatch]`。

---

### Task 2: 面板清单迁 mcSpec 3 并加入新开关

**Files:**
- Modify: `SurvivalLog.UnlockHub/modcenter.json`

**Interfaces:**
- Consumes: Task 1 的 `Character:UnlockAll` 键
- Produces: 内嵌清单为 mcSpec 3，共 8 组，"可选角色"组在第一项

- [x] **Step 1: 迁移字段**

保存为 UTF-8 无 BOM（带 BOM 面板会静默忽略整份清单）。

- `mcSpec` 改为 `3`。
- 删顶层 `id`、`en`、`suite`。
- 删所有分组与条目的 `order`。
- 删所有条目的 `def` 与 `type`（现有 `type` 全是普通的 `bool` / `int`）。
- `Attribute:CapValue` 条目删 `min`、`max`（范围由 cfg 的 `AcceptableValueRange` 提供），保留 `step: 1`。

分组与条目的数组顺序不变。迁移后"属性上限解锁"组两个条目为：

```json
        {
          "key": "Attribute:UnlockCap",
          "label": "属性上限解锁（饱腹/心态/精力/生命）",
          "badge": "reload",
          "note": "只解除封顶不白送数值；已在场角色过图重进后生效（新档即时）"
        },
        {
          "key": "Attribute:CapValue",
          "label": "属性封顶值",
          "badge": "reload",
          "step": 1,
          "note": "只在属性上限解锁开启时生效；改小后已堆高的上限要过图重进才压回"
        }
```

- [x] **Step 2: 加新组与说明文字**

`groups` 第一项（"藤蔓与花种子"之前）加：

```json
    {
      "title": "可选角色",
      "items": [
        {
          "key": "Character:UnlockAll",
          "label": "解锁全部可选角色（跳过剧情前置）",
          "badge": "now",
          "note": "只影响选人页能不能选；无尽模式角色不在此列，主菜单背景与解锁提示不变"
        }
      ]
    },
```

文字四处：

1. `summary`：在 `通用解锁合集：` 之后插入 `可选角色全解锁（跳过剧情前置）+ `
2. `usage.intro`：在 `官方限制逐项放开：` 之后插入 `可选角色不做前置剧情直接选、`
3. "怎么用"的 `bullets` 第一条加：`可选角色：大学生、仓库管理员不用做前置剧情，开局就能直接选`
4. "提示"的 `bullets` 末尾加：`可选角色只管选人页能不能选：无尽模式的角色另算（剧情档到过第 20 天），主菜单背景和解锁提示不会跟着变`

- [x] **Step 3: 校验清单**

在 `SurvivalLog.UnlockHub` 目录下：

```powershell
$p = 'E:\Game\Mod\survivallog-mods\UnlockHub\SurvivalLog.UnlockHub\modcenter.json'
$b = [IO.File]::ReadAllBytes($p); '{0:X2} {1:X2} {2:X2}' -f $b[0],$b[1],$b[2]
$m = Get-Content $p -Raw -Encoding UTF8 | ConvertFrom-Json
$m.mcSpec
($m.groups | ForEach-Object { $_.title }) -join ','
($m.PSObject.Properties.Name) -join ','
($m.groups | ForEach-Object { $_.items } | ForEach-Object { $_.PSObject.Properties.Name } | Sort-Object -Unique) -join ','
```

Expected，五行依次：

- 第一行以 `7B` 开头（不是 `EF BB BF`）
- `3`
- `可选角色,藤蔓与花种子,配方与规划,交易解锁,探索解锁,重生解锁,属性上限解锁,尸潮期操作`
- `mcSpec,display,summary,usage,groups`
- `badge,key,label,note,step`

- [x] **Step 4: 构建**

运行构建命令。Expected：0 个错误（清单随构建内嵌进 dll）。

---

### Task 3: 版本号、变更日志、设计文档、依赖登记（含尸潮期功能收尾）

**Files:**
- Modify: `SurvivalLog.UnlockHub/SurvivalLog.UnlockHub.csproj`
- Modify: `SurvivalLog.UnlockHub/UnlockHubPlugin.cs`（`Version` 常量）
- Modify: `SurvivalLog.UnlockHub/CHANGELOG.md`
- Modify: `SurvivalLog.UnlockHub/DESIGN.md`
- Modify: `E:\Game\Mod\survivallog-mods\suite\tools\gamekb\moddeps.json`（UnlockHub 的 `harmony` 与 `configFields`）

- [x] **Step 1: 版本号**

csproj `<Version>1.13.0</Version>` → `<Version>1.14.0</Version>`；`UnlockHubPlugin.Version` 常量 `"1.13.0"` → `"1.14.0"`。

- [x] **Step 2: CHANGELOG**

在文件头部引用块之后、`## v1.13.0` 之前新增一节（逐字）：

```markdown
## v1.14.0（2026-12-12，可选角色不做前置剧情，开局直接选）

- **新增**：可选角色全解锁——大学生、仓库管理员不用做前置剧情，开局就能直接选。只影响选人页，无尽模式角色不在此列；关闭开关即恢复官方锁定。
- **新增**：尸潮期操作解锁——丧尸进攻期间防御设施也能装、挪、拆、修，机器人照常接单维修。会降低难度；尸潮期间不能外出探索等其余限制不变。

### 升级注意
- Mod 管理中心低于 2.5.0 的玩家，解锁中心的详情页只剩启停开关，各项配置和使用说明都不显示（仍可手改配置文件）；更新管理中心后恢复。
```

- [x] **Step 3: DESIGN.md**

尸潮期功能（v1.13.0）补三处：

1. §1 功能：加一条 `**尸潮期操作解锁**（2026-12-04，v1.13.0）：丧尸进攻期间防御设施也能安装、移动、拆除、维修（含机器人）；调用作用域放行，零轮询。`
2. §4 配置表：`| Defense.UnlockWaveOps | true | 尸潮期操作解锁：丧尸进攻期间防御设施照样能装、能挪、能拆、能修（含机器人）；注意会降低难度 |`
3. 文末新增 `## 13. 尸潮期操作解锁——安装 / 移动 / 拆除 / 维修（2026-12-04，v1.13.0）`，内容取自 `docs/superpowers/specs/2026-12-04-defense-wave-op-unlock-design.md` 与 ADR-0001：行为；机制（总锁 `TowerWaveManager.IsWaveOperationLocked`、调用作用域放行、9 个挂载点一览）；配置（`Defense.UnlockWaveOps`，调用时读取，关闭立即生效）；已知限制；验证清单指向该 spec 第七节。全节不超过 35 行。

可选角色功能四处：

1. §1 功能：加一条 `**可选角色全解锁**（2026-12-12，v1.14.0）：跳过剧情前置，角色表里所有角色开局即可选；不写存档，关开关即还原。`
2. §4 配置表：`| Character.UnlockAll | true | 可选角色全解锁：大学生、仓库管理员不做前置剧情直接可选；无尽模式角色不在此列 |`
3. §8 迭代维护清单：加两条，分别写明——尸潮期：`WaveOpUnlocker.cs`、9 个 Harmony 挂载点已登记进 `moddeps.json`；可选角色：`CharacterUnlocker.cs`、依赖登记 `_Config_PlayerSelect_Dict`（`IsUnlocked` / `Name_Local`）、内嵌清单整体迁到 mcSpec 3。
4. 文末新增 `## 14. 可选角色全解锁——跳过剧情前置（2026-12-12，v1.14.0）`，写法对齐 §10，内容取自 spec：行为；机制（解锁状态在 `HistoryData.UnlockedPlayerSelectIds`；`Reducer_Web_SelectPeople.RA_Open` 0x2D08DF0 先读 `Config_PlayerSelect.IsUnlocked` 再查存档列表，ID 4 被硬编码跳过；`RA_StartGame` 0x2D0AAC0 只认页面 `isLocked`，下游与前端不二次校验）；实现（纯表编辑、首读快照、cfg 键）；已知边界（spec 第五节五条）；退伍军人上线后核对三项（spec 第六节）；验证清单（指向 spec 第七节）。全节不超过 30 行。

- [x] **Step 4: 依赖登记**

`moddeps.json` 的 UnlockHub `harmony` 末尾追加尸潮期的 9 个挂载点：

```json
      { "type": "GameCore.HotUpdate.Battle.Logic.TowerWaveManager", "method": "IsWaveOperationLocked", "params": 0 },
      { "type": "GameCore.HotUpdate.Battle.Logic.InstallPlanManager", "method": "IsTowerSlotLockedByWave", "params": 1 },
      { "type": "GameCore.HotUpdate.Battle.Logic.TowerDefensePlanBridge", "method": "OnQueryWaveOperationLocked", "params": 1 },
      { "type": "GameCore.HotUpdate.Battle.Logic.Furniture", "method": "ProcessSelect", "params": 5 },
      { "type": "GameCore.HotUpdate.Battle.Logic.Furniture", "method": "GetAvailableFurnitureFuncsForRecommend", "params": 0 },
      { "type": "GameCore.HotUpdate.Battle.Logic.ACT_RobotHasWork", "method": "Run", "params": 1 },
      { "type": "GameCore.HotUpdate.Battle.Logic.ACT_RobotHasRepairChore", "method": "Run", "params": 1 },
      { "type": "GameCore.HotUpdate.Battle.Logic.ACT_RobotEnqueueRepairChore", "method": "Run", "params": 1 },
      { "type": "GameCore.HotUpdate.Battle.Logic.RobotComponent", "method": "TickRepairWake", "params": 2 }
```

UnlockHub `configFields` 末尾追加：

```json
      {
        "accessor": "_Config_PlayerSelect_Dict",
        "rowType": "Config_PlayerSelect",
        "fields": [
          "IsUnlocked",
          "Name_Local"
        ]
      }
```

运行：

```powershell
node "E:/Game/Mod/survivallog-mods/suite/tools/gamekb/modcompat_check.js" "E:/Game/Mod/survivallog-mods/gamekb/2026-12-05_27111138"; $LASTEXITCODE
```

Expected：UnlockHub 段 9 个挂载点各一行 `[ok]`（带参数个数），`_Config_PlayerSelect_Dict ✓` 与 `Config_PlayerSelect.IsUnlocked`、`Config_PlayerSelect.Name_Local` 三行 `[ok]`；UnlockHub 段无 `[RED]`、无 `[WARN]`。其他 mod 的红灯只记录，不处理。

- [x] **Step 5: 构建与发版闸**

运行构建命令。Expected：0 个错误。

`Select-String -Path CHANGELOG.md -Pattern '^## v1.14.0\b'` 有且仅有一条匹配（`release.ps1` 的硬闸）。

---

### Task 4: 实机验收（作者执行）

**Files:** 无代码改动。

> 2026-12-12 执行记录：作者的存档历史里全部角色已官方解锁，第 2、4 步里的"锁定 / 解锁"在他机器上看不出差别，本节无法按原样执行。改由助手经调试通道做运行时验证。已取得：第 1 步（首跑三行迁移日志，其他表线照常生效）；第 4 步的表级等价证据（在面板上把真实开关拨关 → 三行 `true -> 还原官方 false`，拨开 → 三行 `false -> true`）；第 7 步（面板按 mcSpec 3 渲染 8 组，新组在首，滑条 500~9999、步进 1）；选人页冒烟（正常打开，打工仔 / 大学生 / 仓库管理员三个条目无锁定标记，无退伍军人）。未覆盖：第 2 步的开局进场景、第 3 步（无尽入口）、第 5 步（配置表重载，需进存档）、第 6 步（未单独比对存档文件）、第 9 步（已开的存档，独立审查后补的步骤，需开新档）。全程无 UnlockHub 异常，无全局 Error / Fatal。

- [ ] **Step 1: 部署并观察窗口期**（覆盖 Review Focus 5）

退出游戏后：

```powershell
copy E:\Game\Mod\survivallog-mods\UnlockHub\SurvivalLog.UnlockHub\bin\Release\SurvivalLog.UnlockHub.dll "E:\SteamLibrary\steamapps\common\Survival Log\BepInEx\plugins\"
```

启动游戏，主菜单一出现立刻点"新开局"。

Expected：不报错、不卡死；大学生、仓库管理员此时锁定或已解锁都算正常（取决于配置表是否就绪）。

- [ ] **Step 2: 首跑日志**

回主菜单，等约 30 秒，看 `E:\SteamLibrary\steamapps\common\Survival Log\BepInEx\RU_gate_trace.txt`（首轮全量输出）。

Expected：`PlayerSelect 2 大学生 IsUnlocked false -> true（官方 false）`、`PlayerSelect 3 仓库管理员 …`、`PlayerSelect 4 退伍军人 …` 三行；打工仔只有等值行；"生效"行含 `可选角色全解锁=开`；`LogOutput.log` 的 loaded 行含 `可选角色全解锁`。

- [ ] **Step 3: 选人页与开局**

开新局。

Expected：大学生、仓库管理员可选（无胶带锁、无解锁提示文案），分别能开局进入各自场景；退伍军人不在列表。进一个存档再回主菜单，重开选人页仍解锁。

- [ ] **Step 4: 开关还原**（覆盖 Review Focus 1、4）

在面板里关闭"解锁全部可选角色"，不重进游戏，重开选人页。

Expected：两角色恢复锁定并显示官方解锁提示；`LogOutput.log` 出现 ID 2、3、4 的三行 `还原官方`。若这份存档历史已官方解锁过大学生，大学生仍可选（官方记录不受影响）。

再打开开关：恢复可选，日志重新出现三行改写。关总开关 `General.Enabled` 同样还原，打开后恢复。

- [ ] **Step 5: 配置表重载**（覆盖 Review Focus 2）

进入大学生存档，读一次档或过一次图，回主菜单开选人页。

Expected：约 5 秒内恢复解锁；日志无异常行。

- [ ] **Step 6: 面板**（覆盖 Review Focus 3）

主菜单「Mod 管理中心」→ 解锁中心详情页。

Expected：是定制页；"可选角色"组排最前，开关可切换且立即生效；其余 7 组顺序不变；"属性封顶值"滑条范围 500~9999、步进 1。日志有 `清单(tp) com.local.survivallog.unlockhub: 命中资源 'SurvivalLog.UnlockHub.modcenter.json'` 且以 `mcSpec 3 定制页生效（8 组）` 结尾；无"mcSpec 不识别""清单缺失""解析失败"。

- [ ] **Step 7: 无尽模式不受影响**

从无尽模式入口打开选人页。

Expected：没有到过第 20 天剧情档的角色仍按官方条件锁定。

- [ ] **Step 8: 存档无写入**

只切换开关与总开关、不进存档，对比前后存档目录 `C:\Users\<user>\AppData\LocalLow\LLS\SLGame\Saves\` 内各文件的修改时间。

Expected：全部不变。

- [ ] **Step 9: 已开的存档不受影响**

用大学生开一个档并玩一小段。关闭"解锁全部可选角色"，再关总开关 `General.Enabled`。

Expected：读该档、过一次图、存一次档都正常；重新打开开关同样正常。（依据：续玩与读档路径不读解锁状态，见 spec 3.3。）

- [ ] **Step 10: 回报**

不通过的项目，把对应的日志行和复现步骤原样发给助手。全部通过后进入发版流程（README、ReleaseREADME、发版物料在那时同步）。
