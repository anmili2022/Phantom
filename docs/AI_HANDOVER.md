# 肝武助手 — 项目交接文档

> 更新日期：2026-08-02 | 版本：0.1.12.0 | Git: `main`
> 远程仓库：https://github.com/anmili2022/Phantom
> 协作约定见根目录 `AGENTS.md`；新增联动活动按 `docs/add-collab-event.md` 步骤执行。

---

## 一、项目概况

肝武助手是一个 Dalamud（卫月）API 15 插件，用于在《最终幻想 XIV》中追踪幻武、旧肝武、曼武、生产采集特殊工具、绝武和当前联动收藏（妖表/FF15）。参考代码库 `Chronicler`（新月岛史官）的结构和 IPC 调用方式。

### 技术栈

| 项目 | 值 |
|------|-----|
| 框架 | `.NET 8` |
| Dalamud API | `15` |
| SDK | `Dalamud.NET.Sdk/15.0.0` |
| 语言 | `C# 12` (latest) |
| 导航 | `vnavmesh` IPC + `Lifestream` IPC |
| 构建命令 | `dotnet build` |
| 输出目录 | `output/Phantom.dll` |
| 图标 | `images/icon.png` → 构建时复制到 `output/icon.png` |

### 当前已实现

- 阶段页展示、材料与进度手填、一次性流程勾选。
- 秘影目标列表、坐标展示、导航按钮、悬浮追踪窗。
- 聊天事件自动标记：击杀小怪、讨伐任务组、探索记忆组、金牌 FATE。
- 总览页：汇总职业收藏、绝武收藏、联动奖励、各系列完成度和雇员缓存覆盖；“刷新扫描”同步全部系列。
- 武器进度页：按职业/角色同步并展示已持有阶段，支持按职能分组和武器图标。
- 曼德维尔武器四阶段资料页：任务链和材料支持手动勾选/录入。
- 古武、魂武、优武、义武、天钢工具、莫雯工具、宇宙工具、绝本武器资料页：复用阶段页签、任务勾选、材料手动进度和职业持有同步。
- 绝武覆盖绝巴哈、绝神兵、绝亚、绝龙诗、绝欧米茄、绝伊甸和绝妖星；每个绝本有独立页签，并提供七阶段总进度。
- 雇员武器通过 `ItemFinderModule.RetainerInventories` 客户端缓存扫描。
- 前往幻境村的独立导航入口。
- 古武阶段页提供职业选择，材料进度和一次性任务按“角色 + 职业”独立保存，不再写入通用 `Progress` / `CompletedTasks`。
- 古武魂晶阶段已增加 12 个地区 FATE 手动完成表；黄道十二文书阶段已增加 9 本文书的按职业完成状态和当前文书选择。
- 文书目标的怪物、FATE 和理符行增加“传送到地图”按钮；按钮只传送到目标地图，不使用不确定坐标导航。副本行不显示地图传送按钮。
- 每本文书显示指定敌人/副本/FATE/理符四类完成数和总进度；完成全部 19 个目标时自动加入当前职业的 `CompletedBooks`。
- 选中文书的匹配 FATE 会合并到现有危命助手列表，并在名称后追加 `【文书名】`；该标记不改变原危命助手的全局进度。

### 目录结构

```
E:\git\Phantom\
├── Phantom.csproj          # 项目文件（Dalamud.NET.Sdk）
├── Phantom.json            # 卫月插件清单（含IconUrl）
├── repo.json               # 仓库发布清单
├── .gitignore
├── packages.lock.json
├── images/
│   └── icon.png            # 插件图标
├── Plugin/
│   └── PhantomPlugin.cs    # 插件入口
├── Infrastructure/
│   └── DalamudApi.cs       # Dalamud 服务单例
├── Configuration/
│   └── PluginConfiguration.cs  # 配置持久化
├── Features/
│   ├── Navigation/
│   │   └── VnavService.cs  # 导航 IPC 服务
│   └── PhantomWeapons/
│       ├── PhantomWeaponGuide.cs  # 武器阶段静态资料
│       ├── SecretKillTracker.cs   # 聊天击杀自动标记
│       └── FateTracker.cs         # 金牌 FATE 自动检测
│   └── Manderville/
│       └── MandervilleWeaponGuide.cs # 曼德维尔武器四阶段资料
│   └── RelicWeapons/
│       └── RelicWeaponGuide.cs # 旧肝武、工具、绝本资料
│   └── BIS/
│       └── BISShareDecoder.cs  # ffxiv-gearing 分享链接本地解码
├── UI/
│   └── PluginUI.cs         # 主窗口、总览、各系列进度、悬浮窗和设置页
├── docs/
│   ├── design.md           # 设计文档（原始）
│   ├── overview-ui-preview.html # 总览 HTML 原型
│   ├── usage.html          # 使用说明 HTML
│   └── AI_HANDOVER.md      # 本文件
└── output/                 # 构建产物（gitignored）
```

---

## 二、核心数据模型

### 记录类型（均在 `PhantomWeaponGuide.cs`）

