# Changelog - App

> 模块变更历史。最新变更在最上方。
> 排查问题时优先阅读本文件。

---

## [2026-12-02] refactor: 游戏内设置分组去除重复手写表单，四子 Tab 目录直排

**类型**: refactor
**提交**: 未提交（工作区）
**风险**: MEDIUM

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| Views/GamePages/ApexPage.xaml | 重构 | 分组 2 移除与游戏菜单目录重复的「游戏设置」手写表单（鼠标灵敏度/加速、瞄准镜灵敏度实况行——内容与目录 GAMEPLAY 页重复）；移除「游戏菜单目录 / IN-GAME MENU CATALOG」标题块与目录提示行；布局对齐画质分组范式：载入当前配置行顶置 → 四个子 Tab（GAMEPLAY / MOUSE·KEYBOARD / CONTROLLER / AUDIO）→ 目录内容 → 配置管理（settings.cfg）沉底 |

### 影响范围
- settings.cfg 通道的鼠标/瞄准镜编辑入口由手写实况行改为目录页（GAMEPLAY / MOUSE·KEYBOARD）承载；目录选项为暂存预览语义，「载入当前配置」回填实况值，SaveCommand 对 SettingsConfig 的写盘链路不变（模型仍随载入回读、保存原样写回）
- `Apex.GameSettings` / `Apex.ScopeSection` resx 键暂无引用（保留不删）；`PerScopeSensitivityToggle` 父子级联挂接随表单一并移除
- 验证：编译 0 错误；分组 2 子 Tab 条唯一、无残留绑定引用

---

## [2026-12-02] feat: 应用图标重绘（炭黑+红电压画风）+ Apex 页头游戏 Logo（猎杀者徽章）

**类型**: feat
**提交**: 未提交（工作区）
**风险**: LOW

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| Assets/app-icon.ico | 替换 | 旧图标为 32×32 单尺寸像素风（霓虹绿主题遗留）→ 重绘为「炭黑三层底 + 红电压粗准星 + 45° 斜切八边形外框」，与全局 Apex 画风一致；6 级尺寸（16/32/48/64/128/256，AI 生成 1024 主图降采样）；MainWindow 窗口 Icon / 标题栏小图 / 托盘 NotifyIcon 三处引用同文件自动生效 |
| CrosshairPro.App.csproj | +1 | `<ApplicationIcon>Assets\app-icon.ico</ApplicationIcon>`——exe 文件图标此前缺失（资源管理器显示默认图标），现与窗口/托盘图标同源 |
| Views/GamePages/ApexPage.xaml | 改 | 页头 36×36「S31」文字红章 → `Logos/predator-rank-icon.png` 猎杀者段位徽章（透明底 Height 40，HighQuality 缩放）；红色电压锚点改由徽章红承担，`Apex.AccentStampBrush` token 保留 |

### 影响范围
- 图标生成底稿与候选变体在 gitignored 的 `.claude/temp/icon-gen/`（app-icon-v_1..3.jpg，图一胜出：准星最粗壮、16px 任务栏尺寸可读性最佳）
- `Apex.AccentStampBrush` 成为无引用 token（保留不删，后续可复用）
- 验证：编译 0 错误（独立输出目录）；ico 多尺寸链 256→16 生成成功

---

## [2026-12-02] fix+feat: DiagonalLinePen 启动崩溃修复 + 画质二级 Tab 化（游戏内/游戏外）+ 外部选项 8→24 + 大表单 XAML 重建

**类型**: fix+feat
**提交**: 未提交（工作区）
**风险**: MEDIUM

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| Themes/ControlStyles.xaml | fix | `DiagonalLinePen` 定义移至 `PanelTextureBrush` 之前——StaticResource 前向引用导致启动 XamlParseException（用户报告的启动崩溃根因）；斜线纹理加深 #04→#07/1.4px |
| Themes/ApexStyle.xaml | feat+fix | 页级 `Apex.PanelTextureBrush`（卡片斜线纹理，底色+斜线一体 DrawingBrush）+ 页级 CardBorder 应用（修复 Apex 页卡片无斜线背景）；ApexOptionRowTpl 移除斑马纹（原型无此设计），保留分割线+悬浮；RowLine/HoverWash 加深 #1F/#14 |
| Views/GamePages/ApexPage.xaml | 重构 | 画质分组二级 Tab 化：**[游戏内 \| 游戏外]** 两 Tab 各一表单——游戏内=实况读写行（视频/画质/性能组）+ 菜单补充项（VideoMenuExtra 20 项，configKey 与读写行不重叠）；游戏外=ExternalOptions 24 项（videoconfig 10 + settings.cfg 14）；启动项/游戏内两分组大表单 XAML 全量重建（修复多轮脚本叠加的结构破损） |
| Catalog/ApexOptionMappings.json | +16 | 外部 convar 映射：mat_mip_linear/new_shadow_settings（videoconfig）+ 14 项 settings.cfg（gfx_amdUseLowLatency/lookspring/lookstrafe/miles_channels/sv_specaccelerate/sv_specnoclip/sv_specspeed/sv_voiceenable/voice_modenable/voice_scale/voice_vox/cc_linger_time/cc_predisplay_time/func_break_max_pieces），编码与默认值来自用户压缩包 CFG 注释与项目 settings.md |
| Catalog/ApexSettingsCatalog.json | +1 组 | VideoExternal 新增 `ExternalSettingsConvars` 组（14 项）；Video tab 保持内部（显示/高级），外部独立成 Tab |
| ViewModels/ApexConfigViewModel.cs | 重构 | QualityTabs 机制替换为 ExternalOptions（平铺 24）+ VideoMenuExtra（20）+ SelectedQualitySubIndex/SelectQualitySub（0..1）；ApplyLiveValues 返回回填计数；载入命令拆分 LoadQualityConfig/LoadGameConfig（Toast 带回填数量） |
| Localization/Strings*.resx ×3 | +22 键 | 外部选项组名/选项名、画质内外 Tab 名、提示文案、Toast 计数格式（键数 511→547） |

### 影响范围
- **启动崩溃修复**：StaticResource 前向引用（Pen 定义在引用点之后）是用户报告「报错了没有跑起来」的根因
- **画质语义**：游戏内 Tab 的实况读写行落盘（SaveCommand 原链路）；菜单补充项与外部 convar 为预览（不落盘，生成文件包含）
- **验证**：编译 0 错误；控制台单测（GameTabs/ExternalOptions=24/VideoMenuExtra=20/Tab 切换/越界/外部实况 shadow_maxdynamic=4/生成 251 行）；截图核对画质页两 Tab/组头/按钮/斜线纹理

---

## [2026-12-02] feat: ApexPage 大表单化重构 + 外部选项组 + 载入当前配置按钮

**类型**: feat
**提交**: 未提交（工作区）
**风险**: MEDIUM

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| Views/GamePages/ApexPage.xaml | 三分组重构 | 分组 0/1 卡片消融为**单一大表单**（顶部 Tab 即分组标识）：`ApexFormHead` 红饰条组头（启动选项/性能/窗口/游戏参数/网络/调试/启动项文件；视频设置/画质设置/性能/预设/配置管理）+ 行包裹 `ApexFormRow`（底部分割线 + 悬浮高亮），全部绑定原样保留；**目录预演卡自分组 2 迁入分组 1 尾部**（菜单目录组）并新增「载入当前配置」按钮；分组 2 移除目录卡 |
| Themes/ApexStyle.xaml | +3 样式 | `ApexFormHead`（红左饰条组头）/`ApexFormRow`（分割线+悬浮）/`ApexOptionRowTpl` 加隔行条纹（AlternationCount=2 + ContentPresenter.AlternationIndex 触发） |
| Catalog/ApexSettingsCatalog.json | +1 组 | 视频目录新增 `Video.ExternalConvars`「外部选项（菜单外）」8 项（shadow_maxdynamic/mat_backbuffer_count/dynamic_streaming_budget/cl_particle_fallback_base/multiplier/fadeDistScale/r_createmodeldecals/cl_ragdoll_self_collision——游戏菜单不可调、videoconfig.txt 直写的 convar；m_f* 系列与 m_nWindowMode 经爬取证伪未收录） |
| Catalog/ApexOptionMappings.json | +8 条 | 外部选项映射（file=videoconfig，kind=scalar/bool，confidence=medium），生成文件与载入回填直接可用 |
| ViewModels/ApexConfigViewModel.cs | +命令 | `LoadCurrentConfigCommand`（ApplyLiveValues + Toast.LiveValuesLoaded） |
| Localization/Strings*.resx ×3 | +12 键 | 外部选项组名 + 8 选项名 + 载入按钮 + 已载入 Toast（键数 511→523） |

### 影响范围
- **启动项/画质两分组背景统一**：内嵌 ControlBrush 参数面板消融，与卡片同底色，差异仅剩组头红饰条
- **视频融合口径**：目录映射核查 videoconfig 项仅在 Video 目录（含 both 的 sound_volume 合理留存音频组），「融入」以外部选项组 + 目录预演卡迁入画质分组实现
- **验证**：构建 0 错误；UIA 全树确认 配置管理/生成画质配置/载入当前配置 全部存在；截图核对 启动项大表单（红饰条组头+分割线+绑定无空白）
- **遗留**：三个 resx 键集合需保持 523 对齐（后续加键沿用脚本）

---

## [2026-12-02] feat: 顶部导航栏（侧边栏迁移）+ 全局 Apex 滑条/氛围层 + 游戏配置载入回填与画质文件生成

**类型**: feat
**提交**: 未提交（工作区）
**风险**: MEDIUM

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| MainWindow.xaml | 重构 | 48px 左图标栏 → **顶部 44px 导航栏**（平行四边形双语 Tab `MainNavTabCrosshair/Games`，DataTrigger 绑 IsCrosshairPage/IsGamesPage；语言按钮移导航右侧）；窗口背景换 `AtmoBaseBrush` 径向渐变 + 氛围层三件套（红角/斜光带/扫描线，RowSpan=2 IsHitTestVisible=False）；标题栏透明底让氛围透出 |
| Themes/ControlStyles.xaml | +样式/改滑条 | 新增氛围层画刷（AtmoBase/AtmoRed/AtmoSweep/ScanLines）+ `NavUnderlineBrush` + MainNavTab 三样式（skew±12°+Tag 下划线触发，同 ApexSectionTabBase 结构）；**CustomSlider 模板重写为 Apex 式**（深灰轨道 + SliderFill 浅灰填充段 + 12×16 切角矩形滑块 hover 白，替换圆点滑块+红填充） |
| Themes/DesignTokens.xaml | +4 token | SliderFillColor/ThumbColor（#C7C6C7/#E0E0E0）+ 双 Brush |
| Catalog/ApexOptionMappings.json | 新增 | 爬取合成的映射表：156 项全覆盖（settings=106/videoconfig=20/both=1/none=29；enum=50/bool=27/scalar=36/composite=14/none=29；confidence high=90/medium=23/low=43），values.menu 逐字对齐目录 values；关键编码：抗锯齿 0=None/12=TSAA、纹理串流预算七档 0..3000000、受击反馈 0/2/1 非顺序、交流过滤 -1/0/1、FOV=cl_fovScale≈(FOV-70)×0.01375+1.0；EmbeddedResource+LogicalName（csproj +1） |
| ViewModels/ApexConfigViewModel.cs | +载入/生成 | 注入 `IApexOptionMappings`；`ApplyLiveValues()` 把实时模型（游戏真实文件载入值+用户改动）经 convar→属性反射解析回填预演区（滑条直填+FOV 刻度换算、开关/下拉经编码表反查；载入不计 Touched），InitializeAsync/替换/恢复备份/Reset 四处调用；`GenerateQualityFileCommand` 导出带注释画质文件 |
| Localization/Strings*.resx ×3 | +4 键 | Apex.GenerateQualityFile/Desc/Title + Toast.QualityConfigGenerated（键数 507→511） |

### 影响范围
- **导航回归**：TabNavItem 不再被 MainWindow 引用（控件保留）；导航链路纯 MVVM（NavigateTo*Command + Is*Page 通知）零 cs 改动；底部工具栏/状态栏仅准星页显示的触发不变
- **预演区语义升级**：从「目录默认值预演」变为「**当前游戏配置实况**预演」——启动载入/替换/恢复备份后回填真实值；改动仍为预演暂存（不落盘），Save 跳过提示不变
- **生成文件结构**：241 行/22 分组横幅（实测）；上层 `"setting.x" "值" // 中文名 (English) — 注释`，下层 `convar "值" // …`；composite 键拆行带「└ 同组伴生键」注释；未建模项注释占位保持分组完整；confidence=low 项标注【档位待真机验证】
- **验证**：构建 0 错误；控制台端到端单测（真实游戏文件载入：gamma=1/picmip=1/vsync=0/streamMem=128000；FOV 刻度换算 1.0→70；生成 241 行/22 横幅/整数字面量）全绿；截图核对顶部导航/氛围层/滑条（6/6 检查点）
- **跨模块**: Core +ApexOptionMapping 模型；Application +映射服务/取值解析器/文件生成器

