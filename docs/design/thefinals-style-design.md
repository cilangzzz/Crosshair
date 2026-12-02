# THE FINALS 设置页风格设计方案（WPF 落地）

> 状态：设计稿（2026-12-02，待实施）。视觉事实基线来自研究结论：官方 Content Creator kit（Google Drive 公开）色板/排版表、reachthefinals.com 首页内联 CSS 主题块、官方帮助中心/补丁说明与 Steam 官方截图（逐条置信度标注见 §11）；仓库复用基线为 Apex 皮肤三层模式——页级样式字典（`Themes/ApexStyle.xaml` 仅 ApexPage 合并）+ `Helpers/ApexClip.cs` 通用切角附加属性 + 嵌入目录 JSON 数据驱动渲染。
> 本方案回答一个问题：如何以「最大化还原 THE FINALS 真实 UI 语言」为前提，在 CrosshairPro（WPF / .NET 8）新建 FinalsPage，且与已实施的全局 Apex 画风共存。

## 概述

**现状探查结论**：

1. **全局主题已被 Apex 换血**（2026-12-02 实施记录）：`DesignTokens.xaml` 键名未动但值已映射 Apex 炭黑+红电压色板，Radius 全 0，字体指向嵌入 Teko/Rajdhani。原「页级字典不影响全局霓虹绿」的前提已过时——FinalsPage 合并 `FinalsStyle.xaml` 后，页内 StaticResource 优先命中本字典即可完整覆盖观感，无需（也不应）再动全局 token。
2. **THE FINALS 与 Apex 的形状语言根本不同**：Apex 是「45° 斜切 + 平行四边形 + 零圆角」；THE FINALS 官方规格是**近直角 + 2~4px 小圆角**（radius sm/md=2px、lg=4px，官网 CSS 一手数据），叠加 stencil 斜割线、斜切梯形面板与斜线括号两类「斜」母题。即：Finals 的基础面板用原生 `CornerRadius` 即可，切角只用于品牌母题件——与 Apex 的全量切角策略相反。
3. **官方字体 Saira 系是 OFL 开源**，google/fonts 提供全部静态字重 TTF，可像 Teko/Rajdhani 一样直接嵌入——比 Apex（字体未公开只能替代）还原度天然更高。
4. **THE FINALS 在仓库中零引用**（grep finals/embark 无命中）：GameProfile 条目、GamePageSelector 接线、DI 注册、resx 键、目录 JSON 全部从零补齐。
5. **反作弊边界比 Apex 更严**：EAC 之上叠加 Embark 未公开的 TFAV 层，官方封禁政策原文警告「任何与游戏交互的外部软件都可能触发反作弊违规」并把 overlays 列入建议关闭名单；但配置 ini 手改生态（sg.* 等）自 2023 年无封禁记录（见 §7、§10）。THE FINALS 无 Steam Cloud（Steam API 实测），设置纯本地——**本地备份是误改/重置后的唯一保险**，因此本方案把「整文件备份/恢复」提为 P1 真实功能（P1 期唯一落盘通道）。

**五条铁律**：

1. **页级字典自包含**：`Themes/FinalsStyle.xaml` 仅由 FinalsPage 的 `UserControl.Resources` 合并（沿用 ApexPage L23-29 先例），不合并 DesignTokens、零全局改动；Finals.* 前缀 token 全部收敛在该字典。
2. **Color+Brush 双轨 + 全 Freeze + 零硬编码**：Color 键供渐变 GradientStop 引用，Brush 全部 `po:Freeze="True"`；透明度一律画刷 ARGB Alpha 前缀表达（不给 Shape 设 Opacity，CLAUDE.md 坑点 4）；模板内禁止字面量颜色（ApexStyle 全文件仅 1 处例外的教训，Finals 做到 0 处）。
3. **还原优先，但只用可信事实**：色板/字体/形状以官方 kit 与官网 CSS 一手材料为准；研究标注低置信度的内容（金色精确值、噪点/glitch 质感等）在文档内显式标注，不进入 P0/P1 实现；目录数据为「研究汇编」而非实机爬取，置信度作为模型一等字段直达 UI（§6）。
4. **数据驱动渲染，预演不写盘；落盘只两条通道**：目录 JSON（`TheFinalsSettingsCatalog.json`）嵌入资源，选项变更仅 VM 暂存（Touched），Save 统计跳过数并 Toast——与 Apex P1 语义一致；P1 唯一真实落盘是**整文件字节级备份/恢复**（不改内容，零风险）；ini 白名单 patch 写入为 P2 且需实机验证键名（§7 三重门）。
5. **复用优先于新建**：ApexClip、目录管线（DTO 解析→VM 包装树→Type 切 DataTemplate）、防冻结 ComboBox 三件套、LocalizedTextConverter、Toast 订阅/退订范式全部直接照抄；只新建 Finals 观感必需的技法（§3）。

## 一、风格语言与 Token 映射

风格关键词：**近黑面板 + 高对比白字 + 品牌红点缀 + 金色事件强调 + 全大写窄体 + stencil 斜割线 + 虚拟电视竞技秀氛围**。

换算规则：css `rgba(r,g,b,a)` → ARGB（alpha 取整 hex）：0.15→`#26`、0.4→`#66`、0.75→`#BF`、0.7→`#B3`、0.2→`#33`。官方不透明度四档（20/40/70/100%，品牌色板印刷，未印 hex）映射 Alpha `#33/#66/#B3/#FF`，透明白一律取这四档之一，不引入第五档。

### 1.1 面板与中性色（官网 CSS 一手值，置信度 high）

| 语义 | WPF 资源键 | 值 | 用途 |
|---|---|---|---|
| 页面底色（暗档，派生） | `Finals.BgDeepColor/Brush` | `#141117` | 页根 vignette 最暗层；官方色板只给一个 #1D1A20，vignette 需要明度阶梯，**此值为派生**（#1D1A20 降档），非官方印刷值 |
| 表面/主面板 | `Finals.BgColor/Brush` | `#1D1A20` | 官方 NEUTRALS 近黑，主面板/行底 |
| 悬停面 | `Finals.BgHoverColor/Brush` | `#2A2A2C` | 官网 surfaceHover，行 hover/激活 Tab |
| 控件盒 | `Finals.BgControlColor/Brush` | `#242127` | 步进器/滑条槽/芯片底；官方未单列，派生（Bg 与 Hover 之间偏紫灰） |
| 下沉层 | `Finals.BgSunkenColor/Brush` | `#111014` | 预览面板底/展开层；派生 |
| 开关轨道 | `Finals.TrackColor/Brush` | `#4A4650` | 官网 switchTrack 一手值 |
| 中性白 | `Finals.NeutralColor/Brush` | `#F1F2F4` | 官方 NEUTRALS 白，选中 Tab 白底/Thumb |

### 1.2 品牌强调（置信度 high，除金色）

| 语义 | WPF 资源键 | 值 | 用途 |
|---|---|---|---|
| 品牌红 PRIMARY | `Finals.AccentColor/Brush` | `#D21F3C` | toggle ON 轨道（官网 switchTrackActive）/主按钮/品牌章 |
| 红 hover | `Finals.AccentHoverColor/Brush` | `#B01A33` | 官网 primaryHover；**注意与 Apex 相反：悬停变深不变亮** |
| 红深 | `Finals.AccentDeepColor/Brush` | `#A01830` | 渐变收尾；派生（Accent 与 Hover 之间） |
| 金（低置信度） | `Finals.GoldColor/Brush` | `#F7BB2B` | **置信度 low**：仅官网 build-picker 选中描边一处，非品牌色板印刷值；游戏内金钱/事件黄无官方 hex。仅用于状态带注意态 pill 与 CASHOUT/金额类装饰（金白名单见 §1.5），实现时可整键删除不影响主体 |

