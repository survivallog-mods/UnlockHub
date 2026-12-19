# 解锁中心 UnlockHub（Survival Log MOD）

> 作者 Night · 抖音 166660371 · 免费分享 · 不改存档 / 不改游戏文件
> 版本随套件统一管理；适配游戏版本以仓库兼容说明为准。
> v1.8.0 起由「角色专属解锁 RoleUnlock」更名而来（功能全保留，新增交易解锁；老玩家配置回到默认值，无损）。

## 一、这是干什么的

把游戏里各类官方限制逐项放开的通用解锁合集。现有七条线：**角色线**——原版不少内容锁角色（爬山虎种子只有女大学生能发现、花瓶配方只有大学生剧情送、部分生存规划只刷给对应角色），本 mod 把这些限制放开让任何角色都能玩到全套；**交易线**——无人机交易买完货后货架自动重新上架（恢复官方旧版行为，官方现行是买掉后要等第二天才补货）；**探索线**——地图上每天只能去一次的探索点（现为科技公司）放开为每天不限次；**重生线**——死亡后的"大重生"机会（官方每档只有少数几次，用完就真结局）放开为基本不限次；**属性线**——饱腹/心态/精力/生命四条属性的"上限值"官方封顶 500，放开到最高可堆 999（可在配置里改成 500~9999 之间任意值）；**尸潮期线**——丧尸进攻期间防御设施也能安装、移动、拆除、维修（含机器人）；**可选角色**——不做前置剧情，全部角色开局即可选。每项都可单独关掉还原。

## 二、功能清单

### 角色线（原 RoleUnlock 全量）

- 藤蔓全角色：任何角色收获作物时都可能发现爬山虎种子，能种藤蔓、安装到家具、获得藤蔓护盾（发现种子的防御等级门槛保留官方规则）
- 花种子全角色：任何角色收获作物时都可能发现花朵种子、能种花插瓶（原本也只有大学生会）
- 防御配方互通：燃烧瓶、电网这类防线道具配方全角色都有，不是白送（官方按角色分列：大学生、退伍军人各有专属列，燃烧瓶只在打工仔、仓库管理员用的通用列里；开启后四个角色都拿到全部防御配方。燃烧瓶三节要在「生存规划 → 家具规划」里花生存点逐节解锁，这一串对所有角色都能走）
- 生存规划互通：46 项功能类专属规划（种花、做菜、存粮、搬东西等）全角色可刷可买；家具规划里别的角色专属的强化节点（烈焰配方、广域爆燃等）同样谁都能买；已购规划不会清退；各角色的房屋扩建/家具位类规划绑定各自地图，不通融
- 花瓶配方等级化解锁：制作等级到 1 级全角色都能在工作台学会做花瓶（原本只有大学生的剧情会送）

### 交易线（v1.8.0 新增）

- 交易解锁：无人机交易每次买完，该交易点的货架下次打开时自动**重新上架全新货物、数量全满**（官方旧版"买完即补"行为；官方现行是每天只随机补一小部分，重复买同一种货要等第二天）。休闲模式的稀有货架不受影响（保持官方稀有度限制）

### 探索线（v1.9.0 新增）

- 探索解锁：地图上"每天只能前往一次"的探索点（当前是科技公司）改为每天不限次前往。官方的限制源就是一份"每日一次地图"清单，本功能清空该清单——官方未来往清单里加新地点也会一并放开。每次前往的消耗、暴露值等其余规则照旧

### 重生线（v1.11.0 新增）

- 重生解锁：死亡后的"大重生"机会改为基本不限次（官方每档只有少数几次，用完就真结局、只能结算或重开）。开启期间游戏照常记录"已重生次数"（官方行为，mod 不额外写存档）；关闭开关后，已经重生超过官方上限的档会回到无剩余机会。小重生（回退 1/5 天）、信念点价格、血上限惩罚等其余重生规则照旧

### 属性线（v1.12.0 新增）

- 属性上限解锁：饱腹、心态、精力、生命四条主界面属性的"上限值"官方封顶 500，改为最高可堆到 CapValue 设的值（500~9999 之间任意整数，默认 999）。只解除封顶不白送数值——上限能堆多高仍靠游戏内加上限的规划/天赋/食物；当前值随新上限可超过 500。隐藏属性"健康"与 NPC 属性保持官方规则不动。运行中关闭开关：表立即还原，已在场的角色要过图/重进存档后回到官方 500（改小 CapValue 同理，过图后压回新封顶）

### 尸潮期线（v1.13.0 新增）

- 尸潮期操作解锁：丧尸进攻期间防御设施也能安装、移动、拆除、手动维修、派机器人维修，机器人照常自动接单维修。只放开什么时候能操作，不动波次、刷怪、耐久、维修耗材；尸潮期外出探索等其余限制不变。会降低难度——设施可以边被打边修

### 可选角色（v1.14.0 新增）

- 可选角色全解锁：大学生、仓库管理员不用做前置剧情，开局就能直接选。只放开能不能选，不动角色各自的剧情与数值。只影响选人页：无尽模式的角色另算（剧情档到过第 20 天）；主菜单背景、NEW 标记与解锁提示读的是存档里的官方解锁记录，不随本功能变化。已开的存档在关掉开关后照常可玩

