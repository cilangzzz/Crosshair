# Apex 设置页三分组 Tab 设计方案

> 状态注记（2026-12-02）：分组 2「游戏内设置」已按需求改为**四子 Tab 目录驱动直排**（GAMEPLAY / MOUSE·KEYBOARD / CONTROLLER / AUDIO，载入行顶置、配置管理沉底），原「游戏设置」手写表单与「游戏菜单目录」标题块移除——与目录 GAMEPLAY 页内容重复，见 App/CHANGELOG 同日条目。本文其余描述保留设计时状态。

> 状态：已实现（2026-12-01）。本方案描述 ApexPage 页内三分组 Tab 的设计决策与实现要点。

## 概述

Apex Legends 配置页原为单页长滚动，8 张卡片混合三条配置通道，浏览与定位成本高。现按**配置通道**拆为页内三分组 Tab：

| Tab | 索引 | 配置通道 | 内容 |
|-----|------|----------|------|
| 启动项设置 | 0 | launch_options.txt（应用自有 `%APPDATA%/CrosshairPro/launch_options.txt`） | 启动选项卡（预设下拉 + 启动项字符串 + 结构化参数面板 + 复制）+ 启动项文件导出 |
| 画质设置 | 1 | videoconfig.txt（`%USERPROFILE%/Saved Games/Respawn/Apex/local/`） | 视频设置（伽马）+ 画质设置 + 性能设置 + 预设按钮（仅写 videoconfig 通道）+ videoconfig.txt 配置管理（替换/备份/导出/历史） |
| 游戏内设置 | 2 | settings.cfg（同上目录） | 游戏设置（鼠标灵敏度/加速）+ 瞄准镜灵敏度 + settings.cfg 配置管理 |

保存/重置按钮保持**页面级**（Tab 导航之外、页面底部）：`SaveCommand` 一次写三条通道，`ResetCommand` 重置三通道模型并内部落盘，二者不归属任何分组。

## 一、Tab 形态选型

- 既有 `TabNavItem` 是**纯图标模板**（无 ContentPresenter，Content 不渲染），且设计规格面向 48px 左导航栏（40×40 图标按钮）——不适用于带文字的页内分组。
- 旧 GamesPage 曾有「文字 Tab 条」先例（Button + `Style.Triggers` DataTrigger `IsSelected`），2026-10-14 因游戏数预期 10+ 改为 ComboBox（见 [games-tab-overflow-design](games-tab-overflow-design.md)）；3 个分组在 tab 容量上限（(窗口宽-90px)/105px，MinWidth 800 时 6 个）之内，tab 范式适用。
- 结论：页内文字 Tab = **Button + 派生样式**。`ApexSectionTabBase` 定义模板（CornerRadius=RadiusSm、hover 高亮），三个派生样式（`ApexSectionTabLaunch/Video/Game`）各持一个 `DataTrigger Binding="{Binding SelectedSectionIndex}" Value="0/1/2"` 表达选中态（背景 ControlBrush、前景 AccentBrush）。样式置于 ApexPage.xaml 的 `UserControl.Resources`（页内作用域，不进 ControlStyles.xaml）。

## 二、状态与切换机制

### 2.1 选中状态

`ApexConfigViewModel` 新增：

- `[ObservableProperty] int _selectedSectionIndex = 0`——分组索引（0/1/2），XAML Tab 高亮与分组可见性的唯一事实源。
- `[RelayCommand] SelectSection(string? parameter)`——Tab 按钮 `CommandParameter="0/1/2"` → 解析并赋值索引（越界忽略）。**只改索引，不触发任何保存/加载/预设联动。**

### 2.2 内容切换：Visibility 而非模板重建

三个分组各为「包裹 Grid（挂 Visibility DataTrigger）→ SmoothScrollViewer → 卡片栈」，重叠在同一 Grid.Row。选 Visibility 切换而非 `ContentControl+DataTemplateSelector`（MainWindow 页面切换的机制），原因：

1. 设计文档 §6.1 的推荐：模板重建每次换实例，Visibility 切换**保留各分组滚动位置与输入中间态**（启动项字符串框的未失焦编辑、历史面板展开态等）。
2. `ApexConfigViewModel` 是 DI Singleton 且构造期一次性加载（`_isInitializing`），页面实例重建无对应收益。

