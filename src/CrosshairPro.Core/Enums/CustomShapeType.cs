namespace CrosshairPro.Core.Enums;

/// <summary>
/// 自定义图元类型
/// </summary>
public enum CustomShapeType
{
    /// <summary>
    /// 路径（折线，含单点圆点与两点直线）
    /// </summary>
    Path = 0,

    /// <summary>
    /// 矩形（恰好 2 点 = 包围盒对角）
    /// </summary>
    Rectangle = 1,

    /// <summary>
    /// 椭圆（恰好 2 点 = 包围盒对角）
    /// </summary>
    Ellipse = 2,

    /// <summary>
    /// 文字（1 个锚点 + Text + FontSize）
    /// </summary>
    Text = 3
}
