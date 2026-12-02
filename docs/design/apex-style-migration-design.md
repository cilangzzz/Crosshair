# Apex 风格迁移设计方案（WPF 落地）

> 状态：P0+P1 已实施（2026-12-02）；实施中按用户要求把范围从「ApexPage 页级换肤」升级为**全局主题替换**（见文末「全局升级实施记录」）。视觉基线为网页原型 `.claude/temp/apex-settings/apex-settings-mockup.html` 与其设计规范 `design-spec.md`（数据：156 项设置目录 `apex-settings-catalog.json`）。
> 本方案回答一个问题：如何把「炭黑三层 + Apex 红电压 + 45° 斜切」的网页观感迁移到 CrosshairPro（WPF / .NET 8），且**不破坏现有霓虹绿全局主题**。

## 概述

现状（探查结论）：全局主题为深空紫/霓虹绿，`DesignTokens.xaml` 集中令牌化 109 个 token、`ControlStyles.xaml` 32 个样式，形状语言 100% 圆角矩形（无任何斜切/skew/渐变/DrawingBrush 技法）；`App → ControlStyles → {DesignTokens, IconGeometries}` 三层合并，**无页面级字典先例**；`AccentBrush` 等资源名被 MainWindow/Crosshair/Cs2/PcOptimize/Apex 五页共享。ApexPage 当前三分组 Tab 为 Button+DataTrigger 派生样式（apex-settings-tabs-design 已实现），「游戏内设置」分组仅 9 个手写数据行。

因此迁移采用三条铁律：

1. **页面级换肤，不动全局 token**——`DesignTokens.xaml` 的现有键值一概不改；Apex 风格全部用 `Apex.*` 前缀新 token，收敛在新字典 `Themes/ApexStyle.xaml`，仅由 ApexPage 合并（页内作用域，沿用 apex-settings-tabs-design §1 的先例）。
2. **形状技法新建，画刷契约沿用**——45° 斜切用「附加属性 clip 几何 + 双层 Path 亮边」实现（WPF 无 clip-path）；frozen 画刷 + 模板动画克隆实例的既有契约（DesignTokens 头部注释）原样遵守。
3. **数据驱动渲染「游戏内设置」**——156 项目录 JSON 作为嵌入资源，按类型模板渲染；本期 UI/交互先落地，convar 读写接入为下一期（范围见 §8）。

## 一、Token 映射（design-spec → ApexStyle.xaml）

新字典沿用现有惯例：`Color` 与 `Brush` 双轨（Brush `presentationoptions:Freeze="True"`）、Metric 用 `sys:Double`/`sys:String`。RGBA css 值转 ARGB hex（如 `rgba(255,255,255,0.16)` → `#29FFFFFF`）。

