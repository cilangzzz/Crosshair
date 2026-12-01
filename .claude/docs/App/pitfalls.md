# CrosshairPro.App - 坑点

## 1. OverlayWindow 鼠标穿透设置

在 `AllowsTransparency=true` 的窗口中，不能同时设置 `WS_EX_LAYERED`，否则窗口会不可见：

```csharp
// ❌ 错误：会导致窗口不可见
SetWindowLong(_hwnd, GWL_EXSTYLE, exStyle | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_LAYERED);

// ✅ 正确：WPF 的 AllowsTransparency 已经处理了分层窗口
SetWindowLong(_hwnd, GWL_EXSTYLE, exStyle | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW);
```

## 2. WPF Shape 透明度设置

在透明窗口中，必须对每个 Shape 单独设置 Opacity，而不是在 Canvas 上设置：

```csharp
// ❌ 错误：Canvas.Opacity 会导致整个窗口不可见
_canvas.Opacity = 0.5;

// ✅ 正确：在每个 Shape 上单独设置
var line = new Line { ..., Opacity = shapeOpacity };
```

## 3. 配置深拷贝

`CrosshairViewModel.SavePresetWithNameAsync()` 必须使用 `CloneConfig()` 创建深拷贝（`MainViewModel.SavePresetWithNameAsync` 只是转发到它）：

```csharp
// ❌ 错误：直接引用会导致预设随当前配置变化
var preset = new Preset { Config = Config };

// ✅ 正确：使用深拷贝
var preset = new Preset { Config = _configService.CloneConfig(Config) };
```

## 4. 配置变更事件订阅

`CrosshairConfig` 的嵌套对象（Effects、Outline、Shadow）属性变更需要递归手动订阅。CrosshairViewModel 用它触发 ConfigUpdated，OverlayWindow 用它触发重绘，两处都要订阅完整层级：

```csharp
// CrosshairViewModel.SubscribeConfigEvents / OverlayWindow 构造函数中
config.PropertyChanged += ...;
config.Effects.PropertyChanged += ...;
config.Effects.Outline.PropertyChanged += ...;
config.Effects.Shadow.PropertyChanged += ...;
```

漏订阅某一层（如只订阅 Config 本身）会导致嵌套属性变化时覆盖窗口不重绘。

## 5. 默认预设不可删除

删除预设前必须检查 `IsDefault` 标记：

```csharp
private async Task DeletePreset(Preset? preset)
{
    if (preset == null || preset.IsDefault) return;  // 默认预设不可删除
    await _presetService.DeletePresetAsync(preset.Id);
    await LoadPresets();
}
```

## 6. 颜色选择器 RadioButton 分组

CrosshairPage 的颜色选择使用 `RadioButton` 分组，必须设置 `GroupName`；命令绑定相对源是 UserControl（页面 DataContext 是 CrosshairViewModel，不是 Window）：

```xml
<RadioButton Foreground="{Binding}"
             GroupName="CrosshairColor"  <!-- 必须设置分组名 -->
             Style="{StaticResource ColorSwatchRadio}"
             Command="{Binding DataContext.SetColorCommand, RelativeSource={RelativeSource AncestorType=UserControl}}"
             CommandParameter="{Binding}"/>
```

自定义颜色按钮也必须加入同一 GroupName，否则选预设色后自定义按钮仍保持选中态。

## 7. ComboBox 冻结问题

自定义 ComboBox 模板（ControlStyles.xaml 的 CustomComboBox）时，必须设置 `ClickMode="Press"` 和 `Focusable="False"`：

```xml
<!-- ToggleButton: ClickMode="Press" 防止冻结 -->
<ToggleButton IsChecked="{Binding IsDropDownOpen, RelativeSource={RelativeSource TemplatedParent}, Mode=TwoWay}"
              Focusable="False" ClickMode="Press"/>

<!-- Popup: Focusable="False" 防止焦点问题 -->
<Popup IsOpen="{TemplateBinding IsDropDownOpen}" AllowsTransparency="True" Focusable="False"/>
```