### 1.3 线刷与文字（Alpha 表达）

| 语义 | WPF 资源键 | 值 | 来源 |
|---|---|---|---|
| 面板描边 | `Finals.LineBrush` | `#26FFFFFF` | 官网 border rgba(255,255,255,0.15) |
| 描边 hover | `Finals.LineStrongBrush` | `#66FFFFFF` | 官网 borderHover 0.4 |
| 行分隔线 | `Finals.RowLineBrush` | `#14FFFFFF` | 派生（0.15 太重做行线，降档 0.08） |
| hover 洗色 | `Finals.HoverWashBrush` | `#0DFFFFFF` | 沿用 Apex 同值惯例 |
| 遮罩 | `Finals.OverlayBrush` | `#B3000000` | 官网 overlay rgba(0,0,0,0.7) |
| 文字主 | `Finals.TextPrimaryBrush` | `#FFFFFF` | 官网 text；行标签/数值 |
| 文字弱 | `Finals.TextSecondaryBrush` | `#BFFFFFFF` | 官网 textMuted 0.75；EN 副标/说明 |
| 文字禁用 | `Finals.TextDisabledBrush` | `#4A4650` | 派生（取 switchTrack 灰） |
| 选中 Tab 字 | `Finals.TextOnLightBrush` | `#111014` | 选中 Tab 白底黑字；派生（复用 BgSunken 值） |

### 1.4 渐变与氛围层画刷（全部 Freeze）

| WPF 资源键 | 定义 | 用途 |
|---|---|---|
| `Finals.ToggleOnBrush` | 水平 LinearGradient `#A01830→#D21F3C` | toggle ON 轨道 |
| `Finals.BtnRedBrush` | 垂直 `#99B01A33(60%)→#FFD21F3C(85%)→#00D21F3C` | 主按钮电压渐变（结构照抄 Apex.BtnRedBrush 换色） |
| `Finals.GroupHeadBrush` | 水平 `#14FFFFFF(0)→#05FFFFFF(0.7)→#00FFFFFF` | 分组头渐变底（沿用 Apex 同款） |
| `Finals.GlowBrush` | 径向 `Center=0.5,0.5`：`#26D21F3C(0)→#00D21F3C(0.7)` | PRIME TIME HUD Glow 官方确认（high）的 WPF 等价——纯径向渐变实现辉光，不用 BlurEffect（性能见 §3.8） |
| `Finals.AtmoBaseBrush` | 径向 `Center=0.5,0.15`：`#FF1D1A20(0)→#FF141117(0.55)→#FF0F0D12(1)` | 页根 vignette（暗档派生值） |
| `Finals.AtmoRedBrush` | 径向 `Center=1,0`：`#1AD21F3C(0)→#00D21F3C(0.68)` | 右上品牌红呼吸角（结构照抄 Apex.AtmoRedBrush 换色） |
| `Finals.AtmoSweepBrush` | 115° 线性：`#00FFFFFF(0.30)→#0DFFFFFF(0.46)→#00FFFFFF(0.62)` | 斜光带（沿用 Apex 同款） |

**氛围层省略项（取舍记录）**：扫描线 DrawingBrush、噪点、halftone、glitch、色差——扫描线是 Apex 的识别母题（Finals 复用会串味），噪点/halftone/glitch 在官方材料中**无可信证据**（唯一来源为已弃用的 AI 内容农场，见 §11）；PRIME TIME 官方确认的新质感是 Glow 与全息（hologram），用 §3.8 的渐变技法承载。氛围层三个 Border 一律 `IsHitTestVisible="False"` + `Grid.RowSpan` 全行（OverlayWindow 鼠标穿透同思路）。

### 1.5 尺寸 token（sys:Double）

`Finals.FsPageTitle=22` / `FsTab=14` / `FsGroup=15` / `FsLabel=13` / `FsEnSub=10` / `FsMono=11`；`Finals.RadiusSm=2` / `RadiusMd=2` / `RadiusLg=4`（官方 radius 一手值，以 CornerRadius 使用）；`Finals.CutPanel=16` / `CutSlot=10` / `CutChip=6`（**派生 · 待高清截图校准**——研究明示 THE FINALS 切角值待爬基线确定，三个值为先行占位，仅用于品牌母题件切角，见 §3；落定前与 §11.5 联动，以高清截图校准后回写）。

**红色纪律**：红仅允许出现在 ①toggle ON 轨道 ②主按钮 ③页头品牌章（FinalsStamp 保持红章） ④选中行左饰条 ⑤Glow/AtmoRed 氛围层。**金色纪律（统一白名单，全文唯一口径）**：金仅允许出现在 ①状态带注意态 pill ②CASHOUT/金额类装饰文本/徽标。其余 UI 全程中性白灰。

**FinalsStyle.xaml 头注释三条纪律**（对齐 ApexStyle L9-14 自检清单格式，逐条重定）：零硬编码颜色（一律 Finals.* token，对照 ApexStyle L770 唯一例外）；红/金双白名单（红五处如上；金两处按 §1.5 金色白名单：状态带注意态 pill + CASHOUT/金额类装饰）；画刷全部 Freeze。

## 二、字体方案

官方排版规范（kit 一手，置信度 high）：标题/副标题 = Saira **ExtraCondensed ExtraBold Italic**；正文 = Saira Condensed **Medium**；正文强调 = Condensed Bold；按钮 = **ExtraCondensed Italic（全大写）**；标题统一 uppercase、weight 700、letter-spacing 0.02em。

关键约束：google/fonts 的 static 目录**无斜体文件**，真斜体只在可变字体 `Saira-Italic[wdth,wght].ttf` 中，而 WPF 对可变字体轴支持有限（只能取默认实例，无法指定轴值，置信度 high）。因此采用「正体嵌入 + LayoutTransform 斜切模拟 Italic」路线：

| 层 | 字体 | 许可 | 打包文件 |
|---|---|---|---|
| 标题 display | Saira Extra Condensed | OFL（Omnibus-Type） | `Assets/Fonts/SairaExtraCondensed-ExtraBold.ttf` |
| 正文/控件 UI | Saira Condensed | OFL | `Assets/Fonts/SairaCondensed-Medium.ttf`、`SairaCondensed-Bold.ttf` |
| 数字/mono | Share Tech Mono（仓库已有） | OFL | 复用现有 `ShareTechMono-Regular.ttf` |
| 中文 | 不嵌入，系统雅黑 | — | `Microsoft YaHei UI` 回退 |

- csproj **无需改动**：`<Resource Include="Assets\**\*.*"/>` 通配已覆盖新增 ttf；同目录放 `OFL-saira.txt`（google/fonts 仓库 ofl/sairacondensed、ofl/sairaextracondensed 的 OFL.txt 副本，OFL 分发要求）。注意**以实际可下载字重文件为准回写本表**（Apex 文档写 SemiBold 实嵌 Regular 的先例教训）。
- 游戏原生中文为 Noto Sans SC（kit 分发，置信度 high）——本项目按仓库规则走系统雅黑不嵌字，此处仅记录对照。
- `Saira`（正文回退族）不嵌入——雅黑已兜底中文，拉丁回退走系统 sans。

```xml
<FontFamily x:Key="Finals.FontDisplay">pack://application:,,,/CrosshairPro;component/Assets/Fonts/#Saira Extra Condensed, Microsoft YaHei UI</FontFamily>
<FontFamily x:Key="Finals.FontUi">pack://application:,,,/CrosshairPro;component/Assets/Fonts/#Saira Condensed, Microsoft YaHei UI</FontFamily>
<FontFamily x:Key="Finals.FontMono">pack://application:,,,/CrosshairPro;component/Assets/Fonts/#Share Tech Mono, Cascadia Code, Consolas</FontFamily>
```

