using System.Text.RegularExpressions;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CrosshairPro.Application.Interfaces;
using CrosshairPro.App.Localization;
using CrosshairPro.Core.Enums;
using CrosshairPro.Core.Models;

namespace CrosshairPro.App.ViewModels;

/// <summary>
/// 准心配置页面 ViewModel
/// 管理准心配置、预设、预览渲染
/// </summary>
public partial class CrosshairViewModel : ObservableObject
{
    [ObservableProperty]
    private CrosshairConfig _config;

    [ObservableProperty]
    private bool _isCrosshairVisible = true;

    [ObservableProperty]
    private string _statusMessage = LocalizationProvider.Instance["Status.CrosshairEnabled"];

    [ObservableProperty]
    private string _currentPresetName = LocalizationProvider.Instance["Preset.Default"];

    [ObservableProperty]
    private int _selectedStyleIndex;

    private readonly IPresetService _presetService;
    private readonly IConfigurationService _configService;
    private string? _currentPresetId;
    private bool _isInitializing = true;
    private bool _updatingPresets;
    // 最近一次非抑制选中的预设 Id：列表整体替换或瞬时加载失败清空选中后，重载时据此无副作用恢复，
    // 避免把"选中实例被换掉"误判为"预设已删除"而回退默认、静默重置当前配置
    private string? _lastSelectedPresetId;

    public CrosshairViewModel(
        IPresetService presetService,
        IConfigurationService configService)
    {
        _presetService = presetService;
        _configService = configService;

        _config = _configService.GetCurrentConfig();
        SubscribeConfigEvents(_config);

        InitializeAsync().ConfigureAwait(false);
    }

    /// <summary>
    /// 异步初始化：加载预设并恢复上次使用的配置
    /// </summary>
    private async Task InitializeAsync()
    {
        try
        {
            // 1. 加载应用状态
            _currentPresetId = await _presetService.GetCurrentPresetIdAsync();
            var savedPresetId = _currentPresetId;

            // 2. 加载所有预设
            await LoadPresets();

            // 3. 尝试恢复上次使用的预设
            if (!string.IsNullOrEmpty(savedPresetId))
            {
                var targetPreset = Presets.FirstOrDefault(p => p.Id == savedPresetId);
                if (targetPreset != null)
                {
                    SelectedPreset = targetPreset;
                    _configService.CopyConfig(targetPreset.Config, Config);
                    SelectedStyleIndex = (int)Config.Style;
                    CurrentPresetName = targetPreset.Name;
                    ShowToast(LocalizationProvider.GetFormatted("Toast.PresetRestored", targetPreset.Name));
                }
                else
                {
                    _currentPresetId = "default";
                    SelectedPreset = Presets.FirstOrDefault();
                    ShowToast(LocalizationProvider.Get("Toast.PresetNotFound"));
                }
            }
            else
            {
                _currentPresetId = "default";
                SelectedPreset = Presets.FirstOrDefault();
            }

            _isInitializing = false;

            ConfigUpdated?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Failed to initialize CrosshairViewModel");
            _isInitializing = false;
            SelectedPreset = Presets.FirstOrDefault();
            ShowToast(LocalizationProvider.Get("Toast.ConfigLoadFailed"));
        }
    }

    // ==================== 事件 ====================

    public event EventHandler? ConfigUpdated;
    public event EventHandler? ToggleCrosshairRequested;
    public event EventHandler? SelectImageRequested;
    public event EventHandler? SavePresetRequested;
    public event EventHandler? ImportPresetRequested;
    public event EventHandler? ExportPresetRequested;
    public event EventHandler<string>? ToastRequested;

    /// <summary>
    /// 显示悬浮提示
    /// </summary>
    private void ShowToast(string message)
    {
        ToastRequested?.Invoke(this, message);
    }

    // ==================== 属性 ====================

    public string[] CrosshairStyleNames { get; } = new[]
    {
        LocalizationProvider.Get("CrosshairStyle.Cross"),
        LocalizationProvider.Get("CrosshairStyle.Dot"),
        LocalizationProvider.Get("CrosshairStyle.Circle"),
        LocalizationProvider.Get("CrosshairStyle.TShape"),
        LocalizationProvider.Get("CrosshairStyle.XShape"),
        LocalizationProvider.Get("CrosshairStyle.CustomImage"),
        LocalizationProvider.Get("CrosshairStyle.Custom")
    };

    public string[] PresetColors { get; } = new[]
    {
        "#00FF00", "#00FFFF", "#FFFF00", "#FF0000",
        "#FF00FF", "#FFA500", "#FFFFFF", "#000000"
    };

    /// <summary>预设列表</summary>
    [ObservableProperty]
    private List<Preset> _presets = new();

    /// <summary>当前选中的预设</summary>
    [ObservableProperty]
    private Preset? _selectedPreset;

