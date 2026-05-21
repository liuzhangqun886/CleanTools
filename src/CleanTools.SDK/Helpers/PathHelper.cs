namespace CleanTools.SDK.Helpers;

/// <summary>
/// 路径辅助类
/// </summary>
public static class PathHelper
{
    /// <summary>
    /// 展开环境变量
    /// </summary>
    /// <param name="path">路径</param>
    /// <returns>展开后的路径</returns>
    public static string ExpandEnvironmentVariables(string path)
    {
        return Environment.ExpandEnvironmentVariables(path);
    }

    /// <summary>
    /// 获取特殊文件夹路径
    /// </summary>
    /// <param name="folder">特殊文件夹</param>
    /// <returns>路径</returns>
    public static string GetSpecialFolderPath(Environment.SpecialFolder folder)
    {
        return Environment.GetFolderPath(folder);
    }

    /// <summary>
    /// 组合路径
    /// </summary>
    /// <param name="paths">路径片段</param>
    /// <returns>组合后的路径</returns>
    public static string Combine(params string[] paths)
    {
        return Path.Combine(paths);
    }

    /// <summary>
    /// 获取文件名（不含扩展名）
    /// </summary>
    /// <param name="path">路径</param>
    /// <returns>文件名</returns>
    public static string GetFileNameWithoutExtension(string path)
    {
        return Path.GetFileNameWithoutExtension(path);
    }

    /// <summary>
    /// 获取扩展名
    /// </summary>
    /// <param name="path">路径</param>
    /// <returns>扩展名（含点）</returns>
    public static string GetExtension(string path)
    {
        return Path.GetExtension(path);
    }

    /// <summary>
    /// 获取目录名
    /// </summary>
    /// <param name="path">路径</param>
    /// <returns>目录名</returns>
    public static string? GetDirectoryName(string path)
    {
        return Path.GetDirectoryName(path);
    }

    /// <summary>
    /// 规范化路径
    /// </summary>
    /// <param name="path">路径</param>
    /// <returns>规范化后的路径</returns>
    public static string NormalizePath(string path)
    {
        return Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
    }

    /// <summary>
    /// 检查路径是否为绝对路径
    /// </summary>
    /// <param name="path">路径</param>
    /// <returns>是否为绝对路径</returns>
    public static bool IsAbsolutePath(string path)
    {
        return Path.IsPathRooted(path);
    }

    /// <summary>
    /// 获取相对路径
    /// </summary>
    /// <param name="fromPath">起始路径</param>
    /// <param name="toPath">目标路径</param>
    /// <returns>相对路径</returns>
    public static string GetRelativePath(string fromPath, string toPath)
    {
        return Path.GetRelativePath(fromPath, toPath);
    }
}