### 通用

- 全部功能都有开关，关=还原官方行为；不改任何概率与数值平衡（交易解锁只改补货时机，不伪造货架内容——重抽由游戏官方逻辑完成；重生解锁只把"机会上限"的读取结果改大，已用计数仍由游戏官方代码记录；属性上限解锁只放高"上限的封顶"，不凭空加数值）

## 三、安全与还原

- 不改游戏文件 / 删 dll 即还原
- 角色线与探索线全部改写在内存配置表上完成，改动后自动重写/还原，无需重启
- 交易线对存档的全部改动 = 删除一个游戏官方的货架快照键（合法存档状态，旧档本来就没有该键）；补货/重抽 100% 走游戏官方代码路径
- 探索线零存档写入（开启期间连"今日已去过"标记都不会写）
- 重生线零存档写入（只改"上限"的读取结果）；开启期间正常重生时游戏照常记"已用次数"，关闭后超上限的档回到官方无机会状态
- 属性线零存档写入（纯内存表编辑）；官方若自抬上限到高于 CapValue，本开关取大不降
- 已购/已学的规划与配方属于存档侧数据：关闭开关或卸载后这些保留不退，只影响之后的抽取与解锁

## 四、安装与卸载

**前置**：Steam 正版《生存日志》（AppID 4164790）+ BepInEx 6（IL2CPP）注入链。
- **Full 完整包（推荐新玩家）**：解压到游戏根目录（Steam 库 `steamapps\common\Survival Log`），自带 BepInEx 6（IL2CPP）基座，装完即用；
- **PluginOnly 纯插件包**：已装 BepInEx 6 的玩家，把 `SurvivalLog.UnlockHub.dll` 放进 `<游戏目录>\BepInEx\plugins\`。
- **从旧版 RoleUnlock 升级**：手动删掉旧的 `BepInEx\plugins\SurvivalLog.RoleUnlock.dll` 再放入新 dll（文件名已随更名变化）；旧配置文件 `com.local.survivallog.roleunlock.cfg` 留着无害，可删。

**卸载** = 删掉该 dll（Full 包玩家要彻底清基座：再删 `BepInEx\` 目录、`winhttp.dll`、`dotnet\` 目录；存档不受影响），游戏回到官方限制（已学到的规划/配方保留在存档里）。游戏更新后失效属正常，等套件适配新版即可；本 mod 不改任何游戏文件。

## 五、配置说明

配置文件：`BepInEx\config\com.local.survivallog.unlockhub.cfg`（改完自动重写或还原，无需重启）。用记事本可改。

| 节.键 | 默认 | 说明（人话） |
|---|---|---|
| General.Enabled | true | 总开关：false=全部改回游戏原样；下次启动完全不加载本插件。 |
| Vine.UnlockVine | true | 藤蔓全角色：任何角色收庄稼时都可能捡到爬山虎种子、能种藤蔓挡尸潮（原本只有大学生会）。false=改回游戏原样。 |
| Vine.UnlockFlowerSeeds | true | 花种子全角色：任何角色收庄稼时都可能捡到花朵种子、能种花插瓶（原本只有大学生会）。false=改回游戏原样。 |
| Defense.ShareDefenseRecipes | true | 防御配方互通：让所有角色都能拿到全部防线道具配方（燃烧瓶、电网这些）。官方是按角色分列的：大学生、退伍军人各有一列，燃烧瓶只在打工仔、仓库管理员用的通用列里；开启后四个角色都有全部防御配方。燃烧瓶配方要在「生存规划 → 家具规划」里花生存点一节一节解锁（劣质燃烧瓶→燃烧瓶→烈性燃烧瓶→烈焰配方/广域爆燃），开启后这一串配方对所有角色都能走（末端的烈焰配方/广域爆燃还要「生存规划全角色」也开着）。false=改回游戏原样。 |
| Plan.ClearPool | true | 生存规划全角色：每日规划商店里，别的角色的专属规划（种花、做菜、存粮、搬东西这些共 46 项）也会刷出来，谁都能买（已买的不退）；「生存规划 → 家具规划」里别的角色专属的强化节点（烈焰配方、广域爆燃这些）同样谁都能买，价格照旧。注意：各角色的房屋扩建类规划不会互通。false=改回游戏原样（只能刷到自己的）。 |
| Plan.VaseRecipe | true | 花瓶全角色：制作等级到 1 级，谁都能在工作台学会做花瓶（原本只有大学生的剧情会送）。false=改回游戏原样。 |
| Trade.UnlockTrade | true | 交易解锁：无人机交易每次买完，该交易点的货架下次打开时自动重新上架全新货物（官方旧版行为；官方现行是买掉后要等第二天才补货）。false=改回游戏原样。 |
| Explore.UnlockDailyOnce | true | 探索解锁：地图上每天只能去一次的探索点（当前是科技公司）改为每天想去几次去几次。false=改回游戏原样。 |
| Rebirth.UnlockChances | true | 重生解锁：死亡后的"大重生"机会改为基本不限次（官方每档只有少数几次，用完就真结局）。false=改回游戏原样。 |
| Attribute.UnlockCap | true | 属性上限解锁：饱腹、心态、精力、生命四条属性的"上限值"官方封顶 500，改为最高可堆到 CapValue 设的值（只解除封顶不白送数值）。false=改回游戏原样（已在场的角色要过图重进后生效）。 |
| Attribute.CapValue | 999 | 属性上限解锁的封顶值（500~9999）：四条属性的上限值最高能堆到多少。只在 UnlockCap 开启时生效；改小后已堆高的上限要过图重进后才会压回新封顶。 |
| Character.UnlockAll | true | 可选角色全解锁：不用做前置剧情，大学生、仓库管理员这些角色开局就能直接选（官方要先遇到或通关前一个角色才解锁）。只影响选人页能不能选，无尽模式的角色不在此列。false=改回游戏原样。 |
| Defense.UnlockWaveOps | true | 尸潮期操作解锁：丧尸进攻期间也能安装、移动、拆除、维修防御设施（含派机器人修），机器人照常自动接单维修。注意会降低难度——设施可以边被打边修；尸潮期间不能外出探索等其余限制不变。false=改回游戏原样。 |

## 六、English

**Unlock Hub** — Removes official restrictions: role-locked content (vine seeds, flower seeds, cross-role life plans, vase recipe) for every character, plus instant drone-trade shelf restock, unlimited daily-once map visits, near-unlimited major-rebirth chances after death, and attribute-max caps raised from 500 to a configurable 500–9999 (default 999).

**Features**
- Any character can discover vine (ivy) seeds when harvesting, plant vines and get the vine shield; the official defense-level gate for seed discovery is kept
- Any character can discover flower seeds and grow flowers for vases
- Defense recipes (Molotovs, electric nets, etc.) become unlockable for all characters at their normal defense levels (the current game version already unifies this officially; kept as a safety net)
- 46 function-type exclusive life plans can appear in the daily plan shop and be bought by any character; purchased plans are never removed; room-expansion / furniture-slot plans stay role-bound
- The vase recipe becomes learnable at crafting level 1 (originally only given by one character's story)
- **Trade Unlock (v1.8.0)**: after each drone-trade purchase the trading point's shelf restocks with fresh goods the next time you open it (the old official behavior; the current official build only partially restocks once per day). Casual-mode rare shelves are untouched
- **Explore Unlock (v1.9.0)**: map points limited to one visit per day (currently the Tech Company) can be visited as many times as you like each day; the underlying "daily-once" restricted-point list is cleared, so points added to it by future official updates are freed as well. Per-trip costs and exposure rules are unchanged
- **Rebirth Unlock (v1.11.0)**: the major-rebirth chance cap after death (officially only a few per save, exhausted = final game over) becomes effectively unlimited. The used-chance counter is still written by official game code as normal; after turning the switch off, saves that rebirthed past the official cap are back to zero chances. Minor rebirth (1/5-day rollback), faith prices and HP-max penalties are untouched
- **Attribute Cap Unlock (v1.12.0)**: the official hard cap of 500 on the four HUD attribute maximums (satiety, morale, stamina, vitality) is raised to a configurable target (CapValue, 500–9999, default 999). This only lifts the ceiling — you still need in-game plans/talents/food to stack the maximums up; current values can then follow past 500. The hidden "health" stat and NPC attributes keep official caps. Turning the switch off restores the table immediately (characters already in-scene revert on the next map entry; lowering CapValue applies the new cap the same way)
- **Wave-Op Unlock (v1.13.0)**: defense devices can be installed, moved, removed and repaired (robots included) while a zombie wave is attacking. Lowers difficulty — devices can be repaired as they take damage; the other wave-time restrictions (no going out to explore, etc.) stay
- **All Characters Unlocked (v1.14.0)**: the University Student and the Warehouse Manager are selectable from the start without doing story prerequisites. Only affects the character-select page; endless-mode characters, the main-menu background and the NEW badges follow the official save record
- Every feature has its own switch; off = vanilla behavior

**Requirements / Install / Uninstall**
Survival Log (Steam AppID 4164790) + BepInEx 6 IL2CPP. Install the Full package (bundled BepInEx 6 base — extract into the game root, `steamapps\common\Survival Log`) or the PluginOnly package (drop `SurvivalLog.UnlockHub.dll` into `BepInEx\plugins\` if BepInEx 6 is already installed). Upgrading from the old RoleUnlock build: delete the old `SurvivalLog.RoleUnlock.dll` first. Uninstall = delete the DLL; the game returns to vanilla restrictions (plans and recipes you already own stay in your save).

**Configuration**
Config file: `BepInEx\config\com.local.survivallog.unlockhub.cfg`. Eleven independent switches (vine, flower seeds, defense recipes, plan sharing, vase recipe, trade unlock, daily-once explore, rebirth chances, attribute cap, wave-op unlock, all characters unlocked) plus the attribute-cap value (500–9999) and a master switch; changes rewrite or restore automatically without a restart.

**Credits**
By Night (Douyin 166660371). Free for personal use. Do NOT re-upload or redistribute anywhere without permission.