    partial void OnSelectedStyleIndexChanged(int value)
    {
        if (value >= 0 && value < Enum.GetValues(typeof(CrosshairStyle)).Length)
            Config.Style = (CrosshairStyle)value;
    }

    partial void OnSelectedPresetChanged(Preset? value)
    {
        if (value == null || _updatingPresets) return;
        _lastSelectedPresetId = value.Id;
        _configService.CopyConfig(value.Config, Config);
        SelectedStyleIndex = (int)Config.Style;
        CurrentPresetName = value.Name;
        _currentPresetId = value.Id;

        if (!_isInitializing)
        {
            _ = SaveCurrentStateAsync();
        }

        ConfigUpdated?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// 保存当前状态（当前使用的预设ID）
    /// </summary>
    private async Task SaveCurrentStateAsync()
    {
        try
        {
            await _presetService.SetCurrentPresetAsync(_currentPresetId ?? "default");
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Failed to save app state");
        }
    }

    // ==================== 命令 ====================

    [RelayCommand]
    private void SetColor(string color) => Config.Color = color;

    [RelayCommand]
    private void SelectImage() => SelectImageRequested?.Invoke(this, EventArgs.Empty);

    [RelayCommand]
    private void ToggleCrosshair()
    {
        IsCrosshairVisible = !IsCrosshairVisible;
        StatusMessage = IsCrosshairVisible
            ? LocalizationProvider.Get("Status.CrosshairEnabled")
            : LocalizationProvider.Get("Status.CrosshairDisabled");
        ToggleCrosshairRequested?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void ResetConfig()
    {
        var defaultConfig = _configService.CreateDefaultConfig();
        _configService.CopyConfig(defaultConfig, Config);
        SelectedStyleIndex = (int)Config.Style;
        CurrentPresetName = LocalizationProvider.Get("Preset.Default");
        _currentPresetId = "default";
        SubscribeConfigEvents(Config);

        _ = SaveCurrentStateAsync();

        ConfigUpdated?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    private void SavePreset() => SavePresetRequested?.Invoke(this, EventArgs.Empty);

    [RelayCommand]
    private void ImportPreset() => ImportPresetRequested?.Invoke(this, EventArgs.Empty);

    [RelayCommand]
    private void ExportPreset() => ExportPresetRequested?.Invoke(this, EventArgs.Empty);

    [RelayCommand]
    private async Task DeletePreset(Preset? preset)
    {
        if (preset == null || preset.IsDefault) return;
        try
        {
            await _presetService.DeletePresetAsync(preset.Id);
            await LoadPresets();
        }
        catch (Exception ex)
        {
            Serilog.Log.Error(ex, "Failed to delete preset");
        }
    }

    // ==================== 业务方法 ====================

    /// <summary>
    /// 保存预设（由 MainWindow 调用，传入用户输入的名称）
    /// </summary>
    public async Task SavePresetWithNameAsync(string name)
    {
        // 重名处理：已存在同名预设时在末尾追加数字序号
        var finalName = GetUniquePresetName(name.Trim());

        var preset = new Preset
        {
            Name = finalName,
            Config = _configService.CloneConfig(Config),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _presetService.SavePresetAsync(preset);
        await LoadPresets();

        SelectedPreset = Presets.FirstOrDefault(p => p.Id == preset.Id) ?? Presets.FirstOrDefault();
        CurrentPresetName = finalName;
        _currentPresetId = preset.Id;

        await SaveCurrentStateAsync();

        ShowToast(LocalizationProvider.GetFormatted("Toast.PresetSaved", finalName));
    }

    /// <summary>
    /// 生成不与现有预设重名的名称：重名时在末尾追加数字序号（"x" → "x (1)" → "x (2)"）；
    /// 名称本身已带序号时从下一号续起（"x (1)" → "x (2)"）
    /// </summary>
    private string GetUniquePresetName(string name)
    {
        if (Presets.All(p => p.Name != name))
            return name;

        var baseName = name;
        var next = 1;
        var match = Regex.Match(name, @"^(.*) \((\d+)\)$");
        if (match.Success && int.TryParse(match.Groups[2].Value, out var parsed))
        {
            baseName = match.Groups[1].Value;
            next = parsed + 1;
        }

        var candidate = $"{baseName} ({next})";
        while (Presets.Any(p => p.Name == candidate))
        {
            next++;
            candidate = $"{baseName} ({next})";
        }
        return candidate;
    }

    /// <summary>
    /// 从文件导入预设
    /// </summary>
    public async Task ImportPresetFromFileAsync(string filePath)
    {
        try
        {
            var preset = await _presetService.ImportPresetAsync(filePath);
            await LoadPresets();
            // ImportPresetAsync 返回的是保存前实例；列表已重载，按 Id 选中列表内实例保证绑定一致
            SelectedPreset = Presets.FirstOrDefault(p => p.Id == preset.Id) ?? preset;
            _currentPresetId = preset.Id;
            await SaveCurrentStateAsync();
            ShowToast(LocalizationProvider.GetFormatted("Toast.PresetImported", preset.Name));
        }
        catch (Exception ex)
        {
            ShowToast(LocalizationProvider.GetFormatted("Toast.ImportFailed", ex.Message));
        }
    }

    /// <summary>
    /// 导出当前配置到文件
    /// </summary>
    public async Task ExportPresetToFileAsync(string filePath)
    {
        try
        {
            var preset = new Preset
            {
                Name = CurrentPresetName,
                Config = _configService.CloneConfig(Config)
            };
            await _presetService.ExportPresetAsync(preset, filePath);
            ShowToast(LocalizationProvider.GetFormatted("Toast.ConfigExported", System.IO.Path.GetFileName(filePath)));
        }
        catch (Exception ex)
        {
            ShowToast(LocalizationProvider.GetFormatted("Toast.ExportFailed", ex.Message));
        }
    }

    /// <summary>
    /// 加载所有预设
    /// </summary>
    private async Task LoadPresets()
    {
        try
        {
            var presets = await _presetService.LoadAllPresetsAsync();

            // 合成默认预设名称随界面语言本地化（PresetService 无本地化资源，固定为中文）
            var defaultName = LocalizationProvider.Get("Preset.Default");
            foreach (var p in presets)
            {
                if (p.IsDefault && p.Name != defaultName)
                    p.Name = defaultName;
            }

            // 列表每次整体替换（JSON 反序列化新实例 + 重新合成默认预设），旧选中实例必然不在
            // 新列表中；ComboBox/弹窗列表的 SelectedItem 绑定会因此清空并 null 回推，若不按 Id
            // 保全，下方"回退到默认"分支会把当前配置静默重置为默认预设。重解析在
            // _updatingPresets 抑制下进行（同 Id 语义不变，不触发 CopyConfig/持久化）
            var selectedId = SelectedPreset?.Id;
            _updatingPresets = true;
            try
            {
                Presets = presets.ToList();

                if (selectedId != null)
                    SelectedPreset = Presets.FirstOrDefault(p => p.Id == selectedId);
            }
            finally
            {
                _updatingPresets = false;
            }

            if (!_isInitializing && (SelectedPreset == null || !Presets.Any(p => p.Id == SelectedPreset.Id)))
            {
                // 选中丢失先按最近选中 Id 无副作用恢复（如上次加载瞬时失败清空过选中）：该预设并未真被
                // 删除，不能走 CopyConfig 重置配置；Id 确实不存在（如删除了当前选中预设）才回退默认
                var restored = _lastSelectedPresetId == null
                    ? null
                    : Presets.FirstOrDefault(p => p.Id == _lastSelectedPresetId);
                if (restored != null)
                {
                    _updatingPresets = true;
                    try
                    {
                        SelectedPreset = restored;
                    }
                    finally
                    {
                        _updatingPresets = false;
                    }
                }
                else
                {
                    SelectedPreset = Presets.FirstOrDefault();
                }
            }
        }
        catch
        {
            // 降级列表同样整体替换，纳入抑制块：按最近选中 Id 尽力恢复（如正在使用默认预设时 UI 选中
            // 不丢）；恢复失败留 null 即可，后续成功重载经 _lastSelectedPresetId 恢复（见上方回退分支），
            // 异常路径本身不得重置当前配置
            _updatingPresets = true;
            try
            {
                Presets = new List<Preset>
                {
                    new()
                    {
                        Id = "default",
                        Name = LocalizationProvider.Get("Preset.Default"),
                        Config = new CrosshairConfig(),
                        IsDefault = true
                    }
                };

                if (_lastSelectedPresetId != null)
                    SelectedPreset = Presets.FirstOrDefault(p => p.Id == _lastSelectedPresetId);
            }
            finally
            {
                _updatingPresets = false;
            }
        }
    }

    // ==================== 内部方法 ====================

    private void SubscribeConfigEvents(CrosshairConfig config)
    {
        config.PropertyChanged += (s, e) => { OnPropertyChanged(nameof(Config)); ConfigUpdated?.Invoke(this, EventArgs.Empty); };
        config.Effects.PropertyChanged += (s, e) => { OnPropertyChanged(nameof(Config)); ConfigUpdated?.Invoke(this, EventArgs.Empty); };
        config.Effects.Outline.PropertyChanged += (s, e) => { OnPropertyChanged(nameof(Config)); ConfigUpdated?.Invoke(this, EventArgs.Empty); };
        config.Effects.Shadow.PropertyChanged += (s, e) => { OnPropertyChanged(nameof(Config)); ConfigUpdated?.Invoke(this, EventArgs.Empty); };
    }
}