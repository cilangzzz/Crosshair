using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using CrosshairPro.Core.Enums;
using CrosshairPro.Core.Models;

namespace CrosshairPro.App.Views;

/// <summary>
/// 准心覆盖窗口 - 透明置顶窗口，使用 WPF Shape 元素渲染准心
/// </summary>
public sealed class OverlayWindow : Window
{
    private readonly Canvas _canvas;
    private readonly CrosshairConfig _config;
    private bool _isVisible = true;
    private IntPtr _hwnd;

    // Win32 constants
    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_TRANSPARENT = 0x00000020;
    private const int WS_EX_TOOLWINDOW = 0x00000080;

    [DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hwnd, int index);

    [DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);

    public event EventHandler? CrosshairVisibilityChanged;
    public bool IsCrosshairVisible => _isVisible;

    public OverlayWindow()
    {
        _config = new CrosshairConfig();
        _canvas = new Canvas { Background = Brushes.Transparent };

        // 窗口设置
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Focusable = false;
        IsHitTestVisible = false;

        Left = 0;
        Top = 0;
        Width = SystemParameters.PrimaryScreenWidth;
        Height = SystemParameters.PrimaryScreenHeight;
        Title = "CrosshairPro Overlay";

        Content = _canvas;

        // 窗口加载完成后设置 Win32 属性并初始渲染
        SourceInitialized += (s, e) =>
        {
            _hwnd = new WindowInteropHelper(this).Handle;

            // 设置扩展样式：鼠标穿透 + 工具窗口（不影响游戏光标）
            // 注意：不加 WS_EX_LAYERED，WPF 的 AllowsTransparency 已经处理了分层窗口
            int exStyle = GetWindowLong(_hwnd, GWL_EXSTYLE);
            SetWindowLong(_hwnd, GWL_EXSTYLE,
                exStyle | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW);
        };

        Loaded += (s, e) => RenderCrosshair();

        // Config 内部任何属性变化 → 重绘
        _config.PropertyChanged += (s, e) => RenderCrosshair();
        _config.Effects.PropertyChanged += (s, e) => RenderCrosshair();
        _config.Effects.Outline.PropertyChanged += (s, e) => RenderCrosshair();
        _config.Effects.Shadow.PropertyChanged += (s, e) => RenderCrosshair();
    }

    /// <summary>
    /// 更新准心配置
    /// </summary>
    public void UpdateConfig(CrosshairConfig config)
    {
        _config.CopyFrom(config);
    }

    /// <summary>
    /// 显示/隐藏准心
    /// </summary>
    public void ToggleVisibility()
    {
        _isVisible = !_isVisible;
        Visibility = _isVisible ? Visibility.Visible : Visibility.Hidden;
        // 重新显示时补一次渲染：隐藏期间提交的编辑虽触发 RenderCrosshair，但其在不可见时早退，
        // 若不补绘，切回显示会出现空覆盖层
        if (_isVisible)
            RenderCrosshair();
        CrosshairVisibilityChanged?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        RenderCrosshair();
    }