DataContext 就绪前（`OnLoaded` 之前）三个分组均 Collapsed，Loaded 即恢复默认分组 0——与页面既有初始化时序一致，无可见空窗。

### 2.3 保留的联动约束

- 启动项联动链**必须整体留在分组 0**：`SelectedLaunchPresetIndex`（索引与预设集合顺序硬编码耦合，0竞技/1高画质/2调试/3自定义）↔ `UseCustomLaunchOptions` ↔ `LaunchOptions` 字符串（失焦经 `NotifyLaunchOptionsEdited` 回填）↔ 结构化面板。字符串框 `LostFocus="OnLaunchOptionsBoxLostFocus"` 随迁。
- 阴影/体积光照父子级联（`Click` 事件 `OnEnableShadowsClick`/`OnVolumetricLightingClick`，用 Click 而非 Checked 防绑定更新误触发）随卡片迁入分组 1。
- 备份历史面板内 `RelativeSource AncestorType=UserControl` 取 VM 命令的绑定随面板迁入对应分组；`DeleteBackupCommand` 为两分组共享（VM 内按 `ShowVideoConfigHistory`/`ShowSettingsConfigHistory` 刷新对应列表）。

## 三、文件管理按通道拆分

原「配置管理」单卡同时容纳 videoconfig.txt 与 settings.cfg 两组操作 + 启动项导出行，现拆为：

- 分组 0：「启动项文件」卡（`GenerateLaunchOptionsFileCommand` 导出文本文件）。
- 分组 1：videoconfig.txt 行 + 其历史面板（`Game.ConfigManagement` 标题）。
- 分组 2：settings.cfg 行 + 其历史面板（同上标题）。

## 四、顺带修复的既有缺陷

1. **预设按钮语言 bug**：`ApplyPresetCommand` 的 `CommandParameter` 原为硬编码中文（"竞技优化"/"高画质"/"默认"），VM 与 `LocalizationProvider.Get("Apex.Preset.*")` 比较——en 语言下全部落入默认预设。现 CommandParameter 改稳定令牌（`Competitive`/`HighQuality`/`Default`），VM 按令牌 switch，Toast 显示名经本地化映射。
2. **Toast 重复订阅**：ApexPage 原只订阅 `ToastRequested` 不退订，重复导航累积订阅导致同一消息弹多次（App/pitfalls.md §16）。现对齐 Cs2Page 范式：`_viewModel` 字段 + `Unloaded` 退订。
3. **调试预设名未本地化**：`LaunchOptionPresets` 第 3 项原为硬编码「调试模式」，改 `LocalizationProvider.Get("Apex.Preset.Debug")`。

## 五、本地化新增键

| 键 | zh | en |
|----|----|----|
| `Apex.Tab.LaunchOptions` | 启动项设置 | Launch Options |
| `Apex.Tab.Graphics` | 画质设置 | Graphics Quality |
| `Apex.Tab.GameSettings` | 游戏内设置 | In-Game Settings |
| `Apex.GameSettingsDesc` | 游戏内原生设置项（settings.cfg），FOV、FPS 等游戏参数在启动项设置分组 | Native in-game options (settings.cfg); FOV, FPS and other game params live under Launch Options |
| `Apex.Preset.Debug` | 调试模式 | Debug Mode |

三个 resx（Strings.resx / Strings.zh-CN.resx / Strings.en.resx）在各自 `Apex.Title` 之后平行插入，键序一致。

## 六、改动文件

| 文件 | 变更 |
|------|------|
| `src/CrosshairPro.App/Views/GamePages/ApexPage.xaml` | 重写：标题/Tab 栏/三分组内容/页面级底部按钮 |
| `src/CrosshairPro.App/Views/GamePages/ApexPage.xaml.cs` | `Unloaded` 退订 Toast；`_viewModel` 字段 |
| `src/CrosshairPro.App/ViewModels/ApexConfigViewModel.cs` | `SelectedSectionIndex` + `SelectSectionCommand`；ApplyPreset 令牌化；调试预设名本地化 |
| `Localization/Strings*.resx` ×3 | 新增 5 键 |
