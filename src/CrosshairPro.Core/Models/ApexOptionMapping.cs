namespace CrosshairPro.Core.Models;

/// <summary>
/// 菜单选项 ↔ 配置文件/convar 的映射定义（由爬取工作流合成的 ApexOptionMappings.json 承载）。
/// kind 语义：enum=菜单档位↔convar 值表（Values）；bool=0/1；scalar=直传数值；composite=多键成组（Convar 逗号分隔）；
/// none=未建模（S22+ 新增或纯 UI 项）。
/// </summary>
public enum ApexConfigFile
{
    VideoConfig,
    Settings,
    Both,
    None
}

public sealed class ApexMappingValue
{
    /// <summary>菜单文本（逐字取自目录 values，可直接匹配下拉选中项）</summary>
    public required string Menu { get; init; }

    /// <summary>convar 值（字符串承载，写入时原样输出）</summary>
    public required string Value { get; init; }
}

public sealed class ApexOptionMappingDef
{
    public required string Id { get; init; }

    public ApexConfigFile File { get; init; }

    /// <summary>convar 键名；composite 为逗号分隔多键；none 为 null</summary>
    public string? Convar { get; init; }

    /// <summary>enum | bool | scalar | composite | none</summary>
    public required string Kind { get; init; }

    /// <summary>菜单文本 ↔ convar 值编码表（enum/bool 有；scalar/composite 为空）</summary>
    public IReadOnlyList<ApexMappingValue> Values { get; init; } = Array.Empty<ApexMappingValue>();

    /// <summary>high | medium | low（低置信度档位写入前需真机验证）</summary>
    public string Confidence { get; init; } = "low";

    public string Note { get; init; } = string.Empty;
}
