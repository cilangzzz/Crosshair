using System.Globalization;
using CrosshairPro.Core.Models;

namespace CrosshairPro.Application.Services;

/// <summary>
/// convar ↔ 配置模型取值解析器：把 convar 键名映射到 ApexVideoConfig / ApexSettingsConfig 的
/// 公共属性（Pascal 化 + 忽略大小写 + 少量别名），用于把「从游戏文件载入的当前配置」回填到目录
/// 预演区，以及按当前模型值生成带注释的配置文件。
/// </summary>
public static class ApexSettingValueResolver
{
    /// <summary>convar → 模型属性名的别名（命名规则推导不出的键）</summary>
    private static readonly Dictionary<string, string> Aliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["m_nRefreshRate"] = "RefreshRate",
        ["m_nResolutionScale"] = "ResolutionScale",
    };

    private static readonly Dictionary<string, System.Reflection.PropertyInfo?> PropCache = new();

    /// <summary>
    /// 读取 convar 当前数值。file=videoconfig 时查 ApexVideoConfig（键含 setting. 前缀），
    /// 否则查 ApexSettingsConfig。模型未建模/键不可解析返回 null。
    /// </summary>
    public static double? ReadNumber(string convar, ApexVideoConfig? vc, ApexSettingsConfig? sc)
    {
        if (string.IsNullOrWhiteSpace(convar))
        {
            return null;
        }

        var isVideo = convar.StartsWith("setting.", StringComparison.OrdinalIgnoreCase);
        var target = isVideo ? (object?)vc : sc;
        if (target is null)
        {
            return null;
        }

        var prop = ResolveProperty(isVideo ? typeof(ApexVideoConfig) : typeof(ApexSettingsConfig), convar);
        if (prop is null)
        {
            return null;
        }

        try
        {
            var value = prop.GetValue(target);
            return value is null ? null : Convert.ToDouble(value, CultureInfo.InvariantCulture);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>读取 convar 当前原始文本（数值按 InvariantCulture 格式化）</summary>
    public static string? ReadText(string convar, ApexVideoConfig? vc, ApexSettingsConfig? sc)
    {
        var num = ReadNumber(convar, vc, sc);
        if (num is null)
        {
            return null;
        }
        // 整数值去 .0 后缀（videoconfig/settings 惯例为整数字面量）
        return num.Value == Math.Truncate(num.Value) && Math.Abs(num.Value) < 1e15
            ? Math.Truncate(num.Value).ToString("0", CultureInfo.InvariantCulture)
            : num.Value.ToString("0.0######", CultureInfo.InvariantCulture);
    }

    private static System.Reflection.PropertyInfo? ResolveProperty(Type type, string convar)
    {
        var cacheKey = type.Name + "|" + convar;
        if (PropCache.TryGetValue(cacheKey, out var cached))
        {
            return cached;
        }

        var key = convar.StartsWith("setting.", StringComparison.OrdinalIgnoreCase)
            ? convar["setting.".Length..]
            : convar;

        string propName;
        if (Aliases.TryGetValue(key, out var alias))
        {
            propName = alias;
        }
        else
        {
            var parts = key.Split('_', StringSplitOptions.RemoveEmptyEntries);
            propName = string.Join("", parts.Select(p => char.ToUpperInvariant(p[0]) + p[1..]));
        }

        var prop = type.GetProperty(propName,
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.IgnoreCase);
        PropCache[cacheKey] = prop;
        return prop;
    }
}