```csharp
PhantomWeaponStage  // 武器阶段
├── Key             // 唯一标识 (penumbra/umbra/darkness/eclipse/secret)
├── Name            // 显示名
├── ItemLevel       // 物品等级
├── Quest           // 任务名
├── Summary         // 概览文本
├── Requirements[]  // 可输入进度的材料项
├── Tasks[]         // 一次性流程项
├── RepeatableRewards[]  // 可重复来源表
└── Notes[]         // 补充说明

PhantomWeaponTarget  // 秘影目标
├── Key             // 唯一标识
├── Zone            // 地图名
├── Name            // 目标名
├── TerritoryType   // 地图 ID
├── MapX / MapY     // 地图显示坐标
```

### 配置持久化（`PluginConfiguration.cs`）

```csharp
- Enabled                   // 全局开关
- UseFlightNavigation       // 飞行导航
- ShowFloatingObjectiveWindow  // 悬浮窗显示
- ShowAvailableFatesInFloatingWindow // 悬浮窗显示当前可参与 FATE
- AutoMarkSecretKills       // 自动标记击杀
- FloatingSecretTerritoryType // 悬浮窗当前地图
- FloatingManualMode        // 悬浮窗手动模式
- SelectedStageIndex        // 选中 Tab
- SelectedMandervilleStageIndex // 曼德维尔选中阶段
- Progress                  // Dictionary<string, int> 进度
- CompletedTasks            // HashSet<string> 一次性任务完成
- SelectedRelicStageIndexes // 各资料系列当前阶段
- WeaponProgressItemsByCharacter // 按角色保存各系列同步到的 Item RowId
- WeaponProgressSyncTimes   // 按角色保存最近同步时间
- YokaiOwnedRewardKeysByCharacter // 按角色保存妖表奖励
- FfxvOwnedRewardKeysByCharacter // 按角色保存 FF15 联动奖励
- FfxvSyncTimesByCharacter    // 按角色保存 FF15 最近同步时间
- SelectedCollabTabKey        // 当前联动栏目选中页签（yokai/ff15）
- HideOwnedFfxvRewards        // FF15 页是否隐藏已获得
- ZodiacProgressByCharacter // 按角色、职业保存古武制作进度
- SelectedZodiacJobKey      // 当前选择的古武职业
- FateAssistantEnabled      // 古武 FATE 助手开关（基础字段已添加，助手尚未接入）
```

### 古武独立进度（2026-08-24）

