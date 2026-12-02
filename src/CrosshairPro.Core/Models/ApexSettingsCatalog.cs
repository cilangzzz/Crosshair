namespace CrosshairPro.Core.Models;

/// <summary>
/// Apex 游戏内设置菜单目录（Season 31 爬取数据）的纯数据模型。
/// 数据源：App 嵌入资源 ApexSettingsCatalog.json（由目录爬取工作流产出），
/// 解析在 Application 层 ApexSettingsCatalogService（本层不依赖序列化框架）。
/// 渲染端语义：选项仅作菜单结构预览（预演暂存），P1 不写 settings.cfg，见 docs/design/apex-style-migration-design.md §5。
/// </summary>

/// <summary>设置选项的控件类型（对应网页原型五种控件）</summary>
public enum ApexOptionType
{
    Dropdown,
    Slider,
    Toggle,
    Keybind,
    Button
}

/// <summary>键位绑定行：标签 + 若干默认按键（Keys 为空表示无默认绑定）</summary>
public sealed class ApexKeybindRow
{
    public required string Label { get; init; }

    public IReadOnlyList<string> Keys { get; init; } = Array.Empty<string>();
}

/// <summary>单个设置选项定义（数据驱动渲染的最小单元）</summary>
public sealed class ApexOptionDef
{
    /// <summary>层级化稳定 id（tab.group.opt），同时构成 resx 键 Apex.Set.{Id}.Name</summary>
    public required string Id { get; init; }

    /// <summary>本地化键（Apex.Set.*.Name），随语言切换刷新</summary>
    public required string NameResKey { get; init; }

    /// <summary>英文名（en 副标 / resx 缺键回退）</summary>
    public required string NameEn { get; init; }

    public ApexOptionType Type { get; init; }

    /// <summary>下拉可选值（目录内双语复合字符串，如「关闭 (Off)」）</summary>
    public IReadOnlyList<string> Values { get; init; } = Array.Empty<string>();

    /// <summary>出厂默认（下拉显示值 / 开关初始态 / 滑条初始值；null 表示未确认）</summary>
    public string? Default { get; init; }

    /// <summary>滑条初始数值（目录 range/default 解析归一结果；与 Default 字符串同源）</summary>
    public double DefaultNumber { get; init; }

    /// <summary>滑条区间与步进（目录 range 解析结果；无 range 的滑条为演示区间）</summary>
    public double Min { get; init; }

    public double Max { get; init; } = 100;

    public double Step { get; init; } = 1;

    /// <summary>数值显示小数位</summary>
    public int Decimals { get; init; }

    /// <summary>百分比型滑条（range 含 %，显示整数+%）</summary>
    public bool Percent { get; init; }

    /// <summary>对应 settings.cfg / videoconfig.txt 键名（null = 菜单项无 convar）</summary>
    public string? ConfigKey { get; init; }

    /// <summary>目录备注（多源冲突采信说明等）</summary>
    public string? Note { get; init; }

    /// <summary>PC 菜单不可操作项（如跨平台开关），渲染为锁定态</summary>
    public bool IsLocked { get; init; }

    /// <summary>键位绑定行（仅 Keybind 类型）</summary>
    public IReadOnlyList<ApexKeybindRow> KeybindRows { get; init; } = Array.Empty<ApexKeybindRow>();
}

/// <summary>设置分组（菜单内分区标题，如「战斗」「高级视角控制（ALC）- 通用」）</summary>
public sealed class ApexGroupDef
{
    public required string Id { get; init; }

    public required string NameResKey { get; init; }

    public required string NameEn { get; init; }

    public IReadOnlyList<ApexOptionDef> Options { get; init; } = Array.Empty<ApexOptionDef>();
}

/// <summary>设置 Tab 页（游戏/鼠标·键盘/控制器/视频/音频）</summary>
public sealed class ApexTabDef
{
    public required string Id { get; init; }

    public required string NameResKey { get; init; }

    public required string NameEn { get; init; }

    public IReadOnlyList<ApexGroupDef> Groups { get; init; } = Array.Empty<ApexGroupDef>();
}

/// <summary>目录根（5 Tab / 20 分组 / 156 选项）</summary>
public sealed class ApexSettingsCatalog
{
    public string GameBuild { get; init; } = string.Empty;

    public IReadOnlyList<ApexTabDef> Tabs { get; init; } = Array.Empty<ApexTabDef>();
}
