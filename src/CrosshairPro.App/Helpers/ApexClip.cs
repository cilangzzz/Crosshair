using System.Windows;
using System.Windows.Media;

namespace CrosshairPro.App.Helpers;

/// <summary>
/// Apex 风格 45° 切角裁剪（WPF 无 CSS clip-path 的等价实现）。
/// 用法：宿主元素（任意 UIElement，通常为 Grid/Border）设 apex:ApexClip.CornerCut="14"（右下角单切），
/// 需要左上+右下对角双切时再设 apex:ApexClip.TopLeftCut="14"。
/// 宿主尺寸变化时按 ActualWidth/ActualHeight 重建 PathGeometry（取整对齐像素，冻结后赋给 Clip）；
/// 切角会同时裁掉边框与子内容——1px 亮边用「外层线色容器 + 内层 Margin=1 同切角」双层结构实现。
/// </summary>
public static class ApexClip
{
    public static readonly DependencyProperty CornerCutProperty = DependencyProperty.RegisterAttached(
        "CornerCut", typeof(double), typeof(ApexClip),
        new FrameworkPropertyMetadata(0.0, OnCutChanged));

    public static readonly DependencyProperty TopLeftCutProperty = DependencyProperty.RegisterAttached(
        "TopLeftCut", typeof(double), typeof(ApexClip),
        new FrameworkPropertyMetadata(0.0, OnCutChanged));

    /// <summary>已挂接 SizeChanged/Loaded 钩子标记（避免重复挂接）</summary>
    private static readonly DependencyProperty HookedProperty = DependencyProperty.RegisterAttached(
        "Hooked", typeof(bool), typeof(ApexClip), new PropertyMetadata(false));

    public static double GetCornerCut(DependencyObject obj) => (double)obj.GetValue(CornerCutProperty);
    public static void SetCornerCut(DependencyObject obj, double value) => obj.SetValue(CornerCutProperty, value);

    public static double GetTopLeftCut(DependencyObject obj) => (double)obj.GetValue(TopLeftCutProperty);
    public static void SetTopLeftCut(DependencyObject obj, double value) => obj.SetValue(TopLeftCutProperty, value);

    private static void OnCutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not UIElement el || d is not FrameworkElement fe)
        {
            return;
        }

        if ((bool)fe.GetValue(HookedProperty))
        {
            // 已挂接：仅属性值变化，直接重算
            Apply(el, fe);
            return;
        }

        fe.SizeChanged += (_, _) => Apply(el, fe);
        fe.Loaded += (_, _) => Apply(el, fe);
        fe.SetValue(HookedProperty, true);
        Apply(el, fe); // 挂接时可能已有尺寸（如代码构造后设置）
    }

    private static void Apply(UIElement el, FrameworkElement fe)
    {
        double w = fe.ActualWidth, h = fe.ActualHeight;
        double c = Math.Max(0, GetCornerCut(el));
        double c2 = Math.Max(0, GetTopLeftCut(el));

        if (w <= 0 || h <= 0 || (c <= 0 && c2 <= 0))
        {
            el.Clip = null;
            return;
        }

        c = Math.Min(c, Math.Min(w, h));
        c2 = Math.Min(c2, Math.Min(w, h));

        // 顶点序：左上(含左上切角) → 右上 → 右下(含右下切角) → 左下
        var figure = new PathFigure { StartPoint = new Point(c2, 0), IsClosed = true };
        figure.Segments.Add(new LineSegment(new Point(w, 0), true));
        figure.Segments.Add(new LineSegment(new Point(w, h - c), true));
        if (c > 0)
        {
            figure.Segments.Add(new LineSegment(new Point(w - c, h), true));
        }
        else
        {
            figure.Segments.Add(new LineSegment(new Point(w, h), true));
        }

        figure.Segments.Add(new LineSegment(new Point(0, h), true));
        if (c2 > 0)
        {
            figure.Segments.Add(new LineSegment(new Point(0, c2), true));
        }

        var geometry = new PathGeometry(new[] { figure });
        geometry.Freeze();
        el.Clip = geometry;
    }
}