- `Features/RelicWeapons/ZodiacProgressModels.cs` 定义角色、职业、文书和各类目标模型。
- `Features/RelicWeapons/ZodiacGuide.cs` 保存 12 个魂晶地区和 9 本黄道文书的静态目标数据。
- `ZodiacCharacterProgress.Jobs[jobKey]` 保存各职业的 `ZodiacJobProgress`。
- `RequirementProgress` 保存阶段材料/数值进度；`CompletedObjectives` 保存阶段一次性任务和后续目标勾选。
- UI 使用当前角色 ContentId 作为首选键，未取得 ContentId 时回退到“角色名@服务器”。未登录时不创建进度容器。
- 古武阶段材料、任务和本文书目标均已接入按角色/职业独立存储；FATE 列表标记和指定怪物自动追踪已接入，FATE 自动完成识别仍待实现。
- 新增 `ZodiacMonsterTracker`：当前角色、当前古武职业和当前文书匹配时，根据聊天中的击败文本累计指定怪物击杀次数，达到 3 次后自动勾选；无法可靠识别的情况仍可手动勾选。
- 本我阶段新增 12 个独立光阶段勾选，并将总数写入当前职业的 `RequirementProgress["zodiac-zeta-mahatma"]`。
- 古武八个阶段的复制品 `Item.RowId` 已补入 `weapon-item-ids.txt`（`半成品（复制品）` 除外），同步当前角色后持有复制品即可点亮对应阶段，不再只识别本我复制品。
- 悬浮窗新增古武监控卡片，可下拉选择职业和古武阶段，并显示对应阶段进度；设置页可单独关闭古武监控。
- “监控古武”开关位于古武页面两个 Wiki 按钮右侧；与“监控幻武”独立，两个开关同时开启时悬浮窗依次显示两张监控卡片。
- 古武悬浮监控卡片显示当前阶段的“下一步”目标，并根据魂晶、魂灵和普通材料阶段使用不同目标来源。
- “下一步”目标支持前往：魂晶前往地图，敌人/FATE/理符前往坐标，副本和无坐标材料保持文字提示。
- 古武和幻武悬浮监控标题均可点击折叠/展开；古武监控第一行提供“停止导航”按钮，与幻武监控行为一致。
- 悬浮窗新增优武、义武监控卡片（`DrawFloatingMaterialsMonitor` 通用实现）：下拉可选择阶段或“总进度”。选阶段显示该阶段材料 `当前/需求`；选“总进度”显示全部材料，每张卡按各自阶段计算需求。卡片可折叠，内容子窗口使用 `ImGuiWindowFlags.NoScrollbar`（不追求精确高度，避免滚动条）。开关入口有三处：设置页“优武监控/义武监控”、悬浮窗右键菜单、对应系列页 Wiki 按钮右侧的勾选框。配置项为 `ShowEurekaMonitorInFloatingWindow`/`FloatingEurekaStageKey`、`ShowResistanceMonitorInFloatingWindow`/`FloatingResistanceStageKey`（阶段键可存 `__all` 表示总进度）。
- 优武、义武的阶段页签下方也会显示该阶段材料面板（`DrawPityItems(seriesKey, stageKey)`）；“武器进度”总页仍显示全量材料面板。
- 悬浮窗最小尺寸放宽到 `200x140`（原 `340x180`），可拉得更窄。
- UI 经验：固定宽度 `Selectable`、固定卡片高度和无条件 `SameLine` 在不同字体、缩放比例或窗口宽度下可能出现文字超过点击区域，或被同一行控件覆盖，导致文字看得到但无法点击。后续标题交互必须使用按 `ImGui.CalcTextSize` 动态计算宽度的 `Button`，侧栏和悬浮窗按当前字体高度计算行高，并检查右侧控件占用空间。
- `ZodiacGuide.AtmaTerritories` 已录入 12 个魂晶地区：中拉诺西亚、拉诺西亚低地、西拉诺西亚、拉诺西亚高地、拉诺西亚外地、黑衣森林中央/东部/北部林区、西萨纳兰、中萨纳兰、东萨纳兰、南萨纳兰。
- `ZodiacGuide.AnimusBooks` 已录入 9 本文书：火天/水天/风天第一、第二卷，以及火狱、水狱、土天第一卷；每本包含 10 个指定敌人、3 个副本、3 个 FATE 和 3 个理符目标。
- 目标中部分坐标来自 Wiki 的路线或范围描述，当前用于展示和手动勾选，不作为未经确认的单点导航坐标。
- Wiki 核对资料已确认每本文书包含 10 个指定敌人、3 个副本、3 个 FATE 和 3 个理符；部分坐标是路线或范围描述，不能直接当作单点导航坐标。
- 最近验证：`dotnet build` 成功，0 错误；本机 Dalamud 引用目录缺少部分显式 DLL，保留 20 条既有解析警告。
- 4K/150% 缩放修复已接入：主窗口最小尺寸 720×480，侧栏动态宽度和行高，悬浮窗默认 400×420、最小 340×180，卡片高度按字体行高估算，右侧按钮空间不足时换行。
- 设置页同步工具调试按钮已改为按可用宽度自动换行，避免 4K/150% 或窄窗口下按钮文字横向遮挡。
- 侧栏图标和文字间距已改为基于图标实际宽度计算，不再使用固定 `30f` 文字起点。
- `传送到地图` 已改为仅调用 Lifestream，不再把大水晶登记为后续导航终点；明确坐标导航仍保留传送后继续移动。
- 设置页新增“导航时设置 Flag”，默认开启；古武、幻武和 FATE 等所有经 `VnavService` 发起的明确坐标导航会同步设置游戏地图 Flag。
- 拉诺西亚外地文书怪物使用实测武伽玛罗矿山洞口世界坐标 `(75.81, 52.79, -540.95)` 导航，并提供刷新点 Flag；游戏一次只能保留一个 Flag。
- 水天文书第一卷的朗咒巨人使用三个实测世界坐标，避免库尔札斯中央高地地图坐标因高低层吸附到错误网格。
- 水狱文书第一卷的 FATE“青磷大路”已实测核对：在北萨纳兰与慎重的商人 `(21.8, 29.4)` 对话触发，导航使用该触发点。
- 文书理符已区分佣兵理符和军队理符，并显示黑涡团、双蛇党或恒辉队标识。
- 新增 `AutoDutyService`，通过 `AutoDuty.ContentHasPath` 和 `AutoDuty.Run` IPC 为古武及幻武副本目标提供单次 `AD执行`。
- 东拉诺西亚导航统一优先传送葡萄酒港；真实目标坐标和 Flag 不变。
- 土天文书第一卷 FATE“试掘地强攻”已核对为拉诺西亚外地 `(23.8, 16.4)`，与黑涡团二等漩兵对话触发。
- 新增 `FateNotificationService` 通用 FATE 关注：手动关注跨地图持久化，当前黄道文书可作为自动关注来源；多个目标独立计数，默认每 15 秒提醒一次、同一轮 3 次，FATE 消失后重置。
- FATE 提醒通过 `/echo ... <se.N>` 播放游戏音效，并可选用 `EdgeTTS.Speak` IPC 语音播报；未安装 EdgeTTS.Dalamud 时设置弹窗提供插件仓库地址。
- 危命助手可从客户端全部静态 FATE 目录搜索并提前关注；同名 RowId 合并显示，已关注置顶，文书目标追加短标记并可置顶。悬浮窗不显示关注按钮。
- 水天文书第一卷理符“焚书任务：回收禁书«黑暗羽翼的怪物»”接取 NPC 已按 Wiki 修正为瓦力诺，库尔札斯中央高地 `(12.6, 16.7)`。
- 理符“歼敌指令：冰霜龙鸟”接取和交付 NPC 已按实测修正为洛蒂耶（双蛇党牙士长），库尔札斯中央高地 `(11.9, 16.8)`。
- `ZodiacMonsterTracker` 优先读取聊天事件的 `Message.TextValue`，并解析黄道文书系统提示中的 `目标名 当前数/总数` 直接同步进度；例如“讨伐合成矿妖虫 3/3”会直接完成目标。无法解析数字时才按旧战斗文本递增 1。
- 黄道武器 iLvl 125 阶段已录入四条材料任务的 16 个指定副本；每行支持独立完成勾选和 `AD执行`，`zodiac-zodiac-quests` 由四个副本分组完成状态自动计算。
- 新增 `DutyCompletionTracker`：按已确认的 `TerritoryType.RowId` 统一监听 `IDutyState.DutyCompleted`，自动标记古武黄道文书 27 个副本、黄道武器四任务 16 个副本和幻武秘影 35 个副本；古武使用 UI 当前选择职业，幻武使用全局完成集，只在游戏成功完成副本时标记。
- 古武悬浮窗的“黄道”阶段同时展示四任务各自 `x/4`，并为每个未完成组提供下一个副本的 `AD执行`。
- 狩猎助手保存车头最新 Flag；战斗中收到新点会停止旧导航并覆盖队列，脱战后只执行最后一点。悬浮窗提供“前往最新 Flag”；跨地图传送失败时禁止使用异地图坐标在当前地图继续寻路。
- 武器成就兜底改为固定 `Achievement.RowId`：新增嵌入资源 `Phantom.WeaponAchievementIds`（`Features/Achievements/weapon-achievement-ids.txt`，465 条，格式 `系列|职业|阶段序号|Achievement.RowId|成就名`），`AchievementWeaponHistory` 不再在运行时按本地化成就名匹配，英文客户端同样能判定历史阶段。`docs/成就.csv` 仅保留为人工参考与 DEBUG「导出成就 ID」工具的数据源。
- 曼武、雅武、幻武、绝武，以及古武、魂武、优武、义武的进度页底部增加“材料数量”卡片，使用固定 Item RowId 汇总；数量来源为当前已加载背包、鞍囊、雇员库存，以及 `ItemFinderModule.RetainerInventories` 雇员缓存（`ItemIds[i]` 配 `ItemCount[i]`）。曼武/幻武按每把 3 个、绝武按实际开放职业数、雅武按三种兑换比例、古武/魂武/优武/义武按 `(总职业 - 该阶段累计完成) × 每把数量` 计算需求。卡片悬停 tooltip 显示来源（可用 `PityItem.SourceOverride` 覆盖，否则按名字查 `RelicWeaponGuide.Series[].Stages[].Requirements[].Source`），右键打开灰机 wiki 物品页（可用 `PityItem.WikiTitle` 覆盖页名）。材料数量汇总时，会用 `RetainerManager.GetActiveRetainer()` 的 `RetainerId` 识别当前雇员，对其按物品取实时库存与 ItemFinder 缓存数量的较大值，避免雇员身上的材料被双倍统计，也不会因雇员页面未全部加载而少算。十二魂晶的 `SourceOverride` 地区按灰机 Wiki「黄道武器」页“魂晶掉落地点”表校正，与 `ZodiacGuide.AtmaTerritories` 保持一致；古武系列页提供“打开上古武器Wiki”和“打开黄道武器Wiki”两个按钮（后者由 `RelicWeaponSeries.SecondarySourceUrl` 提供）。
- 绝武各单独页签底部也显示对应绝本图腾；总进度页显示全部七种图腾。
- 左侧“当前联动”下方新增正式栏目“BIS联动”（图标 `FontAwesomeIcon.Table`），原 `/肝武 隐藏栏目` 入口已移除。
- BIS 栏目含“装备列表、装备套装、设置、检索”四个页签；装备列表按部位顺序显示位置表格，装备套装按固定部位顺序展示。
- 新增 `Features/BIS/BISShareDecoder.cs`：本地解析 ffxiv-gearing 分享链接，Base62 + BigInteger 混合进制，仅支持版本 6 及以上。
- BIS 装备套装保存名称、职业、来源分享链接和部位映射；可选同时生成同名装备列表。
- 装备列表中装备名支持左键打开 Wiki、右键菜单“打开 Wiki / 检索 / 复制道具名 / 删除”；装备位置表列宽由 ImGui 自动保存。
- BIS 设置页支持按物品 ID 和按物品名称两种批量添加，名称按客户端 `Item` 表精确匹配；右键“删除”会从当前列表移除并清理全局物品项。
- 旧版分享链接（版本 5 及以下）拒绝导入并提示在配装器重新生成（编辑-分享-复制）；`EquipSlotCategory` 字段为 `sbyte`，判定用 `> 0`。
- 装备位置同步按方案 3 区分雇员结果：按 ID 对上显示“找到（雇员名）”，仅命中缓存显示“找到（雇员缓存）”，其余显示“—”。
- 未决项：游戏原生 `/isearch` 无法通过 `ICommandManager.ProcessCommand` 触发，公开 API 也没有执行入口；已搁置，待定方案为引入 `ECommons` 依赖或改用宏系统。
- 当前联动栏目改造（2026-10-11）：侧栏入口从“妖表联动”改名为“当前联动”（内部 key 仍为 `yokai`，去掉数量角标）；栏目内为“妖表”“FF15联动”两个页签（`ImGui.BeginTabBar`），各页签顶部显示活动起止日期横幅；首次打开默认选中活动期内联动（当前 FF15），用户切换持久化到 `SelectedCollabTabKey`。
- 新建 `Features/Collabs/FfxvCollabGuide.cs`：FF15“献给英雄的夜曲”四期数据，13 条奖励全部按 `Item.RowId` 匹配（时装4件/坐骑/发型/幻卡/6张乐谱，ID 见 `docs/design.md`），含 3 个 NPC 坐标（导航按钮）和活动日期。
- `YokaiProgressService` 新增 `ScanRewardsByIds()`：复用背包/兵装库/收藏柜/投影台缓存扫描；坐骑走 `ItemAction==1322` + `Mount.Singular` 名称回查双重判定；其余走持有或 `UnlockState.IsItemUnlocked`。
- 妖表页签新增 2 个 NPC 导航按钮（手头拮据的年轻人/小野日）；奖励卡片右键统一打开灰机 Wiki 物品页（武器不再复制提示文本）。FF15 页签底部提供 DEBUG 物品 ID 查询（按名称查 `Item.RowId` 并复制）。
- 未实机验证：FF15 坐骑/幻卡/乐谱解锁位判定是否完整覆盖；如漏报请反馈后按 DEBUG ID 扩充特殊判定。
- FF15 成就接入（2026-10-11）：`FfxvCollabGuide.Achievements` 定义成就（当前“战友（称号：王者之剑）”，`AchievementId = 2241`），`YokaiProgressService.IsCollabAchievementUnlocked()` 按 `Achievement.RowId` + `UnlockState.IsAchievementComplete` 判定；FF15 页底部新增“成就”区域卡片，并新增 DEBUG 成就 ID 查询（按名称查 `Achievement.RowId`）。
- 糖豆人联动（2026-10-11）：新建 `Features/Collabs/FallGuysCollabGuide.cs`（活动日期 2026-10-07~10-27、3 个 NPC、23 条奖励全部按 `Item.RowId`、成就“勇夺桂冠”`3407`）；当前联动栏目新增“糖豆人”页签；配置新增 `FallGuysOwnedRewardKeysByCharacter`/`FallGuysSyncTimesByCharacter`/`HideOwnedFallGuysRewards`。
- 联动泛型化（2026-10-11）：FF15 与糖豆人页签共用 `DrawIdBasedCollabContent()` 与 `DrawCollabAchievements()`；新增 `AutoHideExpiredCollabs`（默认开）控制是否隐藏已过期联动页签。
- 莫古莫古大收集（2026-10-11）：新建 `Features/Collabs/MogMogCollabGuide.cs`（天文的行路 第1阶段，2026-09-09~10-19，旅行莫古力 ×3，奖励按 `Item.RowId`：呜噜怪角笛 `50440`、豆柴围巾 `24615`，无成就）；当前联动栏目新增“莫古莫古大收集”页签；配置新增 `MogMogOwnedRewardKeysByCharacter`/`MogMogSyncTimesByCharacter`/`HideOwnedMogMogRewards`。
- 莫古莫古扩展（2026-10-11）：`MogMogCollabGuide` 增加 `RareItems`（25 项往期稀有兑换物品，含 `Item.RowId`、所属活动与地区标记 `MogMogRegion`）与 `GuidePhases`（第1/2阶段指南书内容）；`YokaiProgressService.ScanRareItemsByIds()` 逐项判定持有（坐骑按 `MountName` 回查）；UI 新增两个折叠栏“莫古莫古指南书内容”“稀有兑换内容一览（5.x/6.x/7.x）”，后者带“国服（默认开）/国际服（默认关）”地区过滤开关。
- 糖豆人调整（2026-10-11）：移除家具类统计（原 6 件家具），奖励 22→16 条；成就补齐“勇夺桂冠”四档 `3404/3405/3406/3407`。
- DEBUG 查询合并（2026-10-11）：原“物品ID查询”“成就ID查询”合并为单个 `DrawCollabDebugSearch()`，同时查 `Item`（按 `ItemUICategory` 自动分类）与 `Achievement`，结果按类型分组，复制格式为 `类型 名称 ID`。该查询已从当前联动页签移到「设置」页「同步」区域。
- 古武理符 NPC 校正（2026-10-11）：用一次性按钮「收集古武理符NPC」导出 9 本黄道文书 27 条理符的 `Leve.RowId` 与接取 NPC 核对；`ZodiacGuide.LeveIdsByName` 固化 23 条（去重后）理符名→Leve ID 映射，`ZodiacLeveObjective` 新增 `LeveId` 字段；修正「索敌指令：潜伏在库尔札斯的通缉犯」NPC 为洛蒂耶（洛蒂耶白名单补「通缉犯」）。坐标沿用现有手工值，不做换算。
- 设置页「同步」调试按钮精简：当前保留「收集古武理符NPC」「导出低保Item.RowId」「导出优武强化ID」「读取当前坐标」「解析地图参数」「打开 Wiki」；「导出道具检索」「读取道具检索」「查询材料数量」「导出以太水晶」「导出投影台缓存」的按钮已移除（相关方法已删除或暂留）。仍缺的固定 Item.RowId 候选：`叁型魔晶石`、`亚历山大石`、`黄道十二文书`、`发光水晶`、`魔法橡胶`、`快速硬化碳化油`、`高效古代附魔剂`（古武/魂武材料，等有人反馈再补；`文理技能图鉴` 非物品）。
- 幻影台同步（2026-10-11）：新增 `AddGlamourDresserItemIds()` 读取 `MirageManager.Instance().PrismBoxItemIds`（`PrismBoxLoaded` 为真时），并接入 `GetOwnedWeaponItemIds`（武器/改后同步）、`GetItemStorageLocations`（BIS/装备位置，标记为“幻影台”）与 `YokaiProgressService.GetCachedStorageItemIds`（联动奖励）。解决已存入幻影台（含套装幻影化）的装备无法同步的问题，无需 `/道具检索`。
- 套装幻影化支持（2026-10-11）：套装化后棱晶盒 / 投影台缓存中该套装各件被替换为套装 `RowId`（`MirageStoreSetItem`，实测蟾蜍套装=45342）。读取投影台缓存 `ItemFinderModule.GlamourDresserItemIds` 与幻影台 `MirageManager.PrismBoxItemIds` 时**必须“套装优先”**：先 `MirageStoreSetItem.TryGetRow` 命中则展开十一个槽位物品计为拥有，未命中再按 `Item` 表当普通物品——因为 `Item` 表也存在同名套装占位物品（45342=「蟾蜍套装」），若先判物品会吞掉套装 id 永不展开。统一由 `AddDresserCacheItemId` / `AddSetItems`（PluginUI）与 `AddDresserCacheId`（YokaiProgressService）处理，覆盖同步与位置显示。
- 导航区域与跨图修复（2026-10-11）：`VnavService` 定义 `CityTerritoryTypes` 白名单（三主城/金碟/伊修加德/黄金港/水晶都/旧萨雷安/拉扎罕/图莱尤拉），主城/金碟内不尝试上坐骑且强制步行；`QueueMountBeforeMove` 不再按 `fly` 决定是否上坐骑；`StartPathfind` 飞行被拒绝时自动改步行重试；跨地图传送进入目标地图即置 `pendingTeleportBegan=true`，跳过以太水晶 90y 距离门与 8 秒等待，修复换图后原地不动。`TerritoryIntendedUse` 不可靠（130=0、141=1），故改用 ID 白名单。
- 联动活动新增流程文档（`docs/add-collab-event.md`）：以守护天节为模板，记录 Guide 类、Item/成就 ID 获取、配置字段、页签接入（`DrawIdBasedCollabContent`）、构建验证与文档维护的完整步骤。`AGENTS.md` 已要求新增/修改联动活动前先读该文档并严格按步骤执行。
- 守护天节联动（2026-10）：新建 `Features/Collabs/GuardianFestivalCollabGuide.cs`（2026-10-15 16:00 ~ 2026-11-02 22:59，南瓜头女人任务 NPC 与守护天节的店员商铺 NPC，奖励按 `Item.RowId`：狰狞熊头套 `52402`、狰狞熊服 `52403`、瞪眼守夜菇 `51293`、狂笑守夜菇 `51292`、守夜鬼魂小车 `51294`、海报 `51304`/`51302`/`51303`，成就「找呀找呀找朋友 10」`3945`）；当前联动栏目新增「守护天节」页签；配置新增 `GuardianFestivalOwnedRewardKeysByCharacter`/`GuardianFestivalSyncTimesByCharacter`/`HideOwnedGuardianFestivalRewards`。
- 格里达尼亚旧街导航（2026-10）：旧街（133）无主城以太水晶，`VnavService` 新增 `GridaniaRouteStep` 状态机：目标为旧街且不在 133 时，先到新街（132）主城大水晶 `2`（在 132 且 30 米外时重传送，期间不发起 `StartMove` 以免打断读条；用 `BetweenAreas`/Lifestream busy 判定传送真正开始，同图重传不产生 `BetweenAreas` 时 6 秒兜底），再以 Lifestream 小以太固定 ID `30`（米·凯特露天剧场）传送到旧街后导航目标。
- 讨伐笔记助手（2026-11）：新增 `Features/Hunt/HuntingLogGuide.cs`（读取内嵌 `Features/Hunt/hunting-log.json`，即 `Phantom.HuntingLog`，540 条目 / 361 怪物 / 694 个坐标点，怪物按 `BNpcName.RowId`）与 `Features/Hunt/HuntingLogTracker.cs`（按角色 ContentId 的 `HuntingLogKillCountsByCharacter` 进度、实验性击杀自动计数、导航与自动选怪）。左侧 Tools 新增“讨伐笔记”页签：职业 → 阶 → 条目卡片，支持 `-`/`+`、完成/重置、按地点导航、下一个目标。导航走 `VnavService.NavigateToGroundTarget`（网格吸附地面点 + 飞行后自动下坐骑落地，不再抬升高度；狩猎列车仍用 `NavigateToHuntTarget` 的抬升）。配置新增 `HuntingLogSelectedJobKey`、`HuntingLogAutoCount`、`HuntingLogAutoNavigateNext`、`HuntingLogAutoTarget`、`HuntingLogShowCompletedEntries`、`HuntingLogHideLockedRanks`、`ShowHuntingLogInFloatingWindow`。同步当前角色读取 `FFXIVClientStructs.FFXIV.Client.Game.MonsterNoteManager`：`RankData` 槽位按 Hunty/SealHunter 的 `JobInMemory`（0–7 职业、8–10 三军队、11 双剑师），`Rank` 为 0 基当前阶，低阶视为完成、同阶读 `RankData[条目].Counts[怪物]`、高阶清零；军队页签额外用 `PlayerState.GrandCompany` 判定归属。悬浮窗新增“讨伐笔记”卡片（当前职业进度 + 最多 3 个未完成目标 + 导航），卡片内用职业/阶两个下拉选单切换，右键菜单可开关。
- 优武中间形态识别（2026-10）：`weapon-item-ids.txt` 的 eureka 映射按“同一强化阶段”补全该阶段全部武器形态（常风：禁地兵装/+1/+2/·常风；恒冰：·恒冰/·恒冰+1/·元素；涌火：·元素+1/·元素+2/·涌火；丰水：基础形态/·优雷卡；补正：·改）。`IsStageOwned` 对优武取“任一持有”，`GetHighestSyncedStage` 取最高阶段，武器进度条按累计点亮，修复玩家升到中间形态后不再持有基础形态导致进度显示为 0 的问题。阶段归组依据灰机 wiki「禁地兵装」页的强化材料表。新增一次性 DEBUG 按钮「导出优武强化ID」（按武器 token 全量列出整条链），确认后可移除。

