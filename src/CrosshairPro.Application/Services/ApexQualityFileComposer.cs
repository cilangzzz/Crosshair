using System.Text;
using CrosshairPro.Core.Models;

namespace CrosshairPro.Application.Services;

/// <summary>
/// 带注释的 Apex 画质配置文件生成器：
/// 上层 = 画质设置（videoconfig.txt 通道，KeyValues 结构），下层 = 游戏内设置（settings.cfg 通道）；
/// 分组横幅与逐项注释保留爬取目录的分组归属设计（zh 名经 localize 委托取 resx），值取自当前实时模型。
/// 未建模选项（file=none 或模型无对应属性）以注释占位行保持分组完整性。
/// </summary>
public static class ApexQualityFileComposer
{
    public static string Compose(
        ApexSettingsCatalog catalog,
        IReadOnlyList<ApexOptionMappingDef> mappings,
        ApexVideoConfig vc,
        ApexSettingsConfig sc,
        string generatedAt,
        Func<string, string> localize)
    {
        var byId = mappings.ToDictionary(m => m.Id, StringComparer.Ordinal);
        var upper = new StringBuilder();
        var lower = new StringBuilder();
        var banner = new StringBuilder();

        banner.AppendLine("// ═══════════════════════════════════════════════════════════════");
        banner.AppendLine("// Apex Legends 画质配置 — CrosshairPro 生成（Season 31 目录）");
        banner.AppendLine($"// 生成时间：{generatedAt}");
        banner.AppendLine("// 结构：上层「画质设置」段写入 videoconfig.txt（KeyValues）");
        banner.AppendLine("//       下层「游戏内设置」段写入 settings.cfg（Valve CFG）");
        banner.AppendLine("// 每行注释标注归属与含义；分组横幅与游戏内菜单分组一一对应。");
        banner.AppendLine("// ⚠ 写入前退出游戏；confidence=low 的档位（注释标注）建议真机验证后再用。");
        banner.AppendLine("// ═══════════════════════════════════════════════════════════════");
        banner.AppendLine();

        foreach (var tab in catalog.Tabs)
        {
            var tabZh = localize(tab.NameResKey);
            var tabEn = tab.NameEn.ToUpperInvariant();

            foreach (var group in tab.Groups)
            {
                var groupZh = localize(group.NameResKey);
                var head = $"// ═══ [{tabZh} / {tabEn}] {groupZh} / {group.NameEn.ToUpperInvariant()} ═══";
                var upperGroup = new List<string>();
                var lowerGroup = new List<string>();
                var upperPlaceholder = new List<string>();
                var lowerPlaceholder = new List<string>();

                foreach (var opt in group.Options)
                {
                    byId.TryGetValue(opt.Id, out var map);
                    var optZh = localize(opt.NameResKey);
                    var comment = BuildComment(optZh, opt.NameEn, opt.Note, map);

                    if (map is null || map.File == ApexConfigFile.None || map.Kind == "none"
                        || string.IsNullOrWhiteSpace(map.Convar))
                    {
                        lowerPlaceholder.Add($"// 未建模：{comment}");
                        continue;
                    }

                    var convars = map.Convar
                        .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                        .ToList();
                    if (convars.Count == 0)
                    {
                        lowerPlaceholder.Add($"// 未建模：{comment}");
                        continue;
                    }

                    var primaryRaw = ApexSettingValueResolver.ReadText(convars[0], vc, sc);
                    if (primaryRaw is null)
                    {
                        lowerPlaceholder.Add($"// 未建模（模型无 {convars[0]}）：{comment}");
                        continue;
                    }

                    var lines = convars
                        .Select((cv, i) => FormatConvarLine(cv, vc, sc, i == 0 ? comment : "    └ 同组伴生键"))
                        .ToList();

                    if (map.File == ApexConfigFile.VideoConfig)
                    {
                        upperGroup.AddRange(lines);
                    }
                    else if (map.File == ApexConfigFile.Settings)
                    {
                        lowerGroup.AddRange(lines);
                    }
                    else // Both：双通道并存项写入两段
                    {
                        upperGroup.AddRange(lines);
                        lowerGroup.AddRange(lines);
                    }
                }

                if (upperGroup.Count > 0 || upperPlaceholder.Count > 0)
                {
                    upper.AppendLine(head);
                    upperGroup.ForEach(l => upper.AppendLine(l));
                    upperPlaceholder.ForEach(l => upper.AppendLine(l));
                    upper.AppendLine();
                }

                if (lowerGroup.Count > 0 || lowerPlaceholder.Count > 0)
                {
                    lower.AppendLine(head);
                    lowerGroup.ForEach(l => lower.AppendLine(l));
                    lowerPlaceholder.ForEach(l => lower.AppendLine(l));
                    lower.AppendLine();
                }
            }
        }

        var sb = new StringBuilder();
        sb.Append(banner);
        sb.AppendLine("// ─────────────────────────────────────────────");
        sb.AppendLine("// 上层 · 画质设置（→ videoconfig.txt）");
        sb.AppendLine("// ─────────────────────────────────────────────");
        sb.AppendLine();
        sb.AppendLine("\"VideoConfig\"");
        sb.AppendLine("{");
        foreach (var line in upper.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var l = line.TrimEnd('\r');
            sb.AppendLine("    " + l);
        }
        sb.AppendLine("}");
        sb.AppendLine();
        sb.AppendLine("// ─────────────────────────────────────────────");
        sb.AppendLine("// 下层 · 游戏内设置（→ settings.cfg）");
        sb.AppendLine("// ─────────────────────────────────────────────");
        sb.AppendLine();
        sb.Append(lower);
        sb.AppendLine("// ═══════════════════════════════════════════════════════════════");
        sb.AppendLine("// 生成结束。写入前务必备份原文件（CrosshairPro 的「备份」按钮可做）。");
        sb.AppendLine("// ═══════════════════════════════════════════════════════════════");
        return sb.ToString();
    }

    private static string BuildComment(string nameZh, string nameEn, string? note, ApexOptionMappingDef? map)
    {
        var text = $"{nameZh} ({nameEn})";
        if (!string.IsNullOrEmpty(note))
        {
            var n = note.Length > 80 ? note[..80] + "…" : note;
            text += " — " + n;
        }

        if (map is { Confidence: "low" })
        {
            text += " 【档位待真机验证】";
        }

        return text;
    }

    private static string FormatConvarLine(string convar, ApexVideoConfig vc, ApexSettingsConfig sc, string comment)
    {
        var value = ApexSettingValueResolver.ReadText(convar, vc, sc) ?? "?";
        return convar.StartsWith("setting.", StringComparison.OrdinalIgnoreCase)
            ? $"\"{convar}\"    \"{value}\"    // {comment}"
            : $"{convar} \"{value}\"    // {comment}";
    }
}