- `#` 后名称须与字体内部名逐字一致；同族多字重 TTF（SairaCondensed Medium/Bold）以同一家族名嵌入后 WPF 按 FontWeight 自动选 face，嵌入后必须实际渲染核对。
- **斜体模拟**：仅页头标题与分组头使用 `LayoutTransform SkewTransform AngleX=-10` 叠加 `FontStyle=Normal` 的 ExtraBold 模拟 Italic 观感。性能取舍：LayoutTransform 触发重测布局，但只作用于页内 3~5 个静态头部元素（不进 ItemsControl 行模板），开销可忽略；行内一律正体。
- **不采用**可变字体 `Saira-Italic` 默认实例方案：默认实例轴值不可控（大概率是 Regular 斜体而非 ExtraBold Italic），且跨版本渲染行为不确定，降级方案仅在斜切观感验收不过时启用（P2 再评估）。
- **letter-spacing 0.02em 在 WPF 无原生等价，放弃**（取舍记录，观感差异可忽略）；控件英文大写由 resx 值直接大写保证，不依赖 XAML 转换。

## 三、形状技法（clip-path 的 WPF 等价实现）

### 3.1 近直角小圆角（基础面板，替代 Apex 全量切角）

官方 radius sm/md=2、lg=4。实现：普通 `Border CornerRadius={StaticResource Finals.RadiusMd}`——**原生支持，无需 clip**。这是与 Apex 路线的最大结构差异：Finals 的 CardBorder/控件盒/行底全部走 CornerRadius，ApexClip 只服务品牌母题件（下述 3.3/3.4）。同一元素**只用一种**形状手法（CornerRadius 或切角二选一，避免视觉噪音）。

### 3.2 复用 ApexClip（参数差异写明）

ApexClip 契约（`Helpers/ApexClip.cs`）：`CornerCut`（右下 45° 单切）与 `TopLeftCut`（左上+右下对角双切，0=不切）；挂 SizeChanged 重建几何、clamp 到 min(w,h)、`PathGeometry.Freeze()`；切角同时裁掉边框与子内容，**1px 亮边用「外层线色容器 + 内层 Margin=1 同切角」双层结构**。Finals 直接复用，不改语义，参数差异：

| 场景 | Apex 参数 | Finals 参数 |
|---|---|---|
| 页头品牌章 | `CornerCut=CutBtn(8)` | `CornerCut={Finals.CutChip(6)}` + 红 `Finals.AccentBrush` 底 |
| 预览面板外框 | `TopLeftCut=CutPanel(14)` | `CornerCut={Finals.CutPanel(16)}`（仅右下斜切，还原 HUD 梯形面板「左下/右下斜边」母题） |
| 事件徽标（CASHOUT 类金块） | 无 | `CornerCut={Finals.CutSlot(10)}` + 金底黑字 |

（上表三个 Cut* 值均为派生占位，待高清截图校准，见 §1.5 / §11.5。）

### 3.3 新技法 A：四角独立切角（扩展 ApexClip）

HUD 截图（置信度 medium）显示面板存在**左下斜切**与**左右双向斜切**的组合，ApexClip 现有两属性覆盖不了。实现路径：给 `ApexClip` 追加三个附加属性 `CutLeftTop` / `CutTopRight` / `CutBottomLeft`（double，默认 0），`Apply()` 改为按四角值拼 poly 点序列（跳过值为 0 的角），`CornerCut` 语义不变（=右下），向后兼容 Apex 现有用法零改动。几何重建仍只在 SizeChanged 触发、Freeze 后赋 `Clip`，性能与现版持平（冻结 PathGeometry 复用，无逐帧开销）。命名保持 ApexClip（通用实现，不新建 FinalsClip 平行类，避免两套 plumbing；XAML 中可用 `xmlns:finals` 前缀指向同一 CLR 类型，页面命名统一）。

### 3.4 新技法 B：stencil 斜割线（字标镂空母题）

官方字标与 UI 的标志性左下向斜割线（置信度 high）。UI 层实现为**分隔与装饰线**（不做真正的文字镂空）：`Path` + 冻结 `StreamGeometry`（如 `M 0,H L W-cut,0` 斜线段），`Stroke=Finals.LineBrush StrokeThickness=2`；或分组头内用 `Rectangle Width="2" RenderTransform SkewTransform AngleX=-20`。用在页头标题下方与分组头右端。性能：单 Path 矢量，可忽略。**不做**文字级 stencil 镂空（需 Perforator 级 clip 组合，收益低）；官方 Logo PNG 属商标资产，嵌入需授权评估，v1 不嵌（P2 可作为可选资源评估）。

### 3.5 新技法 C：斜线括号槽位（准星预览框 / 徽标框）

HUD 中物品被倾斜斜线括号包围（置信度 medium）。实现：`ControlTemplate` 内左右两枚 `Path`，几何 `M 4,0 L 0,0 L 0,H L 4,H`（左）与镜像（右），`Stroke=Finals.LineStrongBrush`，冻结 StreamGeometry，随宿主 SizeChanged 重算 H（放 ApexClip 同款钩子里，或固定高度场景直接写死几何）。用于右侧预览面板四角与页头徽标框。性能：4 枚 Path，可忽略。

### 3.6 新技法 D：左右箭头步进器 FinalsStepper（还原核心控件）

游戏内选项/开关用 `< >` 步进器而非下拉（截图 medium）。实现：`ControlTemplate`（TargetType 保持 ComboBox 类型，复用目录 Dropdown 管线与 SelectedItem 绑定）：左/右 `RepeatButton`（Content 用 Path 箭头三角，命中区 28×28）+ 中间值文本。点按循环 `SelectedIndex±1`（经 Trigger/交互写在 code-behind 或 VM 命令，模板内无逻辑）。**防冻结三件套说明**（App/pitfalls §7）：ToggleButton `ClickMode=Press` + `Focusable=False`、Popup `AllowsTransparency=True` + `Focusable=False`——还原路线下拉弹层根本不展开，直接隐藏 Popup 只留步进；无弹层即无防冻结风险，但三件套结构仍照抄保留（将来若开放弹层不踩坑）。

### 3.7 新技法 E：数值印在填充块上的滑条

游戏内滑条数值直接印在填充色块上（截图 medium）。实现：CustomSlider 模板改造——`DecreaseRepeatButton Background=Finals.AccentTrackFillBrush`（建议白 `#B3FFFFFF` 或红，按截图灰白填充），`Thumb` 改为 48×18 实色矩形（`Finals.NeutralBrush`）内嵌 `TextBlock`，Text 经 `{TemplateBinding Value}` + 数值格式化转换器（取整/百分比，VM 侧 SliderText 逻辑下沉到转换器）输出。取舍：Thumb 内文字不随值翻转（Thumb 水平平移时文字跟随，正是官方观感）；Track 的 Decrease/Increase RepeatButton 机制按 Value 分配宽度，比例填充免费。性能与现 CustomSlider 持平。

### 3.8 PRIME TIME Glow / 全息（官方确认项的 WPF 等价）