---

## 三、插件生命周期

```
PhantomPlugin()
├── DalamudApi.Initialize()     // 注入所有服务
├── PluginConfiguration load    // 或 new 默认
├── new VnavService()           // IPC 订阅
├── new SecretKillTracker()     // ChatMessage 订阅
├── new FateTracker()           // ChatMessage 订阅
├── new PluginUI()              // UI
├── /phantom 命令注册
└── UiBuilder.Draw + OpenMainUi + OpenConfigUi

Dispose()
├── 反注册所有事件/IPC
└── Save()
```

### 服务注入（`DalamudApi.cs`）

```csharp
- IFramework              // OnFrameworkUpdate（处理传送后导航）
- IChatGui                // ChatMessage（击杀/FATE 检测）
- ICondition              // 坐骑/战斗状态判断
- IObjectTable            // 获取玩家位置
- IClientState            // TerritoryType
- IDataManager            // Lumina 表格读取
- ICommandManager         // /phantom
- IPluginLog              // 日志
- IFateTable              // 最近FATE 导航
- IDutyState              // 副本成功完成事件
- IUnlockState            // 成就解锁判断
```

---

## 四、导航流程

```
NavigateTo(PhantomWeaponTarget)
├── TryResolveWorldPosition()    // 地图坐标 → 世界坐标
│   ├── TerritoryType → Map     // Lumina 读取
│   ├── worldX = 50*mapX - OffsetX - 102400/SizeFactor - 50
│   └── worldZ = 50*mapY - OffsetY - 102400/SizeFactor - 50
├── SnapToNavmesh()              // vnavmesh.NearestPoint
├── 如果跨地图 && Lifestream 可用:
│   ├── FindAetheryteForTerritory()
│   ├── Lifestream.Teleport()
│   └── 等待 Lifestream.IsBusy == false + vnavmesh ready
└── StartMove(fly)
    ├── QueueMountBeforeMove()   // 非主城/金碟 且未骑乘/未战斗/非读图时，先尝试上坐骑
    └── pathfindAndMoveTo()      // vnavmesh 导航；飞行被拒绝时自动改步行重试
```

