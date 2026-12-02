using CrosshairPro.Core.Models;

namespace CrosshairPro.Application.Interfaces;

/// <summary>
/// Apex 游戏内设置菜单目录（只读快照）。
/// 目录 JSON 以 EmbeddedResource 随 App 程序集分发，启动时一次性解析（App 侧注册，见 App.xaml.cs）。
/// </summary>
public interface IApexSettingsCatalog
{
    /// <summary>解析后的目录（解析失败时为空目录，渲染端静默降级）</summary>
    ApexSettingsCatalog Catalog { get; }
}