## 8. 托盘菜单上下文关闭

托盘右键菜单需要手动调用 `SetForegroundWindow` 才能正确响应外部点击关闭：

```csharp
_trayIcon.TrayRightMouseDown += (s, e) =>
{
    // GetCursorPos + TransformFromDevice 手动定位到鼠标位置（像素→WPF 单位）
    menu.Placement = PlacementMode.AbsolutePoint;
    menu.IsOpen = true;

    // 关键：激活菜单窗口，使其能正确接收外部点击关闭事件
    var hwndSource = PresentationSource.FromVisual(menu) as HwndSource;
    if (hwndSource != null) SetForegroundWindow(hwndSource.Handle);
};
```

## 9. 主窗口关闭行为

主窗口关闭时默认最小化到托盘，只有真正退出时才关闭：

```csharp
private bool _isReallyClosing;  // 标记是否真正退出

protected override void OnClosing(CancelEventArgs e)
{
    if (!_isReallyClosing) { e.Cancel = true; Hide(); return; }
    base.OnClosing(e);
}

private void ReallyExit()
{
    _isReallyClosing = true;
    _trayIcon?.Dispose();   // 必须先释放托盘图标，否则退出后残留
    _overlayWindow.Close();
    Close();
    System.Windows.Application.Current.Shutdown();
}
```

## 10. 预览 Canvas Z-Order

CrosshairPage 预览区域使用两个 Canvas，网格 Canvas 必须在准心 Canvas 下层：

```xml
<Canvas x:Name="GridCanvas" Margin="20,36,20,20" ClipToBounds="True"/>      <!-- 网格在下 -->
<Canvas x:Name="CrosshairCanvas" Margin="20,36,20,20" ClipToBounds="True"/>  <!-- 准心在上 -->
```

两块画布的 ActualWidth/ActualHeight 为 0 时（未完成布局），RenderCrosshair 会回退到 300x300 兜底值，首帧渲染需通过 `Dispatcher.BeginInvoke(..., DispatcherPriority.Loaded)` 推迟。

## 11. 自定义图片加载

加载自定义图片时必须使用 `BitmapCacheOption.OnLoad` 并 `Freeze()`：

```csharp
var bitmap = new BitmapImage();
bitmap.BeginInit();
bitmap.UriSource = new Uri(path, UriKind.Absolute);
bitmap.CacheOption = BitmapCacheOption.OnLoad;  // 必须设置，否则文件被占用
bitmap.EndInit();
bitmap.Freeze();  // 必须冻结，否则跨线程访问会报错
```

OverlayWindow.AddImage 已包含该逻辑；图片未设置或路径不存在时回退绘制当前准心颜色的十字（RenderCrosshair 的 else 分支），仅当图片存在但 BitmapImage 加载抛异常时才回退红色小十字（AddImage 的 catch 分支），不要让覆盖窗口崩溃。

## 12. 样式索引与枚举对应

`SelectedStyleIndex` 与 `CrosshairStyle` 枚举值对应，修改时需检查边界：

```csharp
partial void OnSelectedStyleIndexChanged(int value)
{
    if (value >= 0 && value < Enum.GetValues(typeof(CrosshairStyle)).Length)
        Config.Style = (CrosshairStyle)value;
}
```

CrosshairPage.xaml 的可见性 DataTrigger 以 `SelectedStyleIndex` 为条件：`Value=5` 控制选择自定义图片按钮，`Value=6` 控制打开画板按钮面板——枚举顺序调整会同时破坏这两个触发器。

`SelectedStyleIndex` 在 `InitializeAsync`/`OnSelectedPresetChanged`/`ResetConfig` 三处按 `(int)Config.Style` 回填同步；同步写在 CopyConfig 之后，故 CopyConfig 过程中 Config 的属性通知到达页面时索引可能仍是旧值（页面 Config.PropertyChanged 处理仅按当前配置重渲染预览，不依赖该索引的即时性）。