导航区域规则（2026-10-11）：主城与金碟游乐场（territory 白名单 129/130/131/132/133/134/144/418/419/628/819/962/963/1185）内**不上坐骑且强制步行**，其余区域按 `UseFlightNavigation` 上坐骑/飞行。跨地图传送一旦进入目标地图即视为完成，跳过以太水晶距离门与稳定等待直接续导航。

### 关键公式

反向工程自 Dalamud 反编译代码 `ConvertWorldCoordXZToMapCoord`：

```csharp
// Forward (world → map):  mapCoord = 0.02*offset + 2048/scale + 0.02*world + 1
// Reverse (map → world):   world = 50*mapCoord - offset - 102400/scale - 50
```

---

## 五、秘影自动标记

### SecretKillTracker
- 监听 `ChatGui.ChatMessage`
- 小怪消息要求同时包含“战斗的记忆”“讨伐”“只”和当前地图目标名，避免泛击杀文本误判
- 先匹配秘影副本/探索记忆任务文本，命中后直接标记对应任务组
- 匹配当前 TerritoryType 的秘影目标名
- 命中后加入 `CompletedTasks` 并保存

### FateTracker
- 监听 `ChatGui.ChatMessage`
- 匹配关键词：最高评价、gold、gold rating
- 5 秒去重
- 累加 `Progress["secret-fate-{TerritoryType}"]`（上限 5）