---

## [2026-12-02] feat: Apex 风格全局换肤 + 游戏内设置目录预演区（156 项爬取数据驱动）

**类型**: feat
**提交**: 未提交（工作区）
**风险**: MEDIUM

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| Themes/DesignTokens.xaml | 色值全换 | 全局 token 换血：背景三层 `#171519/#2D2F31/#373737`（原深空紫）、边框半透明白 `#29FFFFFF`、Accent 系 `#DA292A/#FF4747/#94161A`（原霓虹绿）、SecondaryAccent 紫→中性灰 `#5E5E60`、Grid 线换灰、RadiusSm/Md/Lg 4/6/8→**0**（切角承担形状）；FontFamilyPrimary/Mono 换嵌入字体 pack URI（Rajdhani / Share Tech Mono），新增 `FontFamilyDisplay`（Teko）；冻结画刷契约不变 |
| Themes/ControlStyles.xaml | 模板改造 | 硬编码色字面量全部清零（#00FF00→#DA292A/#FFFFFF/#5E5E60 逐处定向、#262645 系→新灰阶）；形状换 45° 切角：CardBorder 对角双切 14、DialogBase 双切 14、ToolTip/ComboBox 弹层/TextBox/ContextMenu 切 6、SecondaryButton 切 8、ScrollBar 滑块/CheckBox 盒/开关切 4-6、TabNavItem 背景切 6；PrimaryButton 换平行四边形（skew ±12°+白字）；ToggleSwitch ON=红轨白滑块、CheckBox ON=红框红勾；ComboBox 弹层边框/展开态由 AccentBrush 改 BorderFocus（红纪律）；TitleBarCloseButton 的 Windows 红 #E81123 保留 |
| Themes/ApexStyle.xaml | 新增 | ApexPage 页级字典（自包含 token/氛围层五件套/平行四边形 Tab 样式/二级 Tab 样式/目录数据模板 ApexGroupTpl+ApexOptionRowTpl+五控件模板）；由 ApexPage 合并，页内 StaticResource 就近命中实现三通道区零改动换皮 |
| Helpers/ApexClip.cs | 新增 | 附加属性 45° 切角裁剪（WPF 无 clip-path 的等价实现）：CornerCut（右下单切）/TopLeftCut（左上）+ SizeChanged 重建冻结 PathGeometry，面板/控件/芯片四档复用 |
| Assets/Fonts/ | 新增 | Teko/Rajdhani（各 Regular+Bold）+ ShareTechMono 五枚 TTF（OFL 许可随附），`Assets\**` Resource 通配自动嵌入；pack URI `#Teko/#Rajdhani/#Share Tech Mono` 与内部名逐字核对 |
| Catalog/ApexSettingsCatalog.json | 新增 | 爬取目录（5 Tab/20 分组/156 选项）增补层级化稳定 id 后以 EmbeddedResource+LogicalName 嵌入（csproj +1 条） |
| Views/GamePages/ApexPage.xaml | 重构头部 | 页头换红章（S31）+双语标题+目录摘要+CONFIG KEYS 开关；分组 Tab 换平行四边形双语（沿用 SelectSectionCommand/SelectedSectionIndex 机制）；根 Grid 加氛围层（vignette/红角/斜光带/扫描线，IsHitTestVisible=False）；分组 2 尾部新增目录预演卡（五个二级 Tab + `CurrentTab.Groups` ItemsControl） |
| ViewModels/ApexConfigViewModel.cs | +预演区 | 注入 `IApexSettingsCatalog`：SubTabs/CurrentTab/SelectedSubSectionIndex（0..4 越界忽略）+ SelectSubSection/ToggleConfigKeys 命令；`_allMenuOptions` 平铺供 Save 统计预演改动数（Toast 追加 `Apex.Set.SkipToast`）与 Reset 清除 Touched |
| ViewModels/ApexSettingsMenuVm.cs | 新增 | 目录 UI 包装树 ApexTabVm/ApexGroupVm/ApexOptionVm：下拉选中值/滑条值/开关态/预演 Touched 标记，初始值走字段赋值不触发钩子（不算用户改动） |
| Localization/Strings*.resx ×3 | +186 键 | `Apex.Set.*`：5 Tab + 20 分组 + 156 选项名（zh/en）+ 5 个 UI 键（Subtitle/CatalogHint/ConfigKeys/OptionsCount/SkipToast）；键数 321→507；数据驱动文案经 LocalizedTextConverter 随语言切换刷新 |
| App.xaml.cs | +注册 | `.AddSingleton<IApexSettingsCatalog>`（读 LogicalName 嵌入资源，缺失降级 `{}`）；VM 构造注入新参数 |

### 影响范围
- **范围升级**：原设计为 ApexPage 页级换肤（design/apex-style-migration-design.md），按用户要求升级为**全局主题替换**——DesignTokens 值直接换血，其余四页（Crosshair/Cs2/PcOptimize/MainWindow）经 token/BasedOn 链自动继承新画风；ApexStyle.xaml 保留为 ApexPage 专属附加层（平行四边形 Tab/目录模板/氛围层）
- **行为**：三通道既有功能零改动（Save/Reset/预设令牌/备份历史/父子级联 Click 挂接点原样）；游戏内设置目录区为**预演暂存**语义——控件可交互但变更不写 settings.cfg，Save 时 Toast 提示跳过 N 项（P1 边界，convar 读写接入为 P2）
- **设计决策**：① 全局换肤走 token 换值而非新键名（隐式样式 BasedOn 链零改动继承）② 圆角归零+切角=全局形状语言，ApexClip 附加属性统一四档尺寸 ③ 目录 JSON 用 EmbeddedResource+LogicalName（pack URI 需 WPF 依赖会污染 Application 层）④ 字体每族只嵌 Regular+Bold（RIBBI 命名保证 pack URI 族名稳定）
- **坑点沉淀**：System.Text.Json 反射序列化**不支持 private 嵌套 DTO**（静默异常被降级 catch 吞掉导致 tabs=0）；目录 `defaultValue` 为混合类型（字符串+数字字面量）需 JsonElement 承接归一——见 Application/CHANGELOG 同日条目与 CLAUDE.md 坑点 11
- **验证**：构建 0 错误；解析单测 5/20/156 全量通过；二级 Tab 切换/越界忽略/键位行拆分（前进→W）/滑条 0.2-20@5.0/预演 Touched 标记/一级 Tab 回归——控制台单测全绿；截图核对 CrosshairPage/ApexPage（平行四边形 Tab、红章、目录红饰条分组头）
- **跨模块**：Core 新增 ApexSettingsCatalog 模型；Application 新增目录接口与服务；resx 三文件键集合同步 507/507/507

---

## [2026-12-01] feat: Apex 设置页三分组 Tab 重构；顺带修复预设令牌匹配、Toast 退订与 MatPicmip 错位

**类型**: feat
**提交**: 未提交（工作区）
**风险**: MEDIUM

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| Views/GamePages/ApexPage.xaml | 重写 | 单页长滚动 → 页内三分组 Tab（0=启动项设置 / 1=画质设置 / 2=游戏内设置，按配置通道拆分）：Tab 栏 = Button + `ApexSectionTabBase` 与三个派生样式（`ApexSectionTabLaunch/Video/Game`，各持一个 `SelectedSectionIndex` DataTrigger 表达选中态；置于页内 UserControl.Resources，不进 ControlStyles——TabNavItem 为纯图标模板不能显示文字故未用）；分组可见性 = 包裹 Grid 的 Visibility DataTrigger 绑定 `SelectedSectionIndex`（Visibility 切换而非模板重建，保留各分组滚动/输入状态）；文件管理按通道拆分：分组 0 启动项文件导出卡、分组 1/2 各自的配置管理行 + 历史面板；Save/Reset 保持页面级（Tab 之外） |
| Views/GamePages/ApexPage.xaml.cs | +几行 | `_viewModel` 字段 + OnUnloaded 退订 `ToastRequested`（对齐 Cs2Page 范式，修复重复导航累积订阅致同一消息弹多次 Toast，见 pitfalls.md §16） |
| ViewModels/ApexConfigViewModel.cs | ~3 处 | 新增 `[ObservableProperty] int _selectedSectionIndex`（分组索引，Tab 高亮与分组可见性唯一事实源）+ `[RelayCommand] SelectSection(string?)`（生成 SelectSectionCommand，解析 "0"/"1"/"2" 越界忽略，只改索引不触发联动）；`ApplyPreset` 由「与本地化文案比较」改为稳定令牌匹配（CommandParameter="Competitive"/"HighQuality"/"Default"，VM 按令牌 switch，Toast 显示名经 `Apex.Preset.*` 键映射——修复 en 语言下预设按钮全部落入默认的 bug）；`LaunchOptionPresets` 第 3 项「调试模式」改 `Get("Apex.Preset.Debug")` |
| PicmipIndexConverter.cs | 新增 | MatPicmip 值域 [-1..2] ↔ 纹理质量下拉 SelectedIndex [0..3] 偏移转换（+1）；Convert 越界返回 -1（不选中）、ConvertBack 越界返回 Binding.DoNothing——修复原 SelectedIndex 直绑 MatPicmip 的三重缺陷：全部标签错位一格、高画质预设写入 -1 显示空白、选「低」把越界值 3 持久化进 videoconfig.txt |
| App.xaml | +1 行 | 注册 `PicmipIndexConverter` 资源 |
| Localization/Strings*.resx ×3 | +5 键 | `Apex.Tab.LaunchOptions`（启动项设置/Launch Options）、`Apex.Tab.Graphics`（画质设置/Graphics Quality）、`Apex.Tab.GameSettings`（游戏内设置/In-Game Settings）、`Apex.GameSettingsDesc`（游戏内原生设置项说明）、`Apex.Preset.Debug`（调试模式/Debug Mode），各自 `Apex.Title` 之后平行插入；键数 316→321 |

### 影响范围
- **行为**: 页面顶部三 Tab 切换分组，选中索引只由 `SelectSectionCommand` 改写（无任何保存/加载/预设联动）；启动项联动链（预设索引↔UseCustomLaunchOptions↔字符串↔结构化面板）与阴影/体积光照父子级联随卡片整体迁入对应分组，语义不变
- **修复**: ① ApplyPreset 令牌化（en 语言预设按钮 bug）② ApexPage Toast 订阅 Loaded/Unloaded 配对（pitfalls.md §16 已更新为通用规则并标注已修复）③ 纹理质量下拉值域守卫（pitfalls.md §18 的「调试模式」硬编码描述同步更新）
- **设计决策**: Tab 形态选 Button+派生样式（GamesPage 旧 tab 范式，3 分组在容量上限内）；分组切换选 Visibility 而非模板重建（保留滚动/输入中间态，VM 为构造期一次性加载的 Singleton）；完整方案见 [design/apex-settings-tabs-design.md](../design/apex-settings-tabs-design.md)
- **跨模块**: 无（三 resx 新键与 VM/XAML 均在 App 层；ApexConfigService 的三条读写通道未动）

---

## [2026-11-09] fix: 画板 v2 实测修复——DialogBase 样式命中/模板布局与文字 Enter 提交

**类型**: fix
**提交**: 未提交（工作区）
**风险**: LOW

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| Views/BrushEditorDialog.cs | 2 处 | 构造函数显式解析 DialogBase 隐式样式（`Style = TryFindResource(typeof(DialogBase))`，WPF 隐式样式按精确运行时类型匹配、不应用于子类——否则无模板 → 透明空窗且模态阻塞）；PlacePendingText 文字待输入框 KeyDown → PreviewKeyDown（防御性加固，订阅与两处退订同步改；实测根因另见 pitfalls.md §29） |
| Themes/ControlStyles.xaml | 2 处 | DialogBase 模板 ButtonPanel 移至 ContentPresenter 之前（原为末位子项被 LastChildFill 填充拉伸，确定/取消呈 62x634 竖条；ContentPresenter 成为末位填充子项）；删除非法 Setter WindowStartupLocation（非 DP，样式真正被应用后抛 XamlParseException；DialogBase.cs 构造函数已代码设置） |