## 13. Toast 窗口定位

ToastManager 定位悬浮窗口时，必须检查 owner 是否最小化：

```csharp
if (owner != null && owner.WindowState == WindowState.Normal)
{
    window.Left = ownerCenterX - window.ActualWidth / 2;
    window.Top = ownerBottom - window.ActualHeight - 60;
}
else
{
    window.Left = (screenWidth - window.ActualWidth) / 2;
    window.Top = screenHeight - window.ActualHeight - 80;
}
// 之后还要钳制左/右边界，防止超屏
```

## 14. Win32 圆角窗口

Windows 11+ 使用 DWM API 设置窗口圆角，必须包在 try-catch 中（旧系统没有该 API）：

```csharp
[DllImport("dwmapi.dll")]
private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
private const int DWMWCP_ROUND = 2;

private void OnSourceInitialized(object? sender, EventArgs e)
{
    try
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        int preference = DWMWCP_ROUND;
        DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref preference, sizeof(int));
    }
    catch { /* Not Windows 11+ */ }
}
```

## 15. 预设切换时保存状态

`CrosshairViewModel.OnSelectedPresetChanged` 切换预设后需要保存当前预设 ID，以便下次启动恢复；初始化阶段（_isInitializing）不要保存：

```csharp
partial void OnSelectedPresetChanged(Preset? value)
{
    if (value == null) return;
    _configService.CopyConfig(value.Config, Config);
    CurrentPresetName = value.Name;
    _currentPresetId = value.Id;

    if (!_isInitializing)
    {
        _ = SaveCurrentStateAsync();  // 保存当前状态
    }

    ConfigUpdated?.Invoke(this, EventArgs.Empty);
}
```

## 16. 单例 VM 事件订阅必须 Loaded/Unloaded 配对（ApexPage Toast 重复订阅，已修复）

`ApexConfigViewModel` 是 DI Singleton：页面每次导航重建都会在 OnLoaded 追加一个 `ToastRequested` 订阅，不退订则同一消息弹出多次 Toast。ApexPage 曾只订阅不退订（2026-11 及之前），**2026-12-01 已修复**（`_viewModel` 字段 + OnUnloaded 退订，对齐 Cs2Page 范式）；规则本身不变——单例 ViewModel 的事件订阅必须与 Unloaded 退订配对，新增游戏页一律照做：

```csharp
// 正确写法（Cs2Page / ApexPage 2026-12-01 起）
private async void OnLoaded(object s, RoutedEventArgs e)
{
    _viewModel.ToastRequested += OnToastRequested;   // 订阅
    await _viewModel.LoadAsync();
}
private void OnUnloaded(object s, RoutedEventArgs e)
    => _viewModel?.ToastRequested -= OnToastRequested; // 退订
```

## 17. Cs2Page 按 Sections 固定索引绑定（已解决）

Cs2Page.xaml 曾通过 `Sections[x].Items[y]` 硬编码索引绑定配置项，调整 `CreateCS2Strategy()` 的分区/条目顺序会静默错绑。2026-10 起改为 `ItemsControl` + `ConfigItemTemplateSelector`（按 `ConfigItemType` 选统一行模板）直接渲染 `Sections[x].Items`，项级索引绑定已消除；仅分区级 `Sections[x]` 保留。背景与细节见 [../GameConfig/CS2/pitfalls.md](../GameConfig/CS2/pitfalls.md) §18。

## 18. 运行时切换语言不会更新已生成的文本

`LocalizationProvider.SetCulture` 只会刷新通过 `{loc:Loc}` / 索引器 Binding 的 XAML 元素。以下内容在构造时按当时语言一次性生成，切换语言后保持旧值：

