using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using CrosshairPro.App.Controls;
using CrosshairPro.App.Helpers;
using CrosshairPro.App.Localization;
using CrosshairPro.Core.Enums;
using CrosshairPro.Core.Models;

namespace CrosshairPro.App.Views;

/// <summary>
/// 多工具画板编辑对话框（截图工具风格）：画笔/直线/矩形/圆形/文字 + 滚轮缩放/中键平移。
///
/// 数据流：工作副本 <see cref="_elements"/>（对话框自有实例）与入口快照 <see cref="_entrySnapshot"/>
/// 为两次独立深拷贝，永不别名；每次变更将 _elements 克隆提交到 Config.CustomStrokes
/// （<see cref="_committing"/> 抑制自身回环），页面预览/覆盖层经既有传播链实时更新。
/// 任意非确认关闭（取消按钮/X/Alt+F4/应用关机）在 OnClosed 恢复入口快照；确认关闭保留修改。
///
/// 坐标系：innerCanvas 固定 480x480（归一化基准），左上对齐 + RenderTransform(Scale+Translate)
/// 实现缩放平移（居中必须走 TranslateTransform，走布局会在缩放时漂移锚点）。
/// 指针→逻辑坐标 p = (视口坐标 - t) / s，拖拽过程钳制到 [0,480]，保证实时预览与提交几何一致。
/// </summary>
public class BrushEditorDialog : DialogBase
{
    private const double CanvasSize = 480.0;
    private const double MinZoom = 0.25;
    private const double MaxZoom = 8.0;
    private const double ZoomStep = 1.15;
    private const int MaxElements = 200;      // 图元上限：超出静默忽略（应用约定）
    private const int MaxPathPoints = 2000;   // 单条 Path 点数上限：静默停止追加
    private const int MaxHistory = 30;        // 撤销栈上限：丢最旧
    private const double MinStrokeWidth = 0.002;
    private const double MaxStrokeWidth = 0.25;
    private const double MinFontSize = 0.005;
    private const double MaxFontSize = 0.3;
    private const double DefaultFontSize = 0.03;
    private const double DefaultStrokeWidth = 0.02;

    /// <summary>编辑工具</summary>
    private enum EditorTool { Brush, Line, Rect, Ellipse, Text }

    private readonly CrosshairConfig _config;
    private readonly List<CustomStroke> _elements = new();
    private readonly List<CustomStroke> _entrySnapshot;
    private readonly List<List<CustomStroke>> _undoStack = new();
    private readonly List<List<CustomStroke>> _redoStack = new();
    private bool _committing;

    private EditorTool _tool = EditorTool.Brush;
    private double _sliderPx = 3;

    // 视口变换：屏幕坐标 = 平移 t + 逻辑坐标 * 缩放 s
    private double _scale = 1.0;
    private double _translateX;
    private double _translateY;
    private bool _fitDone;
    private readonly ScaleTransform _scaleTransform = new();
    private readonly TranslateTransform _translateTransform = new();

    // 绘制/平移状态
    private bool _drawing;
    private bool _panning;
    private Point _dragStart;
    private Point _dragEnd;
    private List<Point>? _dragPoints;
    private UIElement? _previewShape;
    private Point _panStart;
    private double _panStartX;
    private double _panStartY;

    // 待提交文字输入（未缩放覆盖层，IME 候选窗在缩放祖先内行为异常，故置于变换之外）
    private TextBox? _pendingTextBox;
    private TextBlock? _pendingHint;
    private Point _pendingAnchor;

    // UI 引用（BuildContent 中赋值，故不加 readonly）
    private Border _viewport = null!;
    private Canvas _innerCanvas = null!;
    private Grid _textOverlay = null!;
    private Button _undoButton = null!;
    private Button _redoButton = null!;
    private Button _clearButton = null!;

    private PropertyChangedEventHandler? _configHandler;

    public BrushEditorDialog(CrosshairConfig config)
    {
        _config = config ?? throw new ArgumentNullException(nameof(config));

        // WPF 隐式样式按精确运行时类型匹配：TargetType=DialogBase 的样式不会应用到本子类，
        // 必须显式解析（否则无模板 → DialogContent 无 ContentPresenter 宿主 → 透明空窗且模态阻塞）。
        if (System.Windows.Application.Current.TryFindResource(typeof(DialogBase)) is Style dialogStyle)
        {
            Style = dialogStyle;
        }

        // 入口快照与工作副本为两次独立深拷贝（第二次从快照再克隆，非别名）
        _entrySnapshot = CloneList(_config.CustomStrokes);
        _elements.AddRange(CloneList(_entrySnapshot));

        // 窗口设置（在 ShowDialog 之前完成）
        TitleText = LocalizationProvider.Get("Crosshair.BrushEditorTitle");
        Width = 720;
        Height = 720;
        ShowButtons = true;
        ConfirmButtonText = LocalizationProvider.Get("Action.OK");
        CancelButtonText = LocalizationProvider.Get("Action.Cancel");
        DialogContent = BuildContent();

        RebuildDisplay();
        UpdateHistoryButtons();

        // 外部变更防御：模态期间当前无实际来源（唯一注册热键不触碰配置），纯防御性代码
        _configHandler = OnConfigPropertyChanged;
        _config.PropertyChanged += _configHandler;
    }

    protected override void OnContentRendered(EventArgs e)
    {
        base.OnContentRendered(e);
        FitToViewport();
    }