### 影响范围
- **行为**: BrushEditorDialog 正常呈现（标题栏/内容区/底部按钮三段布局，取消/确定 62x32/60x32 底部右侧）；文字工具 Enter 提交、Esc 取消待输入正常（复测证实）
- **发现路径**: UIA 实测（12 步冒烟 10/12 PASS → 修复 → 聚焦复测 A/B/C 全 PASS）；4 个缺陷在静态评审中均未暴露，仅实测可见（详见 pitfalls.md §27-§30）；原「Enter 不提交」判定的实测根因为中文 IME 组合态拦截（OS 级行为、对所有应用一致），非应用缺陷
- **文档**: pitfalls.md 新增 §27-§30（隐式样式精确匹配 / 非 DP Setter / Enter+IME 双层 / LastChildFill 拉伸）

---

## [2026-11-09] feat: 画板编辑器 v2——多工具对话框编辑器（缩放/平移/撤销重做）替换 v1 内联 InkCanvas

**类型**: feat
**提交**: 未提交（工作区）
**风险**: MEDIUM

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| Views/BrushEditorDialog.cs | 新增（~1180 行） | 画板编辑对话框（纯代码构建，继承 DialogBase，模态 720x720）：5 工具（画笔/直线/矩形/圆形/文字，代码构建 RadioButton 分段工具栏）+ 480x480 画板（内层画布固定左上、TransformGroup 缩放 0.25-8 滚轮以光标为锚 ×1.15 步进、中键拖动平移）+ 逐图元实时提交（`_committing` 抑制回环）+ 入口快照还原（除"确定"外任何关闭路径 OnClosed 恢复）+ 快照式撤销/重做（各 30，Ctrl+Z/Y）+ Delete 清空 + Esc 语义（取消待输入文字，否则取消关闭）+ 文字待输入 TextBox 置未缩放覆盖层（Enter 提交/Esc 取消/缩放平移自动取消，IME 安全）+ 钳制与上限（宽度 [0.002,0.25]、字号 [0.005,0.3]、文字 ≤200 字符剥换行、坐标 [0,1] 过滤非有限、单 Path ≤2000 点、图元 ≤200）+ Config.PropertyChanged 外部变更防御（模态下当前不可达） |
| Views/CrosshairPage.xaml | 重写面板 | Value=6 DataTrigger 面板由内联 InkCanvas 画板改为 标题 + PrimaryButton"打开画板"（OpenCanvas_Click）+ 提示文案 |
| Views/CrosshairPage.xaml.cs | 重写（净 -约 200 行） | **整体移除 v1 内联画板**：BrushCanvas/EditorCanvasSize/SyncCanvasToConfig/SyncConfigToCanvas/ApplyColorToCanvas/StrokeCollected/`_syncingStrokes`/编辑器 region 与调试 `Log()`/`LogFile`（crosshair_page.log 不再生成）；新增 `OpenCanvas_Click`（构造 BrushEditorDialog 模态打开）；预览 `DrawStrokes` 按图元 ShapeType 扩展（Rectangle/Ellipse 两点包围盒仅描边+描边底层、Text 文字块字号下限 8px 无效果；Path 单点圆点/多点折线 v1 代码保持不变）；宽度读路径钳制 0.004..0.2 → **0.002..0.25**；OnConfigPropertyChanged 收敛为仅重渲染预览 |
| Views/OverlayWindow.cs | +~90 行 | AddStrokes 按图元 ShapeType 分支：AddRectElement/AddEllipseElement（两点包围盒仅描边，描边底层为同几何加粗描边 thickness+Outline.Thickness×2，退化零尺寸/非有限静默跳过）、AddTextElement（Segoe UI、字号 `max(FontSize×Size, 8)`、无描边/阴影、剥换行）；Path v1 代码不变；宽度钳制同步 0.002..0.25；**修复**：ToggleVisibility 重新显示时补一次 RenderCrosshair（隐藏期间的实时提交触发的渲染在不可见时早退，不补绘切回显示为空覆盖层） |
| Localization/Strings*.resx ×3 | +13 键/-1 值 | 新增 Crosshair.BrushEditorTitle/OpenCanvas/Tool.Brush/Tool.Line/Tool.Rect/Tool.Ellipse/Tool.Text/BrushRedo/ZoomIn/ZoomOut/ZoomFit/TextPlaceholder/PanHint（中英双语）；BrushHint 文案改为多工具画板描述；键数 303→316 |

### 影响范围
- **行为**: "自定义"样式页面只出现"打开画板"按钮；编辑在模态对话框进行、逐图元实时提交同步预览/覆盖层；取消/X/Alt+F4/关机恢复进入前状态
- **兼容性**: v1 存量 CustomStrokes 数据（Path 图元）渲染与序列化不变（ShapeType 缺省 = Path）；Width 钳制范围放宽下限收紧（0.004..0.2 → 0.002..0.25），v1 数据均落在范围内不受影响
- **移除**: crosshair_page.log 调试日志（见 pitfalls.md §19）；内联画板的页面级回环抑制与重着色逻辑随载体一并移除
- **跨模块**: Core（CustomShapeType/CustomStroke 新字段，见 Core/CHANGELOG.md 同日条目）、Services（CrosshairRenderer 图元渲染分支，见 Services/CHANGELOG.md 同日条目）；文档同步 Core/Services/App 与根 CLAUDE.md（双树）

---

## [2026-11-09] feat: 自定义准心画板编辑器（v1，内联 InkCanvas）

**类型**: feat
**提交**: 未提交（工作区）
**风险**: MEDIUM

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| Views/CrosshairPage.xaml | +~40 行 | 画笔绘制面板（`SelectedStyleIndex==6` DataTrigger 可见，与 Value=5 图片按钮同模式）：240×240 InkCanvas 画板（Border 包边框，InkCanvas 自身无 Border 属性）+ 画笔粗细滑条（1-20，会话态不绑定 Config，旁附数值 TextBlock）+ 撤销/清空按钮 + 提示文案 |
| Views/CrosshairPage.xaml.cs | +~240 行 | 画板⇄配置双向同步（SyncCanvasToConfig/SyncConfigToCanvas，`_syncingStrokes` 抑制回环；提交于 StrokeCollected 笔画完成时；上限 200 笔画静默截断；宽度读路径钳制 0.004..0.2 防畸形值抛异常）；ApplyColorToCanvas（默认属性 + 已有笔画全量重着色）；预览 DrawStrokes（单点圆点含描边底层（同覆盖层 AddDot）/ 多点 Polyline 圆头端帽 + 描边底层，空笔画不渲染）；预览中心点条件排除 Custom；Config.PropertyChanged 改命名字段处理器（SetViewModel 先退订再订阅 + OnUnloaded 退订，修页面重建泄漏）+ 笔画/样式变更回填画板、颜色变更全量重着色画板分支；画板 DefaultDrawingAttributes 初始化（FitToCurve/椭圆笔尖/忽略压感） |
| Views/OverlayWindow.cs | +~80 行 | RenderCrosshair 追加 Custom 分支（AddStrokes：归一化→画布绝对坐标 Polyline 圆头端帽/圆角拐点 + 描边底层 + 单点 Ellipse；空笔画不渲染、畸形数据不抛异常（笔画宽度读路径钳制 0.004..0.2））；中心点条件排除 Custom |
| ViewModels/CrosshairViewModel.cs | +~7 行 | CrosshairStyleNames 追加第 7 项（CrosshairStyle.Custom）；修复 SelectedStyleIndex 与 Config.Style 失步：InitializeAsync/OnSelectedPresetChanged/ResetConfig 三处回填 `(int)Config.Style`（此前仅在 ResetConfig 硬编码 0、预设切换后不同步） |
| Localization/Strings*.resx ×3 | +6 键 | CrosshairStyle.Custom + Crosshair.BrushHeader/BrushSize/BrushUndo/BrushClear/BrushHint（中英双语） |

### 影响范围
- **行为**: 样式切到"自定义"出现画板面板；笔画完成即写入 Config.CustomStrokes 并沿 ConfigUpdated → OverlayWindow 传播；空笔画时覆盖层/预览均不渲染（无 CustomImage 式回退十字，有意设计）；中心点不叠加
- **边界**: 编辑画板非所见即所得（显示原始颜色，无亮度/透明度/描边预览）；画笔粗细只影响新笔画；语言切换不刷新 CrosshairStyleNames（既有限制，现 7 项）
- **修复**: CrosshairPage 订阅 Config.PropertyChanged 的匿名 lambda 随页面重建堆积死页面处理器，改命名处理器先退订再订阅；并补 OnUnloaded 退订 ConfigUpdated/Config.PropertyChanged（页面被标签导航替换后即成死页面，仅命名处理器无法阻止跨实例堆积，卸载退订才能释放）
- **跨模块**: Core（Custom=6 / CustomStroke / CustomStrokes 深拷贝，见 Core/CHANGELOG.md 同日条目）、Services（CrosshairRenderer.RenderCustom，见 Services/CHANGELOG.md 同日条目）；文档同步 Core/Services/App 与根 CLAUDE.md（双树）

---

## [2026-10-15] feat: 电脑优化管理页（29 项条目，仅开入口不代改）

**类型**: feat
**提交**: 未提交（工作区）
**风险**: LOW

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| ViewModels/PcOptimizeViewModel.cs | 新增 | PcOptimizeViewModel（ObservableCollection Categories：7 分类 29 项静态数据，无持久化无服务依赖）+ PcOptimizeCategory/PcOptimizeItem（TitleKey/DescKey/GainKey/OpenTarget/OpenArguments/ProbePaths/HasEntry）+ `[RelayCommand] OpenItem`（Process.Start UseShellExecute；ProbePaths 探测 NVIDIA/AMD 厂商面板，未命中或异常 → Toast）+ ToastRequested 事件 |
| Views/GamePages/PcOptimizePage.xaml | 重写 | 占位页 → 功能页：标题 + 免责声明 + SmoothScrollViewer 内 7 张分类卡（SectionHeader + 条目行：标题+收益徽章+描述+「打开」按钮，HasEntry 控制可见）+ 避坑卡（6 条静态文案）+ Win11 路径页脚注 |
| Views/GamePages/PcOptimizePage.xaml.cs | 重写 | OnLoaded 从 App.Services 解析 PcOptimizeViewModel、订阅 ToastRequested；OnUnloaded 退订（与 Cs2Page 同构，无 LoadAsync） |
| LocalizedTextConverter.cs | 新增 | IMultiValueConverter：[0]=locKey、[1]=CurrentCulture（语言切换重算触发器）；取 LocalizationProvider.Get，缺键回退键名 |
| App.xaml | +1 行 | 注册 LocalizedTextConverter 资源 |
| App.xaml.cs | +1 行 | DI 注册 PcOptimizeViewModel（Singleton） |
| Localization/Strings*.resx ×3 | +82/-1 键 | 新增 PcOptimize.* 82 键（UI 5 + 收益 4 + 分类 7 + 条目 29×2 + 避坑 8），移除占位键 Games.PcOptimizeDesc；键数 216→297（三份同步 grep 计数核对） |

### 影响范围
- **动因**: 用户要求实现电脑优化管理页——爬取文档与网上方案设计，提供尽可能多的优化点，且**只提供打开对应管理页的入口、由用户手动操作**（不修改任何系统设置，与 VAC 边界哲学同源）
- **行为**: 页面为纯静态内容 + 事件命令；29 项条目全部对应已核验的 Windows 管理页（ms-settings URI / 控制面板 cpl / 系统 exe / 厂商面板探测）；带参 cpl（powercfg.cpl,,3 / main.cpl,,2）经 `control` + Arguments 拆分（ShellExecute 单字符串不拆参，本机实测坑）
- **研究**: 三代理 workflow 并行——29 项优化文案（Microsoft/Intel/NVIDIA/AMD 官方来源）、29 条命令逐条核验（learn.microsoft.com ms-settings 权威列表 + 控制面板规范名 + 本机 Win11 26200 实测）、11 条避坑迷思（页面上 6 条）；完整记录见 [design/pc-optimize-design.md](../design/pc-optimize-design.md)
- **验证**: `dotnet build` 0 警告 0 错误；UIA 自动化——导航+选中可达、141 文本元素全渲染（7 分类头+29 条目+29 按钮+避坑卡+页脚）、点击「打开」拉起 SystemSettings（PID 核对后自动关闭还原）、🌐 双语切换各 5 锚点全中（结束恢复中文）
- **坑点**: TabNavItem 无 UIA Name（ToolTip 不映射）；PS 5.1 解析无 BOM UTF-8 .ps1 中文吞字节；UIA 语言切换后树重建需重取窗口引用重试——自动化脚本须从 UI 实际检测语言而非假设状态
- **跨模块**: 无（Core/GameProfile 沿用上次的 builtin-pcopt；DI/资源仅 App 内追加）

