using System.Globalization;
using System.Text.Json;
using CrosshairPro.Application.Interfaces;
using CrosshairPro.Core.Models;

namespace CrosshairPro.Application.Services;

/// <summary>
/// Apex 设置目录服务：把嵌入 JSON（爬取目录）解析为 Core 纯模型。
/// 解析职责：type 归一化、滑条 range/default 解析（与网页原型 parseRange 同口径）、
/// 键位绑定行拆分、锁定项识别（PC 菜单不可操作项）。
/// 解析异常整体降级为空目录（调用方静默渲染空分区，不抛出）。
/// </summary>
public sealed class ApexSettingsCatalogService : IApexSettingsCatalog
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    public ApexSettingsCatalog Catalog { get; }

    /// <summary>解析诊断：正常为 null；降级为空目录时记录被吞掉的异常（排查用）</summary>
    public Exception? LastError { get; }

    public ApexSettingsCatalogService(string json)
    {
        try
        {
            Catalog = Parse(json);
        }
        catch (Exception ex)
        {
            LastError = ex;
            Catalog = new ApexSettingsCatalog();
        }
    }

    /// <summary>空目录（JSON 缺失/解析失败时的降级快照）</summary>
    public static ApexSettingsCatalogService CreateEmpty() => new("{}");

    // ═══════════════════════════════════════════════════════════
    // JSON DTO（字段名与目录 JSON 逐一对应）
    // ═══════════════════════════════════════════════════════════

    public sealed class CatalogDto
    {
        public MetaDto? Meta { get; set; }
        public List<TabDto> Tabs { get; set; } = new();
    }

    public sealed class MetaDto
    {
        public string? GameBuild { get; set; }
    }

    public sealed class TabDto
    {
        public string? Id { get; set; }
        public string? Tab { get; set; }
        public string? TabEn { get; set; }
        public List<GroupDto> Groups { get; set; } = new();
    }

    public sealed class GroupDto
    {
        public string? Id { get; set; }
        public string? Group { get; set; }
        public string? GroupEn { get; set; }
        public List<OptionDto> Options { get; set; } = new();
    }

    public sealed class OptionDto
    {
        public string? Id { get; set; }
        public string? Name { get; set; }
        public string? NameEn { get; set; }
        public string? Type { get; set; }
        public List<string>? Values { get; set; }

        /// <summary>目录里 defaultValue 既有字符串也有数字字面量（如灵敏度 5.0），统一以 JsonElement 承接</summary>
        public JsonElement? DefaultValue { get; set; }

        public string? Range { get; set; }
        public string? ConfigKey { get; set; }
        public string? Note { get; set; }
    }

    // ═══════════════════════════════════════════════════════════
    // 解析
    // ═══════════════════════════════════════════════════════════

    private static ApexSettingsCatalog Parse(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new ApexSettingsCatalog();
        }

        var dto = JsonSerializer.Deserialize<CatalogDto>(json, JsonOptions);
        if (dto is null)
        {
            return new ApexSettingsCatalog();
        }

        var tabs = new List<ApexTabDef>();
        foreach (var t in dto.Tabs)
        {
            if (string.IsNullOrEmpty(t.Id))
            {
                continue;
            }

            var groups = new List<ApexGroupDef>();
            foreach (var g in t.Groups)
            {
                if (string.IsNullOrEmpty(g.Id))
                {
                    continue;
                }

                var options = new List<ApexOptionDef>();
                foreach (var o in g.Options)
                {
                    if (string.IsNullOrEmpty(o.Id))
                    {
                        continue;
                    }

                    options.Add(MapOption(o));
                }

                groups.Add(new ApexGroupDef
                {
                    Id = g.Id,
                    NameResKey = $"Apex.Set.Group.{g.Id}",
                    NameEn = g.GroupEn ?? g.Group ?? g.Id,
                    Options = options,
                });
            }

            tabs.Add(new ApexTabDef
            {
                Id = t.Id,
                NameResKey = $"Apex.Set.Tab.{t.Id}",
                NameEn = t.TabEn ?? t.Tab ?? t.Id,
                Groups = groups,
            });
        }

        return new ApexSettingsCatalog
        {
            GameBuild = dto.Meta?.GameBuild ?? string.Empty,
            Tabs = tabs,
        };
    }

    private static ApexOptionDef MapOption(OptionDto o)
    {
        var type = (o.Type?.Trim().ToLowerInvariant()) switch
        {
            "slider" => ApexOptionType.Slider,
            "toggle" => ApexOptionType.Toggle,
            "keybind" => ApexOptionType.Keybind,
            "button" => ApexOptionType.Button,
            _ => ApexOptionType.Dropdown,
        };

        var values = o.Values ?? new List<string>();
        string? defaultStr = NormalizeScalar(o.DefaultValue);

        double min = 0, max = 100, step = 1, def = 50;
        int decimals = 0;
        bool percent = o.Range?.Contains('%') == true;
        bool discrete = o.Range?.Contains("离散") == true;

        var m = System.Text.RegularExpressions.Regex.Match(o.Range ?? string.Empty,
            @"(-?\d+(?:\.\d+)?)\s*-\s*(-?\d+(?:\.\d+)?)");
        if (m.Success)
        {
            min = double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
            max = double.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
            if (max < min) (min, max) = (max, min);
        }

        var parsedDef = TryParseNumber(defaultStr);
        if (parsedDef is null)
        {
            def = m.Success ? (min + max) / 2 : 50;
        }
        else
        {
            def = parsedDef.Value;
        }

        if (!m.Success)
        {
            // 无 range 的滑条：演示区间（0 ~ 默认×3，下限 10）
            min = 0;
            max = Math.Max(def * 3, 10);
        }

        step = (discrete || (min % 1 == 0 && max % 1 == 0)) ? 1 : 0.1;
        decimals = step < 1 ? 1 : 0;
        def = Math.Clamp(def, min, max);

        // 锁定项：PC 菜单不可操作（跨平台开关）
        bool locked = (o.Note?.Contains("PC 无法关闭") ?? false) || (o.Note?.Contains("PC 菜单中无此开关") ?? false);

        return new ApexOptionDef
        {
            Id = o.Id!,
            NameResKey = $"Apex.Set.{o.Id}.Name",
            NameEn = o.NameEn ?? o.Name ?? o.Id!,
            Type = type,
            Values = values,
            Default = type == ApexOptionType.Dropdown
                ? (defaultStr != null && values.Contains(defaultStr) ? defaultStr : values.FirstOrDefault())
                : defaultStr,
            DefaultNumber = def,
            Min = min,
            Max = max,
            Step = step,
            Decimals = decimals,
            Percent = percent,
            ConfigKey = string.IsNullOrWhiteSpace(o.ConfigKey) ? null : o.ConfigKey,
            Note = o.Note,
            IsLocked = locked,
            KeybindRows = type == ApexOptionType.Keybind ? ParseKeybindRows(values) : Array.Empty<ApexKeybindRow>(),
            // 滑条初始值走 Default（数值已归一），下拉显示值见上；开关初始态由包装 VM 从 Default 推导
        };
    }

    /// <summary>从 "标签 键1/键2" 文本拆键位行；无空格的说明性行 Keys 为空（渲染为 — 占位芯片）</summary>
    private static IReadOnlyList<ApexKeybindRow> ParseKeybindRows(IReadOnlyList<string> values)
    {
        var rows = new List<ApexKeybindRow>();
        foreach (var v in values)
        {
            var i = v.LastIndexOf(' ');
            if (i < 1)
            {
                rows.Add(new ApexKeybindRow { Label = v, Keys = Array.Empty<string>() });
                continue;
            }

            var label = v[..i];
            var keys = v[(i + 1)..].Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            rows.Add(new ApexKeybindRow { Label = label, Keys = keys });
        }

        return rows;
    }

    private static double? TryParseNumber(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var cleaned = new string(text.Where(c => char.IsDigit(c) || c is '.' or '-').ToArray());
        if (cleaned.Length == 0 || cleaned == "-" || cleaned == ".")
        {
            return null;
        }

        return double.TryParse(cleaned, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : null;
    }

    /// <summary>把 JsonElement 标量归一为字符串（字符串原样 / 数字取原文 / 布尔转 On-Off / 其余 null）</summary>
    private static string? NormalizeScalar(JsonElement? element)
    {
        if (element is null)
        {
            return null;
        }

        var v = element.Value;
        return v.ValueKind switch
        {
            JsonValueKind.String => v.GetString(),
            JsonValueKind.Number => v.GetRawText(),
            JsonValueKind.True => "On",
            JsonValueKind.False => "Off",
            _ => null,
        };
    }
}