- `CrosshairViewModel.CrosshairStyleNames`（样式下拉框选项）
- `ApexConfigViewModel` 的各选项集合（TextureQualityOptions / WindowModeOptions 等字典以本地化文本作键；LaunchOptionPresets 为 ObservableCollection<string>，4 项均取 `LocalizationProvider.Get` 结果——第 3 项「调试模式」原为硬编码中文，2026-12-01 改 `Apex.Preset.Debug`；预设按钮匹配已改稳定令牌，不再依赖这些文案）
- 各 ViewModel 的 `StatusMessage` / `CurrentPresetName` 历史值

在代码后置中取词应每次调用 `LocalizationProvider.Get(key)`（不要缓存结果），需要语言级联更新的列表应在语言切换事件后重建。

## 19. CrosshairPage 调试日志（已移除）

CrosshairPage 曾内置 `Log()`/`LogFile` 把每个事件（DataContextChanged、每次渲染、每次属性变更）追加写入 `%APPDATA%\CrosshairPro\crosshair_page.log`，无开关、无上限。2026-11-09 画板编辑器 v2 重构时已随 v1 内联画板代码整体删除，不再生成日志；历史残留的 log 文件不会被清理也不再写入，可手动删除。需要诊断输出时走 Serilog（现行约定：仅 ViewModel 记录异常）。

## 20. OverlayWindow 使用配置副本

OverlayWindow 持有独立的 `CrosshairConfig _config`，外部修改 ViewModel 的 Config 不会自动反映到覆盖窗口，必须经过：

```
CrosshairViewModel.Config 变更 → ConfigUpdated 事件
  → MainWindow 订阅回调 → _overlayWindow.UpdateConfig(config)（内部 CopyFrom）
```

新增修改配置的入口时，如果绕过了 ConfigUpdated 事件（例如直接改 Config 后只刷新预览页），覆盖层会停留在旧配置。

## 21. 预览与覆盖窗口的 T 形方向不一致

OverlayWindow.RenderCrosshair 绘制 TShape 为倒 T（竖线朝下，注释说明是 FPS 标准、不遮挡目标上方）；CrosshairPage 与 CrosshairPreview 控件的预览绘制的 T 形竖线朝上。调整 T 形渲染时两处必须同步，否则预览与实际覆盖层方向不符。

## 22. 全局热键只注册了切换键

MainWindow.RegisterHotkeys 仅注册 `Ctrl+Shift+X`（toggle-crosshair）。`OnHotkeyTriggered` 中保留 `IncreaseSize` / `DecreaseSize` 分支（Size ±5），但没有对应的热键绑定——新增调节大小热键时需在 RegisterHotkeys 中补充注册，否则分支是死代码。

## 23. 单实例 Mutex 校验

`App.OnStartup` 最先创建命名 Mutex `Local\CrosshairPro.SingleInstance`（`createdNew=false` 即重复启动），经 `ExitAsAlreadyRunning()` 弹本地化提示后 `Shutdown()`。改动启动流程时注意：

