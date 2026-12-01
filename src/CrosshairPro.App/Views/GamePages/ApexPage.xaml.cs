using System.Windows;
using System.Windows.Controls;
using CrosshairPro.App.Controls;
using CrosshairPro.App.ViewModels;

namespace CrosshairPro.App.Views.GamePages;

/// <summary>
/// Apex Legends 配置页面
/// </summary>
public partial class ApexPage : UserControl
{
    private ApexConfigViewModel? _viewModel;

    public ApexPage()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        // Unloaded 必须退订 ToastRequested：页面是 DI Singleton 的 VM，重复导航若不退订会追加订阅导致同一消息弹多次 Toast（App/pitfalls.md §16，同 Cs2Page）
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        // 从 App 获取服务
        if (App.Current is App app && app.Services != null)
        {
            _viewModel = app.Services.GetService(typeof(ApexConfigViewModel)) as ApexConfigViewModel;
            if (_viewModel != null)
            {
                DataContext = _viewModel;

                // 订阅 Toast 事件
                _viewModel.ToastRequested += OnToastRequested;
            }
        }
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (_viewModel != null)
        {
            _viewModel.ToastRequested -= OnToastRequested;
        }
    }

    private void OnToastRequested(object? sender, string message)
    {
        // 在当前窗口中显示 Toast
        // 查找合适的 Panel 容器
        if (Parent is Panel panel)
        {
            ToastNotification.ShowIn(panel, message);
        }
        else if (Window.GetWindow(this)?.Content is Panel windowPanel)
        {
            ToastNotification.ShowIn(windowPanel, message);
        }
    }

    // 父子联动之值联动：父开关经 UI 点击关闭时，子开关值同步置为关闭。
    // 用 Click 而非 Checked/Unchecked：仅用户点击时触发，加载配置/应用预设经绑定更新 IsChecked 不会误触发级联
    private void OnEnableShadowsClick(object sender, RoutedEventArgs e)
    {
        if (sender is CheckBox { IsChecked: false } &&
            DataContext is ApexConfigViewModel { VideoConfig: { } video })
        {
            video.CsmEnabled = 0;
        }
    }

    private void OnVolumetricLightingClick(object sender, RoutedEventArgs e)
    {
        if (sender is CheckBox { IsChecked: false } &&
            DataContext is ApexConfigViewModel { VideoConfig: { } video })
        {
            video.VolumetricFog = 0;
        }
    }

    // 启动项字符串失焦联动：文本模式手改后回填面板，偏离所选预设时回显切「自定义」（VM 内判断，见 NotifyLaunchOptionsEdited）
    private void OnLaunchOptionsBoxLostFocus(object sender, RoutedEventArgs e)
    {
        if (DataContext is ApexConfigViewModel viewModel)
        {
            viewModel.NotifyLaunchOptionsEdited();
        }
    }
}