---

## [2026-10-14] feat: GamesPage 游戏选择由 tab 条改为 ComboBox 选择器

**类型**: feat
**提交**: 未提交（工作区）
**风险**: LOW

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| Views/GamesPage.xaml | +13/-29 | tab 条（ItemsControl+Button+IsSelected DataTrigger）替换为「游戏」标签（`Games.SelectorLabel`，SectionHeader）+ ComboBox（Width 200，CustomComboBox，ItemsSource=Games，SelectedItem 双向绑定）；ItemTemplate 经 GameProfileTitleConverter MultiBinding 本地化（下拉项与折叠态选区框共用同一模板）；内容容器与 GamePageSelector 不变 |
| ViewModels/GamesViewModel.cs | +1/-13 | 删除 `[RelayCommand] SelectGame` 命令与 `using CommunityToolkit.Mvvm.Input`（唯一调用方是被移除的 tab 按钮），`SelectGameInternal` 收为 private；`SelectedGame`/`OnSelectedGameChanged`/默认选中 builtin-apex 不变 |
| Localization/Strings*.resx ×3 | +1 键 | `Games.SelectorLabel`（游戏/Game），键数 214→215 |

### 影响范围
- **动因**: 用户决策——未来内置游戏页预计 10+ 或持续增加，tab 范式容量上限（800px 最小窗口约 6 个 tab）不适用；原 tab 溢出设计推荐方案 A（横向滚动）改选方案 E（ComboBox 整替），[design/games-tab-overflow-design.md](../design/games-tab-overflow-design.md) 已重写为决策记录 + 实现说明（含方案对比保留）
- **行为**: 选择游戏改为下拉形态（下拉一次可见全部，无布局上限）；`GameProfile.IsSelected` 仍由 ViewModel 维护但 UI 不再消费（原 tab 高亮 DataTrigger 已删，留作未来恢复 tab 形态的语义保留）
- **验证**: UIA + 截图像素分析——下拉 3 项内文本正确（Counter-Strike 2 / Apex Legends / 电脑优化）、UIA 选中 CS2 后页面切换、折叠态选区框内容随选择更新（CS2/Apex 文本带差分 1179px）、语言切换选区框重算（zh 电脑优化 → en PC Optimization 差分 1360px）、标签「游戏」→ "Game"
- **坑点**: UIA 折叠态 ComboBox 选区框子树恒为 0 子元素（ContentPresenter 内部 TextBlock 不暴露给自动化对等体），勿据此误判"选区框未渲染"；判定用截图像素分析（亮像素成行分布 = 文本存在），详见设计文档坑点节
- **跨模块**: 无（GameProfile/GamePageSelector/ControlStyles 均未动；CustomComboBox 为既有样式）

---

## [2026-10-14] feat: Apex 启动项字符串与启动参数面板双向联动；游戏参数并入自定义面板

**类型**: feat
**提交**: 未提交（工作区）
**风险**: MEDIUM

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| ViewModels/ApexConfigViewModel.cs | ~14 处 | 删除 `LaunchOptionsSummary` 属性（复制/生成启动项命令改读 `LaunchOptions`）；新增 `_isLoadingOptionsFromString` 防回环标志与 `SeedPanelFromLaunchOptions()` 助手、`PresetStringFor()` 预设串助手；ctor 中 `CustomLaunchOptions.PropertyChanged` 钩子：任意模式下面板编辑实时回写 `LaunchOptions`，且回显偏离预设时在 guard+`_isInitializing` 包裹下置 `SelectedLaunchPresetIndex = 3`（预设回显联动）；选预设/切入自定义/重置/配置加载完成均经 `LoadFromString` 回填面板（初始化加载后立即回填一次；`InitializeAsync` 去掉 `ConfigureAwait(false)`——continuation 回 UI 线程，消除后台线程改绑定属性与面板编辑的竞态）；新增 `NotifyLaunchOptionsEdited()`：文本模式手改字符串失焦后偏离预设则回显切「自定义」并级联回填面板（未偏离仅回填） |
| Views/GamePages/ApexPage.xaml | ~8 处 | **启动参数面板常显**（删除面板 Border 的 `UseCustomLaunchOptions` Visibility 绑定——原「自定义模式才显示」致用户看不到参数选项）；面板标题键换为 `Apex.LaunchParams`；启动项 TextBox 始终可见、`UseCustomLaunchOptions` 为 true 时 `IsReadOnly`，挂 `LostFocus="OnLaunchOptionsBoxLostFocus"`；自定义面板窗口组后新增「游戏参数」组（FOV 滑杆 0-3.0 / 最大FPS 滑杆 0-600 / 显示FPS / 显示位置，绑定 `CustomLaunchOptions`，数值 0 = 不输出对应令牌）；滑杆边界放宽防解析值被收窄（Width 下限 800→0、Height 600→0、Freq 上限 360→500、InterpRatio 下限 1→0）；删除面板底部汇总 Border；「游戏设置」小节删 FOV/FPS/显示FPS/显示位置四行（仅剩鼠标灵敏度/加速）；视频设置卡删分辨率/刷新率两行（-w/-h/-freq 走启动参数通道） |
| Views/GamePages/ApexPage.xaml.cs | +9 行 | 新增 `OnLaunchOptionsBoxLostFocus` 处理器 → `VM.NotifyLaunchOptionsEdited()`（失焦而非 PropertyChanged 触发：每字符解析会过早锁定字符串框） |
| Core/Models/ApexLaunchOptions.cs | +~130 行 | 生成/解析规则调整（见 Core/CHANGELOG 同日条目：默认值归 0、InvariantCulture、大小写不敏感、LoadFromString/ResetToDefaults/Tokenize） |
| App.xaml | -2 行 | 移除 `InverseBoolToVisibilityConverter` 注册（唯一使用点随 TextBox 显隐改 IsReadOnly 而消失） |
| InverseBooleanToVisibilityConverter.cs | 删除 | 全应用无引用的死转换器 |
| Localization/Strings*.resx ×3 | +2/-2 键 | 新增 `Apex.GameParams`（游戏参数/Game Params）、`Apex.LaunchParams`（启动参数/Launch Params，面板常显后的新标题）；删除死键 `Apex.Resolution`、`Apex.GeneratedLaunchOptions`；键数 216（同工作区另有 Games.SelectorLabel 随电脑优化工作新增） |

### 影响范围
- **联动语义**: 面板常显可编辑 → 字符串实时重生成 + 预设回显自动切「自定义」（回环由 `_isLoadingOptionsFromString` 抑制，初始化期由 `_isInitializing` 拦截误切）；选预设/切入自定义/重置/加载完成 → 字符串解析回填面板；未知令牌（如调试预设的 `-condebug`）与值为 0 的已知令牌（如 `+fps_max 0`）在再生成时丢失（文本模式编辑不受影响），见 GameConfig/Apex/pitfalls.md §6
- **默认值语义**: `ApexLaunchOptions` 全部数值默认值改为 0（= 未设置、不输出）——解析无 `-w/-h` 的字符串后重新生成不会注入默认分辨率 1080p，也不会注入网络参数默认值（cmdrate/updaterate 无面板控件，此前一旦注入无法从面板移除）
- **UI 结构**: 启动选项卡自上而下为 预设 → 启动项字符串（常显）→ 启动参数面板（性能/窗口/游戏参数/网络/调试）→ 复制 → 游戏设置（鼠标项）；视频设置卡仅剩亮度/伽马——分辨率/刷新率行移除属 UI 层，`VideoConfig` 加载/保存链路未动
- **跨模块**: Core（ApexLaunchOptions 生成/解析）；GameConfig 文档（launch-options 生成规则表、pitfalls §6 改写）

---

## [2026-10-14] fix: 启动语言恢复不再绕过 INPC；清理 ApexPage Separator 无效 Background

**类型**: fix
**提交**: 未提交（工作区）
**风险**: LOW

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| Localization/LocalizationProvider.cs | ~Initialize | 初始化改为经 `CurrentCulture` setter 赋值（原直改 `_currentCulture` 私有字段不发通知），恢复路径自动补发 CurrentCulture/Item[] 通知；CurrentUICulture/CurrentCulture 副作用设置由 setter 承担 |
| Views/GamePages/ApexPage.xaml | 3 处 | 移除 Separator 的 `Background="{DynamicResource BorderBrush}"` 局部值——隐式样式模板 Border 硬编码 `StaticResource BorderBrush` 且无 TemplateBinding，局部值不生效（死代码，视觉效果不变） |

### 影响范围
- **动因**: 后台评审（xaml-binding / csharp-correctness 双维度对抗确认）发现的既有缺陷：MainWindow.Loaded 异步回调在窗口绑定求值后才调用 `Initialize(state.Language)`，保存过 en-US 的用户重启后主窗口 chrome 与默认页 loc:Loc 绑定停留中文（本批新增的 GameProfileTitleConverter 属懒实例化路径不受影响，但同样是该模式的消费方）
- **行为**: 保存 en-US 冷启动直接显示英文（UIA 实测：en-US 冷启动全英文 → invoke 语言按钮 → 切中文并持久化 zh-CN）；App.OnStartup 的 `Initialize()`（绑定求值前调用）行为不变；游戏 tab 标题中英往返已验证
- **跨模块**: 无（LocalizationProvider 仅 App 层消费；SetCulture/CurrentCulture 公共 API 未变）

---

## [2026-10-14] feat: 游戏页新增「电脑优化」占位 tab；修复 tab 与内容对齐及底部按钮贴边

**类型**: feat
**提交**: 50cbb90（App 代码）；533eef7（Core GameProfile.cs）
**风险**: LOW

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| Views/GamePages/PcOptimizePage.xaml(.cs) | 新增 | 电脑优化空状态占位页（居中 SettingsIconGeometry + 标题 + 描述，无 ViewModel） |
| Views/GamesPage.xaml | ~2 处 | tab Button Content 改 MultiBinding（GameProfileTitleConverter：LocKey 优先/DisplayName 回退/CurrentCulture 触发重算）；内联 selector 注册 PcOptimizeTemplate |
| Views/GamePages/GamePageSelector.cs | +2 处 | PcOptimizeTemplate 属性 + "builtin-pcopt" 分支 |
| GameProfileTitleConverter.cs | 新增 | IMultiValueConverter（项目首例），App.xaml 注册 |
| Views/GamePages/ApexPage.xaml | 2 处 | 根 Grid Margin 20,12,20,0 删除（消除与 GamesPage 的双重 20px 嵌套，内容与 tab 条左对齐）；底部按钮行 Margin 加 bottom 16 |
| Views/GamePages/Cs2Page.xaml | 2 处 | 同上 |
| Localization/Strings{,.zh-CN,.en}.resx | +2 键/份 | Games.PcOptimize（电脑优化/PC Optimization）、Games.PcOptimizeDesc（功能开发中，敬请期待/Coming soon） |
| （Core）Models/GameProfile.cs | +10 行 | 见 Core/CHANGELOG.md 同日条目 |

### 影响范围
- **UI**: 游戏页 3 个 tab（CS2/APEX/电脑优化）；内容卡片左缘 40→20px 与 tab 条对齐；tab-内容间距 28→16px；底部按钮距窗口下缘 16px
- **本地化**: tab 标题经 MultiBinding 绑 CurrentCulture，语言切换动态刷新（UIA 实测中英往返正常）
- **跨模块**: Core（GameProfile.DisplayNameLocKey + builtin-pcopt）；文档同步 App/README+data-model、Core/data-model、docs/README+INDEX、design/games-tab-overflow-design（双树，design 仅权威树）

---

## [2026-10-14] feat: 准心设置新增「旋转」参数；描边粗细行对齐滑杆行规格

