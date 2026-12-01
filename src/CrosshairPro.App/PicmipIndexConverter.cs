using System;
using System.Globalization;
using System.Windows.Data;

namespace CrosshairPro.App;

/// <summary>
/// MatPicmip 值域 [-1..2] 与纹理质量下拉 SelectedIndex [0..3] 的偏移转换（+1）。
/// 值域外：Convert 返回 -1（不选中显示，模型不被绑定链回写）；ConvertBack 返回 DoNothing（模型保持原值）。
/// 背景：纹理质量下拉此前把 SelectedIndex 直接绑到 VideoConfig.MatPicmip，值域错位一格——
/// 高画质预设写入的 -1 显示为空白、选「最高」实际写 0（=高）、选「低」把越界值 3 持久化到 videoconfig.txt。
/// 保留 ComboBoxItem + {loc:Loc} 结构以支持运行时语言切换（App/pitfalls.md §18）。
/// </summary>
public class PicmipIndexConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is int v && v >= -1 && v <= 2)
        {
            return v + 1;
        }
        return -1;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is int index && index >= 0 && index <= 3)
        {
            return index - 1;
        }
        return Binding.DoNothing;
    }
}
