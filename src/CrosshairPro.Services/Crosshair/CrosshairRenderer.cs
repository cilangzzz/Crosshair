using System.Globalization;
using System.Windows.Media.Imaging;
using System.IO;
using System.Windows;
using System.Windows.Media;
using CrosshairPro.Core.Enums;
using CrosshairPro.Core.Interfaces;
using CrosshairPro.Core.Models;

namespace CrosshairPro.Services.Crosshair;

/// <summary>
/// 准心渲染器 - 核心渲染引擎
/// </summary>
public sealed class CrosshairRenderer : ICrosshairRenderer
{
    private readonly Dictionary<string, Pen> _penCache = new();
    private readonly Dictionary<string, Brush> _brushCache = new();
    private readonly Dictionary<string, Geometry> _geometryCache = new();

    public event EventHandler<RenderCompletedEventArgs>? RenderCompleted;

    /// <summary>
    /// 渲染准心
    /// </summary>
    public void Render(object drawingContext, CrosshairConfig config, double width, double height)
        => Render(drawingContext, config, width, height, null);

    /// <summary>
    /// 渲染准心（hostVisual 提供时按其 DPI 计算 FormattedText 的 pixelsPerDip，供文字图元使用）
    /// </summary>
    public void Render(object drawingContext, CrosshairConfig config, double width, double height, Visual? hostVisual = null)
    {
        var dc = (DrawingContext)drawingContext;
        var center = new Point(width / 2, height / 2);

        // 应用位置偏移
        center = new Point(
            center.X + config.Display.PositionX,
            center.Y + config.Display.PositionY);

        // 应用旋转
        if (config.Rotation != 0)
        {
            var rotateTransform = new RotateTransform(config.Rotation, center.X, center.Y);
            dc.PushTransform(rotateTransform);
        }

        // 根据样式渲染
        switch (config.Style)
        {
            case CrosshairStyle.Cross:
                RenderCross(dc, center, config);
                break;
            case CrosshairStyle.Dot:
                RenderDot(dc, center, config);
                break;
            case CrosshairStyle.Circle:
                RenderCircle(dc, center, config);
                break;
            case CrosshairStyle.TShape:
                RenderTShape(dc, center, config);
                break;
            case CrosshairStyle.XShape:
                RenderXShape(dc, center, config);
                break;
            case CrosshairStyle.CustomImage:
                RenderCustomImage(dc, center, config, width, height);
                break;
            case CrosshairStyle.Custom:
                RenderCustom(dc, center, config, hostVisual);
                break;
        }

        // 恢复变换
        if (config.Rotation != 0)
        {
            dc.Pop();
        }

        RenderCompleted?.Invoke(this, new RenderCompletedEventArgs
        {
            Success = true,
            RenderTimeMs = 0
        });
    }

    /// <summary>
    /// 渲染十字准心
    /// </summary>
    private void RenderCross(DrawingContext dc, Point center, CrosshairConfig config)
    {
        var pen = GetOrCreatePen(config.Color, config.Thickness, config.Opacity);
        var halfLength = config.Size / 2.0;
        var halfGap = config.Gap / 2.0;

        // 四条线：上、下、左、右
        var lines = new (Point Start, Point End)[]
        {
            (new Point(center.X, center.Y - halfGap), new Point(center.X, center.Y - halfGap - halfLength)), // 上
            (new Point(center.X, center.Y + halfGap), new Point(center.X, center.Y + halfGap + halfLength)), // 下
            (new Point(center.X - halfGap, center.Y), new Point(center.X - halfGap - halfLength, center.Y)), // 左
            (new Point(center.X + halfGap, center.Y), new Point(center.X + halfGap + halfLength, center.Y))  // 右
        };

        foreach (var (start, end) in lines)
        {
            // 绘制阴影
            if (config.Effects.Shadow.Enabled)
            {
                var shadowPen = GetOrCreatePen(config.Effects.Shadow.Color, config.Thickness, config.Opacity * 0.5);
                var offset = new Vector(config.Effects.Shadow.OffsetX, config.Effects.Shadow.OffsetY);
                dc.DrawLine(shadowPen, start + offset, end + offset);
            }

            // 绘制描边
            if (config.Effects.Outline.Enabled)
            {
                var outlinePen = GetOrCreatePen(config.Effects.Outline.Color, config.Thickness + config.Effects.Outline.Thickness * 2, config.Opacity);
                dc.DrawLine(outlinePen, start, end);
            }

            // 绘制主线
            dc.DrawLine(pen, start, end);
        }
    }