| design-spec css var | WPF 资源键 | 值 | 用途 |
|---|---|---|---|
| `--bg-deep` | `Apex.BgDeepColor/Brush` | `#171519` | 页面底色（最暗层） |
| `--bg-panel` | `Apex.BgPanelColor/Brush` | `#2D2F31` | 主面板 |
| `--bg-panel-raised` | `Apex.BgRaisedColor/Brush` | `#3E3F43` | 悬停行/激活 Tab/次级面板 |
| `--bg-control` | `Apex.BgControlColor/Brush` | `#373737` | 控件盒（下拉/芯片/ghost 按钮） |
| `--bg-sunken` | `Apex.BgSunkenColor/Brush` | `#262228` | 下拉展开层/键位列表 |
| `--bg-groove` | `Apex.BgGrooveColor/Brush` | `#1B1A1F` | 滚动条槽 |
| `--line` | `Apex.LineBrush` | `#29FFFFFF` | 面板/控件 1px 描边 |
| `--line-soft` | `Apex.LineSoftBrush` | `#1AFFFFFF` | 次级分隔线 |
| `--accent` | `Apex.AccentColor/Brush` | `#DA292A` | 主红（饰条/toggle ON/选中项） |
| `--accent-hover` | `Apex.AccentHoverColor/Brush` | `#FF4747` | 悬停亮红/激活 Tab 文字 |
| `--accent-deep` | `Apex.AccentDeepColor/Brush` | `#94161A` | 深红（下划线/渐变收尾） |
| `--accent-stamp` | `Apex.AccentStampColor/Brush` | `#B21C27` | 左上角红章 |
| `--text-strong` | `Apex.TextStrongBrush` | `#FFFFFF` | 分组标题/选中值 |
| `--text-primary` | `Apex.TextPrimaryBrush` | `#D6D7DB` | 选项标签 |
| `--text-secondary` | `Apex.TextSecondaryBrush` | `#959595` | EN 副标/下拉值/单位 |
| `--text-disabled` | `Apex.TextDisabledBrush` | `#6D6B6D` | 禁用态 |
| `--track` / `--fill` / `--handle` | `Apex.TrackBrush` / `Apex.FillBrush` / `Apex.HandleBrush` | `#5E5E60` / `#C7C6C7` / `#E0E0E0` | 滑条三件套 |
| `--cut-*` 三档 | `Apex.CutPanel=14` / `Apex.CutBtn=8` / `Apex.CutCtl=6` / `Apex.CutChip=4` | `sys:Double` | 切角尺寸（px） |
| 渐变 | `Apex.TabUnderlineBrush`（水平 deep→accent）、`Apex.BtnRedBrush`（垂直 60%深红→#A30606→透明）、`Apex.ToggleOnBrush`（水平 deep→accent）、`Apex.GroupHeadBrush`（水平 8%白→2%白→透明） | LinearGradientBrush | 渐变四处，全部 Freeze |
| 氛围 | `Apex.AtmoBaseBrush`（径向 `#201D22→#171519→#0F0E11`）、`Apex.AtmoRedBrush`（径向 10% 红→透明）、`Apex.AtmoSweepBrush`（115° 白 5%）、`Apex.ScanLinesBrush`（DrawingBrush 3px 横纹 tile） | — | 见 §7 |
| 字号 | `Apex.FsPageTitle=22` / `Apex.FsTab=15` / `Apex.FsGroup=16` / `Apex.FsLabel=14` / `Apex.FsEnSub=10` / `Apex.FsMono=11` | `sys:Double` | 对应 spec 阶梯（WPF 页内略缩） |

**零硬编码原则**：ApexStyle.xaml 模板内不得出现字面量颜色（现有 ControlStyles 散布 ~10 处硬编码是教训，迁移新增代码不重蹈）。

## 二、字体方案

游戏内观感字体未公开（商业字体不可嵌），按 design-spec 选 OFL 开源替代，**嵌入打包**：

| 层 | 字体 | 许可 | 打包 |
|---|---|---|---|
| 标题/数字 display | Teko（备选 Saira Condensed） | OFL | `Assets/Fonts/Teko-{SemiBold,Bold}.ttf` |
| 正文 UI | Rajdhani | OFL | `Assets/Fonts/Rajdhani-{Medium,SemiBold}.ttf` |
| mono | Share Tech Mono | OFL | `Assets/Fonts/ShareTechMono-Regular.ttf` |
| 中文 | 不嵌入，走系统 | — | `Microsoft YaHei UI`（现状主字体） |

- csproj **无需改动**：探查确认 `<Resource Include="Assets\**\*.*" />` 通配已覆盖新增 ttf；每字体目录附 OFL 许可副本 `LICENSE-OFL.txt`（OFL 分发要求）。
- FontFamily 定义（WPF 复合回退链，中文自动落到雅黑）：

```xml
<FontFamily x:Key="Apex.FontDisplay">pack://application:,,,/CrosshairPro;component/Assets/Fonts/#Teko, Microsoft YaHei UI</FontFamily>
<FontFamily x:Key="Apex.FontUi">pack://application:,,,/CrosshairPro;component/Assets/Fonts/#Rajdhani, Microsoft YaHei UI</FontFamily>
<FontFamily x:Key="Apex.FontMono">pack://application:,,,/CrosshairPro;component/Assets/Fonts/#Share Tech Mono, Cascadia Code, Consolas</FontFamily>
```

- 注意：`#` 后名称必须与字体内部名逐字一致（Teko/Rajdhani/Share Tech Mono）；Resource（非 Copy）打包即 pack URI 可寻址。
- 现有 `FontFamilyPrimary/Mono` token 不动；ApexPage 内显式引用 Apex.* 字体。MainWindow.cs / ToastManager 等 `new FontFamily(...)` 硬编码不在本期范围。

## 三、形状技法（clip-path 的 WPF 等价实现）

WPF 没有 CSS clip-path；三档斜切统一用**附加属性 + SizeChanged 重建几何**，一次实现四处复用：

