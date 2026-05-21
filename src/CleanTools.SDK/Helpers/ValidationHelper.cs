namespace CleanTools.SDK.Helpers;

/// <summary>
/// 验证辅助类
/// </summary>
public static class ValidationHelper
{
    /// <summary>
    /// 验证参数不为 null
    /// </summary>
    /// <typeparam name="T">参数类型</typeparam>
    /// <param name="value">参数值</param>
    /// <param name="paramName">参数名称</param>
    /// <exception cref="ArgumentNullException">参数为 null 时抛出</exception>
    public static void ThrowIfNull<T>(T? value, string paramName) where T : class
    {
        ArgumentNullException.ThrowIfNull(value, paramName);
    }

    /// <summary>
    /// 验证字符串不为 null 或空
    /// </summary>
    /// <param name="value">字符串值</param>
    /// <param name="paramName">参数名称</param>
    /// <exception cref="ArgumentException">字符串为 null 或空时抛出</exception>
    public static void ThrowIfNullOrEmpty(string? value, string paramName)
    {
        ArgumentException.ThrowIfNullOrEmpty(value, paramName);
    }

    /// <summary>
    /// 验证字符串不为 null、空或仅包含空白字符
    /// </summary>
    /// <param name="value">字符串值</param>
    /// <param name="paramName">参数名称</param>
    /// <exception cref="ArgumentException">字符串为 null、空或仅包含空白字符时抛出</exception>
    public static void ThrowIfNullOrWhiteSpace(string? value, string paramName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, paramName);
    }

    /// <summary>
    /// 验证路径是否有效
    /// </summary>
    /// <param name="path">路径</param>
    /// <param name="paramName">参数名称</param>
    /// <exception cref="ArgumentException">路径无效时抛出</exception>
    public static void ValidatePath(string path, string paramName)
    {
        ThrowIfNullOrWhiteSpace(path, paramName);

        try
        {
            _ = Path.GetFullPath(path);
        }
        catch (Exception ex)
        {
            throw new ArgumentException($"无效的路径: {path}", paramName, ex);
        }
    }

    /// <summary>
    /// 验证文件是否存在
    /// </summary>
    /// <param name="path">文件路径</param>
    /// <param name="paramName">参数名称</param>
    /// <exception cref="FileNotFoundException">文件不存在时抛出</exception>
    public static void ValidateFileExists(string path, string paramName)
    {
        ValidatePath(path, paramName);

        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"文件不存在: {path}", path);
        }
    }

    /// <summary>
    /// 验证目录是否存在
    /// </summary>
    /// <param name="path">目录路径</param>
    /// <param name="paramName">参数名称</param>
    /// <exception cref="DirectoryNotFoundException">目录不存在时抛出</exception>
    public static void ValidateDirectoryExists(string path, string paramName)
    {
        ValidatePath(path, paramName);

        if (!Directory.Exists(path))
        {
            throw new DirectoryNotFoundException($"目录不存在: {path}");
        }
    }

    /// <summary>
    /// 验证范围
    /// </summary>
    /// <typeparam name="T">值类型</typeparam>
    /// <param name="value">值</param>
    /// <param name="min">最小值</param>
    /// <param name="max">最大值</param>
    /// <param name="paramName">参数名称</param>
    /// <exception cref="ArgumentOutOfRangeException">值超出范围时抛出</exception>
    public static void ValidateRange<T>(T value, T min, T max, string paramName) where T : IComparable<T>
    {
        if (value.CompareTo(min) < 0 || value.CompareTo(max) > 0)
        {
            throw new ArgumentOutOfRangeException(
                paramName,
                value,
                $"值必须在 {min} 和 {max} 之间");
        }
    }
}
