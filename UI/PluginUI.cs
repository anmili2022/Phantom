using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Fates;
using Dalamud.Interface;
using Dalamud.Interface.Internal;
using Dalamud.Interface.Textures;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;
using FFXIVClientStructs.FFXIV.Component.GUI;
using Lumina.Excel.Sheets;
using System.Diagnostics;
using System.Numerics;
using System.Text;

namespace Phantom;

public sealed class PluginUI
{
    private const string OuterLaNoscea = "拉诺西亚外地";
    private static readonly ZodiacWorldCoordinate OuterLaNosceaMineEntrance = new(75.81f, 52.79f, -540.95f, "武伽玛罗矿山洞口");
    private sealed record OverviewSeries(
        string SectionKey,
        string SeriesKey,
        string Name,
        string Note,
        IReadOnlyList<PhantomWeaponJob> Jobs,
        IReadOnlyList<PhantomWeaponProgressStage> Stages,
        IReadOnlyDictionary<(string JobKey, string StageKey), IReadOnlyList<Item>> ItemLookup);
    private sealed record FateCatalogEntry(uint FateId, string Name, string Annotations);
    private sealed record PityItem(uint ItemId, string Name, string? SourceLabel = null, int Needed = 0, string? WikiTitle = null, string? SourceOverride = null, bool Once = false);
    private static readonly string[] TrackedEquipmentSetSlotOrder =
    {
        "武器", "头部", "身体", "手部", "腿部", "脚部",
        "耳饰", "项链", "手镯", "戒指1", "戒指2", "食物",
    };

    private static readonly IReadOnlyDictionary<string, IReadOnlyList<PityItem>> PityItems =
        new Dictionary<string, IReadOnlyList<PityItem>>(StringComparer.Ordinal)
        {
            ["elegant"] = new[]
            {
                new PityItem(41699, "全天强化药"),
                new PityItem(41080, "阿罗阿罗岛书籍"),
                new PityItem(50847, "科尔沃黄铜币"),
                new PityItem(49125, "科尔沃书籍"),
            },
            ["ultimate"] = new[]
            {
                new PityItem(21197, "龙神图腾", "绝巴哈"),
                new PityItem(23175, "究极图腾", "绝神兵"),
                new PityItem(28633, "机神城图腾", "绝亚"),
                new PityItem(36810, "龙诗图腾", "绝龙诗"),
                new PityItem(38951, "欧米茄图腾", "绝欧"),
                new PityItem(44743, "巫女图腾", "绝伊甸"),
                new PityItem(52321, "小丑图腾", "绝妖星"),
            },
            ["phantom"] = new[]
            {
                new PityItem(47750, "新月矿石"),
                new PityItem(46850, "上弦月矿石"),
                new PityItem(50058, "下弦月矿石"),
                new PityItem(50977, "朔月矿石"),
            },
            ["manderville"] = new[]
            {
                new PityItem(38420, "稀少陨石"),
                new PityItem(38940, "稀少球粒陨石"),
                new PityItem(40322, "稀少无球粒陨石"),
                new PityItem(41032, "雏晶"),
            },
            ["eureka"] = new[]
            {
                new PityItem(21801, "乱属性水晶", "eureka-anemos", 1300, SourceOverride: "在禁地优雷卡 常风之地中，击杀同级或更高级的怪物有几率获得，连锁奖励可以增加概率，或于盖罗尔特优雷卡常风之地 (X: 17.9, Y: 32.2)处分解常风水晶获得。"),
                new PityItem(21802, "帕祖祖的羽毛", "eureka-anemos", 3, SourceOverride: "通过危命任务 暴风魔王——帕祖祖，金牌3个，银牌1个；乱属性水晶*300可兑换1个。"),
                new PityItem(23309, "结冰乱属性水晶", "eureka-pagos", 31, SourceOverride: "在禁地优雷卡 恒冰之地中，于试制水晶炉优雷卡恒冰之地 (X: 6.1, Y: 21.5)处结晶化优雷卡以太壶中的混合以太获得。"),
                new PityItem(22976, "恒冰水晶", "eureka-pagos", 500, SourceOverride: "通过危命任务获得。"),
                new PityItem(22975, "娄希的冰片", "eureka-pagos", 5, SourceOverride: "通过危命任务 苍蓝冰刃——娄希 获得，金牌2个，银牌1个；通过恒冰水晶*50兑换1个。"),
                new PityItem(24124, "涌火水晶", "eureka-pyros", 650, SourceOverride: "通过危命任务获得。"),
                new PityItem(24123, "彭忒西勒亚的火种", "eureka-pyros", 5, SourceOverride: "通过危命任务 炎蝶的女王——彭忒西勒亚 获得，金牌3个，银牌1个；通过 涌火水晶*50兑换1个。"),
                new PityItem(24807, "丰水水晶", "eureka-hydatos", 350, SourceOverride: "通过危命任务获得。"),
                new PityItem(24806, "水晶龙之鳞", "eureka-hydatos", 5, SourceOverride: "通过危命任务 水晶之龙——起源守望者 获得，金牌3个，银牌1个。"),
                new PityItem(24808, "优雷卡的断片", "eureka-physeos", 100, SourceOverride: "在禁地优雷卡-巴尔德西昂兵武塔中获得。"),
            },
            ["resistance"] = new[]
            {
                new PityItem(30273, "萨维奈灵鳞粉", "resistance-base", 4),
                new PityItem(31573, "烦恼的记忆晶块", "resistance-augmented", 20),
                new PityItem(31574, "悲伤的记忆晶块", "resistance-augmented", 20),
                new PityItem(31575, "恐惧的记忆晶块", "resistance-augmented", 20),
                new PityItem(31576, "勇猛的记忆晶块", "resistance-recollection", 6),
                new PityItem(32956, "厌恶的记忆晶块", "resistance-law-order", 15),
                new PityItem(32959, "被丢掉的遗物", "resistance-augmented-law-order", 15),
                new PityItem(33767, "光辉的激情晶块", "resistance-blades", 15),
            },
            ["zodiac"] = new[]
            {
                new PityItem(28, "亚拉戈诗学神典石", "zodiac-relic", 15, "亚拉戈诗学神典石", "通过副本、随机任务、对战、寻宝、怪物狩猎、深层迷宫、特殊场景探索、特殊迷宫探索、友好部族任务、天书奇谈和假面狂欢获得。"),
                new PityItem(6268, "萨维奈灵药", "zodiac-zenith", 3, SourceOverride: "通过 诗学 兑换。"),
                new PityItem(7851, "室女之魂晶", "zodiac-atma", 1, SourceOverride: "在黑衣森林中央林区的 FATE 获取。"),
                new PityItem(7852, "天蝎之魂晶", "zodiac-atma", 1, SourceOverride: "在南萨纳兰的 FATE 获取。"),
                new PityItem(7853, "宝瓶之魂晶", "zodiac-atma", 1, SourceOverride: "在拉诺西亚高地的 FATE 获取。"),
                new PityItem(7854, "摩羯之魂晶", "zodiac-atma", 1, SourceOverride: "在黑衣森林东部林区的 FATE 获取。"),
                new PityItem(7855, "金牛之魂晶", "zodiac-atma", 1, SourceOverride: "在东萨纳兰的 FATE 获取。"),
                new PityItem(7856, "白羊之魂晶", "zodiac-atma", 1, SourceOverride: "在中拉诺西亚的 FATE 获取。"),
                new PityItem(7857, "双子之魂晶", "zodiac-atma", 1, SourceOverride: "在西萨纳兰的 FATE 获取。"),
                new PityItem(7858, "狮子之魂晶", "zodiac-atma", 1, SourceOverride: "在拉诺西亚外地的 FATE 获取。"),
                new PityItem(7859, "双鱼之魂晶", "zodiac-atma", 1, SourceOverride: "在拉诺西亚低地的 FATE 获取。"),
                new PityItem(7860, "人马之魂晶", "zodiac-atma", 1, SourceOverride: "在黑衣森林北部林区的 FATE 获取。"),
                new PityItem(7861, "天秤之魂晶", "zodiac-atma", 1, SourceOverride: "在中萨纳兰的 FATE 获取。"),
                new PityItem(7862, "巨蟹之魂晶", "zodiac-atma", 1, SourceOverride: "在西拉诺西亚的 FATE 获取。"),
            },
            ["anima"] = new[]
            {
                new PityItem(13579, "神圣水", "anima-anima", 10, SourceOverride: "通过 神秘原石*10 + 破魔箭*4 兑换。"),
                new PityItem(14899, "亚拉戈绝灵油", "anima-hyperconductive", 5),
                new PityItem(15841, "水晶砂", "anima-reconditioned", 80, SourceOverride: "通过制作蓝票的票据、月长石、神秘骨片、神秘贝壳、神秘原石、神秘种子等材料兑换。"),
                new PityItem(15840, "硬灵性岩", "anima-reconditioned", 80, SourceOverride: "通过诗学兑换。"),
                new PityItem(16934, "古代附魔墨水", "anima-complete", 1),
            },
        };

    private static readonly string WindowTitle = $"肝武助手 v{typeof(PluginUI).Assembly.GetName().Version?.ToString(4) ?? "0.0.0.0"}";
    private static readonly string IconPath = Path.Combine(Path.GetDirectoryName(typeof(PluginUI).Assembly.Location) ?? string.Empty, "icon.png");
    private static readonly (string Key, string Label, string Count)[] MainSections =
    {
        ("overview", "总览", ""),
        ("zodiac", "古武 · Zodiac", "-"),
        ("anima", "魂武 · Anima", "-"),
        ("eureka", "优武 · Eurekan", "-"),
        ("resistance", "义武 · Resistance", "-"),
        ("manderville", "曼武 · Manderville", "-"),
        ("elegant", "雅武 · Elegant", "-"),
        ("phantom", "幻武 · Phantom", "5"),
        ("skysteel", "天钢 · Skysteel", "-"),
        ("splendorous", "莫雯 · Splendorous", "-"),
        ("cosmic", "宇宙 · Cosmic", "-"),
        ("ultimate", "绝武 · Ultimate", "-"),
        ("deep-dungeon", "深武 · Deep Dungeon", "-"),
        ("yokai", "当前联动", "-"),
        ("bis", "BIS联动", "-"),
        ("settings", "设置", "-"),
        ("fate", "危命助手", "-"),
        ("hunt", "狩猎助手", "-"),
        ("hunting-log", "讨伐笔记", "-"),
    };
    private static readonly (string Key, string Label, string Count)[] WorkspaceSections =
        MainSections.Where(section => section.Key is not "settings" and not "fate" and not "hunt" and not "hunting-log").ToArray();
    private static readonly (string Key, string Label, string Count)[] ToolSections =
        MainSections.Where(section => section.Key is "settings" or "fate" or "hunt" or "hunting-log").ToArray();
    private static readonly InventoryType[] WeaponInventoryTypes =
    {
        InventoryType.Inventory1,
        InventoryType.Inventory2,
        InventoryType.Inventory3,
        InventoryType.Inventory4,
        InventoryType.ArmoryMainHand,
        InventoryType.ArmoryOffHand,
        InventoryType.EquippedItems,
        InventoryType.RetainerPage1,
        InventoryType.RetainerPage2,
        InventoryType.RetainerPage3,
        InventoryType.RetainerPage4,
        InventoryType.RetainerPage5,
        InventoryType.RetainerPage6,
        InventoryType.RetainerPage7,
    };
    private static readonly InventoryType[] PityInventoryTypes =
    {
        InventoryType.Inventory1,
        InventoryType.Inventory2,
        InventoryType.Inventory3,
        InventoryType.Inventory4,
        InventoryType.SaddleBag1,
        InventoryType.SaddleBag2,
        InventoryType.PremiumSaddleBag1,
        InventoryType.PremiumSaddleBag2,
        InventoryType.RetainerPage1,
        InventoryType.RetainerPage2,
        InventoryType.RetainerPage3,
        InventoryType.RetainerPage4,
        InventoryType.RetainerPage5,
        InventoryType.RetainerPage6,
        InventoryType.RetainerPage7,
    };

    private readonly PluginConfiguration configuration;
    private readonly VnavService vnav;
    private readonly AutoDutyService autoDuty;
    private readonly EdgeTtsService edgeTts;
    private readonly HuntAssistant huntAssistant;
    private readonly HuntingLogTracker huntingLogTracker;
    private Dictionary<(string JobKey, string StageKey), IReadOnlyList<Item>>? weaponItemLookup;
    private Dictionary<string, IReadOnlyList<Item>>? phantomRewardWeaponItemLookup;
    private Dictionary<(string JobKey, string StageKey), IReadOnlyList<Item>>? mandervilleWeaponItemLookup;
    private Dictionary<(string JobKey, string StageKey), IReadOnlyList<Item>>? elegantWeaponItemLookup;
    private Dictionary<(string JobKey, string StageKey), IReadOnlyList<Item>>? cosmicToolItemLookup;
    private Dictionary<(string JobKey, string StageKey), IReadOnlyList<Item>>? zodiacWeaponItemLookup;
    private Dictionary<(string JobKey, string StageKey), IReadOnlyList<Item>>? animaWeaponItemLookup;
    private Dictionary<(string JobKey, string StageKey), IReadOnlyList<Item>>? eurekaWeaponItemLookup;
    private Dictionary<(string JobKey, string StageKey), IReadOnlyList<Item>>? resistanceWeaponItemLookup;
    private Dictionary<(string JobKey, string StageKey), IReadOnlyList<Item>>? skysteelToolItemLookup;
    private Dictionary<(string JobKey, string StageKey), IReadOnlyList<Item>>? splendorousToolItemLookup;
    private Dictionary<(string JobKey, string StageKey), IReadOnlyList<Item>>? ultimateWeaponItemLookup;
    private readonly Dictionary<string, Dictionary<(string JobKey, string StageKey), IReadOnlyList<Item>>> deepDungeonWeaponItemLookups = new(StringComparer.Ordinal);
    private IReadOnlyList<YokaiRewardProgress> yokaiResults = Array.Empty<YokaiRewardProgress>();
    private readonly YokaiProgressService yokaiProgress = new();
    private IReadOnlyList<YokaiRewardProgress> ffxvResults = Array.Empty<YokaiRewardProgress>();
    private IReadOnlyList<YokaiRewardProgress> fallGuysResults = Array.Empty<YokaiRewardProgress>();
    private IReadOnlyList<YokaiRewardProgress> mogMogResults = Array.Empty<YokaiRewardProgress>();
    private IReadOnlyList<YokaiRewardProgress> guardianFestivalResults = Array.Empty<YokaiRewardProgress>();
    private IReadOnlyList<YokaiRewardProgress> mogMogRareResults = Array.Empty<YokaiRewardProgress>();
    private bool collabTabInitialized;
    private string activeCollabTabKey = "yokai";
    private string collabDebugSearch = string.Empty;
    private List<(uint Id, string Name, string Type)> collabDebugResults = [];
    private string itemFinderDebugSearch = string.Empty;
    private bool isMainWindowOpen;
    private string trackedEquipmentId = string.Empty;
    private string trackedEquipmentName = string.Empty;
    private string trackedEquipmentError = string.Empty;
    private string trackedEquipmentSearch = string.Empty;
    private string trackedEquipmentLookupKeyword = string.Empty;
    private string trackedEquipmentListName = string.Empty;
    private string trackedEquipmentListNewName = string.Empty;
    private string trackedEquipmentSelectedListKey = "default";
    private string trackedEquipmentSetName = string.Empty;
    private string trackedEquipmentSetJob = string.Empty;
    private string trackedEquipmentSetUrl = string.Empty;
    private string trackedEquipmentBisUrl = string.Empty;
    private bool trackedEquipmentBisCreateList = true;
    private BisDecodedGearSet? trackedEquipmentBisPreview;
    private Dictionary<string, uint> trackedEquipmentBisSlots = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> trackedEquipmentSetSlotInputs = new(StringComparer.Ordinal);
    private int selectedMainSection;
    private bool showWeaponProgressTab = true;
    private string? progressSeriesKey = "phantom";
    private readonly HashSet<string> stageSelectedSeries = new(StringComparer.Ordinal);
    private int selectedDeepDungeonIndex;
    private bool floatingPhantomTargetsOpen;
    private bool floatingPhantomDutiesOpen;
    private bool floatingZodiacMonitorOpen = true;
    private bool floatingEurekaMonitorOpen = true;
    private bool floatingResistanceMonitorOpen = true;
    private bool floatingPhantomMonitorOpen = true;
    private bool floatingFateAssistantOpen = true;
    private bool floatingHuntAssistantOpen = true;
    private bool floatingHuntingLogOpen = true;
    private int floatingHuntingLogRankIndex = -1;
    private string huntingLogJobKey = string.Empty;
    private int huntingLogRankIndex;
    private string fateWatchSearch = string.Empty;
    private IReadOnlyList<FateCatalogEntry>? fateCatalog;
    private string backpackOrganizeSearch = string.Empty;
    private List<BackpackItemSummary> backpackOrganizeItems = new();
    private PendingBackpackMove? pendingBackpackMove;
    private readonly Dictionary<uint, int> backpackMovedByItem = new();
    private readonly HashSet<uint> backpackSkippedItemIds = new();
    private bool backpackOrganizerRunning;
    private bool backpackOrganizerWaitingForSaddlebag;
    private bool backpackOrganizerWaitingForSaddlebagWindow;
    private DateTime backpackOrganizerStartedUtc;
    private DateTime backpackOrganizerReadyUtc;

    private sealed record BackpackItemSummary(uint ItemId, string Name, int Quantity);
    private sealed record PendingBackpackMove(
        InventoryType SourceType,
        int SourceSlot,
        InventoryType TargetType,
        int TargetSlot,
        uint ItemId,
        uint RawItemId,
        int SourceQuantity,
        int TargetQuantity,
        DateTime StartedUtc,
        DateTime? ConfirmedUtc = null,
        DateTime? SourceChangedUtc = null,
        int SourceReducedQuantity = 0);

    private static readonly InventoryType[] BackpackOrganizeSources =
    {
        InventoryType.Inventory1, InventoryType.Inventory2,
        InventoryType.Inventory3, InventoryType.Inventory4,
    };

    private static readonly InventoryType[] BackpackOrganizeTargets =
    {
        InventoryType.SaddleBag1, InventoryType.SaddleBag2,
        InventoryType.PremiumSaddleBag1, InventoryType.PremiumSaddleBag2,
    };
    private static readonly HashSet<uint> ChroniclerFateTerritories = new() { 1252, 1346 };
    private static readonly HashSet<uint> UnsupportedFateTerritories = new() { 732, 763, 795, 827, 920, 975 };

    public PluginUI(PluginConfiguration configuration, VnavService vnav, AutoDutyService autoDuty, EdgeTtsService edgeTts, HuntAssistant huntAssistant, HuntingLogTracker huntingLogTracker)
    {
        this.configuration = configuration;
        this.vnav = vnav;
        this.autoDuty = autoDuty;
        this.edgeTts = edgeTts;
        this.huntAssistant = huntAssistant;
        this.huntingLogTracker = huntingLogTracker;
    }

    public void OpenMainWindow()
    {
        isMainWindowOpen = true;
    }

    public void Draw()
    {
        ProcessBackpackOrganizer();
        DrawFloatingObjectiveWindow();

        if (!isMainWindowOpen)
        {
            return;
        }

        ImGui.SetNextWindowSize(new Vector2(1050, 720), ImGuiCond.FirstUseEver);
        ImGui.SetNextWindowSizeConstraints(new Vector2(720f, 480f), new Vector2(float.MaxValue, float.MaxValue));
        if (!ImGui.Begin(WindowTitle, ref isMainWindowOpen))
        {
            ImGui.End();
            return;
        }

        DrawMainShell();

        ImGui.End();
    }

    private void DrawMainShell()
    {
        if (!ImGui.BeginTable("grind-weapon-main-shell", 2, ImGuiTableFlags.Resizable | ImGuiTableFlags.BordersInnerV | ImGuiTableFlags.SizingStretchProp))
        {
            return;
        }

        ImGui.TableSetupColumn("导航", ImGuiTableColumnFlags.WidthFixed, GetSidebarWidth());
        ImGui.TableSetupColumn("内容", ImGuiTableColumnFlags.WidthStretch);
        ImGui.TableNextRow();
        ImGui.TableNextColumn();
        DrawMainSidebar();
        ImGui.TableNextColumn();
        DrawMainContent();
        ImGui.EndTable();
    }

    private void DrawMainSidebar()
    {
        DrawSidebarBrand();
        ImGui.Separator();

        DrawSidebarLabel("武器工坊");
        foreach (var section in WorkspaceSections)
        {
            DrawSidebarButton(GetMainSectionIndex(section.Key), section.Label, GetSidebarCount(section), GetSidebarIcon(section.Key));
        }

        ImGui.Separator();
        DrawSidebarLabel("Tools");
        foreach (var section in ToolSections)
        {
            DrawSidebarButton(GetMainSectionIndex(section.Key), section.Label, GetSidebarCount(section), GetSidebarIcon(section.Key));
        }

        ImGui.Separator();
        if (ImGui.Button("前往幻境村##sidebar-occult-village", new Vector2(-1f, 0f)))
        {
            vnav.GoToOccultVillage();
        }

        if (ImGui.Button("反馈与建议##sidebar-feedback", new Vector2(-1f, 0f)))
        {
            OpenUrl(
                "https://discord.com/channels/1258981591124938762/1533030634623074466",
                "已打开反馈页面。",
                "打开反馈页面");
        }

        ImGui.TextDisabled($"角色：{GetCurrentCharacterLabel()}");
        ImGui.TextDisabled(configuration.Enabled ? "状态：已启用" : "状态：已停用");
    }

    private static void DrawSidebarBrand()
    {
        if (File.Exists(IconPath))
        {
            var icon = DalamudApi.TextureProvider.GetFromFile(IconPath).GetWrapOrEmpty();
            ImGui.Image(icon.Handle, new Vector2(32f, 32f));
            ImGui.SameLine();
        }

        ImGui.BeginGroup();
        ImGui.TextColored(new Vector4(0.68f, 0.96f, 0.92f, 1f), "肝武助手");
        ImGui.TextDisabled("Weapon Progress Hub");
        ImGui.EndGroup();
    }

    private static void DrawSidebarLabel(string text)
    {
        ImGui.Spacing();
        ImGui.TextColored(new Vector4(0.38f, 0.48f, 0.52f, 1f), text);
    }

    private int GetMainSectionIndex(string key)
    {
        for (var i = 0; i < MainSections.Length; i++)
        {
            if (MainSections[i].Key == key)
            {
                return i;
            }
        }

        return 0;
    }

    private string GetSidebarCount((string Key, string Label, string Count) section)
    {
        if (section.Key == "phantom")
        {
            return GetOwnedWeaponCount("phantom", PhantomWeaponGuide.WeaponJobs, PhantomWeaponGuide.ProgressStages, GetPhantomWeaponItemLookup()).ToString();
        }

        if (section.Key == "manderville")
        {
            return GetOwnedWeaponCount("manderville", MandervilleWeaponGuide.WeaponJobs, MandervilleWeaponGuide.ProgressStages, GetMandervilleWeaponItemLookup()).ToString();
        }

        if (section.Key == "elegant")
        {
            return GetOwnedWeaponCount("elegant", RelicWeaponGuide.ElegantWeaponJobs, RelicWeaponGuide.ElegantProgressStages, GetElegantWeaponItemLookup()).ToString();
        }

        if (section.Key == "cosmic")
        {
            return GetOwnedWeaponCount("cosmic", RelicWeaponGuide.CosmicToolJobs, RelicWeaponGuide.CosmicProgressStages, GetCosmicToolItemLookup()).ToString();
        }

        if (section.Key == "zodiac")
        {
            return GetOwnedWeaponCount("zodiac", RelicWeaponGuide.ZodiacWeaponJobs, RelicWeaponGuide.ZodiacProgressStages, GetZodiacWeaponItemLookup()).ToString();
        }

        if (section.Key == "anima")
        {
            return GetOwnedWeaponCount("anima", RelicWeaponGuide.AnimaWeaponJobs, RelicWeaponGuide.AnimaProgressStages, GetAnimaWeaponItemLookup()).ToString();
        }

        if (section.Key == "eureka")
        {
            return GetOwnedWeaponCount("eureka", RelicWeaponGuide.EurekaWeaponJobs, RelicWeaponGuide.EurekaProgressStages, GetEurekaWeaponItemLookup()).ToString();
        }

        if (section.Key == "resistance")
        {
            return GetOwnedWeaponCount("resistance", RelicWeaponGuide.ResistanceWeaponJobs, RelicWeaponGuide.ResistanceProgressStages, GetResistanceWeaponItemLookup()).ToString();
        }

        if (section.Key == "skysteel")
        {
            return GetOwnedWeaponCount("skysteel", RelicWeaponGuide.SkysteelToolJobs, RelicWeaponGuide.SkysteelProgressStages, GetSkysteelToolItemLookup()).ToString();
        }

        if (section.Key == "splendorous")
        {
            return GetOwnedWeaponCount("splendorous", RelicWeaponGuide.SplendorousToolJobs, RelicWeaponGuide.SplendorousProgressStages, GetSplendorousToolItemLookup()).ToString();
        }

        if (section.Key == "ultimate")
        {
            return GetOwnedWeaponCount("ultimate", RelicWeaponGuide.UltimateWeaponJobs, RelicWeaponGuide.UltimateProgressStages, GetUltimateWeaponItemLookup()).ToString();
        }

        if (section.Key == "deep-dungeon")
        {
            return DeepDungeonWeaponGuide.Series.Sum(series => GetOwnedStageCount(series.SeriesKey, series.Jobs, series.Stages, GetDeepDungeonWeaponItemLookup(series))).ToString();
        }

        if (RelicWeaponGuide.Series.ContainsKey(section.Key))
        {
            return "-";
        }

        return section.Count;
    }

    private int GetOwnedWeaponCount(
        string seriesKey,
        IReadOnlyList<PhantomWeaponJob> jobs,
        IReadOnlyList<PhantomWeaponProgressStage> stages,
        IReadOnlyDictionary<(string JobKey, string StageKey), IReadOnlyList<Item>> itemLookup)
    {
        var characterKey = GetCurrentCharacterKey();
        if (characterKey.Length == 0 || !configuration.WeaponProgressItemsByCharacter.TryGetValue(characterKey, out var syncedItems))
        {
            return 0;
        }

        return jobs.Count(job => GetHighestSyncedStage(seriesKey, job, stages, itemLookup, syncedItems) != null);
    }

    private static FontAwesomeIcon GetSidebarIcon(string key)
        => key switch
        {
            "overview" => FontAwesomeIcon.ChartPie,
            "phantom" => FontAwesomeIcon.Gem,
            "zodiac" => FontAwesomeIcon.Diamond,
            "anima" => FontAwesomeIcon.Fire,
            "eureka" => FontAwesomeIcon.Bolt,
            "resistance" => FontAwesomeIcon.ShieldAlt,
            "manderville" => FontAwesomeIcon.Music,
            "elegant" => FontAwesomeIcon.Magic,
            "skysteel" => FontAwesomeIcon.Hammer,
            "splendorous" => FontAwesomeIcon.Wrench,
            "cosmic" => FontAwesomeIcon.Rocket,
            "ultimate" => FontAwesomeIcon.Trophy,
            "deep-dungeon" => FontAwesomeIcon.Archway,
            "yokai" => FontAwesomeIcon.Paw,
            "bis" => FontAwesomeIcon.Table,
            "settings" => FontAwesomeIcon.Cog,
            "fate" => FontAwesomeIcon.Flag,
            "hunt" => FontAwesomeIcon.Crosshairs,
            "hunting-log" => FontAwesomeIcon.Book,
            _ => FontAwesomeIcon.Circle,
        };

    private void DrawSidebarButton(int index, string label, string count, FontAwesomeIcon icon)
    {
        var active = selectedMainSection == index;
        var cursor = ImGui.GetCursorScreenPos();
        var style = ImGui.GetStyle();
        var width = ImGui.GetContentRegionAvail().X - 4f;
        var iconText = icon.ToIconString();
        var iconSize = GetIconTextSize(iconText);
        var labelSize = ImGui.CalcTextSize(label);
        var countSize = ImGui.CalcTextSize(count);
        var height = MathF.Max(ImGui.GetFrameHeight(), MathF.Max(iconSize.Y, labelSize.Y)) + style.FramePadding.Y;
        var drawList = ImGui.GetWindowDrawList();
        var bg = active ? new Vector4(0.12f, 0.23f, 0.25f, 1f) : new Vector4(0.08f, 0.10f, 0.13f, 0f);
        var bgHovered = new Vector4(0.10f, 0.15f, 0.18f, 1f);

        ImGui.InvisibleButton($"##main-section-{MainSections[index].Key}", new Vector2(width, height));
        var hovered = ImGui.IsItemHovered();
        if (ImGui.IsItemClicked())
        {
            selectedMainSection = index;
        }

        if (active || hovered)
        {
            drawList.AddRectFilled(cursor, cursor + new Vector2(width, height), ImGui.GetColorU32(active ? bg : bgHovered), 4f);
        }

        if (active)
        {
            drawList.AddRectFilled(cursor, cursor + new Vector2(3f, height), ImGui.GetColorU32(new Vector4(0.40f, 0.83f, 0.79f, 1f)), 2f);
        }

        var textColor = active ? new Vector4(0.76f, 1f, 0.95f, 1f) : new Vector4(0.86f, 0.91f, 0.92f, 1f);
        var mutedColor = active ? new Vector4(0.40f, 0.83f, 0.79f, 1f) : new Vector4(0.55f, 0.64f, 0.68f, 1f);
        ImGui.PushFont(UiBuilder.IconFont);
        var iconX = cursor.X + 10f;
        ImGui.SetCursorScreenPos(new Vector2(iconX, cursor.Y + (height - iconSize.Y) * 0.5f));
        ImGui.TextColored(mutedColor, iconText);
        ImGui.PopFont();

        var labelX = iconX + iconSize.X + style.ItemSpacing.X + 6f;
        var countX = cursor.X + width - countSize.X - 10f;
        var labelMaxX = MathF.Max(labelX, countX - style.ItemSpacing.X);
        ImGui.SetCursorScreenPos(new Vector2(labelX, cursor.Y + (height - labelSize.Y) * 0.5f));
        DrawClippedText(label, textColor, labelMaxX);

        ImGui.SetCursorScreenPos(new Vector2(countX, cursor.Y + (height - countSize.Y) * 0.5f));
        ImGui.TextColored(mutedColor, count);
        ImGui.SetCursorScreenPos(cursor + new Vector2(0f, height + 2f));
    }

    private float GetSidebarWidth()
    {
        var style = ImGui.GetStyle();
        var maxLabelWidth = 0f;
        var maxCountWidth = 0f;
        var maxIconWidth = 0f;

        foreach (var section in MainSections)
        {
            maxLabelWidth = MathF.Max(maxLabelWidth, ImGui.CalcTextSize(section.Label).X);
            maxCountWidth = MathF.Max(maxCountWidth, ImGui.CalcTextSize(GetSidebarCount(section)).X);
            maxIconWidth = MathF.Max(maxIconWidth, GetIconTextSize(GetSidebarIcon(section.Key).ToIconString()).X);
        }

        return MathF.Max(226f, 26f + maxIconWidth + style.ItemSpacing.X + 6f + maxLabelWidth + style.ItemSpacing.X + maxCountWidth + 24f);
    }

    private static Vector2 GetIconTextSize(string text)
    {
        ImGui.PushFont(UiBuilder.IconFont);
        var size = ImGui.CalcTextSize(text);
        ImGui.PopFont();
        return size;
    }

    private static void DrawClippedText(string text, Vector4 color, float maxScreenX)
    {
        var pos = ImGui.GetCursorScreenPos();
        var drawList = ImGui.GetWindowDrawList();
        drawList.PushClipRect(pos, new Vector2(maxScreenX, pos.Y + ImGui.GetTextLineHeight()), true);
        ImGui.TextColored(color, text);
        drawList.PopClipRect();
    }

    private void DrawMainContent()
    {
        var section = MainSections[Math.Clamp(selectedMainSection, 0, MainSections.Length - 1)];
        DrawMainToolbar(section.Label);
        ImGui.Separator();

        switch (section.Key)
        {
            case "overview":
                DrawWeaponHubOverview();
                break;
            case "phantom":
                DrawPhantomWeaponWorkspace();
                break;
            case "elegant":
                DrawElegantWeaponWorkspace();
                break;
            case "yokai":
                DrawCollabWorkspace();
                break;
            case "manderville":
                DrawMandervilleWorkspace();
                break;
            case "deep-dungeon":
                DrawDeepDungeonWeaponWorkspace();
                break;
            case "settings":
                DrawSettingsWorkspace();
                break;
            case "fate":
                DrawFateAssistantWorkspace();
                break;
            case "hunt":
                DrawHuntAssistantWorkspace();
                break;
            case "hunting-log":
                DrawHuntingLogWorkspace();
                break;
            case "bis":
                DrawBisWorkspace();
                break;
            default:
                if (RelicWeaponGuide.Series.TryGetValue(section.Key, out var series))
                {
                    DrawRelicSeriesWorkspace(series);
                }
                else
                {
                    DrawWeaponSeriesPlaceholder(section.Label);
                }

                break;
        }
    }

    private void DrawBisWorkspace()
    {
        if (ImGui.BeginTabBar("hidden-equipment-tabs"))
        {
            if (ImGui.BeginTabItem("装备列表"))
            {
                DrawTrackedEquipmentLists();
                ImGui.EndTabItem();
            }

            if (ImGui.BeginTabItem("装备套装"))
            {
                DrawTrackedEquipmentSets();
                ImGui.EndTabItem();
            }

            if (ImGui.BeginTabItem("设置"))
            {
                DrawTrackedEquipmentSettings();
                ImGui.EndTabItem();
            }

            if (ImGui.BeginTabItem("检索"))
            {
                DrawTrackedEquipmentLookup();
                ImGui.EndTabItem();
            }

            ImGui.EndTabBar();
        }
    }

    private void DrawTrackedEquipmentLists()
    {
        if (configuration.TrackedEquipmentLists.Count == 0)
        {
            configuration.TrackedEquipmentLists.Add(new TrackedEquipmentList("default", "默认多装备列表", new List<uint>()));
            configuration.Save();
        }

        var selectedList = configuration.TrackedEquipmentLists.FirstOrDefault(list => list.Key == trackedEquipmentSelectedListKey)
            ?? configuration.TrackedEquipmentLists[0];
        trackedEquipmentSelectedListKey = selectedList.Key;

        ImGui.TextUnformatted("装备列表");
        ImGui.SetNextItemWidth(240f);
        if (ImGui.BeginCombo("##tracked-equipment-list-picker", selectedList.Name))
        {
            foreach (var list in configuration.TrackedEquipmentLists)
            {
                if (ImGui.Selectable($"{list.Name} ({list.ItemIds.Count})##tracked-equipment-list-{list.Key}"))
                {
                    trackedEquipmentSelectedListKey = list.Key;
                }
            }
            ImGui.EndCombo();
        }

        var linkedSet = configuration.TrackedEquipmentSets.FirstOrDefault(set =>
            set.Name == selectedList.Name && !string.IsNullOrWhiteSpace(set.SourceUrl));
        if (linkedSet != null)
        {
            ImGui.SameLine();
            if (ImGui.Button("打开分享网页##tracked-equipment-list-source"))
                OpenUrl(linkedSet.SourceUrl, "已打开 BIS 分享网页。", "打开 BIS 分享网页");
        }

        ImGui.TextDisabled("列表用于保存一组不要求部位对应的装备；BIS 导入后可生成同名列表。");
        ImGui.TextDisabled($"当前列表：{selectedList.Name}，共 {selectedList.ItemIds.Count} 件。设置页批量导入会写入当前列表。");

        ImGui.SetNextItemWidth(220f);
        ImGui.InputTextWithHint("##tracked-equipment-list-new-name", "新列表名称", ref trackedEquipmentListNewName, 128);
        ImGui.SameLine();
        if (ImGui.Button("新建列表##tracked-equipment-list-new") && !string.IsNullOrWhiteSpace(trackedEquipmentListNewName))
        {
            var key = Guid.NewGuid().ToString("N");
            configuration.TrackedEquipmentLists.Add(new TrackedEquipmentList(key, trackedEquipmentListNewName.Trim(), new List<uint>()));
            trackedEquipmentSelectedListKey = key;
            trackedEquipmentListNewName = string.Empty;
            configuration.Save();
        }

        ImGui.SameLine();
        if (ImGui.Button("删除列表##tracked-equipment-list-delete") && selectedList.Key != "default")
        {
            configuration.TrackedEquipmentLists.Remove(selectedList);
            trackedEquipmentSelectedListKey = configuration.TrackedEquipmentLists[0].Key;
            configuration.Save();
        }

        ImGui.Separator();
        DrawTrackedEquipmentLocations(selectedList);
    }

    private void DrawTrackedEquipmentSets()
    {
        ImGui.TextUnformatted("装备套装");
        ImGui.TextDisabled("BIS URL 解析后按主手、头部、身体、戒指等部位生成套装。");
        if (ImGui.Button("BIS大全##tracked-equipment-bis-catalog"))
        {
            OpenUrl(
                "https://www.kdocs.cn/l/ceEcTzlFQBUy",
                "已打开 BIS大全。",
                "打开 BIS大全");
        }

        ImGui.SetNextItemWidth(-1f);
        ImGui.InputTextMultiline("##tracked-equipment-bis-url", ref trackedEquipmentBisUrl, 4096, new Vector2(-1f, 70f));
        ImGui.SetNextItemWidth(300f);
        ImGui.InputTextWithHint("##tracked-equipment-set-name", "套装名称，例如：骑士 BIS", ref trackedEquipmentSetName, 128);
        ImGui.SameLine();
        ImGui.SetNextItemWidth(140f);
        ImGui.InputTextWithHint("##tracked-equipment-set-job", "职业", ref trackedEquipmentSetJob, 32);
        ImGui.SameLine();
        if (ImGui.Button("测试##tracked-equipment-bis-test"))
        {
            trackedEquipmentBisUrl = "https://asvel.github.io/ffxiv-gearing/?3Vnc25N8tnID3eIKHyJ8XlQj6MgeZTAWLRSdQekJvq6x3";
            trackedEquipmentSetName = "绝妖武士";
            trackedEquipmentSetJob = "SAM";
            trackedEquipmentError = "测试 BIS 地址已填入，点击“解析 URL”开始解析。";
        }
        if (ImGui.Button("解析 URL##tracked-equipment-bis-parse"))
        {
            TryDecodeBisUrl();
        }
        ImGui.SameLine();
        if (ImGui.Button("保存装备套装##tracked-equipment-set-new"))
        {
            if (trackedEquipmentBisPreview == null)
            {
                trackedEquipmentError = "请先解析有效的 BIS URL。";
            }
            else
            {
                var setName = string.IsNullOrWhiteSpace(trackedEquipmentSetName) ? "新装备套装" : trackedEquipmentSetName.Trim();
                configuration.TrackedEquipmentSets.Add(new TrackedEquipmentSet
                {
                    Name = setName,
                    JobKey = trackedEquipmentSetJob.Trim(),
                    SourceUrl = trackedEquipmentBisUrl.Trim(),
                    Slots = new Dictionary<string, uint>(trackedEquipmentBisSlots, StringComparer.Ordinal),
                });

                if (trackedEquipmentBisCreateList)
                {
                    var itemIds = trackedEquipmentBisPreview.ItemIds.Distinct().ToList();
                    configuration.TrackedEquipmentLists.Add(new TrackedEquipmentList(
                        Guid.NewGuid().ToString("N"), setName, itemIds));
                    foreach (var itemId in itemIds)
                    {
                        if (DalamudApi.DataManager.GetExcelSheet<Item>().TryGetRow(itemId, out var item)
                            && !configuration.TrackedEquipment.Any(entry => entry.ItemId == itemId))
                        {
                            configuration.TrackedEquipment.Add(new TrackedEquipment(itemId, item.Name.ExtractText()));
                        }
                    }
                }

                configuration.Save();
                trackedEquipmentSetName = string.Empty;
                trackedEquipmentSetJob = string.Empty;
                trackedEquipmentBisUrl = string.Empty;
                trackedEquipmentBisPreview = null;
                trackedEquipmentBisSlots.Clear();
                trackedEquipmentError = "装备套装已保存。";
            }
        }
        ImGui.SameLine();
        ImGui.Checkbox("同时生成多装备列表##tracked-equipment-bis-list", ref trackedEquipmentBisCreateList);

        if (trackedEquipmentBisPreview != null)
        {
            ImGui.Separator();
            ImGui.TextDisabled($"解析预览：{trackedEquipmentBisPreview.Job} · 等级 {trackedEquipmentBisPreview.JobLevel} · {trackedEquipmentBisSlots.Count}/12 部位有效");
            if (ImGui.BeginTable("tracked-equipment-bis-preview", 3, ImGuiTableFlags.Borders | ImGuiTableFlags.RowBg | ImGuiTableFlags.SizingStretchProp))
            {
                foreach (var slot in TrackedEquipmentSetSlotOrder)
                {
                    ImGui.TableNextRow();
                    ImGui.TableNextColumn();
                    ImGui.TextDisabled(slot);
                    ImGui.TableNextColumn();
                    if (TryGetTrackedEquipmentSetSlot(trackedEquipmentBisSlots, slot, out var itemId)
                        && DalamudApi.DataManager.GetExcelSheet<Item>().TryGetRow(itemId, out var item))
                    {
                        ImGui.TextUnformatted(item.Name.ExtractText());
                        ImGui.TableNextColumn();
                        ImGui.TextDisabled(itemId.ToString());
                    }
                    else
                    {
                        ImGui.TextDisabled("未识别");
                        ImGui.TableNextColumn();
                        ImGui.TextDisabled("—");
                    }
                }
                ImGui.EndTable();
            }
        }

        foreach (var set in configuration.TrackedEquipmentSets.ToArray())
        {
            ImGui.Separator();
            ImGui.TextUnformatted($"{set.Name}  ·  {set.JobKey}  ·  {set.Slots.Count}/12 部位");
            ImGui.SameLine();
            if (!string.IsNullOrWhiteSpace(set.SourceUrl)
                && ImGui.SmallButton($"打开分享网页##tracked-equipment-set-source-{set.Key}"))
            {
                OpenUrl(set.SourceUrl, "已打开 BIS 分享网页。", "打开 BIS 分享网页");
            }
            ImGui.SameLine();
            if (ImGui.SmallButton($"删除##tracked-equipment-set-delete-{set.Key}"))
            {
                configuration.TrackedEquipmentSets.Remove(set);
                configuration.Save();
                continue;
            }

            if (ImGui.BeginTable($"tracked-equipment-set-slots-{set.Key}", 2, ImGuiTableFlags.Borders | ImGuiTableFlags.RowBg | ImGuiTableFlags.SizingStretchProp))
            {
                foreach (var slot in TrackedEquipmentSetSlotOrder)
                {
                    ImGui.TableNextRow();
                    ImGui.TableNextColumn();
                    ImGui.TextDisabled(slot);
                    ImGui.TableNextColumn();
                    if (TryGetTrackedEquipmentSetSlot(set.Slots, slot, out var itemId)
                        && DalamudApi.DataManager.GetExcelSheet<Item>().TryGetRow(itemId, out var item))
                    {
                        ImGui.TextUnformatted(item.Name.ExtractText());
                    }
                    else
                    {
                        ImGui.TextDisabled("未识别");
                    }
                }
                ImGui.EndTable();
            }
        }
        if (trackedEquipmentError.Length > 0) ImGui.TextColored(new Vector4(1f, 0.65f, 0.35f, 1f), trackedEquipmentError);
    }

    private void TryDecodeBisUrl()
    {
        trackedEquipmentBisPreview = null;
        trackedEquipmentBisSlots.Clear();
        if (string.IsNullOrWhiteSpace(trackedEquipmentBisUrl))
        {
            trackedEquipmentError = "请先粘贴 BIS URL。";
            return;
        }

        try
        {
            var decoded = BisShareDecoder.Decode(trackedEquipmentBisUrl);
            var items = DalamudApi.DataManager.GetExcelSheet<Item>();
            var unknown = new List<uint>();
            var ringIndex = 1;
            foreach (var itemId in decoded.ItemIds)
            {
                if (!items.TryGetRow(itemId, out var item))
                {
                    unknown.Add(itemId);
                    continue;
                }

                var slot = ResolveBisSlot(item);
                if (slot == "戒指") slot = $"戒指{ringIndex++}";
                if (slot != null && !trackedEquipmentBisSlots.ContainsKey(slot)) trackedEquipmentBisSlots[slot] = itemId;
            }

            trackedEquipmentBisPreview = decoded;
            trackedEquipmentSetJob = string.IsNullOrWhiteSpace(trackedEquipmentSetJob) ? decoded.Job : trackedEquipmentSetJob;
            trackedEquipmentError = unknown.Count == 0
                ? "BIS URL 解析成功。"
                : $"BIS URL 解析成功；无法在客户端物品表找到 {unknown.Count} 个 ID。";
        }
        catch (Exception ex)
        {
            trackedEquipmentError = $"BIS URL 解析失败：{ex.Message}";
        }
    }

    private static string? ResolveBisSlot(Item item)
    {
        var category = item.EquipSlotCategory.Value;
        if (category.MainHand > 0) return "武器";
        if (category.Head > 0) return "头部";
        if (category.Body > 0) return "身体";
        if (category.Gloves > 0) return "手部";
        if (category.Legs > 0) return "腿部";
        if (category.Feet > 0) return "脚部";
        if (category.Ears > 0) return "耳饰";
        if (category.Neck > 0) return "项链";
        if (category.Wrists > 0) return "手镯";
        if (category.FingerL > 0 || category.FingerR > 0) return "戒指";
        return null;
    }

    private static bool TryGetTrackedEquipmentSetSlot(
        IReadOnlyDictionary<string, uint> slots,
        string slot,
        out uint itemId)
    {
        if (slots.TryGetValue(slot, out itemId)) return true;
        return slot == "武器" && slots.TryGetValue("主手", out itemId);
    }

    private void DrawTrackedEquipmentSettings()
    {
        var selectedList = GetSelectedTrackedEquipmentList();
        ImGui.TextUnformatted("物品 ID（每行一个，也可用逗号或空格分隔）");
        ImGui.InputTextMultiline("##tracked-equipment-ids", ref trackedEquipmentId, 8192,
            new Vector2(-1f, ImGui.GetTextLineHeightWithSpacing() * 5f));
        if (ImGui.Button("批量添加##tracked-equipment-add"))
        {
            var tokens = trackedEquipmentId.Split(new[] { ',', '，', ';', '；', '\r', '\n', '\t', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var existingIds = selectedList.ItemIds.ToHashSet();
            var items = DalamudApi.DataManager.GetExcelSheet<Item>();
            var invalid = new List<string>();
            var added = 0;
            foreach (var token in tokens.Distinct(StringComparer.Ordinal))
            {
                if (!uint.TryParse(token, out var itemId) || itemId == 0 || !items.TryGetRow(itemId, out var item))
                {
                    invalid.Add(token);
                    continue;
                }

                if (!existingIds.Add(itemId)) continue;
                selectedList.ItemIds.Add(itemId);
                if (!configuration.TrackedEquipment.Any(entry => entry.ItemId == itemId))
                    configuration.TrackedEquipment.Add(new TrackedEquipment(itemId, item.Name.ExtractText()));
                added++;
            }

            if (added > 0) configuration.Save();
            trackedEquipmentId = string.Join(Environment.NewLine, invalid);
            trackedEquipmentError = invalid.Count > 0
                ? $"新增 {added} 件；以下 ID 无效或不在物品表中：{string.Join("、", invalid)}"
                : $"新增 {added} 件；已有 ID 已跳过。";
        }

        if (trackedEquipmentError.Length > 0) ImGui.TextColored(new Vector4(1f, 0.45f, 0.4f, 1f), trackedEquipmentError);

        ImGui.Spacing();
        ImGui.TextUnformatted("物品名称（每行一个，按客户端名称精确匹配）");
        ImGui.InputTextMultiline("##tracked-equipment-names", ref trackedEquipmentName, 8192,
            new Vector2(-1f, ImGui.GetTextLineHeightWithSpacing() * 5f));
        if (ImGui.Button("按名称批量添加##tracked-equipment-add-names"))
        {
            var names = trackedEquipmentName
                .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(name => name.Trim())
                .Where(name => name.Length > 0)
                .Distinct(StringComparer.Ordinal)
                .ToArray();
            var itemsByName = DalamudApi.DataManager.GetExcelSheet<Item>()
                .Where(item => item.RowId > 0 && !string.IsNullOrWhiteSpace(item.Name.ExtractText()))
                .GroupBy(item => item.Name.ExtractText(), StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => group.First().RowId, StringComparer.Ordinal);
            var existingIds = selectedList.ItemIds.ToHashSet();
            var missing = new List<string>();
            var added = 0;
            foreach (var name in names)
            {
                if (!itemsByName.TryGetValue(name, out var itemId))
                {
                    missing.Add(name);
                    continue;
                }

                if (!existingIds.Add(itemId)) continue;
                selectedList.ItemIds.Add(itemId);
                if (!configuration.TrackedEquipment.Any(entry => entry.ItemId == itemId))
                    configuration.TrackedEquipment.Add(new TrackedEquipment(itemId, name));
                added++;
            }

            if (added > 0) configuration.Save();
            trackedEquipmentName = string.Join(Environment.NewLine, missing);
            trackedEquipmentError = missing.Count > 0
                ? $"新增 {added} 件；以下名称未匹配到物品：{string.Join("、", missing)}"
                : $"新增 {added} 件；已有 ID 已跳过。";
        }

        if (trackedEquipmentError.Length > 0) ImGui.TextColored(new Vector4(1f, 0.45f, 0.4f, 1f), trackedEquipmentError);

        if (ImGui.Button("批量添加雾忆装备##tracked-equipment-mist-memory"))
        {
            var existingIds = selectedList.ItemIds.ToHashSet();
            var added = 0;
            foreach (var item in DalamudApi.DataManager.GetExcelSheet<Item>())
            {
                var name = item.Name.ExtractText();
                if (!name.StartsWith("雾忆", StringComparison.Ordinal)
                    || item.EquipSlotCategory.RowId == 0
                    || !existingIds.Add(item.RowId))
                {
                    continue;
                }

                selectedList.ItemIds.Add(item.RowId);
                if (!configuration.TrackedEquipment.Any(entry => entry.ItemId == item.RowId))
                    configuration.TrackedEquipment.Add(new TrackedEquipment(item.RowId, name));
                added++;
            }

            if (added > 0) configuration.Save();
            trackedEquipmentError = string.Empty;
            PrintChat($"已新增 {added} 件雾忆装备；已有 ID 已跳过。");
        }

        ImGui.SameLine();
        if (ImGui.Button("导出 ID##tracked-equipment-export"))
        {
            try
            {
                var path = Path.Combine(DalamudApi.PluginInterface.GetPluginConfigDirectory(), "tracked-equipment-ids.txt");
                File.WriteAllLines(path, selectedList.ItemIds.Select(itemId => itemId.ToString()));
                trackedEquipmentError = $"已导出 {selectedList.ItemIds.Count} 个 ID：{path}";
            }
            catch (Exception ex)
            {
                trackedEquipmentError = $"导出失败：{ex.Message}";
                DalamudApi.Log.Error(ex, "Failed to export tracked equipment IDs.");
            }
        }

        ImGui.SameLine();
        if (ImGui.Button("导入 ID##tracked-equipment-import"))
        {
            try
            {
                var path = Path.Combine(DalamudApi.PluginInterface.GetPluginConfigDirectory(), "tracked-equipment-ids.txt");
                if (!File.Exists(path))
                {
                    trackedEquipmentError = $"导入失败：找不到文件 {path}";
                }
                else
                {
                    var existingIds = selectedList.ItemIds.ToHashSet();
                    var items = DalamudApi.DataManager.GetExcelSheet<Item>();
                    var added = 0;
                    var invalid = 0;
                    foreach (var line in File.ReadLines(path))
                    {
                        var token = line.Trim();
                        if (token.Length == 0) continue;
                        if (!uint.TryParse(token, out var itemId) || itemId == 0 || !items.TryGetRow(itemId, out var item))
                        {
                            invalid++;
                            continue;
                        }

                        if (!existingIds.Add(itemId)) continue;
                        selectedList.ItemIds.Add(itemId);
                        if (!configuration.TrackedEquipment.Any(entry => entry.ItemId == itemId))
                            configuration.TrackedEquipment.Add(new TrackedEquipment(itemId, item.Name.ExtractText()));
                        added++;
                    }

                    if (added > 0) configuration.Save();
                    trackedEquipmentError = $"导入完成：新增 {added}，无效 {invalid}，重复 ID 已跳过。文件：{path}";
                }
            }
            catch (Exception ex)
            {
                trackedEquipmentError = $"导入失败：{ex.Message}";
                DalamudApi.Log.Error(ex, "Failed to import tracked equipment IDs.");
            }
        }

        ImGui.SameLine();
        if (ImGui.Button("一键清空##tracked-equipment-clear")) ImGui.OpenPopup("tracked-equipment-clear-confirm");
        if (ImGui.BeginPopupModal("tracked-equipment-clear-confirm", ImGuiWindowFlags.AlwaysAutoResize))
        {
            ImGui.TextUnformatted("清空全部已录入的物品 ID 和所有角色的自定义位置快照？");
            if (ImGui.Button("确认清空##tracked-equipment-clear-confirm"))
            {
                configuration.TrackedEquipment.Clear();
                configuration.TrackedEquipmentLocationsByCharacter.Clear();
                configuration.TrackedEquipmentSyncTimesByCharacter.Clear();
                configuration.Save();
                trackedEquipmentId = string.Empty;
                trackedEquipmentError = string.Empty;
                ImGui.CloseCurrentPopup();
            }
            ImGui.SameLine();
            if (ImGui.Button("取消##tracked-equipment-clear-cancel")) ImGui.CloseCurrentPopup();
            ImGui.EndPopup();
        }

        ImGui.Separator();
        foreach (var entry in GetSelectedTrackedEquipmentEntries(selectedList).ToArray())
        {
            ImGui.TextUnformatted($"{entry.Name}  ·  {entry.ItemId}");
            ImGui.SameLine();
            if (ImGui.SmallButton($"移除##tracked-equipment-{entry.ItemId}"))
            {
                selectedList.ItemIds.Remove(entry.ItemId);
                configuration.TrackedEquipment.RemoveAll(item => item.ItemId == entry.ItemId);
                configuration.Save();
            }
        }
    }

    private TrackedEquipmentList GetSelectedTrackedEquipmentList()
    {
        var selected = configuration.TrackedEquipmentLists.FirstOrDefault(list => list.Key == trackedEquipmentSelectedListKey);
        if (selected != null) return selected;
        selected = configuration.TrackedEquipmentLists.FirstOrDefault()
            ?? new TrackedEquipmentList("default", "默认多装备列表", new List<uint>());
        if (!configuration.TrackedEquipmentLists.Contains(selected)) configuration.TrackedEquipmentLists.Add(selected);
        trackedEquipmentSelectedListKey = selected.Key;
        return selected;
    }

    private static IReadOnlyList<TrackedEquipment> GetSelectedTrackedEquipmentEntries(TrackedEquipmentList list)
    {
        var items = DalamudApi.DataManager.GetExcelSheet<Item>();
        return list.ItemIds.Distinct()
            .Select(itemId => items.TryGetRow(itemId, out var item) ? new TrackedEquipment(itemId, item.Name.ExtractText()) : null)
            .Where(item => item != null)
            .Select(item => item!)
            .OrderBy(entry => items.TryGetRow(entry.ItemId, out var item) ? GetTrackedEquipmentSlotOrder(item) : int.MaxValue)
            .ToArray();
    }

    private static int GetTrackedEquipmentSlotOrder(Item item)
    {
        if (IsTrackedEquipmentFood(item)) return 10;
        var slot = ResolveBisSlot(item);
        return slot switch
        {
            "武器" => 0,
            "头部" => 1,
            "身体" => 2,
            "手部" => 3,
            "腿部" => 4,
            "脚部" => 5,
            "耳饰" => 6,
            "项链" => 7,
            "手镯" => 8,
            "戒指" => 9,
            _ => 11,
        };
    }

    private static bool IsTrackedEquipmentFood(Item item)
        => item.ItemAction.RowId != 0
            && item.ItemAction.Value.Action.RowId == 846;

    private void DrawTrackedEquipmentLookup()
    {
        ImGui.TextUnformatted("检索装备名称中的关键词");
        ImGui.SetNextItemWidth(280f);
        ImGui.InputTextWithHint("##tracked-equipment-lookup-keyword", "例如：雾忆", ref trackedEquipmentLookupKeyword, 128);
        ImGui.SameLine();
        var items = string.IsNullOrWhiteSpace(trackedEquipmentLookupKeyword)
            ? Array.Empty<Item>()
            : DalamudApi.DataManager.GetExcelSheet<Item>()
                .Where(item => item.RowId > 0
                    && item.EquipSlotCategory.RowId != 0
                    && item.Name.ExtractText().Contains(trackedEquipmentLookupKeyword.Trim(), StringComparison.OrdinalIgnoreCase))
                .ToArray();
        if (ImGui.Button("复制 ID##tracked-equipment-lookup-copy"))
        {
            ImGui.SetClipboardText(string.Join(Environment.NewLine, items.Select(item => item.RowId)));
            trackedEquipmentError = $"已复制 {items.Length} 个匹配 ID。";
        }

        ImGui.TextDisabled($"匹配 {items.Length} 件装备");
        if (trackedEquipmentError.StartsWith("已复制", StringComparison.Ordinal))
        {
            ImGui.TextColored(new Vector4(0.55f, 0.85f, 0.68f, 1f), trackedEquipmentError);
        }

        if (items.Length == 0)
        {
            ImGui.TextDisabled(string.IsNullOrWhiteSpace(trackedEquipmentLookupKeyword) ? "请输入关键词。" : "没有匹配的装备。");
            return;
        }

        if (ImGui.BeginTable("tracked-equipment-lookup-table", 3, ImGuiTableFlags.Borders | ImGuiTableFlags.RowBg | ImGuiTableFlags.ScrollY, new Vector2(0f, 300f)))
        {
            ImGui.TableSetupColumn("物品 ID", ImGuiTableColumnFlags.WidthFixed, 100f);
            ImGui.TableSetupColumn("装备名称", ImGuiTableColumnFlags.WidthStretch);
            ImGui.TableSetupColumn("装备栏", ImGuiTableColumnFlags.WidthFixed, 110f);
            ImGui.TableHeadersRow();
            foreach (var item in items)
            {
                ImGui.TableNextRow();
                ImGui.TableNextColumn();
                ImGui.TextUnformatted(item.RowId.ToString());
                ImGui.TableNextColumn();
                ImGui.TextUnformatted(item.Name.ExtractText());
                ImGui.TableNextColumn();
                ImGui.TextDisabled(item.EquipSlotCategory.RowId.ToString());
            }
            ImGui.EndTable();
        }
    }

    private void DrawTrackedEquipmentLocations(TrackedEquipmentList? list = null)
    {
        list ??= GetSelectedTrackedEquipmentList();
        var entries = GetSelectedTrackedEquipmentEntries(list);
        var characterKey = GetCurrentCharacterKey();
        var canSync = characterKey.Length > 0;
        if (!canSync) ImGui.BeginDisabled();
        if (ImGui.Button("同步当前角色##tracked-equipment-sync"))
        {
            var snapshot = new Dictionary<uint, List<string>>();
            foreach (var entry in entries)
            {
                snapshot[entry.ItemId] = FindTrackedEquipmentLocations(entry.ItemId).ToList();
            }

            configuration.TrackedEquipmentLocationsByCharacter[characterKey] = snapshot;
            configuration.TrackedEquipmentSyncTimesByCharacter[characterKey] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            configuration.Save();
        }
        if (!canSync) ImGui.EndDisabled();

        ImGui.SameLine();
        ImGui.TextDisabled(canSync && configuration.TrackedEquipmentSyncTimesByCharacter.TryGetValue(characterKey, out var time)
            ? $"上次同步：{time}"
            : "尚未同步当前角色");
        ImGui.SetNextItemWidth(220f);
        ImGui.InputTextWithHint("##tracked-equipment-search", "搜索装备名称或 ID", ref trackedEquipmentSearch, 128);
        ImGui.SameLine();
        var backpackFirst = configuration.TrackedEquipmentBackpackFirst;
        if (ImGui.Checkbox("背包优先##tracked-equipment-backpack-first", ref backpackFirst))
        {
            configuration.TrackedEquipmentBackpackFirst = backpackFirst;
            configuration.Save();
        }
        if (!canSync)
        {
            ImGui.TextDisabled("登录角色后可同步装备位置。");
            return;
        }

        if (entries.Count == 0)
        {
            ImGui.TextDisabled("暂无装备记录。");
            return;
        }

        configuration.TrackedEquipmentLocationsByCharacter.TryGetValue(characterKey, out var savedLocations);
        var filtered = entries.Where(entry =>
            trackedEquipmentSearch.Length == 0
            || entry.Name.Contains(trackedEquipmentSearch, StringComparison.OrdinalIgnoreCase)
            || entry.ItemId.ToString().Contains(trackedEquipmentSearch, StringComparison.Ordinal)).ToArray();
        if (configuration.TrackedEquipmentBackpackFirst && savedLocations != null)
        {
            filtered = filtered.OrderByDescending(entry => savedLocations.TryGetValue(entry.ItemId, out var locations)
                && locations.Contains("背包")).ToArray();
        }
        var foundCount = filtered.Count(entry => savedLocations != null
            && savedLocations.TryGetValue(entry.ItemId, out var locations)
            && locations.Any(location => !location.EndsWith(":unloaded", StringComparison.Ordinal)));
        var retainers = GetTrackedEquipmentRetainers();
        var coverage = GetRetainerCacheCoverage();
        ImGui.TextDisabled($"装备 {filtered.Length}/{entries.Count}  ·  已找到 {foundCount}  ·  雇员缓存 {coverage.Cached}/{coverage.Total}");
        var flags = ImGuiTableFlags.Borders | ImGuiTableFlags.RowBg | ImGuiTableFlags.ScrollX | ImGuiTableFlags.ScrollY | ImGuiTableFlags.Resizable | ImGuiTableFlags.SizingStretchProp;
        if (ImGui.BeginTable("tracked-equipment-location-table", 7, flags, new Vector2(0f, MathF.Max(160f, ImGui.GetContentRegionAvail().Y - ImGui.GetTextLineHeightWithSpacing() * 2f))))
        {
            ImGui.TableSetupColumn("装备", ImGuiTableColumnFlags.WidthStretch, 3f);
            ImGui.TableSetupColumn("背包", ImGuiTableColumnFlags.WidthStretch, 1f);
            ImGui.TableSetupColumn("兵装库", ImGuiTableColumnFlags.WidthStretch, 1f);
            ImGui.TableSetupColumn("陆行鸟鞍囊", ImGuiTableColumnFlags.WidthStretch, 1.6f);
            ImGui.TableSetupColumn("雇员", ImGuiTableColumnFlags.WidthStretch, 3f);
            ImGui.TableSetupColumn("投影台", ImGuiTableColumnFlags.WidthStretch, 1f);
            ImGui.TableSetupColumn("收藏柜", ImGuiTableColumnFlags.WidthStretch, 1f);
            ImGui.TableHeadersRow();

            foreach (var entry in filtered)
            {
                List<string>? stored = null;
                savedLocations?.TryGetValue(entry.ItemId, out stored);
                var synced = stored != null;
                ImGui.TableNextRow();
                ImGui.TableNextColumn();
                ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(0.55f, 0.85f, 0.82f, 1f));
                var openWiki = ImGui.Selectable($"{entry.Name}##tracked-equipment-wiki-{entry.ItemId}");
                ImGui.PopStyleColor();
                if (ImGui.IsItemHovered()) ImGui.SetTooltip("左键打开物品 Wiki，右键打开菜单");
                if (openWiki)
                {
                    OpenTrackedEquipmentWiki(entry);
                }

                if (ImGui.BeginPopupContextItem($"tracked-equipment-menu-{entry.ItemId}"))
                {
                    if (ImGui.MenuItem($"打开 Wiki##tracked-equipment-menu-wiki-{entry.ItemId}"))
                    {
                        OpenTrackedEquipmentWiki(entry);
                    }

                    if (ImGui.MenuItem($"检索##tracked-equipment-menu-lookup-{entry.ItemId}"))
                    {
                        var items = DalamudApi.DataManager.GetExcelSheet<Item>();
                        var searchName = items.TryGetRow(entry.ItemId, out var searchItem) ? searchItem.Name.ExtractText() : entry.Name;
                        DalamudApi.Commands.ProcessCommand($"/isearch {searchName}");
                        PrintChat($"已请求游戏检索：{searchName}（/isearch {searchName}）");
                    }

                    if (ImGui.MenuItem($"复制道具名##tracked-equipment-menu-copy-{entry.ItemId}"))
                    {
                        ImGui.SetClipboardText(entry.Name);
                        PrintChat($"已复制道具名：{entry.Name}");
                    }

                    if (ImGui.MenuItem($"删除##tracked-equipment-menu-delete-{entry.ItemId}"))
                    {
                        list.ItemIds.Remove(entry.ItemId);
                        configuration.TrackedEquipment.RemoveAll(item => item.ItemId == entry.ItemId);
                        configuration.Save();
                        PrintChat($"已从装备列表移除：{entry.Name}");
                    }

                    ImGui.EndPopup();
                }

                ImGui.TableNextColumn();
                DrawTrackedEquipmentCell(stored, synced, "背包");
                ImGui.TableNextColumn();
                DrawTrackedEquipmentCell(stored, synced, "兵装库", "装备中");
                ImGui.TableNextColumn();
                DrawTrackedEquipmentCell(stored, synced, "陆行鸟鞍囊");
                ImGui.TableNextColumn();
                if (!synced)
                {
                    ImGui.TextDisabled("未同步");
                }
                else
                {
                    var matchedRetainers = retainers.Where(retainer => stored!.Contains($"retainer:{retainer.Id}:cached"))
                        .Select(retainer => retainer.Name).ToArray();
                    if (matchedRetainers.Length > 0)
                        ImGui.TextColored(new Vector4(0.55f, 0.85f, 0.68f, 1f), $"找到（{string.Join("、", matchedRetainers)}）");
                    else if (stored!.Contains("retainer:cache:matched"))
                        ImGui.TextColored(new Vector4(0.55f, 0.85f, 0.68f, 1f), "找到（雇员缓存）");
                    else
                        ImGui.TextDisabled("—");
                }
                ImGui.TableNextColumn();
                DrawTrackedEquipmentCell(stored, synced, "投影台");
                ImGui.TableNextColumn();
                DrawTrackedEquipmentCell(stored, synced, "收藏柜");
            }
            ImGui.EndTable();
        }

        ImGui.TextDisabled("鞍囊与雇员位置依赖客户端缓存；未加载的雇员无法确认。");
    }

    private static void OpenTrackedEquipmentWiki(TrackedEquipment entry)
    {
        var items = DalamudApi.DataManager.GetExcelSheet<Item>();
        var wikiName = items.TryGetRow(entry.ItemId, out var item) ? item.Name.ExtractText() : entry.Name;
        OpenUrl($"https://ff14.huijiwiki.com/wiki/{Uri.EscapeDataString($"物品:{wikiName}")}");
    }

    private static void DrawTrackedEquipmentCell(IReadOnlyCollection<string>? locations, bool synced, params string[] names)
    {
        if (!synced)
        {
            ImGui.TextDisabled("未同步");
        }
        else if (names.Any(name => locations!.Contains(name)))
        {
            ImGui.TextColored(new Vector4(0.55f, 0.85f, 0.68f, 1f), "找到");
        }
        else if (names.Any(name => locations!.Contains($"{name}（缓存）")))
        {
            ImGui.TextColored(new Vector4(0.60f, 0.78f, 0.95f, 1f), "缓存命中");
        }
        else
        {
            ImGui.TextDisabled("—");
        }
    }

    private static unsafe IReadOnlyList<(ulong Id, string Name)> GetTrackedEquipmentRetainers()
    {
        var manager = RetainerManager.Instance();
        if (manager == null) return Array.Empty<(ulong, string)>();
        var result = new List<(ulong, string)>();
        for (var index = 0; index < manager->GetRetainerCount(); index++)
        {
            var retainer = manager->Retainers[index];
            if (retainer.RetainerId == 0) continue;
            result.Add((retainer.RetainerId, string.IsNullOrWhiteSpace(retainer.NameString)
                ? $"雇员 {index + 1}" : retainer.NameString));
        }
        return result;
    }

    private static unsafe IReadOnlyList<string> FindTrackedEquipmentLocations(uint itemId)
    {
        var locations = new List<string>();
        var inventoryManager = InventoryManager.Instance();
        if (inventoryManager != null)
        {
            foreach (var (type, label) in new[]
            {
                (InventoryType.Inventory1, "背包"), (InventoryType.Inventory2, "背包"),
                (InventoryType.Inventory3, "背包"), (InventoryType.Inventory4, "背包"),
                (InventoryType.ArmoryMainHand, "兵装库"), (InventoryType.ArmoryOffHand, "兵装库"),
                (InventoryType.ArmoryHead, "兵装库"), (InventoryType.ArmoryBody, "兵装库"),
                (InventoryType.ArmoryHands, "兵装库"), (InventoryType.ArmoryLegs, "兵装库"),
                (InventoryType.ArmoryFeets, "兵装库"), (InventoryType.ArmoryEar, "兵装库"),
                (InventoryType.ArmoryNeck, "兵装库"), (InventoryType.ArmoryWrist, "兵装库"),
                (InventoryType.ArmoryRings, "兵装库"), (InventoryType.ArmorySoulCrystal, "兵装库"),
                (InventoryType.EquippedItems, "装备中"),
                (InventoryType.SaddleBag1, "陆行鸟鞍囊"), (InventoryType.SaddleBag2, "陆行鸟鞍囊"),
                (InventoryType.PremiumSaddleBag1, "陆行鸟鞍囊"), (InventoryType.PremiumSaddleBag2, "陆行鸟鞍囊"),
            })
            {
                var container = inventoryManager->GetInventoryContainer(type);
                if (container == null || !container->IsLoaded) continue;
                for (var index = 0; index < container->Size; index++)
                {
                    if (NormalizeItemId(container->GetInventorySlot(index)->ItemId) != itemId) continue;
                    if (!locations.Contains(label)) locations.Add(label);
                    break;
                }
            }
        }

        var finder = ItemFinderModule.Instance();
        if (finder != null && (ContainsItemId(finder->SaddleBagItemIds, itemId) || ContainsItemId(finder->PremiumSaddleBagItemIds, itemId))
            && !locations.Contains("陆行鸟鞍囊")) locations.Add("陆行鸟鞍囊（缓存）");
        if (finder != null)
        {
            var dresserCache = new HashSet<uint>();
            foreach (var cacheId in finder->GlamourDresserItemIds)
            {
                AddDresserCacheItemId(dresserCache, cacheId);
            }

            if (dresserCache.Contains(itemId)) locations.Add("投影台（缓存）");
            var cabinetRow = DalamudApi.DataManager.GetExcelSheet<Cabinet>()
                .FirstOrDefault(row => row.Item.RowId == itemId);
            if (cabinetRow.RowId > 0 && IsCabinetItemOwned(cabinetRow.RowId, finder))
                locations.Add("收藏柜");
        }

        var retainers = RetainerManager.Instance();
        if (retainers == null) return locations;
        var matchedByCache = false;
        var namedMatch = false;
        for (var index = 0; index < retainers->GetRetainerCount(); index++)
        {
            var retainer = retainers->Retainers[index];
            if (retainer.RetainerId == 0) continue;
            var loaded = false;
            if (finder != null)
            {
                foreach (var cached in finder->RetainerInventories)
                {
                    if (cached.Item1 != retainer.RetainerId || cached.Item2.Value == null) continue;
                    loaded = true;
                    if (ContainsItemId(cached.Item2.Value->ItemIds, itemId) || ContainsItemId(cached.Item2.Value->EquippedItemIds, itemId))
                    {
                        locations.Add($"retainer:{retainer.RetainerId}:cached");
                        namedMatch = true;
                    }
                    break;
                }
            }
            if (!loaded) locations.Add($"retainer:{retainer.RetainerId}:unloaded");
        }

        if (!namedMatch && finder != null)
        {
            foreach (var cached in finder->RetainerInventories)
            {
                var retainer = cached.Item2.Value;
                if (retainer == null) continue;
                if (ContainsItemId(retainer->ItemIds, itemId) || ContainsItemId(retainer->EquippedItemIds, itemId))
                {
                    matchedByCache = true;
                    break;
                }
            }
        }

        if (matchedByCache) locations.Add("retainer:cache:matched");
        return locations;
    }

    private void DrawMainToolbar(string title)
    {
        ImGui.TextUnformatted(title);
        ImGui.SameLine();
        ImGui.TextDisabled("/ 当前角色维度保存进度");
        ImGui.SameLine(ImGui.GetWindowContentRegionMax().X - 124f);
        if (ImGui.Button("刷新扫描##hub-sync"))
        {
            SyncAllCurrentCharacterProgress();
        }
    }

    private void DrawWeaponHubOverview()
    {
        var characterKey = GetCurrentCharacterKey();
        var syncedItems = characterKey.Length > 0 && configuration.WeaponProgressItemsByCharacter.TryGetValue(characterKey, out var stored)
            ? stored
            : new Dictionary<string, List<uint>>();
        var series = GetOverviewSeries();
        var ownedJobs = series.Sum(entry => CountOwnedJobs(entry.SeriesKey, entry.Jobs, entry.Stages, entry.ItemLookup, syncedItems));
        var totalJobs = series.Sum(GetOverviewTotal);
        var ultimateOwned = CountOwnedStages("ultimate", RelicWeaponGuide.UltimateWeaponJobs, RelicWeaponGuide.UltimateProgressStages, GetUltimateWeaponItemLookup(), syncedItems);
        var ultimateTotal = RelicWeaponGuide.UltimateWeaponJobs.Sum(job => RelicWeaponGuide.UltimateProgressStages.Count(stage => GetUltimateWeaponItemLookup().ContainsKey((job.Key, stage.Key))));
        var yokaiOwned = characterKey.Length > 0 && configuration.YokaiOwnedRewardKeysByCharacter.TryGetValue(characterKey, out var yokaiKeys) ? yokaiKeys.Count : 0;
        var retainerCoverage = GetRetainerCacheCoverage();

        if (ImGui.BeginTable("weapon-hub-summary", 4, ImGuiTableFlags.SizingStretchSame | ImGuiTableFlags.PadOuterX))
        {
            DrawSummaryCard("武器收藏", $"{ownedJobs}/{totalJobs}", "深武按独立职业阶段格统计");
            DrawSummaryCard("绝武收藏", $"{ultimateOwned}/{ultimateTotal}", "七个绝本独立统计");
            DrawSummaryCard("妖表奖励", $"{yokaiOwned}/{YokaiWatchGuide.Rewards.Count}", "宠物、武器与坐骑");
            var syncTime = characterKey.Length > 0 && configuration.WeaponProgressSyncTimes.TryGetValue(characterKey, out var time) ? time : "未同步";
            DrawSummaryCard("库存覆盖", $"{retainerCoverage.Current}/{retainerCoverage.Total} 雇员", $"最近同步：{syncTime}");
            ImGui.EndTable();
        }

        ImGui.Spacing();
        ImGui.TextColored(new Vector4(0.58f, 0.86f, 0.90f, 1f), "系列收藏");
        if (ImGui.BeginTable("overview-series-grid", 2, ImGuiTableFlags.SizingStretchSame | ImGuiTableFlags.PadOuterX))
        {
            foreach (var entry in series)
            {
                var owned = CountOwnedJobs(entry.SeriesKey, entry.Jobs, entry.Stages, entry.ItemLookup, syncedItems);
                DrawOverviewSeriesCard(entry, owned);
            }

            ImGui.EndTable();
        }

        ImGui.Spacing();
        if (ImGui.BeginTable("overview-bottom-grid", 2, ImGuiTableFlags.SizingStretchSame | ImGuiTableFlags.PadOuterX))
        {
            ImGui.TableNextColumn();
            ImGui.TextColored(new Vector4(0.58f, 0.86f, 0.90f, 1f), "同步覆盖");
            ImGui.TextDisabled("背包、兵装库与装备中：实时读取");
            ImGui.TextDisabled("鞍囊、收藏柜与投影台：读取游戏缓存（可能不是最新数据）");
            ImGui.TextDisabled($"雇员库存：{retainerCoverage.Current}/{retainerCoverage.Total} 个已在本次登录后打开并刷新，{retainerCoverage.Cached}/{retainerCoverage.Total} 个已缓存（可能不是最新数据）");
            if (retainerCoverage.Total > retainerCoverage.Current)
            {
                ImGui.TextColored(new Vector4(0.92f, 0.72f, 0.38f, 1f), "未打开的雇员可能使用旧缓存。");
            }

            ImGui.TextDisabled("/道具检索 物品 可刷新投影台");

            ImGui.TableNextColumn();
            ImGui.TextColored(new Vector4(0.58f, 0.86f, 0.90f, 1f), "快捷入口");
            if (ImGui.Button("幻武进度##overview-phantom", new Vector2(120f, 0f))) selectedMainSection = GetMainSectionIndex("phantom");
            ImGui.SameLine();
            if (ImGui.Button("绝武总进度##overview-ultimate", new Vector2(120f, 0f)))
            {
                selectedMainSection = GetMainSectionIndex("ultimate");
                stageSelectedSeries.Remove("ultimate");
                progressSeriesKey = "ultimate";
            }
            if (ImGui.Button("前往幻境村##overview-village", new Vector2(120f, 0f))) vnav.GoToOccultVillage();
            ImGui.SameLine();
            if (ImGui.Button("当前联动##overview-yokai", new Vector2(120f, 0f))) selectedMainSection = GetMainSectionIndex("yokai");
            ImGui.EndTable();
        }
    }

    private static void DrawSummaryCard(string title, string value, string note)
    {
        ImGui.TableNextColumn();
        var cursor = ImGui.GetCursorScreenPos();
        var width = Math.Max(150f, ImGui.GetColumnWidth() - 8f);
        var size = new Vector2(width, 78f);
        var drawList = ImGui.GetWindowDrawList();
        drawList.AddRectFilled(cursor, cursor + size, ImGui.GetColorU32(new Vector4(0.10f, 0.13f, 0.16f, 0.92f)), 8f);
        drawList.AddRect(cursor, cursor + size, ImGui.GetColorU32(new Vector4(0.22f, 0.31f, 0.36f, 1f)), 8f);
        ImGui.SetCursorScreenPos(cursor + new Vector2(12f, 10f));
        ImGui.TextDisabled(title);
        ImGui.SetCursorScreenPos(cursor + new Vector2(12f, 30f));
        ImGui.TextUnformatted(value);
        ImGui.SetCursorScreenPos(cursor + new Vector2(12f, 52f));
        ImGui.TextDisabled(note);
        ImGui.SetCursorScreenPos(cursor + new Vector2(0f, size.Y + 8f));
    }

    private IReadOnlyList<OverviewSeries> GetOverviewSeries()
        => new[]
    {
        new OverviewSeries("zodiac", "zodiac", "古武", "Zodiac", RelicWeaponGuide.ZodiacWeaponJobs, RelicWeaponGuide.ZodiacProgressStages, GetZodiacWeaponItemLookup()),
        new OverviewSeries("anima", "anima", "魂武", "Anima", RelicWeaponGuide.AnimaWeaponJobs, RelicWeaponGuide.AnimaProgressStages, GetAnimaWeaponItemLookup()),
        new OverviewSeries("eureka", "eureka", "优武", "Eurekan", RelicWeaponGuide.EurekaWeaponJobs, RelicWeaponGuide.EurekaProgressStages, GetEurekaWeaponItemLookup()),
        new OverviewSeries("resistance", "resistance", "义武", "Resistance", RelicWeaponGuide.ResistanceWeaponJobs, RelicWeaponGuide.ResistanceProgressStages, GetResistanceWeaponItemLookup()),
        new OverviewSeries("manderville", "manderville", "曼德维尔武器", "Manderville", MandervilleWeaponGuide.WeaponJobs, MandervilleWeaponGuide.ProgressStages, GetMandervilleWeaponItemLookup()),
        new OverviewSeries("elegant", "elegant", "雅武", "Elegant Weapons", RelicWeaponGuide.ElegantWeaponJobs, RelicWeaponGuide.ElegantProgressStages, GetElegantWeaponItemLookup()),
        new OverviewSeries("phantom", "phantom", "幻境武器", "5 个阶段", PhantomWeaponGuide.WeaponJobs, PhantomWeaponGuide.ProgressStages, GetPhantomWeaponItemLookup()),
        new OverviewSeries("skysteel", "skysteel", "天钢工具", "Skysteel", RelicWeaponGuide.SkysteelToolJobs, RelicWeaponGuide.SkysteelProgressStages, GetSkysteelToolItemLookup()),
        new OverviewSeries("splendorous", "splendorous", "莫雯工具", "Splendorous", RelicWeaponGuide.SplendorousToolJobs, RelicWeaponGuide.SplendorousProgressStages, GetSplendorousToolItemLookup()),
        new OverviewSeries("cosmic", "cosmic", "宇宙工具", "Cosmic", RelicWeaponGuide.CosmicToolJobs, RelicWeaponGuide.CosmicProgressStages, GetCosmicToolItemLookup()),
        new OverviewSeries("ultimate", "ultimate", "绝境战武器", "7 个绝本", RelicWeaponGuide.UltimateWeaponJobs, RelicWeaponGuide.UltimateProgressStages, GetUltimateWeaponItemLookup()),
    }.Concat(DeepDungeonWeaponGuide.Series.Select(series => new OverviewSeries("deep-dungeon", series.SeriesKey, series.Name, $"{series.Version} / 等级 {series.EntryLevel}", series.Jobs, series.Stages, GetDeepDungeonWeaponItemLookup(series)))).ToArray();

    private static int CountOwnedJobs(
        string seriesKey,
        IReadOnlyList<PhantomWeaponJob> jobs,
        IReadOnlyList<PhantomWeaponProgressStage> stages,
        IReadOnlyDictionary<(string JobKey, string StageKey), IReadOnlyList<Item>> itemLookup,
        IReadOnlyDictionary<string, List<uint>> syncedItems)
        => seriesKey.StartsWith("deep-dungeon-", StringComparison.Ordinal)
            ? jobs.Sum(job => stages.Count(stage => IsStageOwned(seriesKey, job, stage, itemLookup, syncedItems)))
            : jobs.Count(job => GetHighestSyncedStage(seriesKey, job, stages, itemLookup, syncedItems) != null);

    private static int GetOverviewTotal(OverviewSeries entry)
        => entry.SeriesKey.StartsWith("deep-dungeon-", StringComparison.Ordinal)
            ? entry.Jobs.Count * entry.Stages.Count
            : entry.Jobs.Count;

    private static int CountOwnedStages(
        string seriesKey,
        IReadOnlyList<PhantomWeaponJob> jobs,
        IReadOnlyList<PhantomWeaponProgressStage> stages,
        IReadOnlyDictionary<(string JobKey, string StageKey), IReadOnlyList<Item>> itemLookup,
        IReadOnlyDictionary<string, List<uint>> syncedItems)
        => jobs.Sum(job => stages.Count(stage => GetSyncedStageItems(seriesKey, job, stage, itemLookup, syncedItems).Any()));

    private int GetOwnedStageCount(
        string seriesKey,
        IReadOnlyList<PhantomWeaponJob> jobs,
        IReadOnlyList<PhantomWeaponProgressStage> stages,
        IReadOnlyDictionary<(string JobKey, string StageKey), IReadOnlyList<Item>> itemLookup)
    {
        var characterKey = GetCurrentCharacterKey();
        if (characterKey.Length == 0 || !configuration.WeaponProgressItemsByCharacter.TryGetValue(characterKey, out var syncedItems))
        {
            return 0;
        }

        return jobs.Sum(job => stages.Count(stage => IsStageOwned(seriesKey, job, stage, itemLookup, syncedItems)));
    }

    private void DrawOverviewSeriesCard(OverviewSeries entry, int owned)
    {
        ImGui.TableNextColumn();
        var cursor = ImGui.GetCursorScreenPos();
        var width = Math.Max(220f, ImGui.GetColumnWidth() - 8f);
        var size = new Vector2(width, 82f);
        var drawList = ImGui.GetWindowDrawList();
        var total = GetOverviewTotal(entry);
        var ratio = total == 0 ? 0f : owned / (float)total;
        var accent = entry.SeriesKey == "ultimate"
            ? new Vector4(0.66f, 0.58f, 0.91f, 1f)
            : IsToolSeries(entry.SeriesKey)
                ? new Vector4(0.87f, 0.58f, 0.38f, 1f)
                : new Vector4(0.40f, 0.83f, 0.79f, 1f);

        drawList.AddRectFilled(cursor, cursor + size, ImGui.GetColorU32(new Vector4(0.09f, 0.13f, 0.16f, 0.94f)), 8f);
        drawList.AddRect(cursor, cursor + size, ImGui.GetColorU32(new Vector4(0.19f, 0.27f, 0.31f, 1f)), 8f);
        drawList.AddRectFilled(cursor + new Vector2(12f, 60f), cursor + new Vector2(width - 12f, 66f), ImGui.GetColorU32(new Vector4(0.16f, 0.21f, 0.23f, 1f)), 3f);
        drawList.AddRectFilled(cursor + new Vector2(12f, 60f), cursor + new Vector2(12f + (width - 24f) * ratio, 66f), ImGui.GetColorU32(accent), 3f);

        ImGui.SetCursorScreenPos(cursor + new Vector2(12f, 10f));
        ImGui.TextUnformatted(entry.Name);
        ImGui.SetCursorScreenPos(cursor + new Vector2(12f, 32f));
        ImGui.TextDisabled(entry.Note);
        ImGui.SetCursorScreenPos(cursor + new Vector2(width - 60f, 12f));
        ImGui.TextColored(accent, $"{owned}/{total}");
        ImGui.SetCursorScreenPos(cursor);
        if (ImGui.InvisibleButton($"overview-series-{entry.SeriesKey}", size))
        {
            selectedMainSection = GetMainSectionIndex(entry.SectionKey);
        }

        if (ImGui.IsItemHovered())
        {
            ImGui.SetTooltip($"{entry.Name}\n已持有 {(entry.SeriesKey.StartsWith("deep-dungeon-", StringComparison.Ordinal) ? "职业阶段格" : "职业")} {owned}/{total}\n点击进入系列页面");
        }

        ImGui.SetCursorScreenPos(cursor + new Vector2(0f, size.Y + 6f));
    }

    private void SyncAllCurrentCharacterProgress()
    {
        var characterKey = GetCurrentCharacterKey();
        if (characterKey.Length == 0)
        {
            return;
        }

        foreach (var entry in GetOverviewSeries())
        {
            SyncCurrentCharacterWeaponProgress(characterKey, entry.SeriesKey, entry.Jobs, entry.Stages, entry.ItemLookup);
        }

        yokaiResults = yokaiProgress.ScanCurrentCharacter();
        configuration.YokaiOwnedRewardKeysByCharacter[characterKey] = yokaiResults.Where(reward => reward.Owned).Select(reward => reward.Key).ToList();
        configuration.YokaiSyncTimesByCharacter[characterKey] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        configuration.Save();
    }

    private static unsafe (int Current, int Cached, int Total) GetRetainerCacheCoverage()
    {
        var finder = ItemFinderModule.Instance();
        if (finder == null)
        {
            return (0, 0, 0);
        }

        var current = 0;
        var cached = 0;
        var total = 0;
        foreach (var entry in finder->RetainerInventories)
        {
            total++;
            if (!entry.Item2.IsNull)
            {
                cached++;
            }

            if (finder->IsRetainerCurrent(entry.Item1))
            {
                current++;
            }
        }

        return (current, cached, total);
    }

    private void DrawPhantomWeaponWorkspace()
    {
        DrawPhantomToolbar();
        ImGui.Separator();
        DrawStageTabs();
    }

    private void DrawPhantomToolbar()
    {
        if (ImGui.Button("重置当前阶段进度"))
        {
            ResetCurrentStage();
        }

        ImGui.SameLine();
        DrawWikiButton("打开幻境武器 Wiki", "phantom", "https://ff14.huijiwiki.com/wiki/%E5%B9%BB%E5%A2%83%E6%AD%A6%E5%99%A8");
        ImGui.SameLine();
        var monitorPhantom = configuration.ShowSecretTargetsInFloatingWindow || configuration.ShowSecretDutiesInFloatingWindow;
        if (ImGui.Checkbox("监控幻武##phantom-floating-window", ref monitorPhantom))
        {
            configuration.ShowSecretTargetsInFloatingWindow = monitorPhantom;
            configuration.ShowSecretDutiesInFloatingWindow = monitorPhantom;
            configuration.Save();
        }

        ImGui.SameLine();
        var autoMarkKills = configuration.AutoMarkSecretKills;
        if (ImGui.Checkbox("自动标记击杀##phantom-auto-mark-kills", ref autoMarkKills))
        {
            configuration.AutoMarkSecretKills = autoMarkKills;
            configuration.Save();
        }
    }

    private static void DrawWeaponSeriesPlaceholder(string name)
    {
        ImGui.Spacing();
        ImGui.TextColored(new Vector4(0.58f, 0.86f, 0.90f, 1f), name);
        ImGui.TextWrapped("该武器系列入口已预留。后续接入时复用幻武进度页的职业卡片、阶段胶囊、图标和按角色同步逻辑，只替换阶段资料、物品 RowId/名称和系列专属任务面板。 ");
        ImGui.BulletText("通用层：职业、阶段、物品持有、材料进度、任务勾选。");
        ImGui.BulletText("专属层：古武书籍/魂武水晶砂/优武禁地等级/义武战线/曼武任务货币等。 ");
    }

    private void DrawRelicSeriesWorkspace(RelicWeaponSeries series)
    {
        var stages = series.Stages;
        if (!configuration.SelectedRelicStageIndexes.TryGetValue(series.Key, out var selectedIndex) || selectedIndex < 0 || selectedIndex >= stages.Count)
        {
            selectedIndex = 0;
            configuration.SelectedRelicStageIndexes[series.Key] = selectedIndex;
        }

        ZodiacJobProgress? zodiacProgress = null;
        if (series.Key == "zodiac")
        {
            zodiacProgress = DrawZodiacJobSelector();
            ImGui.Spacing();
        }

        ImGui.TextWrapped(series.Summary);
        if (series.Key == "zodiac")
        {
            ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(1f, 0.82f, 0.28f, 1f));
            ImGui.TextWrapped("【危命提醒可在“危命助手”中设置；语音播报需额外安装 EdgeTTS.Dalamud 插件。】");
            ImGui.PopStyleColor();
        }
        ImGui.TextDisabled(series.EnglishName);
        ImGui.SameLine();
        var sourceLabel = series.Key == "zodiac" ? "打开上古武器Wiki" : $"打开{series.Name} Wiki";
        DrawWikiButton(sourceLabel, series.Key, series.SourceUrl);
        if (!string.IsNullOrWhiteSpace(series.SecondarySourceUrl))
        {
            ImGui.SameLine();
            var secondaryLabel = series.Key == "zodiac" ? "打开黄道武器Wiki" : $"打开{series.Name} Wiki 2";
            DrawWikiButton(secondaryLabel, $"{series.Key}-secondary", series.SecondarySourceUrl);
        }
        if (series.Key == "eureka")
        {
            ImGui.SameLine();
            var monitorEureka = configuration.ShowEurekaMonitorInFloatingWindow;
            if (ImGui.Checkbox("监控优武##eureka-floating-window", ref monitorEureka))
            {
                configuration.ShowEurekaMonitorInFloatingWindow = monitorEureka;
                configuration.Save();
            }
        }

        if (series.Key == "resistance")
        {
            ImGui.SameLine();
            var monitorResistance = configuration.ShowResistanceMonitorInFloatingWindow;
            if (ImGui.Checkbox("监控义武##resistance-floating-window", ref monitorResistance))
            {
                configuration.ShowResistanceMonitorInFloatingWindow = monitorResistance;
                configuration.Save();
            }
        }

        if (series.Key == "zodiac")
        {
            ImGui.SameLine();
            if (ImGui.Button("古·茱萨娜导航##zodiac-navigate-gjusana"))
            {
                NavigateToZodiacCoordinate("摩杜纳", new ZodiacCoordinate(22.9f, 7.3f));
            }

            ImGui.SameLine();
            if (ImGui.Button("加尔赞·代米尔导航##zodiac-navigate-jalzahn"))
            {
                NavigateToZodiacCoordinate("黑衣森林北部林区", new ZodiacCoordinate(29.8f, 19.7f));
            }

            ImGui.SameLine();
            var monitorZodiac = configuration.ShowZodiacMonitorInFloatingWindow;
            if (ImGui.Checkbox("监控古武##zodiac-floating-window", ref monitorZodiac))
            {
                configuration.ShowZodiacMonitorInFloatingWindow = monitorZodiac;
                configuration.Save();
            }

            ImGui.SameLine();
            DrawZodiacCurrentCoordinateButton();
        }
        ImGui.Separator();

        ImGui.BeginGroup();
        var showSeriesProgress = IsSeriesProgressActive(series.Key);
        for (var i = 0; i < stages.Count; i++)
        {
            var stage = stages[i];
            var tabLabel = stage.Name
                .Replace("上古武器·", string.Empty, StringComparison.Ordinal)
                .Replace("黄道武器·", string.Empty, StringComparison.Ordinal)
                .Replace("元灵武器·", string.Empty, StringComparison.Ordinal)
                .Replace("义军武器·", string.Empty, StringComparison.Ordinal)
                .Replace("禁地兵装·", string.Empty, StringComparison.Ordinal)
                .Replace("工具", string.Empty, StringComparison.Ordinal);
            if (DrawContentTabButton($"{series.Key}-stage-{stage.Key}", tabLabel, !showSeriesProgress && selectedIndex == i))
            {
                stageSelectedSeries.Add(series.Key);
                progressSeriesKey = null;
                selectedIndex = i;
                configuration.SelectedRelicStageIndexes[series.Key] = selectedIndex;
                configuration.Save();
            }

            if (i < stages.Count - 1)
            {
                ImGui.SameLine(0f, 4f);
            }
        }

        if (stages.Count > 0)
        {
            ImGui.SameLine(0f, 4f);
        }

        var progressLabel = IsToolSeries(series.Key) ? "工具进度" : "武器进度";
        if (series.Key == "ultimate")
        {
            progressLabel = "总进度";
        }

        if (DrawContentTabButton($"{series.Key}-weapon-progress", progressLabel, showSeriesProgress))
        {
            stageSelectedSeries.Remove(series.Key);
            progressSeriesKey = series.Key;
        }

        ImGui.EndGroup();
        ImGui.Separator();
        if (series.Key == "ultimate")
        {
            if (showSeriesProgress)
            {
                DrawUltimateTotalProgressPanel();
            }
            else
            {
                DrawUltimateWeaponProgressPanel(stages[selectedIndex].Key);
            }
        }
        else if (showSeriesProgress)
        {
            if (series.Key == "cosmic")
            {
                DrawCosmicToolProgressPanel();
            }
            else if (series.Key == "skysteel")
            {
                DrawSkysteelToolProgressPanel();
            }
            else if (series.Key == "splendorous")
            {
                DrawSplendorousToolProgressPanel();
            }
            else if (series.Key == "zodiac")
            {
                DrawZodiacWeaponProgressPanel();
            }
            else if (series.Key == "anima")
            {
                DrawAnimaWeaponProgressPanel();
            }
            else if (series.Key == "eureka")
            {
                DrawEurekaWeaponProgressPanel();
            }
            else if (series.Key == "resistance")
            {
                DrawResistanceWeaponProgressPanel();
            }
            else
            {
                DrawPendingWeaponProgressPanel(series.Name);
            }
        }
        else
        {
            var zodiacRequirements = zodiacProgress?.RequirementProgress;
            var zodiacObjectives = zodiacProgress?.CompletedObjectives;
            if (series.Key == "zodiac" && zodiacProgress == null)
            {
                zodiacRequirements = new Dictionary<string, int>(StringComparer.Ordinal);
                zodiacObjectives = new HashSet<string>(StringComparer.Ordinal);
            }

            DrawStage(stages[selectedIndex], zodiacRequirements, zodiacObjectives);
            if (series.Key == "eureka")
            {
                DrawPityItems("eureka", stages[selectedIndex].Key);
            }
            else if (series.Key == "resistance")
            {
                DrawPityItems("resistance", stages[selectedIndex].Key);
            }

            if (series.Key == "zodiac" && zodiacProgress != null)
            {
                DrawZodiacObjectives(stages[selectedIndex].Key, zodiacProgress);
                if (stages[selectedIndex].Key == "zodiac-zeta")
                {
                    DrawZodiacZetaProgress(zodiacProgress);
                }
            }
        }
    }

    private ZodiacJobProgress? DrawZodiacJobSelector()
    {
        var characterKey = GetCurrentCharacterKey();
        if (string.IsNullOrWhiteSpace(characterKey))
        {
            ImGui.TextDisabled("登录角色后可记录按角色、按职业拆分的古武制作进度。");
            return null;
        }

        var selectedJob = RelicWeaponGuide.ZodiacWeaponJobs
            .FirstOrDefault(job => job.Key == configuration.SelectedZodiacJobKey)
            ?? RelicWeaponGuide.ZodiacWeaponJobs[0];
        if (selectedJob.Key != configuration.SelectedZodiacJobKey)
        {
            configuration.SelectedZodiacJobKey = selectedJob.Key;
            configuration.Save();
        }

        ImGui.TextUnformatted("制作职业");
        ImGui.SameLine();
        ImGui.SetNextItemWidth(180f);
        if (ImGui.BeginCombo("##zodiac-job", selectedJob.Name))
        {
            foreach (var job in RelicWeaponGuide.ZodiacWeaponJobs)
            {
                var selected = job.Key == selectedJob.Key;
                if (ImGui.Selectable($"{job.Name}##zodiac-job-{job.Key}", selected))
                {
                    configuration.SelectedZodiacJobKey = job.Key;
                    selectedJob = job;
                    configuration.Save();
                }

                if (selected)
                {
                    ImGui.SetItemDefaultFocus();
                }
            }

            ImGui.EndCombo();
        }

        if (!configuration.ZodiacProgressByCharacter.TryGetValue(characterKey, out var characterProgress))
        {
            characterProgress = new ZodiacCharacterProgress();
            configuration.ZodiacProgressByCharacter[characterKey] = characterProgress;
        }

        if (!characterProgress.Jobs.TryGetValue(selectedJob.Key, out var jobProgress))
        {
            jobProgress = new ZodiacJobProgress();
            characterProgress.Jobs[selectedJob.Key] = jobProgress;
        }

        ImGui.SameLine();
        ImGui.TextDisabled($"{GetCurrentCharacterLabel()} · 独立保存");
        return jobProgress;
    }

    private void DrawZodiacObjectives(string stageKey, ZodiacJobProgress progress)
    {
        if (stageKey == "zodiac-atma")
        {
            ImGui.Spacing();
            ImGui.TextUnformatted("魂晶地区 FATE");
            ImGui.TextDisabled("装备天极武器后，在对应地区完成任意 FATE，有概率获得该地区魂晶。");
            if (ImGui.BeginTable("zodiac-atma-objectives", 3, ImGuiTableFlags.Borders | ImGuiTableFlags.RowBg | ImGuiTableFlags.SizingStretchProp))
            {
                ImGui.TableSetupColumn("完成", ImGuiTableColumnFlags.WidthFixed, 56f);
                ImGui.TableSetupColumn("地区", ImGuiTableColumnFlags.WidthStretch);
                ImGui.TableSetupColumn("操作", ImGuiTableColumnFlags.WidthFixed, 112f);
                ImGui.TableHeadersRow();
                foreach (var objective in ZodiacGuide.AtmaTerritories)
                {
                    var done = progress.CompletedObjectives.Contains(objective.Key);
                    ImGui.TableNextRow();
                    ImGui.TableNextColumn();
                    if (ImGui.Checkbox($"##zodiac-atma-{objective.Key}", ref done))
                    {
                        if (done)
                        {
                            progress.CompletedObjectives.Add(objective.Key);
                        }
                        else
                        {
                            progress.CompletedObjectives.Remove(objective.Key);
                        }

                        configuration.Save();
                    }

                    ImGui.TableNextColumn();
                    ImGui.TextUnformatted($"{objective.Name} · {objective.Zone}");
                    ImGui.TableNextColumn();
                    if (ImGui.SmallButton($"传送到地图##zodiac-atma-teleport-{objective.Key}"))
                    {
                        vnav.TeleportToMap(objective.Zone);
                    }
                }

                ImGui.EndTable();
            }
        }
        else if (stageKey == "zodiac-animus")
        {
            ImGui.Spacing();
            ImGui.TextUnformatted("黄道十二文书");
            ImGui.TextDisabled("每本书包含 10 个指定敌人、3 个副本、3 个 FATE 和 3 个理符目标。");
            ImGui.TextDisabled($"已完成文书：{progress.CompletedBooks.Count}/{ZodiacGuide.AnimusBooks.Count}");
            if (ImGui.BeginTable("zodiac-animus-books", 3, ImGuiTableFlags.Borders | ImGuiTableFlags.RowBg | ImGuiTableFlags.SizingStretchProp))
            {
                for (var index = 0; index < ZodiacGuide.AnimusBooks.Count; index++)
                {
                    if (index % 3 == 0)
                    {
                        ImGui.TableNextRow();
                    }

                    ImGui.TableNextColumn();
                    var book = ZodiacGuide.AnimusBooks[index];
                    var done = progress.CompletedBooks.Contains(book.Key);
                    if (ImGui.Checkbox($"##zodiac-book-{book.Key}", ref done))
                    {
                        if (done)
                        {
                            progress.CompletedBooks.Add(book.Key);
                        }
                        else
                        {
                            progress.CompletedBooks.Remove(book.Key);
                        }

                        configuration.Save();
                    }

                    ImGui.SameLine(0f, 4f);
                    ImGui.TextUnformatted(book.Name);
                    ImGui.SameLine(0f, 8f);
                    var active = progress.SelectedBookKey == book.Key;
                    if (ImGui.RadioButton($"##zodiac-book-select-{book.Key}", active))
                    {
                        progress.SelectedBookKey = book.Key;
                        configuration.Save();
                    }

                    ImGui.SameLine(0f, 3f);
                    ImGui.TextDisabled("选择");
                }

                ImGui.EndTable();
            }

            var selectedBook = ZodiacGuide.AnimusBooks.FirstOrDefault(book => book.Key == progress.SelectedBookKey);
            if (selectedBook != null)
            {
                ImGui.Spacing();
                ImGui.TextUnformatted($"当前文书：{selectedBook.Name}");
                DrawZodiacBookProgressSummary(selectedBook, progress.CompletedObjectives, progress.CompletedBooks);
                DrawZodiacBookObjectives(selectedBook, progress.CompletedObjectives);
            }
        }
    }

    private void DrawZodiacBookProgressSummary(
        ZodiacBookGuide book,
        HashSet<string> completedObjectives,
        HashSet<string> completedBooks)
    {
        var monsters = book.Monsters.Count(objective => completedObjectives.Contains(objective.Key));
        var duties = book.Duties.Count(objective => completedObjectives.Contains(objective.Key));
        var fates = book.Fates.Count(objective => completedObjectives.Contains(objective.Key));
        var leves = book.Leves.Count(objective => completedObjectives.Contains(objective.Key));
        var total = book.Monsters.Count + book.Duties.Count + book.Fates.Count + book.Leves.Count;
        var completed = monsters + duties + fates + leves;
        ImGui.TextDisabled($"敌人 {monsters}/{book.Monsters.Count}  ·  副本 {duties}/{book.Duties.Count}  ·  FATE {fates}/{book.Fates.Count}  ·  理符 {leves}/{book.Leves.Count}  ·  总计 {completed}/{total}");
        ImGui.ProgressBar(total == 0 ? 0f : (float)completed / total, new Vector2(-1f, 0f), $"{completed}/{total}");
        if (completed == total && total > 0 && completedBooks.Add(book.Key))
        {
            configuration.Save();
        }
    }

    private void DrawZodiacBookObjectives(ZodiacBookGuide book, HashSet<string> completedObjectives)
    {
        var customCoordinates = GetZodiacUserCoordinates();
        var monsters = book.Monsters.Select(objective => new ZodiacObjectiveRow(objective.Key, $"{objective.Name} · {objective.Zone}", objective.Zone, FormatZodiacLocation(objective.LocationNotes, MergeZodiacCoordinates(objective.Key, objective.Coordinates, customCoordinates)), MergeZodiacCoordinates(objective.Key, objective.Coordinates, customCoordinates), WorldCoordinates: objective.WorldCoordinates)).ToArray();
        var duties = book.Duties.Select(objective => new ZodiacObjectiveRow(objective.Key, objective.Name, string.Empty, objective.LocationNotes, null, DutyName: objective.Name)).ToArray();
        var fates = book.Fates.Select(objective => new ZodiacObjectiveRow(objective.Key, $"{objective.Name} · {objective.Zone}", objective.Zone, objective.LocationNotes, objective.MapX > 0f ? new[] { new ZodiacCoordinate(objective.MapX, objective.MapY, "FATE") } : null, objective.PrerequisiteNpcName, objective.PrerequisiteNpcZone, objective.PrerequisiteNpcMapX, objective.PrerequisiteNpcMapY)).ToArray();
        var leves = book.Leves.Select(objective => new ZodiacObjectiveRow(objective.Key, $"[{FormatLeveType(objective)}] {objective.Name} · {objective.Zone}", objective.Zone, $"等级 {objective.Level}。{objective.LocationNotes}", objective.MapX > 0f ? new[] { new ZodiacCoordinate(objective.MapX, objective.MapY, "NPC") } : null)).ToArray();
        DrawZodiacObjectiveSection("指定敌人", monsters, completedObjectives);
        DrawZodiacObjectiveSection("指定副本", duties, completedObjectives);
        DrawZodiacObjectiveSection("指定 FATE", fates, completedObjectives);
        DrawZodiacObjectiveSection("指定理符", leves, completedObjectives);
    }

    private sealed record ZodiacObjectiveRow(string Key, string Label, string Zone, string Notes, IReadOnlyList<ZodiacCoordinate>? Coordinates, string? NpcName = null, string? NpcZone = null, float NpcX = 0f, float NpcY = 0f, string? DutyName = null, IReadOnlyList<ZodiacWorldCoordinate>? WorldCoordinates = null);

    private static string FormatLeveType(ZodiacLeveObjective objective)
        => objective.GrandCompany == null ? objective.Category : $"{objective.Category}·{objective.GrandCompany}";

    private void DrawZodiacCurrentCoordinateButton()
    {
        if (!ImGui.SmallButton("获取当前坐标##zodiac-current-coordinate"))
        {
            return;
        }

        if (!vnav.TryGetCurrentMapCoordinate(out var zoneName, out var mapX, out var mapY))
        {
            PrintChat("[古武] 无法读取当前地图坐标，请确认已进入野外地图。 ");
            return;
        }

        var coordinate = $"{zoneName} ({mapX:0.0}, {mapY:0.0})";
        ImGui.SetClipboardText(coordinate);
        PrintChat($"[古武] 当前坐标已复制：{coordinate}");
    }

    private Dictionary<string, List<ZodiacCoordinate>> GetZodiacUserCoordinates()
    {
        var characterKey = GetCurrentCharacterKey();
        return configuration.ZodiacProgressByCharacter.TryGetValue(characterKey, out var characterProgress)
            && characterProgress.Jobs.TryGetValue(configuration.SelectedZodiacJobKey, out var jobProgress)
            ? jobProgress.UserCoordinates
            : new Dictionary<string, List<ZodiacCoordinate>>(StringComparer.Ordinal);
    }

    private static IReadOnlyList<ZodiacCoordinate>? MergeZodiacCoordinates(
        string key,
        IReadOnlyList<ZodiacCoordinate>? wikiCoordinates,
        Dictionary<string, List<ZodiacCoordinate>> userCoordinates)
    {
        var merged = new List<ZodiacCoordinate>();
        if (wikiCoordinates != null)
        {
            merged.AddRange(wikiCoordinates);
        }

        if (userCoordinates.TryGetValue(key, out var custom))
        {
            merged.AddRange(custom);
        }

        return merged.Count == 0 ? null : merged;
    }

    private static string FormatZodiacLocation(string notes, IReadOnlyList<ZodiacCoordinate>? coordinates)
    {
        if (coordinates is { Count: > 0 })
        {
            return $"坐标：{string.Join("、", coordinates)}";
        }

        return notes;
    }

    private void DrawZodiacObjectiveSection(
        string title,
        IEnumerable<ZodiacObjectiveRow> objectives,
        HashSet<string> completedObjectives)
    {
        var rows = objectives.ToArray();
        ImGui.Spacing();
        var completed = rows.Count(row => completedObjectives.Contains(row.Key));
        if (!ImGui.CollapsingHeader($"{title} ({completed}/{rows.Length})##zodiac-objectives-header-{title}", ImGuiTreeNodeFlags.DefaultOpen))
        {
            return;
        }

        if (ImGui.BeginTable($"zodiac-objectives-{title}", 3, ImGuiTableFlags.Borders | ImGuiTableFlags.RowBg | ImGuiTableFlags.SizingStretchProp))
        {
            ImGui.TableSetupColumn("完成", ImGuiTableColumnFlags.WidthFixed, 56f);
            ImGui.TableSetupColumn("目标", ImGuiTableColumnFlags.WidthStretch);
            ImGui.TableSetupColumn("操作", ImGuiTableColumnFlags.WidthFixed, 176f);
            ImGui.TableHeadersRow();
            foreach (var row in rows)
            {
                var done = completedObjectives.Contains(row.Key);
                ImGui.TableNextRow();
                ImGui.TableNextColumn();
                if (ImGui.Checkbox($"##zodiac-detail-{row.Key}", ref done))
                {
                    if (done)
                    {
                        completedObjectives.Add(row.Key);
                    }
                    else
                    {
                        completedObjectives.Remove(row.Key);
                    }

                    configuration.Save();
                }

                ImGui.TableNextColumn();
                var objectiveProgress = GetZodiacObjectiveProgress(row.Key);
                ImGui.TextWrapped(objectiveProgress > 0 ? $"{row.Label}  ({objectiveProgress}/3)" : row.Label);
                if (!string.IsNullOrWhiteSpace(row.Notes))
                {
                    ImGui.TextDisabled(row.Notes);
                }

                ImGui.TableNextColumn();
                if (row.DutyName != null)
                {
                    if (ImGui.SmallButton($"AD执行##zodiac-duty-ad-{row.Key}"))
                    {
                        autoDuty.Run(row.DutyName);
                    }
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(row.Zone) && !row.Zone.StartsWith("未知", StringComparison.Ordinal))
                {
                    if (ImGui.SmallButton($"传送到地图##zodiac-teleport-{row.Key}"))
                    {
                        vnav.TeleportToMap(row.Zone);
                    }

                    if (row.Coordinates is { Count: > 0 } || row.WorldCoordinates is { Count: > 0 })
                    {
                        ImGui.SameLine(0f, 6f);
                        var isOuterLaNosceaMine = title == "指定敌人" && row.Zone == OuterLaNoscea;
                        var coordinateButtonLabel = title == "指定理符" ? "NPC导航" : isOuterLaNosceaMine ? "洞口/小怪" : "坐标导航";
                        if (ImGui.SmallButton($"{coordinateButtonLabel}##zodiac-coordinate-{row.Key}"))
                        {
                            ImGui.OpenPopup($"zodiac-coordinate-menu-{row.Key}");
                        }

                        if (ImGui.BeginPopup($"zodiac-coordinate-menu-{row.Key}"))
                        {
                            if (isOuterLaNosceaMine)
                            {
                                if (ImGui.Selectable($"飞到洞口 W:({OuterLaNosceaMineEntrance.X:0.00}, {OuterLaNosceaMineEntrance.Y:0.00}, {OuterLaNosceaMineEntrance.Z:0.00})##zodiac-cave-entrance-{row.Key}"))
                                {
                                    vnav.NavigateToWorldCoordinate(row.Zone, new Vector3(OuterLaNosceaMineEntrance.X, OuterLaNosceaMineEntrance.Y, OuterLaNosceaMineEntrance.Z));
                                }
                                ImGui.Separator();
                                ImGui.TextUnformatted("标记小怪刷新点");
                            }
                            else
                            {
                                ImGui.TextUnformatted("选择刷新点");
                            }
                            ImGui.Separator();
                            for (var coordinateIndex = 0; coordinateIndex < (row.WorldCoordinates?.Count ?? 0); coordinateIndex++)
                            {
                                var coordinate = row.WorldCoordinates![coordinateIndex];
                                var label = $"W:({coordinate.X:0.00}, {coordinate.Y:0.00}, {coordinate.Z:0.00})";
                                if (ImGui.Selectable($"前往 {label}##zodiac-world-coordinate-select-{row.Key}-{coordinateIndex}"))
                                {
                                    vnav.NavigateToWorldCoordinate(row.Zone, new Vector3(coordinate.X, coordinate.Y, coordinate.Z));
                                }
                            }

                            if (row.WorldCoordinates is { Count: > 0 } && row.Coordinates is { Count: > 0 })
                            {
                                ImGui.Separator();
                                ImGui.TextDisabled("地图刷新点");
                            }

                            for (var coordinateIndex = 0; coordinateIndex < (row.Coordinates?.Count ?? 0); coordinateIndex++)
                            {
                                var coordinate = row.Coordinates![coordinateIndex];
                                var label = coordinate.Note == null
                                    ? $"({coordinate.MapX:0.0}, {coordinate.MapY:0.0})"
                                    : $"({coordinate.MapX:0.0}, {coordinate.MapY:0.0}) {coordinate.Note}";
                                if (ImGui.Selectable($"前往 {label}##zodiac-coordinate-select-{row.Key}-{coordinateIndex}"))
                                {
                                    if (isOuterLaNosceaMine)
                                    {
                                        vnav.SetMapFlag(row.Zone, coordinate.MapX, coordinate.MapY);
                                    }
                                    else
                                    {
                                        vnav.NavigateToMapCoordinate(row.Zone, coordinate.MapX, coordinate.MapY);
                                    }
                                }
                            }

                            ImGui.EndPopup();
                        }
                    }

                }
            }

            ImGui.EndTable();
        }
    }

    private int GetZodiacObjectiveProgress(string key)
    {
        var characterKey = GetCurrentCharacterKey();
        return configuration.ZodiacProgressByCharacter.TryGetValue(characterKey, out var characterProgress)
            && characterProgress.Jobs.TryGetValue(configuration.SelectedZodiacJobKey, out var jobProgress)
            ? jobProgress.RequirementProgress.GetValueOrDefault(key)
            : 0;
    }

    private void SaveCurrentZodiacCoordinate(string objectiveKey, string expectedZone)
    {
        if (!vnav.TryGetCurrentMapCoordinate(out var zoneName, out var mapX, out var mapY))
        {
            PrintChat("[古武] 无法读取当前地图坐标，请确认已进入野外地图。 ");
            return;
        }

        if (!string.Equals(zoneName, expectedZone, StringComparison.Ordinal))
        {
            PrintChat($"[古武] 当前地图是“{zoneName}”，目标地图是“{expectedZone}”，未保存坐标。 ");
            return;
        }

        var characterKey = GetCurrentCharacterKey();
        if (string.IsNullOrWhiteSpace(characterKey)
            || !configuration.ZodiacProgressByCharacter.TryGetValue(characterKey, out var characterProgress)
            || !characterProgress.Jobs.TryGetValue(configuration.SelectedZodiacJobKey, out var jobProgress))
        {
            PrintChat("[古武] 当前角色进度尚未初始化，未保存坐标。 ");
            return;
        }

        if (!jobProgress.UserCoordinates.TryGetValue(objectiveKey, out var coordinates))
        {
            coordinates = new List<ZodiacCoordinate>();
            jobProgress.UserCoordinates[objectiveKey] = coordinates;
        }

        var duplicate = coordinates.Any(coordinate =>
            Math.Abs(coordinate.MapX - mapX) < 0.05f && Math.Abs(coordinate.MapY - mapY) < 0.05f);
        if (!duplicate)
        {
            coordinates.Add(new ZodiacCoordinate(mapX, mapY, "用户提交"));
            configuration.Save();
        }

        PrintChat(duplicate
            ? $"[古武] 坐标 ({mapX:0.0}, {mapY:0.0}) 已存在。"
            : $"[古武] 已为当前目标保存坐标 ({mapX:0.0}, {mapY:0.0})。 ");
    }

    private void DrawZodiacZetaProgress(ZodiacJobProgress progress)
    {
        const int total = 12;
        var completed = 0;
        ImGui.Spacing();
        ImGui.TextUnformatted("本我光阶段");
        ImGui.TextDisabled("每个本我阶段单独记录；完成 12 个阶段后，本我进度完成。");
        if (ImGui.BeginTable("zodiac-zeta-mahatma", 3, ImGuiTableFlags.Borders | ImGuiTableFlags.RowBg | ImGuiTableFlags.SizingStretchProp))
        {
            ImGui.TableSetupColumn("完成", ImGuiTableColumnFlags.WidthFixed, 56f);
            ImGui.TableSetupColumn("阶段", ImGuiTableColumnFlags.WidthStretch);
            ImGui.TableSetupColumn("状态", ImGuiTableColumnFlags.WidthFixed, 90f);
            ImGui.TableHeadersRow();
            for (var index = 1; index <= total; index++)
            {
                var key = $"zodiac-zeta-mahatma-{index}";
                var done = progress.CompletedObjectives.Contains(key);
                ImGui.TableNextRow();
                ImGui.TableNextColumn();
                if (ImGui.Checkbox($"##{key}", ref done))
                {
                    if (done)
                    {
                        progress.CompletedObjectives.Add(key);
                    }
                    else
                    {
                        progress.CompletedObjectives.Remove(key);
                    }

                    configuration.Save();
                }

                if (done)
                {
                    completed++;
                }

                ImGui.TableNextColumn();
                ImGui.TextUnformatted($"本我光阶段 {index}");
                ImGui.TableNextColumn();
                ImGui.TextDisabled(done ? "完成" : "未完成");
            }

            ImGui.EndTable();
        }

        progress.RequirementProgress["zodiac-zeta-mahatma"] = completed;
        ImGui.ProgressBar((float)completed / total, new Vector2(-1f, 0f), $"{completed}/{total}");
    }

    private void DrawZodiacObjectiveRow(string key, string label, HashSet<string> completedObjectives)
    {
        var done = completedObjectives.Contains(key);
        ImGui.TableNextRow();
        ImGui.TableNextColumn();
        if (ImGui.Checkbox($"##zodiac-objective-{key}", ref done))
        {
            if (done)
            {
                completedObjectives.Add(key);
            }
            else
            {
                completedObjectives.Remove(key);
            }

            configuration.Save();
        }

        ImGui.TableNextColumn();
        ImGui.TextUnformatted(label);
    }

    private void DrawMandervilleWorkspace()
    {
        var stages = MandervilleWeaponGuide.Stages;
        if (configuration.SelectedMandervilleStageIndex < 0 || configuration.SelectedMandervilleStageIndex >= stages.Count)
        {
            configuration.SelectedMandervilleStageIndex = 0;
        }

        ImGui.BeginGroup();
        var showMandervilleProgress = IsSeriesProgressActive("manderville");
        for (var i = 0; i < stages.Count; i++)
        {
            var stage = stages[i];
            if (DrawContentTabButton($"manderville-stage-{stage.Key}", stage.Name.Replace("曼德维尔武器·", string.Empty, StringComparison.Ordinal), !showMandervilleProgress && configuration.SelectedMandervilleStageIndex == i))
            {
                stageSelectedSeries.Add("manderville");
                progressSeriesKey = null;
                configuration.SelectedMandervilleStageIndex = i;
                configuration.Save();
            }

            if (i < stages.Count - 1)
            {
                ImGui.SameLine(0f, 4f);
            }
        }

        if (stages.Count > 0)
        {
            ImGui.SameLine(0f, 4f);
        }

        if (DrawContentTabButton("manderville-weapon-progress", "武器进度", showMandervilleProgress))
        {
            stageSelectedSeries.Remove("manderville");
            progressSeriesKey = "manderville";
        }

        ImGui.EndGroup();
        ImGui.SameLine();
        DrawWikiButton("打开曼德维尔武器 Wiki", "manderville", "https://ff14.huijiwiki.com/wiki/%E6%9B%BC%E5%BE%B7%E7%BB%B4%E5%B0%94%E6%AD%A6%E5%99%A8");
        ImGui.Separator();
        if (showMandervilleProgress)
        {
            DrawMandervilleWeaponProgressPanel();
        }
        else
        {
            DrawStage(stages[configuration.SelectedMandervilleStageIndex]);
        }
    }

    private void DrawElegantWeaponWorkspace()
    {
        ImGui.TextWrapped("6.x 雅武（Elegant Weapons）持有追踪。优雅武器会自动计入该职业的基础武器阶段。");
        ImGui.SameLine();
        DrawWikiButton("打开优雅武器兑换 Wiki", "elegant", "https://ff14.huijiwiki.com/wiki/%E7%89%A9%E5%93%81:%E5%85%A8%E5%A4%A9%E5%BC%BA%E5%8C%96%E8%8D%AF");
        ImGui.Separator();
        DrawElegantWeaponProgressPanel();
    }

    private void DrawDeepDungeonWeaponWorkspace()
    {
        selectedDeepDungeonIndex = Math.Clamp(selectedDeepDungeonIndex, 0, DeepDungeonWeaponGuide.Series.Count - 1);
        for (var i = 0; i < DeepDungeonWeaponGuide.Series.Count; i++)
        {
            var dungeon = DeepDungeonWeaponGuide.Series[i];
            if (DrawContentTabButton($"deep-dungeon-{dungeon.Key}", dungeon.Name, selectedDeepDungeonIndex == i))
            {
                selectedDeepDungeonIndex = i;
            }

            if (i < DeepDungeonWeaponGuide.Series.Count - 1)
            {
                ImGui.SameLine(0f, 4f);
            }
        }

        var series = DeepDungeonWeaponGuide.Series[selectedDeepDungeonIndex];
        ImGui.Separator();
        ImGui.TextWrapped(series.Summary);
        ImGui.TextDisabled($"{series.EnglishName} / 版本 {series.Version} / 进入等级 {series.EntryLevel}");
        ImGui.SameLine();
        DrawWikiButton($"打开{series.Name} Wiki", series.SeriesKey, series.SourceUrl);
        ImGui.SameLine();
        if (ImGui.Button("DEBUG 导出全部深武 ID##export-all-deep-dungeon"))
        {
            ExportAllDeepDungeonWeaponItemIds();
        }

        if (ImGui.IsItemHovered())
        {
            ImGui.SetTooltip("导出四个深层迷宫全部 7 组武器的 Item ID，预期共 154 条（含骑士盾牌）。");
        }
        ImGui.Separator();
        DrawWeaponProgressPanel(
            series.SeriesKey,
            series.Name,
            series.Jobs,
            series.Stages,
            GetDeepDungeonWeaponItemLookup(series),
            _ => true,
            _ => $"当前实际持有 {GetOwnedStageCount(series.SeriesKey, series.Jobs, series.Stages, GetDeepDungeonWeaponItemLookup(series))}/{series.Jobs.Count * series.Stages.Count} 个职业阶段格；骑士必须同时持有剑盾才计入。",
            independentStages: true);
    }

    private bool IsSeriesProgressActive(string seriesKey)
        => progressSeriesKey == seriesKey || (seriesKey != "ultimate" && !stageSelectedSeries.Contains(seriesKey));

    private static void DrawPendingWeaponProgressPanel(string seriesName)
    {
        ImGui.TextDisabled($"{seriesName}武器进度按当前角色保存。逐职业武器名称与 Item RowId 尚未录入，暂不执行背包或 ItemFinder 扫描。 ");
        ImGui.Spacing();

        if (!ImGui.BeginTable($"{seriesName}-weapon-progress-placeholder", 5, ImGuiTableFlags.SizingFixedFit | ImGuiTableFlags.PadOuterX))
        {
            return;
        }

        foreach (var job in PhantomWeaponGuide.WeaponJobs)
        {
            ImGui.TableNextColumn();
            var cursor = ImGui.GetCursorScreenPos();
            var size = new Vector2(112f, 54f);
            var drawList = ImGui.GetWindowDrawList();
            drawList.AddRectFilled(cursor, cursor + size, ImGui.GetColorU32(new Vector4(0.10f, 0.13f, 0.16f, 0.92f)), 6f);
            drawList.AddRect(cursor, cursor + size, ImGui.GetColorU32(new Vector4(0.22f, 0.31f, 0.36f, 1f)), 6f);
            ImGui.SetCursorScreenPos(cursor + new Vector2(10f, 8f));
            ImGui.TextUnformatted(job.Name);
            ImGui.SetCursorScreenPos(cursor + new Vector2(10f, 29f));
            ImGui.TextDisabled("待补充数据");
            ImGui.SetCursorScreenPos(cursor + new Vector2(0f, size.Y + 6f));
        }

        ImGui.EndTable();
    }

    private static void DrawDependencyStatus()
    {
        var vnavOk = TryGetPluginStatus("vnavmesh", new Version(0, 7, 6, 0), out var vnavText);
        var lifestreamOk = TryGetPluginStatus("Lifestream", new Version(2, 5, 4, 15), out var lifestreamText);
        var okColor = new Vector4(0.38f, 0.88f, 0.62f, 1f);
        var badColor = new Vector4(1f, 0.58f, 0.35f, 1f);

        ImGui.TextUnformatted("依赖插件");
        ImGui.SameLine();
        ImGui.TextColored(vnavOk ? okColor : badColor, vnavText);
        ImGui.SameLine();
        ImGui.TextColored(lifestreamOk ? okColor : badColor, lifestreamText);
        ImGui.Separator();
    }

    private static bool TryGetPluginStatus(string internalName, Version minVersion, out string text)
    {
        var plugin = DalamudApi.PluginInterface.InstalledPlugins
            .FirstOrDefault(plugin => string.Equals(plugin.InternalName, internalName, StringComparison.OrdinalIgnoreCase));
        if (plugin == null)
        {
            text = $"{internalName}: 未安装（需要 >= {minVersion}）";
            return false;
        }

        if (!plugin.IsLoaded)
        {
            text = $"{internalName}: 未加载（{plugin.Version}，需要 >= {minVersion}）";
            return false;
        }

        if (plugin.Version < minVersion)
        {
            text = $"{internalName}: {plugin.Version} 过低（需要 >= {minVersion}）";
            return false;
        }

        text = $"{internalName}: {plugin.Version}";
        return true;
    }

    private void DrawStageTabs()
    {
        var stages = PhantomWeaponGuide.Stages;
        if (configuration.SelectedStageIndex < 0 || configuration.SelectedStageIndex >= stages.Count)
        {
            configuration.SelectedStageIndex = 0;
        }

        ImGui.BeginGroup();
        for (var i = 0; i < stages.Count; i++)
        {
            var stage = stages[i];
            var tabName = stage.Name.Replace("幻境武器·", string.Empty, StringComparison.Ordinal);
            if (DrawContentTabButton($"phantom-stage-{stage.Key}", tabName, !showWeaponProgressTab && configuration.SelectedStageIndex == i))
            {
                showWeaponProgressTab = false;
                configuration.SelectedStageIndex = i;
            }

            if (i < stages.Count - 1)
            {
                ImGui.SameLine(0f, 4f);
            }
        }

        if (stages.Count > 0)
        {
            ImGui.SameLine(0f, 4f);
        }

        if (DrawContentTabButton("phantom-weapon-progress", "幻境武器进度", showWeaponProgressTab))
        {
            showWeaponProgressTab = true;
        }

        ImGui.EndGroup();

        if (showWeaponProgressTab)
        {
            DrawPhantomWeaponProgressPanel();
        }
        else
        {
            DrawStage(stages[configuration.SelectedStageIndex]);
        }
    }

    private static bool DrawContentTabButton(string id, string label, bool active)
    {
        var textSize = ImGui.CalcTextSize(label);
        var width = textSize.X + 24f;
        var height = 28f;
        var cursor = ImGui.GetCursorScreenPos();
        var drawList = ImGui.GetWindowDrawList();
        var bgColor = active
            ? new Vector4(0.18f, 0.45f, 0.48f, 0.72f)
            : new Vector4(0.10f, 0.11f, 0.15f, 0.72f);
        var borderColor = active
            ? new Vector4(0.38f, 0.92f, 0.92f, 1f)
            : new Vector4(0.25f, 0.27f, 0.34f, 0.9f);
        var textColor = active ? new Vector4(0.78f, 0.96f, 0.94f, 1f) : new Vector4(0.72f, 0.78f, 0.81f, 1f);

        ImGui.InvisibleButton($"##{id}", new Vector2(width, height));
        var hovered = ImGui.IsItemHovered();
        var clicked = ImGui.IsItemClicked();

        var drawBg = bgColor;
        if (!active && hovered)
        {
            drawBg = new Vector4(0.14f, 0.18f, 0.24f, 0.82f);
        }

        drawList.AddRectFilled(cursor, cursor + new Vector2(width, height), ImGui.GetColorU32(drawBg), 4f);
        drawList.AddRect(cursor, cursor + new Vector2(width, height), ImGui.GetColorU32(borderColor), 4f, ImDrawFlags.None, 1f);

        if (active)
        {
            drawList.AddRectFilled(cursor, cursor + new Vector2(3f, height), ImGui.GetColorU32(new Vector4(0.40f, 0.83f, 0.79f, 1f)), 2f);
        }

        drawList.AddText(
            cursor + new Vector2((width - textSize.X) / 2f, 5f),
            ImGui.GetColorU32(textColor),
            label);
        return clicked;
    }

    private void DrawPhantomWeaponProgressPanel()
    {
        DrawWeaponProgressPanel(
            "phantom",
            "幻境武器",
            PhantomWeaponGuide.WeaponJobs,
            PhantomWeaponGuide.ProgressStages,
            GetPhantomWeaponItemLookup(),
            stage => stage.Key == "secret",
            completed => $"秘影完成职业 {completed}/{PhantomWeaponGuide.WeaponJobs.Count}。未显示的武器通常表示上次同步时不在背包、兵装库、装备栏或已加载的雇员库存。 ");
        DrawPityItems("phantom");
    }

    private void DrawPhantomRewardWeapons()
    {
        var characterKey = GetCurrentCharacterKey();
        var syncedItems = characterKey.Length > 0 && configuration.WeaponProgressItemsByCharacter.TryGetValue(characterKey, out var stored)
            ? stored
            : new Dictionary<string, List<uint>>();
        var rewardLookup = GetPhantomRewardWeaponItemLookup();

        if (PhantomWeaponGuide.RewardWeapons.Count == 0)
        {
            return;
        }

        ImGui.Spacing();
        ImGui.TextColored(new Vector4(0.58f, 0.86f, 0.90f, 1f), "达成奖励");
        var tileWidth = configuration.ShowWeaponProgressIcons ? 120f : 94f;
        if (!ImGui.BeginTable("phantom-reward-weapons", PhantomWeaponGuide.RewardWeapons.Count, ImGuiTableFlags.SizingFixedFit | ImGuiTableFlags.PadOuterX))
        {
            return;
        }

        foreach (var reward in PhantomWeaponGuide.RewardWeapons)
        {
            ImGui.TableNextColumn();
            DrawPhantomRewardWeaponTile("phantom", reward, rewardLookup, syncedItems, tileWidth);
        }

        ImGui.EndTable();
    }

    private void DrawMandervilleWeaponProgressPanel()
    {
        DrawWeaponProgressPanel(
            "manderville",
            "曼德维尔武器",
            MandervilleWeaponGuide.WeaponJobs,
            MandervilleWeaponGuide.ProgressStages,
            GetMandervilleWeaponItemLookup(),
            stage => stage.Key == "manderville-complete",
            completed => $"盈满完成职业 {completed}/{MandervilleWeaponGuide.WeaponJobs.Count}。未显示的武器通常表示上次同步时不在背包、兵装库、装备栏或已加载的雇员库存。 ");
        DrawPityItems("manderville");
    }

    private void DrawElegantWeaponProgressPanel()
    {
        DrawWeaponProgressPanel(
            "elegant",
            "雅武",
            RelicWeaponGuide.ElegantWeaponJobs,
            RelicWeaponGuide.ElegantProgressStages,
            GetElegantWeaponItemLookup(),
            stage => stage.Key == "elegant",
            completed => $"优雅完成职业 {completed}/{RelicWeaponGuide.ElegantWeaponJobs.Count}。持有优雅武器时会自动点亮基础武器。未显示的武器通常表示上次同步时不在背包、兵装库、装备栏或已加载的雇员库存。 ");
        DrawPityItems("elegant");
    }

    private void DrawCosmicToolProgressPanel()
        => DrawWeaponProgressPanel(
            "cosmic",
            "宇宙工具",
            RelicWeaponGuide.CosmicToolJobs,
            RelicWeaponGuide.CosmicProgressStages,
            GetCosmicToolItemLookup(),
            stage => stage.Key == "cosmic-stellar",
            completed => $"群星完成职业 {completed}/{RelicWeaponGuide.CosmicToolJobs.Count}。未显示的工具通常表示上次同步时不在背包、兵装库、装备栏或已加载的雇员库存。 ");

    private void DrawZodiacWeaponProgressPanel()
    {
        DrawWeaponProgressPanel(
            "zodiac",
            "古武",
            RelicWeaponGuide.ZodiacWeaponJobs,
            RelicWeaponGuide.ZodiacProgressStages,
            GetZodiacWeaponItemLookup(),
            stage => stage.Key == "zodiac-zeta",
            completed => $"本我完成职业 {completed}/{RelicWeaponGuide.ZodiacWeaponJobs.Count}。未显示的武器通常表示上次同步时不在背包、兵装库、装备栏或已加载的雇员库存。 ");
        DrawPityItems("zodiac");
    }

    private void DrawAnimaWeaponProgressPanel()
    {
        DrawWeaponProgressPanel(
            "anima",
            "魂武",
            RelicWeaponGuide.AnimaWeaponJobs,
            RelicWeaponGuide.AnimaProgressStages,
            GetAnimaWeaponItemLookup(),
            stage => stage.Key == "anima-lux",
            completed => $"灵光完成职业 {completed}/{RelicWeaponGuide.AnimaWeaponJobs.Count}。未显示的武器通常表示上次同步时不在背包、兵装库、装备栏或已加载的雇员库存。 ");
        DrawPityItems("anima");
    }

    private void DrawEurekaWeaponProgressPanel()
    {
        DrawWeaponProgressPanel(
            "eureka",
            "优武",
            RelicWeaponGuide.EurekaWeaponJobs,
            RelicWeaponGuide.EurekaProgressStages,
            GetEurekaWeaponItemLookup(),
            stage => stage.Key == "eureka-physeos",
            completed => $"补正完成职业 {completed}/{RelicWeaponGuide.EurekaWeaponJobs.Count}。未显示的武器通常表示上次同步时不在背包、兵装库、装备栏或已加载的雇员库存。 ");
        DrawPityItems("eureka");
    }

    private void DrawResistanceWeaponProgressPanel()
    {
        DrawWeaponProgressPanel(
            "resistance",
            "义武",
            RelicWeaponGuide.ResistanceWeaponJobs,
            RelicWeaponGuide.ResistanceProgressStages,
            GetResistanceWeaponItemLookup(),
            stage => stage.Key == "resistance-blades",
            completed => $"女王完成职业 {completed}/{RelicWeaponGuide.ResistanceWeaponJobs.Count}。未显示的武器通常表示上次同步时不在背包、兵装库、装备栏或已加载的雇员库存。 ");
        DrawPityItems("resistance");
    }

    private void DrawSkysteelToolProgressPanel()
        => DrawWeaponProgressPanel(
            "skysteel",
            "天钢工具",
            RelicWeaponGuide.SkysteelToolJobs,
            RelicWeaponGuide.SkysteelProgressStages,
            GetSkysteelToolItemLookup(),
            stage => stage.Key == "skysteel-skybuilders",
            completed => $"天工完成职业 {completed}/{RelicWeaponGuide.SkysteelToolJobs.Count}。未显示的工具通常表示上次同步时不在背包、兵装库、装备栏或已加载的雇员库存。 ");

    private void DrawSplendorousToolProgressPanel()
        => DrawWeaponProgressPanel(
            "splendorous",
            "莫雯工具",
            RelicWeaponGuide.SplendorousToolJobs,
            RelicWeaponGuide.SplendorousProgressStages,
            GetSplendorousToolItemLookup(),
            stage => stage.Key == "splendorous-lodestar",
            completed => $"领航星完成职业 {completed}/{RelicWeaponGuide.SplendorousToolJobs.Count}。未显示的工具通常表示上次同步时不在背包、兵装库、装备栏或已加载的雇员库存。 ");

    private void DrawUltimateWeaponProgressPanel(string stageKey)
    {
        var stageIndex = RelicWeaponGuide.UltimateProgressStages
            .Select((stage, index) => (stage, index))
            .FirstOrDefault(pair => pair.stage.Key == stageKey)
            .index;
        var selectedStage = RelicWeaponGuide.UltimateProgressStages[stageIndex];
        var displayJobs = RelicWeaponGuide.UltimateWeaponJobs
            .Where(job => job.StageItemNames.Count > stageIndex && job.StageItemNames[stageIndex].Any(name => !string.IsNullOrWhiteSpace(name)))
            .Select(job => new PhantomWeaponJob(job.Key, job.Name, new[] { job.StageItemNames[stageIndex] }))
            .ToArray();

        DrawWeaponProgressPanel(
            "ultimate",
            selectedStage.Name,
            displayJobs,
            new[] { selectedStage },
            GetUltimateWeaponItemLookup(),
            stage => stage.Key == selectedStage.Key,
            completed => $"{selectedStage.Name} 已持有职业 {completed}/{displayJobs.Length}。未显示的武器通常表示该职业当时未开放，或上次同步时不在背包、兵装库、装备栏或已加载的雇员库存。 ",
            RelicWeaponGuide.UltimateWeaponJobs,
            RelicWeaponGuide.UltimateProgressStages);
        DrawPityItems("ultimate", GetUltimatePitySourceLabel(selectedStage.Key));
    }

    private void DrawUltimateTotalProgressPanel()
    {
        DrawWeaponProgressPanel(
            "ultimate",
            "绝武总进度",
            RelicWeaponGuide.UltimateWeaponJobs,
            RelicWeaponGuide.UltimateProgressStages,
            GetUltimateWeaponItemLookup(),
            stage => stage.Key == RelicWeaponGuide.UltimateProgressStages[^1].Key,
            completed => $"七个绝本分别作为一个阶段展示；绝妖星已持有职业 {completed}/{RelicWeaponGuide.UltimateWeaponJobs.Count}。未显示的武器通常表示上次同步时不在可读取的库存或雇员缓存中。 ");
        DrawPityItems("ultimate");
    }

    private void DrawWeaponProgressPanel(
        string seriesKey,
        string seriesName,
        IReadOnlyList<PhantomWeaponJob> jobs,
        IReadOnlyList<PhantomWeaponProgressStage> stages,
        IReadOnlyDictionary<(string JobKey, string StageKey), IReadOnlyList<Item>> itemLookup,
        Func<PhantomWeaponProgressStage, bool> isCompleteStage,
        Func<int, string> footerText,
        IReadOnlyList<PhantomWeaponJob>? syncJobs = null,
        IReadOnlyList<PhantomWeaponProgressStage>? syncStages = null,
        bool independentStages = false)
    {
        var characterKey = GetCurrentCharacterKey();
        var canSync = characterKey.Length > 0;
        var syncedItems = canSync && configuration.WeaponProgressItemsByCharacter.TryGetValue(characterKey, out var stored)
            ? stored
            : new Dictionary<string, List<uint>>();
        var completedJobs = 0;

        if (!canSync)
        {
            ImGui.TextColored(new Vector4(1f, 0.72f, 0.28f, 1f), "未登录角色，无法同步。");
        }

        if (ImGui.Button($"同步当前角色##sync-weapon-progress-{seriesKey}") && canSync)
        {
            syncedItems = SyncCurrentCharacterWeaponProgress(characterKey, seriesKey, syncJobs ?? jobs, syncStages ?? stages, itemLookup);
        }

        if (ImGui.IsItemHovered())
        {
            ImGui.SetTooltip("点击同步时先扫描当前角色背包、兵装库和装备栏；若游戏 ItemFinder 已有当前道具检索结果，则读取雇员、鞍囊、投影台等缓存位置，不主动弹出持有情况窗口。");
        }

        ImGui.SameLine();
        var groupByRole = configuration.GroupWeaponProgressByRole;
        if (ImGui.Checkbox("按职能显示##group-weapon-progress-by-role", ref groupByRole))
        {
            configuration.GroupWeaponProgressByRole = groupByRole;
            configuration.Save();
        }

        ImGui.SameLine();
        var showIcons = configuration.ShowWeaponProgressIcons;
        if (ImGui.Checkbox("显示武器图标##show-weapon-progress-icons", ref showIcons))
        {
            configuration.ShowWeaponProgressIcons = showIcons;
            configuration.Save();
        }

        ImGui.SameLine();
        var syncTime = canSync && configuration.WeaponProgressSyncTimes.TryGetValue(characterKey, out var time) ? time : "未同步";
        ImGui.TextDisabled($"上次同步：{syncTime}");
        ImGui.Spacing();

        if (seriesKey == "phantom")
        {
            DrawPhantomRewardWeapons();
            ImGui.Spacing();
        }

        foreach (var job in jobs)
        {
            var highestStage = GetHighestSyncedStage(seriesKey, job, stages, itemLookup, syncedItems);
            if (independentStages
                ? stages.Any(stage => isCompleteStage(stage) && IsStageOwned(seriesKey, job, stage, itemLookup, syncedItems))
                : highestStage != null && isCompleteStage(highestStage))
            {
                completedJobs++;
            }
        }

        if (configuration.GroupWeaponProgressByRole && IsToolSeries(seriesKey))
        {
            DrawWeaponCollectionRow(seriesKey, "制作职业", new[] { "crp", "bsm", "arm", "gsm", "ltw", "wvr", "alc", "cul" }, jobs, stages, itemLookup, syncedItems);
            DrawWeaponCollectionRow(seriesKey, "采集职业", new[] { "min", "btn", "fsh" }, jobs, stages, itemLookup, syncedItems);
        }
        else if (configuration.GroupWeaponProgressByRole)
        {
            DrawWeaponCollectionRow(seriesKey, "防护职能", new[] { "pld", "war", "drk", "gnb" }, jobs, stages, itemLookup, syncedItems);
            DrawWeaponCollectionRow(seriesKey, "治疗职能", new[] { "whm", "sch", "ast", "sge" }, jobs, stages, itemLookup, syncedItems);
            DrawWeaponCollectionRow(seriesKey, "近战职能 1", new[] { "mnk", "drg", "nin" }, jobs, stages, itemLookup, syncedItems);
            DrawWeaponCollectionRow(seriesKey, "近战职能 2", new[] { "sam", "rpr", "vpr" }, jobs, stages, itemLookup, syncedItems);
            DrawWeaponCollectionRow(seriesKey, "远程物理", new[] { "brd", "mch", "dnc" }, jobs, stages, itemLookup, syncedItems);
            DrawWeaponCollectionRow(seriesKey, "远程魔法", new[] { "blm", "smn", "rdm", "pct" }, jobs, stages, itemLookup, syncedItems);
            DrawWeaponCollectionRow(seriesKey, "特殊职业", new[] { "blu" }, jobs, stages, itemLookup, syncedItems);
        }
        else
        {
            DrawWeaponCollectionGrid(seriesKey, jobs, stages, itemLookup, syncedItems);
        }

        ImGui.TextDisabled(footerText(completedJobs));
    }

    private void DrawWeaponCollectionGrid(
        string seriesKey,
        IReadOnlyList<PhantomWeaponJob> jobs,
        IReadOnlyList<PhantomWeaponProgressStage> stages,
        IReadOnlyDictionary<(string JobKey, string StageKey), IReadOnlyList<Item>> itemLookup,
        IReadOnlyDictionary<string, List<uint>> syncedItems)
    {
        ImGui.Spacing();
        var tileWidth = configuration.ShowWeaponProgressIcons ? 120f : 94f;
        const int columns = 5;
        if (!ImGui.BeginTable($"{seriesKey}-weapon-collection-grid", columns, ImGuiTableFlags.SizingFixedFit | ImGuiTableFlags.PadOuterX))
        {
            return;
        }

        foreach (var job in jobs)
        {
            ImGui.TableNextColumn();
            var highestStage = GetHighestSyncedStage(seriesKey, job, stages, itemLookup, syncedItems);
            DrawWeaponCollectionTile(seriesKey, job, highestStage, stages, itemLookup, syncedItems, tileWidth);
        }

        ImGui.EndTable();
    }

    private void DrawWeaponCollectionRow(
        string seriesKey,
        string label,
        IReadOnlyList<string> jobKeys,
        IReadOnlyList<PhantomWeaponJob> jobs,
        IReadOnlyList<PhantomWeaponProgressStage> stages,
        IReadOnlyDictionary<(string JobKey, string StageKey), IReadOnlyList<Item>> itemLookup,
        IReadOnlyDictionary<string, List<uint>> syncedItems)
    {
        ImGui.Spacing();
        ImGui.TextColored(new Vector4(0.58f, 0.86f, 0.90f, 1f), label);
        var tileWidth = configuration.ShowWeaponProgressIcons ? 120f : 94f;
        if (!ImGui.BeginTable($"{seriesKey}-weapon-row-{label}", jobKeys.Count, ImGuiTableFlags.SizingFixedFit | ImGuiTableFlags.PadOuterX))
        {
            return;
        }

        foreach (var key in jobKeys)
        {
            var job = jobs.FirstOrDefault(job => job.Key == key);
            if (job == null)
            {
                continue;
            }

            ImGui.TableNextColumn();
            var highestStage = GetHighestSyncedStage(seriesKey, job, stages, itemLookup, syncedItems);
            DrawWeaponCollectionTile(seriesKey, job, highestStage, stages, itemLookup, syncedItems, tileWidth);
        }

        ImGui.EndTable();
    }

    private void DrawPityItems(string seriesKey, string? sourceLabel = null)
    {
        if (!PityItems.TryGetValue(seriesKey, out var items))
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(sourceLabel))
        {
            items = items.Where(item => string.Equals(item.SourceLabel, sourceLabel, StringComparison.Ordinal)).ToArray();
            if (items.Count == 0)
            {
                return;
            }
        }

        ImGui.Spacing();
        ImGui.Separator();
        ImGui.TextColored(new Vector4(0.58f, 0.86f, 0.90f, 1f), "材料数量");
        ImGui.TextDisabled("读取当前已加载的背包、鞍囊和雇员库存；未打开过的雇员缓存可能不完整。");
        var quantities = GetLoadedItemQuantities(items.Select(item => item.ItemId));
        if (seriesKey == "elegant")
        {
            DrawElegantPityItems(items, quantities);
            return;
        }

        var columns = seriesKey switch
        {
            "ultimate" => Math.Min(items.Count, 4),
            "eureka" or "resistance" => Math.Min(items.Count, 5),
            "zodiac" or "anima" => Math.Min(items.Count, 5),
            _ => items.Count,
        };
        if (!ImGui.BeginTable($"pity-items-{seriesKey}", columns, ImGuiTableFlags.SizingStretchSame | ImGuiTableFlags.PadOuterX))
        {
            return;
        }

        foreach (var item in items)
        {
            var required = seriesKey switch
            {
                "manderville" => Math.Max(0, GetTotalWeaponCount("manderville") - GetCompletedWeaponCount("manderville", GetMandervillePityStage(item.Name))) * 3,
                "phantom" => Math.Max(0, GetTotalWeaponCount("phantom") - GetCompletedWeaponCount("phantom", GetPhantomPityStage(item.Name))) * 3,
                "eureka" => item.Once ? item.Needed : Math.Max(0, GetTotalWeaponCount("eureka") - GetCompletedWeaponCount("eureka", item.SourceLabel)) * item.Needed,
                "resistance" => item.Once ? item.Needed : Math.Max(0, GetTotalWeaponCount("resistance") - GetCompletedWeaponCount("resistance", item.SourceLabel)) * item.Needed,
                "zodiac" => Math.Max(0, GetTotalWeaponCount("zodiac") - GetCompletedWeaponCount("zodiac", item.SourceLabel)) * item.Needed,
                "anima" => Math.Max(0, GetTotalWeaponCount("anima") - GetCompletedWeaponCount("anima", item.SourceLabel)) * item.Needed,
                "ultimate" => GetUltimatePityRequirement(item.SourceLabel),
                _ => 0,
            };
            var note = seriesKey switch
            {
                "manderville" or "phantom" => "每把武器需要 3 个",
                "eureka" or "resistance" or "zodiac" or "anima" => item.Once ? $"一次性交付 {item.Needed} 个" : $"每把需要 {item.Needed} 个",
                "ultimate" => item.SourceLabel,
                _ => item.SourceLabel,
            };
            ImGui.TableNextColumn();
            DrawPityItemCard(seriesKey, item, quantities.GetValueOrDefault(item.ItemId), required, note);
        }

        ImGui.EndTable();
    }

    private int GetUltimatePityRequirement(string? sourceLabel)
    {
        var stageIndex = sourceLabel switch
        {
            "绝巴哈" => 0,
            "绝神兵" => 1,
            "绝亚" => 2,
            "绝龙诗" => 3,
            "绝欧" => 4,
            "绝伊甸" => 5,
            "绝妖星" => 6,
            _ => -1,
        };
        if (stageIndex < 0)
        {
            return 0;
        }

        var stageKey = RelicWeaponGuide.UltimateProgressStages[stageIndex].Key;
        return Math.Max(0, GetTotalWeaponCount("ultimate", stageKey) - GetCompletedWeaponCount("ultimate", stageKey));
    }

    private static string? GetUltimatePitySourceLabel(string stageKey)
        => stageKey switch
        {
            "ultimate-ucob" => "绝巴哈",
            "ultimate-uwu" => "绝神兵",
            "ultimate-tea" => "绝亚",
            "ultimate-dsr" => "绝龙诗",
            "ultimate-top" => "绝欧",
            "ultimate-fru" => "绝伊甸",
            "ultimate-chaos" => "绝妖星",
            _ => null,
        };

    private void DrawElegantPityItems(IReadOnlyList<PityItem> items, IReadOnlyDictionary<uint, int> quantities)
    {
        var target = Math.Max(0, GetTotalWeaponCount("elegant") - GetCompletedWeaponCount("elegant", "elegant"));
        var medicine = quantities.GetValueOrDefault(41699u);
        var aloaloBooks = quantities.GetValueOrDefault(41080u);
        var brassCoins = quantities.GetValueOrDefault(50847u);
        var corvosBooks = quantities.GetValueOrDefault(49125u);
        var exchangeable = aloaloBooks + brassCoins / 40 + corvosBooks / 20;

        if (!ImGui.BeginTable("pity-items-elegant", 4, ImGuiTableFlags.SizingStretchSame | ImGuiTableFlags.PadOuterX))
        {
            return;
        }

        foreach (var item in items)
        {
            var quantity = quantities.GetValueOrDefault(item.ItemId);
            var required = item.ItemId switch
            {
                41699 => target,
                41080 => target,
                50847 => target * 40,
                49125 => target * 20,
                _ => 0,
            };
            var note = item.ItemId switch
            {
                41080 => $"可兑换 {aloaloBooks} 个强化药",
                50847 => $"可兑换 {brassCoins / 40} 个强化药",
                49125 => $"可兑换 {corvosBooks / 20} 个强化药",
                _ => $"加素材可兑换 {medicine + exchangeable}/{target}",
            };
            ImGui.TableNextColumn();
            DrawPityItemCard("elegant", item, quantity, required, note);
        }

        ImGui.EndTable();
    }

    private static string? GetPitySource(string seriesKey, string itemName)
    {
        if (!RelicWeaponGuide.Series.TryGetValue(seriesKey, out var series))
        {
            return null;
        }

        foreach (var stage in series.Stages)
        {
            foreach (var requirement in stage.Requirements)
            {
                if (string.Equals(requirement.Name, itemName, StringComparison.Ordinal)
                    && !string.IsNullOrWhiteSpace(requirement.Source))
                {
                    return requirement.Source;
                }
            }
        }

        return null;
    }

    private static void DrawPityItemCard(string seriesKey, PityItem item, int quantity, int required, string? note)
    {
        var width = Math.Max(138f, ImGui.GetColumnWidth() - 8f);
        var height = 72f;
        var cursor = ImGui.GetCursorScreenPos();
        var drawList = ImGui.GetWindowDrawList();
        var complete = required > 0 && quantity >= required;
        var border = complete ? new Vector4(0.30f, 0.84f, 0.78f, 0.92f) : new Vector4(0.26f, 0.32f, 0.38f, 0.95f);
        drawList.AddRectFilled(cursor, cursor + new Vector2(width, height), ImGui.GetColorU32(new Vector4(0.09f, 0.12f, 0.16f, 0.94f)), 6f);
        drawList.AddRect(cursor, cursor + new Vector2(width, height), ImGui.GetColorU32(border), 6f);
        ImGui.SetCursorScreenPos(cursor + new Vector2(10f, 8f));
        ImGui.TextUnformatted(item.Name);
        ImGui.SetCursorScreenPos(cursor + new Vector2(10f, 29f));
        ImGui.TextColored(complete ? new Vector4(0.54f, 0.94f, 0.76f, 1f) : new Vector4(0.88f, 0.90f, 0.94f, 1f), required > 0 ? $"{quantity}/{required}" : quantity.ToString());
        ImGui.SetCursorScreenPos(cursor + new Vector2(10f, 50f));
        ImGui.TextDisabled(note ?? $"Item ID {item.ItemId}");
        ImGui.SetCursorScreenPos(cursor);
        ImGui.InvisibleButton($"pity-item-{seriesKey}-{item.ItemId}", new Vector2(width, height));
        if (ImGui.IsItemClicked(ImGuiMouseButton.Right))
        {
            OpenPityItemWiki(item);
        }

        if (ImGui.IsItemHovered())
        {
            var source = item.SourceOverride ?? GetPitySource(seriesKey, item.Name);
            var tooltip = $"{item.Name}\n当前已加载库存：{quantity}\n全部目标需求：{required}";
            if (!string.IsNullOrWhiteSpace(source))
            {
                tooltip += $"\n来源：{source}";
            }

            tooltip += "\n右键打开 wiki";
            ImGui.SetTooltip(tooltip);
        }
        ImGui.SetCursorScreenPos(cursor + new Vector2(0f, height + 6f));
    }

    private static void OpenPityItemWiki(PityItem item)
    {
        var items = DalamudApi.DataManager.GetExcelSheet<Item>();
        var wikiTitle = item.WikiTitle;
        if (string.IsNullOrWhiteSpace(wikiTitle))
        {
            var wikiName = items.TryGetRow(item.ItemId, out var itemRow) ? itemRow.Name.ExtractText() : item.Name;
            if (string.IsNullOrWhiteSpace(wikiName))
            {
                wikiName = item.Name;
            }

            wikiTitle = $"物品:{wikiName}";
        }

        OpenUrl($"https://ff14.huijiwiki.com/wiki/{Uri.EscapeDataString(wikiTitle)}");
    }

    private static void ExportEurekaUpgradeItemIds()
    {
        try
        {
            var itemSheet = DalamudApi.DataManager.GetExcelSheet<Item>();

            var lines = new List<string>
            {
                "# Token|Item.RowId|ItemName",
            };
            var tokens = new HashSet<string>(StringComparer.Ordinal) { "丰水", "旧化" };
            foreach (var ((_, stageKey), ids) in WeaponItemIds.Get("eureka"))
            {
                if (stageKey == "eureka-physeos")
                {
                    continue;
                }

                foreach (var id in ids)
                {
                    if (!itemSheet.TryGetRow(id, out var item))
                    {
                        continue;
                    }

                    var name = item.Name.ExtractText();
                    if (string.IsNullOrWhiteSpace(name))
                    {
                        continue;
                    }

                    var cut = name.IndexOfAny(new[] { '·', '+' });
                    var token = cut > 0 ? name[..cut] : name;
                    if (token.Length >= 2)
                    {
                        tokens.Add(token);
                    }
                }
            }

            var matched = 0;
            foreach (var item in itemSheet)
            {
                if (item.RowId == 0)
                {
                    continue;
                }

                var name = item.Name.ExtractText();
                if (string.IsNullOrEmpty(name))
                {
                    continue;
                }

                foreach (var token in tokens)
                {
                    if (name.Contains(token, StringComparison.Ordinal))
                    {
                        matched++;
                        lines.Add($"{token}|{item.RowId}|{name}");
                        break;
                    }
                }
            }
            lines.Insert(1, $"# tokens={tokens.Count}");

            var output = string.Join(Environment.NewLine, lines);
            var path = Path.Combine(DalamudApi.PluginInterface.GetPluginConfigDirectory(), "eureka-upgrade-item-ids.txt");
            File.WriteAllText(path, output);
            ImGui.SetClipboardText(output);
            PrintChat($"已导出优武强化候选：{matched} 条。文件：{path}");
        }
        catch (Exception ex)
        {
            DalamudApi.Log.Error(ex, "Failed to export Eureka upgrade item ids.");
            PrintChat($"导出优武强化 ID 失败：{ex.Message}");
        }
    }

    private int GetTotalWeaponCount(string seriesKey, string? stageKey = null)
        => seriesKey switch
        {
            "phantom" => PhantomWeaponGuide.WeaponJobs.Count,
            "manderville" => MandervilleWeaponGuide.WeaponJobs.Count,
            "elegant" => RelicWeaponGuide.ElegantWeaponJobs.Count,
            "eureka" => RelicWeaponGuide.EurekaWeaponJobs.Count,
            "resistance" => RelicWeaponGuide.ResistanceWeaponJobs.Count,
            "zodiac" => RelicWeaponGuide.ZodiacWeaponJobs.Count,
            "anima" => RelicWeaponGuide.AnimaWeaponJobs.Count,
            "ultimate" => GetUltimateWeaponCount(stageKey),
            _ => 0,
        };

    private static int GetUltimateWeaponCount(string? stageKey)
    {
        var stageIndex = RelicWeaponGuide.UltimateProgressStages
            .Select((stage, index) => (stage.Key, index))
            .FirstOrDefault(value => value.Key == stageKey).index;
        return RelicWeaponGuide.UltimateWeaponJobs.Count(job =>
            job.StageItemNames.Count > stageIndex
            && job.StageItemNames[stageIndex].Any(name => !string.IsNullOrWhiteSpace(name)));
    }

    private int GetCompletedWeaponCount(string seriesKey, string? stageKey)
    {
        if (string.IsNullOrWhiteSpace(stageKey))
        {
            return 0;
        }

        var characterKey = GetCurrentCharacterKey();
        if (characterKey.Length == 0
            || !configuration.WeaponProgressItemsByCharacter.TryGetValue(characterKey, out var syncedItems))
        {
            return 0;
        }

        return seriesKey switch
        {
            "phantom" => GetCompletedCumulativeStageCount("phantom", stageKey, PhantomWeaponGuide.WeaponJobs, PhantomWeaponGuide.ProgressStages, GetPhantomWeaponItemLookup(), syncedItems),
            "manderville" => GetCompletedCumulativeStageCount("manderville", stageKey, MandervilleWeaponGuide.WeaponJobs, MandervilleWeaponGuide.ProgressStages, GetMandervilleWeaponItemLookup(), syncedItems),
            "elegant" => GetCompletedCumulativeStageCount("elegant", stageKey, RelicWeaponGuide.ElegantWeaponJobs, RelicWeaponGuide.ElegantProgressStages, GetElegantWeaponItemLookup(), syncedItems),
            "eureka" => GetCompletedCumulativeStageCount("eureka", stageKey, RelicWeaponGuide.EurekaWeaponJobs, RelicWeaponGuide.EurekaProgressStages, GetEurekaWeaponItemLookup(), syncedItems),
            "resistance" => GetCompletedCumulativeStageCount("resistance", stageKey, RelicWeaponGuide.ResistanceWeaponJobs, RelicWeaponGuide.ResistanceProgressStages, GetResistanceWeaponItemLookup(), syncedItems),
            "zodiac" => GetCompletedCumulativeStageCount("zodiac", stageKey, RelicWeaponGuide.ZodiacWeaponJobs, RelicWeaponGuide.ZodiacProgressStages, GetZodiacWeaponItemLookup(), syncedItems),
            "anima" => GetCompletedCumulativeStageCount("anima", stageKey, RelicWeaponGuide.AnimaWeaponJobs, RelicWeaponGuide.AnimaProgressStages, GetAnimaWeaponItemLookup(), syncedItems),
            "ultimate" => GetCompletedStageCount("ultimate", stageKey, RelicWeaponGuide.UltimateWeaponJobs, RelicWeaponGuide.UltimateProgressStages, GetUltimateWeaponItemLookup(), syncedItems),
            _ => 0,
        };
    }

    private static int GetCompletedCumulativeStageCount(
        string seriesKey,
        string stageKey,
        IReadOnlyList<PhantomWeaponJob> jobs,
        IReadOnlyList<PhantomWeaponProgressStage> stages,
        IReadOnlyDictionary<(string JobKey, string StageKey), IReadOnlyList<Item>> itemLookup,
        IReadOnlyDictionary<string, List<uint>> syncedItems)
    {
        var targetIndex = stages.Select((stage, index) => (stage.Key, index))
            .FirstOrDefault(value => value.Key == stageKey).index;
        return jobs.Count(job =>
        {
            var highest = GetHighestSyncedStage(seriesKey, job, stages, itemLookup, syncedItems);
            var highestIndex = highest == null
                ? -1
                : stages.Select((stage, index) => (stage.Key, index)).First(value => value.Key == highest.Key).index;
            return highestIndex >= targetIndex;
        });
    }

    private static int GetCompletedStageCount(
        string seriesKey,
        string stageKey,
        IReadOnlyList<PhantomWeaponJob> jobs,
        IReadOnlyList<PhantomWeaponProgressStage> stages,
        IReadOnlyDictionary<(string JobKey, string StageKey), IReadOnlyList<Item>> itemLookup,
        IReadOnlyDictionary<string, List<uint>> syncedItems)
    {
        var stage = stages.FirstOrDefault(stage => stage.Key == stageKey);
        if (stage == null)
        {
            return 0;
        }

        return jobs.Count(job => IsStageOwned(seriesKey, job, stage, itemLookup, syncedItems));
    }

    private static string? GetPhantomPityStage(string name)
        => name switch
        {
            "新月矿石" => "penumbra",
            "上弦月矿石" => "umbra",
            "下弦月矿石" => "darkness",
            "朔月矿石" => "eclipse",
            _ => null,
        };

    private static string? GetMandervillePityStage(string name)
        => name switch
        {
            "稀少陨石" => "manderville-base",
            "稀少球粒陨石" => "manderville-amazing",
            "稀少无球粒陨石" => "manderville-majestic",
            "雏晶" => "manderville-complete",
            _ => null,
        };

    private static unsafe Dictionary<uint, int> GetLoadedItemQuantities(IEnumerable<uint> itemIds)
    {
        var targets = itemIds.ToHashSet();
        var result = targets.ToDictionary(itemId => itemId, _ => 0);
        var inventoryManager = InventoryManager.Instance();
        if (inventoryManager == null)
        {
            return result;
        }

        Dictionary<uint, int>? liveRetainerQuantities = null;
        foreach (var inventoryType in PityInventoryTypes)
        {
            var container = inventoryManager->GetInventoryContainer(inventoryType);
            if (container == null || !container->IsLoaded)
            {
                continue;
            }

            var isRetainer = IsRetainerInventoryType(inventoryType);
            if (isRetainer && liveRetainerQuantities == null)
            {
                liveRetainerQuantities = new Dictionary<uint, int>();
            }

            for (var index = 0; index < container->Size; index++)
            {
                var slot = container->GetInventorySlot(index);
                var itemId = NormalizeItemId(slot->ItemId);
                if (!targets.Contains(itemId))
                {
                    continue;
                }

                result[itemId] += slot->Quantity;
                if (isRetainer)
                {
                    liveRetainerQuantities![itemId] = liveRetainerQuantities.GetValueOrDefault(itemId) + slot->Quantity;
                }
            }
        }

        var finder = ItemFinderModule.Instance();
        if (finder != null)
        {
            // 已召唤雇员的实时库存与 ItemFinder 缓存是同一份数据，直接相加会翻倍。
            // 当前雇员按物品取“实时库存 / 缓存数量”中的较大值，其余雇员仍按缓存累加。
            var activeRetainerId = liveRetainerQuantities != null ? GetActiveRetainerId() : 0UL;
            foreach (var cached in finder->RetainerInventories)
            {
                var retainer = cached.Item2.Value;
                if (retainer == null)
                {
                    continue;
                }

                var isActiveRetainer = activeRetainerId != 0 && cached.Item1 == activeRetainerId;
                var cachedQuantities = isActiveRetainer ? new Dictionary<uint, int>() : null;
                var ids = retainer->ItemIds;
                var counts = retainer->ItemCount;
                for (var index = 0; index < ids.Length; index++)
                {
                    var itemId = NormalizeItemId(ids[index]);
                    if (itemId == 0 || !targets.Contains(itemId))
                    {
                        continue;
                    }

                    var quantity = index < counts.Length ? counts[index] : 0;
                    var amount = quantity > 0 ? quantity : 1;
                    if (cachedQuantities == null)
                    {
                        result[itemId] += amount;
                    }
                    else
                    {
                        cachedQuantities[itemId] = cachedQuantities.GetValueOrDefault(itemId) + amount;
                    }
                }

                if (cachedQuantities == null)
                {
                    continue;
                }

                foreach (var (itemId, amount) in cachedQuantities)
                {
                    var extra = amount - liveRetainerQuantities!.GetValueOrDefault(itemId);
                    if (extra > 0)
                    {
                        result[itemId] += extra;
                    }
                }
            }
        }

        return result;
    }

    private static unsafe ulong GetActiveRetainerId()
    {
        var manager = RetainerManager.Instance();
        if (manager == null)
        {
            return 0UL;
        }

        var active = manager->GetActiveRetainer();
        if (active != null)
        {
            return active->RetainerId;
        }

        return manager->LastSelectedRetainerId;
    }

    private static bool IsRetainerInventoryType(InventoryType type)
        => type is InventoryType.RetainerPage1 or InventoryType.RetainerPage2 or InventoryType.RetainerPage3
            or InventoryType.RetainerPage4 or InventoryType.RetainerPage5 or InventoryType.RetainerPage6
            or InventoryType.RetainerPage7;

    private Dictionary<(string JobKey, string StageKey), IReadOnlyList<Item>> GetPhantomWeaponItemLookup()
    {
        weaponItemLookup ??= BuildWeaponItemLookupById(DalamudApi.DataManager.GetExcelSheet<Item>(), PhantomWeaponGuide.ProgressItemIds);
        return weaponItemLookup;
    }

    private Dictionary<string, IReadOnlyList<Item>> GetPhantomRewardWeaponItemLookup()
    {
        phantomRewardWeaponItemLookup ??= BuildRewardWeaponItemLookup(DalamudApi.DataManager.GetExcelSheet<Item>(), PhantomWeaponGuide.RewardWeapons);
        return phantomRewardWeaponItemLookup;
    }

    private Dictionary<(string JobKey, string StageKey), IReadOnlyList<Item>> GetMandervilleWeaponItemLookup()
    {
        mandervilleWeaponItemLookup ??= BuildWeaponItemLookupById(DalamudApi.DataManager.GetExcelSheet<Item>(), WeaponItemIds.Get("manderville"));
        return mandervilleWeaponItemLookup;
    }

    private Dictionary<(string JobKey, string StageKey), IReadOnlyList<Item>> GetElegantWeaponItemLookup()
    {
        elegantWeaponItemLookup ??= BuildWeaponItemLookupById(DalamudApi.DataManager.GetExcelSheet<Item>(), WeaponItemIds.Get("elegant"));
        return elegantWeaponItemLookup;
    }

    private Dictionary<(string JobKey, string StageKey), IReadOnlyList<Item>> GetCosmicToolItemLookup()
    {
        cosmicToolItemLookup ??= BuildWeaponItemLookupById(DalamudApi.DataManager.GetExcelSheet<Item>(), WeaponItemIds.Get("cosmic"));
        return cosmicToolItemLookup;
    }

    private Dictionary<(string JobKey, string StageKey), IReadOnlyList<Item>> GetZodiacWeaponItemLookup()
    {
        zodiacWeaponItemLookup ??= BuildWeaponItemLookupById(DalamudApi.DataManager.GetExcelSheet<Item>(), WeaponItemIds.Get("zodiac"));
        return zodiacWeaponItemLookup;
    }

    private Dictionary<(string JobKey, string StageKey), IReadOnlyList<Item>> GetAnimaWeaponItemLookup()
    {
        animaWeaponItemLookup ??= BuildWeaponItemLookupById(DalamudApi.DataManager.GetExcelSheet<Item>(), WeaponItemIds.Get("anima"));
        return animaWeaponItemLookup;
    }

    private Dictionary<(string JobKey, string StageKey), IReadOnlyList<Item>> GetEurekaWeaponItemLookup()
    {
        eurekaWeaponItemLookup ??= BuildWeaponItemLookupById(DalamudApi.DataManager.GetExcelSheet<Item>(), WeaponItemIds.Get("eureka"));
        return eurekaWeaponItemLookup;
    }

    private Dictionary<(string JobKey, string StageKey), IReadOnlyList<Item>> GetResistanceWeaponItemLookup()
    {
        resistanceWeaponItemLookup ??= BuildWeaponItemLookupById(DalamudApi.DataManager.GetExcelSheet<Item>(), WeaponItemIds.Get("resistance"));
        return resistanceWeaponItemLookup;
    }

    private Dictionary<(string JobKey, string StageKey), IReadOnlyList<Item>> GetSkysteelToolItemLookup()
    {
        skysteelToolItemLookup ??= BuildWeaponItemLookupById(DalamudApi.DataManager.GetExcelSheet<Item>(), WeaponItemIds.Get("skysteel"));
        return skysteelToolItemLookup;
    }

    private Dictionary<(string JobKey, string StageKey), IReadOnlyList<Item>> GetSplendorousToolItemLookup()
    {
        splendorousToolItemLookup ??= BuildWeaponItemLookupById(DalamudApi.DataManager.GetExcelSheet<Item>(), WeaponItemIds.Get("splendorous"));
        return splendorousToolItemLookup;
    }

    private Dictionary<(string JobKey, string StageKey), IReadOnlyList<Item>> GetUltimateWeaponItemLookup()
    {
        ultimateWeaponItemLookup ??= BuildWeaponItemLookupById(DalamudApi.DataManager.GetExcelSheet<Item>(), WeaponItemIds.Get("ultimate"));
        return ultimateWeaponItemLookup;
    }

    private Dictionary<(string JobKey, string StageKey), IReadOnlyList<Item>> GetDeepDungeonWeaponItemLookup(DeepDungeonWeaponSeries series)
    {
        if (!deepDungeonWeaponItemLookups.TryGetValue(series.SeriesKey, out var lookup))
        {
            var itemIds = WeaponItemIds.GetOrEmpty(series.SeriesKey).ToDictionary(entry => entry.Key, entry => entry.Value);
            var debugPath = Path.Combine(DalamudApi.PluginInterface.GetPluginConfigDirectory(), "deep-dungeon-weapon-item-ids.txt");
            if (File.Exists(debugPath))
            {
                foreach (var line in File.ReadAllLines(debugPath))
                {
                    var fields = line.Split('|', 5);
                    if (fields.Length != 5
                        || fields[0] != series.SeriesKey
                        || !uint.TryParse(fields[3], out var itemId))
                    {
                        continue;
                    }

                    var key = (fields[1], fields[2]);
                    itemIds[key] = itemIds.TryGetValue(key, out var existing)
                        ? existing.Concat(new[] { itemId }).Distinct().ToArray()
                        : new[] { itemId };
                }
            }

            lookup = BuildWeaponItemLookupById(DalamudApi.DataManager.GetExcelSheet<Item>(), itemIds);
            deepDungeonWeaponItemLookups[series.SeriesKey] = lookup;
        }

        return lookup;
    }

    private static bool IsToolSeries(string seriesKey)
        => seriesKey is "cosmic" or "skysteel" or "splendorous";

    private unsafe Dictionary<string, List<uint>> SyncCurrentCharacterWeaponProgress(
        string characterKey,
        string seriesKey,
        IReadOnlyList<PhantomWeaponJob> jobs,
        IReadOnlyList<PhantomWeaponProgressStage> stages,
        IReadOnlyDictionary<(string JobKey, string StageKey), IReadOnlyList<Item>> itemLookup)
    {
        var synced = configuration.WeaponProgressItemsByCharacter.TryGetValue(characterKey, out var stored)
            ? new Dictionary<string, List<uint>>(stored)
            : new Dictionary<string, List<uint>>();
        if (itemLookup.Count == 0)
        {
            return synced;
        }

        var ownedItemIds = GetOwnedWeaponItemIds();
        foreach (var key in synced.Keys.Where(key => key.StartsWith($"{seriesKey}:", StringComparison.Ordinal)).ToArray())
        {
            synced.Remove(key);
        }

        if (seriesKey == "phantom")
        {
            foreach (var key in synced.Keys.Where(key => key.Count(ch => ch == ':') == 1).ToArray())
            {
                synced.Remove(key);
            }
        }

        if (seriesKey == "phantom")
        {
            var rewardLookup = GetPhantomRewardWeaponItemLookup();
            foreach (var reward in PhantomWeaponGuide.RewardWeapons)
            {
                if (!rewardLookup.TryGetValue(reward.Key, out var rewardItems))
                {
                    continue;
                }

                var ownedRewardItems = rewardItems
                    .Where(item => ownedItemIds.Contains(item.RowId) || ItemFinderHasItem(item))
                    .Select(item => item.RowId)
                    .ToList();
                if (ownedRewardItems.Count > 0)
                {
                    synced[GetRewardWeaponProgressKey(seriesKey, reward)] = ownedRewardItems;
                }
            }
        }

        foreach (var job in jobs)
        {
            foreach (var stage in stages)
            {
                if (!itemLookup.TryGetValue((job.Key, stage.Key), out var items))
                {
                    continue;
                }

                var ownedStageItems = items
                    .Where(item => ownedItemIds.Contains(item.RowId) || ItemFinderHasItem(item))
                    .Select(item => item.RowId)
                    .ToList();
                if (ownedStageItems.Count > 0)
                {
                    synced[GetWeaponProgressKey(seriesKey, job, stage)] = ownedStageItems;
                }
            }
        }

        if (configuration.DebugLogSyncedItemLocations)
        {
            LogSyncedWeaponItemLocations(seriesKey, itemLookup, synced, configuration.DebugLogMissingItemLocations);
            if (seriesKey == "phantom")
            {
                LogSyncedRewardWeaponItemLocations(seriesKey, GetPhantomRewardWeaponItemLookup(), synced, configuration.DebugLogMissingItemLocations);
            }
        }

        configuration.WeaponProgressItemsByCharacter[characterKey] = synced;
        configuration.WeaponProgressSyncTimes[characterKey] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        configuration.Save();
        return synced;
    }

    private static void LogSyncedWeaponItemLocations(
        string seriesKey,
        IReadOnlyDictionary<(string JobKey, string StageKey), IReadOnlyList<Item>> itemLookup,
        IReadOnlyDictionary<string, List<uint>> synced,
        bool logMissingItems)
    {
        var loggedItemIds = new HashSet<uint>();
        var syncedItemIds = synced
            .Where(entry => entry.Key.StartsWith($"{seriesKey}:", StringComparison.Ordinal))
            .SelectMany(entry => entry.Value)
            .ToHashSet();
        foreach (var items in itemLookup.Values)
        {
            foreach (var item in items)
            {
                if (!loggedItemIds.Add(item.RowId))
                {
                    continue;
                }

                var locations = GetItemStorageLocations(item);
                var status = locations.Count > 0
                    ? string.Join("、", locations)
                    : syncedItemIds.Contains(item.RowId)
                        ? "已命中，位置缓存不可用"
                        : "未找到";
                if (status == "未找到" && !logMissingItems)
                {
                    continue;
                }

                PrintChat($"DEBUG [{GetDebugSeriesDisplayName(seriesKey)}] {item.Name.ExtractText()}：{status}");
            }
        }
    }

    private static void LogSyncedRewardWeaponItemLocations(
        string seriesKey,
        IReadOnlyDictionary<string, IReadOnlyList<Item>> rewardLookup,
        IReadOnlyDictionary<string, List<uint>> synced,
        bool logMissingItems)
    {
        foreach (var reward in PhantomWeaponGuide.RewardWeapons)
        {
            if (!rewardLookup.TryGetValue(reward.Key, out var items))
            {
                if (logMissingItems)
                {
                    PrintChat($"DEBUG [{GetDebugSeriesDisplayName(seriesKey)}] {string.Join("/", reward.ItemNames)}：未匹配物品表");
                }

                continue;
            }

            var syncedItemIds = synced.TryGetValue(GetRewardWeaponProgressKey(seriesKey, reward), out var itemIds)
                ? itemIds.ToHashSet()
                : new HashSet<uint>();
            foreach (var item in items)
            {
                var locations = GetItemStorageLocations(item);
                var status = locations.Count > 0
                    ? string.Join("、", locations)
                    : syncedItemIds.Contains(item.RowId)
                        ? "已命中，位置缓存不可用"
                        : "未找到";
                if (status == "未找到" && !logMissingItems)
                {
                    continue;
                }

                PrintChat($"DEBUG [{GetDebugSeriesDisplayName(seriesKey)}] {item.Name.ExtractText()}：{status}");
            }
        }
    }

    private static string GetDebugSeriesDisplayName(string seriesKey)
        => seriesKey switch
        {
            "phantom" => "幻武",
            "manderville" => "曼武",
            "zodiac" => "古武",
            "anima" => "魂武",
            "eureka" => "优武",
            "resistance" => "义武",
            "skysteel" => "天钢",
            "splendorous" => "莫雯",
            "cosmic" => "宇宙",
            "ultimate" => "绝武",
            "deep-dungeon-palace" => "深武·死者宫殿",
            "deep-dungeon-heaven-on-high" => "深武·天之御柱",
            "deep-dungeon-eureka-orthos" => "深武·正统优雷卡",
            "deep-dungeon-pilgrims-traverse" => "深武·朝圣交错路",
            _ => seriesKey,
        };

    private static unsafe IReadOnlyList<string> GetItemStorageLocations(Item item)
    {
        var locations = new HashSet<string>(StringComparer.Ordinal);
        var itemId = NormalizeItemId(item.RowId);
        var inventoryManager = InventoryManager.Instance();
        if (inventoryManager != null)
        {
            AddInventoryLocation(inventoryManager, InventoryType.Inventory1, itemId, "背包", locations);
            AddInventoryLocation(inventoryManager, InventoryType.Inventory2, itemId, "背包", locations);
            AddInventoryLocation(inventoryManager, InventoryType.Inventory3, itemId, "背包", locations);
            AddInventoryLocation(inventoryManager, InventoryType.Inventory4, itemId, "背包", locations);
            AddInventoryLocation(inventoryManager, InventoryType.ArmoryMainHand, itemId, "兵装库", locations);
            AddInventoryLocation(inventoryManager, InventoryType.ArmoryOffHand, itemId, "兵装库", locations);
            AddInventoryLocation(inventoryManager, InventoryType.EquippedItems, itemId, "装备中", locations);
        }

        var finder = ItemFinderModule.Instance();
        if (finder == null)
        {
            return locations.ToArray();
        }

        if (ContainsItemId(finder->SaddleBagItemIds, itemId)
            || ContainsItemId(finder->PremiumSaddleBagItemIds, itemId))
        {
            locations.Add("鞍囊");
        }

        var dresserCacheIds = new HashSet<uint>();
        foreach (var cacheId in finder->GlamourDresserItemIds)
        {
            AddDresserCacheItemId(dresserCacheIds, cacheId);
        }

        if (dresserCacheIds.Contains(itemId))
        {
            locations.Add("投影台");
        }

        var mirageDresser = new HashSet<uint>();
        AddGlamourDresserItemIds(mirageDresser);
        if (mirageDresser.Contains(itemId))
        {
            locations.Add("幻影台");
        }

        var cabinetRow = DalamudApi.DataManager.GetExcelSheet<Cabinet>()
            .FirstOrDefault(row => row.Item.RowId == itemId);
        if (cabinetRow.RowId > 0 && IsCabinetItemOwned(cabinetRow.RowId, finder))
        {
            locations.Add("收藏柜");
        }

        foreach (var retainerPointer in finder->RetainerInventories.Values)
        {
            var retainer = retainerPointer.Value;
            if (retainer != null
                && (ContainsItemId(retainer->EquippedItemIds, itemId)
                    || ContainsItemId(retainer->ItemIds, itemId)))
            {
                locations.Add("雇员");
                break;
            }
        }

        AddCurrentItemFinderLocations(item, finder, locations);
        return locations.ToArray();
    }

    private static unsafe void AddInventoryLocation(
        InventoryManager* inventoryManager,
        InventoryType inventoryType,
        uint itemId,
        string location,
        HashSet<string> locations)
    {
        var container = inventoryManager->GetInventoryContainer(inventoryType);
        if (container == null)
        {
            return;
        }

        for (var index = 0; index < container->Size; index++)
        {
            if (NormalizeItemId(container->GetInventorySlot(index)->ItemId) == itemId)
            {
                locations.Add(location);
                return;
            }
        }
    }

    private static bool ContainsItemId(Span<uint> itemIds, uint itemId)
    {
        foreach (var candidateId in itemIds)
        {
            if (NormalizeItemId(candidateId) == itemId)
            {
                return true;
            }
        }

        return false;
    }

    private static unsafe bool IsCabinetItemOwned(uint cabinetRowId, ItemFinderModule* finder)
    {
        var uiState = FFXIVClientStructs.FFXIV.Client.Game.UI.UIState.Instance();
        if (uiState != null && uiState->Cabinet.IsCabinetLoaded() && uiState->Cabinet.IsItemInCabinet(cabinetRowId))
        {
            return true;
        }

        if (finder->CabinetState != (byte)FFXIVClientStructs.FFXIV.Client.Game.UI.Cabinet.CabinetState.Loaded)
        {
            return false;
        }

        var bits = finder->CabinetItemUnlockBits;
        var wordIndex = (int)(cabinetRowId >> 5);
        var bitIndex = (int)(cabinetRowId & 31);
        return (uint)wordIndex < (uint)bits.Length && (bits[wordIndex] & (1u << bitIndex)) != 0;
    }

    private static unsafe void AddCurrentItemFinderLocations(Item item, ItemFinderModule* finder, HashSet<string> locations)
    {
        if (finder->Result == null
            || !ContainsItemId(finder->RequestItemIds, NormalizeItemId(item.RowId)))
        {
            return;
        }

        var result = finder->Result;
        var added = locations.Count;
        if (result->SaddleBagPage1Count + result->SaddleBagPage2Count + result->PremiumSaddleBagPage1Count + result->PremiumSaddleBagPage2Count > 0) locations.Add("鞍囊");
        if (result->ArmoireCount > 0) locations.Add("收藏柜");
        if (result->GlamourDresserCount > 0) locations.Add("投影台");
        for (var index = 0L; index < result->RetainerCount; index++)
        {
            var retainer = result->Retainer[index];
            if (retainer != null && (retainer->EquipmentSlot >= 0 || retainer->Page1Count + retainer->Page2Count + retainer->Page3Count + retainer->Page4Count + retainer->Page5Count > 0))
            {
                locations.Add("雇员");
                break;
            }
        }

        if (locations.Count == added)
        {
            locations.Add("检索命中");
        }
    }

    private static unsafe bool ItemFinderHasItem(Item item)
    {
        var finder = ItemFinderModule.Instance();
        if (finder == null || finder->Result == null)
        {
            return false;
        }

        var itemId = item.RowId;
        var normalizedItemId = NormalizeItemId(itemId);
        var currentResultMatchesItem = false;
        foreach (var requestItemId in finder->RequestItemIds)
        {
            if (NormalizeItemId(requestItemId) == normalizedItemId)
            {
                currentResultMatchesItem = true;
                break;
            }
        }

        if (!currentResultMatchesItem)
        {
            var resultItemName = finder->Result->ItemName.ToString().Trim();
            currentResultMatchesItem = string.Equals(resultItemName, item.Name.ExtractText(), StringComparison.Ordinal);
        }

        if (!currentResultMatchesItem)
        {
            return false;
        }

        var result = finder->Result;

        if (result->EquipmentSlot >= 0
            || result->ArmouryChestCount > 0
            || result->InventoryPage1Count > 0
            || result->InventoryPage2Count > 0
            || result->InventoryPage3Count > 0
            || result->InventoryPage4Count > 0
            || result->ArmoireCount > 0
            || result->SaddleBagPage1Count > 0
            || result->SaddleBagPage2Count > 0
            || result->PremiumSaddleBagPage1Count > 0
            || result->PremiumSaddleBagPage2Count > 0
            || result->GlamourDresserCount > 0)
        {
            return true;
        }

        for (var i = 0; i < result->RetainerCount; i++)
        {
            var retainer = result->Retainer[i];
            if (retainer == null)
            {
                continue;
            }

            if (retainer->EquipmentSlot >= 0
                || retainer->Page1Count > 0
                || retainer->Page2Count > 0
                || retainer->Page3Count > 0
                || retainer->Page4Count > 0
                || retainer->Page5Count > 0)
            {
                return true;
            }
        }

        return false;
    }

    private static string GetCurrentCharacterLabel()
    {
        var player = DalamudApi.ObjectTable.LocalPlayer;
        if (player == null)
        {
            return "未登录";
        }

        var world = player.HomeWorld.Value.Name.ExtractText();
        return string.IsNullOrWhiteSpace(world) ? player.Name.TextValue : $"{player.Name.TextValue}@{world}";
    }

    private static string GetCurrentCharacterKey()
    {
        var contentId = DalamudApi.PlayerState.ContentId;
        if (contentId != 0)
        {
            return contentId.ToString();
        }

        var player = DalamudApi.ObjectTable.LocalPlayer;
        if (player == null)
        {
            return string.Empty;
        }

        return GetCurrentCharacterLabel();
    }

    private unsafe HashSet<uint> GetOwnedWeaponItemIds()
    {
        var result = new HashSet<uint>();
        var inventoryManager = InventoryManager.Instance();
        if (inventoryManager != null)
        {
            foreach (var inventoryType in WeaponInventoryTypes)
            {
                var container = inventoryManager->GetInventoryContainer(inventoryType);
                if (container == null)
                {
                    continue;
                }

                for (var i = 0; i < container->Size; i++)
                {
                    var itemId = NormalizeItemId(container->GetInventorySlot(i)->ItemId);
                    if (itemId > 0)
                    {
                        result.Add(itemId);
                    }
                }
            }
        }

        var finder = ItemFinderModule.Instance();
        if (finder == null)
        {
            return result;
        }

        foreach (var itemId in finder->SaddleBagItemIds)
        {
            var normalizedItemId = NormalizeItemId(itemId);
            if (normalizedItemId > 0)
            {
                result.Add(normalizedItemId);
            }
        }

        foreach (var itemId in finder->PremiumSaddleBagItemIds)
        {
            var normalizedItemId = NormalizeItemId(itemId);
            if (normalizedItemId > 0)
            {
                result.Add(normalizedItemId);
            }
        }

        foreach (var itemId in finder->GlamourDresserItemIds)
        {
            AddDresserCacheItemId(result, itemId);
        }

        AddCabinetItemIds(result, finder);
        AddGlamourDresserItemIds(result);

        foreach (var retainerPointer in finder->RetainerInventories.Values)
        {
            var retainer = retainerPointer.Value;
            if (retainer == null)
            {
                continue;
            }

            foreach (var itemId in retainer->EquippedItemIds)
            {
                var normalizedItemId = NormalizeItemId(itemId);
                if (normalizedItemId > 0)
                {
                    result.Add(normalizedItemId);
                }
            }

            foreach (var itemId in retainer->ItemIds)
            {
                var normalizedItemId = NormalizeItemId(itemId);
                if (normalizedItemId > 0)
                {
                    result.Add(normalizedItemId);
                }
            }
        }

        if (finder->Result != null)
        {
            foreach (var itemId in finder->RequestItemIds)
            {
                var normalizedItemId = NormalizeItemId(itemId);
                if (normalizedItemId > 0)
                {
                    result.Add(normalizedItemId);
                }
            }
        }

        return result;
    }

    private static unsafe void AddCabinetItemIds(HashSet<uint> result, ItemFinderModule* finder)
    {
        var cabinet = FFXIVClientStructs.FFXIV.Client.Game.UI.UIState.Instance();
        var liveCabinetLoaded = cabinet != null && cabinet->Cabinet.IsCabinetLoaded();
        var cachedCabinetLoaded = finder->CabinetState == (byte)FFXIVClientStructs.FFXIV.Client.Game.UI.Cabinet.CabinetState.Loaded;
        if (!liveCabinetLoaded && !cachedCabinetLoaded)
        {
            return;
        }

        var cachedBits = finder->CabinetItemUnlockBits;
        foreach (var cabinetRow in DalamudApi.DataManager.GetExcelSheet<Cabinet>())
        {
            var owned = liveCabinetLoaded && cabinet->Cabinet.IsItemInCabinet(cabinetRow.RowId);
            if (!owned && cachedCabinetLoaded)
            {
                var wordIndex = (int)(cabinetRow.RowId >> 5);
                var bitIndex = (int)(cabinetRow.RowId & 31);
                owned = (uint)wordIndex < (uint)cachedBits.Length && (cachedBits[wordIndex] & (1u << bitIndex)) != 0;
            }

            if (owned && cabinetRow.Item.RowId > 0)
            {
                result.Add(cabinetRow.Item.RowId);
            }
        }
    }

    private static uint NormalizeItemId(uint itemId)
        => itemId >= 1_000_000 ? itemId % 1_000_000 : itemId;

    private static unsafe void AddGlamourDresserItemIds(HashSet<uint> result)
    {
        var mirage = FFXIVClientStructs.FFXIV.Client.Game.MirageManager.Instance();
        if (mirage == null || !mirage->PrismBoxLoaded)
        {
            return;
        }

        var itemSheet = DalamudApi.DataManager.GetExcelSheet<Item>();
        var setSheet = DalamudApi.DataManager.GetExcelSheet<Lumina.Excel.Sheets.MirageStoreSetItem>();
        foreach (var rawId in mirage->PrismBoxItemIds)
        {
            if (rawId == 0)
            {
                continue;
            }

            var normalizedItemId = NormalizeItemId(rawId);
            if (normalizedItemId == 0)
            {
                continue;
            }

            if (setSheet.TryGetRow(normalizedItemId, out var setRow))
            {
                AddSetItems(result, setRow);
                continue;
            }

            if (itemSheet.TryGetRow(normalizedItemId, out var row)
                && !string.IsNullOrWhiteSpace(row.Name.ExtractText()))
            {
                result.Add(normalizedItemId);
            }
        }
    }

    private static void AddSetItems(HashSet<uint> result, Lumina.Excel.Sheets.MirageStoreSetItem setRow)
    {
        foreach (var id in new[] { setRow.MainHand.RowId, setRow.OffHand.RowId, setRow.Head.RowId, setRow.Body.RowId, setRow.Hands.RowId, setRow.Legs.RowId, setRow.Feet.RowId, setRow.Earrings.RowId, setRow.Necklace.RowId, setRow.Bracelets.RowId, setRow.Ring.RowId })
        {
            var normalized = NormalizeItemId(id);
            if (normalized > 0)
            {
                result.Add(normalized);
            }
        }
    }

    private static void AddDresserCacheItemId(HashSet<uint> result, uint rawId)
    {
        if (rawId == 0)
        {
            return;
        }

        var normalized = NormalizeItemId(rawId);
        if (normalized == 0)
        {
            return;
        }

        var setSheet = DalamudApi.DataManager.GetExcelSheet<Lumina.Excel.Sheets.MirageStoreSetItem>();
        if (setSheet.TryGetRow(normalized, out var setRow))
        {
            AddSetItems(result, setRow);
            return;
        }

        result.Add(normalized);
    }

    private static Dictionary<string, IReadOnlyList<Item>> BuildRewardWeaponItemLookup(
        Lumina.Excel.ExcelSheet<Item> itemSheet,
        IReadOnlyList<PhantomRewardWeapon> rewards)
    {
        var itemsByName = itemSheet
            .Where(item => item.RowId > 0)
            .GroupBy(item => item.Name.ExtractText(), StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);
        var lookup = new Dictionary<string, IReadOnlyList<Item>>(StringComparer.Ordinal);
        foreach (var reward in rewards)
        {
            var matchedItems = reward.ItemNames
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Where(itemsByName.ContainsKey)
                .Select(name => itemsByName[name])
                .ToArray();
            if (matchedItems.Length > 0)
            {
                lookup[reward.Key] = matchedItems;
            }
        }

        return lookup;
    }

    private static Dictionary<(string JobKey, string StageKey), IReadOnlyList<Item>> BuildWeaponItemLookupById(
        Lumina.Excel.ExcelSheet<Item> itemSheet,
        IReadOnlyDictionary<(string JobKey, string StageKey), IReadOnlyList<uint>> itemIds)
    {
        var lookup = new Dictionary<(string JobKey, string StageKey), IReadOnlyList<Item>>();
        foreach (var (key, ids) in itemIds)
        {
            var items = ids
                .Where(itemId => itemSheet.TryGetRow(itemId, out _))
                .Select(itemId => itemSheet.GetRow(itemId))
                .Where(item => item.RowId > 0)
                .ToArray();
            if (items.Length > 0)
            {
                lookup[key] = items;
            }
        }

        return lookup;
    }

    private static PhantomWeaponProgressStage? GetHighestSyncedStage(
        string seriesKey,
        PhantomWeaponJob job,
        IReadOnlyList<PhantomWeaponProgressStage> stages,
        IReadOnlyDictionary<(string JobKey, string StageKey), IReadOnlyList<Item>> itemLookup,
        IReadOnlyDictionary<string, List<uint>> syncedItems)
    {
        return stages
            .Where(stage => IsStageOwned(seriesKey, job, stage, itemLookup, syncedItems))
            .LastOrDefault();
    }

    private static bool IsStageOwned(
        string seriesKey,
        PhantomWeaponJob job,
        PhantomWeaponProgressStage stage,
        IReadOnlyDictionary<(string JobKey, string StageKey), IReadOnlyList<Item>> itemLookup,
        IReadOnlyDictionary<string, List<uint>> syncedItems)
    {
        var stageIndex = Array.IndexOf(
            seriesKey switch
            {
                "phantom" => PhantomWeaponGuide.ProgressStages.ToArray(),
                "manderville" => MandervilleWeaponGuide.ProgressStages.ToArray(),
                "elegant" => RelicWeaponGuide.ElegantProgressStages.ToArray(),
                "anima" => RelicWeaponGuide.AnimaProgressStages.ToArray(),
                "eureka" => RelicWeaponGuide.EurekaProgressStages.ToArray(),
                "resistance" => RelicWeaponGuide.ResistanceProgressStages.ToArray(),
                "skysteel" => RelicWeaponGuide.SkysteelProgressStages.ToArray(),
                "splendorous" => RelicWeaponGuide.SplendorousProgressStages.ToArray(),
                "cosmic" => RelicWeaponGuide.CosmicProgressStages.ToArray(),
                _ => Array.Empty<PhantomWeaponProgressStage>(),
            },
            stage);
        if (AchievementWeaponHistory.IsStageOwned(seriesKey, job.Key, stageIndex))
        {
            return true;
        }

        if (!itemLookup.TryGetValue((job.Key, stage.Key), out var items)
            || items.Count == 0
            || !TryGetSyncedItemIds(seriesKey, job, stage, syncedItems, out var itemIds))
        {
            return false;
        }

        return seriesKey.StartsWith("deep-dungeon-", StringComparison.Ordinal) && job.Key == "pld"
            ? items.All(item => itemIds.Contains(item.RowId))
            : items.Any(item => itemIds.Contains(item.RowId));
    }

    private static bool IsStageOwnedByAchievement(string seriesKey, PhantomWeaponJob job, PhantomWeaponProgressStage stage)
    {
        var stages = seriesKey switch
        {
            "phantom" => PhantomWeaponGuide.ProgressStages,
            "manderville" => MandervilleWeaponGuide.ProgressStages,
            "elegant" => RelicWeaponGuide.ElegantProgressStages,
            "anima" => RelicWeaponGuide.AnimaProgressStages,
            "eureka" => RelicWeaponGuide.EurekaProgressStages,
            "resistance" => RelicWeaponGuide.ResistanceProgressStages,
            "skysteel" => RelicWeaponGuide.SkysteelProgressStages,
            "splendorous" => RelicWeaponGuide.SplendorousProgressStages,
            "cosmic" => RelicWeaponGuide.CosmicProgressStages,
            _ => Array.Empty<PhantomWeaponProgressStage>(),
        };
        var stageIndex = Array.IndexOf(stages.ToArray(), stage);
        return stageIndex >= 0 && AchievementWeaponHistory.IsStageOwned(seriesKey, job.Key, stageIndex);
    }

    private void DrawWeaponProgressCell(
        string seriesKey,
        PhantomWeaponJob job,
        PhantomWeaponProgressStage stage,
        IReadOnlyDictionary<(string JobKey, string StageKey), IReadOnlyList<Item>> itemLookup,
        IReadOnlyDictionary<string, List<uint>> syncedItems,
        bool isHighest)
    {
        var cursor = ImGui.GetCursorScreenPos();
        var size = new Vector2(58, 58);
        var items = itemLookup.TryGetValue((job.Key, stage.Key), out var matchedItems) ? matchedItems : Array.Empty<Item>();
        var itemAvailable = items.Count > 0;
        var owned = IsStageOwned(seriesKey, job, stage, itemLookup, syncedItems);
        var achievementOwned = IsStageOwnedByAchievement(seriesKey, job, stage);
        var drawList = ImGui.GetWindowDrawList();
        var bgColor = owned
            ? (isHighest ? ImGui.GetColorU32(new Vector4(0.18f, 0.45f, 0.48f, 0.72f)) : ImGui.GetColorU32(new Vector4(0.18f, 0.24f, 0.30f, 0.58f)))
            : ImGui.GetColorU32(new Vector4(0.08f, 0.08f, 0.10f, 0.50f));
        var borderColor = owned
            ? (isHighest ? ImGui.GetColorU32(new Vector4(0.38f, 0.92f, 0.92f, 1f)) : ImGui.GetColorU32(new Vector4(0.36f, 0.44f, 0.50f, 1f)))
            : ImGui.GetColorU32(new Vector4(0.22f, 0.22f, 0.26f, 1f));

        drawList.AddRectFilled(cursor, cursor + size, bgColor, 5f);
        drawList.AddRect(cursor, cursor + size, borderColor, 5f, ImDrawFlags.None, isHighest ? 2.4f : 1f);
        ImGui.SetCursorScreenPos(cursor + new Vector2(5, 5));

        if (itemAvailable)
        {
            var item = items[0];
            var texture = DalamudApi.TextureProvider.GetFromGameIcon(new GameIconLookup(item.Icon)).GetWrapOrEmpty();
            ImGui.Image(texture.Handle, new Vector2(40, 40), Vector2.Zero, Vector2.One, owned ? Vector4.One : new Vector4(1f, 1f, 1f, 0.22f));
        }
        else
        {
            ImGui.Dummy(new Vector2(40, 40));
        }

        ImGui.SetCursorScreenPos(cursor + new Vector2(7, 42));
        ImGui.TextColored(owned ? new Vector4(0.78f, 0.96f, 0.94f, 1f) : new Vector4(0.45f, 0.45f, 0.50f, 1f), stage.Name);
        if (achievementOwned)
        {
            ImGui.SetCursorScreenPos(cursor + new Vector2(34f, 5f));
            ImGui.TextColored(new Vector4(1f, 0.78f, 0.25f, 1f), "成就");
        }
        ImGui.SetCursorScreenPos(cursor);
        ImGui.InvisibleButton($"weapon-progress-{seriesKey}-{job.Key}-{stage.Key}", size);
        if (ImGui.IsItemHovered())
        {
            var status = achievementOwned ? "成就已解锁，判定为曾经拥有" : owned ? "已持有" : "未持有";
            ImGui.SetTooltip(itemAvailable
                ? $"{job.Name} / {stage.Name}\n{string.Join("\n", items.Select(item => item.Name.ExtractText()))}\n{status}"
                : $"{job.Name} / {stage.Name}\n未能在物品表匹配到武器");
        }
    }

    private void DrawWeaponCollectionTile(
        string seriesKey,
        PhantomWeaponJob job,
        PhantomWeaponProgressStage? highestStage,
        IReadOnlyList<PhantomWeaponProgressStage> stages,
        IReadOnlyDictionary<(string JobKey, string StageKey), IReadOnlyList<Item>> itemLookup,
        IReadOnlyDictionary<string, List<uint>> syncedItems,
        float width)
    {
        var cursor = ImGui.GetCursorScreenPos();
        var showIcon = configuration.ShowWeaponProgressIcons;
        var size = new Vector2(width, showIcon ? 104f : 64f);
        var stageKey = highestStage?.Key ?? string.Empty;
        var ownedItems = highestStage == null
            ? Array.Empty<Item>()
            : GetSyncedStageItems(seriesKey, job, highestStage, itemLookup, syncedItems).ToArray();
        var hasWeapon = ownedItems.Length > 0;
        var drawList = ImGui.GetWindowDrawList();
        var bgTop = hasWeapon ? new Vector4(0.10f, 0.18f, 0.24f, 0.96f) : new Vector4(0.10f, 0.11f, 0.15f, 0.72f);
        var bgBottom = hasWeapon ? new Vector4(0.07f, 0.09f, 0.14f, 0.96f) : new Vector4(0.07f, 0.08f, 0.11f, 0.72f);
        var border = hasWeapon ? GetStageColor(stageKey, 0.88f) : new Vector4(0.25f, 0.27f, 0.34f, 0.9f);

        drawList.AddRectFilledMultiColor(cursor, cursor + size,
            ImGui.GetColorU32(bgTop), ImGui.GetColorU32(bgTop), ImGui.GetColorU32(bgBottom), ImGui.GetColorU32(bgBottom));
        drawList.AddRect(cursor, cursor + size, ImGui.GetColorU32(border), 12f, ImDrawFlags.None, hasWeapon ? 1.8f : 1f);
        if (hasWeapon)
        {
            drawList.AddCircleFilled(cursor + new Vector2(width - 22f, showIcon ? 23f : 18f), showIcon ? 36f : 28f, ImGui.GetColorU32(GetStageColor(stageKey, 0.13f)), 32);
        }

        if (showIcon && hasWeapon)
        {
            ImGui.SetCursorScreenPos(cursor + new Vector2(10f, 10f));
            var texture = DalamudApi.TextureProvider.GetFromGameIcon(new GameIconLookup(ownedItems[0].Icon)).GetWrapOrEmpty();
            ImGui.Image(texture.Handle, new Vector2(40f, 40f));
            if (job.Key == "pld" && ownedItems.Length > 1)
            {
                ImGui.SameLine(0f, -12f);
                var shieldTexture = DalamudApi.TextureProvider.GetFromGameIcon(new GameIconLookup(ownedItems[1].Icon)).GetWrapOrEmpty();
                ImGui.SetCursorPosY(ImGui.GetCursorPosY() + 16f);
                ImGui.Image(shieldTexture.Handle, new Vector2(26f, 26f));
            }
        }

        ImGui.SetCursorScreenPos(cursor + new Vector2(10f, showIcon ? 57f : 31f));
        ImGui.TextUnformatted(job.Name);

        DrawWeaponTileProgress(
            cursor + new Vector2(10f, showIcon ? 88f : 52f),
            width - 20f,
            seriesKey,
            job,
            stageKey,
            stages,
            itemLookup,
            syncedItems);

        ImGui.SetCursorScreenPos(cursor + new Vector2(width - 50f, showIcon ? 8f : 7f));
        DrawStagePill(highestStage?.Name ?? "未持有", stageKey);

        ImGui.SetCursorScreenPos(cursor);
        if (ImGui.InvisibleButton($"weapon-tile-{seriesKey}-{job.Key}", size))
        {
            ImGui.OpenPopup($"weapon-detail-{seriesKey}-{job.Key}");
        }

        if (ImGui.IsItemHovered())
        {
            ImGui.SetTooltip(hasWeapon
                ? $"{job.Name} / {highestStage!.Name}\n{string.Join("\n", ownedItems.Select(item => item.Name.ExtractText()))}\n点击查看全部阶段"
                : $"{job.Name}\n上次同步未找到该系列武器\n点击查看全部阶段");
        }

        DrawWeaponTilePopup(seriesKey, job, stages, itemLookup, syncedItems);
    }

    private void DrawPhantomRewardWeaponTile(
        string seriesKey,
        PhantomRewardWeapon reward,
        IReadOnlyDictionary<string, IReadOnlyList<Item>> rewardLookup,
        IReadOnlyDictionary<string, List<uint>> syncedItems,
        float width)
    {
        var cursor = ImGui.GetCursorScreenPos();
        var showIcon = configuration.ShowWeaponProgressIcons;
        var size = new Vector2(width, showIcon ? 104f : 64f);
        var earned = rewardLookup.TryGetValue(reward.Key, out var lookupItems)
            && lookupItems.Any(item => syncedItems.TryGetValue(GetRewardWeaponProgressKey(seriesKey, reward), out var ids)
                && ids.Contains(item.RowId));
        var ownedItemsForDisplay = rewardLookup.TryGetValue(reward.Key, out var matchedItems)
            && syncedItems.TryGetValue(GetRewardWeaponProgressKey(seriesKey, reward), out var syncedIds)
            ? matchedItems.Where(item => syncedIds.Contains(item.RowId)).ToArray()
            : Array.Empty<Item>();
        Item? displayItem = null;
        if (ownedItemsForDisplay.Length > 0)
        {
            displayItem = ownedItemsForDisplay[0];
        }
        else if (rewardLookup.TryGetValue(reward.Key, out var firstMatch) && firstMatch.Count > 0)
        {
            displayItem = firstMatch[0];
        }
        var drawList = ImGui.GetWindowDrawList();
        var bgTop = earned ? new Vector4(0.10f, 0.22f, 0.26f, 0.96f) : new Vector4(0.10f, 0.11f, 0.15f, 0.72f);
        var bgBottom = earned ? new Vector4(0.07f, 0.12f, 0.16f, 0.96f) : new Vector4(0.07f, 0.08f, 0.11f, 0.72f);
        var border = earned ? new Vector4(0.30f, 0.84f, 0.78f, 0.92f) : new Vector4(0.25f, 0.27f, 0.34f, 0.9f);

        drawList.AddRectFilledMultiColor(cursor, cursor + size,
            ImGui.GetColorU32(bgTop), ImGui.GetColorU32(bgTop), ImGui.GetColorU32(bgBottom), ImGui.GetColorU32(bgBottom));
        drawList.AddRect(cursor, cursor + size, ImGui.GetColorU32(border), 12f, ImDrawFlags.None, earned ? 1.8f : 1f);

        if (showIcon && displayItem.HasValue)
        {
            ImGui.SetCursorScreenPos(cursor + new Vector2(10f, 10f));
            var texture = DalamudApi.TextureProvider.GetFromGameIcon(new GameIconLookup(displayItem.Value.Icon)).GetWrapOrEmpty();
            ImGui.Image(texture.Handle, new Vector2(40f, 40f));
        }

        ImGui.SetCursorScreenPos(cursor + new Vector2(10f, showIcon ? 57f : 31f));
        ImGui.TextUnformatted(displayItem.HasValue ? displayItem.Value.Name.ExtractText() : reward.ItemNames.FirstOrDefault() ?? reward.JobName);
        ImGui.SetCursorScreenPos(cursor + new Vector2(10f, showIcon ? 73f : 47f));
        ImGui.TextColored(new Vector4(0.58f, 0.62f, 0.68f, 1f), reward.JobName);
        ImGui.SetCursorScreenPos(cursor + new Vector2(width - 50f, showIcon ? 8f : 7f));
        DrawStagePill(earned ? reward.BonusLabel : "未持有", earned ? "manderville-complete" : string.Empty);

        ImGui.SetCursorScreenPos(cursor);
        ImGui.InvisibleButton($"reward-tile-{seriesKey}-{reward.Key}", size);

        if (ImGui.IsItemHovered())
        {
            var names = rewardLookup.TryGetValue(reward.Key, out var rewardItems)
                ? string.Join("\n", rewardItems.Select(item => item.Name.ExtractText()))
                : "未能在物品表匹配到武器";
            ImGui.SetTooltip($"{reward.JobName} / {reward.BonusLabel}\n{names}\n{(earned ? "已获得" : "未获得")}");
        }
    }

    private static void DrawWeaponTileProgress(
        Vector2 pos,
        float width,
        string seriesKey,
        PhantomWeaponJob job,
        string stageKey,
        IReadOnlyList<PhantomWeaponProgressStage> stages,
        IReadOnlyDictionary<(string JobKey, string StageKey), IReadOnlyList<Item>> itemLookup,
        IReadOnlyDictionary<string, List<uint>> syncedItems)
    {
        var stageIndex = stages
            .Select((stage, index) => (stage.Key, index))
            .FirstOrDefault(pair => pair.Key == stageKey).index;
        var filled = string.IsNullOrEmpty(stageKey) ? 0 : stageIndex + 1;
        var drawList = ImGui.GetWindowDrawList();
        var gap = 3f;
        var segmentWidth = (width - gap * (stages.Count - 1)) / stages.Count;
        for (var i = 0; i < stages.Count; i++)
        {
            var start = pos + new Vector2(i * (segmentWidth + gap), 0f);
            var end = start + new Vector2(segmentWidth, 6f);
            var isFilled = seriesKey == "ultimate" || seriesKey.StartsWith("deep-dungeon-", StringComparison.Ordinal)
                ? IsStageOwned(seriesKey, job, stages[i], itemLookup, syncedItems)
                : i < filled;
            var color = isFilled
                ? GetStageColor(stages[i].Key, 0.92f)
                : GetStageColor(stages[i].Key, 0.24f);
            drawList.AddRectFilled(start, end, ImGui.GetColorU32(color), 2f);
        }
    }

    private void DrawWeaponTilePopup(
        string seriesKey,
        PhantomWeaponJob job,
        IReadOnlyList<PhantomWeaponProgressStage> stages,
        IReadOnlyDictionary<(string JobKey, string StageKey), IReadOnlyList<Item>> itemLookup,
        IReadOnlyDictionary<string, List<uint>> syncedItems)
    {
        if (!ImGui.BeginPopup($"weapon-detail-{seriesKey}-{job.Key}"))
        {
            return;
        }

        ImGui.TextUnformatted(job.Name);
        ImGui.Separator();
        for (var i = 0; i < stages.Count; i++)
        {
            var stage = stages[i];
            var ownedItems = GetSyncedStageItems(seriesKey, job, stage, itemLookup, syncedItems).ToArray();
            var stageNames = job.StageItemNames[i];
            var hasStage = IsStageOwned(seriesKey, job, stage, itemLookup, syncedItems);
            ImGui.TextColored(hasStage ? GetStageColor(stage.Key, 1f) : new Vector4(0.48f, 0.50f, 0.57f, 1f), stage.Name);
            ImGui.SameLine(64f);
            if (hasStage)
            {
                ImGui.TextUnformatted(string.Join(" + ", ownedItems.Select(item => item.Name.ExtractText())));
            }
            else
            {
                var partialNames = ownedItems.Select(item => $"{item.Name.ExtractText()}（已有）").ToArray();
                var expectedNames = itemLookup.TryGetValue((job.Key, stage.Key), out var expectedItems)
                    ? expectedItems.Select(item => item.Name.ExtractText()).ToArray()
                    : stageNames;
                ImGui.TextColored(
                    new Vector4(0.52f, 0.54f, 0.60f, 1f),
                    partialNames.Length > 0
                        ? $"{string.Join(" + ", partialNames)} + 缺少其余部件"
                        : string.Join(" + ", expectedNames));
            }
        }

        ImGui.EndPopup();
    }

    private static IEnumerable<Item> GetSyncedStageItems(
        string seriesKey,
        PhantomWeaponJob job,
        PhantomWeaponProgressStage stage,
        IReadOnlyDictionary<(string JobKey, string StageKey), IReadOnlyList<Item>> itemLookup,
        IReadOnlyDictionary<string, List<uint>> syncedItems)
    {
        if (!itemLookup.TryGetValue((job.Key, stage.Key), out var items)
            || !TryGetSyncedItemIds(seriesKey, job, stage, syncedItems, out var itemIds))
        {
            return Array.Empty<Item>();
        }

        return items.Where(item => itemIds.Contains(item.RowId));
    }

    private static bool TryGetSyncedItemIds(
        string seriesKey,
        PhantomWeaponJob job,
        PhantomWeaponProgressStage stage,
        IReadOnlyDictionary<string, List<uint>> syncedItems,
        out List<uint> itemIds)
    {
        if (syncedItems.TryGetValue(GetWeaponProgressKey(seriesKey, job, stage), out itemIds!))
        {
            return true;
        }

        return seriesKey == "phantom" && syncedItems.TryGetValue($"{job.Key}:{stage.Key}", out itemIds!);
    }

    private static Vector4 GetStageColor(string stageKey, float alpha)
    {
        var color = stageKey switch
        {
            "secret" => new Vector4(0.30f, 0.84f, 0.78f, alpha),
            "manderville-complete" => new Vector4(0.30f, 0.84f, 0.78f, alpha),
            "manderville-majestic" => new Vector4(0.67f, 0.56f, 0.94f, alpha),
            "manderville-amazing" => new Vector4(0.45f, 0.58f, 0.88f, alpha),
            "manderville-base" => new Vector4(0.72f, 0.72f, 0.78f, alpha),
            "cosmic-stellar" => new Vector4(0.30f, 0.84f, 0.78f, alpha),
            "cosmic-hyperspatial" => new Vector4(0.67f, 0.56f, 0.94f, alpha),
            "cosmic-spacious" => new Vector4(0.45f, 0.58f, 0.88f, alpha),
            "cosmic-base" => new Vector4(0.72f, 0.72f, 0.78f, alpha),
            "eclipse" => new Vector4(0.67f, 0.56f, 0.94f, alpha),
            "darkness" => new Vector4(0.54f, 0.48f, 0.82f, alpha),
            "umbra" => new Vector4(0.45f, 0.58f, 0.88f, alpha),
            "penumbra" => new Vector4(0.72f, 0.72f, 0.78f, alpha),
            _ => GetFallbackStageColor(stageKey, alpha),
        };
        return color;
    }

    private static string GetWeaponProgressKey(string seriesKey, PhantomWeaponJob job, PhantomWeaponProgressStage stage)
        => $"{seriesKey}:{job.Key}:{stage.Key}";

    private static string GetRewardWeaponProgressKey(string seriesKey, PhantomRewardWeapon reward)
        => $"{seriesKey}:reward:{reward.Key}";

    private static void DrawStagePill(string text, string stageKey)
    {
        var color = stageKey switch
        {
            "secret" => new Vector4(0.30f, 0.84f, 0.78f, 1f),
            "manderville-complete" => new Vector4(0.30f, 0.84f, 0.78f, 1f),
            "manderville-majestic" => new Vector4(0.76f, 0.70f, 0.95f, 1f),
            "manderville-amazing" => new Vector4(0.56f, 0.66f, 0.90f, 1f),
            "manderville-base" => new Vector4(0.72f, 0.72f, 0.78f, 1f),
            "cosmic-stellar" => new Vector4(0.30f, 0.84f, 0.78f, 1f),
            "cosmic-hyperspatial" => new Vector4(0.76f, 0.70f, 0.95f, 1f),
            "cosmic-spacious" => new Vector4(0.56f, 0.66f, 0.90f, 1f),
            "cosmic-base" => new Vector4(0.72f, 0.72f, 0.78f, 1f),
            "eclipse" => new Vector4(0.76f, 0.70f, 0.95f, 1f),
            "darkness" => new Vector4(0.70f, 0.58f, 0.90f, 1f),
            "umbra" => new Vector4(0.56f, 0.66f, 0.90f, 1f),
            "penumbra" => new Vector4(0.72f, 0.72f, 0.78f, 1f),
            _ => GetFallbackStageColor(stageKey, 1f),
        };

        ImGui.TextColored(color, text);
    }

    private static Vector4 GetFallbackStageColor(string stageKey, float alpha)
    {
        if (string.IsNullOrWhiteSpace(stageKey))
        {
            return new Vector4(0.48f, 0.48f, 0.52f, alpha);
        }

        var hash = 0;
        foreach (var ch in stageKey)
        {
            hash = unchecked(hash * 31 + ch);
        }

        var palette = new[]
        {
            new Vector3(0.30f, 0.84f, 0.78f),
            new Vector3(0.67f, 0.56f, 0.94f),
            new Vector3(0.45f, 0.58f, 0.88f),
            new Vector3(0.90f, 0.66f, 0.35f),
            new Vector3(0.82f, 0.46f, 0.66f),
            new Vector3(0.48f, 0.74f, 0.44f),
        };
        var color = palette[Math.Abs(hash) % palette.Length];
        return new Vector4(color.X, color.Y, color.Z, alpha);
    }

    private void DrawCollabWorkspace()
    {
        var now = DateTime.Now;
        var yokaiActive = YokaiWatchGuide.IsEventActive(now);
        var ff15Active = FfxvCollabGuide.IsEventActive(now);
        var fallGuysActive = FallGuysCollabGuide.IsEventActive(now);
        var mogMogActive = MogMogCollabGuide.IsEventActive(now);

        var autoHide = configuration.AutoHideExpiredCollabs;
        if (ImGui.Checkbox("自动隐藏已过期联动##auto-hide-expired-collabs", ref autoHide))
        {
            configuration.AutoHideExpiredCollabs = autoHide;
            configuration.Save();
        }

        if (ImGui.IsItemHovered())
        {
            ImGui.SetTooltip("开启后，活动已结束的联动页签将不再显示；全部过期时仍会显示全部页签。");
        }

        var tabs = new List<(string Key, string Label, bool Active)>
        {
            ("yokai", "妖表", yokaiActive),
            ("ff15", "FF15联动", ff15Active),
            ("fallguys", "糖豆人", fallGuysActive),
            ("mogmog", "莫古莫古大收集", mogMogActive),
            ("guardian", "守护天节", GuardianFestivalCollabGuide.IsEventActive(now)),
        };

        if (autoHide)
        {
            var visibleTabs = tabs.Where(tab => tab.Active).ToList();
            if (visibleTabs.Count > 0)
            {
                tabs = visibleTabs;
            }
        }

        var firstFrame = !collabTabInitialized;
        if (firstFrame)
        {
            var stored = configuration.SelectedCollabTabKey;
            if (stored != null && tabs.Any(tab => tab.Key == stored))
            {
                activeCollabTabKey = stored;
            }
            else
            {
                activeCollabTabKey = tabs.FirstOrDefault(tab => tab.Active).Key ?? tabs[0].Key;
            }

            collabTabInitialized = true;
        }
        else if (!tabs.Any(tab => tab.Key == activeCollabTabKey))
        {
            activeCollabTabKey = tabs.FirstOrDefault(tab => tab.Active).Key ?? tabs[0].Key;
        }

        if (!ImGui.BeginTabBar("collab-tabs"))
        {
            return;
        }

        foreach (var tab in tabs)
        {
            var flags = firstFrame && activeCollabTabKey == tab.Key ? ImGuiTabItemFlags.SetSelected : ImGuiTabItemFlags.None;
            if (ImGui.BeginTabItem($"{tab.Label}##collab-tab-{tab.Key}", flags))
            {
                SetActiveCollabTab(tab.Key);
                switch (tab.Key)
                {
                    case "yokai":
                        DrawCollabEventBanner(YokaiWatchGuide.EventTimeText, yokaiActive);
                        DrawYokaiCollabContent();
                        break;
                    case "ff15":
                        DrawCollabEventBanner(FfxvCollabGuide.EventTimeText, ff15Active);
                        DrawFfxvCollabContent();
                        break;
                    case "fallguys":
                        DrawCollabEventBanner(FallGuysCollabGuide.EventTimeText, fallGuysActive);
                        DrawFallGuysCollabContent();
                        break;
                    case "mogmog":
                        DrawCollabEventBanner(MogMogCollabGuide.EventTimeText, mogMogActive);
                        DrawMogMogCollabContent();
                        break;
                    case "guardian":
                        DrawCollabEventBanner(GuardianFestivalCollabGuide.EventTimeText, GuardianFestivalCollabGuide.IsEventActive(now));
                        DrawGuardianFestivalCollabContent();
                        break;
                }

                ImGui.EndTabItem();
            }
        }

        ImGui.EndTabBar();
    }

    private void SetActiveCollabTab(string key)
    {
        if (activeCollabTabKey == key)
        {
            return;
        }

        activeCollabTabKey = key;
        configuration.SelectedCollabTabKey = key;
        configuration.Save();
    }

    private static void DrawCollabEventBanner(string eventTimeText, bool active)
    {
        var color = active ? new Vector4(0.45f, 0.95f, 0.55f, 1f) : new Vector4(1f, 0.72f, 0.28f, 1f);
        ImGui.TextColored(color, $"活动时间：{eventTimeText}　{(active ? "进行中" : "未开放")}");
    }

    private void DrawGuardianFestivalCollabContent()
    {
        DrawIdBasedCollabContent(
            idPrefix: "guardian",
            label: "守护天节",
            rewards: GuardianFestivalCollabGuide.Rewards,
            npcs: GuardianFestivalCollabGuide.Npcs,
            achievements: GuardianFestivalCollabGuide.Achievements,
            categories:
            [
                GuardianFestivalCollabGuide.FashionCategory,
                GuardianFestivalCollabGuide.FurnitureCategory,
                GuardianFestivalCollabGuide.MiscCategory,
            ],
            summaryCategories: [GuardianFestivalCollabGuide.FashionCategory],
            wikiUrl: GuardianFestivalCollabGuide.WikiUrl,
            wikiButtonLabel: "打开守护天节Wiki",
            introTitle: "参与方式：",
            introLines:
            [
                "活动期间前往米·凯特露天剧场找「南瓜头女人」接取任务「守护天节与奇妙的人偶们」（全职业 15 级）。",
                "完成任务可获得狰狞熊头套与狰狞熊服；往期道具可在季节商铺「守护天节的店员」处用金币兑换。",
            ],
            getResults: () => guardianFestivalResults,
            setResults: value => guardianFestivalResults = value,
            ownedKeys: configuration.GuardianFestivalOwnedRewardKeysByCharacter,
            syncTimes: configuration.GuardianFestivalSyncTimesByCharacter,
            getHide: () => configuration.HideOwnedGuardianFestivalRewards,
            setHide: value => configuration.HideOwnedGuardianFestivalRewards = value,
            syncTooltip: "扫描当前角色已加载的背包、关键道具、装备栏和完整兵装库，统计守护天节奖励。已同步结果按角色 ContentId 保存。");
    }

    private void DrawCollabNpcButtons(IReadOnlyList<CollabNpc> npcs, string idPrefix)
    {
        for (var index = 0; index < npcs.Count; index++)
        {
            var npc = npcs[index];
            if (ImGui.Button($"{npc.Name}（{npc.Zone}）导航##{idPrefix}-nav-{npc.Key}"))
            {
                vnav.NavigateToMapCoordinate(npc.Zone, npc.X, npc.Y);
            }

            if (ImGui.IsItemHovered())
            {
                ImGui.SetTooltip($"{npc.Purpose}\n{npc.Zone} X:{npc.X} Y:{npc.Y}");
            }

            if (index < npcs.Count - 1)
            {
                ImGui.SameLine();
            }
        }
    }

    private void DrawYokaiCollabContent()
    {
        ImGui.Spacing();
        ImGui.TextColored(new Vector4(0.58f, 0.86f, 0.90f, 1f), "一句话攻略：");
        ImGui.TextWrapped("找 NPC 开启活动后，带上妖怪手表，先去刷 FATE，拿奖励兑换宠物；");
        ImGui.TextWrapped("带着宠物后才会掉落兑换武器的材料（不是必出），最后用武器材料兑换对应武器。");
        ImGui.TextColored(new Vector4(1f, 0.35f, 0.30f, 1f), "注意：不同宠物掉落的材料不一样。");

        DrawCollabNpcButtons(YokaiWatchGuide.Npcs, "yokai");
        if (ImGui.Button("打开妖表 Wiki##open-yokai-wiki"))
        {
            OpenUrl(YokaiWatchGuide.WikiUrl);
        }

        ImGui.Spacing();
        var characterKey = GetCurrentCharacterKey();
        if (string.IsNullOrWhiteSpace(characterKey))
        {
            ImGui.TextColored(new Vector4(1f, 0.72f, 0.28f, 1f), "未登录角色，无法同步。");
            return;
        }

        if (ImGui.Button("同步当前角色##sync-yokai-progress"))
        {
            yokaiResults = yokaiProgress.ScanCurrentCharacter();
            configuration.YokaiOwnedRewardKeysByCharacter[characterKey] = yokaiResults
                .Where(reward => reward.Owned)
                .Select(reward => reward.Key)
                .ToList();
            configuration.YokaiSyncTimesByCharacter[characterKey] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            configuration.Save();

            if (configuration.DebugLogSyncedItemLocations)
            {
                LogSyncedYokaiItemLocations(yokaiResults, configuration.DebugLogMissingItemLocations);
            }
        }

        if (ImGui.IsItemHovered())
        {
            ImGui.SetTooltip("扫描当前角色已加载的背包、关键道具、装备栏和完整兵装库，统计妖怪手表联动奖励。已同步结果按角色 ContentId 保存。");
        }

        var glamourStatus = yokaiProgress.GetGlamourDresserStatus();
        ImGui.TextDisabled($"投影台缓存：{(glamourStatus.IsCached ? "已加载" : "未加载")}，物品数：{glamourStatus.CachedItemCount}");
        if (glamourStatus.SearchGlamourDresserCount > 0)
        {
            ImGui.TextDisabled($"最近检索投影台命中：{glamourStatus.SearchGlamourDresserCount}，名称：{glamourStatus.SearchItemName}");
        }

        if (yokaiResults.Count == 0 && configuration.YokaiOwnedRewardKeysByCharacter.TryGetValue(characterKey, out var storedKeys))
        {
            yokaiResults = YokaiWatchGuide.Rewards
                .Select(reward => new YokaiRewardProgress(reward.Key, reward.Name, reward.Category, Array.Empty<uint>(), storedKeys.Contains(reward.Key)))
                .ToArray();
        }

        var syncTime = configuration.YokaiSyncTimesByCharacter.TryGetValue(characterKey, out var time) ? time : "未同步";
        ImGui.TextDisabled($"上次同步：{syncTime}");

        var hideOwned = configuration.HideOwnedYokaiRewards;
        if (ImGui.Checkbox("隐藏已获得##hide-owned-yokai", ref hideOwned))
        {
            configuration.HideOwnedYokaiRewards = hideOwned;
            configuration.Save();
        }

        ImGui.Spacing();
        var totalOwned = yokaiResults.Count(reward => reward.Owned);
        if (ImGui.BeginTable("yokai-summary", 4, ImGuiTableFlags.SizingStretchSame | ImGuiTableFlags.PadOuterX))
        {
            DrawSummaryCard("奖励总数", $"{totalOwned}/{yokaiResults.Count}", "妖表联动全部奖励");
            DrawCollabSummaryCard(yokaiResults, YokaiWatchGuide.WatchCategory);
            DrawCollabSummaryCard(yokaiResults, YokaiWatchGuide.MinionCategory);
            DrawCollabSummaryCard(yokaiResults, YokaiWatchGuide.WeaponCategory);
            ImGui.EndTable();
        }

        ImGui.Spacing();
        DrawCollabCategoryGrid(yokaiResults, YokaiWatchGuide.WatchCategory, configuration.HideOwnedYokaiRewards, "yokai", DrawYokaiRewardTile);
        DrawCollabCategoryGrid(yokaiResults, YokaiWatchGuide.MountCategory, configuration.HideOwnedYokaiRewards, "yokai", DrawYokaiRewardTile);
        DrawCollabCategoryGrid(yokaiResults, YokaiWatchGuide.PortraitCategory, configuration.HideOwnedYokaiRewards, "yokai", DrawYokaiRewardTile);
        DrawCollabCategoryGrid(yokaiResults, YokaiWatchGuide.MinionCategory, configuration.HideOwnedYokaiRewards, "yokai", DrawYokaiRewardTile);
        DrawCollabCategoryGrid(yokaiResults, YokaiWatchGuide.WeaponCategory, configuration.HideOwnedYokaiRewards, "yokai", DrawYokaiRewardTile);
    }

    private void DrawFfxvCollabContent()
    {
        DrawIdBasedCollabContent(
            idPrefix: "ff15",
            label: "FF15联动",
            rewards: FfxvCollabGuide.Rewards,
            npcs: FfxvCollabGuide.Npcs,
            achievements: FfxvCollabGuide.Achievements,
            categories:
            [
                FfxvCollabGuide.FashionCategory,
                FfxvCollabGuide.MountCategory,
                FfxvCollabGuide.HairstyleCategory,
                FfxvCollabGuide.TripleTriadCategory,
                FfxvCollabGuide.OrchestrionCategory,
            ],
            summaryCategories: [FfxvCollabGuide.FashionCategory, FfxvCollabGuide.MountCategory, FfxvCollabGuide.OrchestrionCategory],
            wikiUrl: FfxvCollabGuide.WikiUrl,
            wikiButtonLabel: "打开FF15联动Wiki",
            introTitle: "任务流程：",
            introLines:
            [
                "前置：战斗精英/魔法导师 50级 + 主线「超越幻想，究极神兵」。任务线：黑衣青年 → 暗夜来访者 → 风之使者。",
                "打危命任务「机械士兵」掉落「未知的魔导部件」，找调查员换乐谱；坐骑/发型/幻卡在金碟找销售员用金碟币兑换。",
            ],
            getResults: () => ffxvResults,
            setResults: value => ffxvResults = value,
            ownedKeys: configuration.FfxvOwnedRewardKeysByCharacter,
            syncTimes: configuration.FfxvSyncTimesByCharacter,
            getHide: () => configuration.HideOwnedFfxvRewards,
            setHide: value => configuration.HideOwnedFfxvRewards = value,
            syncTooltip: "扫描当前角色已加载的背包、关键道具、装备栏和完整兵装库，统计FF15联动奖励。已同步结果按角色 ContentId 保存。");
    }

    private void DrawFallGuysCollabContent()
    {
        DrawIdBasedCollabContent(
            idPrefix: "fallguys",
            label: "糖豆人",
            rewards: FallGuysCollabGuide.Rewards,
            npcs: FallGuysCollabGuide.Npcs,
            achievements: FallGuysCollabGuide.Achievements,
            categories:
            [
                FallGuysCollabGuide.FashionCategory,
                FallGuysCollabGuide.CrownCategory,
                FallGuysCollabGuide.MinionCategory,
                FallGuysCollabGuide.OrchestrionCategory,
                FallGuysCollabGuide.EmoteCategory,
                FallGuysCollabGuide.PortraitCategory,
                FallGuysCollabGuide.MiscCategory,
            ],
            summaryCategories: [FallGuysCollabGuide.FashionCategory, FallGuysCollabGuide.MinionCategory, FallGuysCollabGuide.PortraitCategory],
            wikiUrl: FallGuysCollabGuide.WikiUrl,
            wikiButtonLabel: "打开糖豆人Wiki",
            introTitle: "参与方式：",
            introLines:
            [
                "所有职业 15级，先完成前置任务「前往游乐场」，再找莱维娜接「抓紧胜利的王冠！」。",
                "与节目登记员对话报名参加金碟巨豆中心，比赛获得「金碟声誉」和「金碟币」，用金碟声誉在金碟声誉兑换员处兑换奖励。",
            ],
            getResults: () => fallGuysResults,
            setResults: value => fallGuysResults = value,
            ownedKeys: configuration.FallGuysOwnedRewardKeysByCharacter,
            syncTimes: configuration.FallGuysSyncTimesByCharacter,
            getHide: () => configuration.HideOwnedFallGuysRewards,
            setHide: value => configuration.HideOwnedFallGuysRewards = value,
            syncTooltip: "扫描当前角色已加载的背包、关键道具、装备栏和完整兵装库，统计糖豆人联动奖励。已同步结果按角色 ContentId 保存。");
    }

    private void DrawMogMogCollabContent()
    {
        DrawIdBasedCollabContent(
            idPrefix: "mogmog",
            label: "莫古莫古大收集",
            rewards: MogMogCollabGuide.Rewards,
            npcs: MogMogCollabGuide.Npcs,
            achievements: MogMogCollabGuide.Achievements,
            categories:
            [
                MogMogCollabGuide.MountCategory,
                MogMogCollabGuide.FashionCategory,
                MogMogCollabGuide.BodyCategory,
                MogMogCollabGuide.HeadCategory,
                MogMogCollabGuide.OrchestrionCategory,
                MogMogCollabGuide.TripleTriadCategory,
                MogMogCollabGuide.MinionCategory,
                MogMogCollabGuide.MiscCategory,
                MogMogCollabGuide.OtherCategory,
            ],
            summaryCategories: [MogMogCollabGuide.MountCategory, MogMogCollabGuide.FashionCategory, MogMogCollabGuide.OrchestrionCategory],
            separatorBeforeCategories: [MogMogCollabGuide.BodyCategory],
            wikiUrl: MogMogCollabGuide.WikiUrl,
            wikiButtonLabel: "打开莫古莫古大收集Wiki",
            introTitle: "参与方式（天文的行路 第1阶段）：",
            introLines:
            [
                "与三个主城的「旅行莫古力」对话获得「莫古莫古指南书」，按指南书列出的目标副本游玩获取「稀少神典石：天文1章」。",
                "把稀少神典石交给旅行莫古力兑换奖励；兑换坐骑「呜噜怪角笛」需要「呜噜怪角笛的交换票据」。",
            ],
            getResults: () => mogMogResults,
            setResults: value => mogMogResults = value,
            ownedKeys: configuration.MogMogOwnedRewardKeysByCharacter,
            syncTimes: configuration.MogMogSyncTimesByCharacter,
            getHide: () => configuration.HideOwnedMogMogRewards,
            setHide: value => configuration.HideOwnedMogMogRewards = value,
            syncTooltip: "扫描当前角色已加载的背包、关键道具、装备栏和完整兵装库，统计莫古莫古大收集奖励。已同步结果按角色 ContentId 保存。");

        DrawMogMogGuideBook();
        DrawMogMogRareExchange();
    }

    private static void DrawMogMogGuideBook()
    {
        if (!ImGui.CollapsingHeader("莫古莫古指南书内容##mogmog-guidebook"))
        {
            return;
        }

        foreach (var phase in MogMogCollabGuide.GuidePhases)
        {
            if (!ImGui.CollapsingHeader($"{phase.Title}　{phase.TimeText}##mogmog-guide-{phase.Title}"))
            {
                continue;
            }

            foreach (var line in phase.Lines)
            {
                if (line.StartsWith("  ", StringComparison.Ordinal))
                {
                    ImGui.Indent();
                    ImGui.TextWrapped(line.Trim());
                    ImGui.Unindent();
                }
                else
                {
                    ImGui.TextColored(new Vector4(0.58f, 0.86f, 0.90f, 1f), line);
                }
            }

            ImGui.Spacing();
        }
    }

    private void DrawMogMogRareExchange()
    {
        if (!ImGui.CollapsingHeader("稀有兑换内容一览（5.x / 6.x / 7.x）##mogmog-rare"))
        {
            return;
        }

        ImGui.TextWrapped("以下为往期莫古莫古大收集的稀有兑换物品，按版本分组，逐项判定是否已持有。活动期间兑换入口在旅行莫古力处。");

        var showCn = configuration.MogMogRareShowCn;
        if (ImGui.Checkbox("国服##mogmog-rare-cn", ref showCn))
        {
            configuration.MogMogRareShowCn = showCn;
            configuration.Save();
        }

        ImGui.SameLine();
        var showGlobal = configuration.MogMogRareShowGlobal;
        if (ImGui.Checkbox("国际服##mogmog-rare-global", ref showGlobal))
        {
            configuration.MogMogRareShowGlobal = showGlobal;
            configuration.Save();
        }

        var regionMask = (showCn ? MogMogRegion.Cn : MogMogRegion.None) | (showGlobal ? MogMogRegion.Global : MogMogRegion.None);

        ImGui.SameLine();
        if (ImGui.Button("刷新稀有物品持有##refresh-mogmog-rare"))
        {
            mogMogRareResults = yokaiProgress.ScanRareItemsByIds(MogMogCollabGuide.RareItems);
        }

        if (mogMogRareResults.Count == 0)
        {
            mogMogRareResults = yokaiProgress.ScanRareItemsByIds(MogMogCollabGuide.RareItems);
        }

        ImGui.Spacing();
        foreach (var group in MogMogCollabGuide.RareGroups)
        {
            var groupResults = mogMogRareResults
                .Where(reward => reward.Category == group
                    && MogMogCollabGuide.RareItems.Any(item => item.Key == reward.Key && (item.Region & regionMask) != 0))
                .ToArray();
            if (groupResults.Length == 0)
            {
                continue;
            }

            var owned = groupResults.Count(reward => reward.Owned);
            if (!ImGui.CollapsingHeader($"{group}　{owned}/{groupResults.Length}##mogmog-rare-{group}"))
            {
                continue;
            }

            if (ImGui.BeginTable($"mogmog-rare-grid-{group}", 4, ImGuiTableFlags.SizingFixedFit | ImGuiTableFlags.PadOuterX))
            {
                foreach (var reward in groupResults)
                {
                    ImGui.TableNextColumn();
                    DrawMogMogRareTile(reward);
                }

                ImGui.EndTable();
            }

            ImGui.Spacing();
        }
    }

    private void DrawMogMogRareTile(YokaiRewardProgress reward)
    {
        var owned = reward.Owned;
        var cursor = ImGui.GetCursorScreenPos();
        var size = new Vector2(150f, 88f);
        var bg = owned ? new Vector4(0.10f, 0.22f, 0.24f, 0.96f) : new Vector4(0.10f, 0.11f, 0.15f, 0.72f);
        var border = owned ? new Vector4(0.30f, 0.84f, 0.78f, 0.92f) : new Vector4(0.25f, 0.27f, 0.34f, 0.9f);
        var drawList = ImGui.GetWindowDrawList();
        drawList.AddRectFilled(cursor, cursor + size, ImGui.GetColorU32(bg), 8f);
        drawList.AddRect(cursor, cursor + size, ImGui.GetColorU32(border), 8f, ImDrawFlags.None, owned ? 1.8f : 1f);
        ImGui.SetCursorScreenPos(cursor + new Vector2(9f, 9f));
        ImGui.TextColored(owned ? new Vector4(0.78f, 0.96f, 0.94f, 1f) : new Vector4(0.78f, 0.80f, 0.84f, 1f), reward.Name);
        ImGui.SetCursorScreenPos(cursor + new Vector2(9f, 38f));
        ImGui.TextDisabled(reward.Category);
        ImGui.SetCursorScreenPos(cursor + new Vector2(9f, 55f));
        ImGui.TextDisabled(owned ? "已获得" : "未获得");
        ImGui.SetCursorScreenPos(cursor);
        ImGui.InvisibleButton($"mogmog-rare-{reward.Key}", size);
        if (ImGui.IsItemHovered())
        {
            var definition = MogMogCollabGuide.RareItems.FirstOrDefault(item => item.Key == reward.Key);
            var tooltip = $"{reward.Name}\n{(owned ? "已获得" : "未获得")}\n右键打开 Wiki";
            if (definition != null && !string.IsNullOrWhiteSpace(definition.Note))
            {
                tooltip += $"\n{definition.Note}";
            }

            if (definition != null)
            {
                tooltip += $"\n地区：{(definition.Region == MogMogRegion.Both ? "国服/国际服" : definition.Region == MogMogRegion.Cn ? "国服" : "国际服")}";
            }

            ImGui.SetTooltip(tooltip);
            if (ImGui.IsMouseReleased(ImGuiMouseButton.Right))
            {
                OpenItemWiki(reward.Name);
            }
        }
    }

    private void DrawIdBasedCollabContent(
        string idPrefix,
        string label,
        IReadOnlyList<CollabRewardDefinition> rewards,
        IReadOnlyList<CollabNpc> npcs,
        IReadOnlyList<CollabAchievementDefinition> achievements,
        string[] categories,
        string[] summaryCategories,
        string wikiUrl,
        string wikiButtonLabel,
        string introTitle,
        string[] introLines,
        Func<IReadOnlyList<YokaiRewardProgress>> getResults,
        Action<IReadOnlyList<YokaiRewardProgress>> setResults,
        Dictionary<string, List<string>> ownedKeys,
        Dictionary<string, string> syncTimes,
        Func<bool> getHide,
        Action<bool> setHide,
        string syncTooltip,
        string[]? separatorBeforeCategories = null)
    {
        ImGui.Spacing();
        ImGui.TextColored(new Vector4(0.58f, 0.86f, 0.90f, 1f), introTitle);
        foreach (var line in introLines)
        {
            ImGui.TextWrapped(line);
        }

        DrawCollabNpcButtons(npcs, idPrefix);
        if (ImGui.Button($"{wikiButtonLabel}##open-{idPrefix}-wiki"))
        {
            OpenUrl(wikiUrl);
        }

        ImGui.Spacing();
        var characterKey = GetCurrentCharacterKey();
        if (string.IsNullOrWhiteSpace(characterKey))
        {
            ImGui.TextColored(new Vector4(1f, 0.72f, 0.28f, 1f), "未登录角色，无法同步。");
            return;
        }

        var results = getResults();
        if (ImGui.Button($"同步当前角色##sync-{idPrefix}-progress"))
        {
            results = yokaiProgress.ScanRewardsByIds(rewards);
            setResults(results);
            ownedKeys[characterKey] = results
                .Where(reward => reward.Owned)
                .Select(reward => reward.Key)
                .ToList();
            syncTimes[characterKey] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            configuration.Save();

            if (configuration.DebugLogSyncedItemLocations)
            {
                LogSyncedYokaiItemLocations(results, configuration.DebugLogMissingItemLocations, label);
            }
        }

        if (ImGui.IsItemHovered())
        {
            ImGui.SetTooltip(syncTooltip);
        }

        if (results.Count == 0 && ownedKeys.TryGetValue(characterKey, out var storedKeys))
        {
            results = rewards
                .Select(reward => new YokaiRewardProgress(reward.Key, reward.Name, reward.Category, Array.Empty<uint>(), storedKeys.Contains(reward.Key)))
                .ToArray();
            setResults(results);
        }

        var syncTime = syncTimes.TryGetValue(characterKey, out var time) ? time : "未同步";
        ImGui.TextDisabled($"上次同步：{syncTime}");

        var hideOwned = getHide();
        if (ImGui.Checkbox($"隐藏已获得##hide-owned-{idPrefix}", ref hideOwned))
        {
            setHide(hideOwned);
            configuration.Save();
        }

        ImGui.Spacing();
        var totalOwned = results.Count(reward => reward.Owned);
        if (ImGui.BeginTable($"{idPrefix}-summary", 4, ImGuiTableFlags.SizingStretchSame | ImGuiTableFlags.PadOuterX))
        {
            DrawSummaryCard("奖励总数", $"{totalOwned}/{results.Count}", $"{label}全部奖励");
            foreach (var category in summaryCategories)
            {
                DrawCollabSummaryCard(results, category);
            }

            ImGui.EndTable();
        }

        ImGui.Spacing();
        DrawCollabAchievements(achievements, idPrefix);
        foreach (var category in categories)
        {
            if (separatorBeforeCategories != null && separatorBeforeCategories.Contains(category))
            {
                ImGui.Spacing();
                ImGui.Separator();
                ImGui.Spacing();
            }

            DrawCollabCategoryGrid(results, category, getHide(), idPrefix, DrawFfxvRewardTile);
        }
    }

    private static void ExportZodiacLeveNpcIds()
    {
        try
        {
            var leveSheet = DalamudApi.DataManager.GetExcelSheet<Lumina.Excel.Sheets.Leve>();
            var lines = new List<string>
            {
                "# Book|LeveName|Zone|Leve.RowId|NPC|NpcZone|MapX|MapY",
            };
            var matched = 0;
            var missing = 0;

            foreach (var book in ZodiacGuide.AnimusBooks)
            {
                foreach (var leve in book.Leves)
                {
                    var row = leveSheet.FirstOrDefault(candidate =>
                        candidate.RowId != 0
                        && candidate.Name.ExtractText().Equals(leve.Name, StringComparison.Ordinal));
                    if (row.RowId == 0)
                    {
                        missing++;
                        lines.Add($"{book.Name}|{leve.Name}|{leve.Zone}|MISSING|||");
                        continue;
                    }

                    matched++;
                    var npcName = string.Empty;
                    var npcZone = string.Empty;
                    var mapX = 0f;
                    var mapY = 0f;
                    var levemeteId = row.LevelLevemete.RowId;
                    if (levemeteId != 0
                        && DalamudApi.DataManager.GetExcelSheet<Lumina.Excel.Sheets.Level>().TryGetRow(levemeteId, out var level))
                    {
                        var npcId = level.Object.RowId;
                        if (npcId != 0
                            && DalamudApi.DataManager.GetExcelSheet<Lumina.Excel.Sheets.ENpcResident>().TryGetRow(npcId, out var npc))
                        {
                            npcName = npc.Singular.ExtractText();
                        }

                        npcZone = level.Territory.ValueNullable?.PlaceName.ValueNullable?.Name.ExtractText() ?? string.Empty;
                        var map = level.Map.ValueNullable;
                        if (map.HasValue && map.Value.SizeFactor > 0)
                        {
                            var scale = map.Value.SizeFactor;
                            var offsetX = map.Value.OffsetX;
                            var offsetY = map.Value.OffsetY;
                            mapX = (level.X + offsetX) / scale + 1f;
                            mapY = (level.Z + offsetY) / scale + 1f;
                        }
                    }

                    lines.Add($"{book.Name}|{leve.Name}|{leve.Zone}|{row.RowId}|{npcName}|{npcZone}|{mapX:0.0}|{mapY:0.0}");
                }
            }

            var output = string.Join(Environment.NewLine, lines);
            var path = Path.Combine(DalamudApi.PluginInterface.GetPluginConfigDirectory(), "zodiac-leve-npcs.txt");
            File.WriteAllText(path, output);
            ImGui.SetClipboardText(output);
            PrintChat($"已导出古武理符 NPC：目标 {matched + missing}，匹配 {matched}，未匹配 {missing}。结果已复制，文件：{path}");
        }
        catch (Exception ex)
        {
            DalamudApi.Log.Error(ex, "Failed to export zodiac leve NPCs.");
            PrintChat($"导出古武理符 NPC 失败：{ex.Message}");
        }
    }

    private void DrawCollabAchievements(IReadOnlyList<CollabAchievementDefinition> achievements, string idPrefix)
    {
        var visible = achievements.ToArray();
        if (visible.Length == 0)
        {
            return;
        }

        var completed = visible.Count(achievement => YokaiProgressService.IsCollabAchievementUnlocked(achievement.AchievementId));
        ImGui.TextColored(new Vector4(0.58f, 0.86f, 0.90f, 1f), $"成就  {completed}/{visible.Length}");
        if (ImGui.BeginTable($"{idPrefix}-achievement-grid", 4, ImGuiTableFlags.SizingFixedFit | ImGuiTableFlags.PadOuterX))
        {
            foreach (var achievement in visible)
            {
                ImGui.TableNextColumn();
                DrawCollabAchievementTile(achievement, idPrefix);
            }

            ImGui.EndTable();
        }

        ImGui.Spacing();
    }

    private void DrawCollabAchievementTile(CollabAchievementDefinition achievement, string idPrefix)
    {
        var owned = YokaiProgressService.IsCollabAchievementUnlocked(achievement.AchievementId);
        var cursor = ImGui.GetCursorScreenPos();
        var size = new Vector2(150f, 88f);
        var bg = owned ? new Vector4(0.10f, 0.22f, 0.24f, 0.96f) : new Vector4(0.10f, 0.11f, 0.15f, 0.72f);
        var border = owned ? new Vector4(0.30f, 0.84f, 0.78f, 0.92f) : new Vector4(0.25f, 0.27f, 0.34f, 0.9f);
        var drawList = ImGui.GetWindowDrawList();
        drawList.AddRectFilled(cursor, cursor + size, ImGui.GetColorU32(bg), 8f);
        drawList.AddRect(cursor, cursor + size, ImGui.GetColorU32(border), 8f, ImDrawFlags.None, owned ? 1.8f : 1f);
        ImGui.SetCursorScreenPos(cursor + new Vector2(9f, 9f));
        ImGui.TextColored(owned ? new Vector4(0.78f, 0.96f, 0.94f, 1f) : new Vector4(0.78f, 0.80f, 0.84f, 1f), achievement.Name);
        ImGui.SetCursorScreenPos(cursor + new Vector2(9f, 38f));
        ImGui.TextDisabled("成就");
        ImGui.SetCursorScreenPos(cursor + new Vector2(9f, 55f));
        ImGui.TextDisabled(owned ? "已解锁" : "未解锁");
        ImGui.SetCursorScreenPos(cursor);
        ImGui.InvisibleButton($"{idPrefix}-achievement-{achievement.Key}", size);
        if (ImGui.IsItemHovered())
        {
            var tooltip = $"{achievement.Name}\n{(owned ? "已解锁" : "未解锁")}";
            if (!string.IsNullOrWhiteSpace(achievement.Note))
            {
                tooltip += $"\n{achievement.Note}";
            }

            if (achievement.AchievementId > 0)
            {
                tooltip += $"\n成就ID：{achievement.AchievementId}";
            }

            ImGui.SetTooltip(tooltip);
        }
    }

    private void DrawItemFinderHitSearch()
    {
        ImGui.Separator();
        ImGui.TextColored(new Vector4(0.58f, 0.86f, 0.90f, 1f), "ItemFinder 命中查询（先跑 /道具检索 再查）");
        ImGui.SetNextItemWidth(240f);
        ImGui.InputText("##itemfinder-hit-search", ref itemFinderDebugSearch, 64);
        if (ImGui.IsItemHovered())
        {
            ImGui.SetTooltip("输入物品名或物品ID，检查该物品是否被游戏 ItemFinder 命中（RequestItemIds / Result 计数）。");
        }

        ImGui.SameLine();
        if (ImGui.Button("查询##itemfinder-hit"))
        {
            DebugItemFinderHit(itemFinderDebugSearch);
        }
    }

    private static unsafe void DebugItemFinderHit(string keyword)
    {
        if (string.IsNullOrWhiteSpace(keyword))
        {
            PrintChat("DEBUG ItemFinder：请输入物品名或物品ID。");
            return;
        }

        var finder = ItemFinderModule.Instance();
        if (finder == null)
        {
            PrintChat("DEBUG ItemFinder：ItemFinderModule 为 null。");
            return;
        }

        var candidates = new List<Item>();
        if (uint.TryParse(keyword, out var directId))
        {
            if (DalamudApi.DataManager.GetExcelSheet<Item>().TryGetRow(directId, out var directRow))
            {
                candidates.Add(directRow);
            }
        }
        else
        {
            candidates.AddRange(DalamudApi.DataManager.GetExcelSheet<Item>()
                .Where(item => item.RowId > 0 && item.Name.ExtractText().Contains(keyword, StringComparison.Ordinal))
                .Take(10));
        }

        if (candidates.Count == 0)
        {
            PrintChat($"DEBUG ItemFinder：未找到名称包含“{keyword}”的物品。");
            return;
        }

        var resultNull = finder->Result == null;
        var requestRaw = new List<uint>();
        foreach (var id in finder->RequestItemIds)
        {
            requestRaw.Add(id);
        }

        var itemSheet = DalamudApi.DataManager.GetExcelSheet<Item>();
        var requestDescribed = requestRaw
            .Where(id => id > 0)
            .Select(id =>
            {
                var normalized = NormalizeItemId(id);
                var name = itemSheet.TryGetRow(normalized, out var r) ? r.Name.ExtractText() : "?";
                return $"{id}{(id != normalized ? $"(低{normalized})" : string.Empty)}:{name}";
            });
        PrintChat($"DEBUG ItemFinder：Result={(resultNull ? "null" : "有")}，RequestItemIds 原始=[{string.Join(" | ", requestDescribed)}]。");

        if (!resultNull)
        {
            PrintChat($"DEBUG ItemFinder：Result.ItemName=“{finder->Result->ItemName.ToString().Trim()}”。");
        }

        foreach (var item in candidates)
        {
            var id = NormalizeItemId(item.RowId);
            var inRequest = requestRaw.Any(rawId => NormalizeItemId(rawId) == id);
            var locations = GetItemStorageLocations(item);
            var locText = locations.Count > 0 ? string.Join("、", locations) : "未找到";
            PrintChat($"DEBUG ItemFinder：{item.Name.ExtractText()}（{item.RowId}）→ Request命中={inRequest}，位置={locText}。");
        }

        if (!resultNull)
        {
            var result = finder->Result;
            PrintChat($"DEBUG ItemFinder：Result 计数 背包1-4={result->InventoryPage1Count},{result->InventoryPage2Count},{result->InventoryPage3Count},{result->InventoryPage4Count} 兵装={result->ArmouryChestCount} 装备槽={result->EquipmentSlot} 鞍囊={result->SaddleBagPage1Count},{result->SaddleBagPage2Count} 收藏柜={result->ArmoireCount} 投影台={result->GlamourDresserCount} 雇员={result->RetainerCount}。");
        }
    }

    private void DrawCollabDebugSearch()
    {
        ImGui.Separator();
        ImGui.TextColored(new Vector4(0.58f, 0.86f, 0.90f, 1f), "物品 / 坐骑 / 宠物 / 成就 等 ID 查询");
        ImGui.SetNextItemWidth(240f);
        ImGui.InputText("##collab-debug-search", ref collabDebugSearch, 64);
        if (ImGui.IsItemHovered())
        {
            ImGui.SetTooltip("输入名称（全部或部分），按物品 UI 分类与成就查询 ID，结果按类型分组。");
        }

        ImGui.SameLine();
        if (ImGui.Button("查询##collab-debug"))
        {
            collabDebugResults = SearchCollabDebug(collabDebugSearch);
        }

        foreach (var group in collabDebugResults.GroupBy(entry => entry.Type))
        {
            ImGui.TextColored(new Vector4(0.68f, 0.82f, 0.94f, 1f), $"【{group.Key}】{group.Count()} 项");
            foreach (var (id, name, type) in group)
            {
                ImGui.Text($"  {type}　{name}　{id}");
                ImGui.SameLine();
                if (ImGui.SmallButton($"复制##copy-debug-{type}-{id}"))
                {
                    ImGui.SetClipboardText($"{type} {name} {id}");
                }
            }
        }
    }

    private static List<(uint Id, string Name, string Type)> SearchCollabDebug(string keyword)
    {
        var result = new List<(uint, string, string)>();
        if (string.IsNullOrWhiteSpace(keyword))
        {
            return result;
        }

        foreach (var item in DalamudApi.DataManager.GetExcelSheet<Item>())
        {
            if (item.RowId == 0)
            {
                continue;
            }

            var name = item.Name.ExtractText();
            if (string.IsNullOrEmpty(name) || !name.Contains(keyword, StringComparison.Ordinal))
            {
                continue;
            }

            var type = item.ItemUICategory.Value.Name.ExtractText();
            if (string.IsNullOrWhiteSpace(type))
            {
                type = "物品";
            }

            result.Add((item.RowId, name, type));
            if (result.Count >= 60)
            {
                break;
            }
        }

        foreach (var achievement in DalamudApi.DataManager.GetExcelSheet<Lumina.Excel.Sheets.Achievement>())
        {
            if (achievement.RowId == 0)
            {
                continue;
            }

            var name = achievement.Name.ExtractText();
            if (string.IsNullOrEmpty(name) || !name.Contains(keyword, StringComparison.Ordinal))
            {
                continue;
            }

            result.Add((achievement.RowId, name, "成就"));
            if (result.Count >= 80)
            {
                break;
            }
        }

        return result;
    }

    private static void OpenItemWiki(string itemName)
    {
        if (string.IsNullOrWhiteSpace(itemName))
        {
            return;
        }

        OpenUrl($"https://ff14.huijiwiki.com/wiki/{Uri.EscapeDataString($"物品:{itemName}")}");
    }

    private void DrawCollabSummaryCard(IReadOnlyList<YokaiRewardProgress> results, string category)
    {
        var rewards = results.Where(reward => reward.Category == category).ToArray();
        DrawSummaryCard(category, $"{rewards.Count(reward => reward.Owned)}/{rewards.Length}", "奖励进度");
    }

    private void DrawCollabCategoryGrid(IReadOnlyList<YokaiRewardProgress> results, string category, bool hideOwned, string idPrefix, Action<YokaiRewardProgress> drawTile)
    {
        var visible = results.Where(reward => reward.Category == category && (!hideOwned || !reward.Owned)).ToArray();
        var total = results.Count(reward => reward.Category == category);
        var completed = results.Count(reward => reward.Category == category && reward.Owned);
        if (hideOwned && visible.Length == 0)
        {
            return;
        }

        ImGui.TextColored(new Vector4(0.58f, 0.86f, 0.90f, 1f), $"{category}  {completed}/{total}");
        if (ImGui.BeginTable($"{idPrefix}-reward-grid-{category}", 4, ImGuiTableFlags.SizingFixedFit | ImGuiTableFlags.PadOuterX))
        {
            foreach (var reward in visible)
            {
                ImGui.TableNextColumn();
                drawTile(reward);
            }

            ImGui.EndTable();
        }

        ImGui.Spacing();
    }

    private static void LogSyncedYokaiItemLocations(IEnumerable<YokaiRewardProgress> results, bool logMissingItems, string label = "妖表")
    {
        var itemSheet = DalamudApi.DataManager.GetExcelSheet<Item>();
        var loggedItemIds = new HashSet<uint>();
        foreach (var reward in results)
        {
            if (reward.Category != YokaiWatchGuide.WeaponCategory)
            {
                var status = reward.Owned ? "已解锁" : "未解锁";
                PrintChat($"DEBUG [{label}] {reward.Name}：{reward.Category}，{status}");
                continue;
            }

            foreach (var itemId in reward.MatchedItemIds)
            {
                if (!loggedItemIds.Add(itemId) || !itemSheet.TryGetRow(itemId, out var item))
                {
                    continue;
                }

                var locations = GetItemStorageLocations(item);
                if (locations.Count == 0 && !logMissingItems)
                {
                    continue;
                }

                PrintChat($"DEBUG [{label}] {item.Name.ExtractText()}：{(locations.Count > 0 ? string.Join("、", locations) : "未找到")}");
            }
        }
    }

    private void DrawYokaiRewardTile(YokaiRewardProgress reward)
    {
        DrawCollabRewardTile(reward, "yokai", BuildYokaiTileTooltip(reward));
    }

    private void DrawFfxvRewardTile(YokaiRewardProgress reward)
    {
        DrawCollabRewardTile(reward, "ff15", BuildFfxvTileTooltip(reward));
    }

    private void DrawCollabRewardTile(YokaiRewardProgress reward, string idPrefix, string tooltip)
    {
        var cursor = ImGui.GetCursorScreenPos();
        var size = new Vector2(150f, 88f);
        var bg = reward.Owned ? new Vector4(0.10f, 0.22f, 0.24f, 0.96f) : new Vector4(0.10f, 0.11f, 0.15f, 0.72f);
        var border = reward.Owned ? new Vector4(0.30f, 0.84f, 0.78f, 0.92f) : new Vector4(0.25f, 0.27f, 0.34f, 0.9f);
        var drawList = ImGui.GetWindowDrawList();
        drawList.AddRectFilled(cursor, cursor + size, ImGui.GetColorU32(bg), 8f);
        drawList.AddRect(cursor, cursor + size, ImGui.GetColorU32(border), 8f, ImDrawFlags.None, reward.Owned ? 1.8f : 1f);
        ImGui.SetCursorScreenPos(cursor + new Vector2(9f, 9f));
        ImGui.TextColored(reward.Owned ? new Vector4(0.78f, 0.96f, 0.94f, 1f) : new Vector4(0.78f, 0.80f, 0.84f, 1f), reward.Name);
        ImGui.SetCursorScreenPos(cursor + new Vector2(9f, 38f));
        ImGui.TextDisabled(reward.Category);
        ImGui.SetCursorScreenPos(cursor + new Vector2(9f, 55f));
        ImGui.TextDisabled(reward.Owned ? "已获得" : "未获得");
        ImGui.SetCursorScreenPos(cursor);
        ImGui.InvisibleButton($"{idPrefix}-reward-{reward.Key}", size);
        if (ImGui.IsItemHovered())
        {
            ImGui.SetTooltip(tooltip);
            if (ImGui.IsMouseReleased(ImGuiMouseButton.Right))
            {
                OpenItemWiki(GetCollabTileWikiName(reward));
            }
        }
    }

    private string GetCollabTileWikiName(YokaiRewardProgress reward)
    {
        var yokaiDefinition = YokaiWatchGuide.Rewards.FirstOrDefault(item => item.Key == reward.Key);
        if (yokaiDefinition != null)
        {
            return yokaiDefinition.ItemNameFragments.FirstOrDefault() ?? reward.Name;
        }

        var ffxvDefinition = FfxvCollabGuide.Rewards.FirstOrDefault(item => item.Key == reward.Key);
        if (ffxvDefinition != null && ffxvDefinition.ItemIds.Count > 0 && DalamudApi.DataManager.GetExcelSheet<Item>().TryGetRow(ffxvDefinition.ItemIds[0], out var item))
        {
            return item.Name.ExtractText();
        }

        return reward.Name;
    }

    private string BuildYokaiTileTooltip(YokaiRewardProgress reward)
    {
        var tooltip = $"{reward.Name}\n{(reward.Owned ? "已获得" : "未获得")}\n右键打开 Wiki";
        var minionName = reward.Category == YokaiWatchGuide.WeaponCategory
            ? YokaiWatchGuide.GetWeaponMinionName(reward.Key)
            : null;
        if (minionName != null)
        {
            tooltip += $"\n对应宠物：{minionName}";
        }

        var acquisition = reward.Category == YokaiWatchGuide.WeaponCategory
            ? YokaiWatchGuide.GetWeaponAcquisition(reward.Key)
            : null;
        if (acquisition != null)
        {
            tooltip += $"\n职业：{acquisition.JobName}";
            tooltip += $"\n所需徽章：{acquisition.BadgeName}";
            tooltip += $"\n获取地区：{string.Join("、", acquisition.Territories)}";
        }

        return tooltip;
    }

    private string BuildFfxvTileTooltip(YokaiRewardProgress reward)
    {
        var definition = FfxvCollabGuide.Rewards.FirstOrDefault(item => item.Key == reward.Key);
        var tooltip = $"{reward.Name}\n{(reward.Owned ? "已获得" : "未获得")}\n右键打开 Wiki";
        if (definition != null && !string.IsNullOrWhiteSpace(definition.Note))
        {
            tooltip += $"\n{definition.Note}";
        }

        return tooltip;
    }

    private void DrawSettingsWorkspace()
    {
        DrawDependencyStatus();
        DrawSettingsSectionHeader("常用设置", "即时生效");
        if (ImGui.BeginTable("settings-common-grid", 2, ImGuiTableFlags.SizingStretchSame))
        {
            DrawSettingCard("悬浮窗", "显示或隐藏悬浮目标窗", configuration.ShowFloatingObjectiveWindow, "floating-window", value => configuration.ShowFloatingObjectiveWindow = value);
            DrawSettingCard("自动隐藏已完成项目", "减少悬浮窗中的已完成条目", configuration.AutoHideCompletedFloatingItems, "auto-hide", value => configuration.AutoHideCompletedFloatingItems = value);
            DrawSettingCard("古武监控", "在悬浮窗显示当前角色古武阶段进度", configuration.ShowZodiacMonitorInFloatingWindow, "zodiac-monitor", value => configuration.ShowZodiacMonitorInFloatingWindow = value);
            DrawSettingCard("优武监控", "在悬浮窗显示所选阶段优武材料数量", configuration.ShowEurekaMonitorInFloatingWindow, "eureka-monitor", value => configuration.ShowEurekaMonitorInFloatingWindow = value);
            DrawSettingCard("义武监控", "在悬浮窗显示所选阶段义武材料数量", configuration.ShowResistanceMonitorInFloatingWindow, "resistance-monitor", value => configuration.ShowResistanceMonitorInFloatingWindow = value);
            ImGui.EndTable();
        }

        DrawSettingsSectionHeader("导航设置", "即时生效");
        if (ImGui.BeginTable("settings-navigation-grid", 2, ImGuiTableFlags.SizingStretchSame))
        {
            DrawSettingCard("飞行导航", "允许导航过程自动使用飞行", configuration.UseFlightNavigation, "flight", value => configuration.UseFlightNavigation = value);
            DrawSettingCard("导航日志", "在聊天栏显示导航过程与状态", configuration.ShowNavigationLogs, "navigation-logs", value => configuration.ShowNavigationLogs = value);
            DrawSettingCard("导航时设置 Flag", "所有具有明确坐标的导航会同步标记目的地", configuration.SetFlagOnNavigation, "navigation-flag", value => configuration.SetFlagOnNavigation = value);
            ImGui.EndTable();
        }

        DrawSettingsSectionHeader("前往 Flag", "二选一");
        if (ImGui.BeginChild("settings-flag-panel", new Vector2(0f, 92f), true, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse))
        {
            ImGui.TextDisabled("选择点击 Flag 时的前往方式。直接前往适合快速抵达目标，按导航前往会交给 vnavmesh 计算路线。");
            ImGui.Spacing();
            var navigateToFlagDirectly = configuration.NavigateToFlagDirectly;
            if (ImGui.RadioButton("直接前往##flag-direct", navigateToFlagDirectly))
            {
                configuration.NavigateToFlagDirectly = true;
                configuration.Save();
            }

            ImGui.SameLine(0f, 32f);
            if (ImGui.RadioButton("按导航前往##flag-navigation", !navigateToFlagDirectly))
            {
                configuration.NavigateToFlagDirectly = false;
                configuration.Save();
            }

        }
        ImGui.EndChild();

        ImGui.Spacing();
        DrawSettingsSectionHeader("同步", "按当前角色保存");
        var syncPanelHeight = MathF.Max(188f, ImGui.GetFrameHeightWithSpacing() * 7f);
        if (ImGui.BeginChild("settings-sync-panel", new Vector2(0f, syncPanelHeight), true))
        {
            var debugLogSyncedItemLocations = configuration.DebugLogSyncedItemLocations;
            if (DrawSettingToggle("同步时输出物品位置", "输出背包、收藏柜、投影台和雇员缓存中的匹配位置", ref debugLogSyncedItemLocations, "debug-log-synced-item-locations"))
            {
                configuration.DebugLogSyncedItemLocations = debugLogSyncedItemLocations;
                configuration.Save();
            }

            if (configuration.DebugLogSyncedItemLocations)
            {
                ImGui.SameLine(0f, 20f);
                var debugLogMissingItemLocations = configuration.DebugLogMissingItemLocations;
                if (ImGui.Checkbox("输出未找到物品##debug-log-missing-item-locations", ref debugLogMissingItemLocations))
                {
                    configuration.DebugLogMissingItemLocations = debugLogMissingItemLocations;
                    configuration.Save();
                }
            }

            DrawDebugButtons();
            DrawCollabDebugSearch();
            DrawItemFinderHitSearch();
        }
        ImGui.EndChild();

        DrawBackpackOrganizer();
    }

    private void DrawHuntAssistantWorkspace()
    {
        DrawSettingsSectionHeader("狩猎助手", "跟随车头 Flag");
        ImGui.TextDisabled("指定车头在当前地图发送 Flag 后，自动贴地并抬升至指定高度飞行导航。");
        ImGui.Spacing();

        var huntAssistantEnabled = configuration.HuntAssistantEnabled;
        if (ImGui.Checkbox("启用狩猎助手##hunt-assistant", ref huntAssistantEnabled))
        {
            configuration.HuntAssistantEnabled = huntAssistantEnabled;
            configuration.Save();
        }

        ImGui.SameLine();
        var showHuntAssistant = configuration.ShowHuntAssistantInFloatingWindow;
        if (ImGui.Checkbox("在悬浮窗显示##hunt-floating", ref showHuntAssistant))
        {
            configuration.ShowHuntAssistantInFloatingWindow = showHuntAssistant;
            configuration.Save();
        }

        ImGui.SameLine();
        var echoLeaderMessages = configuration.HuntAssistantEchoLeaderMessages;
        if (ImGui.Checkbox("测试##hunt-echo-leader", ref echoLeaderMessages))
        {
            configuration.HuntAssistantEchoLeaderMessages = echoLeaderMessages;
            configuration.Save();
        }
        ImGui.TextDisabled("以默语输出，用于确认车头名称匹配和聊天监听是否正常。\n测试开关不需要启用自动导航。");

        var configuredLeaderName = configuration.HuntLeaderName;
        ImGui.SetNextItemWidth(300f);
        if (ImGui.InputText("车头名称##hunt-leader-name", ref configuredLeaderName, 128))
        {
            configuration.HuntLeaderName = configuredLeaderName.Trim();
            configuration.Save();
        }
        ImGui.TextDisabled("可直接粘贴完整角色名。车头名称需与聊天消息发送者一致。");

        var leaderName = DalamudApi.TargetManager.Target?.Name.TextValue ?? string.Empty;
        if (ImGui.Button("使用当前目标##hunt-leader") && !string.IsNullOrWhiteSpace(leaderName))
        {
            configuration.HuntLeaderName = leaderName;
            configuration.Save();
        }
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("当前目标：" + (string.IsNullOrWhiteSpace(leaderName) ? "无" : leaderName));

        ImGui.SameLine();
        var localPlayerName = DalamudApi.ObjectTable.LocalPlayer?.Name.TextValue ?? string.Empty;
        if (ImGui.Button("设为自己##hunt-leader") && !string.IsNullOrWhiteSpace(localPlayerName))
        {
            configuration.HuntLeaderName = localPlayerName;
            configuration.Save();
        }

        ImGui.SameLine();
        if (ImGui.Button("清除##hunt-leader"))
        {
            configuration.HuntLeaderName = string.Empty;
            configuration.Save();
        }

        ImGui.SameLine();
        if (ImGui.Button("停止导航##hunt-stop-navigation"))
        {
            vnav.Stop();
        }

        var height = configuration.HuntTargetHeight;
        ImGui.SetNextItemWidth(240f);
        if (ImGui.SliderFloat("接地距离##hunt-target-height", ref height, 0f, 200f, "%.0f yalms"))
        {
            configuration.HuntTargetHeight = height;
            configuration.Save();
        }
        ImGui.SameLine();
        ImGui.TextDisabled("目标贴地后自动上抬");
    }

    private HuntingLogJob? GetSelectedHuntingLogJob()
    {
        if (HuntingLogGuide.Jobs.Count == 0)
        {
            return null;
        }

        var job = HuntingLogGuide.FindJob(configuration.HuntingLogSelectedJobKey);
        if (job != null)
        {
            return job;
        }

        var currentJobId = DalamudApi.ObjectTable.LocalPlayer?.ClassJob.RowId ?? 0;
        job = HuntingLogGuide.FindJob(currentJobId.ToString()) ?? HuntingLogGuide.Jobs[0];
        if (configuration.HuntingLogSelectedJobKey != job.Key)
        {
            configuration.HuntingLogSelectedJobKey = job.Key;
            configuration.Save();
        }

        return job;
    }

    private void DrawHuntingLogWorkspace()
    {
        DrawSettingsSectionHeader("讨伐笔记", "清单 + 导航");

        var autoCount = configuration.HuntingLogAutoCount;
        if (ImGui.Checkbox("击杀自动计数##hunting-log-auto-count", ref autoCount))
        {
            configuration.HuntingLogAutoCount = autoCount;
            configuration.Save();
        }

        if (ImGui.IsItemHovered())
        {
            ImGui.SetTooltip("实验性功能：战斗中击杀目标怪物时自动 +1，只统计当前选中职业的清单。");
        }

        ImGui.SameLine();
        var autoNext = configuration.HuntingLogAutoNavigateNext;
        if (ImGui.Checkbox("完成后自动前往下一个##hunting-log-auto-next", ref autoNext))
        {
            configuration.HuntingLogAutoNavigateNext = autoNext;
            configuration.Save();
        }

        ImGui.SameLine();
        var autoTarget = configuration.HuntingLogAutoTarget;
        if (ImGui.Checkbox("到达后自动选中怪物##hunting-log-auto-target", ref autoTarget))
        {
            configuration.HuntingLogAutoTarget = autoTarget;
            configuration.Save();
        }

        var showCompleted = configuration.HuntingLogShowCompletedEntries;
        if (ImGui.Checkbox("显示已完成##hunting-log-show-completed", ref showCompleted))
        {
            configuration.HuntingLogShowCompletedEntries = showCompleted;
            configuration.Save();
        }

        ImGui.SameLine();
        var hideLocked = configuration.HuntingLogHideLockedRanks;
        if (ImGui.Checkbox("隐藏未解锁##hunting-log-hide-locked", ref hideLocked))
        {
            configuration.HuntingLogHideLockedRanks = hideLocked;
            configuration.Save();
        }

        if (ImGui.IsItemHovered())
        {
            ImGui.SetTooltip("读取客户端讨伐手册数据，隐藏角色尚未解锁的阶（等级不足或未加入对应军队）。");
        }

        ImGui.SameLine();
        var showFloating = configuration.ShowHuntingLogInFloatingWindow;
        if (ImGui.Checkbox("在悬浮窗显示##hunting-log-floating", ref showFloating))
        {
            configuration.ShowHuntingLogInFloatingWindow = showFloating;
            configuration.Save();
        }

        ImGui.Spacing();

        if (HuntingLogGuide.Jobs.Count == 0)
        {
            ImGui.TextDisabled("讨伐笔记数据未加载。");
            return;
        }

        var job = GetSelectedHuntingLogJob() ?? HuntingLogGuide.Jobs[0];
        if (huntingLogJobKey != job.Key)
        {
            huntingLogJobKey = job.Key;
            huntingLogRankIndex = 0;
        }

        var firstInRow = true;
        foreach (var candidate in HuntingLogGuide.Jobs)
        {
            if (DrawWrappedTabButton($"hunting-log-job-{candidate.Key}", HuntingLogGuide.GetJobName(candidate.Key), candidate.Key == job.Key, ref firstInRow))
            {
                configuration.HuntingLogSelectedJobKey = candidate.Key;
                configuration.Save();
                job = candidate;
                huntingLogJobKey = candidate.Key;
                huntingLogRankIndex = 0;
            }
        }

        var (completed, total) = huntingLogTracker.GetJobProgress(job);
        ImGui.Spacing();
        ImGui.TextDisabled($"完成 {completed}/{total} 项");
        ImGui.SameLine();
        if (ImGui.Button("下一个目标##hunting-log-next-target"))
        {
            huntingLogTracker.NavigateToNextTarget(job.Key);
        }

        ImGui.SameLine();
        if (ImGui.Button("停止导航##hunting-log-stop-navigation"))
        {
            huntingLogTracker.StopNavigation();
        }

        ImGui.SameLine();
        if (ImGui.Button("同步当前角色##hunting-log-sync"))
        {
            var (jobsSynced, completedEntries, totalEntries) = huntingLogTracker.SyncFromGame();
            if (jobsSynced == 0)
            {
                PrintChat("讨伐笔记同步失败：无法读取客户端讨伐手册数据（请先登录角色）。");
            }
            else
            {
                PrintChat($"讨伐笔记已同步当前角色：{jobsSynced} 个职业，完成 {completedEntries}/{totalEntries} 项。");
            }
        }

        if (ImGui.IsItemHovered())
        {
            ImGui.SetTooltip("读取游戏内讨伐手册的真实进度并覆盖本地记录：已完成的阶自动标记完成，当前阶按每个怪物的实际击杀数填入。");
        }

        var currentTarget = huntingLogTracker.CurrentTargetLabel;
        if (!string.IsNullOrEmpty(currentTarget))
        {
            ImGui.SameLine();
            ImGui.TextColored(new Vector4(0.45f, 0.86f, 0.82f, 1f), $"前往：{currentTarget}");
        }

        ImGui.Spacing();
        var visibleRanks = new List<int>(job.Ranks.Count);
        for (var i = 0; i < job.Ranks.Count; i++)
        {
            if (!configuration.HuntingLogHideLockedRanks || huntingLogTracker.IsRankUnlocked(job, i))
            {
                visibleRanks.Add(i);
            }
        }

        if (visibleRanks.Count == 0)
        {
            ImGui.TextDisabled("该讨伐笔记尚未解锁（未加入对应军队或等级不足）。");
            return;
        }

        if (!visibleRanks.Contains(huntingLogRankIndex))
        {
            huntingLogRankIndex = visibleRanks[^1];
        }

        var rankIndex = huntingLogRankIndex;
        firstInRow = true;
        foreach (var i in visibleRanks)
        {
            var rank = job.Ranks[i];
            var label = $"第 {i + 1} 阶 ({huntingLogTracker.GetRankCompleted(job, rank)}/{rank.Entries.Count})";
            if (DrawWrappedTabButton($"hunting-log-rank-{job.Key}-{i}", label, i == rankIndex, ref firstInRow))
            {
                huntingLogRankIndex = i;
                rankIndex = i;
            }
        }

        ImGui.Spacing();
        var visibleEntries = 0;
        foreach (var entry in job.Ranks[rankIndex].Entries)
        {
            if (!configuration.HuntingLogShowCompletedEntries && huntingLogTracker.IsEntryComplete(job.Key, entry))
            {
                continue;
            }

            visibleEntries++;
            DrawHuntingLogEntryCard(job, entry);
        }

        if (visibleEntries == 0)
        {
            ImGui.TextDisabled("本阶没有需要显示的条目。");
        }
    }

    private static bool DrawWrappedTabButton(string id, string label, bool active, ref bool firstInRow)
    {
        var width = ImGui.CalcTextSize(label).X + 24f;
        if (!firstInRow)
        {
            var lastItemRight = ImGui.GetItemRectMax().X;
            var contentRight = ImGui.GetWindowPos().X + ImGui.GetWindowContentRegionMax().X;
            if (lastItemRight + ImGui.GetStyle().ItemSpacing.X + width > contentRight)
            {
                firstInRow = true;
            }
        }

        if (!firstInRow)
        {
            ImGui.SameLine();
        }

        var clicked = DrawContentTabButton(id, label, active);
        firstInRow = false;
        return clicked;
    }

    private void DrawHuntingLogEntryCard(HuntingLogJob job, HuntingLogEntry entry)
    {
        var complete = huntingLogTracker.IsEntryComplete(job.Key, entry);
        var frameHeight = ImGui.GetFrameHeight();
        var cardHeight = frameHeight + 16f + (frameHeight + ImGui.GetStyle().ItemSpacing.Y + 2f) * entry.Monsters.Count;
        if (!ImGui.BeginChild(
                $"hunting-log-entry-{job.Key}-{entry.RankIndex}-{entry.EntryIndex}",
                new Vector2(0f, cardHeight),
                true,
                ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse))
        {
            ImGui.EndChild();
            return;
        }

        ImGui.TextColored(
            complete ? new Vector4(0.42f, 0.88f, 0.58f, 1f) : new Vector4(0.78f, 0.84f, 0.88f, 1f),
            HuntingLogGuide.GetEntryName(job, entry));

        var buttonsWidth = ImGui.CalcTextSize("完成").X + ImGui.CalcTextSize("重置").X
            + ImGui.GetStyle().FramePadding.X * 4f + ImGui.GetStyle().ItemSpacing.X + 8f;
        var buttonsX = ImGui.GetWindowContentRegionMax().X - buttonsWidth;
        ImGui.SameLine(MathF.Max(ImGui.GetCursorPosX() + 8f, buttonsX));
        if (ImGui.SmallButton($"完成##hunting-log-complete-{job.Key}-{entry.RankIndex}-{entry.EntryIndex}"))
        {
            huntingLogTracker.CompleteEntry(job.Key, entry);
        }

        ImGui.SameLine();
        if (ImGui.SmallButton($"重置##hunting-log-reset-{job.Key}-{entry.RankIndex}-{entry.EntryIndex}"))
        {
            huntingLogTracker.ResetEntry(job.Key, entry);
        }

        for (var i = 0; i < entry.Monsters.Count; i++)
        {
            var monster = entry.Monsters[i];
            var id = $"{job.Key}-{entry.RankIndex}-{entry.EntryIndex}-{i}";
            var count = huntingLogTracker.GetKillCount(job.Key, entry, monster);
            var done = count >= monster.Required;
            ImGui.TextColored(
                done ? new Vector4(0.42f, 0.88f, 0.58f, 1f) : new Vector4(0.72f, 0.78f, 0.81f, 1f),
                $"{HuntingLogGuide.GetMonsterName(monster.NameId)} {count}/{monster.Required}");

            ImGui.SameLine();
            ImGui.BeginDisabled(count <= 0);
            if (ImGui.SmallButton($"-##hunting-log-dec-{id}"))
            {
                huntingLogTracker.SetKillCount(job.Key, entry, monster, count - 1);
            }

            ImGui.EndDisabled();
            ImGui.SameLine();
            ImGui.BeginDisabled(count >= monster.Required);
            if (ImGui.SmallButton($"+##hunting-log-inc-{id}"))
            {
                huntingLogTracker.SetKillCount(job.Key, entry, monster, count + 1);
            }

            ImGui.EndDisabled();
            ImGui.SameLine();
            if (ImGui.SmallButton($"导航##hunting-log-nav-{id}"))
            {
                huntingLogTracker.NavigateToMonster(job, entry, monster);
            }

            if (ImGui.IsItemHovered())
            {
                ImGui.SetTooltip(BuildHuntingLogLocationTooltip(monster));
            }

            if (monster.Locations.Count <= 1)
            {
                continue;
            }

            ImGui.SameLine();
            if (ImGui.SmallButton($"位置##hunting-log-locations-{id}"))
            {
                ImGui.OpenPopup($"hunting-log-location-popup-{id}");
            }

            if (!ImGui.BeginPopup($"hunting-log-location-popup-{id}"))
            {
                continue;
            }

            foreach (var location in monster.Locations)
            {
                var label = $"{HuntingLogGuide.GetLocationName(location)}  ({location.X:0.#}, {location.Y:0.#})";
                if (ImGui.MenuItem($"{label}##hunting-log-nav-{id}-{location.TerritoryType}-{location.MapId}-{location.X:0.#}"))
                {
                    huntingLogTracker.NavigateToMonster(job, entry, monster, location);
                }
            }

            ImGui.EndPopup();
        }

        ImGui.EndChild();
    }

    private static string BuildHuntingLogLocationTooltip(HuntingLogMonster monster)
    {
        if (monster.Locations.Count == 0)
        {
            return "没有可用坐标。";
        }

        return string.Join(
            "\n",
            monster.Locations.Select(location =>
                $"{HuntingLogGuide.GetLocationName(location)}  ({location.X:0.#}, {location.Y:0.#})"));
    }

    private void DrawFateAssistantWorkspace()
    {
        DrawSettingsSectionHeader("危命助手", "当前地图");
        DrawFateNotificationSettingsCard();
        DrawZodiacFateAutoTrackCard();
        DrawTrackedFatesCard();

        ImGui.Spacing();
        var showAvailableFates = configuration.ShowAvailableFatesInFloatingWindow;
        if (ImGui.Checkbox("在悬浮窗显示可参与 FATE##fate-floating", ref showAvailableFates))
        {
            configuration.ShowAvailableFatesInFloatingWindow = showAvailableFates;
            configuration.Save();
        }

        ImGui.SameLine();
        if (ImGui.Button("停止导航##fate-stop-navigation"))
        {
            vnav.Stop();
        }

        var fates = GetAvailableFates();
        if (fates.Length == 0)
        {
            ImGui.Spacing();
            ImGui.TextDisabled("当前地图没有可参与的 FATE。 ");
            return;
        }

        ImGui.Spacing();
        ImGui.TextDisabled($"当前可参与 {fates.Length} 个 FATE");
        foreach (var fate in fates)
        {
            ImGui.TextUnformatted($"{GetFateDisplayName(fate)}  {FormatFateState(fate.State)} {fate.Progress}% {FormatFateTime(fate.State, fate.TimeRemaining)}");
            ImGui.SameLine();
            var tracked = IsFateTracked(fate);
            if (ImGui.SmallButton($"{(tracked ? "取消关注" : "关注")}##fate-assistant-track-{fate.FateId}"))
            {
                ToggleTrackedFate(fate);
            }
            ImGui.SameLine();
            if (ImGui.SmallButton($"导航##fate-assistant-nav-{fate.FateId}"))
            {
                NavigateToFate(fate);
            }
        }
    }

    private void DrawFateNotificationSettingsCard()
    {
        if (!ImGui.BeginChild("fate-notification-settings-card", new Vector2(0f, 118f), true, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse))
        {
            ImGui.EndChild();
            return;
        }

        ImGui.TextColored(new Vector4(0.45f, 0.86f, 0.82f, 1f), "提醒设置");
        var notificationsEnabled = configuration.ZodiacFateNotificationsEnabled;
        if (ImGui.Checkbox("FATE 关注提醒##fate-notifications", ref notificationsEnabled))
        {
            configuration.ZodiacFateNotificationsEnabled = notificationsEnabled;
            configuration.Save();
        }

        ImGui.SameLine();
        var sound = Math.Clamp(configuration.ZodiacFateNotificationSound, 0, 16);
        ImGui.SetNextItemWidth(110f);
        if (ImGui.BeginCombo("##zodiac-fate-notification-sound", sound == 0 ? "无音效" : $"SE {sound}"))
        {
            for (var value = 0; value <= 16; value++)
            {
                var label = value == 0 ? "无音效" : $"SE {value}";
                if (ImGui.Selectable($"{label}##zodiac-fate-se-{value}", sound == value))
                {
                    configuration.ZodiacFateNotificationSound = value;
                    configuration.Save();
                }
            }
            ImGui.EndCombo();
        }

        ImGui.SameLine();
        var useEdgeTts = configuration.ZodiacFateNotificationEdgeTts;
        if (ImGui.Checkbox("EdgeTTS 语音播报##zodiac-fate-edge-tts", ref useEdgeTts))
        {
            if (!useEdgeTts)
            {
                configuration.ZodiacFateNotificationEdgeTts = false;
                configuration.Save();
            }
            else if (edgeTts.IsLoaded)
            {
                configuration.ZodiacFateNotificationEdgeTts = true;
                configuration.Save();
            }
            else
            {
                ImGui.OpenPopup("zodiac-fate-edge-tts-required");
            }
        }

        if (configuration.ZodiacFateNotificationEdgeTts)
        {
            ImGui.SameLine();
            if (ImGui.SmallButton("测试语音##zodiac-fate-edge-tts-test"))
            {
                edgeTts.Speak("肝武助手，目标临危受命提醒测试");
            }
        }

        var intervalSeconds = Math.Clamp(configuration.ZodiacFateNotificationIntervalSeconds, 5, 300);
        ImGui.SetNextItemWidth(120f);
        if (ImGui.InputInt("提醒间隔（秒）##zodiac-fate-notification-interval", ref intervalSeconds, 5, 30))
        {
            configuration.ZodiacFateNotificationIntervalSeconds = Math.Clamp(intervalSeconds, 5, 300);
            configuration.Save();
        }

        ImGui.SameLine();
        var repeatCount = Math.Clamp(configuration.ZodiacFateNotificationRepeatCount, 1, 10);
        ImGui.SetNextItemWidth(100f);
        if (ImGui.InputInt("提醒次数##zodiac-fate-notification-repeat", ref repeatCount, 1, 1))
        {
            configuration.ZodiacFateNotificationRepeatCount = Math.Clamp(repeatCount, 1, 10);
            configuration.Save();
        }
        ImGui.TextDisabled("同一轮 FATE 按设置间隔最多提醒指定次数；FATE 消失或结束后清除计数，下次出现重新计数。范围：5-300 秒，1-10 次。");
        DrawEdgeTtsRequiredPopup();
        ImGui.EndChild();
    }

    private void DrawZodiacFateAutoTrackCard()
    {
        if (!ImGui.BeginChild("zodiac-fate-auto-track-card", new Vector2(0f, 82f), true, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse))
        {
            ImGui.EndChild();
            return;
        }

        ImGui.TextColored(new Vector4(1f, 0.82f, 0.28f, 1f), "黄道文书自动关注");
        var autoTrackZodiac = configuration.AutoTrackSelectedZodiacBookFates;
        if (ImGui.Checkbox("自动关注当前黄道文书中尚未完成的 FATE##auto-track-zodiac-fates", ref autoTrackZodiac))
        {
            configuration.AutoTrackSelectedZodiacBookFates = autoTrackZodiac;
            configuration.Save();
        }
        ImGui.TextDisabled("跟随当前角色、古武职业和所选文书自动切换；不会修改下方手动关注列表。");
        ImGui.EndChild();
    }

    private void DrawTrackedFatesCard()
    {
        var cardHeight = Math.Clamp(105f + configuration.TrackedFates.Count * 24f, 132f, 300f);
        if (!ImGui.BeginChild("tracked-fates-card", new Vector2(0f, cardHeight), true))
        {
            ImGui.EndChild();
            return;
        }

        ImGui.TextColored(new Vector4(0.58f, 0.86f, 0.90f, 1f), $"手动关注 ({configuration.TrackedFates.Count})");
        ImGui.TextDisabled("从全部 FATE 中提前关注；FateId 全局唯一，目标首次出现时自动识别所在地图。");
        var prioritizeZodiac = configuration.PrioritizeZodiacFatesInCatalog;
        if (ImGui.Checkbox("文书 FATE 置顶##prioritize-zodiac-fates", ref prioritizeZodiac))
        {
            configuration.PrioritizeZodiacFatesInCatalog = prioritizeZodiac;
            configuration.Save();
        }
        ImGui.SameLine();
        ImGui.SetNextItemWidth(220f);
        ImGui.InputTextWithHint("##fate-watch-search", "搜索 FATE 名称", ref fateWatchSearch, 128);
        ImGui.SameLine();
        ImGui.SetNextItemWidth(300f);
        if (ImGui.BeginCombo("##all-fate-watch-picker", "选择要关注的 FATE"))
        {
            foreach (var entry in GetFateCatalog()
                         .Where(entry => fateWatchSearch.Length == 0 || entry.Name.Contains(fateWatchSearch, StringComparison.OrdinalIgnoreCase))
                         .OrderByDescending(entry => IsFateTracked(entry))
                         .ThenByDescending(entry => configuration.PrioritizeZodiacFatesInCatalog && entry.Annotations.Length > 0)
                         .ThenBy(entry => entry.Name)
                         .Take(300))
            {
                var tracked = IsFateTracked(entry);
                var label = $"{(tracked ? "[已关注] " : string.Empty)}{entry.Name}{entry.Annotations}";
                if (ImGui.Selectable($"{label}##fate-catalog-{entry.FateId}", tracked))
                {
                    ToggleCatalogFate(entry);
                }
            }
            ImGui.EndCombo();
        }

        ImGui.Separator();
        if (configuration.TrackedFates.Count == 0)
        {
            ImGui.TextDisabled("暂无手动关注目标。也可在当前地图 FATE 列表或悬浮窗中快捷关注。");
            ImGui.EndChild();
            return;
        }

        foreach (var target in configuration.TrackedFates.OrderBy(target => target.Zone).ThenBy(target => target.Name).ToArray())
        {
            var coordinate = target.MapX > 0f ? $" ({target.MapX:0.0}, {target.MapY:0.0})" : string.Empty;
            var location = string.IsNullOrWhiteSpace(target.Zone) ? "地图将在首次出现时识别" : target.Zone;
            ImGui.TextUnformatted($"{target.Name}{ZodiacGuide.GetFateBookAnnotations(target.Name)} · {location}{coordinate}");
            ImGui.SameLine();
            if (ImGui.SmallButton($"移除##tracked-fate-remove-{target.FateId}"))
            {
                configuration.TrackedFates.Remove(target);
                configuration.Save();
            }
        }
        ImGui.EndChild();
    }

    private IReadOnlyList<FateCatalogEntry> GetFateCatalog()
        => fateCatalog ??= DalamudApi.DataManager.GetExcelSheet<Lumina.Excel.Sheets.Fate>()
            .Where(fate => fate.RowId != 0 && !string.IsNullOrWhiteSpace(fate.Name.ExtractText()))
            .Select(fate => new FateCatalogEntry(fate.RowId, fate.Name.ExtractText(), ZodiacGuide.GetFateBookAnnotations(fate.Name.ExtractText())))
            .GroupBy(fate => fate.Name, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.OrderBy(fate => fate.FateId).First())
            .ToArray();

    private bool IsFateTracked(FateCatalogEntry entry)
        => configuration.TrackedFates.Any(target =>
            target.FateId == entry.FateId
            || string.Equals(target.Name, entry.Name, StringComparison.OrdinalIgnoreCase));

    private void ToggleCatalogFate(FateCatalogEntry entry)
    {
        var existing = configuration.TrackedFates.FirstOrDefault(target =>
            target.FateId == entry.FateId
            || string.Equals(target.Name, entry.Name, StringComparison.OrdinalIgnoreCase));
        if (existing != null)
        {
            configuration.TrackedFates.Remove(existing);
        }
        else
        {
            configuration.TrackedFates.Add(new TrackedFate(entry.FateId, 0, entry.Name, string.Empty, 0f, 0f));
        }
        configuration.Save();
    }

    private bool IsFateTracked(IFate fate)
        => configuration.TrackedFates.Any(target =>
            target.FateId == fate.FateId
            || string.Equals(target.Name, fate.Name.ToString(), StringComparison.OrdinalIgnoreCase));

    private void ToggleTrackedFate(IFate fate)
    {
        var existing = configuration.TrackedFates.FirstOrDefault(target =>
            target.FateId == fate.FateId
            || string.Equals(target.Name, fate.Name.ToString(), StringComparison.OrdinalIgnoreCase));
        if (existing != null)
        {
            configuration.TrackedFates.Remove(existing);
            configuration.Save();
            return;
        }

        var zone = $"地图 {fate.TerritoryType.RowId}";
        var mapX = 0f;
        var mapY = 0f;
        vnav.TryGetMapCoordinate(fate.TerritoryType.RowId, fate.Position, out zone, out mapX, out mapY);
        configuration.TrackedFates.Add(new TrackedFate(fate.FateId, fate.TerritoryType.RowId, fate.Name.ToString(), zone, mapX, mapY));
        configuration.Save();
    }

    private void DrawEdgeTtsRequiredPopup()
    {
        if (!ImGui.BeginPopupModal("zodiac-fate-edge-tts-required", ImGuiWindowFlags.AlwaysAutoResize))
        {
            return;
        }

        if (edgeTts.IsInstalled)
        {
            ImGui.TextWrapped("已检测到 EdgeTTS.Dalamud，但插件当前未加载。请在卫月插件列表中启用或重新加载后再开启语音播报。");
        }
        else
        {
            ImGui.TextWrapped("语音播报依赖 EdgeTTS.Dalamud。请先将插件仓库地址添加到卫月设置的自定义插件仓库，然后安装并启用 EdgeTTS.Dalamud。未安装时仍可使用 Echo 和 SE 音效提醒。");
            ImGui.Spacing();
            ImGui.TextDisabled(EdgeTtsService.RepositoryUrl);
            if (ImGui.Button("复制插件仓库地址##edge-tts-copy-repo"))
            {
                ImGui.SetClipboardText(EdgeTtsService.RepositoryUrl);
                PrintChat("已复制 EdgeTTS.Dalamud 插件仓库地址。");
            }
            ImGui.SameLine();
        }

        if (ImGui.Button("关闭##edge-tts-required-close"))
        {
            ImGui.CloseCurrentPopup();
        }

        ImGui.EndPopup();
    }


    private static void DrawSettingsSectionHeader(string title, string note)
    {
        ImGui.Spacing();
        ImGui.TextColored(new Vector4(0.45f, 0.86f, 0.82f, 1f), title);
        ImGui.SameLine();
        ImGui.TextDisabled(note);
        ImGui.Separator();
    }

    private void DrawSettingCard(string label, string description, bool value, string id, Action<bool> setValue)
    {
        ImGui.TableNextColumn();
        if (ImGui.BeginChild($"settings-card-{id}", new Vector2(0f, 72f), true, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse))
        {
            var changedValue = value;
            var changed = DrawSettingToggle(label, description, ref changedValue, id);
            if (changed)
            {
                setValue(changedValue);
                configuration.Save();
            }

        }
        ImGui.EndChild();
    }

    private static bool DrawSettingToggle(string label, string description, ref bool value, string id)
    {
        var changed = ImGui.Checkbox($"##settings-toggle-{id}", ref value);
        ImGui.SameLine();
        ImGui.BeginGroup();
        ImGui.TextUnformatted(label);
        ImGui.TextDisabled(description);
        ImGui.EndGroup();
        return changed;
    }

    private void DrawDebugButtons()
    {
        var firstInRow = true;
        if (DrawWrappedButton("收集古武理符NPC##debug-export-zodiac-leve-npcs", "收集古武理符NPC", ref firstInRow)) ExportZodiacLeveNpcIds();
        if (DrawWrappedButton("导出低保Item.RowId##debug-export-pity-ids", "导出低保Item.RowId", ref firstInRow)) ExportPityItemIds();
        if (DrawWrappedButton("导出优武强化ID##debug-export-eureka-upgrades", "导出优武强化ID", ref firstInRow)) ExportEurekaUpgradeItemIds();
        if (DrawWrappedButton("读取当前坐标##debug-print-coords", "读取当前坐标", ref firstInRow))
        {
            var player = DalamudApi.ObjectTable[0];
            var terr = DalamudApi.ClientState.TerritoryType;
            PrintChat(player == null
                ? $"DEBUG: TerritoryType={terr}, (no local player)"
                : $"DEBUG: TerritoryType={terr}, Position=({player.Position.X:0.##}, {player.Position.Y:0.##}, {player.Position.Z:0.##})");
        }

        if (DrawWrappedButton("解析地图参数##debug-map-info", "解析地图参数", ref firstInRow))
        {
            var terr = DalamudApi.ClientState.TerritoryType;
            var territories = DalamudApi.DataManager.GetExcelSheet<Lumina.Excel.Sheets.TerritoryType>();
            if (territories.TryGetRow(terr, out var territory))
            {
                try
                {
                    var map = territory.Map.Value;
                    PrintChat($"DEBUG: TerritoryType={terr}, MapRowId={map.RowId}, SizeFactor={map.SizeFactor}, OffsetX={map.OffsetX}, OffsetY={map.OffsetY}");
                }
                catch (Exception ex) { PrintChat($"DEBUG: TerritoryType={terr}, Failed to resolve map: {ex.Message}"); }
            }
            else PrintChat($"DEBUG: TerritoryType={terr}, Territory not found in sheet.");
        }

        if (DrawWrappedButton("打开 Wiki##debug-open-wiki", "打开 Wiki", ref firstInRow)) OpenUrl("https://ff14.huijiwiki.com/wiki/%E5%B9%BB%E5%A2%83%E6%AD%A6%E5%99%A8");
    }

    private static bool DrawWrappedButton(string label, string visibleLabel, ref bool firstInRow)
    {
        var style = ImGui.GetStyle();
        var width = GetButtonWidth(visibleLabel);
        var lineEndX = ImGui.GetWindowContentRegionMax().X;
        if (!firstInRow && ImGui.GetCursorPosX() + style.ItemSpacing.X + width <= lineEndX)
        {
            ImGui.SameLine();
        }

        firstInRow = false;
        return ImGui.Button(label);
    }

    private static void ExportPhantomWeaponItemIds()
    {
        var itemsByName = DalamudApi.DataManager.GetExcelSheet<Item>()
            .Where(item => item.RowId > 0)
            .GroupBy(item => item.Name.ExtractText(), StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);
        var lines = new List<string> { "# JobKey|StageKey|Item.RowId|ItemName" };
        var found = 0;
        var missing = 0;

        for (var stageIndex = 0; stageIndex < PhantomWeaponGuide.ProgressStages.Count; stageIndex++)
        {
            var stage = PhantomWeaponGuide.ProgressStages[stageIndex];
            foreach (var job in PhantomWeaponGuide.WeaponJobs)
            {
                foreach (var name in job.StageItemNames[stageIndex].Where(name => !string.IsNullOrWhiteSpace(name)))
                {
                    if (itemsByName.TryGetValue(name, out var item))
                    {
                        found++;
                        lines.Add($"{job.Key}|{stage.Key}|{item.RowId}|{name}");
                    }
                    else
                    {
                        missing++;
                        lines.Add($"{job.Key}|{stage.Key}|MISSING|{name}");
                    }
                }
            }
        }

        try
        {
            var path = Path.Combine(DalamudApi.PluginInterface.GetPluginConfigDirectory(), "phantom-item-ids.txt");
            File.WriteAllLines(path, lines);
            PrintChat($"已导出幻武 Item.RowId：匹配 {found}，未匹配 {missing}。文件：{path}");
        }
        catch (Exception ex)
        {
            DalamudApi.Log.Error(ex, "Failed to export Phantom item IDs.");
            PrintChat($"导出幻武 Item.RowId 失败：{ex.Message}");
        }
    }

    private void ExportAllDeepDungeonWeaponItemIds()
    {
        var groups = new[]
        {
            (Series: "deep-dungeon-palace", Stage: "palace-padjali", Start: 15181u, End: 15194u, Extra: new[] { 20456u, 20457u, 27347u, 27348u, 35756u, 35774u, 43633u, 43654u }),
            (Series: "deep-dungeon-palace", Stage: "palace-kinna", Start: 16152u, End: 16165u, Extra: new[] { 20458u, 20459u, 27349u, 27350u, 35757u, 35775u, 43634u, 43655u }),
            (Series: "deep-dungeon-heaven-on-high", Stage: "heaven-on-high-empyrean", Start: 22977u, End: 22992u, Extra: new[] { 27379u, 27380u, 35759u, 35777u, 43635u, 43656u }),
            (Series: "deep-dungeon-eureka-orthos", Stage: "eureka-orthos-orthos", Start: 39184u, End: 39203u, Extra: new[] { 43636u, 43657u }),
            (Series: "deep-dungeon-eureka-orthos", Stage: "eureka-orthos-enaretos", Start: 39204u, End: 39223u, Extra: new[] { 43637u, 43658u }),
            (Series: "deep-dungeon-pilgrims-traverse", Stage: "pilgrims-traverse-illuminated", Start: 47028u, End: 47049u, Extra: Array.Empty<uint>()),
            (Series: "deep-dungeon-pilgrims-traverse", Stage: "pilgrims-traverse-ceremonial", Start: 47050u, End: 47071u, Extra: Array.Empty<uint>()),
        };

        try
        {
            var itemSheet = DalamudApi.DataManager.GetExcelSheet<Item>();
            var lines = new List<string> { "# SeriesKey|JobKey|StageKey|Item.RowId|ItemName" };
            var unmapped = new List<string>();
            foreach (var group in groups)
            {
                var itemIds = Enumerable.Range((int)group.Start, (int)(group.End - group.Start + 1))
                    .Select(value => (uint)value)
                    .Concat(group.Extra);
                foreach (var itemId in itemIds)
                {
                    if (!itemSheet.TryGetRow(itemId, out var item))
                    {
                        unmapped.Add($"缺少物品表行 {itemId}");
                        continue;
                    }

                    var jobKey = GetDeepDungeonItemJobKey(item);
                    if (jobKey == null)
                    {
                        unmapped.Add($"无法识别职业 {itemId} {item.Name.ExtractText()}");
                        continue;
                    }

                    lines.Add($"{group.Series}|{jobKey}|{group.Stage}|{itemId}|{item.Name.ExtractText()}");
                }
            }

            var path = Path.Combine(DalamudApi.PluginInterface.GetPluginConfigDirectory(), "deep-dungeon-weapon-item-ids.txt");
            File.WriteAllLines(path, lines);
            deepDungeonWeaponItemLookups.Clear();
            PrintChat($"已导出全部深武 Item.RowId：映射 {lines.Count - 1} 条，待确认 {unmapped.Count} 条。文件：{path}");
            foreach (var message in unmapped)
            {
                PrintChat($"DEBUG [深武] {message}");
            }
        }
        catch (Exception ex)
        {
            DalamudApi.Log.Error(ex, "Failed to export deep dungeon weapon item IDs.");
            PrintChat($"导出全部深武 Item.RowId 失败：{ex.Message}");
        }
    }

    private static string? GetDeepDungeonItemJobKey(Item item)
    {
        var jobs = new[]
        {
            (Key: "pld", Property: "PLD"), (Key: "mnk", Property: "MNK"), (Key: "war", Property: "WAR"),
            (Key: "drg", Property: "DRG"), (Key: "brd", Property: "BRD"), (Key: "whm", Property: "WHM"),
            (Key: "blm", Property: "BLM"), (Key: "smn", Property: "SMN"), (Key: "sch", Property: "SCH"),
            (Key: "nin", Property: "NIN"), (Key: "mch", Property: "MCH"), (Key: "drk", Property: "DRK"),
            (Key: "ast", Property: "AST"), (Key: "sam", Property: "SAM"), (Key: "rdm", Property: "RDM"),
            (Key: "gnb", Property: "GNB"), (Key: "dnc", Property: "DNC"), (Key: "rpr", Property: "RPR"),
            (Key: "sge", Property: "SGE"), (Key: "vpr", Property: "VPR"), (Key: "pct", Property: "PCT"),
        };
        var category = item.ClassJobCategory.Value;
        var categoryType = category.GetType();
        return jobs.FirstOrDefault(job => categoryType.GetProperty(job.Property)?.GetValue(category) is true).Key;
    }

    private static void ExportElegantWeaponItemIds()
    {
        var itemsByName = DalamudApi.DataManager.GetExcelSheet<Item>()
            .Where(item => item.RowId > 0)
            .GroupBy(item => item.Name.ExtractText(), StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);
        var lines = new List<string> { "# SeriesKey|JobKey|StageKey|Item.RowId|ItemName" };
        var found = 0;
        var missing = 0;

        for (var stageIndex = 0; stageIndex < RelicWeaponGuide.ElegantProgressStages.Count; stageIndex++)
        {
            var stage = RelicWeaponGuide.ElegantProgressStages[stageIndex];
            foreach (var job in RelicWeaponGuide.ElegantWeaponJobs)
            {
                foreach (var name in job.StageItemNames[stageIndex].Where(name => !string.IsNullOrWhiteSpace(name)))
                {
                    if (itemsByName.TryGetValue(name, out var item))
                    {
                        found++;
                        lines.Add($"elegant|{job.Key}|{stage.Key}|{item.RowId}|{name}");
                    }
                    else
                    {
                        missing++;
                        lines.Add($"elegant|{job.Key}|{stage.Key}|MISSING|{name}");
                    }
                }
            }
        }

        try
        {
            var path = Path.Combine(DalamudApi.PluginInterface.GetPluginConfigDirectory(), "elegant-weapon-item-ids.txt");
            File.WriteAllLines(path, lines);
            PrintChat($"已读取雅武 Item.RowId：匹配 {found}，未匹配 {missing}。文件：{path}");
        }
        catch (Exception ex)
        {
            DalamudApi.Log.Error(ex, "Failed to export Elegant weapon item IDs.");
            PrintChat($"读取雅武 Item.RowId 失败：{ex.Message}");
        }
    }

    private static void ExportPityItemIds()
    {
        var targets = new[]
        {
            (Series: "雅武", RequestedName: "全天强化药", SearchTerms: new[] { "全天强化药" }),
            (Series: "雅武", RequestedName: "阿罗阿罗岛书籍", SearchTerms: new[] { "阿罗阿罗岛" }),
            (Series: "雅武", RequestedName: "科尔沃黄铜币", SearchTerms: new[] { "科尔沃黄铜币" }),
            (Series: "雅武", RequestedName: "科尔沃书籍", SearchTerms: new[] { "科尔沃" }),
            (Series: "绝武", RequestedName: "龙神图腾", SearchTerms: new[] { "龙神图腾" }),
            (Series: "绝武", RequestedName: "究极图腾", SearchTerms: new[] { "究极图腾" }),
            (Series: "绝武", RequestedName: "机神城图腾", SearchTerms: new[] { "机神城图腾" }),
            (Series: "绝武", RequestedName: "龙诗图腾", SearchTerms: new[] { "龙诗图腾" }),
            (Series: "绝武", RequestedName: "欧米茄图腾", SearchTerms: new[] { "欧米茄图腾" }),
            (Series: "绝武", RequestedName: "巫女图腾", SearchTerms: new[] { "巫女图腾" }),
            (Series: "绝武", RequestedName: "小丑图腾", SearchTerms: new[] { "小丑图腾" }),
            (Series: "幻武", RequestedName: "新月矿石", SearchTerms: new[] { "新月矿石" }),
            (Series: "幻武", RequestedName: "上弦月矿石", SearchTerms: new[] { "上弦月矿石" }),
            (Series: "幻武", RequestedName: "下弦月矿石", SearchTerms: new[] { "下弦月矿石" }),
            (Series: "幻武", RequestedName: "朔月矿石", SearchTerms: new[] { "朔月矿石" }),
            (Series: "曼武", RequestedName: "稀少陨石", SearchTerms: new[] { "稀少陨石" }),
            (Series: "曼武", RequestedName: "稀少球粒陨石", SearchTerms: new[] { "稀少球粒陨石" }),
            (Series: "曼武", RequestedName: "稀少无球粒陨石", SearchTerms: new[] { "稀少无球粒陨石" }),
            (Series: "曼武", RequestedName: "雏晶", SearchTerms: new[] { "雏晶" }),
            (Series: "优武", RequestedName: "乱属性水晶", SearchTerms: new[] { "乱属性水晶" }),
            (Series: "优武", RequestedName: "帕祖祖的羽毛", SearchTerms: new[] { "帕祖祖的羽毛" }),
            (Series: "优武", RequestedName: "结冰乱属性水晶", SearchTerms: new[] { "结冰乱属性水晶" }),
            (Series: "优武", RequestedName: "恒冰水晶", SearchTerms: new[] { "恒冰水晶" }),
            (Series: "优武", RequestedName: "娄希的冰片", SearchTerms: new[] { "娄希的冰片" }),
            (Series: "优武", RequestedName: "涌火水晶", SearchTerms: new[] { "涌火水晶" }),
            (Series: "优武", RequestedName: "彭忒西勒亚的火种", SearchTerms: new[] { "彭忒西勒亚的火种" }),
            (Series: "优武", RequestedName: "文理技能图鉴", SearchTerms: new[] { "文理技能图鉴" }),
            (Series: "优武", RequestedName: "丰水水晶", SearchTerms: new[] { "丰水水晶" }),
            (Series: "优武", RequestedName: "水晶龙之鳞", SearchTerms: new[] { "水晶龙之鳞" }),
            (Series: "优武", RequestedName: "优雷卡的断片", SearchTerms: new[] { "优雷卡的断片" }),
            (Series: "义武", RequestedName: "萨维奈灵鳞粉", SearchTerms: new[] { "萨维奈灵鳞粉" }),
            (Series: "义武", RequestedName: "烦恼的记忆晶块", SearchTerms: new[] { "烦恼的记忆晶块" }),
            (Series: "义武", RequestedName: "悲伤的记忆晶块", SearchTerms: new[] { "悲伤的记忆晶块" }),
            (Series: "义武", RequestedName: "恐惧的记忆晶块", SearchTerms: new[] { "恐惧的记忆晶块" }),
            (Series: "义武", RequestedName: "勇猛的记忆晶块", SearchTerms: new[] { "勇猛的记忆晶块" }),
            (Series: "义武", RequestedName: "厌恶的记忆晶块", SearchTerms: new[] { "厌恶的记忆晶块" }),
            (Series: "义武", RequestedName: "不祥的记忆晶块", SearchTerms: new[] { "不祥的记忆晶块" }),
            (Series: "义武", RequestedName: "忌讳的记忆晶块", SearchTerms: new[] { "忌讳的记忆晶块" }),
            (Series: "义武", RequestedName: "被丢掉的遗物", SearchTerms: new[] { "被丢掉的遗物" }),
            (Series: "义武", RequestedName: "超小型传动轴", SearchTerms: new[] { "超小型传动轴" }),
            (Series: "义武", RequestedName: "超小型弹簧", SearchTerms: new[] { "超小型弹簧" }),
            (Series: "义武", RequestedName: "激战的战斗记录：第一集", SearchTerms: new[] { "激战的战斗记录" }),
            (Series: "义武", RequestedName: "激战的战斗记录：第二集", SearchTerms: new[] { "激战的战斗记录" }),
            (Series: "义武", RequestedName: "沉重的记忆晶块", SearchTerms: new[] { "沉重的记忆晶块" }),
            (Series: "义武", RequestedName: "粗暴的记忆晶块", SearchTerms: new[] { "粗暴的记忆晶块" }),
            (Series: "义武", RequestedName: "光辉的激情晶块", SearchTerms: new[] { "光辉的激情晶块" }),
            (Series: "古武", RequestedName: "亚拉戈诗学神典石", SearchTerms: new[] { "亚拉戈诗学神典石" }),
            (Series: "古武", RequestedName: "叁型魔晶石", SearchTerms: new[] { "叁型魔晶石" }),
            (Series: "古武", RequestedName: "萨维奈灵药", SearchTerms: new[] { "萨维奈灵药" }),
            (Series: "古武", RequestedName: "十二魂晶", SearchTerms: new[] { "魂晶" }),
            (Series: "古武", RequestedName: "亚历山大石", SearchTerms: new[] { "亚历山大石" }),
            (Series: "古武", RequestedName: "拉札罕淬火油", SearchTerms: new[] { "淬火油" }),
            (Series: "古武", RequestedName: "黄道十二文书", SearchTerms: new[] { "黄道十二文书" }),
            (Series: "魂武", RequestedName: "发光水晶", SearchTerms: new[] { "发光水晶" }),
            (Series: "魂武", RequestedName: "魔法橡胶", SearchTerms: new[] { "魔法橡胶" }),
            (Series: "魂武", RequestedName: "快速硬化碳化油", SearchTerms: new[] { "快速硬化碳化油" }),
            (Series: "魂武", RequestedName: "神圣水", SearchTerms: new[] { "神圣水" }),
            (Series: "魂武", RequestedName: "高效古代附魔剂", SearchTerms: new[] { "高效古代附魔剂" }),
            (Series: "魂武", RequestedName: "亚拉戈绝灵油", SearchTerms: new[] { "绝灵油" }),
            (Series: "魂武", RequestedName: "水晶砂", SearchTerms: new[] { "水晶砂" }),
            (Series: "魂武", RequestedName: "硬灵性岩", SearchTerms: new[] { "硬灵性岩" }),
            (Series: "魂武", RequestedName: "古代附魔墨水", SearchTerms: new[] { "古代附魔墨水" }),
            (Series: "探查", RequestedName: "亚历山大石", SearchTerms: new[] { "亚历山大", "天球书卷" }),
            (Series: "探查", RequestedName: "发光水晶", SearchTerms: new[] { "发光", "发光的" }),
            (Series: "探查", RequestedName: "魔法橡胶", SearchTerms: new[] { "橡胶" }),
            (Series: "探查", RequestedName: "碳化油", SearchTerms: new[] { "碳化油", "硬化" }),
            (Series: "探查", RequestedName: "附魔剂", SearchTerms: new[] { "附魔剂", "高效率", "高效" }),
            (Series: "探查", RequestedName: "叁型魔晶石", SearchTerms: new[] { "叁型" }),
            (Series: "守护天节", RequestedName: "狰狞熊头套", SearchTerms: new[] { "狰狞熊头套" }),
            (Series: "守护天节", RequestedName: "狰狞熊服", SearchTerms: new[] { "狰狞熊服" }),
            (Series: "守护天节", RequestedName: "魔法棱晶（南瓜头）", SearchTerms: new[] { "魔法棱晶", "南瓜头" }),
            (Series: "守护天节", RequestedName: "瞪眼守夜菇", SearchTerms: new[] { "瞪眼守夜菇" }),
            (Series: "守护天节", RequestedName: "狂笑守夜菇", SearchTerms: new[] { "狂笑守夜菇" }),
            (Series: "守护天节", RequestedName: "守夜鬼魂小车", SearchTerms: new[] { "守夜鬼魂小车" }),
            (Series: "守护天节", RequestedName: "守护天节海报2017", SearchTerms: new[] { "守护天节海报", "2017" }),
            (Series: "守护天节", RequestedName: "守护天节海报2025-2", SearchTerms: new[] { "守护天节海报", "2025" }),
            (Series: "守护天节", RequestedName: "守护天节桌面海报2025-2", SearchTerms: new[] { "桌面海报", "2025" }),
        };

        try
        {
            var items = DalamudApi.DataManager.GetExcelSheet<Item>()
                .Where(item => item.RowId > 0 && !string.IsNullOrWhiteSpace(item.Name.ExtractText()))
                .ToArray();
            var lines = new List<string>
            {
                "# Series|RequestedName|Item.RowId|ClientItemName|MatchType",
            };
            var found = 0;
            var missing = 0;

            foreach (var target in targets)
            {
                var exact = items
                    .Where(item => string.Equals(item.Name.ExtractText(), target.RequestedName, StringComparison.Ordinal))
                    .ToArray();
                var matches = exact.Length > 0
                    ? exact.Select(item => (Item: item, MatchType: "EXACT")).ToArray()
                    : items
                        .Where(item => target.SearchTerms.Any(term => item.Name.ExtractText().Contains(term, StringComparison.Ordinal)))
                        .Select(item => (Item: item, MatchType: "CANDIDATE"))
                        .ToArray();

                if (matches.Length == 0)
                {
                    missing++;
                    lines.Add($"{target.Series}|{target.RequestedName}|MISSING||");
                    continue;
                }

                found++;
                foreach (var match in matches)
                {
                    lines.Add($"{target.Series}|{target.RequestedName}|{match.Item.RowId}|{match.Item.Name.ExtractText()}|{match.MatchType}");
                }
            }

            var output = string.Join(Environment.NewLine, lines);
            var path = Path.Combine(DalamudApi.PluginInterface.GetPluginConfigDirectory(), "pity-item-ids.txt");
            File.WriteAllText(path, output);
            ImGui.SetClipboardText(output);
            PrintChat($"已导出低保 Item.RowId：目标 {targets.Length}，匹配 {found}，未匹配 {missing}。结果已复制，文件：{path}");
        }
        catch (Exception ex)
        {
            DalamudApi.Log.Error(ex, "Failed to export pity item IDs.");
            PrintChat($"导出低保 Item.RowId 失败：{ex.Message}");
        }
    }

    private static void ExportDutyTerritoryIds()
    {
        try
        {
            var duties = new List<(string Source, string Key, string Name)>();
            duties.AddRange(ZodiacGuide.AnimusBooks
                .SelectMany(book => book.Duties.Select(duty => ($"古武黄道文书:{book.Name}", duty.Key, duty.Name))));
            duties.AddRange(ZodiacGuide.ZodiacZodiacDutyGroups
                .SelectMany(group => group.Duties.Select((name, index) => ($"黄道武器:{group.Name}", $"{group.Key}-{index + 1}", name))));
            duties.AddRange(PhantomWeaponGuide.SecretDutyGroups
                .SelectMany(group => group.Duties.Select(duty => ($"幻武秘影:{group.Name}", duty.Key, duty.Name))));

            var rows = DalamudApi.DataManager.GetExcelSheet<ContentFinderCondition>()
                .Where(row => row.RowId != 0 && row.TerritoryType.RowId != 0 && !string.IsNullOrWhiteSpace(row.Name.ExtractText()))
                .Select(row => new
                {
                    ContentFinderCondition = row.RowId,
                    TerritoryType = row.TerritoryType.RowId,
                    Name = row.Name.ExtractText(),
                    NormalizedName = NormalizeDutyName(row.Name.ExtractText()),
                })
                .ToArray();

            var lines = new List<string>
            {
                "# Source|Key|DeclaredName|ContentFinderCondition.RowId|ContentFinderCondition.Name|TerritoryType.RowId|Status",
            };
            var matched = 0;
            var missing = 0;

            foreach (var duty in duties)
            {
                var matches = rows
                    .Where(row => row.NormalizedName.Equals(NormalizeDutyName(duty.Name), StringComparison.Ordinal))
                    .ToArray();
                if (matches.Length == 0)
                {
                    missing++;
                    lines.Add($"{duty.Source}|{duty.Key}|{duty.Name}|MISSING|||未匹配");
                    continue;
                }

                matched++;
                foreach (var match in matches)
                {
                    lines.Add($"{duty.Source}|{duty.Key}|{duty.Name}|{match.ContentFinderCondition}|{match.Name}|{match.TerritoryType}|EXACT");
                }
            }

            var output = string.Join(Environment.NewLine, lines);
            var path = Path.Combine(DalamudApi.PluginInterface.GetPluginConfigDirectory(), "duty-territory-ids.txt");
            File.WriteAllText(path, output);
            ImGui.SetClipboardText(output);
            PrintChat($"已导出副本 TerritoryType：目标 {duties.Count}，匹配 {matched}，未匹配 {missing}。结果已复制，文件：{path}");
        }
        catch (Exception ex)
        {
            DalamudApi.Log.Error(ex, "Failed to export duty territory IDs.");
            PrintChat($"导出副本 TerritoryType 失败：{ex.Message}");
        }
    }

    private static string NormalizeDutyName(string name)
        => new(name.Where(character => !char.IsWhiteSpace(character) && character is not '·' and not '：' and not ':').ToArray());

    private static string NormalizeAchievementName(string name)
        => name.Trim().Replace('・', '·');

    private static void ExportAchievementIds()
    {
        try
        {
            using var stream = typeof(PluginUI).Assembly.GetManifestResourceStream("Phantom.Achievements");
            if (stream == null)
            {
                PrintChat("导出成就 ID 失败：找不到内置成就映射文件。 ");
                return;
            }

            using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            var rows = ParseCsv(reader.ReadToEnd());
            if (rows.Count < 2)
            {
                PrintChat("导出成就 ID 失败：成就映射文件为空。 ");
                return;
            }

            var header = rows[0];
            var sheetIndex = header.IndexOf("Sheet");
            var rowIndex = header.IndexOf("Row");
            var columnIndexes = header
                .Select((name, index) => (name, index))
                .Where(entry => entry.name.StartsWith("Column", StringComparison.Ordinal))
                .Select(entry => entry.index)
                .ToArray();
            var achievementsByName = DalamudApi.DataManager.GetExcelSheet<Achievement>()
                .Where(achievement => achievement.RowId != 0 && !string.IsNullOrWhiteSpace(achievement.Name.ExtractText()))
                .GroupBy(achievement => NormalizeAchievementName(achievement.Name.ExtractText()), StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => group.ToArray(), StringComparer.Ordinal);

            var lines = new List<string>
            {
                "# Series|JobName|Stage|AchievementName|Achievement.RowId|Status",
            };
            var matched = 0;
            var missing = 0;
            var skipped = 0;

            foreach (var sheetRows in rows.Skip(1).GroupBy(row => GetCell(row, sheetIndex), StringComparer.Ordinal))
            {
                var titleRow = sheetRows.FirstOrDefault(row => string.IsNullOrWhiteSpace(GetCell(row, columnIndexes.FirstOrDefault())))
                    ?? sheetRows.FirstOrDefault();
                if (titleRow == null)
                {
                    continue;
                }

                var stages = sheetRows
                    .Where(row => !string.IsNullOrWhiteSpace(GetCell(row, columnIndexes.FirstOrDefault())))
                    .ToDictionary(row => GetCell(row, rowIndex), row => GetCell(row, columnIndexes.FirstOrDefault()), StringComparer.Ordinal);
                foreach (var columnIndex in columnIndexes.Skip(1))
                {
                    var jobName = GetCell(titleRow, columnIndex);
                    if (string.IsNullOrWhiteSpace(jobName))
                    {
                        continue;
                    }

                    foreach (var row in sheetRows)
                    {
                        var stage = GetCell(row, columnIndexes.FirstOrDefault());
                        var achievementName = GetCell(row, columnIndex);
                        if (string.IsNullOrWhiteSpace(stage) || string.IsNullOrWhiteSpace(achievementName))
                        {
                            continue;
                        }

                        if (achievementName.Equals("无对应成就", StringComparison.Ordinal))
                        {
                            skipped++;
                            continue;
                        }

                        if (!achievementsByName.TryGetValue(NormalizeAchievementName(achievementName), out var matches))
                        {
                            missing++;
                            lines.Add($"{sheetRows.Key}|{jobName}|{stage}|{achievementName}|MISSING|未匹配");
                            continue;
                        }

                        matched++;
                        foreach (var achievement in matches)
                        {
                            lines.Add($"{sheetRows.Key}|{jobName}|{stage}|{achievementName}|{achievement.RowId}|EXACT");
                        }
                    }
                }
            }

            var output = string.Join(Environment.NewLine, lines);
            var path = Path.Combine(DalamudApi.PluginInterface.GetPluginConfigDirectory(), "achievement-ids.txt");
            File.WriteAllText(path, output);
            ImGui.SetClipboardText(output);
            PrintChat($"已导出成就 ID：匹配 {matched}，未匹配 {missing}，无对应成就 {skipped}。结果已复制，文件：{path}");
        }
        catch (Exception ex)
        {
            DalamudApi.Log.Error(ex, "Failed to export achievement IDs.");
            PrintChat($"导出成就 ID 失败：{ex.Message}");
        }
    }

    private static List<string[]> ParseCsv(string content)
    {
        var rows = new List<string[]>();
        var row = new List<string>();
        var field = new StringBuilder();
        var quoted = false;
        for (var index = 0; index < content.Length; index++)
        {
            var character = content[index];
            if (character == '"')
            {
                if (quoted && index + 1 < content.Length && content[index + 1] == '"')
                {
                    field.Append('"');
                    index++;
                }
                else
                {
                    quoted = !quoted;
                }
            }
            else if (character == ',' && !quoted)
            {
                row.Add(field.ToString());
                field.Clear();
            }
            else if ((character == '\n' || character == '\r') && !quoted)
            {
                if (character == '\r' && index + 1 < content.Length && content[index + 1] == '\n') index++;
                row.Add(field.ToString());
                field.Clear();
                rows.Add(row.ToArray());
                row.Clear();
            }
            else
            {
                field.Append(character);
            }
        }

        if (field.Length > 0 || row.Count > 0)
        {
            row.Add(field.ToString());
            rows.Add(row.ToArray());
        }

        return rows;
    }

    private static string GetCell(IReadOnlyList<string> row, int index)
        => index >= 0 && index < row.Count ? row[index].Trim() : string.Empty;

    private unsafe void DrawBackpackOrganizer()
    {
        ImGui.Spacing();
        ImGui.Separator();
        ImGui.TextColored(new Vector4(0.58f, 0.86f, 0.90f, 1f), "整理背包");
        ImGui.TextDisabled("按 itemid 选择物品，优先合并到鞍囊已有的同物品、同品质未满堆。");

        if (ImGui.Button("选择物品##backpack-organizer-select"))
        {
            backpackOrganizeItems = ReadBackpackItemSummaries();
            backpackOrganizeSearch = string.Empty;
            ImGui.OpenPopup("backpack-organizer-items");
        }

        ImGui.SameLine();
        var organizerWasRunning = backpackOrganizerRunning;
        if (organizerWasRunning)
        {
            ImGui.BeginDisabled();
        }
        if (ImGui.Button(organizerWasRunning ? "整理中...##backpack-organizer-run" : "整理背包##backpack-organizer-run"))
        {
            OrganizeBackpack();
        }
        if (organizerWasRunning)
        {
            ImGui.EndDisabled();
        }

        ImGui.SameLine();
        ImGui.TextDisabled($"已选择 {configuration.BackpackOrganizeItemIds.Count} 种");

        ImGui.SetNextWindowSize(new Vector2(480f, 420f), ImGuiCond.Appearing);
        ImGui.SetNextWindowSizeConstraints(new Vector2(360f, 260f), new Vector2(560f, 520f));
        if (!ImGui.BeginPopup("backpack-organizer-items"))
        {
            return;
        }

        ImGui.SetNextItemWidth(300f);
        ImGui.InputText("搜索名称##backpack-organizer-search", ref backpackOrganizeSearch, 128);
        ImGui.Separator();
        if (ImGui.BeginChild("backpack-organizer-item-list", new Vector2(0f, 0f), false))
        {
            foreach (var item in backpackOrganizeItems
                .OrderByDescending(item => configuration.BackpackOrganizeItemIds.Contains(item.ItemId))
                .ThenBy(item => item.Name, StringComparer.Ordinal))
            {
                if (!string.IsNullOrWhiteSpace(backpackOrganizeSearch)
                    && !item.Name.Contains(backpackOrganizeSearch, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var selected = configuration.BackpackOrganizeItemIds.Contains(item.ItemId);
                if (ImGui.Checkbox($"{item.Name} ({item.Quantity})##item-{item.ItemId}", ref selected))
                {
                    if (selected)
                    {
                        configuration.BackpackOrganizeItemIds.Add(item.ItemId);
                    }
                    else
                    {
                        configuration.BackpackOrganizeItemIds.Remove(item.ItemId);
                    }

                    configuration.Save();
                }

                ImGui.SameLine();
                ImGui.TextDisabled($"ID: {item.ItemId}");
            }

            if (backpackOrganizeItems.Count == 0)
            {
                ImGui.TextDisabled("当前背包没有物品。");
            }

        }
        ImGui.EndChild();

        ImGui.EndPopup();
    }

    private unsafe List<BackpackItemSummary> ReadBackpackItemSummaries()
    {
        var summaries = new Dictionary<uint, (string Name, int Quantity)>();
        var inventoryManager = InventoryManager.Instance();
        if (inventoryManager == null)
        {
            return new List<BackpackItemSummary>();
        }

        var items = DalamudApi.DataManager.GetExcelSheet<Item>();
        foreach (var inventoryType in BackpackOrganizeSources)
        {
            var container = inventoryManager->GetInventoryContainer(inventoryType);
            if (container == null)
            {
                continue;
            }

            for (var index = 0; index < container->Size; index++)
            {
                var slot = container->GetInventorySlot(index);
                var itemId = NormalizeItemId(slot->ItemId);
                if (itemId == 0 || !items.TryGetRow(itemId, out var item))
                {
                    continue;
                }

                var name = item.Name.ExtractText();
                summaries.TryGetValue(itemId, out var summary);
                summaries[itemId] = (name, summary.Quantity + slot->Quantity);
            }
        }

        return summaries
            .OrderBy(entry => entry.Value.Name, StringComparer.Ordinal)
            .Select(entry => new BackpackItemSummary(entry.Key, entry.Value.Name, entry.Value.Quantity))
            .ToList();
    }

    private unsafe void OrganizeBackpack()
    {
        if (configuration.BackpackOrganizeItemIds.Count == 0)
        {
            PrintChat("请先选择要整理的物品。");
            return;
        }

        var inventoryManager = InventoryManager.Instance();
        if (inventoryManager == null)
        {
            PrintChat("无法访问当前背包。");
            return;
        }

        backpackMovedByItem.Clear();
        backpackSkippedItemIds.Clear();
        pendingBackpackMove = null;
        backpackOrganizerRunning = true;
        backpackOrganizerStartedUtc = DateTime.UtcNow;
        backpackOrganizerReadyUtc = DateTime.UtcNow + TimeSpan.FromSeconds(1);
        backpackOrganizerWaitingForSaddlebagWindow = !IsSaddlebagWindowOpen();
        backpackOrganizerWaitingForSaddlebag = !BackpackOrganizeTargets.Any(targetType => IsInventoryContainerLoaded(inventoryManager, targetType));
        if (backpackOrganizerWaitingForSaddlebagWindow)
        {
            try
            {
                DalamudApi.Commands.ProcessCommand("/陆行鸟鞍囊");
                PrintChat("正在打开陆行鸟鞍囊；加载完成后会自动开始整理。");
            }
            catch (Exception ex)
            {
                FinishBackpackOrganizer($"无法打开陆行鸟鞍囊，整理已停止：{ex.Message}");
                return;
            }
        }
        else
        {
            PrintChat("开始整理背包。请保持陆行鸟鞍囊开启，插件会逐件确认服务器移动结果。");
        }

        ProcessBackpackOrganizer();
    }

    private unsafe void ProcessBackpackOrganizer()
    {
        if (!backpackOrganizerRunning)
        {
            return;
        }

        var inventoryManager = InventoryManager.Instance();
        if (inventoryManager == null)
        {
            FinishBackpackOrganizer("无法访问当前背包，整理已停止。");
            return;
        }

        var saddlebagWindowOpen = IsSaddlebagWindowOpen();
        var saddlebagLoaded = BackpackOrganizeTargets.Any(targetType => IsInventoryContainerLoaded(inventoryManager, targetType));
        if (!saddlebagWindowOpen || !saddlebagLoaded)
        {
            if ((backpackOrganizerWaitingForSaddlebagWindow || backpackOrganizerWaitingForSaddlebag)
                && DateTime.UtcNow - backpackOrganizerStartedUtc < TimeSpan.FromSeconds(10))
            {
                return;
            }

            FinishBackpackOrganizer(backpackOrganizerWaitingForSaddlebagWindow
                ? "等待陆行鸟鞍囊窗口打开超时，整理已停止。"
                : "陆行鸟鞍囊已关闭或未加载，整理已停止。");
            return;
        }

        if (backpackOrganizerWaitingForSaddlebagWindow || backpackOrganizerWaitingForSaddlebag)
        {
            backpackOrganizerWaitingForSaddlebagWindow = false;
            backpackOrganizerWaitingForSaddlebag = false;
            backpackOrganizerReadyUtc = DateTime.UtcNow + TimeSpan.FromSeconds(1);
            PrintChat("陆行鸟鞍囊已打开并加载，开始逐件整理。请保持鞍囊开启。");
            return;
        }

        if (DateTime.UtcNow < backpackOrganizerReadyUtc)
        {
            return;
        }

        if (pendingBackpackMove is { } pending)
        {
            var source = inventoryManager->GetInventoryContainer(pending.SourceType);
            var target = inventoryManager->GetInventoryContainer(pending.TargetType);
            if (source == null || target == null || !source->IsLoaded || !target->IsLoaded)
            {
                FinishBackpackOrganizer("背包或鞍囊数据已卸载，整理已停止。");
                return;
            }

            var sourceItem = source->GetInventorySlot(pending.SourceSlot);
            var targetItem = target->GetInventorySlot(pending.TargetSlot);
            var sourceQuantity = sourceItem->ItemId == pending.RawItemId ? sourceItem->Quantity : 0;
            var targetQuantity = targetItem->ItemId == pending.RawItemId ? targetItem->Quantity : 0;
            var sourceReduced = Math.Max(0, pending.SourceQuantity - sourceQuantity);
            var targetIncreased = Math.Max(0, targetQuantity - pending.TargetQuantity);
            var confirmedMoved = Math.Min(sourceReduced, targetIncreased);

            if (confirmedMoved > 0)
            {
                var confirmedUtc = pending.ConfirmedUtc ?? DateTime.UtcNow;
                if (DateTime.UtcNow - confirmedUtc >= TimeSpan.FromMilliseconds(250))
                {
                    backpackMovedByItem[pending.ItemId] = backpackMovedByItem.GetValueOrDefault(pending.ItemId) + confirmedMoved;
                    pendingBackpackMove = null;
                }
                else if (!pending.ConfirmedUtc.HasValue)
                {
                    pendingBackpackMove = pending with { ConfirmedUtc = confirmedUtc };
                }

                return;
            }

            if (sourceReduced > 0)
            {
                var sourceChangedUtc = pending.SourceChangedUtc ?? DateTime.UtcNow;
                if (DateTime.UtcNow - sourceChangedUtc >= TimeSpan.FromMilliseconds(750))
                {
                    backpackMovedByItem[pending.ItemId] = backpackMovedByItem.GetValueOrDefault(pending.ItemId) + sourceReduced;
                    pendingBackpackMove = null;
                }
                else if (!pending.SourceChangedUtc.HasValue || pending.SourceReducedQuantity != sourceReduced)
                {
                    pendingBackpackMove = pending with
                    {
                        SourceChangedUtc = DateTime.UtcNow,
                        SourceReducedQuantity = sourceReduced,
                    };
                }

                return;
            }

            if (pending.SourceChangedUtc.HasValue)
            {
                pendingBackpackMove = pending with { SourceChangedUtc = null, SourceReducedQuantity = 0 };
            }

            if (DateTime.UtcNow - pending.StartedUtc >= TimeSpan.FromSeconds(8))
            {
                var name = GetBackpackOrganizerItemName(pending.ItemId);
                FinishBackpackOrganizer($"{name}（ID {pending.ItemId}）移动未获服务器确认，整理已停止。物品仍以服务器库存为准。");
            }

            return;
        }

        foreach (var sourceType in BackpackOrganizeSources)
        {
            var source = inventoryManager->GetInventoryContainer(sourceType);
            if (source == null || !source->IsLoaded)
            {
                continue;
            }

            for (var sourceSlot = 0; sourceSlot < source->Size; sourceSlot++)
            {
                var item = source->GetInventorySlot(sourceSlot);
                var itemId = NormalizeItemId(item->ItemId);
                if (itemId == 0 || !configuration.BackpackOrganizeItemIds.Contains(itemId))
                {
                    continue;
                }

                var stackSize = GetBackpackOrganizerStackSize(itemId);
                for (var targetPass = 0; targetPass < 2; targetPass++)
                {
                    foreach (var targetType in BackpackOrganizeTargets)
                    {
                        var target = inventoryManager->GetInventoryContainer(targetType);
                        if (target == null || !target->IsLoaded)
                        {
                            continue;
                        }

                        for (var targetSlot = 0; targetSlot < target->Size; targetSlot++)
                        {
                            var destination = target->GetInventorySlot(targetSlot);
                            var isPartialStack = destination->ItemId == item->ItemId && destination->Quantity < stackSize;
                            var isEmptySlot = destination->ItemId == 0;
                            if ((targetPass == 0 && !isPartialStack) || (targetPass == 1 && !isEmptySlot))
                            {
                                continue;
                            }

                            var sourceQuantity = item->Quantity;
                            var targetQuantity = destination->Quantity;
                            var result = inventoryManager->MoveItemSlot(
                                sourceType,
                                (ushort)sourceSlot,
                                targetType,
                                (ushort)targetSlot,
                                true);
                            if (result < 0)
                            {
                                var name = GetBackpackOrganizerItemName(itemId);
                                FinishBackpackOrganizer($"{name}（ID {itemId}）移动请求被客户端拒绝，整理已停止。");
                                return;
                            }

                            pendingBackpackMove = new PendingBackpackMove(
                                sourceType,
                                sourceSlot,
                                targetType,
                                targetSlot,
                                itemId,
                                item->ItemId,
                                sourceQuantity,
                                targetQuantity,
                                DateTime.UtcNow);
                            return;
                        }
                    }

                }

                backpackSkippedItemIds.Add(itemId);
            }
        }

        FinishBackpackOrganizer(null);
    }

    private unsafe void FinishBackpackOrganizer(string? error)
    {
        backpackOrganizerRunning = false;
        backpackOrganizerWaitingForSaddlebag = false;
        backpackOrganizerWaitingForSaddlebagWindow = false;
        pendingBackpackMove = null;
        var summaries = ReadBackpackItemSummaries().ToDictionary(item => item.ItemId);
        foreach (var itemId in backpackMovedByItem.Keys.OrderBy(GetBackpackOrganizerItemName, StringComparer.Ordinal))
        {
            backpackMovedByItem.TryGetValue(itemId, out var moved);
            summaries.TryGetValue(itemId, out var left);
            var name = GetBackpackOrganizerItemName(itemId);
            var remaining = string.IsNullOrWhiteSpace(error) ? (left?.Quantity ?? 0).ToString() : "未确认";
            PrintChat($"{name}（ID {itemId}）：已确认转移 {moved}，背包剩余 {remaining}");
        }

        if (!string.IsNullOrWhiteSpace(error))
        {
            PrintChat(error);
        }
        else
        {
            PrintChat($"整理背包完成：已移动 {backpackMovedByItem.Count} 种，跳过 {backpackSkippedItemIds.Count} 种。跳过项在鞍囊中没有可用空间，仍保留在普通背包。");
        }
    }

    private static unsafe bool IsSaddlebagWindowOpen()
    {
        var regular = (AtkUnitBase*)DalamudApi.GameGui.GetAddonByName("InventoryBuddy", 1).Address;
        var premium = (AtkUnitBase*)DalamudApi.GameGui.GetAddonByName("InventoryBuddy2", 1).Address;
        return (regular != null && regular->IsVisible)
            || (premium != null && premium->IsVisible);
    }

    private static unsafe bool IsInventoryContainerLoaded(InventoryManager* inventoryManager, InventoryType inventoryType)
    {
        var container = inventoryManager->GetInventoryContainer(inventoryType);
        return container != null && container->IsLoaded;
    }

    private static int GetBackpackOrganizerStackSize(uint itemId)
    {
        var items = DalamudApi.DataManager.GetExcelSheet<Item>();
        return items.TryGetRow(itemId, out var item) ? (int)Math.Max(1u, item.StackSize) : 1;
    }

    private static string GetBackpackOrganizerItemName(uint itemId)
    {
        var items = DalamudApi.DataManager.GetExcelSheet<Item>();
        return items.TryGetRow(itemId, out var item) && !item.Name.IsEmpty
            ? item.Name.ExtractText()
            : "未知物品";
    }


    private static void DrawWikiButton(string label, string key, string url)
    {
        if (ImGui.Button($"{label}##open-wiki-{key}"))
        {
            OpenUrl(url);
        }
    }

    private static void OpenUrl(string url, string openedMessage = "已打开 Wiki。", string actionName = "打开 Wiki")
    {
        try
        {
            Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
            PrintChat(openedMessage);
        }
        catch (Exception ex)
        {
            PrintChat($"{actionName}失败: {ex.Message}");
        }
    }

    private static void PrintChat(string message)
    {
        try
        {
            if (message.StartsWith("DEBUG ", StringComparison.Ordinal))
            {
                message = $"[DEBUG] {message[6..]}";
            }

            DalamudApi.ChatGui.Print(new Dalamud.Game.Text.XivChatEntry
            {
                Type = Dalamud.Game.Text.XivChatType.Echo,
                Message = new Dalamud.Game.Text.SeStringHandling.SeStringBuilder()
                    .AddUiForeground("[Phantom] ", 37)
                    .AddUiForeground(message, 24)
                    .Build(),
            });
        }
        catch (Exception ex)
        {
            DalamudApi.Log.Warning(ex, "Failed to print to chat.");
        }
    }

    private void PrintNavigationLog(string message)
    {
        if (!configuration.ShowNavigationLogs)
        {
            return;
        }

        PrintChat($"[导航日志] {message}");
    }

    private void DrawStage(
        PhantomWeaponStage stage,
        Dictionary<string, int>? progress = null,
        HashSet<string>? completedTasks = null)
    {
        progress ??= configuration.Progress;
        completedTasks ??= configuration.CompletedTasks;

        ImGui.TextUnformatted($"{stage.ItemLevel}  {stage.Quest}");
        ImGui.TextWrapped(stage.Summary);

        ImGui.Spacing();
        DrawTasks(stage, completedTasks);

        ImGui.Spacing();
        if (stage.Key != "secret")
        {
            DrawRequirements(stage, progress);
        }

        if (stage.Key == "zodiac-zodiac" && completedTasks != configuration.CompletedTasks)
        {
            DrawZodiacZodiacDuties(completedTasks);
        }

        if (stage.RepeatableRewards.Count > 0)
        {
            ImGui.Spacing();
            DrawRewards(stage);
        }

        if (stage.Key == "secret")
        {
            ImGui.Spacing();
            DrawSecretTargets();
            ImGui.Spacing();
            DrawSecretDuties(stage);
        }

        if (stage.Notes.Count > 0)
        {
            ImGui.Spacing();
            ImGui.TextUnformatted("补充说明");
            foreach (var note in stage.Notes)
            {
                ImGui.BulletText(note);
            }
        }
    }

    private void DrawTasks(PhantomWeaponStage stage, HashSet<string> completedTasks)
    {
        if (stage.Tasks.Count == 0)
        {
            return;
        }

        ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(1f, 0.82f, 0.18f, 1f));
        ImGui.TextUnformatted("*** 仅需完成一次的流程 ***");
        ImGui.PopStyleColor();
        ImGui.SameLine();
        ImGui.TextDisabled("完成后通常对后续同阶段武器通用");

        foreach (var task in stage.Tasks)
        {
            var done = completedTasks.Contains(task.Key);
            if (ImGui.Checkbox($"[仅一次] {task.Name}##{task.Key}", ref done))
            {
                if (done)
                {
                    completedTasks.Add(task.Key);
                }
                else
                {
                    completedTasks.Remove(task.Key);
                }

                configuration.Save();
            }

            ImGui.TextWrapped(task.Detail);
        }
    }

    private void DrawZodiacZodiacDuties(HashSet<string> completedObjectives)
    {
        ImGui.Spacing();
        ImGui.TextUnformatted("黄道武器四任务副本");
        ImGui.TextDisabled("四条任务各需完成 4 个指定副本；勾选状态按当前角色、当前职业保存。每行可直接请求 AutoDuty 执行一次。");

        foreach (var group in ZodiacGuide.ZodiacZodiacDutyGroups)
        {
            var completed = group.Duties
                .Select((_, index) => $"{group.Key}-{index + 1}")
                .Count(completedObjectives.Contains);
            if (!ImGui.CollapsingHeader($"{group.Name} ({completed}/{group.Duties.Count})##{group.Key}", ImGuiTreeNodeFlags.DefaultOpen))
            {
                continue;
            }

            if (ImGui.BeginTable($"{group.Key}-duties", 3, ImGuiTableFlags.Borders | ImGuiTableFlags.RowBg | ImGuiTableFlags.SizingStretchProp))
            {
                ImGui.TableSetupColumn("完成", ImGuiTableColumnFlags.WidthFixed, 56f);
                ImGui.TableSetupColumn("副本", ImGuiTableColumnFlags.WidthStretch);
                ImGui.TableSetupColumn("操作", ImGuiTableColumnFlags.WidthFixed, 76f);
                ImGui.TableHeadersRow();
                for (var index = 0; index < group.Duties.Count; index++)
                {
                    var key = $"{group.Key}-{index + 1}";
                    var done = completedObjectives.Contains(key);
                    ImGui.TableNextRow();
                    ImGui.TableNextColumn();
                    if (ImGui.Checkbox($"##{key}", ref done))
                    {
                        if (done) completedObjectives.Add(key); else completedObjectives.Remove(key);
                        configuration.Save();
                    }

                    ImGui.TableNextColumn();
                    ImGui.TextWrapped(group.Duties[index]);
                    ImGui.TableNextColumn();
                    if (ImGui.SmallButton($"AD执行##{key}-ad"))
                    {
                        autoDuty.Run(group.Duties[index]);
                    }
                }
                ImGui.EndTable();
            }
        }
    }

    private void DrawRequirements(PhantomWeaponStage stage, Dictionary<string, int> progress)
    {
        ImGui.TextUnformatted("材料与进度");
        if (ImGui.BeginTable($"requirements-{stage.Key}", 3, ImGuiTableFlags.Borders | ImGuiTableFlags.RowBg | ImGuiTableFlags.SizingStretchProp))
        {
            ImGui.TableSetupColumn("项目", ImGuiTableColumnFlags.WidthStretch, 1.6f);
            ImGui.TableSetupColumn("进度", ImGuiTableColumnFlags.WidthFixed, 160);
            ImGui.TableSetupColumn("来源", ImGuiTableColumnFlags.WidthStretch, 2.2f);
            ImGui.TableHeadersRow();

            foreach (var requirement in stage.Requirements)
            {
                DrawRequirementRow(requirement, progress);
            }

            ImGui.EndTable();
        }
    }

    private void DrawSecretDuties(PhantomWeaponStage stage)
    {
        _ = stage;
        if (PhantomWeaponGuide.SecretDutyGroups.Count == 0)
        {
            return;
        }

        ImGui.TextUnformatted("秘影迷宫/讨伐任务");
        ImGui.SameLine();
        var showDuties = configuration.ShowSecretDutiesInFloatingWindow;
        if (DrawFloatingVisibilityCheckbox("##secret-duty-floating-toggle", ref showDuties))
        {
            configuration.ShowSecretDutiesInFloatingWindow = showDuties;
            configuration.Save();
        }
        foreach (var group in PhantomWeaponGuide.SecretDutyGroups)
        {
            var completed = group.Duties.Count(duty => configuration.CompletedTasks.Contains(duty.Key));
            var total = group.Duties.Count;
            var header = completed == total
                ? $"{group.Name} 已全部完成（{completed}/{total}）"
                : $"{group.Name} ({completed}/{total})";
            if (!ImGui.CollapsingHeader($"{header}##{group.Key}"))
            {
                continue;
            }

            ImGui.ProgressBar(total == 0 ? 1f : (float)completed / total, new Vector2(-1, 0), $"{completed}/{total}");
            if (ImGui.BeginTable($"secret-duty-table-{group.Key}", 3, ImGuiTableFlags.Borders | ImGuiTableFlags.RowBg | ImGuiTableFlags.SizingStretchProp))
            {
                ImGui.TableSetupColumn("完成", ImGuiTableColumnFlags.WidthFixed, 56);
                ImGui.TableSetupColumn("指定迷宫/讨伐", ImGuiTableColumnFlags.WidthStretch, 1f);
                ImGui.TableSetupColumn("操作", ImGuiTableColumnFlags.WidthFixed, 76f);
                ImGui.TableHeadersRow();

                foreach (var duty in group.Duties)
                {
                    DrawSecretDutyRow(duty);
                }

                ImGui.EndTable();
            }
        }
    }

    private void DrawSecretDutyRow(PhantomWeaponDuty duty)
    {
        var done = configuration.CompletedTasks.Contains(duty.Key);
        ImGui.TableNextRow();
        ImGui.TableNextColumn();
        if (ImGui.Checkbox($"##secret-duty-{duty.Key}", ref done))
        {
            if (done)
            {
                configuration.CompletedTasks.Add(duty.Key);
            }
            else
            {
                configuration.CompletedTasks.Remove(duty.Key);
            }

            configuration.Save();
        }

        ImGui.TableNextColumn();
        ImGui.TextWrapped(duty.Name);
        ImGui.TableNextColumn();
        if (ImGui.SmallButton($"AD执行##secret-duty-ad-{duty.Key}"))
        {
            autoDuty.Run(duty.Name);
        }
    }

    private void DrawRequirementRow(PhantomWeaponRequirement requirement, Dictionary<string, int> progress)
    {
        var isZodiacBookProgress = requirement.Key == "zodiac-animus-books";
        var isZodiacZodiacProgress = requirement.Key == "zodiac-zodiac-quests";
        var current = isZodiacBookProgress ? GetCompletedZodiacBookCount()
            : isZodiacZodiacProgress ? GetCompletedZodiacZodiacQuestCount()
            : progress.GetValueOrDefault(requirement.Key);
        current = Math.Clamp(current, 0, requirement.Needed);

        ImGui.TableNextRow();
        ImGui.TableNextColumn();
        ImGui.TextWrapped(requirement.Name);

        ImGui.TableNextColumn();
        if (isZodiacBookProgress || isZodiacZodiacProgress)
        {
            ImGui.TextDisabled(isZodiacBookProgress ? "由下方文书完成状态自动计算" : "由下方四任务副本完成状态自动计算");
        }
        else
        {
            ImGui.SetNextItemWidth(-1);
            if (ImGui.InputInt($"##progress-{requirement.Key}", ref current, 1, Math.Max(10, requirement.Needed / 10)))
            {
                progress[requirement.Key] = Math.Clamp(current, 0, requirement.Needed);
                configuration.Save();
            }
        }

        var fraction = requirement.Needed == 0 ? 1f : Math.Clamp((float)current / requirement.Needed, 0f, 1f);
        ImGui.ProgressBar(fraction, new Vector2(-1, 0), $"{current}/{requirement.Needed}");

        ImGui.TableNextColumn();
        ImGui.TextWrapped($"剩余 {Math.Max(0, requirement.Needed - current)}。{requirement.Source}");
    }

    private int GetCompletedZodiacBookCount()
    {
        var characterKey = GetCurrentCharacterKey();
        return configuration.ZodiacProgressByCharacter.TryGetValue(characterKey, out var characterProgress)
            && characterProgress.Jobs.TryGetValue(configuration.SelectedZodiacJobKey, out var jobProgress)
            ? Math.Min(jobProgress.CompletedBooks.Count, ZodiacGuide.AnimusBooks.Count)
            : 0;
    }

    private int GetCompletedZodiacZodiacQuestCount()
    {
        var characterKey = GetCurrentCharacterKey();
        if (!configuration.ZodiacProgressByCharacter.TryGetValue(characterKey, out var characterProgress)
            || !characterProgress.Jobs.TryGetValue(configuration.SelectedZodiacJobKey, out var progress))
        {
            return 0;
        }

        return ZodiacGuide.ZodiacZodiacDutyGroups.Count(group =>
            group.Duties.Select((_, index) => $"{group.Key}-{index + 1}")
                .All(progress.CompletedObjectives.Contains));
    }

    private void DrawRewards(PhantomWeaponStage stage)
    {
        ImGui.TextUnformatted("可重复来源");
        if (ImGui.BeginTable($"rewards-{stage.Key}", 2, ImGuiTableFlags.Borders | ImGuiTableFlags.RowBg | ImGuiTableFlags.SizingStretchProp))
        {
            ImGui.TableSetupColumn("任务", ImGuiTableColumnFlags.WidthStretch, 2.4f);
            ImGui.TableSetupColumn("奖励数量", ImGuiTableColumnFlags.WidthStretch, 1f);
            ImGui.TableHeadersRow();

            foreach (var reward in stage.RepeatableRewards)
            {
                ImGui.TableNextRow();
                ImGui.TableNextColumn();
                ImGui.TextWrapped(reward.Activity);
                ImGui.TableNextColumn();
                ImGui.TextWrapped(reward.Reward);
            }

            ImGui.EndTable();
        }
    }

    private void DrawSecretTargets()
    {
        ImGui.TextUnformatted("秘影目标");
        ImGui.SameLine();
        var showTargets = configuration.ShowSecretTargetsInFloatingWindow;
        if (DrawFloatingVisibilityCheckbox("##secret-target-floating-toggle", ref showTargets))
        {
            configuration.ShowSecretTargetsInFloatingWindow = showTargets;
            configuration.Save();
        }
        ImGui.TextDisabled("导航会先尝试 Lifestream 传送到目标地图，再用 vnavmesh 前往坐标。坐标来自灰机 Wiki / xivdaily。 ");

        foreach (var group in PhantomWeaponGuide.SecretTargets.GroupBy(target => target.Zone))
        {
            var targets = group.ToArray();
            var completed = targets.Count(target => configuration.CompletedTasks.Contains(target.Key));
            var fateCount = GetSecretFateCount(targets[0].TerritoryType);
            var doneStr = completed == 4 && fateCount >= 5
                ? $"{group.Key} 已全部完成（{completed}/4, {Math.Min(fateCount, 5)}/5）"
                : $"{group.Key} ({completed}/4, {Math.Min(fateCount, 5)}/5)";
            if (!ImGui.CollapsingHeader($"{doneStr}##secret-zone-{group.Key}"))
            {
                continue;
            }

            ImGui.ProgressBar((completed + Math.Min(fateCount, 5)) / 9f, new Vector2(-1, 0), $"总进度 {completed + Math.Min(fateCount, 5)}/9（目标 {completed}/4，FATE {Math.Min(fateCount, 5)}/5）");

            ImGui.TextUnformatted("金牌 FATE");
            ImGui.SameLine();
            if (ImGui.SmallButton($"-##fate-minus-{targets[0].TerritoryType}"))
            {
                SetSecretFateCount(targets[0].TerritoryType, fateCount - 1);
            }

            ImGui.SameLine();
            ImGui.TextUnformatted($"{Math.Min(fateCount, 5)}/5");
            ImGui.SameLine();
            if (ImGui.SmallButton($"+##fate-plus-{targets[0].TerritoryType}"))
            {
                SetSecretFateCount(targets[0].TerritoryType, fateCount + 1);
            }

            if (ImGui.BeginTable($"secret-targets-{group.Key}", 4, ImGuiTableFlags.Borders | ImGuiTableFlags.RowBg | ImGuiTableFlags.SizingStretchProp))
            {
                ImGui.TableSetupColumn("完成", ImGuiTableColumnFlags.WidthFixed, 56);
                ImGui.TableSetupColumn("目标", ImGuiTableColumnFlags.WidthStretch, 1.2f);
                ImGui.TableSetupColumn("坐标", ImGuiTableColumnFlags.WidthFixed, 160);
                ImGui.TableSetupColumn("导航", ImGuiTableColumnFlags.WidthFixed, 90);
                ImGui.TableHeadersRow();

                foreach (var target in targets)
                {
                    DrawSecretTargetRow(target);
                }

                ImGui.EndTable();
            }
        }
    }

    private void DrawSecretTargetRow(PhantomWeaponTarget target)
    {
        ImGui.TableNextRow();

        ImGui.TableNextColumn();
        var done = configuration.CompletedTasks.Contains(target.Key);
        if (ImGui.Checkbox($"##done-{target.Key}", ref done))
        {
            if (done)
            {
                configuration.CompletedTasks.Add(target.Key);
            }
            else
            {
                configuration.CompletedTasks.Remove(target.Key);
            }

            configuration.Save();
        }

        ImGui.TableNextColumn();
        ImGui.TextUnformatted(target.Name);

        ImGui.TableNextColumn();
        ImGui.TextUnformatted(target.UseWorldCoords
            ? $"W:{target.WorldX:F1}, {target.WorldY:F1}, {target.WorldZ:F1}"
            : $"X:{target.MapX:F2} Y:{target.MapY:F2}");

        ImGui.TableNextColumn();
        if (ImGui.SmallButton($"导航##nav-{target.Key}"))
        {
            vnav.NavigateTo(target, configuration.UseFlightNavigation);
        }
    }

    private bool DrawFloatingVisibilityCheckbox(string id, ref bool value)
    {
        if (ImGui.Checkbox($"显示到悬浮窗{id}", ref value))
        {
            return true;
        }

        return false;
    }

    private void DrawFloatingObjectiveWindow()
    {
        if (!configuration.Enabled || !configuration.ShowFloatingObjectiveWindow)
        {
            return;
        }

        var territory = DalamudApi.ClientState.TerritoryType;
        var localTargets = PhantomWeaponGuide.SecretTargets
            .Where(target => target.TerritoryType == territory)
            .ToArray();

        PhantomWeaponTarget[] targets;
        if (configuration.FloatingManualMode)
        {
            targets = GetFloatingSecretTargets();
        }
        else if (localTargets.Length > 0)
        {
            targets = localTargets;
            if (configuration.FloatingSecretTerritoryType != territory)
            {
                configuration.FloatingSecretTerritoryType = territory;
                configuration.Save();
            }
        }
        else
        {
            targets = GetFloatingSecretTargets();
        }

        ImGui.SetNextWindowSize(new Vector2(400f, 420f), ImGuiCond.FirstUseEver);
        ImGui.SetNextWindowSizeConstraints(new Vector2(200f, 140f), new Vector2(float.MaxValue, float.MaxValue));
        var floatingOpen = configuration.ShowFloatingObjectiveWindow;
        if (!ImGui.Begin("肝武助手##floating-secret-targets", ref floatingOpen))
        {
            if (configuration.ShowFloatingObjectiveWindow != floatingOpen)
            {
                configuration.ShowFloatingObjectiveWindow = floatingOpen;
                configuration.Save();
            }

            ImGui.End();
            return;
        }

        if (configuration.ShowFloatingObjectiveWindow != floatingOpen)
        {
            configuration.ShowFloatingObjectiveWindow = floatingOpen;
            configuration.Save();
        }

        DrawFloatingContextMenuHint();

        if (configuration.ShowHuntAssistantInFloatingWindow)
        {
            DrawFloatingHuntAssistant();
            ImGui.Separator();
        }

        if (configuration.ShowAvailableFatesInFloatingWindow)
        {
            DrawFloatingAvailableFates();
            ImGui.Separator();
        }

        if (configuration.ShowHuntingLogInFloatingWindow)
        {
            DrawFloatingHuntingLog();
            ImGui.Separator();
        }

        if (configuration.ShowZodiacMonitorInFloatingWindow)
        {
            DrawFloatingZodiacMonitor();
            if (configuration.ShowSecretTargetsInFloatingWindow || configuration.ShowSecretDutiesInFloatingWindow || configuration.ShowEurekaMonitorInFloatingWindow)
            {
                ImGui.Separator();
            }
        }

        if (configuration.ShowEurekaMonitorInFloatingWindow)
        {
            DrawFloatingEurekaMonitor();
            if (configuration.ShowSecretTargetsInFloatingWindow || configuration.ShowSecretDutiesInFloatingWindow || configuration.ShowResistanceMonitorInFloatingWindow)
            {
                ImGui.Separator();
            }
        }

        if (configuration.ShowResistanceMonitorInFloatingWindow)
        {
            DrawFloatingResistanceMonitor();
            if (configuration.ShowSecretTargetsInFloatingWindow || configuration.ShowSecretDutiesInFloatingWindow)
            {
                ImGui.Separator();
            }
        }

        if (configuration.ShowSecretTargetsInFloatingWindow || configuration.ShowSecretDutiesInFloatingWindow)
        {
            DrawFloatingPhantomMonitor(targets, territory);
        }

        DrawFloatingContextMenu();
        ImGui.End();
    }

    private static void DrawFloatingContextMenuHint()
    {
        var label = "可右键打开功能菜单";
        var position = ImGui.GetCursorPos();
        var color = DateTime.Now.Minute switch
        {
            <= 15 => new Vector4(1f, 0.25f, 0.25f, 1f),
            <= 30 => new Vector4(1f, 0.85f, 0.15f, 1f),
            <= 45 => new Vector4(0.25f, 0.9f, 0.35f, 1f),
            _ => new Vector4(0.35f, 0.65f, 1f, 1f),
        };
        ImGui.PushStyleColor(ImGuiCol.Text, color);
        ImGui.TextUnformatted(label);
        ImGui.SetCursorPos(position + new Vector2(0.6f, 0f));
        ImGui.TextUnformatted(label);
        ImGui.PopStyleColor();
    }

    private void DrawFloatingZodiacMonitor()
    {
        var characterKey = GetCurrentCharacterKey();
        if (string.IsNullOrWhiteSpace(characterKey))
        {
            ImGui.TextDisabled("古武监控：未登录角色");
            return;
        }

        var selectedJob = RelicWeaponGuide.ZodiacWeaponJobs.FirstOrDefault(job => job.Key == configuration.FloatingZodiacJobKey)
            ?? RelicWeaponGuide.ZodiacWeaponJobs[0];
        var selectedStage = RelicWeaponGuide.ZodiacProgressStages.FirstOrDefault(stage => stage.Key == configuration.FloatingZodiacStageKey)
            ?? RelicWeaponGuide.ZodiacProgressStages[0];

        if (selectedJob.Key != configuration.FloatingZodiacJobKey)
        {
            configuration.FloatingZodiacJobKey = selectedJob.Key;
        }

        if (selectedStage.Key != configuration.FloatingZodiacStageKey)
        {
            configuration.FloatingZodiacStageKey = selectedStage.Key;
        }

        if (!configuration.ZodiacProgressByCharacter.TryGetValue(characterKey, out var characterProgress)
            || !characterProgress.Jobs.TryGetValue(selectedJob.Key, out var progress))
        {
            progress = new ZodiacJobProgress();
        }

        var monitorHeight = floatingZodiacMonitorOpen
            ? selectedStage.Key switch
            {
                "zodiac-animus" => GetFloatingCardHeight(9 + GetFloatingZodiacMonsterNavigationRows(progress)),
                "zodiac-atma" => GetFloatingCardHeight(7),
                "zodiac-zodiac" => GetFloatingCardHeight(8),
                _ => GetFloatingCardHeight(6),
            }
            : GetCollapsedFloatingCardHeight();
        if (ImGui.BeginChild("floating-zodiac-monitor", new Vector2(-1f, monitorHeight), true))
        {
            if (DrawFloatingMonitorHeaderButton("古武监控", "floating-zodiac-monitor-header", new Vector4(0.35f, 0.88f, 0.82f, 1f)))
            {
                floatingZodiacMonitorOpen = !floatingZodiacMonitorOpen;
            }

            if (ImGui.IsItemHovered())
            {
                ImGui.SetTooltip("古武监控\n显示当前角色和所选职业的古武阶段进度、下一步目标及可用导航。点击标题可折叠或展开卡片。");
            }

            ImGui.SameLine();
            ImGui.TextDisabled(floatingZodiacMonitorOpen ? "收起" : "展开");

            ImGui.SameLine();
            if (ImGui.SmallButton("加尔赞##floating-zodiac-navigate-jalzahn"))
            {
                NavigateToZodiacCoordinate("黑衣森林北部林区", new ZodiacCoordinate(29.8f, 19.7f));
            }

            ImGui.SameLine();
            if (ImGui.SmallButton("茱萨娜##floating-zodiac-navigate-gjusana"))
            {
                NavigateToZodiacCoordinate("摩杜纳", new ZodiacCoordinate(22.9f, 7.3f));
            }

            TrySameLineRight(GetButtonWidth("停止导航"));
            if (ImGui.SmallButton("停止导航##floating-zodiac-stop-navigation"))
            {
                vnav.Stop();
            }
            if (!floatingZodiacMonitorOpen)
            {
                ImGui.EndChild();
                return;
            }

            ImGui.SameLine();
            ImGui.TextDisabled($"{selectedJob.Name} · {selectedStage.Name}");

            var comboWidth = MathF.Max(120f, (ImGui.GetContentRegionAvail().X - ImGui.GetStyle().ItemSpacing.X) * 0.5f);
            ImGui.SetNextItemWidth(comboWidth);
            if (ImGui.BeginCombo("##floating-zodiac-job", selectedJob.Name))
            {
                foreach (var job in RelicWeaponGuide.ZodiacWeaponJobs)
                {
                    var active = job.Key == selectedJob.Key;
                    if (ImGui.Selectable($"{job.Name}##floating-zodiac-job-{job.Key}", active))
                    {
                        configuration.FloatingZodiacJobKey = job.Key;
                        configuration.Save();
                    }

                    if (active) ImGui.SetItemDefaultFocus();
                }

                ImGui.EndCombo();
            }

            if (ImGui.GetContentRegionAvail().X > comboWidth + ImGui.GetStyle().ItemSpacing.X)
            {
                ImGui.SameLine();
            }
            ImGui.SetNextItemWidth(comboWidth);
            if (ImGui.BeginCombo("##floating-zodiac-stage", selectedStage.Name))
            {
                foreach (var stage in RelicWeaponGuide.ZodiacProgressStages)
                {
                    var active = stage.Key == selectedStage.Key;
                    if (ImGui.Selectable($"{stage.Name}##floating-zodiac-stage-{stage.Key}", active))
                    {
                        configuration.FloatingZodiacStageKey = stage.Key;
                        configuration.Save();
                    }

                    if (active) ImGui.SetItemDefaultFocus();
                }

                ImGui.EndCombo();
            }

            DrawFloatingZodiacStageSummary(selectedStage.Key, progress);
        }

        ImGui.EndChild();
    }

    private void DrawFloatingEurekaMonitor()
        => DrawFloatingMaterialsMonitor(
            "eureka",
            "优武监控",
            "floating-eureka",
            RelicWeaponGuide.EurekaProgressStages,
            configuration.FloatingEurekaStageKey,
            key => configuration.FloatingEurekaStageKey = key,
            ref floatingEurekaMonitorOpen);

    private void DrawFloatingResistanceMonitor()
        => DrawFloatingMaterialsMonitor(
            "resistance",
            "义武监控",
            "floating-resistance",
            RelicWeaponGuide.ResistanceProgressStages,
            configuration.FloatingResistanceStageKey,
            key => configuration.FloatingResistanceStageKey = key,
            ref floatingResistanceMonitorOpen);

    private void DrawFloatingMaterialsMonitor(
        string seriesKey,
        string title,
        string idPrefix,
        IReadOnlyList<PhantomWeaponProgressStage> stages,
        string currentStageKey,
        Action<string> setStageKey,
        ref bool open)
    {
        const string allKey = "__all";
        var selectedStage = stages.FirstOrDefault(stage => stage.Key == currentStageKey);
        if (selectedStage == null && currentStageKey != allKey)
        {
            selectedStage = stages[0];
            setStageKey(selectedStage.Key);
        }

        var showAll = selectedStage == null || selectedStage.Key == allKey;
        var selectedLabel = showAll ? "总进度" : selectedStage!.Name;

        var items = PityItems.TryGetValue(seriesKey, out var allItems)
            ? (showAll
                ? allItems.ToArray()
                : allItems.Where(item => string.Equals(item.SourceLabel, selectedStage!.Key, StringComparison.Ordinal)).ToArray())
            : Array.Empty<PityItem>();
        var monitorHeight = open
            ? GetFloatingCardHeight(1 + Math.Max(items.Length, 1))
            : GetCollapsedFloatingCardHeight();
        if (ImGui.BeginChild($"{idPrefix}-monitor", new Vector2(-1f, monitorHeight), true, ImGuiWindowFlags.NoScrollbar))
        {
            if (DrawFloatingMonitorHeaderButton(title, $"{idPrefix}-monitor-header", new Vector4(0.35f, 0.88f, 0.82f, 1f)))
            {
                open = !open;
            }

            if (ImGui.IsItemHovered())
            {
                ImGui.SetTooltip($"{title}\n选择阶段后显示该阶段所需的材料数量；选择“总进度”显示全部材料。点击标题可折叠或展开卡片。");
            }

            ImGui.SameLine();
            ImGui.TextDisabled(open ? "收起" : "展开");
            if (!open)
            {
                ImGui.EndChild();
                return;
            }

            ImGui.SameLine();
            ImGui.TextDisabled(selectedLabel);

            TrySameLineRight(GetButtonWidth("同步"));
            if (ImGui.SmallButton($"同步##{idPrefix}-sync"))
            {
                SyncRelicSeries(seriesKey);
            }

            if (ImGui.IsItemHovered())
            {
                ImGui.SetTooltip("同步当前角色：扫描背包、兵装库、装备栏及已加载的雇员/鞍囊/投影台缓存。");
            }

            ImGui.SetNextItemWidth(-1f);
            if (ImGui.BeginCombo($"##{idPrefix}-stage", selectedLabel))
            {
                if (ImGui.Selectable($"总进度##{idPrefix}-stage-{allKey}", showAll))
                {
                    setStageKey(allKey);
                    configuration.Save();
                }

                if (showAll) ImGui.SetItemDefaultFocus();

                foreach (var stage in stages)
                {
                    var active = stage.Key == selectedStage?.Key;
                    if (ImGui.Selectable($"{stage.Name}##{idPrefix}-stage-{stage.Key}", active))
                    {
                        setStageKey(stage.Key);
                        configuration.Save();
                    }

                    if (active) ImGui.SetItemDefaultFocus();
                }

                ImGui.EndCombo();
            }

            if (items.Length == 0)
            {
                ImGui.TextDisabled("该阶段无材料。");
            }
            else
            {
                var quantities = GetLoadedItemQuantities(items.Select(item => item.ItemId));
                foreach (var item in items)
                {
                    var quantity = quantities.GetValueOrDefault(item.ItemId);
                    var stageKey = showAll ? item.SourceLabel : selectedStage!.Key;
                    var required = Math.Max(0, GetTotalWeaponCount(seriesKey) - GetCompletedWeaponCount(seriesKey, stageKey));
                    var need = item.Once ? item.Needed : required * item.Needed;
                    var complete = need > 0 && quantity >= need;
                    var color = complete ? new Vector4(0.54f, 0.94f, 0.76f, 1f) : new Vector4(0.88f, 0.90f, 0.94f, 1f);
                    ImGui.TextColored(color, $"{item.Name}：{quantity}/{need}");
                }
            }
        }

        ImGui.EndChild();
    }

    private void SyncRelicSeries(string seriesKey)
    {
        var characterKey = GetCurrentCharacterKey();
        if (characterKey.Length == 0)
        {
            return;
        }

        (IReadOnlyList<PhantomWeaponJob> Jobs, IReadOnlyList<PhantomWeaponProgressStage> Stages, IReadOnlyDictionary<(string JobKey, string StageKey), IReadOnlyList<Item>> Lookup)? data = seriesKey switch
        {
            "eureka" => (RelicWeaponGuide.EurekaWeaponJobs, RelicWeaponGuide.EurekaProgressStages, GetEurekaWeaponItemLookup()),
            "resistance" => (RelicWeaponGuide.ResistanceWeaponJobs, RelicWeaponGuide.ResistanceProgressStages, GetResistanceWeaponItemLookup()),
            _ => null,
        };
        if (data == null)
        {
            return;
        }

        SyncCurrentCharacterWeaponProgress(characterKey, seriesKey, data.Value.Jobs, data.Value.Stages, data.Value.Lookup);
    }

    private static bool DrawFloatingMonitorHeaderButton(string label, string id, Vector4 textColor)
    {
        var width = ImGui.CalcTextSize(label).X + ImGui.GetStyle().FramePadding.X * 2f;
        var hovered = ImGui.GetStyle().Colors[(int)ImGuiCol.ButtonHovered];
        var active = ImGui.GetStyle().Colors[(int)ImGuiCol.ButtonActive];
        ImGui.PushStyleColor(ImGuiCol.Text, textColor);
        ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(0f, 0f, 0f, 0f));
        ImGui.PushStyleColor(ImGuiCol.ButtonHovered, hovered with { W = 0.35f });
        ImGui.PushStyleColor(ImGuiCol.ButtonActive, active with { W = 0.5f });
        var clicked = ImGui.Button($"{label}##{id}", new Vector2(width, ImGui.GetFrameHeight()));
        ImGui.PopStyleColor(4);
        return clicked;
    }

    private static float GetCollapsedFloatingCardHeight()
        => ImGui.GetFrameHeightWithSpacing() + ImGui.GetStyle().WindowPadding.Y;

    private static float GetFloatingCardHeight(int contentRows)
        => GetCollapsedFloatingCardHeight()
           + ImGui.GetTextLineHeightWithSpacing() * contentRows
           + ImGui.GetStyle().WindowPadding.Y;

    private static float GetButtonWidth(string label)
        => ImGui.CalcTextSize(label).X + ImGui.GetStyle().FramePadding.X * 2f;

    private static void TrySameLineRight(float width)
    {
        var style = ImGui.GetStyle();
        var targetX = ImGui.GetWindowContentRegionMax().X - width;
        var nextX = ImGui.GetCursorPosX() + style.ItemSpacing.X;
        if (targetX > nextX)
        {
            ImGui.SameLine(targetX);
        }
    }

    private void DrawFloatingZodiacStageSummary(string stageKey, ZodiacJobProgress progress)
    {
        if (stageKey == "zodiac-atma")
        {
            var completed = ZodiacGuide.AtmaTerritories.Count(objective => progress.CompletedObjectives.Contains(objective.Key));
            ImGui.TextDisabled($"魂晶地区 FATE：{completed}/{ZodiacGuide.AtmaTerritories.Count}");
            ImGui.ProgressBar((float)completed / ZodiacGuide.AtmaTerritories.Count, new Vector2(-1f, 0f), $"{completed}/{ZodiacGuide.AtmaTerritories.Count}");
            var next = ZodiacGuide.AtmaTerritories.FirstOrDefault(objective => !progress.CompletedObjectives.Contains(objective.Key));
            DrawFloatingZodiacNextStep(
                next == null ? "魂晶阶段已完成" : $"前往 {next.Zone}，完成任意 FATE 获取{next.Name}",
                next == null ? null : () => vnav.TeleportToMap(next.Zone));
            return;
        }

        if (stageKey == "zodiac-animus")
        {
            var completed = Math.Min(progress.CompletedBooks.Count, ZodiacGuide.AnimusBooks.Count);
            ImGui.TextDisabled($"黄道十二文书：{completed}/{ZodiacGuide.AnimusBooks.Count}");
            ImGui.ProgressBar((float)completed / ZodiacGuide.AnimusBooks.Count, new Vector2(-1f, 0f), $"{completed}/{ZodiacGuide.AnimusBooks.Count}");
            var selectedBook = ZodiacGuide.AnimusBooks.FirstOrDefault(book => book.Key == progress.SelectedBookKey);
            if (selectedBook != null)
            {
                var targetCount = selectedBook.Monsters.Count + selectedBook.Duties.Count + selectedBook.Fates.Count + selectedBook.Leves.Count;
                var targetCompleted = selectedBook.Monsters.Count(objective => progress.CompletedObjectives.Contains(objective.Key))
                    + selectedBook.Duties.Count(objective => progress.CompletedObjectives.Contains(objective.Key))
                    + selectedBook.Fates.Count(objective => progress.CompletedObjectives.Contains(objective.Key))
                    + selectedBook.Leves.Count(objective => progress.CompletedObjectives.Contains(objective.Key));
                ImGui.TextDisabled($"当前文书：{selectedBook.Name} {targetCompleted}/{targetCount}");
                DrawFloatingZodiacNextBookStep(selectedBook, progress);
            }
            else
            {
                DrawFloatingZodiacNextStep("选择一本未完成的黄道十二文书", null);
            }

            return;
        }

        if (stageKey == "zodiac-zodiac")
        {
            DrawFloatingZodiacZodiacTasks(progress);
            return;
        }

        var stage = RelicWeaponGuide.Series["zodiac"].Stages.FirstOrDefault(candidate => candidate.Key == stageKey);
        if (stage == null)
        {
            return;
        }

        foreach (var requirement in stage.Requirements)
        {
            var current = progress.RequirementProgress.GetValueOrDefault(requirement.Key);
            ImGui.TextDisabled($"{requirement.Name}：{Math.Clamp(current, 0, requirement.Needed)}/{requirement.Needed}");
        }

        var nextTask = stage.Tasks.FirstOrDefault(task => !progress.CompletedObjectives.Contains(task.Key));
        if (nextTask != null)
        {
            DrawFloatingZodiacNextStep(nextTask.Name, null);
            return;
        }

        var nextRequirement = stage.Requirements.FirstOrDefault(requirement =>
            progress.RequirementProgress.GetValueOrDefault(requirement.Key) < requirement.Needed);
        DrawFloatingZodiacNextStep(nextRequirement == null
            ? "当前阶段已完成"
            : $"完成 {nextRequirement.Name}（{Math.Clamp(progress.RequirementProgress.GetValueOrDefault(nextRequirement.Key), 0, nextRequirement.Needed)}/{nextRequirement.Needed}）", null);
    }

    private void DrawFloatingZodiacZodiacTasks(ZodiacJobProgress progress)
    {
        var completedGroups = ZodiacGuide.ZodiacZodiacDutyGroups.Count(group =>
            group.Duties.Select((_, index) => $"{group.Key}-{index + 1}")
                .All(progress.CompletedObjectives.Contains));
        ImGui.TextDisabled($"黄道武器四任务：{completedGroups}/{ZodiacGuide.ZodiacZodiacDutyGroups.Count}");
        ImGui.ProgressBar((float)completedGroups / ZodiacGuide.ZodiacZodiacDutyGroups.Count, new Vector2(-1f, 0f), $"{completedGroups}/4");

        foreach (var group in ZodiacGuide.ZodiacZodiacDutyGroups)
        {
            var completed = group.Duties
                .Select((_, index) => $"{group.Key}-{index + 1}")
                .Count(progress.CompletedObjectives.Contains);
            ImGui.TextUnformatted($"{group.Name}  {completed}/{group.Duties.Count}");
            var nextIndex = Enumerable.Range(0, group.Duties.Count)
                .FirstOrDefault(index => !progress.CompletedObjectives.Contains($"{group.Key}-{index + 1}"), -1);
            if (nextIndex < 0)
            {
                ImGui.SameLine();
                ImGui.TextColored(new Vector4(0.42f, 0.88f, 0.58f, 1f), "完成");
                continue;
            }

            TrySameLineRight(GetButtonWidth("AD执行"));
            if (ImGui.SmallButton($"AD执行##floating-zodiac-zodiac-{group.Key}"))
            {
                autoDuty.Run(group.Duties[nextIndex]);
            }
            if (ImGui.IsItemHovered())
            {
                ImGui.SetTooltip($"下一个副本：{group.Duties[nextIndex]}");
            }
        }
    }

    private void DrawFloatingZodiacNextBookStep(ZodiacBookGuide book, ZodiacJobProgress progress)
    {
        var nextMonster = book.Monsters.FirstOrDefault(objective => !progress.CompletedObjectives.Contains(objective.Key));
        if (nextMonster != null)
        {
            var count = progress.RequirementProgress.GetValueOrDefault(nextMonster.Key);
            ImGui.TextColored(new Vector4(1f, 0.82f, 0.28f, 1f), "下一步");
            ImGui.Indent();
            ImGui.TextWrapped($"讨伐 {nextMonster.Name}（{Math.Clamp(count, 0, nextMonster.Needed)}/{nextMonster.Needed}）");
            DrawFloatingZodiacMonsterNavigation(nextMonster, progress);
            ImGui.Unindent();
            return;
        }

        var nextDuty = book.Duties.FirstOrDefault(objective => !progress.CompletedObjectives.Contains(objective.Key));
        if (nextDuty != null)
        {
            DrawFloatingZodiacNextStep($"完成副本：{nextDuty.Name}", () => autoDuty.Run(nextDuty.Name), "AD执行");
            return;
        }

        var nextFate = book.Fates.FirstOrDefault(objective => !progress.CompletedObjectives.Contains(objective.Key));
        if (nextFate != null)
        {
            DrawFloatingZodiacNextStep($"完成 FATE：{nextFate.Name}", () => NavigateToZodiacCoordinate(nextFate.Zone, nextFate.MapX > 0f ? new ZodiacCoordinate(nextFate.MapX, nextFate.MapY) : null));
            return;
        }

        var nextLeve = book.Leves.FirstOrDefault(objective => !progress.CompletedObjectives.Contains(objective.Key));
        DrawFloatingZodiacNextStep(
            nextLeve == null ? "当前文书已完成" : $"完成理符：[{FormatLeveType(nextLeve)}] {nextLeve.Name}",
            nextLeve == null || nextLeve.MapX <= 0f ? null : () => NavigateToZodiacCoordinate(nextLeve.Zone, new ZodiacCoordinate(nextLeve.MapX, nextLeve.MapY)));
    }

    private void NavigateToZodiacCoordinate(string zone, ZodiacCoordinate? coordinate)
    {
        if (coordinate == null)
        {
            vnav.TeleportToMap(zone);
            return;
        }

        vnav.NavigateToMapCoordinate(zone, coordinate.MapX, coordinate.MapY);
    }

    private void NavigateToZodiacMonster(ZodiacMonsterObjective objective)
    {
        var worldCoordinate = objective.WorldCoordinates?.FirstOrDefault();
        if (worldCoordinate != null)
        {
            vnav.NavigateToWorldCoordinate(objective.Zone, new Vector3(worldCoordinate.X, worldCoordinate.Y, worldCoordinate.Z));
            return;
        }

        if (objective.Zone == OuterLaNoscea)
        {
            vnav.NavigateToWorldCoordinate(objective.Zone, new Vector3(OuterLaNosceaMineEntrance.X, OuterLaNosceaMineEntrance.Y, OuterLaNosceaMineEntrance.Z));
            return;
        }

        NavigateToZodiacCoordinate(objective.Zone, objective.Coordinates?.FirstOrDefault());
    }

    private int GetFloatingZodiacMonsterNavigationRows(ZodiacJobProgress progress)
    {
        var book = ZodiacGuide.AnimusBooks.FirstOrDefault(candidate => candidate.Key == progress.SelectedBookKey);
        var monster = book?.Monsters.FirstOrDefault(objective => !progress.CompletedObjectives.Contains(objective.Key));
        var count = monster == null ? 0 : GetZodiacMonsterNavigationCount(monster, progress);
        if (count <= 1)
        {
            return 0;
        }

        var buttonWidth = GetButtonWidth($"前往{count}");
        var availableWidth = Math.Max(1f, ImGui.GetContentRegionAvail().X - ImGui.GetStyle().WindowPadding.X * 2f);
        var perRow = Math.Max(1, (int)((availableWidth + ImGui.GetStyle().ItemSpacing.X) / (buttonWidth + ImGui.GetStyle().ItemSpacing.X)));
        return (int)Math.Ceiling(count / (float)perRow);
    }

    private static int GetZodiacMonsterNavigationCount(ZodiacMonsterObjective objective, ZodiacJobProgress progress)
    {
        if (objective.WorldCoordinates is { Count: > 0 })
        {
            return objective.WorldCoordinates.Count;
        }

        var coordinates = MergeZodiacCoordinates(objective.Key, objective.Coordinates, progress.UserCoordinates);
        return objective.Zone == OuterLaNoscea ? 1 + (coordinates?.Count ?? 0) : coordinates?.Count ?? 0;
    }

    private void DrawFloatingZodiacMonsterNavigation(ZodiacMonsterObjective objective, ZodiacJobProgress progress)
    {
        var actions = new List<System.Action>();
        if (objective.WorldCoordinates is { Count: > 0 })
        {
            actions.AddRange(objective.WorldCoordinates.Select<ZodiacWorldCoordinate, System.Action>(coordinate =>
                () => vnav.NavigateToWorldCoordinate(objective.Zone, new Vector3(coordinate.X, coordinate.Y, coordinate.Z))));
        }
        else
        {
            var coordinates = MergeZodiacCoordinates(objective.Key, objective.Coordinates, progress.UserCoordinates);
            if (objective.Zone == OuterLaNoscea)
            {
                actions.Add(() => vnav.NavigateToWorldCoordinate(objective.Zone, new Vector3(OuterLaNosceaMineEntrance.X, OuterLaNosceaMineEntrance.Y, OuterLaNosceaMineEntrance.Z)));
                if (coordinates != null)
                {
                    actions.AddRange(coordinates.Select<ZodiacCoordinate, System.Action>(coordinate =>
                        () => vnav.SetMapFlag(objective.Zone, coordinate.MapX, coordinate.MapY)));
                }
            }
            else if (coordinates != null)
            {
                actions.AddRange(coordinates.Select<ZodiacCoordinate, System.Action>(coordinate =>
                    () => vnav.NavigateToMapCoordinate(objective.Zone, coordinate.MapX, coordinate.MapY)));
            }
        }

        if (actions.Count == 0)
        {
            if (ImGui.SmallButton("传送到地图##floating-zodiac-monster-zone"))
            {
                vnav.TeleportToMap(objective.Zone);
            }
            return;
        }

        for (var index = 0; index < actions.Count; index++)
        {
            var label = actions.Count == 1 ? "前往" : $"前往{index + 1}";
            if (index > 0 && ImGui.GetContentRegionAvail().X > GetButtonWidth(label) + ImGui.GetStyle().ItemSpacing.X)
            {
                ImGui.SameLine();
            }

            if (ImGui.SmallButton($"{label}##floating-zodiac-monster-{objective.Key}-{index}"))
            {
                actions[index]();
            }
        }
    }

    private static void DrawFloatingZodiacNextStep(string text, System.Action? navigate, string buttonLabel = "前往")
    {
        ImGui.TextColored(new Vector4(1f, 0.82f, 0.28f, 1f), "下一步");
        ImGui.Indent();
        ImGui.TextWrapped(text);
        if (navigate != null)
        {
            TrySameLineRight(GetButtonWidth(buttonLabel));
            if (ImGui.SmallButton($"{buttonLabel}##floating-zodiac-next"))
            {
                navigate();
            }
        }
        ImGui.Unindent();
    }

    private void DrawFloatingPhantomMonitor(PhantomWeaponTarget[] targets, uint territory)
    {
        var targetTerritory = targets.Length > 0 ? targets[0].TerritoryType : 0;
        var completedTargets = targets.Count(target => configuration.CompletedTasks.Contains(target.Key));
        var fateCount = GetSecretFateCount(targetTerritory);
        var dutyCount = PhantomWeaponGuide.SecretDutyGroups.Sum(group => group.Duties.Count);
        var completedDuties = PhantomWeaponGuide.SecretDutyGroups.Sum(group => group.Duties.Count(duty => configuration.CompletedTasks.Contains(duty.Key)));
        var total = 9 + dutyCount;
        var completed = completedTargets + Math.Min(fateCount, 5) + completedDuties;

        var cardHeight = floatingPhantomMonitorOpen ? Math.Max(ImGui.GetContentRegionAvail().Y, GetFloatingCardHeight(5)) : GetCollapsedFloatingCardHeight();
        if (ImGui.BeginChild("floating-phantom-monitor-card", new Vector2(-1f, cardHeight), true))
        {
            if (DrawFloatingMonitorHeaderButton("幻武监控", "floating-phantom-monitor-header", new Vector4(0.45f, 0.70f, 0.98f, 1f)))
            {
                floatingPhantomMonitorOpen = !floatingPhantomMonitorOpen;
            }

            if (ImGui.IsItemHovered())
            {
                ImGui.SetTooltip("幻武监控\n显示当前秘影阶段的指定目标、金牌 FATE 和迷宫/讨伐任务进度。点击标题可折叠或展开卡片。");
            }

            ImGui.SameLine();
            ImGui.TextDisabled(floatingPhantomMonitorOpen ? "收起" : "展开");
            if (!floatingPhantomMonitorOpen)
            {
                ImGui.EndChild();
                return;
            }

            ImGui.SameLine();
            ImGui.TextColored(new Vector4(0.62f, 0.95f, 0.72f, 1f), $"{completed} / {total}");
            TrySameLineRight(GetButtonWidth("停止导航"));
            if (ImGui.SmallButton("停止导航##floating-phantom-stop-navigation"))
            {
                vnav.Stop();
            }
            ImGui.Separator();

            if (targets.Length > 0 && configuration.ShowSecretTargetsInFloatingWindow)
            {
                DrawFloatingPhantomTargetRow(targets, territory, targetTerritory, completedTargets, fateCount);
                ImGui.Separator();
            }

            if (configuration.ShowSecretDutiesInFloatingWindow)
            {
                DrawFloatingPhantomDutyRow(completedDuties, dutyCount);
            }
        }
        ImGui.EndChild();
    }

    private void DrawFloatingPhantomTargetRow(PhantomWeaponTarget[] targets, uint territory, uint targetTerritory, int completed, int fateCount)
    {
        ImGui.TextUnformatted("秘影指定目标");
        TrySameLineRight(GetButtonWidth(floatingPhantomTargetsOpen ? "收起" : "展开"));
        if (ImGui.SmallButton(floatingPhantomTargetsOpen ? "收起##floating-phantom-targets-toggle" : "展开##floating-phantom-targets-toggle"))
        {
            floatingPhantomTargetsOpen = !floatingPhantomTargetsOpen;
        }

        ImGui.TextDisabled($"{targets[0].Zone} · {completed}/4 · FATE {Math.Min(fateCount, 5)}/5");
        ImGui.ProgressBar((completed + Math.Min(fateCount, 5)) / 9f, new Vector2(-1, 0), $"{completed + Math.Min(fateCount, 5)} / 9");

        if (!floatingPhantomTargetsOpen)
        {
            return;
        }

        if (ImGui.SmallButton("<##float-prev-zone"))
        {
            configuration.FloatingManualMode = true;
            SwitchFloatingSecretZone(-1);
            configuration.Save();
            return;
        }
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("切换上一张");

        ImGui.SameLine();
        if (ImGui.SmallButton(">##float-next-zone"))
        {
            configuration.FloatingManualMode = true;
            SwitchFloatingSecretZone(1);
            configuration.Save();
            return;
        }
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("切换下一张");

        ImGui.SameLine();
        if (ImGui.SmallButton("当##float-auto-zone"))
        {
            configuration.FloatingManualMode = false;
            configuration.Save();
            return;
        }
        if (ImGui.IsItemHovered()) ImGui.SetTooltip("切换到当前地图");

        if (ImGui.GetContentRegionAvail().X > ImGui.CalcTextSize(targets[0].Zone).X + ImGui.GetStyle().ItemSpacing.X)
        {
            ImGui.SameLine();
        }
        ImGui.TextDisabled(territory == targetTerritory && !configuration.FloatingManualMode ? "当前地图" : targets[0].Zone);

        ImGui.TextUnformatted($"金牌 FATE {Math.Min(fateCount, 5)}/5");
        ImGui.SameLine();
        if (ImGui.SmallButton("-##float-fate-minus"))
        {
            SetSecretFateCount(targetTerritory, fateCount - 1);
        }

        ImGui.SameLine();
        if (ImGui.SmallButton("+##float-fate-plus"))
        {
            SetSecretFateCount(targetTerritory, fateCount + 1);
        }

        if (ImGui.GetContentRegionAvail().X > GetButtonWidth("最近FATE") + ImGui.GetStyle().ItemSpacing.X)
        {
            ImGui.SameLine();
        }
        if (ImGui.SmallButton("最近FATE##float-nav-fate"))
        {
            if (IsChroniclerFateTerritory())
            {
                PrintChat("【新月岛地图】请使用【新月岛史官】插件。");
            }
            else if (IsUnsupportedFateTerritory())
            {
                PrintChat("【博兹雅/优雷卡】暂不支持该地图。");
            }
            else
            {
                var nearest = GetAvailableFates().FirstOrDefault();
                if (nearest != null)
                {
                    NavigateToFate(nearest);
                }
                else
                {
                    PrintChat("当前地图没有可参与的 FATE。");
                }
            }
        }

        foreach (var target in targets)
        {
            var done = configuration.CompletedTasks.Contains(target.Key);
            if (configuration.AutoHideCompletedFloatingItems && done)
            {
                continue;
            }

            if (ImGui.Checkbox($"##float-target-done-{target.Key}", ref done))
            {
                if (done)
                {
                    configuration.CompletedTasks.Add(target.Key);
                }
                else
                {
                    configuration.CompletedTasks.Remove(target.Key);
                }

                configuration.Save();
            }

            ImGui.SameLine();
            var navWidth = GetButtonWidth("导航");
            var targetName = target.Name;
            var targetNameSize = ImGui.CalcTextSize(targetName);
            if (ImGui.GetContentRegionAvail().X <= targetNameSize.X + navWidth + ImGui.GetStyle().ItemSpacing.X)
            {
                ImGui.TextWrapped(targetName);
            }
            else
            {
                ImGui.TextUnformatted(targetName);
            }
            TrySameLineRight(navWidth);
            if (ImGui.SmallButton($"导航##float-nav-{target.Key}"))
            {
                vnav.NavigateTo(target, configuration.UseFlightNavigation);
                PrintNavigationLog($"开始导航到 {target.Zone} {target.Name}");
            }
        }

        if (completed == targets.Length && fateCount >= 5)
        {
            ImGui.TextUnformatted("当前地图秘影目标已完成。");
        }
    }

    private void DrawFloatingPhantomDutyRow(int completed, int dutyCount)
    {
        ImGui.TextUnformatted("迷宫/讨伐任务");
        TrySameLineRight(GetButtonWidth(floatingPhantomDutiesOpen ? "收起" : "展开"));
        if (ImGui.SmallButton(floatingPhantomDutiesOpen ? "收起##floating-phantom-duties-toggle" : "展开##floating-phantom-duties-toggle"))
        {
            floatingPhantomDutiesOpen = !floatingPhantomDutiesOpen;
        }

        ImGui.TextDisabled($"{completed} / {dutyCount} 完成");

        if (!floatingPhantomDutiesOpen)
        {
            return;
        }

        DrawFloatingSecretDuties();
    }

    private void DrawFloatingHuntAssistant()
    {
        var cardHeight = floatingHuntAssistantOpen ? GetFloatingCardHeight(2) : GetCollapsedFloatingCardHeight();
        if (ImGui.BeginChild("floating-hunt-card", new Vector2(-1f, cardHeight), true))
        {
            var accent = configuration.HuntAssistantEnabled
                ? new Vector4(0.95f, 0.45f, 0.25f, 1f)
                : new Vector4(0.48f, 0.52f, 0.58f, 1f);
            if (DrawFloatingMonitorHeaderButton("狩猎助手", "floating-hunt-header", accent))
            {
                floatingHuntAssistantOpen = !floatingHuntAssistantOpen;
            }
            if (ImGui.IsItemHovered())
            {
                ImGui.SetTooltip("狩猎助手\n显示车头、监听状态和狩猎 Flag 导航。点击标题可折叠或展开卡片。");
            }

            if (!floatingHuntAssistantOpen)
            {
                ImGui.EndChild();
                return;
            }

            ImGui.SameLine();
            ImGui.TextColored(configuration.HuntAssistantEnabled ? new Vector4(0.42f, 0.88f, 0.58f, 1f) : new Vector4(0.65f, 0.67f, 0.70f, 1f),
                configuration.HuntAssistantEnabled ? "ONLINE" : "OFFLINE");
            TrySameLineRight(GetButtonWidth("停止导航"));
            if (ImGui.SmallButton("停止导航##floating-hunt-stop-navigation"))
            {
                vnav.Stop();
            }

            ImGui.Separator();
            ImGui.TextUnformatted(string.IsNullOrWhiteSpace(configuration.HuntLeaderName)
                ? "车头  未指定"
                : $"车头  {configuration.HuntLeaderName}");
            if (ImGui.GetContentRegionAvail().X > ImGui.CalcTextSize($"高度 +{configuration.HuntTargetHeight:0}y").X + ImGui.GetStyle().ItemSpacing.X)
            {
                ImGui.SameLine();
            }
            ImGui.TextDisabled($"高度 +{configuration.HuntTargetHeight:0}y");

            ImGui.TextDisabled(huntAssistant.LatestFlagLabel);
            if (huntAssistant.IsWaitingForCombat)
            {
                ImGui.SameLine();
                ImGui.TextColored(new Vector4(1f, 0.72f, 0.28f, 1f), "等待脱战");
            }
            TrySameLineRight(GetButtonWidth("前往最新 Flag"));
            ImGui.BeginDisabled(!huntAssistant.HasLatestFlag);
            if (ImGui.SmallButton("前往最新 Flag##floating-hunt-latest-flag"))
            {
                huntAssistant.NavigateToLatestFlag();
            }
            ImGui.EndDisabled();
        }
        ImGui.EndChild();
    }

    private void DrawFloatingHuntingLog()
    {
        var job = GetSelectedHuntingLogJob();
        var rankOptions = new List<int> { -1 };
        if (job != null)
        {
            for (var i = 0; i < job.Ranks.Count; i++)
            {
                if (!configuration.HuntingLogHideLockedRanks || huntingLogTracker.IsRankUnlocked(job, i))
                {
                    rankOptions.Add(i);
                }
            }
        }

        if (!rankOptions.Contains(floatingHuntingLogRankIndex))
        {
            floatingHuntingLogRankIndex = -1;
        }

        var targets = job == null
            ? Array.Empty<(HuntingLogEntry Entry, HuntingLogMonster Monster)>()
            : huntingLogTracker
                .GetNextTargets(job.Key, 3, configuration.HuntingLogHideLockedRanks, floatingHuntingLogRankIndex)
                .ToArray();
        var currentTarget = huntingLogTracker.CurrentTargetLabel;

        var availableWidth = ImGui.GetContentRegionAvail().X - ImGui.GetStyle().WindowPadding.X * 2f;
        var comboWidth = MathF.Max(110f, (availableWidth - ImGui.GetStyle().ItemSpacing.X) * 0.5f);
        var stackCombos = availableWidth <= comboWidth * 2f + ImGui.GetStyle().ItemSpacing.X + 4f;

        var height = floatingHuntingLogOpen
            ? GetFloatingCardHeight(1 + (currentTarget.Length > 0 ? 1 : 0) + Math.Max(targets.Length, 1))
              + ImGui.GetFrameHeightWithSpacing() * (stackCombos ? 2f : 1f)
            : GetCollapsedFloatingCardHeight();
        if (!ImGui.BeginChild("floating-hunting-log-card", new Vector2(-1f, height), true, ImGuiWindowFlags.NoScrollbar))
        {
            ImGui.EndChild();
            return;
        }

        if (DrawFloatingMonitorHeaderButton("讨伐笔记", "floating-hunting-log-header", new Vector4(0.35f, 0.88f, 0.82f, 1f)))
        {
            floatingHuntingLogOpen = !floatingHuntingLogOpen;
        }

        if (ImGui.IsItemHovered())
        {
            ImGui.SetTooltip("讨伐笔记\n用下拉选单切换职业和阶，显示前几个未完成目标，可直接导航。点击标题可折叠或展开卡片。");
        }

        ImGui.SameLine();
        ImGui.TextDisabled(floatingHuntingLogOpen ? "收起" : "展开");

        if (!floatingHuntingLogOpen)
        {
            ImGui.EndChild();
            return;
        }

        TrySameLineRight(GetButtonWidth("停止导航"));
        if (ImGui.SmallButton("停止导航##floating-hunting-log-stop-navigation"))
        {
            huntingLogTracker.StopNavigation();
        }

        if (job == null)
        {
            ImGui.TextDisabled("讨伐笔记数据未加载。");
            ImGui.EndChild();
            return;
        }

        ImGui.SetNextItemWidth(stackCombos ? -1f : comboWidth);
        if (ImGui.BeginCombo("##floating-hunting-log-job", HuntingLogGuide.GetJobName(job.Key)))
        {
            foreach (var candidate in HuntingLogGuide.Jobs)
            {
                var active = candidate.Key == job.Key;
                if (ImGui.Selectable($"{HuntingLogGuide.GetJobName(candidate.Key)}##floating-hunting-log-job-{candidate.Key}", active))
                {
                    configuration.HuntingLogSelectedJobKey = candidate.Key;
                    floatingHuntingLogRankIndex = -1;
                    configuration.Save();
                }

                if (active)
                {
                    ImGui.SetItemDefaultFocus();
                }
            }

            ImGui.EndCombo();
        }

        if (!stackCombos)
        {
            ImGui.SameLine();
        }

        ImGui.SetNextItemWidth(stackCombos ? -1f : comboWidth);
        var rankLabel = floatingHuntingLogRankIndex < 0 ? "全部阶" : $"第 {floatingHuntingLogRankIndex + 1} 阶";
        if (ImGui.BeginCombo("##floating-hunting-log-rank", rankLabel))
        {
            foreach (var option in rankOptions)
            {
                var active = option == floatingHuntingLogRankIndex;
                var optionLabel = option < 0 ? "全部阶" : $"第 {option + 1} 阶";
                if (ImGui.Selectable($"{optionLabel}##floating-hunting-log-rank-{option}", active))
                {
                    floatingHuntingLogRankIndex = option;
                }

                if (active)
                {
                    ImGui.SetItemDefaultFocus();
                }
            }

            ImGui.EndCombo();
        }

        var (completed, total) = huntingLogTracker.GetJobProgress(job);
        ImGui.TextDisabled($"完成 {completed}/{total}");
        if (currentTarget.Length > 0)
        {
            ImGui.TextColored(new Vector4(0.45f, 0.86f, 0.82f, 1f), $"前往：{currentTarget}");
        }

        if (targets.Length == 0)
        {
            ImGui.TextDisabled(floatingHuntingLogRankIndex < 0
                ? "该职业的讨伐目标已全部完成。"
                : "该阶的讨伐目标已全部完成。");
            ImGui.EndChild();
            return;
        }

        foreach (var (entry, monster) in targets)
        {
            var count = huntingLogTracker.GetKillCount(job.Key, entry, monster);
            var location = monster.Locations.Count > 0
                ? HuntingLogGuide.GetLocationName(monster.Locations[0])
                : "无坐标";
            ImGui.TextUnformatted($"{HuntingLogGuide.GetMonsterName(monster.NameId)} {count}/{monster.Required}");
            if (ImGui.GetContentRegionAvail().X > ImGui.CalcTextSize(location).X + ImGui.GetStyle().ItemSpacing.X + GetButtonWidth("导航"))
            {
                ImGui.SameLine();
            }

            ImGui.TextDisabled(location);
            TrySameLineRight(GetButtonWidth("导航"));
            if (ImGui.SmallButton($"导航##floating-hunting-log-nav-{job.Key}-{entry.RankIndex}-{entry.EntryIndex}-{monster.NameId}"))
            {
                huntingLogTracker.NavigateToMonster(job, entry, monster);
            }
        }

        ImGui.EndChild();
    }

    private void DrawFloatingAvailableFates()
    {
        var fates = GetAvailableFates();
        var height = floatingFateAssistantOpen
            ? Math.Min(GetFloatingCardHeight(2 + Math.Max(fates.Length, 1)), 252f)
            : GetCollapsedFloatingCardHeight();
        if (ImGui.BeginChild("floating-fate-card", new Vector2(-1f, height), true))
        {
            if (DrawFloatingMonitorHeaderButton("危命助手", "floating-fate-header", new Vector4(1f, 0.82f, 0.24f, 1f)))
            {
                floatingFateAssistantOpen = !floatingFateAssistantOpen;
            }
            if (ImGui.IsItemHovered())
            {
                ImGui.SetTooltip("危命助手\n显示当前地图可参与的 FATE 和文书标记。点击标题可折叠或展开卡片。");
            }

            if (!floatingFateAssistantOpen)
            {
                ImGui.EndChild();
                return;
            }

            ImGui.SameLine();
            ImGui.TextDisabled(fates.Length == 0 ? "当前地图" : $"{fates.Length} 个可参与");
            TrySameLineRight(GetButtonWidth("停止导航"));
            if (ImGui.SmallButton("停止导航##floating-fates-stop-nav"))
            {
                vnav.Stop();
                PrintNavigationLog("已停止 FATE 导航。 ");
            }

            ImGui.Separator();
            if (fates.Length == 0)
            {
                ImGui.TextDisabled("当前地图没有可参与的 FATE。 ");
            }

            foreach (var fate in fates)
            {
                ImGui.TextWrapped(GetFateDisplayName(fate));
                if (ImGui.GetContentRegionAvail().X > ImGui.CalcTextSize($"{FormatFateState(fate.State)} {fate.Progress}% {FormatFateTime(fate.State, fate.TimeRemaining)}").X + ImGui.GetStyle().ItemSpacing.X)
                {
                    ImGui.SameLine();
                }
                ImGui.TextDisabled($"{FormatFateState(fate.State)} {fate.Progress}% {FormatFateTime(fate.State, fate.TimeRemaining)}");
                TrySameLineRight(GetButtonWidth("前往"));
                if (ImGui.SmallButton($"前往##floating-available-fate-{fate.FateId}"))
                {
                    NavigateToFate(fate);
                }
            }
        }
        ImGui.EndChild();
    }

    private IFate[] GetAvailableFates()
    {
        var territory = DalamudApi.ClientState.TerritoryType;
        var player = DalamudApi.ObjectTable.LocalPlayer;
        return DalamudApi.FateTable
            .Where(fate => fate != null && DalamudApi.FateTable.IsValid(fate))
            .Where(fate => fate!.TerritoryType.RowId == territory)
            .Where(fate => fate!.State is FateState.Preparing or FateState.Running)
            .Where(fate => fate!.Progress < 100)
            .Select(fate => fate!)
            .OrderBy(fate => player == null ? float.MaxValue : Vector3.Distance(player.Position, fate.Position))
            .ThenBy(fate => fate.TimeRemaining < 0 ? long.MaxValue : fate.TimeRemaining)
            .Take(8)
            .ToArray();
    }

    private string GetFateDisplayName(IFate fate)
    {
        var fateName = fate.Name.ToString();
        var book = GetSelectedZodiacBook();
        if (book != null && book.Fates.Any(objective =>
                fateName.Contains(objective.Name, StringComparison.OrdinalIgnoreCase)
                || objective.Name.Contains(fateName, StringComparison.OrdinalIgnoreCase)))
        {
            return $"{fateName}【{book.Name}】";
        }

        return fateName;
    }

    private ZodiacBookGuide? GetSelectedZodiacBook()
    {
        var characterKey = GetCurrentCharacterKey();
        if (string.IsNullOrWhiteSpace(characterKey)
            || !configuration.ZodiacProgressByCharacter.TryGetValue(characterKey, out var characterProgress)
            || !characterProgress.Jobs.TryGetValue(configuration.SelectedZodiacJobKey, out var jobProgress)
            || string.IsNullOrWhiteSpace(jobProgress.SelectedBookKey))
        {
            return null;
        }

        return ZodiacGuide.AnimusBooks.FirstOrDefault(book => book.Key == jobProgress.SelectedBookKey);
    }

    private void NavigateToFate(IFate fate)
    {
        if (IsChroniclerFateTerritory())
        {
            PrintChat("【新月岛地图】请使用【新月岛史官】插件。");
            return;
        }

        if (IsUnsupportedFateTerritory())
        {
            PrintChat("【博兹雅/优雷卡】暂不支持该地图。");
            return;
        }

        var player = DalamudApi.ObjectTable.LocalPlayer;
        if (player == null)
        {
            PrintNavigationLog("导航失败：当前没有本地角色。");
            return;
        }

        var target = fate.Position;
        var playerDistance = Vector2.Distance(new Vector2(player.Position.X, player.Position.Z), new Vector2(target.X, target.Z));
        var aetherytePosition = vnav.GetNearestCurrentTerritoryAetherytePosition(target);
        if (aetherytePosition.HasValue)
        {
            var aetheryteDistance = Vector2.Distance(new Vector2(aetherytePosition.Value.X, aetherytePosition.Value.Z), new Vector2(target.X, target.Z));
            if (playerDistance >= aetheryteDistance)
            {
                vnav.NavigateToFate(target, configuration.UseFlightNavigation);
                PrintNavigationLog($"导航到 FATE：{fate.Name}。");
                return;
            }
        }

        vnav.NavigateToFate(target, configuration.UseFlightNavigation);
        PrintNavigationLog($"导航到 FATE：{fate.Name}。");
    }

    private static bool IsChroniclerFateTerritory()
        => ChroniclerFateTerritories.Contains(DalamudApi.ClientState.TerritoryType);

    private static bool IsUnsupportedFateTerritory()
        => UnsupportedFateTerritories.Contains(DalamudApi.ClientState.TerritoryType);

    private static string FormatFateState(FateState state)
        => state switch
        {
            FateState.Preparing => "准备",
            FateState.Running => "进行中",
            FateState.Ending => "即将结束",
            _ => state.ToString(),
        };

    private static string FormatFateTime(FateState state, long seconds)
    {
        if (seconds < 0)
        {
            return state == FateState.Preparing ? "等待开始" : "时间未知";
        }

        return $"{seconds / 60}:{seconds % 60:00}";
    }

    private void DrawFloatingSecretDuties()
    {
        ImGui.Separator();
        var anyVisible = false;
        foreach (var group in PhantomWeaponGuide.SecretDutyGroups)
        {
            var completed = group.Duties.Count(duty => configuration.CompletedTasks.Contains(duty.Key));
            if (configuration.AutoHideCompletedFloatingItems && completed == group.Duties.Count)
            {
                continue;
            }

            anyVisible = true;
            if (!ImGui.CollapsingHeader($"{GetFloatingDutyGroupName(group)} ({completed}/{group.Duties.Count})##float-{group.Key}"))
            {
                continue;
            }

            foreach (var duty in group.Duties)
            {
                var done = configuration.CompletedTasks.Contains(duty.Key);
                if (configuration.AutoHideCompletedFloatingItems && done)
                {
                    continue;
                }

                if (ImGui.Checkbox($"{duty.Name}##float-duty-{duty.Key}", ref done))
                {
                    if (done)
                    {
                        configuration.CompletedTasks.Add(duty.Key);
                    }
                    else
                    {
                        configuration.CompletedTasks.Remove(duty.Key);
                    }

                    configuration.Save();
                }

                TrySameLineRight(GetButtonWidth("AD执行"));
                if (ImGui.SmallButton($"AD执行##float-duty-ad-{duty.Key}"))
                {
                    autoDuty.Run(duty.Name);
                }
            }
        }

        if (!anyVisible)
        {
            ImGui.TextUnformatted("秘影迷宫/讨伐已完成。");
        }
    }

    private static string GetFloatingDutyGroupName(PhantomWeaponDutyGroup group)
    {
        return group.Name.Replace("迷宫或讨伐任务：", string.Empty, StringComparison.Ordinal);
    }

    private void DrawFloatingContextMenu()
    {
        if (ImGui.IsWindowHovered(ImGuiHoveredFlags.ChildWindows)
            && ImGui.IsMouseReleased(ImGuiMouseButton.Right))
        {
            ImGui.OpenPopup("floating-secret-targets-context");
        }

        if (!ImGui.BeginPopup("floating-secret-targets-context"))
        {
            return;
        }

        if (ImGui.BeginMenu("快捷入口"))
        {
            if (ImGui.MenuItem("幻武进度"))
            {
                selectedMainSection = GetMainSectionIndex("phantom");
                showWeaponProgressTab = true;
                OpenMainWindow();
            }

            if (ImGui.MenuItem("绝武总进度"))
            {
                selectedMainSection = GetMainSectionIndex("ultimate");
                stageSelectedSeries.Remove("ultimate");
                progressSeriesKey = "ultimate";
                OpenMainWindow();
            }

            if (ImGui.MenuItem("前往幻境村"))
            {
                vnav.GoToOccultVillage();
            }

            if (ImGui.MenuItem("当前联动"))
            {
                selectedMainSection = GetMainSectionIndex("yokai");
                OpenMainWindow();
            }

            ImGui.EndMenu();
        }

        ImGui.Separator();
        if (ImGui.MenuItem("打开主窗口"))
        {
            OpenMainWindow();
        }

        var monitorZodiac = configuration.ShowZodiacMonitorInFloatingWindow;
        if (ImGui.MenuItem("古武监控", string.Empty, monitorZodiac))
        {
            configuration.ShowZodiacMonitorInFloatingWindow = !monitorZodiac;
            configuration.Save();
        }

        var monitorEureka = configuration.ShowEurekaMonitorInFloatingWindow;
        if (ImGui.MenuItem("优武监控", string.Empty, monitorEureka))
        {
            configuration.ShowEurekaMonitorInFloatingWindow = !monitorEureka;
            configuration.Save();
        }

        var monitorResistance = configuration.ShowResistanceMonitorInFloatingWindow;
        if (ImGui.MenuItem("义武监控", string.Empty, monitorResistance))
        {
            configuration.ShowResistanceMonitorInFloatingWindow = !monitorResistance;
            configuration.Save();
        }

        var monitorPhantom = configuration.ShowSecretTargetsInFloatingWindow || configuration.ShowSecretDutiesInFloatingWindow;
        if (ImGui.MenuItem("幻武监控", string.Empty, monitorPhantom))
        {
            configuration.ShowSecretTargetsInFloatingWindow = !monitorPhantom;
            configuration.ShowSecretDutiesInFloatingWindow = !monitorPhantom;
            configuration.Save();
        }

        var showHuntAssistant = configuration.ShowHuntAssistantInFloatingWindow;
        if (ImGui.MenuItem("狩猎助手", string.Empty, showHuntAssistant))
        {
            configuration.ShowHuntAssistantInFloatingWindow = !showHuntAssistant;
            configuration.Save();
        }

        var showFateAssistant = configuration.ShowAvailableFatesInFloatingWindow;
        if (ImGui.MenuItem("危命助手", string.Empty, showFateAssistant))
        {
            configuration.ShowAvailableFatesInFloatingWindow = !showFateAssistant;
            configuration.Save();
        }

        var showHuntingLog = configuration.ShowHuntingLogInFloatingWindow;
        if (ImGui.MenuItem("讨伐笔记", string.Empty, showHuntingLog))
        {
            configuration.ShowHuntingLogInFloatingWindow = !showHuntingLog;
            configuration.Save();
        }

        var useFlight = configuration.UseFlightNavigation;
        if (ImGui.MenuItem("飞行导航", string.Empty, useFlight))
        {
            configuration.UseFlightNavigation = !useFlight;
            configuration.Save();
        }

        var autoMarkKills = configuration.AutoMarkSecretKills;
        if (ImGui.MenuItem("自动标记击杀", string.Empty, autoMarkKills))
        {
            configuration.AutoMarkSecretKills = !autoMarkKills;
            configuration.Save();
        }

        if (ImGui.MenuItem("关闭悬浮窗"))
        {
            configuration.ShowFloatingObjectiveWindow = false;
            configuration.Save();
        }

        ImGui.EndPopup();
    }

    private PhantomWeaponTarget[] GetFloatingSecretTargets()
    {
        var configuredTargets = PhantomWeaponGuide.SecretTargets
            .Where(target => target.TerritoryType == configuration.FloatingSecretTerritoryType)
            .ToArray();

        if (configuredTargets.Length > 0)
        {
            return configuredTargets;
        }

        var initialTargets = PhantomWeaponGuide.SecretTargets
            .GroupBy(target => target.TerritoryType)
            .OrderBy(group => group.Count(target => configuration.CompletedTasks.Contains(target.Key)) + Math.Min(GetSecretFateCount(group.Key), 5))
            .First()
            .ToArray();

        configuration.FloatingSecretTerritoryType = initialTargets[0].TerritoryType;
        configuration.Save();
        return initialTargets;
    }

    private void SwitchFloatingSecretZone(int delta)
    {
        var territories = PhantomWeaponGuide.SecretTargets
            .Select(target => target.TerritoryType)
            .Distinct()
            .ToArray();

        var index = Array.IndexOf(territories, configuration.FloatingSecretTerritoryType);
        if (index < 0)
        {
            index = 0;
        }

        index = (index + delta + territories.Length) % territories.Length;
        configuration.FloatingSecretTerritoryType = territories[index];
        configuration.Save();
    }

    private int GetSecretFateCount(uint territoryType)
        => Math.Clamp(configuration.Progress.GetValueOrDefault(GetSecretFateKey(territoryType)), 0, 5);

    private void SetSecretFateCount(uint territoryType, int value)
    {
        configuration.Progress[GetSecretFateKey(territoryType)] = Math.Clamp(value, 0, 5);
        configuration.Save();
    }

    private static string GetSecretFateKey(uint territoryType)
        => $"secret-fate-{territoryType}";

    private void ResetCurrentStage()
    {
        var stages = PhantomWeaponGuide.Stages;
        if (configuration.SelectedStageIndex < 0 || configuration.SelectedStageIndex >= stages.Count)
        {
            return;
        }

        var stage = stages[configuration.SelectedStageIndex];
        foreach (var requirement in stage.Requirements)
        {
            configuration.Progress.Remove(requirement.Key);
        }

        foreach (var task in stage.Tasks)
        {
            configuration.CompletedTasks.Remove(task.Key);
        }

        if (stage.Key == "secret")
        {
            foreach (var target in PhantomWeaponGuide.SecretTargets)
            {
                configuration.CompletedTasks.Remove(target.Key);
            }

            foreach (var duty in PhantomWeaponGuide.SecretDutyGroups.SelectMany(group => group.Duties))
            {
                configuration.CompletedTasks.Remove(duty.Key);
            }

            foreach (var territoryType in PhantomWeaponGuide.SecretTargets.Select(target => target.TerritoryType).Distinct())
            {
                configuration.Progress.Remove(GetSecretFateKey(territoryType));
            }
        }

        configuration.Save();
    }
}