官方 S12 引入 HUD Glow 与可交互物全息（补丁说明原文，置信度 high）。WPF 手段与取舍：
- **Glow**：一律用 `RadialGradientBrush` 层（`Finals.GlowBrush`，叠在激活 Tab 下划线/预览面板边框外圈），开销与普通渐变相同。**禁用** `DropShadowEffect`/`BlurEffect` 大面积使用——位图效果走软件渲染，整页行列表套用会卡（Apex 迁移文档已验证只允许面板/主按钮两处小范围），Finals 进一步收紧为**纯渐变零 Effect**。
- **全息**：半透明斜向渐变叠层（`Finals.AtmoSweepBrush` 复用）+ 4px 斜纹 `DrawingBrush` tile（Viewbox/Viewport=0,0,4,4，1px `#0DFFFFFF` 斜线，冻结）——仅预览面板一处使用，tile 绘制开销可忽略。

## 四、组件迁移映射

| 游戏/官网组件 | WPF 现状 | FinalsStyle.xaml 内实现 | 要点 |
|---|---|---|---|
| 设置页框架（Logo+横向 Tab+左列表+右预览+底部提示） | ApexPage 4 行 Grid | `FinalsPage` 根 Grid：AtmoBase + 2 氛围 Border + 页头 + **状态带** + 通道 Tab + 内容 + 页脚提示 | 布局还原为**左右分栏**（左 `7*` 行列表 / 右 `3*` 预览），与 ApexPage 单列纵向结构不同；状态带为常驻行（§5.1，graft 自提案C，三位评审一致认可） |
| 常驻状态带 | 无 | `FinalsStatusBar`：三段 pill——运行检测 / 配置文件可达 / 上次备份；正常=TextPrimary 白、注意=Gold（低置信标注，金白名单见 §1.5）、危险=Accent 红 | 持续可见不随 Tab 切换消失；文案标注匹配口径（「按候选进程名 Discovery 匹配」，medium 单源）；氛围层不进状态带 |
| 横向分类 Tab（7~8 项） | ApexSectionTabBase 平行四边形 | `FinalsTabItem`：**ItemsControl 动态呈现**（Button + IsSelected 绑定，§5.2）；未选中=透明底白字+1px LineBrush，选中=白底黑字+`Finals.CutSlot` 右下切角 | 不用红下划线（Apex 母题）；不用 Apex 固定 N 个派生样式硬编码，消解「VM 校验+派生样式+内容区 DataTrigger 三处同步」结构债（graft 自提案B，三位评审认可） |
| 设置行（分类小标题分组） | ApexFormRow | `FinalsRow`（MinHeight 42、底边 RowLineBrush、hover=BgHover+LineStrong 描边、选中=白 1px 描边）+ `FinalsGroupHead`（Finals.FontDisplay 斜切模拟斜体 + GroupHeadBrush 渐变底 + stencil 斜割线装饰） | 分组头**无红色左饰条**（Apex 母题），改 stencil 斜线 |
| 选项步进器 | CustomComboBox | `FinalsStepper`（§3.6，ComboBox 类型无弹层） | 目录 Dropdown 类型统一渲染为步进器 |
| 滑条（数值印填充块） | CustomSlider | `FinalsSlider`（§3.7） | 右侧不再放独立数值列 |
| 开关 | ToggleSwitch | `FinalsToggle`：40×18、`RadiusSm` 圆角、轨道 `Finals.TrackBrush`、ON=`Finals.ToggleOnBrush` 红轨白 Thumb | **保持 CheckBox 类型**（兼容 Click 级联与 ElementName 引用，Apex 先例）；官网 switch 语义一手值 |
| 主按钮 | PrimaryButton（skew 平行四边形） | `FinalsBtnPrimary`：`RadiusMd` 圆角 + `Finals.BtnRedBrush` + **无 skew**（官方按钮非平行四边形） | 全大写、FontDisplay |
| 次级按钮 | SecondaryButton | `FinalsBtnGhost`：透明底 + 1px LineBrush + RadiusMd，hover=BgHover+LineStrong | — |
| 键位芯片 | ApexKeyChip | `FinalsKeyChip`：`RadiusSm` 圆角灰盒（TrackBrush 底白字）+ mono 字体 | 无切角（中性件） |
| 预览面板 | 无（游戏原生有准星预览区） | 右栏：BgSunken 底 + 斜线括号框（§3.5）+ 复用 `CrosshairPreview` 控件 | 游戏内准星自定义项与 CrosshairPro 配置几乎一一对应（置信度 high），预览面板是本页天然卖点 |
| 页头章 | Apex 红章 "S31" | `FinalsStamp`：红块（红白名单内，保持红章） `CornerCut=CutChip` + 文本绑定 `FinalsConfigViewModel.SeasonStamp`——**由目录 meta.gameBuild 派生**（如 "S12"，与 CatalogSummary 同源，graft 自提案B），目录更新章文本自动演进，硬编码 "S31" 教训不再重蹈 | 全大写 FontDisplay |
| 底部按键提示 | 无 | 页脚行：`ESC 返回 · R 恢复默认` 风格提示（TextSecondary + mono） | 截图 medium，纯装饰性提示文案 |

样式归属：全部进 `Themes/FinalsStyle.xaml`（自包含，不合并 DesignTokens；Finals 所需 Metric 全部自带 Finals.* 键）。**省掉整组「既有键位换肤」**：FinalsPage 不保留 Apex 式三通道手写区（见 §5），不重定义 SectionHeader/CustomTextBox 等 12 个全局键，字典体量预计约为 ApexStyle 一半。

## 五、页面信息架构

### 5.1 通道拆分（与 ApexPage 三通道的关系）

| 通道 Tab | 索引 | 配置通道 | 内容 | 期 |
|---|---|---|---|---|
| 游戏内设置 | 0 | 目录预演（无磁盘通道） | 横向分类 Tab + 左行列表 + 右预览，目录数据驱动 | P1 |
| 本地配置文件 | 1 | GameUserSettings.ini | **P1：整文件字节级备份/恢复/历史/状态（真实可用）→ P2：白名单 patch 写入（三重门）** | P1+P2 |

**省略启动项通道（决策记录）**：Apex 有成熟的 launch_options.txt 自有文件通道；THE FINALS 官方明确建议不加任何启动选项，唯一被官方文本承认的参数是 -dx11，社区建议互相矛盾且多数无效（置信度 high/medium）。建通道价值为负——不做，仅在本页配置说明文案中提示「官方建议不使用启动参数」。评审中被提的「启动项说明卡通道」（提案B）同样弃用，理由同此。

通道 1 从「全部推 P2」调整为「P1 备份/恢复先行」：路径 `%LOCALAPPDATA%\Discovery\Saved\Config\WindowsClient\GameUserSettings.ini` 为多源 high，整文件复制不改内容零风险、立即可用，且 THE FINALS 无 Steam Cloud、社区有「设置每次启动被重置」bug 记录（medium 单源）——备份是唯一保险（graft 自提案C，三位评审认可）。

### 5.2 通道 0 内部分类（对齐游戏内设置 Tab）

游戏内设置大类横向 Tab（还原对象）：

| 索引 | 游戏 Tab | 依据 | 目录分组草案 |
|---|---|---|---|
| 0 | GAMEPLAY | 官方 FAQ（Settings > Gameplay > Network/Interface，high）+ 截图（medium） | 网络与匹配（区域/Crossplay）、界面（S11 新增 Interface/Reticle Size，high） |
| 1 | CONTROLLER | 官方 FAQ（Controller Bindings，high） | 灵敏度/死区/辅助瞄准/按键 |
| 2 | MOUSE AND KEYBOARD | 官方 FAQ（Key Bindings，high） | 灵敏度/按键绑定（键位全集无数据，v1 空组占位+提示行） |
| 3 | ACCESSIBILITY | 官方 FAQ（high） | 色盲三模式/字幕/准星自定义组（Width/Outline/RGB/Dot/Opacity，high） |
| 4 | AUDIO | 截图（medium）+ S11 指南 | 主/音乐/音效/语音音量 + 空间音频 |
| 5 | VIDEO | 官方 FAQ + 画质清单（high 存在性） | 窗口/分辨率/VSync/帧上限/Reflex/AA/超分/FG/RTX GI/各质量组/API |
| 6 | SOCIAL | 官方 FAQ（Settings > Social > Privacy，high；2024 截图无此 Tab，**两源冲突见 §11**） | 隐私/直播套件（Streamer/Anonymous/Conceal/Matchmaking Delay/Show As Offline，high） |
| 7 | EXTRAS | 单截图视觉转录（**低置信度，需交叉验证**） | 暂缓，目录留空组 |