**类型**: feat
**提交**: 50cbb90
**风险**: LOW

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| Views/CrosshairPage.xaml | +11/-4 | 亮度行后新增旋转行（Slider 0-360 + NumericTextBox，绑定既有 `Config.Rotation`——模型/Clone/CopyFrom/ConfigurationService 此前已支持，UI 未暴露）；效果区描边粗细行取消 24px 缩进、与「启用描边」开关行同缩进，数值框补 `Margin="8,0,0,0"` 与其他滑杆行同规格 |
| Views/CrosshairPage.xaml.cs | +6/-0 | 预览 `RenderCrosshair()` 对 `CrosshairCanvas` 施加 `RenderTransform(RotateTransform 旋转角, 画布中心)`，0° 置 null 防残留 |
| Views/OverlayWindow.cs | +5/-0 | 覆盖层 `RenderCrosshair()` 对 `_canvas` 同型施加旋转变换（App 未使用 Services 层 CrosshairRenderer，预览与覆盖层均为自绘 Shape，两条路径必须各自应用，否则覆盖层不随参数旋转） |
| Localization/Strings{,.zh-CN,.en}.resx | +3/-0 ×3 | 新增 `Crosshair.Rotation`（旋转 / 旋转 / ROTATION），置于 `Crosshair.CenterSize` 与 `Crosshair.Color` 之间 |
| docs/App/data-model.md（双树） | 同步 | 控制面板描述补旋转行与描边粗细新对齐；OverlayWindow.RenderCrosshair 表行补旋转变换说明 |

### 影响范围
- **行为**: 旋转 0-360° 实时生效于预览与覆盖层（`UpdateSourceTrigger=PropertyChanged`，走既有四级 PropertyChanged 重绘链路）；`Rotation` 字段本就随 config.json/预设序列化，旧配置文件缺字段反序列化为默认 0°
- **预留渲染器**: Services 层 `CrosshairRenderer` 的 RotateTransform 实现保持不变（App 未引用，属预留代码，本次未改动）
- **验证**: 评审工作流 96/96 断言全过（真实 WPF STA harness：真实加载 CrosshairPage BAML 检查绑定表达式、Slider/VM 双向同步、预览与 OverlayWindow 旋转变换含 RenderTargetBitmap 像素级旋转对比、AllowsTransparency 窗口保持可见且逐 Shape Opacity 在变换下不变、三 resx 文化取值与回退、六既有滑杆行无损、预设/配置 JSON 往返、旧配置缺字段反序列化默认 0）

---

## [2026-10-14] fix: 预设选择按 Id 保全防删除重置；主题画笔全部冻结防动画泄漏

**类型**: fix
**提交**: 50cbb90
**风险**: MEDIUM

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| ViewModels/CrosshairViewModel.cs | +79/-14 | `LoadPresets()` 替换列表前捕获 `SelectedPreset?.Id`，替换后按 Id 重解析选中项（新增 `_updatingPresets` 抑制标志，`OnSelectedPresetChanged` 对 null/抑制期早退，不触发 CopyConfig/持久化，保住未保存微调）；仅当 Id 确实不存在才回退默认。根因：列表每次整体替换（反序列化新实例+重合成默认预设），ComboBox（TwoWay）与弹窗列表清空选中后 null 回推，触发回退分支把当前配置静默重置为默认并改写 appstate——评审代理在真实 WPF 环境实测复现（弹窗 TwoWay 与 ComboBox 两条路径各复现一次）。二轮评审再发现并修复同型缺口：catch 分支（预设仓库瞬时加载失败）原在抑制块外整体替换降级列表且不保留选中 Id，损失被推迟放大为下一次成功重载时的静默重置——新增 `_lastSelectedPresetId` 字段（非抑制选中时记录），回退分支先按该 Id 无副作用恢复（抑制块内，不 CopyConfig/不写 appstate），Id 确实不存在才回退默认；catch 分支降级列表替换纳入抑制块并按该 Id 尽力恢复选中。附带：`ImportPresetFromFileAsync` 改为按 Id 从重载列表选中（原选保存前实例，不在重载列表中，ComboBox 高亮会丢）；默认预设名随界面语言本地化（`Preset.Default`，堵住英文界面保存 "Default" 不触发重名序号的缺口） |
| MainWindow.xaml.cs | +1/-1 | 弹窗 ListBox SelectedItem 绑定 TwoWay→OneWay：弹窗定位为纯管理界面（删除/导入/导出），点击行仅本地高亮、不影响生效预设（与最初一次性赋值语义一致）；列表刷新能力（ItemsSource 属性绑定）保留 |
| Themes/DesignTokens.xaml | +29/-25 | 全部 22 个 SolidColorBrush 加 `PresentationOptions:Freeze="True"`：冻结后模板内属性路径动画（ToggleSwitch 勾选态、按钮/复选框/文本框悬停聚焦）在元素实例上自动克隆画笔，不再原地改写共享资源——修复开启描边/阴影期间全应用 `TextSecondaryBrush` 等被污染为霓虹绿；既有样式同型泄漏一并修复 |

### 影响范围
- **行为**: 删除任意非当前预设不再影响当前准心配置与 appstate；预设仓库瞬时加载失败不再放大为静默配置重置（catch 降级 + 恢复后按最近选中 Id 无副作用恢复）；开启效果开关期间全局次级文字/控件颜色保持不变；英文界面默认预设显示 "Default" 且同名保存会加序号
- **弹窗语义**: 点击行不再应用预设（管理界面定位）；如需行点击应用，应显式加 SelectionChanged→按 Id 设置 `SelectedPreset`（会恢复 CopyConfig 语义，需另行评估未保存微调）
- **冻结语义**: 主题画笔运行时不可变（全仓静态扫描确认无运行时改写点）；后续如需运行时换肤须改为克隆/替换资源方式
- **验证**: 两轮评审工作流（真实 BAML/STA 环境 + Fake 仓库身份抖动/可注入异常）：冻结修复 141 项动态断言全过；选择保全修复首轮 42/42（六场景 + 标志卫生），二轮评审发现 catch 分支缺口，修复后复验 74/74（T7 加载失败→恢复不重置、默认预设降级恢复、六场景回归、新回退分支语义与异常注入）
- **关联**: 修复对象为上文「预设管理优化」条目相关改动引入/暴露的回归

---

## [2026-10-14] feat: 单实例校验（命名 Mutex 防重复启动）

**类型**: feat
**提交**: 50cbb90
**风险**: LOW

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| App.xaml.cs | +92/-0 | OnStartup 最先尝试创建 `Local\CrosshairPro.SingleInstance` 命名 Mutex：未获得所有权时经 `ExitAsAlreadyRunning()` 按已保存的语言偏好（`ReadSavedLanguage()` 同步读取，规避 LoadStateAsync 在 UI 线程 sync-over-async 死锁）弹本地化提示（`App.AlreadyRunning`）后 `Shutdown()` 退出；构造抛 `UnauthorizedAccessException`（同名互斥体存在但无权打开，如同会话管理员实例先启动/名称被占用）时走同一优雅退出路径；新增 OnExit 主动 Release/Dispose（未持有所有权时吞异常，退出路径已提前 Dispose 置空） |
| Localization/Strings.resx · Strings.zh-CN.resx · Strings.en.resx | +1 键×3 | 新增 `App.AlreadyRunning` 提示文案（弹窗标题复用既有 `App.Title`） |

### 影响范围
- **行为**: 重复启动不再产生第二个准心叠加层，同时避免第二实例全局热键注册失败（RegisterHotKey 冲突）；互斥体被无权打开时不再崩溃（此前会在 DispatcherUnhandledException 注册前直接崩溃，已实测复现）
- **锁定语义**: Mutex 为 `Local\` 命名空间（同一登录会话内唯一，多用户会话互不影响）；进程异常退出时系统自动回收，不会残留锁
- **跨模块**: Core（新增 CrosshairProPaths.cs，见 Core/CHANGELOG）；Services（JsonConfigRepository 路径推导改用，见 Services/CHANGELOG）

---

## [2026-10-14] style: 开关滑块改方圆造型

**类型**: style
**提交**: 50cbb90
**风险**: LOW

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| Themes/ControlStyles.xaml | ~1 处 | `ToggleSwitch` 滑块 CornerRadius 8（圆形）→ `RadiusSm`（方圆），与轨道圆角一致；尺寸/颜色/行程/动画不变 |

### 影响范围
- **UI**: 全部 `ToggleSwitch` 用点（CrosshairPage 效果区、ApexPage、Cs2Page）滑块同步变方圆；此前 cdf152f 仅轨道改矩形微圆角、滑块仍为圆形。CustomSlider 的圆形滑块点不受影响

---

## [2026-10-14] refactor: Apex 启动参数与游戏设置同卡分区，开关改矩形微圆角并加父子联动

**类型**: refactor
**提交**: ControlStyles 外形随 cdf152f 提交；ApexPage 分区重构、缩进取消与值联动随 50cbb90 提交
**风险**: MEDIUM

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| Themes/ControlStyles.xaml | ~3 处 | `ToggleSwitch` 40×22 胶囊 → 44×22 矩形微圆角（CornerRadius 用 `RadiusSm`），滑块边距 2→3、行程 X 20→22（随 cdf152f 提交） |
| Views/GamePages/ApexPage.xaml | +95/-98 | ① 独立「游戏设置」卡并入「启动选项」卡：Separator + Accent 子标题分区，含鼠标灵敏度/鼠标加速/FOV/FPS/显示FPS/显示位置 6 行——启动参数与游戏设置同卡、与视频/画质等其他配置分开（自定义启动面板 性能/窗口/网络/调试 分组不变，信箱比例行保持在「窗口」组） ② 父子联动：级联阴影←启用阴影、体积雾←体积光照、倍镜灵敏度 6 个滑杆行←独立倍镜灵敏度开关（`x:Name` + `ElementName` 绑定 IsChecked→IsEnabled，父关子整行禁用） ③ 联动子项取消缩进（级联阴影/体积雾标签与父项同列） ④ 值联动：父开关经 UI 点击关闭时子开关值同步置 0 |
| Views/GamePages/ApexPage.xaml.cs | +20 | `OnEnableShadowsClick`/`OnVolumetricLightingClick`：用 Click 事件（仅用户点击触发，加载配置/应用预设经绑定更新 IsChecked 不触发）检测父开关关闭，置 `CsmEnabled`/`VolumetricFog` = 0，经 PropertyChanged 刷新子开关 UI |

### 影响范围
- **数据流**: 游戏设置类条目（fps_max/cl_fov_scale/cl_showfps/cl_showpos）常规配置入口收敛为 settings.cfg；配套 Core `ApexLaunchOptions.GenerateOptionsString()` 改为 `+fps_max` 条件输出并移除 `+cl_fovScale`（见 Core/CHANGELOG 同日条目，随 b546b85 提交），**结构化生成通道**（自定义面板）的启动项默认值不再覆盖游戏设置。注意：启动项预设字符串（竞技优化/高画质仍含 `+cl_fovScale "2"`，分别另带 `+fps_max 0`/`+fps_max 279`）与文本模式行为未变，选用预设或手填后仍可能覆盖 settings.cfg——如需彻底收敛可后续清理预设模板
- **UI**: 开关为 44×22 矩形微圆角（滑块同为方圆，见上方 style 条目）；联动子项父开关关闭时整行禁用（Opacity 0.4），布尔子项值同步置 0（重新开启父项不自动恢复，保持关闭）；倍镜滑杆子项仅禁用不禁值
- **跨模块**: Core（ApexLaunchOptions.cs）；文档同步 Core/data-model、GameConfig/Apex/pitfalls+launch-options（双树）

---

## [2026-10-14] feat: 预设管理优化（创建时间/重名序号）与效果区平铺药丸开关

**类型**: feat
**提交**: cdf152f（App 代码）/ b2b8175（PresetService 排序），文档随 ddfff7e；行数以 e946b95..cdf152f 为基线
**风险**: LOW

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| Views/CrosshairPage.xaml | +18/-12 | 效果区去掉 Expander 展开收起，平铺三行：启用描边/启用阴影改为「标签居左 + `ToggleSwitch` 药丸开关居右」（复用 ControlStyles 既有样式），描边粗细为缩进 24 的标签+NumericTextBox 行；区块标题由 `Crosshair.Advanced`（高级）改为 `Effects.Header`（效果） |
| MainWindow.xaml.cs | +33/-10 | 预设管理弹窗列表项改为「名称 + 创建时间（11px 次级色，`IsDefault` 时经 DataTrigger 隐藏）+ 删除×」两行布局，创建时间 Tooltip 用新键 `Preset.CreatedAt`；列表 ItemsSource/SelectedItem 由一次性赋值改为对 CrosshairViewModel 的属性绑定（`LoadPresets()` 会替换整个列表实例，原写法弹窗内删除后不刷新） |
| ViewModels/CrosshairViewModel.cs | +36/-3 | `SavePresetWithNameAsync` 重名处理：已存在同名预设时末尾追加数字序号（`x`→`x (1)`→`x (2)`；名称自带 ` (n)` 序号时从下一号续起，超长序号 TryParse 防御），Toast/`CurrentPresetName` 使用最终名称 |
| UtcToLocalTimeConverter.cs | +26/-0 | 新增 UTC DateTime → 本地时间字符串转换器（`yyyy-MM-dd HH:mm`），供创建时间绑定 |
| App.xaml | +3/-0 | 注册 `UtcToLocalTimeConverter` 资源（代码构建的模板内亦直接实例化） |
| Localization/Strings{,.zh-CN,.en}.resx | +3/each | 新增键 `Preset.CreatedAt`（创建时间 / Created at） |

### 影响范围
- **行为**: 效果开关绑定路径不变（`Config.Effects.Outline.Enabled` / `Config.Effects.Shadow.Enabled`），仅布局与视觉变化；保存同名预设不再静默产生重名而是自动追加序号去重
- **排序**: 预设列表（工具栏 ComboBox + 管理弹窗）默认按创建时间降序，由 Application 层 `LoadAllPresetsAsync()` 实现（见 Application CHANGELOG 同日条目）；默认预设仍固定置顶
- **样式**: `CustomExpander` 样式及 App.xaml 隐式 Expander 样式保留于 ControlStyles（当前无使用方，留作主题资源）
- **跨模块**: Application 层 PresetService；文档同步 docs/App/*、docs/Application/api-preset.md（双树）

---

## [2026-10-14] style: 布尔选项行改为药丸开关（标签居左、开关居右）

**类型**: style
**提交**: cdf152f（当时为工作区变更，后与后续样式调整合并入该提交）
**风险**: LOW

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| Themes/ControlStyles.xaml | +95/-0 | 新增 `ToggleSwitch` 样式：CheckBox 重模板为 40×22 药丸轨道 + 16px 圆形滑块；选中 `#0D260D` 底/`#00FF00` 强调色，滑块 150ms CubicEase 平移；悬停仅在未选中时静态提亮（MultiTrigger 带 IsChecked=False 条件，避免与 Checked 动画冲突）；禁用 Opacity 0.4 |
| Views/GamePages/ApexPage.xaml | +165/-39 | 18 处 `CustomCheckBox` 勾选行改为 `*/Auto` 双列行（标签居左 + `ToggleSwitch` 居右）：自定义启动项面板 8 处（HighPriority/SkipIntro/DisableJoystick/WindowedMode/BorderlessWindow/ShowPositionInfo/DevMode/EnableConsole）+ 画质/性能/游戏/倍镜设置 10 处（EnableShadows/CascadeShadowMaps/VolumetricLighting/VolumetricFog/RagdollPhysics/DynamicResolution/MouseAcceleration/ShowFPS/ShowPosition/PerScopeSensitivity）；子选项改为标签缩进 24（开关仍右对齐）；文件头行排版规格注释同步 |
| Views/GamePages/Cs2Page.xaml | +7/-0 | `ConfigItemTemplateSelector.BoolTemplate` 同步改为「标签居左 + ToggleSwitch 居右」双列行 |