    /// <summary>
    /// 渲染点状准心
    /// </summary>
    private void RenderDot(DrawingContext dc, Point center, CrosshairConfig config)
    {
        var brush = GetOrCreateBrush(config.Color, config.Opacity);
        var radius = config.CenterSize / 2.0;

        // 阴影
        if (config.Effects.Shadow.Enabled)
        {
            var shadowBrush = GetOrCreateBrush(config.Effects.Shadow.Color, config.Opacity * 0.5);
            var offset = new Vector(config.Effects.Shadow.OffsetX, config.Effects.Shadow.OffsetY);
            dc.DrawEllipse(shadowBrush, null, center + offset, radius, radius);
        }

        // 描边
        if (config.Effects.Outline.Enabled)
        {
            var outlinePen = GetOrCreatePen(config.Effects.Outline.Color, config.Effects.Outline.Thickness, config.Opacity);
            dc.DrawEllipse(null, outlinePen, center, radius + config.Effects.Outline.Thickness, radius + config.Effects.Outline.Thickness);
        }

        // 填充
        dc.DrawEllipse(brush, null, center, radius, radius);
    }

    /// <summary>
    /// 渲染圆形准心
    /// </summary>
    private void RenderCircle(DrawingContext dc, Point center, CrosshairConfig config)
    {
        var pen = GetOrCreatePen(config.Color, config.Thickness, config.Opacity);
        var radius = config.Size / 2.0;

        // 阴影
        if (config.Effects.Shadow.Enabled)
        {
            var shadowPen = GetOrCreatePen(config.Effects.Shadow.Color, config.Thickness, config.Opacity * 0.5);
            var offset = new Vector(config.Effects.Shadow.OffsetX, config.Effects.Shadow.OffsetY);
            dc.DrawEllipse(null, shadowPen, center + offset, radius, radius);
        }

        // 描边
        if (config.Effects.Outline.Enabled)
        {
            var outlinePen = GetOrCreatePen(config.Effects.Outline.Color, config.Thickness + config.Effects.Outline.Thickness * 2, config.Opacity);
            dc.DrawEllipse(null, outlinePen, center, radius + config.Effects.Outline.Thickness, radius + config.Effects.Outline.Thickness);
        }

        // 圆圈
        dc.DrawEllipse(null, pen, center, radius, radius);

        // 中心点（如果设置了）
        if (config.CenterSize > 0)
        {
            var dotBrush = GetOrCreateBrush(config.Color, config.Opacity);
            var dotRadius = config.CenterSize / 2.0;
            dc.DrawEllipse(dotBrush, null, center, dotRadius, dotRadius);
        }
    }

    /// <summary>
    /// 渲染T形准心
    /// </summary>
    private void RenderTShape(DrawingContext dc, Point center, CrosshairConfig config)
    {
        var pen = GetOrCreatePen(config.Color, config.Thickness, config.Opacity);
        var halfLength = config.Size / 2.0;
        var halfGap = config.Gap / 2.0;

        // 三条线：上、左、右
        var lines = new (Point Start, Point End)[]
        {
            (new Point(center.X, center.Y - halfGap), new Point(center.X, center.Y - halfGap - halfLength)), // 上
            (new Point(center.X - halfGap - halfLength, center.Y), new Point(center.X + halfGap + halfLength, center.Y)) // 横线
        };

        foreach (var (start, end) in lines)
        {
            if (config.Effects.Shadow.Enabled)
            {
                var shadowPen = GetOrCreatePen(config.Effects.Shadow.Color, config.Thickness, config.Opacity * 0.5);
                var offset = new Vector(config.Effects.Shadow.OffsetX, config.Effects.Shadow.OffsetY);
                dc.DrawLine(shadowPen, start + offset, end + offset);
            }

            if (config.Effects.Outline.Enabled)
            {
                var outlinePen = GetOrCreatePen(config.Effects.Outline.Color, config.Thickness + config.Effects.Outline.Thickness * 2, config.Opacity);
                dc.DrawLine(outlinePen, start, end);
            }

            dc.DrawLine(pen, start, end);
        }
    }