**分类 Tab 用 ItemsControl 动态呈现（graft 自提案B，三位评审认可）**：模板内 Button + `IsSelected` 绑定 `SelectedTabIndex` 参数化索引，替代 Apex「派生样式 ×N 硬编码 + 三处同步」——THE FINALS 8 个分类 Tab 且 PRIME TIME 可能增删（HUD 独立 Tab 仅文字推断），动态数量收益明显。选中态 Setter 在单一样式内用 DataTrigger/视觉状态表达。PRIME TIME 是否新增独立 HUD Tab：仅帮助中心文字间接推断（低置信度），HUD 缩放项先归入 GAMEPLAY>Interface，落定后只改目录 JSON 与 ItemsControl 数据源，零结构改动。

### 5.3 页内结构树

```
FinalsPage（6 行 Grid：Row0 页头 / Row1 状态带 / Row2 通道 Tab / Row3+Row4 通道内容 / Row5 页脚提示）
├─ Row0 页头（FinalsStamp + zh 标题 + EN 大写副标 + CatalogSummary + CONFIG KEYS 开关）
├─ Row1 状态带 FinalsStatusBar（常驻，graft 自提案C）
├─ Row2 通道 Tab ×2（始终可见，不随通道切换隐藏）
├─ Row3 通道 0：Grid 两列（Visibility 由 DataTrigger SelectedChannelIndex==0 控制，apex-settings-tabs-design §2.2 先例）
│    ├─ [左 7*] SmoothScrollViewer
│    │    ├─ 横向分类 Tab 条（ItemsControl + FinalsTabItem ×8 动态）
│    │    └─ ItemsControl ItemsSource={Binding CurrentTab.Groups}
│    │         ItemTemplate=FinalsGroupTpl（组头 + FinalsOptionRowTpl 行）
│    └─ [右 3*] 预览面板（斜线括号框 + CrosshairPreview + 说明文案，随准星组行联动）
├─ Row4 通道 1：备份/恢复 UI（Visibility 由 DataTrigger SelectedChannelIndex==1 控制；状态卡 + 备份历史列表 + 只读原始视图，§7）
└─ Row5 页脚提示（ESC/R 键提示行，TextSecondary + mono）
```

通道内容区（Row3/Row4）按通道 Visibility 切换——Visibility DataTrigger 作用于**通道内容行**而非通道 Tab 条本身（Tab 条常驻，与 apex-settings-tabs-design §2.2 先例一致）；保留滚动位置与输入中间态；分类 Tab 切换走 `SelectedTabIndex` 驱动 `CurrentTab` 整树重渲染（ApexConfigViewModel L587-592 联动模式照抄）。

## 六、数据驱动渲染（复用 catalog 模式）

**结论：完整复用 Apex 目录管线**，四处更名 + 两处模型增强（Dropdown 渲染为步进器的表现层决策 + 置信度一等字段）：

### 6.1 模型（Core，新文件 `Models/TheFinalsSettingsCatalog.cs`）

```csharp
public enum FinalsOptionType { Dropdown, Slider, Toggle, Keybind, Button }  // 与 Apex 五型同构
public enum FinalsSourceConfidence { High, Medium, Low }                     // graft 自提案C：研究汇编性质一等化
public class FinalsOptionDef { string Id; string NameResKey; string NameEn; FinalsOptionType Type;
                               string[] Values; string Default; double? Min, Max, Step;
                               string ConfigKey; string Note; FinalsSourceConfidence Confidence; }
public class FinalsGroupDef  { string Id; string NameResKey; string NameEn; IReadOnlyList<FinalsOptionDef> Options; }
public class FinalsTabDef    { string Id; string NameResKey; string NameEn; IReadOnlyList<FinalsGroupDef> Groups; }
public sealed class TheFinalsSettingsCatalog { IReadOnlyList<FinalsTabDef> Tabs; string GameBuild; }
```

- Id 层级化 slug：`tab.group.opt`（构成 resx 键 `Finals.Set.{Id}.Name`）。
- **Dropdown 渲染为步进器是表现层决策**：模型层保留 Dropdown 类型与 Values 数组（官方选项多为枚举刻度），模板层映射，不新增第六类型——管线零分叉。Keybind 类型保留（对齐 Apex 五型），但 THE FINALS 键位重映射全集无爬取数据，mouse_keyboard/extras 相应组在目录中为空组占位并渲染「待实机导出后补录」提示行。
- `defaultValue` JSON 侧用 `JsonElement?` 承接（字符串/数字并存，CLAUDE.md 坑点 11 先例）。
- **Confidence 渲染规则（graft 自提案C，三位评审认可）**：High 不显示标注；Medium 行尾显示来源缩写小字（TextSecondary）；Low 行尾显示「待实机验证」小字（TextDisabled）——把「目录是研究汇编而非实机爬取」直达 UI，防止后续实施者把目录 JSON 当实机事实引用。

### 6.2 目录 JSON 内容基线（诚实口径）

嵌入文件 `Catalog/TheFinalsSettingsCatalog.json`，`LogicalName="CrosshairPro.Catalog.TheFinalsSettingsCatalog.json"`（csproj 显式 EmbeddedResource，**必须改 csproj**，不像 Assets 通配）。`meta.gameBuild` 记爬取口径（如 `"PRIME TIME (S12) · 桌面研究汇编 v0，未实机校验"`），并派生 SeasonStamp 与 CatalogSummary。内容来源分级：

- **存在性可信（可先入目录）**：VIDEO 画质全集（窗口模式/分辨率/VSync/FPS 上限/NVIDIA Reflex/Motion Blur/Lens Distortion/AA/Resolution Scaling Method(DLSS/FSR/TAAU)/Frame Generation/RTX GI/GI Resolution/Reflection/View Distance/Shadow/Post-Processing/Texture/Effects/Foliage/Graphics API，置信度 high）、准星组 10 项（Width/Outline Width/RGB×2 组/Center Dot 开关+半径/Opacity/Reticle Size，high）、音频组（Master/Music/Effects/Voice Chat + Spatial Audio，medium）、Social 隐私 5 项（high）、色盲三模式（high）、Crossplay/Region（high/medium）。
- **待实机补齐**：每项的 ini 键名（configKey）当前**留空**——GameUserSettings.ini 的准星/界面键清单是未决问题（§11）；范围值（FOV 45–100 为 1.6.0 前数据，medium）以 Confidence=Low 标注待验证。
- 预估规模：8 Tab / ~18 组 / **~70 项**（Apex 为 5/20/156；THE FINALS 游戏菜单内置度高，第三方目录刻意做小做准）。

### 6.3 解析服务（Application，`Interfaces/IFinalsSettingsCatalog.cs` + `Services/FinalsSettingsCatalogService.cs`）