    protected override void OnClosed(EventArgs e)
    {
        _config.PropertyChanged -= _configHandler;

        // 任意非确认关闭（取消按钮/X/Alt+F4/应用关机）→ 恢复入口快照；
        // 赋值触发 Config.PropertyChanged，预览/覆盖层传播链自动恢复
        if (DialogResult != true)
        {
            _config.CustomStrokes = CloneList(_entrySnapshot);
        }

        base.OnClosed(e);
    }

    // ==================== UI 构建 ====================

    private UIElement BuildContent()
    {
        var root = new Grid();
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        // 第 0 行：工具组 + 粗细滑杆
        var toolRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
        var brushButton = CreateToolButton(EditorTool.Brush, "Crosshair.Tool.Brush", Cursors.Cross);
        toolRow.Children.Add(brushButton);
        toolRow.Children.Add(CreateToolButton(EditorTool.Line, "Crosshair.Tool.Line", Cursors.Cross));
        toolRow.Children.Add(CreateToolButton(EditorTool.Rect, "Crosshair.Tool.Rect", Cursors.Cross));
        toolRow.Children.Add(CreateToolButton(EditorTool.Ellipse, "Crosshair.Tool.Ellipse", Cursors.Cross));
        toolRow.Children.Add(CreateToolButton(EditorTool.Text, "Crosshair.Tool.Text", Cursors.IBeam));

        var sizeLabel = new TextBlock
        {
            Text = LocalizationProvider.Get("Crosshair.BrushSize"),
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(12, 0, 8, 0),
            Foreground = ThemeHelper.TextSecondaryBrush,
            FontSize = 12
        };
        toolRow.Children.Add(sizeLabel);

        var sizeSlider = new Slider
        {
            Minimum = 1,
            Maximum = 40,
            Value = 3,
            Width = 140,
            VerticalAlignment = VerticalAlignment.Center
        };
        if (System.Windows.Application.Current?.TryFindResource("CustomSlider") is Style sliderStyle)
            sizeSlider.Style = sliderStyle;
        sizeSlider.ValueChanged += (_, e) => _sliderPx = e.NewValue;
        toolRow.Children.Add(sizeSlider);

        var sizeValue = new TextBlock
        {
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8, 0, 0, 0),
            Foreground = ThemeHelper.TextSecondaryBrush,
            FontSize = 12
        };
        sizeValue.SetBinding(TextBlock.TextProperty, new System.Windows.Data.Binding("Value")
        {
            Source = sizeSlider,
            StringFormat = "{0:0}"
        });
        toolRow.Children.Add(sizeValue);

        // 第 1 行：缩放按钮（左）+ 历史/清空按钮（右）
        var actionRow = new DockPanel { Margin = new Thickness(0, 0, 0, 8), LastChildFill = false };

        var historyPanel = new StackPanel { Orientation = Orientation.Horizontal };
        DockPanel.SetDock(historyPanel, Dock.Right);
        _undoButton = CreateSmallButton(LocalizationProvider.Get("Crosshair.BrushUndo"), (_, _) => Undo());
        _redoButton = CreateSmallButton(LocalizationProvider.Get("Crosshair.BrushRedo"), (_, _) => Redo());
        _clearButton = CreateSmallButton(LocalizationProvider.Get("Crosshair.BrushClear"), (_, _) => ClearElements());
        historyPanel.Children.Add(_undoButton);
        historyPanel.Children.Add(_redoButton);
        historyPanel.Children.Add(_clearButton);
        actionRow.Children.Add(historyPanel);

        var zoomPanel = new StackPanel { Orientation = Orientation.Horizontal };
        zoomPanel.Children.Add(CreateSmallButton(LocalizationProvider.Get("Crosshair.ZoomIn"), (_, _) => ZoomCenter(ZoomStep)));
        zoomPanel.Children.Add(CreateSmallButton(LocalizationProvider.Get("Crosshair.ZoomOut"), (_, _) => ZoomCenter(1 / ZoomStep)));
        zoomPanel.Children.Add(CreateSmallButton(LocalizationProvider.Get("Crosshair.ZoomFit"), (_, _) =>
        {
            CancelPendingText();
            FitToViewport();
        }));
        actionRow.Children.Add(zoomPanel);

        // 第 2 行：视口（Border）+ 未缩放文字覆盖层
        var viewportHost = new Grid();

        _viewport = new Border
        {
            Background = ThemeHelper.ControlBrush,   // 提供命中测试底色
            BorderBrush = ThemeHelper.BorderBrush,
            BorderThickness = new Thickness(1),
            ClipToBounds = true,
            Focusable = true,
            FocusVisualStyle = null,
            Cursor = Cursors.Cross
        };

        _innerCanvas = new Canvas
        {
            Width = CanvasSize,
            Height = CanvasSize,
            Background = ThemeHelper.SurfaceBrush,
            // 强制左上对齐：居中必须经 TranslateTransform 实现，走布局会在缩放时漂移锚点
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top
        };
        _innerCanvas.RenderTransform = new TransformGroup
        {
            Children = new TransformCollection { _scaleTransform, _translateTransform }
        };
        _viewport.Child = _innerCanvas;

        _textOverlay = new Grid
        {
            IsHitTestVisible = false,
            ClipToBounds = true
        };

        viewportHost.Children.Add(_viewport);
        viewportHost.Children.Add(_textOverlay);

        // 第 3 行：操作提示
        var hint = new TextBlock
        {
            Text = LocalizationProvider.Get("Crosshair.PanHint"),
            Foreground = ThemeHelper.TextSecondaryBrush,
            FontSize = 12,
            Margin = new Thickness(0, 8, 0, 0),
            TextWrapping = TextWrapping.Wrap
        };