```csharp
// Helpers/ApexClip.cs（新文件，约 60 行）
public static class ApexClip
{
    // attached: ApexClip.CornerCut="14" —— 右下角单切；CornerCut="14,14" —— 左上+右下对角双切
    // OnSizeChanged 重建 PathGeometry：poly(0,0)(w,0)(w,h-cut)(w-cut,h)(0,h) / 对角变体含 (0,cut) 起点与收尾
    // 几何按 DIP 取整（UseLayoutRounding 对齐），冻结后赋给 Grid.Clip
}
```

- **面板/控件切角**：宿主 `Grid` 设 `apex:ApexClip.CornerCut="14"`（或 6/4），`Grid.Background` 为底色。
- **1px 亮边**（替代 css mask 环）：双层结构——外层 Grid `Background=Apex.LineBrush` + clip，内层 `Margin=1` 同 clip + 面板底色/控件底色。纯 XAML 结构，无 `::before` 等价物需求。
- **内发光**：css `inset` 阴影在 WPF 无直接等价；v1 仅保留顶部 1px 高亮（`Border BorderThickness="0,1,0,0" BorderBrush="#0DFFFFFF"`），内缘暗晕省略（视觉损失可忽略）。
- **平行四边形（按钮/Tab）**：`RenderTransform SkewTransform(-12°)` + 内层 ContentPresenter `SkewTransform(+12°)` 反斜保字正——与 css `skewX` 同构，无几何参与。
- **外投影**：`DropShadowEffect` 应用于 clip 后元素时阴影跟随切角形状（渲染管线先 clip 后 effect）。仅面板与主按钮两处使用（Blur 24/8），行与控件不加阴影——与 mockup 一致，避免 Glow 类 Effect 的性能坑。
- **Shape 透明度坑**（CLAUDE.md 坑点 4）：一律用画刷 Alpha 表达透明度，不给 Path/Shape 设 Opacity 属性。

## 四、组件迁移映射

| mockup 组件 | WPF 现状 | 迁移后（ApexStyle.xaml 内） | 要点 |
|---|---|---|---|
| 页内三分组 Tab | ApexSectionTabBase+3 派生（Button+DataTrigger） | `ApexTabStyle`（平行四边形 skew，zh 上/en 下双行文案） | **保留** SelectSectionCommand/SelectedSectionIndex/DataTrigger 机制；派生样式模式沿用（launch/video/game） |
| 分组标题条 | SectionHeader（TextBlock） | `ApexGroupHead`（Border：红左饰条 3px + zh/en/计数三段 + 渐变底） | ScrollViewer 无 sticky，**v1 不做吸附**（取舍记录）；间距 24 由 StackPanel Margin 提供 |
| 选项行 | 手写 Grid 行（页头注释规格） | `ApexRow`（Grid `*`/Auto、MinHeight 44、底边 1px LineSoft、hover 提亮 Trigger） | 仅数据驱动区用新列宽（下拉 230）；通道三分组沿用旧列宽约定，避免 Cs2/PcOptimize 失齐 |
| dropdown | CustomComboBox（防冻结 Popup 模板） | `ApexComboBox`（复制现模板改皮：BgControl 底、Line 描边、右下切角、选中项红字+红短条） | **沿用** ClickMode=Press + Focusable=False + AllowsTransparency 防冻结三件套 |
| slider | CustomSlider（DecreaseRepeatButton 实色填充） | `ApexSlider`（轨道 TrackBrush、已填充段 FillBrush、Thumb 12×16 矩形切角 HandleBrush） | 比例填充**免费**：Track 的 Decrease/Increase RepeatButton 机制即按 Value 分配宽度，只需换色 |
| toggle | ToggleSwitch（44×22，RadiusSm） | `ApexToggle`（40×18 切角 6、thumb 14×14 TranslateTransform X 0→24、ON=红渐变） | **保持 CheckBox 类型**与 x:Name 级联挂接点（EnableShadowsToggle/VolumetricLightingToggle/PerScopeSensitivityToggle 被 ElementName 引用），Click 事件级联机制不动 |
| keybind 芯片 | 无 | `ApexKeyChip`（Border+TextBlock，切角 4、mono 字体、无默认=斜体 "—"；listen 态红描边+DropShadow 脉冲动画） | v1 芯片展示态；监听交互 P2 |
| button | Primary/SecondaryButton | `ApexBtnRed`（skew 平行四边形红渐变）/ `ApexBtnGhost`（切角灰盒）/ `ApexBtnSm` 变体 | 页面底部 Save/Reset 同步换 Apex 款（显式 Style 引用，不改隐式样式） |
| 页头 | 纯 TextBlock 标题 | `ApexPageHeader`（36×36 红章 Path"S31" + zh 标题 + EN 大写宽距副标 + 右侧版本信息） | Path 几何用 ApexClip 同款切角 |
| 氛围层 | 无 | 根 Grid 背景=AtmoBase，叠 2 个 `IsHitTestVisible=False` Border（红角/斜光带）+ 扫描线 DrawingBrush 层 | 见 §7 |