照抄 ApexSettingsCatalogService 全部语义：构造收 json 字符串、解析异常整体降级空目录（LastError 记诊断不抛）、type 归一（未知→Dropdown）、range 正则解析（%→Percent、离散→step=1）、confidence 字段解析（缺省按 Medium 保守处理）、NameResKey 在解析端拼接 `Finals.Set.Tab.{Id}` / `Finals.Set.Group.{Id}` / `Finals.Set.{Id}.Name`。DI：`AddSingleton<IFinalsSettingsCatalog>(_ => new FinalsSettingsCatalogService(ReadEmbeddedCatalogJson("CrosshairPro.Catalog.TheFinalsSettingsCatalog.json")))`（App.xaml.cs ReadEmbeddedText 泛化复用）。

### 6.4 渲染 VM（App，`ViewModels/FinalsConfigViewModel.cs` + `ViewModels/FinalsSettingsMenuVm.cs`）

照抄 ApexSettingsMenuVm 包装树：FinalsTabVm/FinalsGroupVm 纯包装（NameEnUpper 大写化）、FinalsOptionVm 为 ObservableObject（Touched 暂存标记、SliderText 百分比取整、ResetTouched）；FinalsConfigViewModel 注入 `IFinalsSettingsCatalog`，`SubTabs` + `CurrentTab` 联动、`CatalogSummary`（形如 "PRIME TIME · 8 TABS · 70 OPTIONS"）与 `SeasonStamp` 同源自 meta.gameBuild 派生、平铺列表用于 Save/Reset 统计。P1 语义=预演暂存：Save 统计 Touched 并 Toast「游戏内设置暂未支持读写」，不落盘。**省掉 OptionMappings 对应物**（Apex 的 ApexOptionMappings.json + ApplyLiveValues 回填依赖游戏真实 convar/ini 键值语义，THE FINALS 键值清单未实机导出，无法映射——诚实省略，P2 再评估）。

## 七、服务与数据集成（通道与可行性，诚实口径）

### 7.1 通道决策表

| 通道 | 可行性判断 | 方案与分期 |
|---|---|---|
| 启动项 | **负价值**：官方建议不加参数；-dx11 是唯一官方承认项（2.7.0 补丁原文），社区建议冲突且多数无效 | 不建通道；页面文案提示官方立场。降级方案：若未来需要，仿 launch_options.txt 自有文件通道 |
| GameUserSettings.ini 整文件备份/恢复 | **P1 真实实现**：路径多源一致（high）、无 Steam Cloud（high）、字节级复制不改内容零风险；正是「设置启动重置」bug（medium 单源）的唯一保险 | `IFinalsConfigService`（Application）：`GetStatusAsync()`（Exists/Readable/Length/LastWriteTimeUtc/Path/Error）、`ReadRawAsync()`（只读全文供 FinalsRawView）、`CreateBackupAsync()` → `%APPDATA%/CrosshairPro/finals-backups/GameUserSettings/{yyyy-MM-dd_HH-mm-ss}_GameUserSettings.ini`（时间戳前缀约定沿用 Application/pitfalls §8）、`RestoreFromBackupAsync()`（**恢复前自动把当前文件再备份一份**，防恢复即丢失）、`ListBackupsAsync()`/`DeleteBackupAsync()`；`SemaphoreSlim _fileLock` 覆盖全部读写与备份枚举（ApexConfigService 坑点 15：锁覆盖面必须完整） |
| GameUserSettings.ini 白名单 patch 写 | **有条件可行（P2，三重门）**：社区手改 sg.* 与 `bEnableMouseSmoothing/bViewAccelerationEnabled` 自 2023 年无封禁记录（medium，负面证据综合）；TFAV 口径比 Apex 强硬（high） | 白名单：仅 `sg.*` 画质组 + 两个鼠标隐藏项 + ResolutionScalingMethod（单一来源，low，先只读观察）；**patch 逐键替换而非整体覆盖**（Apex 坑点 1 教训）；校验值域，未知键不新增不删除；float 一律 InvariantCulture（Apex 坑点 5）；**编码为待验证假设**——仓库硬约束为 UTF-8 无 BOM（CLAUDE.md 坑点 9 / CS2 pitfalls §11），但该约束针对 CS2/Apex 已验证的配置文件；UE ini 的实际编码（UTF-16/ANSI/UTF-8）无一手证据，**P2 写入门须先实机检测原文件 BOM/编码再定写入口径**，拿到证据前不写死「原样保持」或「转 UTF-8」任何一种实现（见 §11 未决问题 13） |
| 准星文件级预设备份 | **未知**：准星设置是否落 GameUserSettings.ini 及键名均未决（§11） | P2 调研项；若键名存在则做「准心配置 ↔ ini 键」备份/恢复（对标 Apex settings.cfg 通道价值）；若不存在则 Finals 页保持纯预演 |
| 通用策略通道（GameConfigService） | **零风险占位（P1 注册，graft 自提案B，两位评审认可）**：ApplyConfigAsync 本就是 TODO 空实现 | `InitializeStrategies()` 加 `"builtin-thefinals"` 策略（Sections 留空 / SupportsLaunchOptions=false），只写 `%APPDATA%/CrosshairPro/gameconfigs/builtin-thefinals.json`（GameConfigService.GetConfigFilePath 按 `{gameId}.json` 命名，gameId=builtin-thefinals）不碰游戏文件；P2 ini 通道不可行时 Finals 页退回 CS2 式「仅本地 JSON」形态，页面结构不受影响 |
| 反作弊合规边界 | EAC + TFAV（high）：官方封禁清单点名虚拟机/NVIDIA Profile Inspector/AutoHotkey/Auto Clicker/Cheat Engine，红线原文「与游戏交互的外部软件可能触发反作弊违规」并建议关闭 overlays | 只写用户配置文件（不碰游戏文件/内存/进程）≈ Apex videoconfig.txt 生态；**上架前以小号实测覆盖层共存**（官方无检测实锤但口径强硬，研究原文建议）；任何注入/内存/游戏安装文件修改路线**永久排除** |

### 7.2 P2 写入三重门时序（graft 自提案C，两位评审认可）

```
用户触发写入（预设应用/白名单 patch）→
门1 运行检测（「宁可多拦不放」）：
     候选进程名列表（当前仅 "Discovery"，medium 单源）
     + 次级信号：GameUserSettings.ini 最近 60 秒内被写（游戏启动回写）
     → 任一命中 = 拒绝 + 状态带红色提示；检测不可靠时宁可多拦不放
门2 自动 CreateBackupAsync()（整文件字节级，失败即中止；备份不受编码假设影响）
门3 diff 预览对话框（Finals.OverlayBrush 遮罩 + 逐键 旧值→新值
     + 白名单外键计数「将保持不变」，graft 自提案B）→ 确认 → 逐键 patch
     （patch 前实机检测原文件 BOM/编码，按检测结果定写入策略，见 §11.13）
→ 结果 Toast + 状态带刷新
```

**状态带文案必须标注匹配口径**（如「按候选进程名 Discovery 匹配」）——进程名未实机确认前存在漏检可能，多拦不放（铁律）。

### 7.3 配置可达性三态降级（graft 自提案C）

| 状态 | 判定 | UI 行为 |
|---|---|---|
| A 已找到 | Exists && Readable | 通道 1 全功能：备份/恢复/只读视图 |
| B 未找到 | 路径不存在 | 写/恢复按钮禁用（IsEnabled=False + ToolTip 说明），状态带 Gold pill 显示完整期望路径 +「游戏首次启动后生成」；目录预演区不受影响恒可用 |
| C 读取异常 | Exists 但 IO 错误/被占用 | 状态带红 pill +「重试」按钮；提示可能被游戏占用（联动门1）；恢复备份仍列出历史但禁用执行 |

## 八、本地化