    /// <summary>
    /// 渲染X形准心
    /// </summary>
    private void RenderXShape(DrawingContext dc, Point center, CrosshairConfig config)
    {
        var pen = GetOrCreatePen(config.Color, config.Thickness, config.Opacity);
        var halfLength = config.Size / 2.0;
        var halfGap = config.Gap / 2.0;

        // 四条对角线
        var lines = new (Point Start, Point End)[]
        {
            // 左上到中心
            (new Point(center.X - halfGap, center.Y - halfGap),
             new Point(center.X - halfGap - halfLength, center.Y - halfGap - halfLength)),
            // 右上到中心
            (new Point(center.X + halfGap, center.Y - halfGap),
             new Point(center.X + halfGap + halfLength, center.Y - halfGap - halfLength)),
            // 左下到中心
            (new Point(center.X - halfGap, center.Y + halfGap),
             new Point(center.X - halfGap - halfLength, center.Y + halfGap + halfLength)),
            // 右下到中心
            (new Point(center.X + halfGap, center.Y + halfGap),
             new Point(center.X + halfGap + halfLength, center.Y + halfGap + halfLength))
        };

        foreach (var (start, end) in lines)
        {
            if (config.Effects.Shadow.Enabled)
            {
                var shadowPen = GetOrCreatePen(config.Effects.Shadow.Color, config.Thickness, config.Opacity * 0.5);
                var offset = new Vector(config.Effects.Shadow.OffsetX, config.Effects.Shadow.OffsetY);
                dc.DrawLine(shadowPen, start + offset, end + offset);
            }

            if (config.Effects.Outline.Enabled)
            {
                var outlinePen = GetOrCreatePen(config.Effects.Outline.Color, config.Thickness + config.Effects.Outline.Thickness * 2, config.Opacity);
                dc.DrawLine(outlinePen, start, end);
            }

            dc.DrawLine(pen, start, end);
        }
    }

    /// <summary>
    /// 渲染自定义图片
    /// </summary>
    private void RenderCustomImage(DrawingContext dc, Point center, CrosshairConfig config, double width, double height)
    {
        if (string.IsNullOrEmpty(config.CustomImagePath) || !File.Exists(config.CustomImagePath))
            return;

        try
        {
            var image = new BitmapImage(new Uri(config.CustomImagePath));
            image.Freeze();

            var scale = config.Size / 100.0;
            var imageWidth = image.PixelWidth * scale;
            var imageHeight = image.PixelHeight * scale;

            var rect = new Rect(
                center.X - imageWidth / 2,
                center.Y - imageHeight / 2,
                imageWidth,
                imageHeight);

            // 应用透明度
            if (config.Opacity < 100)
            {
                dc.PushOpacity(config.Opacity / 100.0);
            }

            dc.DrawImage(image, rect);

            if (config.Opacity < 100)
            {
                dc.Pop();
            }
        }
        catch
        {
            // 图片加载失败，忽略
        }
    }

