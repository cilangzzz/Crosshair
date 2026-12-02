using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CrosshairPro.Core.Models;

namespace CrosshairPro.App.ViewModels;

/// <summary>
/// Apex 游戏内设置目录（156 项）的 UI 包装树：Tab → 分组 → 选项。
/// P1 语义为【预演暂存】：控件可交互、变更仅记 Touched 标记（内存态），
/// SaveCommand 时统计并 Toast 提示跳过，不写 settings.cfg（见设计文档 §5.4）。
/// </summary>
public sealed class ApexTabVm
{
    public string Id { get; }

    public string NameResKey { get; }

    public string NameEn { get; }

    /// <summary>EN 副标（大写化，避免 XAML 无字距转换器的样板代码）</summary>
    public string NameEnUpper { get; }

    public ObservableCollection<ApexGroupVm> Groups { get; }

    public ApexTabVm(ApexTabDef def)
    {
        Id = def.Id;
        NameResKey = def.NameResKey;
        NameEn = def.NameEn;
        NameEnUpper = def.NameEn.ToUpperInvariant();
        Groups = new ObservableCollection<ApexGroupVm>(def.Groups.Select(g => new ApexGroupVm(g)));
    }
}

public sealed class ApexGroupVm
{
    public string NameResKey { get; }

    public string NameEn { get; }

    public string NameEnUpper { get; }

    public ObservableCollection<ApexOptionVm> Options { get; }

    public int OptionCount => Options.Count;

    public ApexGroupVm(ApexGroupDef def)
    {
        NameResKey = def.NameResKey;
        NameEn = def.NameEn;
        NameEnUpper = def.NameEn.ToUpperInvariant();
        Options = new ObservableCollection<ApexOptionVm>(def.Options.Select(o => new ApexOptionVm(o)));
    }
}

public partial class ApexOptionVm : ObservableObject
{
    public ApexOptionDef Def { get; }

    public string NameResKey => Def.NameResKey;

    public string NameEn => Def.NameEn;

    public string NameEnUpper => Def.NameEn.ToUpperInvariant();

    public ApexOptionType Type => Def.Type;

    /// <summary>下拉取值：目录 values 为空但 Default 存在时（设备枚举/分辨率等动态列表），以 Default 兜底避免下拉空白</summary>
    public IReadOnlyList<string> Values =>
        Def.Type == ApexOptionType.Dropdown && Def.Values.Count == 0 && Def.Default is not null
            ? new[] { Def.Default }
            : Def.Values;

    public string? ConfigKey => Def.ConfigKey;

    public string? Note => Def.Note;

    public bool IsLocked => Def.IsLocked;

    public IReadOnlyList<ApexKeybindRow> KeybindRows => Def.KeybindRows;

    public double Min => Def.Min;

    public double Max => Def.Max;

    public double Step => Def.Step;

    /// <summary>滑条数值显示（百分比型取整加 %，其余按目录小数位）</summary>
    public string SliderText => Def.Percent
        ? $"{Math.Round(SliderValue)}%"
        : SliderValue.ToString("F" + Def.Decimals);

    [ObservableProperty]
    private string? _selectedValue;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SliderText))]
    private double _sliderValue;

    [ObservableProperty]
    private bool _isOn;

    /// <summary>预演暂存标记：用户实际改过该选项（Save 时统计跳过数）</summary>
    public bool Touched { get; private set; }

    public ApexOptionVm(ApexOptionDef def)
    {
        Def = def;
        // 字段直接赋值（不触发 partial 钩子）：初始值不算「用户改动」
        _selectedValue = def.Type == ApexOptionType.Dropdown ? def.Default ?? def.Values.FirstOrDefault() : null;
        _sliderValue = def.Type == ApexOptionType.Slider ? def.DefaultNumber : 0;
        _isOn = def.Type == ApexOptionType.Toggle
            && def.Default is string d
            && (d.Contains("On") || d.Contains("开启") || d.Contains("启用") || d.Contains("Enabled"));
    }

    public void ResetTouched() => Touched = false;

    partial void OnSelectedValueChanged(string? value) => Touched = true;

    partial void OnIsOnChanged(bool value) => Touched = true;

    partial void OnSliderValueChanged(double value) => Touched = true;
}