### 影响范围
- **行为**: 布尔选项视觉由勾选框变为药丸开关，绑定与数值语义不变（仍为 CheckBox IsChecked；Apex 整型配置项继续经 IntToBoolConverter）
- **样式**: `CustomCheckBox` 样式保留（CrosshairPage 等仍在使用），仅游戏配置页换用 `ToggleSwitch`；ControlStyles.xaml 工作区累计 diff 另含已记录的 SmoothScrollViewer ScrollStep +1/-1（见上文同日条目）
- **跨模块**: 无；文档同步 docs/App/data-model.md、docs/GameConfig/CS2/CHANGELOG.md（双树）

---

## [2026-10-14] fix: 游戏配置导航图标改为设置样式

**类型**: fix
**提交**: cdf152f（当时为工作区变更，后随该提交入库）
**风险**: LOW

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| MainWindow.xaml | +1/-1 | 左侧导航"游戏配置"TabNavItem 的 IconGeometry 由 `Gamepad` 改为 `Settings`（复用 IconGeometries.xaml 已有 `SettingsIconGeometry` ⚙ 齿轮图标，与准心图标同为线条风格） |

### 影响范围
- **行为**: 仅导航栏游戏配置入口图标变化；Tooltip/本地化/命令绑定不变
- **跨模块**: 无；`GamepadIconGeometry` 资源保留（其他位置可复用），文档同步 docs/App/CHANGELOG.md（双树）

---

## [2026-10-14] fix: 加快 SmoothScrollViewer 滚轮滚动速度

**类型**: fix
**提交**: cdf152f（当时为工作区变更，后随该提交入库）
**风险**: LOW

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| Controls/SmoothScrollViewer.cs | ~3 处 | ScrollStep 默认值 32→120px；步长按实际 Delta 等比缩放（`-(e.Delta/120)*ScrollStep`，触控板小 Delta 不过跳）；动画期间新滚轮事件改为在 `_targetOffset` 上累加（连续滚动速度叠加），且动画中跳过目标相同早退守卫（避免误吞反向滚轮事件） |
| Themes/ControlStyles.xaml | +1/-1 | `SmoothScrollViewer` 样式 ScrollStep setter 32→120 |

### 影响范围
- **行为**: CrosshairPage / ApexPage / Cs2Page 三处使用该样式的滚动区域每格滚轮滚动距离约为原来的 3.75 倍，快速连续滚动可叠加
- **跨模块**: 无；文档同步 docs/App/data-model.md（双树）

---

## [2026-09-01] feat: add CS2 config support and update docs

**类型**: feat
**提交**: f5d4d18
**风险**: LOW

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| ViewModels/Cs2ConfigViewModel.cs | +195/-0 | 新增 CS2 配置视图模型，复用 GameConfig 策略读写 CS2 配置 |
| Views/GamePages/Cs2Page.xaml | +194/-0 | 新增 CS2 配置页面 UI |
| Views/GamePages/Cs2Page.xaml.cs | +55/-0 | CS2 页面后台（初始化与保存流程） |
| Views/GamePages/GamePageSelector.cs | +5/-1 | 新增 Cs2Template，按游戏 ID "builtin-cs2" 映射到 CS2 页面模板 |
| Localization/Strings.resx | +64/-0 | CS2 词条（默认语言） |
| Localization/Strings.en.resx | +64/-0 | CS2 词条（英文） |
| Localization/Strings.zh-CN.resx | +64/-0 | CS2 词条（简体中文） |
| Views/GamesPage.xaml | +5/-0 | 游戏页布局微调 |
| App.xaml.cs | +1/-0 | DI 注册 Cs2ConfigViewModel 单例 |

### 影响范围
- **API**: DI 容器新增 Cs2ConfigViewModel；GamePageSelector 新增 Cs2Template 属性
- **跨模块**: 无源码变更；同提交更新 docs/GameConfig/CS2 文档（integration、pitfalls、data-model 等）
- **数据模型**: 无
- **配置**: 无

---

## [2026-09-01] feat: add Chinese localization support

**类型**: feat
**提交**: eb57c0b
**风险**: MEDIUM

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| Localization/Strings.zh-CN.resx | +637/-0 | 新增简体中文资源文件 |
| CrosshairPro.App.csproj | +2/-1 | NeutralLanguage 设为 zh-CN，SupportedCultures 设为 zh-CN;en |
| Localization/LocExtension.cs | +13/-17 | 由返回静态字符串改为 Binding 索引器路径 [Key]（绑定 LocalizationProvider.this[Key]），"Item[]" PropertyChanged 触发全部绑定自动刷新 |
| Localization/LocalizationProvider.cs | +20/-13 | 配合动态绑定机制调整 |
| Views/GamePages/ApexPage.xaml | +97/-96 | 文案改为 loc:Loc 动态绑定 |
| Views/CrosshairPage.xaml | +17/-16 | 同上 |
| MainWindow.xaml | +11/-11 | 同上 |
| Views/GamesPage.xaml | +2/-1 | 同上 |

### 影响范围
- **API**: loc:Loc 标记扩展返回类型变为 BindingExpression；所有页面文案改为动态绑定
- **跨模块**: 无（仅 App）
- **数据模型**: 无
- **配置**: 程序集中性文化设为 zh-CN，未覆盖语言的回退行为改变

---

## [2026-08-10] fix: improve localization and UI polish

**类型**: fix
**提交**: 73c777d
**风险**: MEDIUM

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| App.xaml.cs | +46/-31 | 新增 DispatcherUnhandledException 全局异常处理；DI 构建包入 try/catch（失败弹窗并 Shutdown）；语言改为 MainWindow.Loaded 后异步加载，移除启动时同步读 appstate 的阻塞 |
| Views/GamePages/ApexPage.xaml | +150/-149 | UI 打磨与本地化修正 |
| Localization/LocExtension.cs | +10/-16 | 修复语言键解析逻辑 |
| MainWindow.xaml | +11/-11 | 布局与文案调整 |
| Views/CrosshairPage.xaml | +16/-17 | 布局调整 |
| Localization/LocalizationProvider.cs | +4/-7 | 修复初始化逻辑 |
| Views/GamesPage.xaml | +1/-2 | 微调 |

### 影响范围
- **API**: 启动流程变化——语言初始化异步化，异常不再静默吞掉而是弹窗
- **跨模块**: 无
- **数据模型**: 无
- **配置**: appstate.json 的 Language 改为窗口加载后异步读取

---

## [2026-10-14] feat: 统一 Apex/CS2 配置页排版，配置管理移至底部并支持生成配置文件

**类型**: feat
**提交**: cdf152f（当时为工作区变更，后随该提交入库）
**风险**: MEDIUM

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| Views/GamePages/ConfigItemTemplateSelector.cs | +35/-0 | 新增：按 `ConfigItemType` 选择配置项统一行模板（Bool→开关 / Int→滑杆+数值框 / Enum→下拉 / String→文本） |
| Views/GamePages/Cs2Page.xaml | +125/-83 | 配置项改经模板选择器渲染（含 String 行模板），消除 `Sections[x].Items[y]` 项级索引绑定；新增底部"配置管理"卡（本地配置路径 + 打开目录 + 生成配置文件）；底部按钮改用 `Cs2.*` 本地化键 |
| Views/GamePages/ApexPage.xaml | +341/-301 | 行规格统一（开关 `CustomCheckBox`、滑杆行 `*/160/64` 三列、下拉行宽 160、子选项缩进 24）；"配置文件管理"卡自顶部移至最下方并更名"配置管理"，新增启动项文件生成行；修复历史空提示 int 绑定 Bool 转换器永不显示的问题；修复注释乱码 |
| ViewModels/Cs2ConfigViewModel.cs | +111/-0 | 新增 `ConfigFilePath`、`OpenConfigFolderCommand`、`GenerateConfigFileCommand`（生成 exec 用 .cfg：fps_max/cl_showfps cvar + 启动项/视频设置注释；bool 渲染为 1/0；UTF-8 无 BOM；值取自当前 Sections 含未保存修改） |
| ViewModels/ConfigItemWrapper.cs | +22/-1 | `DisplayName` 增加项 Key→本地化键映射（英文界面不再显示策略层硬编码中文），未映射项回退策略定义 |
| ViewModels/ApexConfigViewModel.cs | +30/-0 | 新增 `GenerateLaunchOptionsFileCommand`（SaveFileDialog 导出当前启动项为文本文件） |
| Localization/Strings.resx / Strings.zh-CN.resx / Strings.en.resx | 各 +54/-0 | 新增 18 键：Game.ConfigManagement/GenerateConfig/OpenConfigFolder 系列、Cs2.ResetToDefault/SaveConfiguration/LocalConfigFile/GenerateConfigDesc、Apex.ScopeSection/LaunchOptionsFile/GenerateLaunchOptionsDesc、Dialog.GenerateCs2Config/GenerateApexLaunchOptions、Filter.CfgFiles/TextFiles |

### 影响范围
- **UI**: 两页卡片顺序统一——Apex：启动选项→视频→画质→性能→游戏→瞄准镜→预设→**配置管理（底部）**；CS2：视频→游戏→启动项→**配置管理（底部）**
- **CS2 生成文件**: `crosshairpro_cs2.cfg` 仅含安全白名单 cvar 与注释，不写游戏目录，用户自行放入 cfg 目录（编码 UTF-8 无 BOM，见 GameConfig/CS2/pitfalls.md §11）；坑点 App §17 / CS2 §18（索引绑定）标记已解决，CS2 底部按钮复用 Apex 本地化键的怪癖已修复
- **兼容性**: 无持久化结构变更，无 DI 变更，本地化仅新增键

---

## [2026-08-10] feat: add localization support and improve UI components

