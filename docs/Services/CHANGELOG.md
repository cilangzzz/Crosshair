# Changelog - Services

> 模块变更历史。最新变更在最上方。
> 排查问题时优先阅读本文件。

---

## [2026-11-09] feat: CrosshairRenderer Custom 分支扩展为多工具图元渲染（矩形/椭圆/文字）

**类型**: feat
**提交**: 未提交（工作区）
**风险**: LOW

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| Crosshair/CrosshairRenderer.cs | +~110 行 | 新增 `Render(drawingContext, config, width, height, Visual? hostVisual = null)` 重载（原 4 参接口方法委托转发，接口签名不变）；`RenderCustom` 按图元 `ShapeType` 分支：`RenderRectElement`（两点包围盒 DrawRectangle，阴影→描边→主线三层）/ `RenderEllipseElement`（两点包围盒 DrawEllipse，中心=中点半径=半宽高，同三层）/ `RenderTextElement`（FormattedText 单遍绘制，`pixelsPerDip` 取 `VisualTreeHelper.GetDpi(hostVisual).PixelsPerDip`，无宿主回退 1.0；**无描边/阴影**）；宽度钳制 0.004..0.2 → **0.002..0.25**，字号钳制 0.005..0.3 且渲染下限 8px；Path 折线渲染代码保持 v1 原样 |

### 影响范围
- **行为**: 旧数据（无 shapeType 键 → Path）渲染路径逐字节不变；矩形/椭圆退化（零尺寸/非有限对角）与空文字静默跳过
- **边界**: 渲染器仍无上层消费方（接线状态见 README），实际覆盖层路径是 OverlayWindow（见 App/CHANGELOG.md 同日条目）；glow 依旧无实现；渲染器不应用 Brightness（与 OverlayWindow 存在既有一贯的颜色分歧，见 pitfalls.md）
- **跨模块**: Core（CustomShapeType/CustomStroke 新字段，见 Core/CHANGELOG.md 同日条目）；App（BrushEditorDialog/OverlayWindow/CrosshairPage，见 App/CHANGELOG.md 同日条目）

---

## [2026-11-09] feat: CrosshairRenderer 新增 Custom 笔画渲染分支（RenderCustom）

**类型**: feat
**提交**: 未提交（工作区）
**风险**: LOW

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| Crosshair/CrosshairRenderer.cs | +~95 行 | Render() switch 追加 `case CrosshairStyle.Custom` → `RenderCustom()`：逐笔画把归一化坐标映射到 `Size × Size` 区域（过滤非有限值、钳制 0..1、丢弃末尾奇数值；笔画宽度读路径钳制 0.004..0.2，畸形值静默归一），单点笔画 DrawEllipse 圆点（描边线宽 = Outline.Thickness，同 RenderDot）、多点 DrawLine 按 全部阴影（Opacity*0.5 偏移副本）→ 全部描边（thickness + Outline.Thickness*2）→ 全部主线 三遍分层（防转角处后段描边盖住前段主线）；`GetOrCreatePen` 增加可选端帽参数（缓存键含端帽，既有调用不受影响），Custom 用圆头端帽 |

### 影响范围
- **行为**: Style=Custom 且 CustomStrokes 为空时整段不渲染；笔画厚度 `Math.Max(Width*Size, 0.75)`
- **边界**: 该渲染器仍无上层消费方（接线状态见 README），实际覆盖层绘制路径是 App 层 OverlayWindow（见 App/CHANGELOG.md 同日条目）；glow 依旧无实现
- **跨模块**: Core（Custom=6 / CustomStroke / CrosshairConfig.CustomStrokes，见 Core/CHANGELOG.md 同日条目）

---

## [2026-10-14] refactor: JsonConfigRepository 路径推导改用 Core.CrosshairProPaths

**类型**: refactor
**提交**: 未提交（工作区）
**风险**: LOW

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| Configuration/JsonConfigRepository.cs | +4/-5 | 构造函数不再内联推导 %APPDATA%\CrosshairPro 目录与 appstate.json 路径，改用 `CrosshairProPaths.AppDirectory`/`AppStateFile`（config.json 仍从 AppDirectory 组合），行为不变 |

### 影响范围
- **动因**: App 层新增第二个 appstate.json 直接读取方（单实例校验，见 App/CHANGELOG 同日条目），路径定义收敛到 Core 单点（见 Core/CHANGELOG 同日条目）
- **行为**: 无变化（目录创建与文件路径推导等价）

---

## [2026-07-03] refactor: restructure project architecture

**类型**: refactor
**提交**: 6fad297
**风险**: MEDIUM

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| JsonConfigRepository.cs | +51 | 实现 IAppStateRepository 接口，新增 LoadStateAsync/SaveStateAsync |

### 影响范围
- **接口实现**: JsonConfigRepository 现同时实现 IConfigRepository 和 IAppStateRepository
- **文件存储**: 新增 appstate.json 存储应用状态
- **共享锁**: 两个接口共享同一个 SemaphoreSlim 文件锁

---

## [2026-06-07] Initial commit

**类型**: feat
**提交**: e649a4f
**风险**: LOW

### 变更文件
| 文件 | 变更 | 说明 |
|------|------|------|
| JsonConfigRepository.cs | 新增 | JSON 配置仓库实现 |
| JsonPresetRepository.cs | 新增 | JSON 预设仓库实现 |
| CrosshairRenderer.cs | 新增 | 准心渲染器实现 |

### 影响范围
- **配置持久化**: 配置和预设的 JSON 存储
- **渲染服务**: 6 种准心样式的渲染逻辑