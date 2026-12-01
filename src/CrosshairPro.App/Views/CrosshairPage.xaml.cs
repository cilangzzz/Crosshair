using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using CrosshairPro.App.ViewModels;
using CrosshairPro.Core.Enums;
using CrosshairPro.Core.Models;

namespace CrosshairPro.App.Views;

/// <summary>
/// 准心配置页面
/// </summary>
public partial class CrosshairPage : UserControl
{
    private CrosshairViewModel? _viewModel;

    // Config.PropertyChanged 命名处理器：供 SetViewModel 重挂、OnUnloaded 退订复用。
    // 页面随标签导航重建，卸载时必须退订单例 Config 上的订阅，否则死页面处理器堆积泄漏
    private PropertyChangedEventHandler? _configPropertyChangedHandler;

    public CrosshairPage()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        SizeChanged += OnSizeChanged;

        DataContextChanged += (s, e) =>
        {
            if (e.NewValue is CrosshairViewModel vm)
                SetViewModel(vm);
        };
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        // 从 Window 的 DataContext 获取 MainViewModel，然后获取 CrosshairViewModel
        var window = Window.GetWindow(this);
        if (window?.DataContext is MainViewModel mainVm)
        {
            SetViewModel(mainVm.CrosshairViewModel);
        }
    }

    private void OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (_viewModel != null && IsLoaded)
        {
            RenderPreview();
        }
    }

    /// <summary>
    /// 设置 ViewModel 并初始化预览渲染
    /// </summary>
    public void SetViewModel(CrosshairViewModel viewModel)
    {
        // 设置 DataContext 以便 XAML 绑定生效
        DataContext = viewModel;

        // 移除旧的事件订阅
        if (_viewModel != null)
        {
            _viewModel.ConfigUpdated -= OnConfigUpdated;
        }

        _viewModel = viewModel;

        // 订阅配置更新事件
        _viewModel.ConfigUpdated += OnConfigUpdated;

        // 订阅配置属性变化（命名处理器，先移除旧订阅：页面随标签导航重建，匿名 lambda 会泄漏堆积死页面的处理器）
        if (_viewModel.Config != null)
        {
            _configPropertyChangedHandler ??= OnConfigPropertyChanged;
            _viewModel.Config.PropertyChanged -= _configPropertyChangedHandler;
            _viewModel.Config.PropertyChanged += _configPropertyChangedHandler;
        }

        // 初始渲染
        Dispatcher.BeginInvoke(RenderPreview, System.Windows.Threading.DispatcherPriority.Loaded);
    }

    /// <summary>
    /// Config.PropertyChanged 统一处理器：预览重绘。
    /// 画板编辑已迁移至 BrushEditorDialog（弹窗内实时提交，经本页订阅链刷新预览）
    /// </summary>
    private void OnConfigPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        Dispatcher.Invoke(RenderPreview);
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        // 页面随标签导航重建被替换后即成死页面：退订单例 ViewModel/Config 上的订阅，
        // 防止死页面处理器随导航次数堆积（每次配置变更都会触发死页面的重绘）
        if (_viewModel != null)
        {
            _viewModel.ConfigUpdated -= OnConfigUpdated;
            if (_viewModel.Config != null && _configPropertyChangedHandler != null)
            {
                _viewModel.Config.PropertyChanged -= _configPropertyChangedHandler;
            }
            _viewModel = null;
        }
    }

    private void OnConfigUpdated(object? sender, EventArgs e)
    {
        Dispatcher.Invoke(RenderPreview);
    }

    /// <summary>
    /// 渲染准心预览
    /// </summary>
    private void RenderPreview()
    {
        if (_viewModel?.Config == null)
            return;

        // 清空现有内容
        GridCanvas.Children.Clear();
        CrosshairCanvas.Children.Clear();

        // 渲染网格
        RenderGrid();

        // 渲染准心
        RenderCrosshair();
    }

    /// <summary>
    /// 渲染预览网格
    /// </summary>
    private void RenderGrid()
    {
        var canvas = GridCanvas;
        var width = canvas.ActualWidth > 0 ? canvas.ActualWidth : 300;
        var height = canvas.ActualHeight > 0 ? canvas.ActualHeight : 300;

        // 网格线颜色
        var gridBrush = new SolidColorBrush(Color.FromArgb(30, 255, 255, 255));

        // 横线
        for (int i = 0; i <= 6; i++)
        {
            var y = height * i / 6;
            canvas.Children.Add(new System.Windows.Shapes.Line
            {
                X1 = 0, Y1 = y,
                X2 = width, Y2 = y,
                Stroke = gridBrush,
                StrokeThickness = i == 3 ? 1 : 0.5
            });
        }

        // 竖线
        for (int i = 0; i <= 6; i++)
        {
            var x = width * i / 6;
            canvas.Children.Add(new System.Windows.Shapes.Line
            {
                X1 = x, Y1 = 0,
                X2 = x, Y2 = height,
                Stroke = gridBrush,
                StrokeThickness = i == 3 ? 1 : 0.5
            });
        }
    }

    /// <summary>
    /// 渲染准心预览
    /// </summary>
    private void RenderCrosshair()
    {
        if (_viewModel?.Config == null) return;

        var canvas = CrosshairCanvas;
        var width = canvas.ActualWidth > 0 ? canvas.ActualWidth : 300;
        var height = canvas.ActualHeight > 0 ? canvas.ActualHeight : 300;
        var cx = width / 2;
        var cy = height / 2;

        var config = _viewModel.Config;

        // 预览侧应用旋转（与 OverlayWindow 覆盖层的画布 RenderTransform 行为一致；
        // 0° 清除变换避免残留上次角度）
        canvas.RenderTransform = config.Rotation == 0
            ? null
            : new RotateTransform(config.Rotation, cx, cy);

        // 解析颜色
        Color baseColor;
        try
        {
            baseColor = (Color)ColorConverter.ConvertFromString(config.Color);
        }
        catch
        {
            baseColor = Colors.Lime;
        }

        // 应用亮度
        var brightness = config.Brightness / 100.0;
        var color = Color.FromRgb(
            (byte)Math.Min(255, baseColor.R * brightness),
            (byte)Math.Min(255, baseColor.G * brightness),
            (byte)Math.Min(255, baseColor.B * brightness));
        var brush = new SolidColorBrush(color);

        var opacity = config.Opacity / 100.0;
        var size = config.Size;
        var gap = config.Gap;
        var thick = config.Thickness;
        var halfSize = size / 2;
        var halfGap = gap / 2;

        // 渲染中心点（非 Dot/Custom 样式时；Custom 由图元自绘，不叠加强制中心点）
        if (config.CenterSize > 0 &&
            config.Style != CrosshairStyle.Dot &&
            config.Style != CrosshairStyle.Custom)
        {
            var dot = new System.Windows.Shapes.Ellipse
            {
                Width = config.CenterSize,
                Height = config.CenterSize,
                Fill = brush,
                Opacity = opacity
            };
            Canvas.SetLeft(dot, cx - config.CenterSize / 2);
            Canvas.SetTop(dot, cy - config.CenterSize / 2);
            canvas.Children.Add(dot);
        }

        // 根据样式渲染
        switch (config.Style)
        {
            case CrosshairStyle.Cross:
                DrawLine(canvas, cx - halfSize, cy, cx - halfGap, cy, brush, thick, opacity);
                DrawLine(canvas, cx + halfGap, cy, cx + halfSize, cy, brush, thick, opacity);
                DrawLine(canvas, cx, cy - halfSize, cx, cy - halfGap, brush, thick, opacity);
                DrawLine(canvas, cx, cy + halfGap, cx, cy + halfSize, brush, thick, opacity);
                break;

            case CrosshairStyle.Dot:
                var dot = new System.Windows.Shapes.Ellipse
                {
                    Width = config.Size,
                    Height = config.Size,
                    Fill = brush,
                    Opacity = opacity
                };
                Canvas.SetLeft(dot, cx - config.Size / 2);
                Canvas.SetTop(dot, cy - config.Size / 2);
                canvas.Children.Add(dot);
                break;

            case CrosshairStyle.Circle:
                var circle = new System.Windows.Shapes.Ellipse
                {
                    Width = config.Size,
                    Height = config.Size,
                    Stroke = brush,
                    StrokeThickness = config.Thickness,
                    Opacity = opacity
                };
                Canvas.SetLeft(circle, cx - config.Size / 2);
                Canvas.SetTop(circle, cy - config.Size / 2);
                canvas.Children.Add(circle);
                break;

            case CrosshairStyle.TShape:
                DrawLine(canvas, cx - halfSize, cy, cx + halfSize, cy, brush, thick, opacity);
                DrawLine(canvas, cx, cy, cx, cy - halfSize, brush, thick, opacity);
                break;

            case CrosshairStyle.XShape:
                var off = halfGap * 0.707;
                var len = halfSize * 0.707;
                DrawLine(canvas, cx - halfSize, cy - halfSize, cx - off, cy - off, brush, thick, opacity);
                DrawLine(canvas, cx + off, cy + off, cx + halfSize, cy + halfSize, brush, thick, opacity);
                DrawLine(canvas, cx + halfSize, cy - halfSize, cx + off, cy - off, brush, thick, opacity);
                DrawLine(canvas, cx - off, cy + off, cx - halfSize, cy + halfSize, brush, thick, opacity);
                break;

            case CrosshairStyle.CustomImage:
                // 图片样式暂时用十字代替
                DrawLine(canvas, cx - halfSize, cy, cx - halfGap, cy, brush, thick, opacity);
                DrawLine(canvas, cx + halfGap, cy, cx + halfSize, cy, brush, thick, opacity);
                DrawLine(canvas, cx, cy - halfSize, cx, cy - halfGap, brush, thick, opacity);
                DrawLine(canvas, cx, cy + halfGap, cx, cy + halfSize, brush, thick, opacity);
                break;

            case CrosshairStyle.Custom:
                // 渲染真实图元；空数据不渲染任何内容（与 OverlayWindow 行为一致，不回退十字）
                DrawStrokes(canvas, config, cx, cy, brush, opacity);
                break;
        }
    }

    private void DrawLine(Canvas canvas, double x1, double y1, double x2, double y2, Brush brush, double thickness, double opacity)
    {
        canvas.Children.Add(new System.Windows.Shapes.Line
        {
            X1 = x1, Y1 = y1,
            X2 = x2, Y2 = y2,
            Stroke = brush,
            StrokeThickness = thickness,
            Opacity = opacity,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round
        });
    }

    /// <summary>
    /// 绘制自定义图元预览（Style=Custom）。空/畸形数据不渲染且不抛异常
    /// </summary>
    private void DrawStrokes(Canvas canvas, CrosshairConfig config, double cx, double cy, Brush brush, double opacity)
    {
        var strokes = config.CustomStrokes;
        if (strokes == null || strokes.Count == 0)
            return;

        var size = config.Size;
        var hasOutline = config.Effects.Outline.Enabled;
        var outlineThickness = config.Effects.Outline.Thickness;

        foreach (var stroke in strokes)
        {
            if (stroke?.Points == null || stroke.Points.Count == 0)
                continue;

            // 归一化坐标 → 预览画布绝对坐标：过滤非有限值、截断到 0..1、丢弃末尾多余的奇数个值
            var pairCount = stroke.Points.Count / 2;
            var points = new List<Point>(pairCount);
            for (var i = 0; i + 1 < pairCount * 2; i += 2)
            {
                var nx = stroke.Points[i];
                var ny = stroke.Points[i + 1];
                if (!double.IsFinite(nx) || !double.IsFinite(ny))
                    continue;
                points.Add(new Point(
                    cx + (Math.Clamp(nx, 0, 1) - 0.5) * size,
                    cy + (Math.Clamp(ny, 0, 1) - 0.5) * size));
            }

            if (points.Count == 0)
                continue;

            // 图元宽度钳制到编辑器写路径同款范围（畸形值 0/负数/±Infinity 静默归一，
            // 防止 Shape 尺寸非法值在渲染中途抛异常）
            var strokeWidth = double.IsFinite(stroke.Width) ? Math.Clamp(stroke.Width, 0.002, 0.25) : 0.02;
            var thickness = Math.Max(strokeWidth * size, 0.75);

            switch (stroke.ShapeType)
            {
                case CustomShapeType.Rectangle:
                    DrawRectElement(canvas, points, thickness, brush, hasOutline, outlineThickness, opacity);
                    continue;

                case CustomShapeType.Ellipse:
                    DrawEllipseElement(canvas, points, thickness, brush, hasOutline, outlineThickness, opacity);
                    continue;

                case CustomShapeType.Text:
                    DrawTextElement(canvas, stroke, points, size, brush, opacity);
                    continue;
            }

            // ==== Path（折线/单点圆点）：v1 逻辑保持不变 ====

            // 单点笔画：绘制圆点（直径 = max(Width*Size, 1.5)），描边与覆盖层 AddDot 一致
            if (points.Count == 1)
            {
                var radius = Math.Max(strokeWidth * size, 1.5) / 2;

                if (hasOutline)
                {
                    var outline = new System.Windows.Shapes.Ellipse
                    {
                        Width = radius * 2 + outlineThickness * 2,
                        Height = radius * 2 + outlineThickness * 2,
                        Stroke = Brushes.Black,
                        StrokeThickness = outlineThickness,
                        Opacity = opacity
                    };
                    Canvas.SetLeft(outline, points[0].X - radius - outlineThickness);
                    Canvas.SetTop(outline, points[0].Y - radius - outlineThickness);
                    canvas.Children.Add(outline);
                }

                var dot = new System.Windows.Shapes.Ellipse
                {
                    Width = radius * 2,
                    Height = radius * 2,
                    Fill = brush,
                    Opacity = opacity
                };
                Canvas.SetLeft(dot, points[0].X - radius);
                Canvas.SetTop(dot, points[0].Y - radius);
                canvas.Children.Add(dot);
                continue;
            }

            var pointCollection = new PointCollection(points);
            pointCollection.Freeze();

            // 描边底层：先画加粗轮廓线（圆头端帽/圆角拐点与主线一致）
            if (hasOutline)
            {
                canvas.Children.Add(new System.Windows.Shapes.Polyline
                {
                    Points = pointCollection,
                    Stroke = Brushes.Black,
                    StrokeThickness = thickness + outlineThickness * 2,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round,
                    StrokeLineJoin = PenLineJoin.Round,
                    Opacity = opacity
                });
            }

            // 主笔画
            canvas.Children.Add(new System.Windows.Shapes.Polyline
            {
                Points = pointCollection,
                Stroke = brush,
                StrokeThickness = thickness,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                StrokeLineJoin = PenLineJoin.Round,
                Opacity = opacity
            });
        }
    }

    /// <summary>
    /// 矩形图元：两点=包围盒对角，仅描边无填充。描边底层为同几何加粗描边（画在下层），与折线路径一致
    /// </summary>
    private static void DrawRectElement(Canvas canvas, List<Point> points, double thickness, Brush brush,
        bool hasOutline, double outlineThickness, double opacity)
    {
        if (points.Count < 2) return;

        var x = Math.Min(points[0].X, points[1].X);
        var y = Math.Min(points[0].Y, points[1].Y);
        var w = Math.Abs(points[0].X - points[1].X);
        var h = Math.Abs(points[0].Y - points[1].Y);
        // 退化（零尺寸）静默跳过
        if (w <= 0 || h <= 0 || !double.IsFinite(w) || !double.IsFinite(h))
            return;

        if (hasOutline)
        {
            var outline = new System.Windows.Shapes.Rectangle
            {
                Width = w,
                Height = h,
                Stroke = Brushes.Black,
                StrokeThickness = thickness + outlineThickness * 2,
                Opacity = opacity
            };
            Canvas.SetLeft(outline, x);
            Canvas.SetTop(outline, y);
            canvas.Children.Add(outline);
        }

        var rect = new System.Windows.Shapes.Rectangle
        {
            Width = w,
            Height = h,
            Stroke = brush,
            StrokeThickness = thickness,
            Fill = null,
            Opacity = opacity
        };
        Canvas.SetLeft(rect, x);
        Canvas.SetTop(rect, y);
        canvas.Children.Add(rect);
    }

    /// <summary>
    /// 椭圆图元：两点=包围盒对角，仅描边无填充。WPF 描边居中于包围盒边缘，
    /// StrokeThickness 大于半径时形状会溢出包围盒（可接受，见 Services/pitfalls.md）
    /// </summary>
    private static void DrawEllipseElement(Canvas canvas, List<Point> points, double thickness, Brush brush,
        bool hasOutline, double outlineThickness, double opacity)
    {
        if (points.Count < 2) return;

        var x = Math.Min(points[0].X, points[1].X);
        var y = Math.Min(points[0].Y, points[1].Y);
        var w = Math.Abs(points[0].X - points[1].X);
        var h = Math.Abs(points[0].Y - points[1].Y);
        // 退化（零尺寸）静默跳过
        if (w <= 0 || h <= 0 || !double.IsFinite(w) || !double.IsFinite(h))
            return;

        if (hasOutline)
        {
            var outline = new System.Windows.Shapes.Ellipse
            {
                Width = w,
                Height = h,
                Stroke = Brushes.Black,
                StrokeThickness = thickness + outlineThickness * 2,
                Opacity = opacity
            };
            Canvas.SetLeft(outline, x);
            Canvas.SetTop(outline, y);
            canvas.Children.Add(outline);
        }

        var ellipse = new System.Windows.Shapes.Ellipse
        {
            Width = w,
            Height = h,
            Stroke = brush,
            StrokeThickness = thickness,
            Fill = null,
            Opacity = opacity
        };
        Canvas.SetLeft(ellipse, x);
        Canvas.SetTop(ellipse, y);
        canvas.Children.Add(ellipse);
    }

    /// <summary>
    /// 文字图元：1 个锚点 = 文字布局左上角。无描边底层（文字效果暂缓的既定决策）
    /// </summary>
    private static void DrawTextElement(Canvas canvas, CustomStroke stroke, List<Point> points, double size,
        Brush brush, double opacity)
    {
        if (points.Count < 1) return;

        // 单行防御：剥离换行；空文字静默跳过
        var text = stroke.Text?.Replace("\r", "").Replace("\n", "");
        if (string.IsNullOrEmpty(text))
            return;

        var fontSize = double.IsFinite(stroke.FontSize) ? Math.Clamp(stroke.FontSize, 0.005, 0.3) : 0.03;

        var textBlock = new TextBlock
        {
            Text = text,
            FontFamily = new FontFamily("Segoe UI"),
            FontSize = Math.Max(fontSize * size, 8),   // 可读性下限 8px（三渲染路径一致的既定决策）
            Foreground = brush,
            Opacity = opacity
        };
        Canvas.SetLeft(textBlock, points[0].X);
        Canvas.SetTop(textBlock, points[0].Y);
        canvas.Children.Add(textBlock);
    }

    /// <summary>
    /// 打开多工具画板编辑对话框（Style=Custom 面板按钮）。
    /// 编辑实时提交到 Config；取消/X/Alt+F4 关闭由对话框自行恢复入口快照
    /// </summary>
    private void OpenCanvas_Click(object sender, RoutedEventArgs e)
    {
        if (_viewModel?.Config == null) return;

        var dialog = new BrushEditorDialog(_viewModel.Config);
        dialog.ShowDialog(Window.GetWindow(this));
    }

    /// <summary>
    /// 自定义颜色点击处理
    /// </summary>
    private void CustomColor_Click(object sender, RoutedEventArgs e)
    {
        if (_viewModel?.Config == null) return;

        var dialog = new System.Windows.Forms.ColorDialog();
        try
        {
            var c = (Color)ColorConverter.ConvertFromString(_viewModel.Config.Color);
            dialog.Color = System.Drawing.Color.FromArgb(c.R, c.G, c.B);
        }
        catch { }

        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
        {
            var color = dialog.Color;
            _viewModel.Config.Color = $"#{color.R:X2}{color.G:X2}{color.B:X2}";
        }
    }
}
