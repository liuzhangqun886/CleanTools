using System;
using System.Globalization;
using System.Linq;
using System.Windows.Data;
using System.Windows.Media;

namespace CleanTools.UI.Converters;

/// <summary>
/// 根据文件扩展名返回颜色，用于在列表中做细粒度的颜色区分。
/// </summary>
public class FileExtensionToColorConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var ext = value as string;
        if (string.IsNullOrWhiteSpace(ext))
        {
            return Brushes.Transparent;
        }

        ext = ext.Trim();
        if (!ext.StartsWith("."))
        {
            ext = "." + ext;
        }

        ext = ext.ToLowerInvariant();

        string[] documents = { ".txt", ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx" };
        string[] images    = { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp", ".psd" };
        string[] videos    = { ".mp4", ".avi", ".mkv", ".mov", ".wmv", ".flv" };
        string[] audios    = { ".mp3", ".flac", ".wav", ".aac", ".ogg" };
        string[] archives  = { ".zip", ".rar", ".7z", ".tar", ".gz", ".iso" };
        string[] executables = { ".exe", ".msi", ".bat", ".cmd" };
        string[] systemFiles = { ".pf", ".log", ".tmp", ".temp", ".cache", ".dmp" };

        if (documents.Contains(ext))
        {
            // 蓝色 - 文档
            return new SolidColorBrush(Color.FromRgb(25, 118, 210));
        }

        if (images.Contains(ext))
        {
            // 橙色 - 图片
            return new SolidColorBrush(Color.FromRgb(255, 111, 0));
        }

        if (videos.Contains(ext))
        {
            // 紫色 - 视频
            return new SolidColorBrush(Color.FromRgb(142, 36, 170));
        }

        if (audios.Contains(ext))
        {
            // 青绿色 - 音频
            return new SolidColorBrush(Color.FromRgb(0, 137, 123));
        }

        if (archives.Contains(ext))
        {
            // 棕色 - 压缩/镜像
            return new SolidColorBrush(Color.FromRgb(161, 136, 127));
        }

        if (executables.Contains(ext))
        {
            // 靛青 - 可执行/安装包
            return new SolidColorBrush(Color.FromRgb(48, 63, 159));
        }

        if (systemFiles.Contains(ext))
        {
            // 红褐色 - 系统/临时文件
            return new SolidColorBrush(Color.FromRgb(211, 47, 47));
        }

        // 其他类型用深灰，更明显
        return new SolidColorBrush(Color.FromRgb(117, 117, 117));
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
