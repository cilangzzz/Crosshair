using CommunityToolkit.Mvvm.ComponentModel;
using CrosshairPro.Core.Enums;

namespace CrosshairPro.Core.Models;

/// <summary>
/// 自定义图元（Style=Custom 的绘制元素：画笔路径/矩形/椭圆/文字）
/// </summary>
public partial class CustomStroke : ObservableObject
{
    /// <summary>图元类型（旧版本数据无此字段，JSON 反序列化为默认值 Path）</summary>
    [ObservableProperty]
    private CustomShapeType _shapeType = CustomShapeType.Path;

    /// <summary>
    /// 扁平化 x,y 坐标对，归一化到 0..1（相对 480x480 编辑画板，缩放无关）。
    /// 语义随 ShapeType：Path=折线（含单点圆点）；Rectangle/Ellipse=恰好 2 点=包围盒对角；Text=1 个锚点
    /// </summary>
    [ObservableProperty]
    private List<double> _points = new();

    /// <summary>线宽，归一化（画板像素 / 480；渲染厚度 = Width * Size）</summary>
    [ObservableProperty]
    private double _width = 0.02;

    /// <summary>文字内容（Text 类型使用，单行，&lt;=200 字符）</summary>
    [ObservableProperty]
    private string? _text;

    /// <summary>字号（Text 类型使用；语义 = Size=100 时的渲染像素/100）</summary>
    [ObservableProperty]
    private double _fontSize = 0.03;

    /// <summary>
    /// 创建深拷贝
    /// </summary>
    public CustomStroke Clone() => new()
    {
        ShapeType = ShapeType,
        Points = new List<double>(Points),
        Width = Width,
        Text = Text,
        FontSize = FontSize
    };
}