**类型**: feat
**提交**: 55064e1
**风险**: MEDIUM

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| Localization/LocalizationProvider.cs | +119/-0 | 新增语言提供者（单例，负责读取/切换语言并广播变更） |
| Localization/Strings.resx | +637/-0 | 默认语言资源 |
| Localization/Strings.en.resx | +613/-0 | 英文资源 |
| Localization/LocExtension.cs | +48/-0 | 新增 loc:Loc 标记扩展 |
| Localization/Strings.cs | +54/-0 | 强类型资源键访问 |
| Controls/SmoothScrollViewer.cs | +173/-0 | 平滑滚动控件 |
| Controls/ScrollViewerBehavior.cs | +60/-0 | 滚动附加行为 |
| Views/GamePages/ApexPage.xaml | +365/-564 | 大规模重构为本地化绑定布局 |
| ViewModels/ApexConfigViewModel.cs | +63/-50 | 文案绑定本地化 |
| MainWindow.xaml.cs | +58/-22 | 窗口文案与初始化适配 |
| ViewModels/CrosshairViewModel.cs | +22/-14 | 同上 |
| App.xaml.cs | +26/-0 | 启动时 InitializeLocalization（同步读 appstate 的 Language） |
| MainWindow.xaml | +21/-12 | 布局调整 |
| Views/CrosshairPage.xaml | +20/-18 | 布局调整 |
| Themes/ControlStyles.xaml | +39/-0 | 新样式 |
| CrosshairPro.App.csproj | +2/-1 | 声明 SupportedCultures en |
| Views/GamesPage.xaml | +2/-1 | 微调 |
| Core/Models/ApexVideoConfig.cs | +52/-0 | （跨模块，同提交）新增配置字段 |
| Core/Models/AppPersistedState.cs | +3/-0 | （跨模块，同提交）新增 Language 字段 |
| Services/ApexConfigService.cs | +3/-0 | （跨模块，同提交）适配新字段 |

### 影响范围
- **API**: AppPersistedState 新增 Language 字段；新增本地化基础设施（LocalizationProvider/loc:Loc）
- **跨模块**: Core 数据模型（ApexVideoConfig、AppPersistedState）与 Services 同提交变更
- **数据模型**: AppPersistedState、ApexVideoConfig 变更
- **配置**: appstate.json 新增 Language 键；旧文件缺省该键时按默认语言处理

---

## [2026-07-31] refactor: improve Apex config UI binding

**类型**: refactor
**提交**: c69660e
**风险**: MEDIUM

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| Views/GamePages/ApexPage.xaml | +436/-48 | 绑定方式改进、界面分区重排 |
| ViewModels/ApexConfigViewModel.cs | +209/-9 | 绑定属性与保存流程重构 |
| InverseBooleanToVisibilityConverter.cs | +31/-0 | 新增反向布尔到 Visibility 转换器 |
| App.xaml | +3/-0 | 注册 InverseBooleanToVisibilityConverter 资源 |

### 影响范围
- **API**: App 资源字典新增 InverseBooleanToVisibilityConverter
- **跨模块**: 无（4 个文件全部在 App）
- **数据模型**: 无
- **配置**: 无

---

## [2026-07-31] feat: implement Apex Legends config service and CS2 docs

**类型**: feat
**提交**: c85e699
**风险**: HIGH

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| ViewModels/ApexConfigViewModel.cs | +316/-45 | 接入 IApexConfigService，新增启动项/设置/视频配置属性与读写流程 |
| Views/GamePages/ApexPage.xaml | +466/-29 | Apex 完整配置界面（启动项、视频、游戏内设置） |
| IntToBoolConverter.cs | +30/-0 | 新增 int 到 bool 转换器（0 为 false） |
| Views/GamePages/ApexPage.xaml.cs | +19/-1 | 页面初始化适配 |
| App.xaml | +3/-0 | 注册 IntToBoolConverter |
| Application/Interfaces/IApexConfigService.cs | 新增 | （跨模块，同提交）Apex 配置服务接口 |
| Application/Services/ApexConfigService.cs | 新增 | （跨模块，同提交）Apex 配置读写实现 |
| Application/DI/ServiceCollectionExtensions.cs | 修改 | （跨模块，同提交）注册 ApexConfigService |
| Core/Models/ApexLaunchOptions.cs | 新增 | （跨模块，同提交）Apex 启动项模型 |
| Core/Models/ApexSettingsConfig.cs | 新增 | （跨模块，同提交）Apex 设置模型（+251 行） |
| Core/Models/ApexVideoConfig.cs | 新增 | （跨模块，同提交）Apex 视频设置模型（+263 行） |

### 影响范围
- **API**: 新增 IApexConfigService 并注册 DI；App 资源字典新增 IntToBoolConverter
- **跨模块**: Core 新增 3 个 Apex 数据模型、Application 新增服务（同提交变更）
- **数据模型**: ApexLaunchOptions、ApexSettingsConfig、ApexVideoConfig（新文件）
- **配置**: Apex 配置改由 ApexConfigService 持久化（路径见 Services 模块文档）

### 回滚指南（HIGH 风险）
- 回滚: `git revert c85e699`
- 检查文件: src/CrosshairPro.App/App.xaml（转换器注册）、src/CrosshairPro.App/Views/GamePages/ApexPage.xaml、src/CrosshairPro.Application/DI/ServiceCollectionExtensions.cs
- 副作用: 后继提交 c69660e、55064e1 均在其基础上重构同一批文件，单独 revert 大概率冲突；如需撤销整个 Apex 功能应连同后续提交一并处理

---

## [2026-07-31] feat: add game-specific config system with Apex Legends support

**类型**: feat
**提交**: 3f40dcf
**风险**: MEDIUM

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| Views/GamesPage.xaml | +24/-154 | 静态游戏卡片改为模板驱动布局 |
| Views/GamePages/ApexPage.xaml | +117/-0 | Apex 页面骨架 |
| ViewModels/GamesViewModel.cs | +34/-85 | 改为基于 GameProfile 的游戏配置管理 |
| ViewModels/ApexConfigViewModel.cs | +84/-0 | Apex 配置 VM 骨架 |
| ViewModels/ConfigItemWrapper.cs | +64/-0 | 通用配置项包装（供绑定） |
| Views/GamePages/GamePageSelector.cs | +26/-0 | 按 GameProfile 选择游戏页面模板 |
| Views/GamePages/ApexPage.xaml.cs | +30/-0 | 页面后台 |
| ConfigTypeToVisibilityConverter.cs | +31/-0 | 配置类型到 Visibility 转换器 |
| Views/GamesPage.xaml.cs | +15/-1 | 适配模板驱动 |
| App.xaml.cs | +7/-2 | DI 注册新 ViewModel |
| App.xaml | +3/-0 | 注册 ConfigTypeToVisibilityConverter |
| ViewModels/MainViewModel.cs | +1/-4 | 微调 |
| Core/Models/GameProfile.cs | +4/-1 | （跨模块，同提交）新增 IsSelected 属性 |

### 影响范围
- **API**: GamePageSelector 新增模板选择机制；DI 新增 ApexConfigViewModel
- **跨模块**: Core GameProfile 模型小改（新增 IsSelected，同提交）
- **数据模型**: GameProfile 变更（向后兼容，新增字段）
- **配置**: 无

---

## [2026-07-31] feat: implement tab navigation UI with pages and viewmodels

**类型**: feat
**提交**: ced3254
**风险**: HIGH

> 注：本文件下方两条无提交号、同为 2026-07-31 的条目（页面导航系统 / 自定义控件与主题）描述的是本提交的部分内容。

### 变更文件（App 共 23 个文件，+3218/-708）
| 文件 | 变更 | 说明 |
|------|------|------|
| ViewModels/CrosshairViewModel.cs | +337/-0 | 准心配置 VM（自 MainViewModel 拆分） |
| Views/CrosshairPage.xaml.cs | +340/-0 | 准心页后台（预览渲染） |
| Themes/ControlStyles.xaml | +485/-1 | 按钮、标签页等全套样式 |
| Views/GamesPage.xaml | +200/-0 | 游戏页 UI |
| Views/GamesPage.xaml.cs | +24/-0 | 游戏页后台（从主窗口 DataContext 取 GamesViewModel） |
| MainWindow.xaml | +92/-208 | 移除内嵌控制面板，改为导航壳 |
| MainWindow.xaml.cs | +26/-227 | 内嵌逻辑移入页面 |
| ViewModels/MainViewModel.cs | +59/-269 | 改为页面导航容器 |
| Controls/DialogBase.cs | +257/-0 | 对话框基类 |
| Controls/ToastManager.cs | +238/-0 | 独立悬浮 Toast 窗口 |
| Controls/IconButton.cs | +222/-0 | 图标按钮控件 |
| Controls/ToastNotification.cs | +115/-0 | Toast 通知控件 |
| Controls/TabNavItem.cs | +142/-0 | 侧边导航项控件 |
| Helpers/ThemeHelper.cs | +146/-0 | 主题资源类型安全访问 |
| Themes/IconGeometries.xaml | +148/-0 | 矢量图标资源 |
| ViewModels/GamesViewModel.cs | +129/-0 | 游戏配置 VM |
| Views/CrosshairPage.xaml | +155/-0 | 准心页 UI |
| Controls/PageTemplateSelector.cs | +33/-0 | 页面模板选择器 |
| Themes/DesignTokens.xaml | +33/-0 | 设计令牌补充 |
| StringToVisibilityConverter.cs | +27/-0 | 字符串到可见性转换器 |
| Controls/CrosshairPreview.cs | +5/-3 | 适配 |
| App.xaml | +3/-0 | 资源合并 |
| App.xaml.cs | +2/-0 | DI 注册新 VM |
| Core/Models/GameConfig.cs | +20/-0 | （跨模块，同提交）游戏配置模型 |
| Core/Models/GameConfigStrategy.cs | +91/-0 | （跨模块，同提交）游戏配置策略 |
| Application/Interfaces/IGameConfigService.cs | 新增 | （跨模块，同提交）游戏配置服务接口 |
| Application/Services/GameConfigService.cs | 新增 | （跨模块，同提交）游戏配置服务实现 |
| Application/DI/ServiceCollectionExtensions.cs | 修改 | （跨模块，同提交）注册 GameConfigService |

### 影响范围
- **API**: DI 新增 CrosshairViewModel、GamesViewModel、GameConfigService；新增 IGameConfigService
- **跨模块**: Core 新增 GameConfig/GameConfigStrategy 模型、Application 新增 GameConfigService（同提交变更）
- **数据模型**: GameConfig、GameConfigStrategy（新文件）
- **配置**: 游戏专属配置由 GameConfigService 管理（路径见 Services 模块文档）

### 回滚指南（HIGH 风险）
- 回滚: `git revert ced3254`
- 检查文件: src/CrosshairPro.App/MainWindow.xaml(.cs)、src/CrosshairPro.App/App.xaml.cs（DI 注册）、src/CrosshairPro.Core/Models/GameConfig.cs、src/CrosshairPro.Application/DI/ServiceCollectionExtensions.cs
- 副作用: 后继 3f40dcf、c85e699、c69660e 均基于本提交的页面架构，单独 revert 必然冲突，仅适用于该提交刚合入后立即回退

---

## [2026-07-03] fix: tray context menu not closing on outside click

**类型**: fix
**提交**: 215e843
**风险**: LOW

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| MainWindow.xaml.cs | +16/-55 | 托盘右键菜单打开后调用 SetForegroundWindow 激活菜单窗口并改 StaysOpen=false，修复点击外部不关闭（参考 Hardcodet NotifyIcon ShowContextMenu 实现）；ShowToast 改为调用独立 Toast 窗口，删除内联构建 Toast 的约 55 行代码 |

### 影响范围
- **API**: 无
- **跨模块**: 无
- **数据模型**: 无
- **配置**: 无

---

## [2026-06-09] feat: improve overlay window stability

**类型**: feat
**提交**: c33a4a9
**风险**: MEDIUM

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| Views/OverlayWindow.cs | +27/-1 | SourceInitialized 时通过 SetWindowLong 设置 WS_EX_TRANSPARENT、WS_EX_TOOLWINDOW 扩展样式，实现鼠标穿透与工具窗口（不抢游戏焦点） |
| MainWindow.xaml | +2/-2 | 控件可见性修正 |
| MainWindow.xaml.cs | +1/-0 | 补充 using System.IO |

### 影响范围
- **API**: 无
- **跨模块**: 无
- **数据模型**: 无
- **配置**: 无
- **备注**: 即 CLAUDE.md 坑点「OverlayWindow 鼠标穿透：使用 WS_EX_TRANSPARENT、WS_EX_TOOLWINDOW 扩展样式」的来源提交

