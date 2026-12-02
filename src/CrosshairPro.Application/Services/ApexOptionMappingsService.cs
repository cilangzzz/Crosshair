using System.Globalization;
using System.Text.Json;
using CrosshairPro.Application.Interfaces;
using CrosshairPro.Core.Models;

namespace CrosshairPro.Application.Services;

/// <summary>
/// Apex 选项↔convar 映射服务：解析嵌入的 ApexOptionMappings.json（爬取合成产物）。
/// 解析异常整体降级为空映射（Find 恒 null，调用方保持目录默认值）并暴露 LastError 诊断。
/// </summary>
public sealed class ApexOptionMappingsService : IApexOptionMappings
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private readonly Dictionary<string, ApexOptionMappingDef> _byId;

    public IReadOnlyList<ApexOptionMappingDef> Mappings { get; }

    public Exception? LastError { get; }

    public ApexOptionMappingsService(string json)
    {
        List<ApexOptionMappingDef> mappings;
        try
        {
            mappings = Parse(json);
            LastError = null;
        }
        catch (Exception ex)
        {
            LastError = ex;
            mappings = new List<ApexOptionMappingDef>();
        }

        Mappings = mappings;
        _byId = mappings.ToDictionary(m => m.Id, StringComparer.Ordinal);
    }

    public static ApexOptionMappingsService CreateEmpty() => new("{}");

    public ApexOptionMappingDef? Find(string optionId)
        => optionId != null && _byId.TryGetValue(optionId, out var m) ? m : null;

    // ── DTO（必须 public：System.Text.Json 反射序列化不支持 private 嵌套类型，见 CLAUDE.md 坑点 11） ──

    public sealed class MappingsDto
    {
        public List<MappingDto> Mappings { get; set; } = new();
    }

    public sealed class MappingDto
    {
        public string? Id { get; set; }
        public string? File { get; set; }
        public string? Convar { get; set; }
        public string? Kind { get; set; }
        public List<ValueDto>? Values { get; set; }
        public string? Confidence { get; set; }
        public string? Note { get; set; }
    }

    public sealed class ValueDto
    {
        public string? Menu { get; set; }
        public string? Value { get; set; }
    }

    private static List<ApexOptionMappingDef> Parse(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new List<ApexOptionMappingDef>();
        }

        var dto = JsonSerializer.Deserialize<MappingsDto>(json, JsonOptions);
        if (dto is null)
        {
            return new List<ApexOptionMappingDef>();
        }

        var result = new List<ApexOptionMappingDef>();
        foreach (var m in dto.Mappings)
        {
            if (string.IsNullOrEmpty(m.Id))
            {
                continue;
            }

            result.Add(new ApexOptionMappingDef
            {
                Id = m.Id,
                File = (m.File?.Trim().ToLowerInvariant()) switch
                {
                    "videoconfig" => ApexConfigFile.VideoConfig,
                    "settings" => ApexConfigFile.Settings,
                    "both" => ApexConfigFile.Both,
                    _ => ApexConfigFile.None,
                },
                Convar = string.IsNullOrWhiteSpace(m.Convar) ? null : m.Convar,
                Kind = m.Kind?.Trim().ToLowerInvariant() ?? "none",
                Values = (m.Values ?? new List<ValueDto>())
                    .Where(v => !string.IsNullOrEmpty(v.Menu) && v.Value != null)
                    .Select(v => new ApexMappingValue { Menu = v.Menu!, Value = v.Value! })
                    .ToList(),
                Confidence = m.Confidence ?? "low",
                Note = m.Note ?? string.Empty,
            });
        }

        return result;
    }
}