- 构造函数需 try/catch `UnauthorizedAccessException`：同名互斥体已存在但当前用户无权打开时（如同会话管理员实例先启动、或名称被其他程序占用）构造会抛异常，不捕获会在 DispatcherUnhandledException 注册前直接崩溃（已实测复现），应按"已在运行"走同一优雅退出路径
- 校验位于 `LocalizationProvider.Initialize()` 之前，此时语言尚未恢复——`App.ReadSavedLanguage()` 同步读 appstate.json 取语言偏好。不要改回 `LoadStateAsync().GetAwaiter().GetResult()`：UI 线程 sync-over-async，await 续延派回 Dispatcher 而 Dispatcher 正在执行 OnStartup，会死锁
- `OnExit` 主动 `ReleaseMutex()` + `Dispose()`；`ReleaseMutex` 在线程未持有时抛异常（退出路径已提前 Dispose 并置空字段），需 try/catch 兜底
- Mutex 用 `Local\` 而非 `Global\`：准心覆盖层按登录会话隔离，多用户会话内各允许一个实例
- appstate.json 路径来自 `Core.CrosshairProPaths.AppStateFile`（与 JsonConfigRepository 同源），不要重新硬编码 `%APPDATA%\CrosshairPro` 路径

## 24. ShellExecute 单字符串不拆参数（PcOptimizeViewModel）

`Process.Start(new ProcessStartInfo(cmd) { UseShellExecute = true })` 把 `cmd` 整体作为 `FileName`，**不会**按空格拆出参数：`"control powercfg.cpl,,3"` 直接抛 Win32Exception「找不到文件」（本机实测复现）。带参控制面板项必须拆分调用：`FileName="control"`、`Arguments="powercfg.cpl,,3"`（`main.cpl,,2` 同理）。裸 .cpl/.exe（PATH/System32 可达）与 `ms-settings:` URI 单字符串可用。`PcOptimizeItem` 的 `OpenTarget`/`OpenArguments` 两字段即为此设计——新增优化条目时禁止把带参命令写进 `OpenTarget`。

## 25. 主窗口关闭后进程仍驻留（有意设计：关闭到托盘）

点击主窗口关闭按钮后，`MainWindow` 隐藏但 `CrosshairPro` 进程不退出——这是 OnClosing 显式设计（拦截关闭事件 → 最小化到托盘而非退出），非缺陷；真正退出走托盘菜单「退出」（`Tray.Exit` → `ReallyExit()`：Dispose 托盘、关 Overlay、`Application.Current.Shutdown()`，见 MainWindow.xaml.cs）。运维影响：

- 构建前窗口没了进程还在，DLL 仍被锁定（MSB3027），需 `Stop-Process -Name CrosshairPro` 按进程名杀，不能只判断窗口
- 自动化脚本按窗口名 FindFirst 会找不到主窗口（UIA 中 MainWindowTitle 为空、MainWindowHandle=0），先确认进程与窗口状态再操作

## 26. 自定义图元样式（Custom）的渲染与编辑边界

- **空图元列表不渲染**：Style=Custom 且 `CustomStrokes` 为空/null 时，覆盖层（OverlayWindow）与预览（CrosshairPage）都**不渲染任何内容**——没有 CustomImage 那种"回退十字"，属有意设计（画板是空的就该是空的）。
- **中心点被排除**：Custom 样式下不叠加 CenterSize 强制中心点（覆盖层与预览两处条件均已排除），图元自绘中心。
- **编辑入口是模态对话框**：CrosshairPage"打开画板"按钮（SelectedStyleIndex==6 时显示）打开 `BrushEditorDialog`（720x720，480x480 画板 + 滚轮缩放/中键平移）；页面上**没有内联画板**（v1 的 InkCanvas 方案已整体移除）。
- **提交/还原语义**：编辑逐图元实时提交到 Config（`_committing` 抑制自身回环）并同步预览/覆盖层；除"确定"外的任何关闭路径（X/Alt+F4/Esc/系统关机走 OnClosed）恢复进入时快照。Config.PropertyChanged 外部变更防御（非提交时重载图元并取消绘制/待输入文字）已实现但当前不可达——对话框为模态，外部无法改同一 Config 实例。
- **上限（超限静默）**：图元 200 个、单条 Path 2000 点、撤销/重做栈各 30（超出丢最旧）。
- **粗细/字号滑条只影响新图元**：1-40px；Path 图元 Width=px/480、Text 图元 FontSize=px/100；已有图元保留各自存储值；撤销/清空空操作静默。
- **文字待输入框不随缩放**：TextBox 置于画板变换之外的未缩放覆盖层（规避缩放文本的布局与 IME 问题），Enter 提交、Esc 取消，缩放/平移自动取消待输入；字号渲染下限 8px（三渲染路径一致的既定决策）。
- **画板非所见即所得**：显示原始 Config.Color（换色时全量重建显示，含外部换色防御），不做亮度/透明度模拟；矩形/椭圆描边底层、文字无描边/阴影——所见即所得以左侧预览画布与覆盖层为准。
- **覆盖层隐藏期间的实时提交**：对话框在覆盖层隐藏时也会更新其配置副本，而 `RenderCrosshair` 在不可见时早退——`ToggleVisibility` 必须在切回显示时补一次渲染（已实现），否则出现空/陈旧覆盖层。

## 27. DialogBase 子类命中不了隐式样式（TargetType 精确匹配）

WPF 隐式样式按**精确运行时类型**匹配：`<Style TargetType="controls:DialogBase">` 不会应用到子类 `BrushEditorDialog`——子类无模板 → `DialogContent` DP 无 ContentPresenter 宿主 → 透明空窗且模态阻塞（主窗口看似假死）。更隐蔽的是：样式从未命中时，**连其中的非法 Setter 也不会报错**（见 §28），缺陷在首次实例化子类前完全静默。子类构造函数必须显式 `Style = (Style)System.Windows.Application.Current.TryFindResource(typeof(DialogBase))`；新增 DialogBase 子类一律照做。

## 28. Style Setter 不能用于非依赖属性（WindowStartupLocation）

DialogBase 样式曾含 `<Setter Property="WindowStartupLocation" .../>`——该属性不是 DependencyProperty，Style Setter 会在样式应用时抛 XamlParseException。此前未炸仅因 §27（样式从未真正命中任何实例），一旦修复隐式样式问题即引爆。非 DP 属性只能在控件构造函数中代码设置（DialogBase.cs 已如此处理）。

## 29. 文字待输入框的 Enter/Esc：IME 拦截 + 单行 TextBox 吞 Enter（双层）

画板文字工具「Enter 不提交」曾有两次判定，实测纠偏后结论如下（UIA 因果证明：ImmSetOpenStatus 关闭 IME 后同一 Enter 立即提交；切换 US 键盘布局后 SendKeys Enter/Esc 均正常）：

- **第一层（实测根因）：中文 IME 组合态拦截**。系统输入布局为中文 PRC 且 IME 开启时，Enter/Esc 被 IME 消费（Enter 提交组合串、Esc 清空组合串），键盘事件**根本不到达应用**——任何应用侧处理器都收不到。这是标准 Windows 行为、对所有应用一致，非应用缺陷；最终语义：IME 开启时首次 Enter 提交组合串、第二次 Enter 提交文字。不做 `e.ImeProcessedKey` 处理（实测事件不到达，处理无意义）。
- **第二层（防御性加固）：单行 TextBoxBase 类级处理 Enter**。`AcceptsReturn=false` 的 TextBox 在类级别处理 Enter 并标记 Handled，实例级 `KeyDown` 订阅可能收不到——`PlacePendingText` 的订阅与两处退订均改用 `PreviewKeyDown`（隧道阶段先于类处理），不再依赖 bubble 阶段行为。对话框级 `OnPreviewKeyDown` 已有「焦点在待输入框内则跳过」守卫，两层不冲突。
- **测试提示**：跨进程 `ImmGetContext` 不可靠（可能返回 NULL），`ImmSetOpenStatus` 作测试开关不稳定；可验证做法是切换键盘布局（`WM_INPUTLANGCHANGEREQUEST`，用 GetKeyboardLayout 确认）。

## 30. DockPanel LastChildFill 拉伸末位子项

DialogBase 模板的 ButtonPanel 曾排在 ContentPresenter 之后成为末位子项 → 被 `LastChildFill=true`（默认值）当作填充子项整幅拉伸：水平 StackPanel 被拉满剩余高度，确认/取消按钮呈 62x634 的竖条。改 DockPanel 模板时，需填充的子项（ContentPresenter）必须排在最后，Dock=Bottom 的按钮区在其之前。
