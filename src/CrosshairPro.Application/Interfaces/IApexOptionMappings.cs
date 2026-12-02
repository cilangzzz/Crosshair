using CrosshairPro.Core.Models;

namespace CrosshairPro.Application.Interfaces;

/// <summary>
/// 菜单选项 ↔ 配置文件/convar 映射快照（只读）。目录 JSON 由爬取工作流合成并以
/// EmbeddedResource 随 App 程序集分发（App 侧注册，同 IApexSettingsCatalog）。
/// </summary>
public interface IApexOptionMappings
{
    IReadOnlyList<ApexOptionMappingDef> Mappings { get; }

    /// <summary>按目录选项 id 查映射；未收录返回 null</summary>
    ApexOptionMappingDef? Find(string optionId);
}