---

## 六、UI 结构

### 主窗口（`Draw`）
```
左侧导航
├── Workspace / Tools 系列入口
├── 前往幻境村
└── 当前角色 + 插件状态
右侧内容
├── 总览：全系列汇总、系列收藏卡片、库存覆盖、快捷入口
├── 各武器/工具系列：阶段页签 + 职业进度
└── 幻武页仅显示当前阶段进度重置
Separator
自绘阶段页签
├── 半影 Tab → DrawStage()
├── 本影 Tab → DrawStage()
├── 黯影 Tab → DrawStage()
├── 蚀影 Tab → DrawStage()
├── 秘影 Tab → DrawStage()
│   ├── DrawTasks() (一次性流程)
│   └── DrawSecretTargets()
│       ├── 每地图 CollapsingHeader
│       ├── 进度条 + FATE +/- 计数器
│       └── 表格（勾选/名称/坐标/导航）
└── 设置页
    ├── 飞行导航
    ├── 悬浮窗
    ├── 自动标记击杀
    ├── 悬浮窗自动隐藏已完成项目
    ├── 悬浮窗显示可参与 FATE
    ├── 读取当前坐标
    ├── 测试坐标换算
    └── 解析地图参数
```

### 悬浮窗（`DrawFloatingObjectiveWindow`）
```
狩猎助手卡片（可选，标题 + 状态 + 停止导航 + 车头/高度）
可参与 FATE 卡片（可选，名称/状态/进度/剩余时间/导航）
古武监控卡片（可选，职业/阶段 + 阶段进度 + 下一步）
优武/义武监控卡片（可选，阶段/总进度下拉 + 材料 当前/需求）
幻武监控卡片（可选，秘影目标 + 迷宫/讨伐任务）
进度条 (完成数/9)
金牌 FATE 行 (+/- 计数器 + 最近FATE)
Separator
目标列表 (未完成: 名称, 坐标, 导航)
```
- 右键菜单：打开主窗口/飞行/自动标记/关闭；正式设置入口在设置页。
- 手动模式用 `FloatingManualMode` 标志切换
- 切换到手动后，`<`/`>`循环 6 张地图
- FATE 导航调用 `VnavService.NavigateToFate()`；vnavmesh 近邻网格查询失败时回退到原始 FATE 坐标。
- 高 DPI/字体缩放约束：悬浮窗默认 400×420，最小 200×140；卡片高度按字体行高计算，内容超出时允许滚动；右侧操作按钮空间不足时换行，不覆盖标题或状态文本。