键模式与规模估算（对照：三 resx 各 522 键，其中 Apex.* 271、Apex.Set.* 195）：

| 键族 | 键数估算 | 说明 |
|---|---|---|
| `Finals.Title` / `Finals.Subtitle` / `Finals.Tab.Channel.*`（通道 Tab）/ 状态带三态文案与匹配口径 / 页脚提示 / 配置键开关等 chrome | ~30 | 页面骨架文案（含状态带与降级文案，graft 自提案C） |
| `Finals.Set.Tab.{Id}` | 8 | §5.2 八个分类 |
| `Finals.Set.Group.{Id}` | ~18 | 分组名 |
| `Finals.Set.{Id}.Name` | ~70 | 选项名（按 §6.2 目录规模） |
| `Finals.Set.{Id}.Pending`（「待实机验证」小字）等标注类 | ~5 | Low 置信标注文案 |
| **合计** | **~125 × 3 文件** | Strings.resx / Strings.zh-CN.resx / Strings.en.resx 键集合必须全对齐（缺键静默回退键名，靠 diff 校验） |

- 目录行内名称用 **LocalizedTextConverter** 实例（键存模型、MultiBinding CurrentCulture 实时刷新、语言切换即刷；勿用 `loc:Loc`——那是 XAML 静态键，不适用于数据驱动行，pitfalls §18）；`Finals.Loc` 实例照 ApexStyle L887 惯例放在 FinalsStyle.xaml。
- **第一天就用 Finals.* 独立键**：CS2 曾错复用 Apex.ResetToDefault 键的怪癖教训（CS2 pitfalls §18）。
- Values 双语复合字符串（「关闭 (Off)」）不拆值键，省 ~140 键且符合官方中英同显观感。
- VM/code-behind 取词用 `LocalizationProvider.Get/GetFormatted` 且**不缓存**（pitfalls §18：SetCulture 只刷新索引器 Binding）。

## 九、实施阶段

| 期 | 内容 | 改动文件 |
|---|---|---|
| **P0 底座** | FinalsStyle.xaml 全 token+氛围画刷+字体；3 枚 Saira TTF + OFL 许可嵌入；ApexClip 四角扩展；TheFinalsSettingsCatalog 模型（含 Confidence）+ FinalsSettingsCatalogService + 目录 JSON 骨架（存在性可信项先入，configKey 留空）；接线（GameProfile/GamePageSelector/GamesPage/DI/resx chrome 键）；FinalsPage 骨架（页头含参数化 SeasonStamp + 状态带 FinalsStatusBar + 通道 Tab + 氛围层）+ FinalsConfigViewModel 装配；CLAUDE.md 项目结构/文档索引/文件数口径同步（graft 自提案C：提前到 P0，不留索引缺失窗口期） | 新：`src/CrosshairPro.App/Themes/FinalsStyle.xaml`、`Assets/Fonts/Saira*.ttf`×3+`OFL-saira.txt`、`Catalog/TheFinalsSettingsCatalog.json`、`Core/Models/TheFinalsSettingsCatalog.cs`、`Application/{Interfaces/IFinalsSettingsCatalog.cs, Services/FinalsSettingsCatalogService.cs}`、`App/Views/GamePages/FinalsPage.xaml(.cs)`、`App/ViewModels/{FinalsConfigViewModel,FinalsSettingsMenuVm}.cs`；改：`Helpers/ApexClip.cs`（四角 DP）、`Core/Models/GameProfile.cs`（builtin-thefinals 条目，ProcessName 暂空）、`Views/GamePages/GamePageSelector.cs`（case）、`Views/GamesPage.xaml`（模板）、`App.xaml.cs`（DI+ReadEmbeddedText）、`CrosshairPro.App.csproj`（EmbeddedResource）、`Strings*.resx`×3（chrome 键）、`CLAUDE.md` |
| **P1 全量渲染+备份通道** | FinalsTabItem（ItemsControl 动态）/FinalsRow/FinalsStepper/FinalsSlider/FinalsToggle/FinalsBtn* 模板族；目录 8 Tab 全渲染 + 双语 + Confidence 标注 + Touched 暂存 + Save/Reset/Toast；右栏预览面板（CrosshairPreview + 斜线括号框）；hover/选中/禁用三态 Trigger 表落地；**IFinalsConfigService + FinalsConfigService（P1 真实可用：状态/备份/恢复/历史/只读视图）**；通道 1 全 UI（状态卡+备份历史列表 FinalsBackupList+FinalsRawView）；**GameConfigService 通用策略通道注册（builtin-thefinals 占位）**；code-behind Loaded/Unloaded Toast 订阅对 | 新：`Application/{Interfaces/IFinalsConfigService.cs, Services/FinalsConfigService.cs}`；改：`Themes/FinalsStyle.xaml`（模板族）、`FinalsPage.xaml(.cs)`（Unloaded 退订 Toast）、`FinalsConfigViewModel.cs`、`Application/Services/GameConfigService.cs`（策略注册）、`Strings*.resx`×3（目录键 ~125） |
| **P2 深化（gated）** | ini 白名单 patch 写入（三重门：进程候选+近期写入信号检测 → 自动备份 → diff 预览对话框；patch 前实机检测原文件 BOM/编码并按结果定写入策略，证据到手前不预设编码口径）；实机导出 ini 后补全目录 configKey 与「载入当前配置」回填（仿 IApexOptionMappings 层，届时评估）；TheFinalsOptionMappings 评估；进程名实机确认后回填 GameProfile.ProcessName；准星 ini 键调研（准星预设备份）；Glow/全息氛围深化；覆盖窗口 TFAV 小号实测结论回写 pitfalls；文档 `.claude/docs/GameConfig/TheFinals/`（README/pitfalls/data-model/CHANGELOG，双写 docs/） | 届时另列 |

每期同步：`docs/App/CHANGELOG.md` 与 `.claude/docs` 双写；构建验证 `dotnet build -o <独立目录>`（运行中的应用锁 bin 输出）。

## 十、风险与坑点（对照 WPF 坑与反作弊边界）

1. **冻结画刷契约**：Finals.* Brush 全 Freeze；模板动画用 ColorAnimation 克隆实例技法，渐变 hover 用 Setter 静态换刷（TF hover=加深红，直接换 AccentHoverBrush）。
2. **Shape/Panel 透明度**：一律画刷 Alpha，不给 Opacity（CLAUDE.md 坑点 4）——本方案所有透明度已折算进 token 值。
3. **LayoutTransform 斜切的布局代价**：只在页头/分组头静态元素使用；**禁止**进 FinalsOptionRowTpl 行模板（ItemsControl 虚拟化+重测放大）。
4. **隐式样式精确类型匹配**（App/pitfalls §27）：FinalsStyle 页级隐式样式不会命中子类；FinalsToggle 保持 CheckBox 具体类型再套模板。
5. **Style Setter 只能用于依赖属性**（§28）：FinalsStepper 若用附加属性驱动，走 Trigger/交互而非 Setter。
6. **Singleton VM Toast 订阅**：FinalsPage code-behind 按范式 `_viewModel` 字段 + Loaded 订阅 / Unloaded 退订（App/pitfalls §16 明文「新增游戏页一律照做」）。
7. **resx 三文件对齐**：~125 键 ×3；实现后一次性 diff 键集合。
8. **零硬编码**：模板内颜色一律 Finals.* token；ApexStyle 那 1 处 `#14FFFFFF` 例外的教训不重蹈；章文本/摘要文本一律 VM 属性（SeasonStamp 自 meta.gameBuild 派生）。
9. **反作弊边界（本项目最高风险项）**：TFAV 口径比 Apex 强硬，官方建议关闭 overlays——CrosshairPro 本身就是外部覆盖层；P2 ini 写入前必须（a）小号实测覆盖层共存，（b）三重门（进程候选+近期写入信号，宁可多拦不放；写前自动备份；diff 预览确认），（c）白名单 patch 逐键替换，（d）实机检测原文件编码后再定写入策略（编码口径为待验证假设，见 §11.13，不预设）。任何注入/内存/游戏文件修改路线**永久排除**。
10. **设置重置 bug**（内容农场单源，low）：社区称启动重置设置、修法为只读 ini——若实机证实，Finals 写通道需提供「只读模式」开关并警示只读会阻断官方新增项保存；P1 备份通道正是此 bug 的保险。
11. **索引判语义**：Tab 索引不得硬编码耦合列表顺序（Apex 坑点 7：value==3 硬编码教训）——分类 Tab 走 ItemsControl 动态绑定，通道索引独立校验并集中一处。
12. **备份通道水暖**：时间戳 `yyyy-MM-dd_HH-mm-ss_` 前缀约定；恢复前先备份当前文件；`_fileLock` 覆盖备份枚举。
13. **文档双写与索引**：新文档/CHANGELOG 均需 `.claude/docs/` 与 `docs/` 逐字节双写；CLAUDE.md 模块索引表补 GameConfig/TheFinals 行（P0 即同步）。