样式归属：全部新样式进 `Themes/ApexStyle.xaml`（自身合并 `DesignTokens.xaml` 仅为取 Metric 等共用 token——或直接独立不合并，二选一在实现时定，倾向**不合并**、自包含，杜绝隐式样式泄漏）。ApexPage 根 `UserControl.Resources` 合并该字典后，页面内 `DynamicResource` 引用；其他页面零感知。

## 五、「游戏内设置」数据驱动渲染（156 项）

现状仅 9 个手写行；迁移为此分组引入目录驱动渲染。**数据即爬取目录**（apex-settings-catalog.json，5 Tab/20 组/156 项，含 configKey）。

### 5.1 模型（Core，新文件 `Models/ApexSettingsCatalog.cs`）

```csharp
public enum ApexOptionType { Dropdown, Slider, Toggle, Keybind, Button }
public class ApexOptionDef  { string Id; string NameResKey; string NameEn; ApexOptionType Type;
                              string[] Values; string Default; double? Min, Max, Step; string ConfigKey; string Note; }
public class ApexGroupDef   { string Id; string NameResKey; string NameEn; IReadOnlyList<ApexOptionDef> Options; }
public class ApexTabDef     { string Id; string NameResKey; string NameEn; IReadOnlyList<ApexGroupDef> Groups; }
public sealed class ApexSettingsCatalog { IReadOnlyList<ApexTabDef> Tabs; string GameBuild; }
```

- 目录 JSON 增补 `id` 字段（一次性脚本按 `configKey`/拼音生成稳定 slug），以 **EmbeddedResource** 打进 App：`Assets/ApexSettingsCatalog.json`（Assets 通配已覆盖）。
- `NameResKey` 指向 resx 键（见 5.3）；`Values` 沿用目录内双语复合字符串（“关闭 (Off)”），**不拆值键**——省 ~200 键且中英同显符合原型观感。

### 5.2 服务（Application，新 `Interfaces/IApexSettingsCatalog.cs` + `Services/ApexSettingsCatalogService.cs`）

- 加载/缓存 JSON → `ApexSettingsCatalog`；`AddCrosshairProServices()` 注册 Singleton。解析失败回退空目录 + Toast（不崩，与 ApexConfigService 静默回退风格一致）。

### 5.3 本地化（三 resx，沿用 LocalizedTextConverter 模式）

- 新键 ~170 个：`Apex.Set.{Id}.Name`（选项名）、`Apex.Set.Tab.{Id}` / `Apex.Set.Group.{Id}`（Tab/分组名）、`Apex.Set.ConfigKeys`（顶栏开关文案）等。`Strings.resx` + `Strings.zh-CN.resx` 中文、`Strings.en.resx` 英文，三文件键集合必须 321→~490 全对齐（缺键静默回退键名是既有行为）。
- XAML 数据驱动行内名称用 **LocalizedTextConverter**（键存模型、绑定时实时 Get、语言切换即刷）——PcOptimize 已有先例，勿用 `loc:Loc`（那是 XAML 静态键）。

### 5.4 渲染结构（ApexPage 分组 2 内）

```
分组2「游戏内设置」（settings.cfg 通道，保留原有 配置管理卡）
└─ 二级 Tab 条（ApexTabStyle 小号变体 ×5：游戏/鼠标·键盘/控制器/视频/音频）
   └─ 内容区 Grid + 5 个重叠 Grid（Visibility DataTrigger SelectedSubSectionIndex 0..4）
      └─ 每子页：可锚点列（分组≥5 时，控制器 8 组/游戏 5 组）+ ItemsControl
         （Groups → 组头 ApexGroupHead + Options → 按 Type 选 DataTemplate：
          Dropdown→ApexComboBox / Slider→ApexSlider / Toggle→ApexToggle /
          Keybind→手风琴 Expander（ApexKeyChip 列表）/ Button→ApexBtnGhost）
```