---

## 七、已收集的地图参数

| 地图 | TerritoryType | MapRowId | SizeFactor | OffsetX | OffsetY |
|------|--------------|----------|-----------|---------|---------|
| 奥阔帕恰山 | 1187 | 857 | 100 | 0 | 0 |
| 活着的记忆 | 1192 | 862 | 100 | 0 | 0 |

> 其他地图（1188、1189、1190、1191）参数已不再列为待办，可按需通过 DEBUG 页临时读取。

---

## 八、秘影坐标验证状态

| 目标 | 坐标来源 | 验证状态 |
|------|---------|---------|
| 永恒杉树精 (1192) | 原 17.74, 22.73 → 修正为 17.35, 21.65 | ✅ 游戏内验证 |
| 其余 23 个目标 | huijiwiki / xivdaily 原始值 | ⚠️ 未逐一验证 |

---

## 九、构建与发布

```powershell
# 构建
dotnet build

# 输出
output/Phantom.dll
output/icon.png
output/Phantom.json
```

### 发布更新步骤
1. 更新 `Phantom.csproj` 中的 `AssemblyVersion`
2. 同步更新 `Phantom.json` 和 `repo.json` 的 `AssemblyVersion`
3. `git commit -m "v0.x.x.x" && git push`
4. 更新 `repo.json` 的 `DownloadLinkInstall`/`DownloadLinkUpdate` 为 GitHub Release 下载链接
5. 在 GitHub 创建 Release 并上传 `Phantom.zip`（含 `Phantom.dll` + `Phantom.json` + `icon.png`）