        root.Children.Add(toolRow);
        root.Children.Add(actionRow);
        root.Children.Add(viewportHost);
        root.Children.Add(hint);
        Grid.SetRow(toolRow, 0);
        Grid.SetRow(actionRow, 1);
        Grid.SetRow(viewportHost, 2);
        Grid.SetRow(hint, 3);

        // 视口事件（隧道阶段处理：阻断冒泡到 DialogBase 的窗口级 DragMove）
        _viewport.PreviewMouseLeftButtonDown += Viewport_PreviewMouseLeftButtonDown;
        _viewport.PreviewMouseMove += Viewport_PreviewMouseMove;
        _viewport.PreviewMouseLeftButtonUp += Viewport_PreviewMouseLeftButtonUp;
        _viewport.PreviewMouseDown += Viewport_PreviewMouseDown;
        _viewport.PreviewMouseUp += Viewport_PreviewMouseUp;
        _viewport.PreviewMouseWheel += Viewport_PreviewMouseWheel;
        _viewport.LostMouseCapture += Viewport_LostMouseCapture;
        _viewport.SizeChanged += Viewport_SizeChanged;

        // 默认工具：画笔（视口就绪后再置选中态，避免 Checked 处理器访问未初始化的视口）
        brushButton.IsChecked = true;