- VM 增量：`SelectedSubSectionIndex`（[ObservableProperty]，0..4）+ `SelectSubSection` 命令（沿用 int.TryParse+range 模式）；**注意**现有 `SelectSection` 硬校验 0..2 不变，二级索引独立校验。
- 交互语义（P1）：选项变更**仅暂存** VM 内 `Dictionary<string,string>`（不落盘、不写 settings.cfg）；SaveCommand 跳过暂存值并 Toast「N 项游戏内设置暂未支持读写」——诚实提示，避免用户误以为已生效。P2 按 configKey 逐组接入 convar（`mouse_*`/`fps_max`/`cl_*` 已有模型字段可直连，其余需扩 `ApexSettingsConfig`）。
- 跨平台开关（PC 无法关闭）行按目录 note 渲染为锁定态（Opacity 0.55 + tooltip），不做交互。

## 六、三态规格（Trigger 表）

| 态 | 行 | 控件盒 | 文字 | 红电压 |
|---|---|---|---|---|
| hover | `Background=Apex.BgRaised`（行内 5% 白用 `#0DFFFFFF`） | 盒提亮 `Apex.BgRaised`、描边 `#59FFFFFF` | 标签→TextStrong | 可选 AccentHover |
| 选中/激活 | Tab：BgRaised 底 + AccentHover 字 + 2px TabUnderline | dd 选中项红字+红短条；toggle ON=红渐变 | AccentHover | **唯一大量红** |
| disabled | Opacity 0.55 + IsHitTestVisible=False | 盒沉 `Apex.BgSunken` | TextDisabled | 无红 |

红色纪律（spec §5.9）原样执行：红仅允许出现在 ①激活 Tab ②分组左饰条 ③toggle ON ④keybind 监听态 ⑤主按钮 ⑥下拉选中项 ⑦红章。

## 七、氛围层（ApexPage 根 Grid）

```
Row0-3 根 Grid Background = Apex.AtmoBaseBrush（径向 vignette）
├─ Border(IsHitTestVisible=False) Background=Apex.AtmoRedBrush        ← 右上红呼吸角
├─ Border(IsHitTestVisible=False) Background=Apex.AtmoSweepBrush      ← 115° 斜光带
└─ Border(IsHitTestVisible=False) Background=Apex.ScanLinesBrush      ← DrawingBrush 3px 横纹 tile
```

- 噪点（feTurbulence）**v1 省略**：WPF 无原生等价，像素着色器/预渲染 PNG 收益低；扫描线+vignette+红角已传达氛围（取舍记录）。
- 氛围层 `IsHitTestVisible=False` + 内容区正常参与命中——与 OverlayWindow 鼠标穿透思路一致。
- DrawingBrush 定义：`Viewbox=0,0,3,3 TileMode=Tile Viewport=0,0,3,3`，1px 半透明白线。

## 八、范围与分期

| 期 | 内容 | 改动文件 |
|---|---|---|
| **P0 底座** | ApexStyle.xaml 全 token+氛围、ApexClip.cs、3 字体+OFL 许可嵌入、目录 JSON 增 id 并嵌入 | 新：`Themes/ApexStyle.xaml`、`Helpers/ApexClip.cs`、`Assets/Fonts/*`、`Assets/ApexSettingsCatalog.json`、tools 脚本（id 生成） |
| **P1 换肤+数据驱动** | ApexPage 头部红章/Tab 平行四边形/三通道区换皮；分组2 二级 Tab + 目录驱动渲染 + resx 键；VM 子索引+暂存 | 改：`ApexPage.xaml(.cs)`、`ApexConfigViewModel.cs`、`Strings*.resx`×3；新：`Core/Models/ApexSettingsCatalog.cs`、`Application/{Interfaces,Services}/ApexSettingsCatalog*`、`DI/ServiceCollectionExtensions.cs`（注册） |
| **P2 深化** | convar 读写接入（扩 ApexSettingsConfig + ApexConfigService 白名单）、键位绑定编辑+listen 态、噪点层、样式提升复用评估（Cs2/PcOptimize） | 届时另列 |

每期完成同步：`docs/App/CHANGELOG.md`（双写 `.claude/docs` 与 `docs/`）、CLAUDE.md 文档索引与文件数口径（App 文件数会变）。

## 九、坑点与对策（探查结论 + 既有约定）