    /// <summary>
    /// 渲染自定义图元准心（画笔/矩形/椭圆/文字，Style=Custom）
    /// </summary>
    private void RenderCustom(DrawingContext dc, Point center, CrosshairConfig config, Visual? hostVisual)
    {
        var strokes = config.CustomStrokes;
        if (strokes == null || strokes.Count == 0)
            return;

        foreach (var stroke in strokes)
        {
            if (stroke?.Points == null || stroke.Points.Count == 0)
                continue;

            // 归一化坐标 → 像素：过滤非有限值、截断到 0..1、丢弃末尾多余的奇数个值
            var pairCount = stroke.Points.Count / 2;
            var points = new List<Point>(pairCount);
            for (var i = 0; i + 1 < pairCount * 2; i += 2)
            {
                var nx = stroke.Points[i];
                var ny = stroke.Points[i + 1];
                if (!double.IsFinite(nx) || !double.IsFinite(ny))
                    continue;
                points.Add(new Point(
                    center.X + (Math.Clamp(nx, 0, 1) - 0.5) * config.Size,
                    center.Y + (Math.Clamp(ny, 0, 1) - 0.5) * config.Size));
            }

            if (points.Count == 0)
                continue;

            // 图元宽度钳制到编辑器写路径同款范围（畸形值 0/负数/±Infinity 静默归一，不抛异常）
            var strokeWidth = double.IsFinite(stroke.Width) ? Math.Clamp(stroke.Width, 0.002, 0.25) : 0.02;
            var thickness = Math.Max(strokeWidth * config.Size, 0.75);

            switch (stroke.ShapeType)
            {
                case CustomShapeType.Rectangle:
                    RenderRectElement(dc, points, config, thickness);
                    continue;

                case CustomShapeType.Ellipse:
                    RenderEllipseElement(dc, points, config, thickness);
                    continue;

                case CustomShapeType.Text:
                    RenderTextElement(dc, stroke, points, config, hostVisual);
                    continue;
            }

            // ==== Path（折线/单点圆点）：v1 逻辑保持不变 ====

            // 单点笔画：绘制圆点
            if (points.Count == 1)
            {
                var brush = GetOrCreateBrush(config.Color, config.Opacity);
                var radius = Math.Max(thickness, 1.5) / 2;

                if (config.Effects.Shadow.Enabled)
                {
                    var shadowBrush = GetOrCreateBrush(config.Effects.Shadow.Color, config.Opacity * 0.5);
                    var offset = new Vector(config.Effects.Shadow.OffsetX, config.Effects.Shadow.OffsetY);
                    dc.DrawEllipse(shadowBrush, null, points[0] + offset, radius, radius);
                }

                if (config.Effects.Outline.Enabled)
                {
                    // 描边线宽同 RenderDot/覆盖层 AddDot：Outline.Thickness（pen 居中于半径+OT 圆周）
                    var outlinePen = GetOrCreatePen(config.Effects.Outline.Color, config.Effects.Outline.Thickness, config.Opacity);
                    dc.DrawEllipse(null, outlinePen, points[0], radius + config.Effects.Outline.Thickness, radius + config.Effects.Outline.Thickness);
                }

                dc.DrawEllipse(brush, null, points[0], radius, radius);
                continue;
            }

            var pen = GetOrCreatePen(config.Color, thickness, config.Opacity, PenLineCap.Round);

            // 分三遍绘制（全部阴影 → 全部描边 → 全部主线）：逐段"阴影→描边→主线"会让
            // 后一段的描边/阴影盖住转角处前一段的主线，留出描边色缝隙
            if (config.Effects.Shadow.Enabled)
            {
                var shadowPen = GetOrCreatePen(config.Effects.Shadow.Color, thickness, config.Opacity * 0.5, PenLineCap.Round);
                var offset = new Vector(config.Effects.Shadow.OffsetX, config.Effects.Shadow.OffsetY);
                for (var i = 1; i < points.Count; i++)
                {
                    dc.DrawLine(shadowPen, points[i - 1] + offset, points[i] + offset);
                }
            }

            if (config.Effects.Outline.Enabled)
            {
                var outlinePen = GetOrCreatePen(config.Effects.Outline.Color, thickness + config.Effects.Outline.Thickness * 2, config.Opacity, PenLineCap.Round);
                for (var i = 1; i < points.Count; i++)
                {
                    dc.DrawLine(outlinePen, points[i - 1], points[i]);
                }
            }

            for (var i = 1; i < points.Count; i++)
            {
                dc.DrawLine(pen, points[i - 1], points[i]);
            }
        }
    }

    /// <summary>
    /// 渲染矩形图元（两点=包围盒对角，仅描边）。阴影→描边→主线分层与折线路径一致；
    /// 退化（零尺寸/非有限对角）静默跳过
    /// </summary>
    private void RenderRectElement(DrawingContext dc, List<Point> points, CrosshairConfig config, double thickness)
    {
        if (points.Count < 2) return;

        var x = Math.Min(points[0].X, points[1].X);
        var y = Math.Min(points[0].Y, points[1].Y);
        var w = Math.Abs(points[0].X - points[1].X);
        var h = Math.Abs(points[0].Y - points[1].Y);
        if (w <= 0 || h <= 0 || !double.IsFinite(w) || !double.IsFinite(h))
            return;

        if (config.Effects.Shadow.Enabled)
        {
            var shadowPen = GetOrCreatePen(config.Effects.Shadow.Color, thickness, config.Opacity * 0.5);
            var offset = new Vector(config.Effects.Shadow.OffsetX, config.Effects.Shadow.OffsetY);
            dc.DrawRectangle(null, shadowPen, new Rect(x + offset.X, y + offset.Y, w, h));
        }

        if (config.Effects.Outline.Enabled)
        {
            var outlinePen = GetOrCreatePen(config.Effects.Outline.Color, thickness + config.Effects.Outline.Thickness * 2, config.Opacity);
            dc.DrawRectangle(null, outlinePen, new Rect(x, y, w, h));
        }

        dc.DrawRectangle(null, GetOrCreatePen(config.Color, thickness, config.Opacity), new Rect(x, y, w, h));
    }