---

## [2026-06-08] feat: expand UI controls and overlay features

**类型**: feat
**提交**: c0f944b
**风险**: MEDIUM

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| MainWindow.xaml.cs | +330/-8 | 新增系统托盘图标（TrayToolTip、ContextMenu、TrayRightMouseDown，配合 GetCursorPos 定位菜单）；自定义颜色选择器对话框（ShowColorPickerDialog、AddColorSlider）；DrawImage 图片准心预览 |
| Themes/ControlStyles.xaml | +97/-0 | 新增控件样式 |
| MainWindow.xaml | +52/-14 | 布局扩展 |
| Views/OverlayWindow.cs | +51/-5 | 新增 AddImage：图片准心渲染 |
| ViewModels/MainViewModel.cs | +11/-0 | SelectImage 命令与 SelectImageRequested 事件（通知 MainWindow 打开文件对话框） |

### 影响范围
- **API**: MainViewModel 新增 SelectImageRequested 事件
- **跨模块**: 无
- **数据模型**: 无
- **配置**: 无
- **备注**: 准心样式自此支持自定义图片

---

## [2026-06-08] feat: add app icon and refactor code

**类型**: feat
**提交**: 63ca04a
**风险**: MEDIUM

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| Assets/app-icon.ico | 新增 | 应用图标（766 字节） |
| Views/OverlayWindow.cs | +35/-31 | AddLine/AddDot/AddCircle 增加 opacity 参数：透明度从 Canvas 整体设置改为逐 Shape 单独设置（修复 AllowsTransparency 窗口下整体透明度不生效） |
| MainWindow.xaml.cs | +43/-34 | 托盘图标改用 app-icon.ico（加载失败回退系统图标）；托盘菜单 StaysOpen=false |
| MainWindow.xaml | +1/-0 | 窗口 Icon 绑定 |

### 影响范围
- **API**: OverlayWindow 渲染辅助方法签名变更（新增 opacity 参数）
- **跨模块**: 无
- **数据模型**: 无
- **配置**: 无
- **备注**: 即 CLAUDE.md 坑点「必须对每个 Shape 单独设置 Opacity」的来源提交

---

## [2026-06-08] feat: add new controls and model properties

**类型**: feat
**提交**: bace47c
**风险**: MEDIUM

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| Themes/ControlStyles.xaml | +169/-57 | CustomScrollBar、CustomScrollViewer 样式及 Thumb/ToggleButton 模板 |
| ViewModels/MainViewModel.cs | +6/-0 | 新增 ToggleCrosshairRequested 事件 |
| MainWindow.xaml.cs | +7/-0 | 订阅切换准心事件，转发操作 OverlayWindow |
| MainWindow.xaml | +1/-1 | 微调 |
| Core/Models/CrosshairConfig.cs | +4/-0 | （跨模块，同提交）新增 Brightness 属性（默认 100）并纳入克隆 |

### 影响范围
- **API**: MainViewModel 新增 ToggleCrosshairRequested 事件
- **跨模块**: Core CrosshairConfig 模型变更（同提交）
- **数据模型**: CrosshairConfig 新增 Brightness（config.json 向后兼容，缺省 100）
- **配置**: config.json 新增 brightness 键

---

## [2026-06-08] feat: enhance UI styles and layout

**类型**: feat
**提交**: 8b9739d
**风险**: LOW

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| Themes/ControlStyles.xaml | +507/-42 | 新增 NumericTextBox、CompactComboBox、ComboBoxItem 样式与 SnappyEase 缓动等 |
| MainWindow.xaml | +8/-7 | 布局微调 |

### 影响范围
- **API**: 无
- **跨模块**: 无
- **数据模型**: 无
- **配置**: 无

---

## [2026-06-07] feat: update UI themes and documentation

**类型**: feat
**提交**: 81a0ba0
**风险**: MEDIUM

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| Themes/ControlStyles.xaml | +448/-0 | 基于设计令牌的全套控件样式 |
| MainWindow.xaml | +146/-171 | 布局重排以适配主题 |
| MainWindow.xaml.cs | +105/-40 | 适配调整 |
| Themes/DesignTokens.xaml | +111/-0 | 新增暗色主题设计令牌（背景/表面/控件/边框/文字/强调色等） |
| App.xaml | +31/-22 | 合并主题资源字典 |

### 影响范围
- **API**: App 资源合并结构变化——样式通过 DynamicResource 引用 DesignTokens，合并顺序不可随意调整
- **跨模块**: 同提交新增 docs/ 初版文档树（README、architecture、modules、guides）并修改 .claude/settings.json（+7 行）
- **数据模型**: 无
- **配置**: 无

---

## [2026-07-31] feat: add page navigation system and new controls

**类型**: feat
**风险**: HIGH

> 本条与下一条为 commit `ced3254`（见上方带提交号条目）部分内容的早期记录，数字已按 ced3254 的 git numstat 统一。

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| Views/CrosshairPage.xaml.cs | +340/-0 | 新增准心配置页面 |
| Views/GamesPage.xaml.cs | +24/-0 | 新增游戏配置页面 |
| ViewModels/CrosshairViewModel.cs | +337/-0 | 新增准心配置视图模型 |
| ViewModels/GamesViewModel.cs | +129/-0 | 新增游戏配置视图模型 |
| ViewModels/MainViewModel.cs | +59/-269 | 改为页面导航架构 |
| Controls/TabNavItem.cs | +142/-0 | 新增标签页导航项控件 |
| Controls/PageTemplateSelector.cs | +33/-0 | 新增页面模板选择器 |
| Controls/IconButton.cs | +222/-0 | 新增图标按钮控件 |
| Helpers/ThemeHelper.cs | +146/-0 | 新增主题资源访问助手 |
| StringToVisibilityConverter.cs | +27/-0 | 新增字符串到可见性转换器 |
| Themes/IconGeometries.xaml | +148/-0 | 新增图标几何资源 |

### 影响范围
- **架构**: 从单 ViewModel 改为页面导航架构
- **页面**: 新增 CrosshairPage、GamesPage 两个页面
- **控件**: 新增 TabNavItem、PageTemplateSelector、IconButton 等控件
- **资源**: 新增 IconGeometries.xaml 图标资源文件

### 新增功能
- `CrosshairPage`: 准心配置页面，左侧预览 + 右侧控制面板
- `GamesPage`: 游戏配置页面，管理游戏特定配置
- `CrosshairViewModel`: 准心配置逻辑，从 MainViewModel 拆分
- `GamesViewModel`: 游戏配置逻辑，支持多游戏配置
- `TabNavItem`: 左侧导航图标项，支持选中态
- `PageTemplateSelector`: 根据 PageType 选择页面模板
- `StringToVisibilityConverter`: 字符串到可见性转换
- `IconGeometries.xaml`: Material Design 风格图标集合

### 架构变更
- `MainViewModel` 改为持有子 ViewModel，不再直接管理配置
- 新增 `PageType` 枚举（Crosshair、Games）
- 页面渲染逻辑从 MainWindow 移到 CrosshairPage

---

## [2026-07-31] feat: add custom controls and theme system

**类型**: feat
**风险**: HIGH

> 本条与上一条为 commit `ced3254`（见上方带提交号条目）部分内容的早期记录，数字已按 ced3254 的 git numstat 统一。

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| Controls/DialogBase.cs | +257/-0 | 新增对话框基类 |
| Controls/IconButton.cs | +222/-0 | 新增图标按钮控件 |
| Controls/ToastManager.cs | +238/-0 | 新增 Toast 管理器（独立悬浮窗口） |
| Controls/ToastNotification.cs | +115/-0 | 新增 Toast 通知控件 |
| Controls/CrosshairPreview.cs | +5/-3 | 适配调整（控件自初始提交已存在，非本提交新增） |
| Helpers/ThemeHelper.cs | +146/-0 | 新增主题资源访问助手 |
| Themes/DesignTokens.xaml | +33/-0 | 设计令牌补充（颜色、字体、间距） |
| Themes/ControlStyles.xaml | +485/-1 | 新增控件样式定义 |
| Themes/IconGeometries.xaml | +148/-0 | 新增图标几何数据 |

### 影响范围
- **控件**: 新增多个自定义控件，统一 UI 风格
- **主题**: 引入设计令牌系统，支持主题一致性
- **样式**: 所有控件使用动画过渡，提升用户体验

### 新增功能
- `DialogBase`: 统一对话框样式，支持输入对话框
- `IconButton`: 支持内置图标和自定义 Path Geometry
- `ToastManager`: 独立悬浮窗口显示 Toast，不影响布局
- `ToastNotification`: 自动消失的提示控件
- `CrosshairPreview`: 可复用的准心预览控件（本提交为其做适配，控件自初始提交已存在）
- `ThemeHelper`: 类型安全的主题资源访问

---

## [2026-07-03] refactor: restructure project architecture

**类型**: refactor
**提交**: 6fad297
**风险**: HIGH

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| MainWindow.xaml.cs | +75/-9 | 简化代码，使用事件驱动 |
| ViewModels/MainViewModel.cs | +133/-86 | 异步初始化，事件驱动 |
| App.xaml.cs | +24/-4 | OnStartup 重写：构建 DI 容器并显示主窗口，移除模板代码 |
| App.xaml | +1/-2 | 移除 StartupUri（主窗口改由 DI 容器手动显示） |
| MainWindow.xaml | +2/-4 | 移除 XAML DataContext 声明（改由 DI 注入），根网格命名 RootGrid |
| CrosshairPro.App.csproj | +1/-0 | 新增对 CrosshairPro.Application 的项目引用 |

### 影响范围
- **架构**: App 层只依赖 Application 接口，不直接依赖 Services
- **初始化**: ViewModel 异步加载预设，恢复上次状态
- **事件**: 使用事件驱动模式，解耦 MainWindow 和 ViewModel
- **跨模块**: 同提交在 Application 新建 IConfigurationService/IPresetService/ConfigurationService/PresetService 与 DI 注册，Core 新增 AppPersistedState 并扩展 IConfigRepository 状态方法，Services 的 JsonConfigRepository 适配新接口

### 回滚指南
- 回滚: `git revert 6fad297`
- 检查文件: MainWindow.xaml.cs, MainViewModel.cs
- 副作用: 依赖新的 Application 层接口

---

## [2026-06-08] feat: major UI and ViewModel refactoring

**类型**: feat
**提交**: 8d57814
**风险**: MEDIUM

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| MainWindow.xaml.cs | +422/-0 | 主窗口重构，添加自定义对话框 |
| MainWindow.xaml | +106/-148 | 优化布局，添加控制面板 |
| ViewModels/MainViewModel.cs | +198/-79 | ViewModel 重构，添加命令和事件 |
| Themes/ControlStyles.xaml | +73/-98 | 控件样式调整 |
| Core/Models/Preset.cs | +2/-0 | （跨模块，同提交）重写 ToString() 返回预设名 |

### 影响范围
- **UI**: 自定义颜色选择器、预设管理对话框
- **命令**: 添加所有操作命令（保存、导入、导出、删除）
- **托盘**: 系统托盘菜单优化

---

## [2026-06-08] feat: enhance overlay and crosshair config

**类型**: feat
**提交**: 64f03ed
**风险**: LOW

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| Views/OverlayWindow.cs | +18/-2 | 渲染时按 Brightness 调整准心颜色明暗（新增 ApplyBrightness） |
| MainWindow.xaml.cs | +17/-2 | 预览渲染同步应用亮度（新增 ApplyBrightness） |
| MainWindow.xaml | +17/-0 | 新增亮度滑块 UI（BRIGHTNESS 区块：Slider + 数值框） |
| Core/Models/CrosshairConfig.cs | +1/-0 | （跨模块，同提交）CopyFrom 纳入 Brightness 字段 |

### 影响范围
- **功能**: 新增亮度调节（滑块 UI + ApplyBrightness，Overlay/预览同步应用亮度）
- **数据模型**: CrosshairConfig.Brightness 参与克隆（CopyFrom）

---

## [2026-06-07] feat: initial WPF application

**类型**: feat
**提交**: e649a4f
**风险**: LOW

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| App.xaml/cs | +33 | 应用程序入口 |
| MainWindow.xaml/cs | + | 主窗口 |
| OverlayWindow.cs | + | 准心叠加窗口 |
| MainViewModel.cs | + | 主视图模型 |

### 影响范围
- **初始化**: 项目初始化，WPF MVVM 架构
- **依赖注入**: 使用 DI 容器管理服务
- **热键**: 注册全局热键 Ctrl+Shift+X