1. **冻结画刷契约**：Apex.* Brush 全部 Freeze；模板动画沿用 `ColorAnimation` 克隆实例技法（DesignTokens 头注释），渐变 brush 的 hover 用 Setter 静态换刷（不为渐变逐色动画）。
2. **SelectSection 联动三处同步**：新增二级 Tab 需同时改 VM 校验、派生样式、内容区 DataTrigger——一级 0..2 与二级 0..4 独立编号，勿混。
3. **级联与订阅保留**：Toast OnLoaded/OnUnloaded 订阅对（App/pitfalls §16）、`_isInitializing`/`_isLoadingOptionsFromString` 双 guard、父子开关 Click 挂接与 x:Name ElementName 引用，重构分组2 时原样迁移。
4. **resx 三文件对齐**：新增 ~170 键 ×3 文件；缺键回退键名不报错，靠实现后一次性 diff 校验三文件键集合。
5. **列宽约定**：页头注释的行排版规格（开关 `*/Auto`、下拉 160、滑杆 `*/160/64`）继续约束三通道区；数据驱动区用 §4 新规格并在页头注释补充说明。
6. **pack URI 字体**：内部名逐字一致；若首帧闪烁可接受（回退链保底不崩）。
7. **零硬编码**：ApexStyle.xaml 内颜色一律 `Apex.*` token（对照 ControlStyles ~10 处硬编码的教训）。
8. **构建验证**：运行中的应用锁 bin 输出，`dotnet build` 用 `-o` 独立目录验证。
9. **文档双写**：本方案与后续 CHANGELOG 均需 `.claude/docs` 与 `docs/` 逐字节双写。

## 十、验收标准

1. **视觉对照**：ApexPage 与 mockup 四张基线截图（游戏/控制器/视频/键位展开）逐项核对——4 个关键 hex 采样（BgPanel/Accent/TextPrimary/BgRaised）、三档切角形状、平行四边形 Tab、红章、分组头红饰条、五类控件渲染、滑条填充比例。
2. **主题隔离**：MainWindow/Crosshair/Cs2/PcOptimize 四页截图与迁移前逐像素无差（全局霓虹绿零变化）。
3. **功能回归**：三通道 Save/Reset、预设应用（稳定令牌）、备份历史（列表/恢复/删除/退订）、启动项三方联动全部通过；Toast 单次弹出。
4. **数据驱动**：5 个二级 Tab × 20 分组 × 156 项全渲染；语言切换 zh↔en 名称即时刷新（LocalizedTextConverter）；缺键不出现键名裸串。
5. **构建**：`dotnet build -o <独立目录>` 零错误；新字体三枚 pack URI 可解析（启动后渲染无回退方块）。


---

## 附：全局升级实施记录（2026-12-02，超出原范围的变更）

用户在 P1 验收后要求「全局替换为这个画风」，实施内容：

1. **DesignTokens.xaml 值换血**（键名不动，隐式样式 BasedOn 链零改动继承）：背景/边框/文字/Accent/SecondaryAccent/Grid 全部映射 Apex 色板；RadiusSm/Md/Lg→0（切角承担形状）；FontFamilyPrimary/Mono 换嵌入字体 + 新增 FontFamilyDisplay(Teko)。
2. **ControlStyles.xaml 结构迁移**：硬编码色字面量清零（逐处定向）；CardBorder/DialogBase 双切 14，TextBox/ToolTip/ComboBox 弹层/ContextMenu 切 6，SecondaryButton 切 8，芯片/开关切 4-6，TabNavItem 切 6；PrimaryButton 平行四边形 skew±12°；ComboBox 弹层边框/展开态改灰电压；ToggleSwitch ON=红轨白滑块。
3. **MainWindow**：Window 背景 BackgroundBrush 自动变 #171519；ApexPage 氛围层为页内实现（主窗口壳层氛围未加，留待后续）。
4. **ApexStyle.xaml 保留**：作为 ApexPage 附加层（平行四边形双语 Tab/二级 Tab/目录数据模板/页内氛围层），其 token 与全局同值不冲突。
5. **原「主题隔离」验收条目作废**：全局换肤后其余页面即为新画风（这正是需求）；新增回归面 = 五页功能回归 + 三 resx 键集合对齐 + 冻结画刷契约下的动画验证。

实施验证：构建 0 错误；目录解析单测（5/20/156）；二级 Tab 切换/越界/键位解析/滑条口径/暂存标记控制台单测全绿；CrosshairPage 与 ApexPage 截图核对（炭黑三层+红电压+平行四边形 Tab+红章+目录红饰条分组头）。