    /// <summary>
    /// 用 WPF Shape 元素绘制准心（分层窗口中可靠显示）
    /// </summary>
    private void RenderCrosshair()
    {
        _canvas.Children.Clear();

        if (!_isVisible) return;

        double cx = Width / 2;
        double cy = Height / 2;

        // 旋转：对画布整体施加 RenderTransform（与预览 CrosshairCanvas 行为一致；0° 清除变换避免残留）
        _canvas.RenderTransform = _config.Rotation == 0
            ? null
            : new RotateTransform(_config.Rotation, cx, cy);

        // 亮度：调整颜色明暗（100=原色，0=黑色，200=白色）
        var baseColor = (Color)ColorConverter.ConvertFromString(_config.Color);
        var color = ApplyBrightness(baseColor, _config.Brightness);
        var brush = new SolidColorBrush(color);
        brush.Freeze();

        // 透明度：在每个 Shape 上单独设置（Canvas.Opacity 在 AllowsTransparency 窗口中会导致整个窗口不可见）
        double shapeOpacity = _config.Opacity / 100.0;

        var outlineBrush = Brushes.Black;
        bool hasOutline = _config.Effects.Outline.Enabled;

        double size = _config.Size;
        double gap = _config.Gap;
        double thick = _config.Thickness;
        double halfSize = size / 2;
        double halfGap = gap / 2;

        // 中心点（Dot 样式自带中心、Custom 样式由图元自绘，不叠加强制中心点）
        if (_config.CenterSize > 0 &&
            _config.Style != CrosshairStyle.Dot &&
            _config.Style != CrosshairStyle.Custom)
        {
            AddDot(cx, cy, _config.CenterSize / 2.0, brush, hasOutline, outlineBrush, shapeOpacity);
        }

        switch (_config.Style)
        {
            case CrosshairStyle.Cross:
                AddLine(cx, cy - halfGap, cx, cy - halfGap - halfSize, brush, thick, hasOutline, outlineBrush, shapeOpacity);
                AddLine(cx, cy + halfGap, cx, cy + halfGap + halfSize, brush, thick, hasOutline, outlineBrush, shapeOpacity);
                AddLine(cx - halfGap, cy, cx - halfGap - halfSize, cy, brush, thick, hasOutline, outlineBrush, shapeOpacity);
                AddLine(cx + halfGap, cy, cx + halfGap + halfSize, cy, brush, thick, hasOutline, outlineBrush, shapeOpacity);
                break;

            case CrosshairStyle.Dot:
                AddDot(cx, cy, _config.CenterSize > 0 ? _config.CenterSize / 2.0 : 4, brush, hasOutline, outlineBrush, shapeOpacity);
                break;

            case CrosshairStyle.Circle:
                AddCircle(cx, cy, halfSize, brush, thick, hasOutline, outlineBrush, shapeOpacity);
                break;

            case CrosshairStyle.TShape:
                // 倒T形：竖线朝下（FPS标准，不遮挡目标上方）
                AddLine(cx, cy + halfGap, cx, cy + halfGap + halfSize, brush, thick, hasOutline, outlineBrush, shapeOpacity);
                AddLine(cx - halfGap - halfSize, cy, cx + halfGap + halfSize, cy, brush, thick, hasOutline, outlineBrush, shapeOpacity);
                break;

            case CrosshairStyle.XShape:
                double off = halfGap * 0.707;
                double len = halfSize * 0.707;
                AddLine(cx - off, cy - off, cx - off - len, cy - off - len, brush, thick, hasOutline, outlineBrush, shapeOpacity);
                AddLine(cx + off, cy - off, cx + off + len, cy - off - len, brush, thick, hasOutline, outlineBrush, shapeOpacity);
                AddLine(cx - off, cy + off, cx - off - len, cy + off + len, brush, thick, hasOutline, outlineBrush, shapeOpacity);
                AddLine(cx + off, cy + off, cx + off + len, cy + off + len, brush, thick, hasOutline, outlineBrush, shapeOpacity);
                break;

            case CrosshairStyle.CustomImage:
                if (!string.IsNullOrEmpty(_config.CustomImagePath) && File.Exists(_config.CustomImagePath))
                {
                    AddImage(cx, cy, _config.CustomImagePath, size, shapeOpacity);
                }
                else
                {
                    // 未设置图片时回退到十字
                    AddLine(cx, cy - halfGap, cx, cy - halfGap - halfSize, brush, thick, hasOutline, outlineBrush, shapeOpacity);
                    AddLine(cx, cy + halfGap, cx, cy + halfGap + halfSize, brush, thick, hasOutline, outlineBrush, shapeOpacity);
                    AddLine(cx - halfGap, cy, cx - halfGap - halfSize, cy, brush, thick, hasOutline, outlineBrush, shapeOpacity);
                    AddLine(cx + halfGap, cy, cx + halfGap + halfSize, cy, brush, thick, hasOutline, outlineBrush, shapeOpacity);
                }
                break;

            case CrosshairStyle.Custom:
                // 空图元数据不渲染任何内容（不回退到十字，有意为之）
                AddStrokes(cx, cy, size, brush, hasOutline, outlineBrush, shapeOpacity);
                break;
        }
    }

