using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using CleanWin.Models;

namespace CleanWin.UI;

public sealed class BoolToVisibilityConverter : IValueConverter
{
    public bool Invert { get; set; }

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        bool flag = value is bool b && b;
        if (Invert) flag = !flag;
        return flag ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => value is Visibility v && (Invert ? v != Visibility.Visible : v == Visibility.Visible);
}

public sealed class RiskToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value switch
        {
            RiskLevel.Safe => new SolidColorBrush(Color.FromRgb(0x1E, 0x4D, 0x35)),
            RiskLevel.Moderate => new SolidColorBrush(Color.FromRgb(0x5A, 0x43, 0x18)),
            RiskLevel.Caution => new SolidColorBrush(Color.FromRgb(0x5E, 0x24, 0x28)),
            _ => new SolidColorBrush(Color.FromRgb(0x30, 0x36, 0x3D))
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class RiskToForegroundConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value switch
        {
            RiskLevel.Safe => new SolidColorBrush(Color.FromRgb(0x56, 0xD3, 0x64)),
            RiskLevel.Moderate => new SolidColorBrush(Color.FromRgb(0xE3, 0xB3, 0x41)),
            RiskLevel.Caution => new SolidColorBrush(Color.FromRgb(0xF8, 0x51, 0x49)),
            _ => new SolidColorBrush(Color.FromRgb(0xC9, 0xD1, 0xD9))
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class RiskToLabelConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value switch
        {
            RiskLevel.Safe => "Безопасно",
            RiskLevel.Moderate => "Умеренно",
            RiskLevel.Caution => "Осторожно",
            _ => "Неизвестно"
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class StatusToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value switch
        {
            TweakStatus.Disabled => new SolidColorBrush(Color.FromRgb(0x16, 0x43, 0x2E)),
            TweakStatus.Active => new SolidColorBrush(Color.FromRgb(0x4E, 0x23, 0x27)),
            TweakStatus.Partial => new SolidColorBrush(Color.FromRgb(0x4C, 0x39, 0x16)),
            TweakStatus.NotPresent => new SolidColorBrush(Color.FromRgb(0x2B, 0x30, 0x3A)),
            _ => new SolidColorBrush(Color.FromRgb(0x2B, 0x30, 0x3A))
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class StatusToForegroundConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value switch
        {
            TweakStatus.Disabled => new SolidColorBrush(Color.FromRgb(0x3F, 0xB9, 0x50)),
            TweakStatus.Active => new SolidColorBrush(Color.FromRgb(0xFF, 0x7B, 0x72)),
            TweakStatus.Partial => new SolidColorBrush(Color.FromRgb(0xD2, 0x99, 0x22)),
            TweakStatus.NotPresent => new SolidColorBrush(Color.FromRgb(0x8B, 0x94, 0x9E)),
            _ => new SolidColorBrush(Color.FromRgb(0x8B, 0x94, 0x9E))
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class StatusToLabelConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value switch
        {
            TweakStatus.Disabled => "Отключено ✓",
            TweakStatus.Active => "Работает в Windows",
            TweakStatus.Partial => "Частично отключено",
            TweakStatus.NotPresent => "Нет в системе",
            _ => "Не проверено"
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class StatusToTooltipConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value switch
        {
            TweakStatus.Disabled => "Эта функция или служба уже отключена и не собирает данные.",
            TweakStatus.Active => "Функция сейчас включена в вашей Windows. Отметьте галочкой и нажмите «Применить выбранные», чтобы выключить её.",
            TweakStatus.Partial => "Часть параметров уже отключена, но не все — можно применить твик полностью.",
            TweakStatus.NotPresent => "В вашей версии Windows этого компонента нет.",
            _ => "Нажмите «Сканировать», чтобы проверить состояние."
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class RiskToTooltipConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value switch
        {
            RiskLevel.Safe => "Безопасно: отключает только рекламу/телеметрию и не влияет на работу программ.",
            RiskLevel.Moderate => "Умеренно: отключает фоновую функцию (например, фоновые UWP или Game DVR), можно легко откатить.",
            RiskLevel.Caution => "Осторожно: отключает системную функцию (индексацию поиска или Superfetch) — используйте осознанно.",
            _ => string.Empty
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class AuditStatusToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value switch
        {
            PrivacyChannelStatus.Protected => new SolidColorBrush(Color.FromRgb(0x16, 0x43, 0x2E)),
            PrivacyChannelStatus.Collecting => new SolidColorBrush(Color.FromRgb(0x4E, 0x23, 0x27)),
            PrivacyChannelStatus.Partial => new SolidColorBrush(Color.FromRgb(0x4C, 0x39, 0x16)),
            _ => new SolidColorBrush(Color.FromRgb(0x2B, 0x30, 0x3A))
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class AuditStatusToForegroundConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value switch
        {
            PrivacyChannelStatus.Protected => new SolidColorBrush(Color.FromRgb(0x3F, 0xB9, 0x50)),
            PrivacyChannelStatus.Collecting => new SolidColorBrush(Color.FromRgb(0xFF, 0x7B, 0x72)),
            PrivacyChannelStatus.Partial => new SolidColorBrush(Color.FromRgb(0xD2, 0x99, 0x22)),
            _ => new SolidColorBrush(Color.FromRgb(0x8B, 0x94, 0x9E))
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public sealed class AuditStatusToLabelConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value switch
        {
            PrivacyChannelStatus.Protected => "Защищено ✓",
            PrivacyChannelStatus.Collecting => "Собирает данные",
            PrivacyChannelStatus.Partial => "Частично защищено",
            _ => "Неизвестно"
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
