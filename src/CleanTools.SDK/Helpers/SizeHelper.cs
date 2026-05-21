namespace CleanTools.SDK.Helpers;

/// <summary>
/// 大小格式化辅助类
/// </summary>
public static class SizeHelper
{
    private static readonly string[] SizeUnits = { "B", "KB", "MB", "GB", "TB", "PB" };

    /// <summary>
    /// 格式化字节大小
    /// </summary>
    /// <param name="bytes">字节数</param>
    /// <param name="decimalPlaces">小数位数</param>
    /// <returns>格式化后的字符串</returns>
    public static string FormatBytes(long bytes, int decimalPlaces = 2)
    {
        if (bytes < 0)
        {
            return "0 B";
        }

        if (bytes == 0)
        {
            return "0 B";
        }

        var unitIndex = 0;
        var size = (double)bytes;

        while (size >= 1024 && unitIndex < SizeUnits.Length - 1)
        {
            size /= 1024;
            unitIndex++;
        }

        var format = $"F{decimalPlaces}";
        return $"{size.ToString(format)} {SizeUnits[unitIndex]}";
    }

    /// <summary>
    /// 解析大小字符串为字节数
    /// </summary>
    /// <param name="sizeString">大小字符串（如 "1.5 GB"）</param>
    /// <returns>字节数</returns>
    public static long ParseSize(string sizeString)
    {
        if (string.IsNullOrWhiteSpace(sizeString))
        {
            return 0;
        }

        var parts = sizeString.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 2)
        {
            throw new ArgumentException("无效的大小格式", nameof(sizeString));
        }

        if (!double.TryParse(parts[0], out var value))
        {
            throw new ArgumentException("无效的数值", nameof(sizeString));
        }

        var unit = parts[1].ToUpperInvariant();
        var unitIndex = Array.IndexOf(SizeUnits, unit);

        if (unitIndex < 0)
        {
            throw new ArgumentException("无效的单位", nameof(sizeString));
        }

        return (long)(value * Math.Pow(1024, unitIndex));
    }

    /// <summary>
    /// 转换为 KB
    /// </summary>
    public static double ToKB(long bytes) => bytes / 1024.0;

    /// <summary>
    /// 转换为 MB
    /// </summary>
    public static double ToMB(long bytes) => bytes / (1024.0 * 1024);

    /// <summary>
    /// 转换为 GB
    /// </summary>
    public static double ToGB(long bytes) => bytes / (1024.0 * 1024 * 1024);

    /// <summary>
    /// 从 KB 转换为字节
    /// </summary>
    public static long FromKB(double kb) => (long)(kb * 1024);

    /// <summary>
    /// 从 MB 转换为字节
    /// </summary>
    public static long FromMB(double mb) => (long)(mb * 1024 * 1024);

    /// <summary>
    /// 从 GB 转换为字节
    /// </summary>
    public static long FromGB(double gb) => (long)(gb * 1024 * 1024 * 1024);
}