        return root;
    }

    /// <summary>创建工具切换按钮（分段式文字标签，RadioButton 单选组）</summary>
    private RadioButton CreateToolButton(EditorTool tool, string locKey, Cursor toolCursor)
    {
        var rb = new RadioButton
        {
            GroupName = "BrushEditorToolGroup",
            Content = LocalizationProvider.Get(locKey),
            Margin = new Thickness(0, 0, 6, 0),
            Cursor = Cursors.Hand,
            Background = ThemeHelper.ControlBrush,
            BorderBrush = ThemeHelper.BorderBrush,
            Foreground = ThemeHelper.TextPrimaryBrush,
            Template = BuildToolButtonTemplate()
        };
        rb.Checked += (_, _) =>
        {
            _tool = tool;
            _viewport.Cursor = toolCursor;
            // 切换工具：提交前序待输入文字（保证同一时刻仅一个输入框），中止未完成拖拽
            CommitPendingText();
            CancelDrawing();
        };
        return rb;
    }

    /// <summary>工具按钮模板：无边框圆角块，选中态着色（代码构建，分段式工具栏外观）</summary>
    private static ControlTemplate BuildToolButtonTemplate()
    {
        var template = new ControlTemplate(typeof(RadioButton));

        var border = new FrameworkElementFactory(typeof(Border));
        border.Name = "Bd";
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));
        border.SetValue(Border.BorderThicknessProperty, new Thickness(1));
        border.SetValue(Border.PaddingProperty, new Thickness(10, 5, 10, 5));
        border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Control.BackgroundProperty));
        border.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(Control.BorderBrushProperty));
        border.SetValue(TextElement.ForegroundProperty, new TemplateBindingExtension(Control.ForegroundProperty));

        var content = new FrameworkElementFactory(typeof(ContentPresenter));
        content.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
        content.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
        border.AppendChild(content);
        template.VisualTree = border;

        var hoverTrigger = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        hoverTrigger.Setters.Add(new Setter(Border.BackgroundProperty, ThemeHelper.ControlHoverBrush, "Bd"));
        template.Triggers.Add(hoverTrigger);

        var checkedTrigger = new Trigger { Property = RadioButton.IsCheckedProperty, Value = true };
        checkedTrigger.Setters.Add(new Setter(Border.BackgroundProperty, FindThemeBrush("AccentTintBrush"), "Bd"));
        checkedTrigger.Setters.Add(new Setter(Border.BorderBrushProperty, ThemeHelper.AccentBrush, "Bd"));
        template.Triggers.Add(checkedTrigger);

        return template;
    }

    /// <summary>创建小号次级按钮（缩放/历史/清空）</summary>
    private Button CreateSmallButton(string content, RoutedEventHandler onClick)
    {
        var btn = new Button
        {
            Content = content,
            Margin = new Thickness(0, 0, 6, 0),
            Padding = new Thickness(10, 5, 10, 5),
            Cursor = Cursors.Hand
        };
        if (System.Windows.Application.Current?.TryFindResource("SecondaryButton") is Style style)
            btn.Style = style;
        btn.Click += onClick;
        return btn;
    }

    // ==================== 变换与坐标 ====================

    private void ApplyTransform()
    {
        _scaleTransform.ScaleX = _scale;
        _scaleTransform.ScaleY = _scale;
        _translateTransform.X = _translateX;
        _translateTransform.Y = _translateY;
    }

    /// <summary>初始适配：s = min(视口宽高)/480，居中平移（内容首次渲染或视口首次获得真实尺寸时执行）</summary>
    private void FitToViewport()
    {
        var vw = _viewport.ActualWidth;
        var vh = _viewport.ActualHeight;
        if (vw <= 0 || vh <= 0) return;

        var s = Math.Max(Math.Min(vw, vh) / CanvasSize, MinZoom);
        _scale = s;
        _translateX = (vw - CanvasSize * s) / 2;
        _translateY = (vh - CanvasSize * s) / 2;
        ApplyTransform();
        _fitDone = true;
    }

    private void Viewport_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        // 首次获得真实尺寸且尚未适配 → 适配；此后不随 resize 自动重适配（变换保持）
        if (!_fitDone)
            FitToViewport();
    }

    /// <summary>视口坐标 → 逻辑坐标（480 画板空间）</summary>
    private Point ToLogical(Point viewportPos)
        => new((viewportPos.X - _translateX) / _scale, (viewportPos.Y - _translateY) / _scale);

    /// <summary>钳制逻辑坐标到画板范围（拖拽过程中钳制，保证实时预览与提交几何一致）</summary>
    private static Point ClampLogical(Point logical)
        => new(Math.Clamp(logical.X, 0, CanvasSize), Math.Clamp(logical.Y, 0, CanvasSize));

    /// <summary>以锚点缩放：p = (P - t)/s 保持不动，t' = P - p*s'</summary>
    private void ZoomAt(Point anchor, double factor)
    {
        var logical = ToLogical(anchor);
        var newScale = Math.Clamp(_scale * factor, MinZoom, MaxZoom);
        _translateX = anchor.X - logical.X * newScale;
        _translateY = anchor.Y - logical.Y * newScale;
        _scale = newScale;
        ApplyTransform();
    }

    /// <summary>视口中心锚定缩放（缩放按钮）</summary>
    private void ZoomCenter(double factor)
        => ZoomAt(new Point(_viewport.ActualWidth / 2, _viewport.ActualHeight / 2), factor);

    // ==================== 视口事件 ====================

    private void Viewport_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        // 隧道阶段吞掉：阻断冒泡至 DialogBase 的窗口级 DragMove（标题栏等未标记区域仍可拖动窗口）
        e.Handled = true;

        if (_panning) return;

        // 前序待输入文字：点击画布即提交（非空），保证同一时刻仅一个输入框
        CommitPendingText();

        if (_tool == EditorTool.Text)
        {
            // 文字工具：点击设定锚点，提交由输入框 Enter/失焦完成
            PlacePendingText(e.GetPosition(_viewport));
            return;
        }

        StartDrawing(e.GetPosition(_viewport));
        _viewport.CaptureMouse();
    }

    private void Viewport_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (_panning)
        {
            var pos = e.GetPosition(_viewport);
            _translateX = _panStartX + pos.X - _panStart.X;
            _translateY = _panStartY + pos.Y - _panStart.Y;
            ApplyTransform();
            return;
        }

        if (_drawing)
            UpdateDrawing(e.GetPosition(_viewport));
    }

    private void Viewport_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_drawing) return;
        e.Handled = true;
        FinishDrawing(e.GetPosition(_viewport));
    }

    private void Viewport_PreviewMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Middle) return;
        e.Handled = true;
        if (_drawing || _panning) return;

        // 平移取消待输入文字（缩放/平移统一规则）
        CancelPendingText();
        _panning = true;
        _panStart = e.GetPosition(_viewport);
        _panStartX = _translateX;
        _panStartY = _translateY;
        _viewport.CaptureMouse();
        _viewport.Cursor = Cursors.ScrollAll;
    }

    private void Viewport_PreviewMouseUp(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Middle || !_panning) return;
        e.Handled = true;
        _panning = false;
        if (_viewport.IsMouseCaptured)
            _viewport.ReleaseMouseCapture();
        _viewport.Cursor = ToolCursor();
    }

    private void Viewport_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        e.Handled = true;
        // 绘制/平移进行中不缩放：缩放改写的平移量会被拖拽基线（_panStartX/_panStartY）覆盖产生画面跳变
        if (_drawing || _panning) return;
        // 滚轮缩放取消待输入文字（缩放/平移统一规则）
        CancelPendingText();
        // 公式：s' = clamp(s * 1.15^sign(delta))，滚轮向前 = 放大（与缩放按钮一致），锚点为光标
        ZoomAt(e.GetPosition(_viewport), Math.Pow(ZoomStep, Math.Sign(e.Delta)));
    }

    private void Viewport_LostMouseCapture(object? sender, MouseEventArgs e)
    {
        // 捕获丢失（如切换窗口）→ 中止未完成绘制/平移（主动释放路径 _drawing/_panning 已复位，不受影响）
        if (_drawing)
            CancelDrawing();
        if (_panning)
        {
            _panning = false;
            _viewport.Cursor = ToolCursor();
        }
    }

    private Cursor ToolCursor() => _tool == EditorTool.Text ? Cursors.IBeam : Cursors.Cross;

    // ==================== 绘制（画笔/直线/矩形/圆形） ====================

    private void StartDrawing(Point viewportPos)
    {
        var logical = ClampLogical(ToLogical(viewportPos));
        _dragStart = logical;
        _dragEnd = logical;
        _dragPoints = new List<Point> { logical };
        _drawing = true;

        Brush brush = ConfigBrush();
        switch (_tool)
        {
            case EditorTool.Brush:
            case EditorTool.Line:
            {
                var pl = new Polyline
                {
                    Stroke = brush,
                    StrokeThickness = _sliderPx,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round,
                    StrokeLineJoin = PenLineJoin.Round
                };
                pl.Points.Add(logical);
                if (_tool == EditorTool.Line)
                    pl.Points.Add(logical);
                _previewShape = pl;
                break;
            }
            case EditorTool.Rect:
            {
                var rect = new System.Windows.Shapes.Rectangle
                {
                    Stroke = brush,
                    StrokeThickness = _sliderPx,
                    Fill = null
                };
                Canvas.SetLeft(rect, logical.X);
                Canvas.SetTop(rect, logical.Y);
                _previewShape = rect;
                break;
            }
            case EditorTool.Ellipse:
            {
                var ellipse = new System.Windows.Shapes.Ellipse
                {
                    Stroke = brush,
                    StrokeThickness = _sliderPx,
                    Fill = null
                };
                Canvas.SetLeft(ellipse, logical.X);
                Canvas.SetTop(ellipse, logical.Y);
                _previewShape = ellipse;
                break;
            }
        }

        if (_previewShape != null)
            _innerCanvas.Children.Add(_previewShape);
    }

    private void UpdateDrawing(Point viewportPos)
    {
        var logical = ClampLogical(ToLogical(viewportPos));
        _dragEnd = logical;

        switch (_tool)
        {
            case EditorTool.Brush:
            {
                if (_dragPoints!.Count >= MaxPathPoints) return;   // 点数上限：静默停止追加
                if (Distance(_dragPoints[^1], logical) < 1.5) return;   // <1.5 逻辑像素跳过
                _dragPoints.Add(logical);
                ((Polyline)_previewShape!).Points.Add(logical);
                break;
            }
            case EditorTool.Line:
                ((Polyline)_previewShape!).Points[1] = logical;
                break;
            case EditorTool.Rect:
                SetBox((System.Windows.Shapes.Rectangle)_previewShape!, _dragStart, logical);
                break;
            case EditorTool.Ellipse:
                SetBox((System.Windows.Shapes.Ellipse)_previewShape!, _dragStart, logical);
                break;
        }
    }

    private static void SetBox(Shape shape, Point a, Point b)
    {
        shape.Width = Math.Abs(a.X - b.X);
        shape.Height = Math.Abs(a.Y - b.Y);
        Canvas.SetLeft(shape, Math.Min(a.X, b.X));
        Canvas.SetTop(shape, Math.Min(a.Y, b.Y));
    }

    private void FinishDrawing(Point viewportPos)
    {
        // 先取局部状态再清理（CancelDrawing 会置空 _dragPoints/_previewShape）
        _drawing = false;
        var tool = _tool;
        var start = _dragStart;
        var end = ClampLogical(ToLogical(viewportPos));
        var points = _dragPoints;
        CancelDrawing();

        CustomStroke? element = null;
        switch (tool)
        {
            case EditorTool.Brush:
                // 点击无拖动 = 单点 Path（渲染为圆点）
                if (points is { Count: >= 1 })
                    element = NewPathElement(ToNormalizedPoints(points));
                break;

            case EditorTool.Line:
                // 点击无拖动 = 单点 Path 圆点（与画笔一致的既定决策）
                element = Distance(start, end) < 1.0
                    ? NewPathElement(ToNormalizedPoints(new List<Point> { start }))
                    : NewPathElement(ToNormalizedPoints(new List<Point> { start, end }));
                break;

            case EditorTool.Rect:
            case EditorTool.Ellipse:
            {
                // 任一方向拖动 <1 逻辑像素 → 丢弃（单轴拖动会产生零尺寸图元，所有渲染路径均不绘制）
                if (Math.Abs(end.X - start.X) >= 1.0 && Math.Abs(end.Y - start.Y) >= 1.0)
                {
                    element = new CustomStroke
                    {
                        ShapeType = tool == EditorTool.Rect ? CustomShapeType.Rectangle : CustomShapeType.Ellipse,
                        Points = ToNormalizedPoints(new List<Point>
                        {
                            new(Math.Min(start.X, end.X), Math.Min(start.Y, end.Y)),
                            new(Math.Max(start.X, end.X), Math.Max(start.Y, end.Y))
                        }),
                        Width = _sliderPx / CanvasSize
                    };
                }
                break;
            }
        }

        if (element != null)
            CommitElement(element);
    }

    private CustomStroke NewPathElement(List<double> normalizedPoints) => new()
    {
        ShapeType = CustomShapeType.Path,
        Points = normalizedPoints,
        Width = _sliderPx / CanvasSize
    };

    /// <summary>中止进行中的拖拽：移除预览形状并释放鼠标捕获</summary>
    private void CancelDrawing()
    {
        _drawing = false;
        _dragPoints = null;
        if (_previewShape != null)
        {
            _innerCanvas.Children.Remove(_previewShape);
            _previewShape = null;
        }
        if (_viewport.IsMouseCaptured)
            _viewport.ReleaseMouseCapture();
    }

    // ==================== 文字输入（未缩放覆盖层） ====================

    /// <summary>
    /// 在锚点放置待提交文字输入框。置于未缩放覆盖层（视口之上的独立 Grid，不在变换画布内）：
    /// IME 候选窗在缩放祖先内行为异常；FontSize = fontSize * 480 * 当前缩放，与画布内文字视觉一致
    /// </summary>
    private void PlacePendingText(Point viewportPos)
    {
        _pendingAnchor = ClampLogical(ToLogical(viewportPos));

        var left = Math.Max(_translateX + _pendingAnchor.X * _scale, 0);
        var top = Math.Max(_translateY + _pendingAnchor.Y * _scale, 0);

        var tb = new TextBox
        {
            AcceptsReturn = false,
            MaxLength = 200,
            MinWidth = 120,
            FontFamily = new FontFamily("Segoe UI"),
            // 未缩放覆盖层：预乘当前缩放（fontSize*480 为画板逻辑字号，*缩放后与画布内视觉一致）
            FontSize = Math.Max(_sliderPx / 100.0 * CanvasSize * _scale, 8),
            Foreground = ConfigBrush(),
            Background = ThemeHelper.ControlBrush,
            BorderBrush = ThemeHelper.AccentBrush,
            CaretBrush = ThemeHelper.AccentBrush,
            BorderThickness = new Thickness(1),
            Padding = new Thickness(4, 2, 4, 2),
            VerticalContentAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(left, top, 0, 0),
            IsHitTestVisible = true
        };
        // PreviewKeyDown：单行 TextBoxBase 在类级别处理 Enter，实例 KeyDown 收不到（隧道阶段先于类处理）
        tb.PreviewKeyDown += PendingTextBox_KeyDown;
        tb.LostFocus += PendingTextBox_LostFocus;
        _textOverlay.Children.Add(tb);

        var hint = new TextBlock
        {
            Text = LocalizationProvider.Get("Crosshair.TextPlaceholder"),
            FontSize = 11,
            Foreground = ThemeHelper.TextSecondaryBrush,
            Background = ThemeHelper.SurfaceBrush,
            Padding = new Thickness(2),
            IsHitTestVisible = false,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(left, top + tb.FontSize + 14, 0, 0)
        };
        _textOverlay.Children.Add(hint);

        _pendingTextBox = tb;
        _pendingHint = hint;
        tb.Focus();
    }

    private void PendingTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            CommitPendingText();   // 提交并把焦点返回视口
        }
        else if (e.Key == Key.Escape)
        {
            e.Handled = true;
            CancelPendingText();
        }
    }

    private void PendingTextBox_LostFocus(object sender, RoutedEventArgs e)
    {
        // 失焦提交（非空）；Enter/Esc/工具切换路径已先置空 _pendingTextBox，不会重复提交
        if (ReferenceEquals(_pendingTextBox, sender))
            CommitPendingText();
    }

    /// <summary>提交待输入文字（非空 → Text 图元，锚点 1 点，FontSize = 滑杆值/100）</summary>
    private void CommitPendingText()
    {
        var tb = _pendingTextBox;
        if (tb == null) return;
        _pendingTextBox = null;
        RemovePendingHint();
        tb.PreviewKeyDown -= PendingTextBox_KeyDown;
        tb.LostFocus -= PendingTextBox_LostFocus;
        _textOverlay.Children.Remove(tb);

        // 单行：提交时剥离换行
        var text = (tb.Text ?? string.Empty).Replace("\r", "").Replace("\n", "");
        if (text.Length > 0)
        {
            CommitElement(new CustomStroke
            {
                ShapeType = CustomShapeType.Text,
                Points = new List<double>
                {
                    Math.Clamp(_pendingAnchor.X / CanvasSize, 0, 1),
                    Math.Clamp(_pendingAnchor.Y / CanvasSize, 0, 1)
                },
                Text = text,
                FontSize = _sliderPx / 100.0   // 文字语义：滑杆值 = Size=100 时渲染像素
            });
        }

        _viewport.Focus();
    }

    /// <summary>取消待输入文字（Esc/缩放/平移）</summary>
    private void CancelPendingText()
    {
        var tb = _pendingTextBox;
        if (tb == null) return;
        _pendingTextBox = null;
        RemovePendingHint();
        tb.PreviewKeyDown -= PendingTextBox_KeyDown;
        tb.LostFocus -= PendingTextBox_LostFocus;
        _textOverlay.Children.Remove(tb);
        _viewport.Focus();
    }

    private void RemovePendingHint()
    {
        if (_pendingHint == null) return;
        _textOverlay.Children.Remove(_pendingHint);
        _pendingHint = null;
    }

    // ==================== 提交与历史 ====================

    /// <summary>提交图元：校验 → 撤销栈入栈 → 加入工作副本 → 克隆写回 Config（触发传播链）→ 重建显示</summary>
    private void CommitElement(CustomStroke element)
    {
        ValidateElement(element);

        if (_elements.Count >= MaxElements) return;   // 图元上限：静默忽略（应用约定）

        PushUndo();
        _redoStack.Clear();   // 新变更清空重做栈

        _elements.Add(element);
        CommitToConfig();
        RebuildDisplay();
        UpdateHistoryButtons();
    }

    /// <summary>
    /// 提交校验：宽度钳制 [0.002, 0.25]、字号钳制 [0.005, 0.3]、文字剥换行且 &lt;=200 字符、
    /// 点坐标有限且钳制 [0,1]、Path 点数上限、Text 必携带锚点
    /// </summary>
    private static void ValidateElement(CustomStroke element)
    {
        element.Width = double.IsFinite(element.Width)
            ? Math.Clamp(element.Width, MinStrokeWidth, MaxStrokeWidth)
            : DefaultStrokeWidth;

        if (element.ShapeType == CustomShapeType.Text)
        {
            element.Text = (element.Text ?? string.Empty).Replace("\r", "").Replace("\n", "");
            if (element.Text.Length > 200)
                element.Text = element.Text[..200];
            element.FontSize = double.IsFinite(element.FontSize)
                ? Math.Clamp(element.FontSize, MinFontSize, MaxFontSize)
                : DefaultFontSize;
            // 文字元素必须携带锚点（提交校验强制）
            if (element.Points == null || element.Points.Count < 2)
                element.Points = new List<double> { 0.5, 0.5 };
            return;
        }

        if (element.Points == null)
        {
            element.Points = new List<double>();
            return;
        }
        for (var i = 0; i < element.Points.Count; i++)
            element.Points[i] = double.IsFinite(element.Points[i]) ? Math.Clamp(element.Points[i], 0, 1) : 0;
        if (element.Points.Count > MaxPathPoints * 2)
            element.Points = element.Points.Take(MaxPathPoints * 2).ToList();
    }

    /// <summary>把工作副本克隆写回 Config.CustomStrokes（_committing 抑制自身回环）</summary>
    private void CommitToConfig()
    {
        _committing = true;
        try
        {
            _config.CustomStrokes = CloneList(_elements);
        }
        finally
        {
            _committing = false;
        }
    }

    private void PushUndo()
    {
        _undoStack.Add(CloneList(_elements));
        if (_undoStack.Count > MaxHistory)
            _undoStack.RemoveAt(0);   // 丢最旧
    }

    private void Undo()
    {
        if (_undoStack.Count == 0) return;
        CancelPendingText();
        CancelDrawing();   // 键盘中途撤销：中止进行中的拖拽（预览随重建消失，否则松手后仍会提交）

        _redoStack.Add(CloneList(_elements));
        if (_redoStack.Count > MaxHistory)
            _redoStack.RemoveAt(0);

        var snapshot = _undoStack[^1];
        _undoStack.RemoveAt(_undoStack.Count - 1);
        _elements.Clear();
        _elements.AddRange(snapshot);

        CommitToConfig();
        RebuildDisplay();
        UpdateHistoryButtons();
    }

    private void Redo()
    {
        if (_redoStack.Count == 0) return;
        CancelPendingText();
        CancelDrawing();   // 键盘中途重做：中止进行中的拖拽（同撤销）

        _undoStack.Add(CloneList(_elements));
        if (_undoStack.Count > MaxHistory)
            _undoStack.RemoveAt(0);

        var snapshot = _redoStack[^1];
        _redoStack.RemoveAt(_redoStack.Count - 1);
        _elements.Clear();
        _elements.AddRange(snapshot);

        CommitToConfig();
        RebuildDisplay();
        UpdateHistoryButtons();
    }

    private void ClearElements()
    {
        if (_elements.Count == 0) return;   // 空画板静默无操作（应用约定）
        CancelPendingText();
        CancelDrawing();   // 键盘中途清空：中止进行中的拖拽（同撤销）

        PushUndo();
        _redoStack.Clear();
        _elements.Clear();

        CommitToConfig();
        RebuildDisplay();
        UpdateHistoryButtons();
    }

    private void UpdateHistoryButtons()
    {
        _undoButton.IsEnabled = _undoStack.Count > 0;
        _redoButton.IsEnabled = _redoStack.Count > 0;
        _clearButton.IsEnabled = _elements.Count > 0;
    }

    /// <summary>外部变更防御（当前模态下无实际来源，纯防御性代码）：中止拖拽/待输入文字，按配置重载并重建显示</summary>
    private void OnConfigPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_committing) return;

        if (e.PropertyName == nameof(CrosshairConfig.CustomStrokes))
        {
            CancelDrawing();
            CancelPendingText();
            _elements.Clear();
            _elements.AddRange(CloneList(_config.CustomStrokes));
            RebuildDisplay();
            UpdateHistoryButtons();
        }
        else if (e.PropertyName == nameof(CrosshairConfig.Color))
        {
            // 图元不存色：按新色重建显示即可
            RebuildDisplay();
        }
    }

    // ==================== 显示层 ====================

    /// <summary>重建显示层（&lt;=200 图元，全量重建即可）：画板边框 + 各图元形状</summary>
    private void RebuildDisplay()
    {
        if (_innerCanvas == null) return;

        _innerCanvas.Children.Clear();

        // 画板 1px 边框（随重建恢复）
        var frame = new System.Windows.Shapes.Rectangle
        {
            Width = CanvasSize,
            Height = CanvasSize,
            Stroke = ThemeHelper.BorderBrush,
            StrokeThickness = 1,
            IsHitTestVisible = false
        };
        _innerCanvas.Children.Add(frame);

        Brush brush = ConfigBrush();
        foreach (var element in _elements)
            AddElementShape(element, brush);
    }

    /// <summary>把单个图元画到 480 画板（拖拽预览为独立实时形状，不在此列）</summary>
    private void AddElementShape(CustomStroke element, Brush brush)
    {
        if (element?.Points == null || element.Points.Count == 0) return;

        // 畸形数据防御（与三条渲染路径同款：不渲染、不抛异常）：按点对过滤非有限值、钳制 [0,1]、丢弃末尾奇数个值
        var values = new List<double>(element.Points.Count);
        for (var i = 0; i + 1 < element.Points.Count; i += 2)
        {
            var nx = element.Points[i];
            var ny = element.Points[i + 1];
            if (!double.IsFinite(nx) || !double.IsFinite(ny))
                continue;
            values.Add(Math.Clamp(nx, 0, 1));
            values.Add(Math.Clamp(ny, 0, 1));
        }
        if (values.Count == 0) return;

        var width = double.IsFinite(element.Width) ? Math.Clamp(element.Width, MinStrokeWidth, MaxStrokeWidth) : DefaultStrokeWidth;
        var thickness = Math.Max(width * CanvasSize, 0.75);

        switch (element.ShapeType)
        {
            case CustomShapeType.Rectangle:
            {
                if (values.Count < 4) return;   // 需要 2 个点（4 个扁平值）
                var x = Math.Min(values[0], values[2]) * CanvasSize;
                var y = Math.Min(values[1], values[3]) * CanvasSize;
                var rect = new System.Windows.Shapes.Rectangle
                {
                    Width = Math.Abs(values[0] - values[2]) * CanvasSize,
                    Height = Math.Abs(values[1] - values[3]) * CanvasSize,
                    Stroke = brush,
                    StrokeThickness = thickness,
                    Fill = null
                };
                if (rect.Width <= 0 || rect.Height <= 0) return;   // 退化（零尺寸）静默跳过
                Canvas.SetLeft(rect, x);
                Canvas.SetTop(rect, y);
                _innerCanvas.Children.Add(rect);
                break;
            }
            case CustomShapeType.Ellipse:
            {
                if (values.Count < 4) return;   // 需要 2 个点（4 个扁平值）
                var x = Math.Min(values[0], values[2]) * CanvasSize;
                var y = Math.Min(values[1], values[3]) * CanvasSize;
                var ellipse = new System.Windows.Shapes.Ellipse
                {
                    Width = Math.Abs(values[0] - values[2]) * CanvasSize,
                    Height = Math.Abs(values[1] - values[3]) * CanvasSize,
                    Stroke = brush,
                    StrokeThickness = thickness,
                    Fill = null
                };
                if (ellipse.Width <= 0 || ellipse.Height <= 0) return;
                Canvas.SetLeft(ellipse, x);
                Canvas.SetTop(ellipse, y);
                _innerCanvas.Children.Add(ellipse);
                break;
            }
            case CustomShapeType.Text:
            {
                if (values.Count < 2) return;   // 锚点需要 1 个点（2 个扁平值）：畸形数据不渲染
                var text = element.Text?.Replace("\r", "").Replace("\n", "");
                if (string.IsNullOrEmpty(text)) return;
                var fontSize = double.IsFinite(element.FontSize)
                    ? Math.Clamp(element.FontSize, MinFontSize, MaxFontSize)
                    : DefaultFontSize;
                var textBlock = new TextBlock
                {
                    Text = text,
                    FontFamily = new FontFamily("Segoe UI"),
                    FontSize = fontSize * CanvasSize,
                    Foreground = brush
                };
                Canvas.SetLeft(textBlock, values[0] * CanvasSize);
                Canvas.SetTop(textBlock, values[1] * CanvasSize);
                _innerCanvas.Children.Add(textBlock);
                break;
            }
            default:
            {
                // Path：折线/单点圆点
                var pairCount = values.Count / 2;
                var points = new List<Point>(pairCount);
                for (var i = 0; i + 1 < pairCount * 2; i += 2)
                    points.Add(new Point(values[i] * CanvasSize, values[i + 1] * CanvasSize));
                if (points.Count == 0) return;

                if (points.Count == 1)
                {
                    var radius = Math.Max(thickness, 1.5) / 2;
                    var dot = new System.Windows.Shapes.Ellipse
                    {
                        Width = radius * 2,
                        Height = radius * 2,
                        Fill = brush
                    };
                    Canvas.SetLeft(dot, points[0].X - radius);
                    Canvas.SetTop(dot, points[0].Y - radius);
                    _innerCanvas.Children.Add(dot);
                    return;
                }

                _innerCanvas.Children.Add(new Polyline
                {
                    Points = new PointCollection(points),
                    Stroke = brush,
                    StrokeThickness = thickness,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round,
                    StrokeLineJoin = PenLineJoin.Round
                });
                break;
            }
        }
    }

    // ==================== 键盘 ====================

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        // 焦点在待提交文字框内时跳过对话框级处理（Enter/Esc 由其自身处理）
        if (_pendingTextBox != null &&
            (ReferenceEquals(e.Source, _pendingTextBox) || ReferenceEquals(Keyboard.FocusedElement, _pendingTextBox)))
        {
            base.OnPreviewKeyDown(e);
            return;
        }

        if (e.Key == Key.Escape)
        {
            if (_pendingTextBox != null)
            {
                CancelPendingText();   // 有待输入文字：仅取消文字
            }
            else
            {
                DialogResult = false;   // 视为取消关闭 → OnClosed 恢复入口快照
                Close();
            }
            e.Handled = true;
        }
        else if (e.KeyboardDevice.Modifiers == ModifierKeys.Control && e.Key == Key.Z)
        {
            Undo();
            e.Handled = true;
        }
        else if (e.KeyboardDevice.Modifiers == ModifierKeys.Control && e.Key == Key.Y)
        {
            Redo();
            e.Handled = true;
        }
        else if (e.Key == Key.Delete ||
                 (e.KeyboardDevice.Modifiers == ModifierKeys.Control && e.Key == Key.Delete))
        {
            ClearElements();
            e.Handled = true;
        }

        base.OnPreviewKeyDown(e);
    }

    // ==================== 工具方法 ====================

    /// <summary>按资源键取主题画刷（缺失时回退强调色）</summary>
    private static Brush FindThemeBrush(string key)
        => System.Windows.Application.Current?.TryFindResource(key) as Brush ?? ThemeHelper.AccentBrush;

    /// <summary>配置色画刷（解析失败回退 Lime，与预览一致）</summary>
    private Brush ConfigBrush()
    {
        try
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(_config.Color));
            brush.Freeze();
            return brush;
        }
        catch
        {
            return Brushes.Lime;
        }
    }

    /// <summary>逻辑点列 → 归一化点对（钳制 [0,1]、过滤非有限值、Path 点数上限）</summary>
    private static List<double> ToNormalizedPoints(List<Point> points)
    {
        var result = new List<double>(Math.Min(points.Count, MaxPathPoints) * 2);
        foreach (var p in points)
        {
            if (result.Count >= MaxPathPoints * 2) break;   // 点数上限：静默停止追加
            if (!double.IsFinite(p.X) || !double.IsFinite(p.Y)) continue;
            result.Add(Math.Clamp(p.X / CanvasSize, 0, 1));
            result.Add(Math.Clamp(p.Y / CanvasSize, 0, 1));
        }
        return result;
    }

    /// <summary>深拷贝列表（与 4 处配置复制点同款空值过滤：Points 为 null 的图元丢弃）</summary>
    private static List<CustomStroke> CloneList(List<CustomStroke>? source)
        => source?.Where(s => s?.Points != null).Select(s => s.Clone()).ToList() ?? new List<CustomStroke>();

    private static double Distance(Point a, Point b)
    {
        var dx = a.X - b.X;
        var dy = a.Y - b.Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }
}