    private void AddLine(double x1, double y1, double x2, double y2, Brush brush, double thick, bool hasOutline, Brush outlineBrush, double opacity)
    {
        if (hasOutline)
        {
            _canvas.Children.Add(new Line
            {
                X1 = x1, Y1 = y1, X2 = x2, Y2 = y2,
                Stroke = outlineBrush,
                StrokeThickness = thick + _config.Effects.Outline.Thickness * 2,
                StrokeStartLineCap = PenLineCap.Flat,
                StrokeEndLineCap = PenLineCap.Flat,
                Opacity = opacity
            });
        }
        _canvas.Children.Add(new Line
        {
            X1 = x1, Y1 = y1, X2 = x2, Y2 = y2,
            Stroke = brush,
            StrokeThickness = thick,
            StrokeStartLineCap = PenLineCap.Flat,
            StrokeEndLineCap = PenLineCap.Flat,
            Opacity = opacity
        });
    }

    private void AddDot(double cx, double cy, double radius, Brush brush, bool hasOutline, Brush outlineBrush, double opacity)
    {
        if (hasOutline)
        {
            _canvas.Children.Add(new Ellipse
            {
                Width = radius * 2 + _config.Effects.Outline.Thickness * 2,
                Height = radius * 2 + _config.Effects.Outline.Thickness * 2,
                Stroke = outlineBrush,
                StrokeThickness = _config.Effects.Outline.Thickness,
                Margin = new Thickness(cx - radius - _config.Effects.Outline.Thickness,
                                       cy - radius - _config.Effects.Outline.Thickness, 0, 0),
                Opacity = opacity
            });
        }
        _canvas.Children.Add(new Ellipse
        {
            Width = radius * 2,
            Height = radius * 2,
            Fill = brush,
            Margin = new Thickness(cx - radius, cy - radius, 0, 0),
            Opacity = opacity
        });
    }

    private void AddCircle(double cx, double cy, double radius, Brush brush, double thick, bool hasOutline, Brush outlineBrush, double opacity)
    {
        if (hasOutline)
        {
            _canvas.Children.Add(new Ellipse
            {
                Width = radius * 2 + _config.Effects.Outline.Thickness * 2,
                Height = radius * 2 + _config.Effects.Outline.Thickness * 2,
                Stroke = outlineBrush,
                StrokeThickness = thick + _config.Effects.Outline.Thickness * 2,
                Margin = new Thickness(cx - radius - _config.Effects.Outline.Thickness,
                                       cy - radius - _config.Effects.Outline.Thickness, 0, 0),
                Opacity = opacity
            });
        }
        _canvas.Children.Add(new Ellipse
        {
            Width = radius * 2,
            Height = radius * 2,
            Stroke = brush,
            StrokeThickness = thick,
            Margin = new Thickness(cx - radius, cy - radius, 0, 0),
            Opacity = opacity
        });
    }

    private void AddImage(double cx, double cy, string path, double size, double opacity)
    {
        try
        {
            var bitmap = new System.Windows.Media.Imaging.BitmapImage();
            bitmap.BeginInit();
            bitmap.UriSource = new Uri(path, UriKind.Absolute);
            bitmap.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
            bitmap.EndInit();
            bitmap.Freeze();

            double scale = size / Math.Max(bitmap.PixelWidth, bitmap.PixelHeight);
            double w = bitmap.PixelWidth * scale;
            double h = bitmap.PixelHeight * scale;

            var image = new System.Windows.Controls.Image
            {
                Source = bitmap,
                Width = w,
                Height = h,
                Opacity = opacity
            };

            Canvas.SetLeft(image, cx - w / 2);
            Canvas.SetTop(image, cy - h / 2);
            _canvas.Children.Add(image);
        }
        catch
        {
            // 图片加载失败时回退到十字
            var brush = new SolidColorBrush(Colors.Red);
            brush.Freeze();
            AddLine(cx - 10, cy, cx + 10, cy, brush, 2, false, Brushes.Black, opacity);
            AddLine(cx, cy - 10, cx, cy + 10, brush, 2, false, Brushes.Black, opacity);
        }
    }