---

## 十、待办/改进方向

- [ ] 自动读取背包材料数量
- [ ] 自动读取任务状态
- [ ] 物品计数进度增加显示（如「半魂晶 3/18」）
- [ ] 替换 `images/icon.png` 为正式图标
- [ ] 多语言支持（EN/JP）

---

## 十一、常见问题

### Q: 导航点了没反应？
A: 确保已安装 vnavmesh 和 Lifestream。检查悬浮窗的「停止导航」按钮是否卡住。

### Q: 坐标导航到错误位置？
A: 使用 DEBUG 页「解析地图参数」+「测试坐标换算」验证当前地图的 SizeFactor 和 Offset 是否已知。需要手动更新 `PhantomWeaponGuide.cs` 中的坐标。

### Q: 自动标记没生效？
A: 检查设置页的「自动标记击杀」是否勾选，以及聊天语言是否和关键词匹配（中文客户端用中文关键词）。

### Q: FATE 导航提示找不到可走网格点？
A: Phantom 会先查询 FATE 附近的 vnavmesh 网格点；查询失败时会回退到 FATE 原始坐标继续尝试导航。仍然失败时，确认 vnavmesh 已加载且角色位于对应地图。

### Q: 如何给新地图添加目标？
A: 在 `PhantomWeaponGuide.cs` 的 `SecretTargets` 数组中添加 `new PhantomWeaponTarget(...)`，需提供正确的 TerritoryType 和已验证的地图坐标。

---

*本文件由 AI 辅助生成，旨在帮助后续开发者快速理解项目结构和代码逻辑。*