    /// <summary>
    /// 渲染椭圆图元（两点=包围盒对角，中心=中点，半径=半宽/半高，仅描边）。
    /// 阴影→描边→主线分层与折线路径一致；退化（零尺寸/非有限对角）静默跳过
    /// </summary>
    private void RenderEllipseElement(DrawingContext dc, List<Point> points, CrosshairConfig config, double thickness)
    {
        if (points.Count < 2) return;

        var cx = (points[0].X + points[1].X) / 2;
        var cy = (points[0].Y + points[1].Y) / 2;
        var rx = Math.Abs(points[0].X - points[1].X) / 2;
        var ry = Math.Abs(points[0].Y - points[1].Y) / 2;
        if (rx <= 0 || ry <= 0 || !double.IsFinite(rx) || !double.IsFinite(ry))
            return;

        var center = new Point(cx, cy);

        if (config.Effects.Shadow.Enabled)
        {
            var shadowPen = GetOrCreatePen(config.Effects.Shadow.Color, thickness, config.Opacity * 0.5);
            var offset = new Vector(config.Effects.Shadow.OffsetX, config.Effects.Shadow.OffsetY);
            dc.DrawEllipse(null, shadowPen, center + offset, rx, ry);
        }

        if (config.Effects.Outline.Enabled)
        {
            var outlinePen = GetOrCreatePen(config.Effects.Outline.Color, thickness + config.Effects.Outline.Thickness * 2, config.Opacity);
            dc.DrawEllipse(null, outlinePen, center, rx, ry);
        }

        dc.DrawEllipse(null, GetOrCreatePen(config.Color, thickness, config.Opacity), center, rx, ry);
    }

    /// <summary>
    /// 渲染文字图元（锚点 = 文字布局左上角，FormattedText 以顶部基线绘制于锚点）。
    /// 无描边/阴影底层（文字效果暂缓的既定决策）；空文字静默跳过
    /// </summary>
    private void RenderTextElement(DrawingContext dc, CustomStroke stroke, List<Point> points, CrosshairConfig config, Visual? hostVisual)
    {
        if (points.Count < 1) return;

        // 单行防御：剥离换行；空文字静默跳过
        var text = stroke.Text?.Replace("\r", "").Replace("\n", "");
        if (string.IsNullOrEmpty(text))
            return;

        var fontSize = double.IsFinite(stroke.FontSize) ? Math.Clamp(stroke.FontSize, 0.005, 0.3) : 0.03;
        var emSize = Math.Max(fontSize * config.Size, 8);   // 可读性下限 8px（三渲染路径一致的既定决策）

        var brush = GetOrCreateBrush(config.Color, config.Opacity);
        // pixelsPerDip 取宿主视觉的 DPI（无宿主时回退 1.0），避免高 DPI 下文字尺寸偏差
        var pixelsPerDip = hostVisual != null ? VisualTreeHelper.GetDpi(hostVisual).PixelsPerDip : 1.0;
        var formatted = new FormattedText(
            text,
            CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            new Typeface("Segoe UI"),
            emSize,
            brush,
            pixelsPerDip);

        dc.DrawText(formatted, points[0]);
    }

    /// <summary>
    /// 获取或创建画笔
    /// </summary>
    private Pen GetOrCreatePen(string color, double thickness, double opacity, PenLineCap cap = PenLineCap.Flat)
    {
        var key = $"{color}_{thickness}_{opacity}_{cap}";
        if (!_penCache.TryGetValue(key, out var pen))
        {
            var brush = GetOrCreateBrush(color, opacity);
            pen = new Pen(brush, thickness);
            pen.StartLineCap = cap;
            pen.EndLineCap = cap;
            pen.Freeze();
            _penCache[key] = pen;
        }
        return pen;
    }

    /// <summary>
    /// 获取或创建画刷
    /// </summary>
    private Brush GetOrCreateBrush(string color, double opacity)
    {
        var key = $"{color}_{opacity}";
        if (!_brushCache.TryGetValue(key, out var brush))
        {
            var colorObj = (Color)ColorConverter.ConvertFromString(color);
            brush = new SolidColorBrush(colorObj);
            brush.Opacity = opacity / 100.0;
            brush.Freeze();
            _brushCache[key] = brush;
        }
        return brush;
    }

    /// <summary>
    /// 清除缓存
    /// </summary>
    public void ClearCache()
    {
        _penCache.Clear();
        _brushCache.Clear();
        _geometryCache.Clear();
    }
}