    /// <summary>
    /// 绘制自定义图元（Style=Custom）。空/畸形数据不渲染且不抛异常
    /// </summary>
    private void AddStrokes(double cx, double cy, double size, Brush brush, bool hasOutline, Brush outlineBrush, double opacity)
    {
        var strokes = _config.CustomStrokes;
        if (strokes == null || strokes.Count == 0)
            return;

        foreach (var stroke in strokes)
        {
            if (stroke?.Points == null || stroke.Points.Count == 0)
                continue;

            // 归一化坐标 → 画布绝对坐标：过滤非有限值、截断到 0..1、丢弃末尾多余的奇数个值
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
                    AddRectElement(points, thickness, brush, hasOutline, outlineBrush, opacity);
                    continue;

                case CustomShapeType.Ellipse:
                    AddEllipseElement(points, thickness, brush, hasOutline, outlineBrush, opacity);
                    continue;

                case CustomShapeType.Text:
                    AddTextElement(stroke, points, size, brush, opacity);
                    continue;
            }

            // ==== Path（折线/单点圆点）：v1 逻辑保持不变 ====

            // 单点笔画：绘制圆点（直径 = max(Width*Size, 1.5)），描边底层同 AddDot
            if (points.Count == 1)
            {
                var radius = Math.Max(strokeWidth * size, 1.5) / 2;
                AddDot(points[0].X, points[0].Y, radius, brush, hasOutline, outlineBrush, opacity);
                continue;
            }

            var pointCollection = new PointCollection(points);
            pointCollection.Freeze();

            // 描边底层：先画加粗轮廓线（圆头端帽/圆角拐点与主线一致）
            if (hasOutline)
            {
                _canvas.Children.Add(new Polyline
                {
                    Points = pointCollection,
                    Stroke = outlineBrush,
                    StrokeThickness = thickness + _config.Effects.Outline.Thickness * 2,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round,
                    StrokeLineJoin = PenLineJoin.Round,
                    Opacity = opacity
                });
            }

            // 主笔画
            _canvas.Children.Add(new Polyline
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
    private void AddRectElement(List<Point> points, double thickness, Brush brush, bool hasOutline, Brush outlineBrush, double opacity)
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
            var outline = new Rectangle
            {
                Width = w,
                Height = h,
                Stroke = outlineBrush,
                StrokeThickness = thickness + _config.Effects.Outline.Thickness * 2,
                Opacity = opacity
            };
            Canvas.SetLeft(outline, x);
            Canvas.SetTop(outline, y);
            _canvas.Children.Add(outline);
        }

        var rect = new Rectangle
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
        _canvas.Children.Add(rect);
    }

    /// <summary>
    /// 椭圆图元：两点=包围盒对角（中心=中点，半径=半宽/半高），仅描边无填充。
    /// WPF 描边居中于包围盒边缘，StrokeThickness 大于半径时形状会溢出包围盒（可接受，见 Services/pitfalls.md）
    /// </summary>
    private void AddEllipseElement(List<Point> points, double thickness, Brush brush, bool hasOutline, Brush outlineBrush, double opacity)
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
            var outline = new Ellipse
            {
                Width = w,
                Height = h,
                Stroke = outlineBrush,
                StrokeThickness = thickness + _config.Effects.Outline.Thickness * 2,
                Opacity = opacity
            };
            Canvas.SetLeft(outline, x);
            Canvas.SetTop(outline, y);
            _canvas.Children.Add(outline);
        }

        var ellipse = new Ellipse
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
        _canvas.Children.Add(ellipse);
    }

    /// <summary>
    /// 文字图元：1 个锚点 = 文字布局左上角。无描边底层（文字效果暂缓的既定决策）
    /// </summary>
    private void AddTextElement(CustomStroke stroke, List<Point> points, double size, Brush brush, double opacity)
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
        _canvas.Children.Add(textBlock);
    }

    /// <summary>
    /// 应用亮度：100=原色，0=全黑，200=全白
    /// </summary>
    private static Color ApplyBrightness(Color color, int brightness)
    {
        double factor = brightness / 100.0;
        return Color.FromRgb(
            (byte)Math.Min(255, color.R * factor),
            (byte)Math.Min(255, color.G * factor),
            (byte)Math.Min(255, color.B * factor));
    }
}