## 十一、研究结论与不确定性

### 低置信度事实（已在文中标注，未进入 P0/P1 实现）

1. **金色精确值**：游戏内金钱/事件黄的官方 hex 未印在品牌色板；`#F7BB2B` 仅官网 build-picker 一处构件用色（low）——`Finals.GoldColor` 整键可删；金白名单统一为两处（§1.5）：状态带注意态 pill + CASHOUT/金额类装饰（页头 FinalsStamp 保持红章，不入金白名单）。
2. **噪点/halftone/glitch/扫描线质感**：无可信官方证据（唯一来源为 AI 内容农场，已弃用）——本方案不实现（§1.4 取舍记录）。
3. **设置页布局细节**（顶部 Logo+横向 Tab、选中 Tab 白底黑字、选中行白描边、Tab 斜切角、底部按键提示）：来自 2024-01 单批截图视觉转录（medium），未与 PRIME TIME 新版交叉验证——P0 实施前建议补一张当前版本截图核对。
4. **EXTRAS Tab 内容**：仅单截图转录（low），目录留空组。
5. **HUD 形状母题**（斜切梯形/斜线括号/分段血条）：Steam 官方截图视觉分析（medium）——技法保留，参数待高清截图校准；§1.5 三个 Cut* 尺寸 token（CutPanel=16/CutSlot=10/CutChip=6）为派生占位值，与此条联动校准后回写。
6. **Dharma Gothic 用于官方海报**：单源论坛说法（low），不影响本方案（UI 层用 Saira）。
7. **`Discovery_Entrophy` 变体目录**：疑内容农场噪音（low），不采信；状态带未找到文件时不提示该路径，避免传播噪音。
8. **官网淡紫 `#EEEEFF/#AAAAFF`**：用途不明（low），不采用。

### 未决问题（逐条）

1. GameUserSettingsSettings.ini 在 S12 的完整键值清单（尤其准星/界面/ResolutionScalingMethod 键名）——需实机导出原文件，目录 configKey 与 P2 写白名单都依赖它。
2. ini 手改在当前版本是否即时生效且不被启动回写覆盖；只读方案副作用（阻断官方新增项保存）未确认。
3. -dx11 在后续赛季是否仍有效（2.7.0 后无官方更新口径）。
4. FOV 滑杆当前范围（45–100 为 1.6.0 前数据，默认 71→81 已官方确认）。
5. 进程名与安装目录：`Discovery.exe`（medium 单源）、安装根目录（steamapps\common\THE FINALS vs 官方 FAQ 写法）需实机确认；**确认前 GameProfile.ProcessName 留空**（不参与准心自动切换，builtin-pcopt 先例），状态带按候选名匹配并标注口径。
6. 被动外部覆盖窗口是否触发 TFAV——官方仅建议关闭 overlays，无检测实锤；上架前小号实测。
7. GAMEPLAY 页 toggle 类完整清单（冲刺切换/ADS 切换等）无现成文档，需实机或 S12 补丁汇总。
8. 匹配区域现役服务器列表（文章时代仅三区）。
9. PRIME TIME 新主菜单/Side Panel 视觉、以及设置 Tab 是否新增 HUD 独立页——帮助中心文字间接推断（low），现还原基线为 2024 版 UI。
10. 2024 截图 7 Tab 与 2026 官方 FAQ 的 SOCIAL Tab 两源冲突：方案取「截图 7 项 + FAQ SOCIAL 并入」，实机核对后定稿。
11. 官方 THE_FINALS_Saira.7z（2022 构建）与 google/fonts 公开版字形是否有定制差异——7z 未解包验证；本方案按公开版实施，若有差异仅影响字重观感不影响结构。
12. 官方 Brand Guide（Google Slides）内页（间距规则/禁用规范/更多色值）未读取；淡紫用色待补充研究。
13. **GameUserSettings.ini 实际编码（BOM/字符集）**：P1 字节级备份不受编码影响可先行；P2 白名单 patch 写入前须实机检测原文件编码（研究材料无任何一手证据，「UE ini 常见 UTF-16/ANSI」仅为常识性假设，不得据此偏离仓库 UTF-8 无 BOM 硬约束——检测结果是「原编码写回」还是「按仓库约定转 UTF-8 无 BOM」的唯一裁决依据）。

### 附：评审 grafts 取舍记录

**已并入**（多位评审认可的相容点子）：目录模型 `FinalsSourceConfidence` 置信度字段 + Low 项渲染「待实机验证」（提案C，三位评审认可）；IFinalsConfigService P1 整文件备份/恢复 + 恢复前自动再备份（提案C，三位评审认可）；配置可达性三态降级状态带 FinalsStatusBar + 匹配口径标注（提案C，三位评审认可）；P2 写入三重门 + diff 预览对话框（提案C/提案B，两位评审认可）；分类 Tab ItemsControl 动态呈现替代派生样式 ×N（提案B，三位评审认可）；SeasonStamp 自 meta.gameBuild 派生 + Finals.Loc 显式命名（提案B，两位评审认可）；P1 注册 GameConfigService 通用策略通道占位（提案B，两位评审认可）；红/金双白名单以 FinalsStyle 头注释三条纪律格式落地（提案B，评审 #11 认可）；CLAUDE.md 口径同步提前到 P0（提案C，评审 #21 认可）。

**弃用**（与胜者「还原优先」路线冲突，一句话记录理由）：提案C 的任务式三通道 IA（一键预设/配置与备份/游戏内设置提到一级）——与「对齐官方设置菜单结构」的还原主线冲突，只并入其状态带与备份通道而不改 IA；提案C 的 FinalsClip.cs 平行新类——研究明确 ApexClip 为通用实现可直接复用，平行类造成两套 plumbing，改为扩展 ApexClip 四角；提案B/C 保留扫描线层与 ±12° skew 平行四边形按钮/红色滑条填充——扫描线是 Apex 识别母题、官方按钮非平行四边形且滑条填充色无截图依据，均不采；提案B 保留启动项说明卡通道——官方 high 置信建议不加启动参数，通道价值为负；提案B「P1 先 ComboBox 后步进器」——与官方 `< >` 步进器控件语言冲突，还原优先直接做 FinalsStepper；提案C 砍掉 Keybind 类型——为保与 Apex 五型管线零分叉，保留枚举、数据侧以空组占位表达「无数据」。
