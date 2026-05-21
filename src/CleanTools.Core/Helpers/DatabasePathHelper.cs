namespace CleanTools.Core.Helpers;

/// <summary>
/// 数据库路径帮助类
/// </summary>
public static class DatabasePathHelper
{
    private static string? _cachedPath;

    /// <summary>
    /// 获取 FileTypes.db 数据库的完整路径
    /// 编译时会自动复制数据库到输出目录的 data 子文件夹
    /// </summary>
    public static string GetFileTypesDatabasePath()
    {
        if (_cachedPath != null)
            return _cachedPath;

        // 数据库在应用程序目录的 data 子文件夹中
        _cachedPath = Path.Combine(AppContext.BaseDirectory, "data", "FileTypes.db");
        return _cachedPath;
    }

    /// <summary>
    /// 获取 Microsoft.Data.Sqlite 连接字符串
    /// </summary>
    public static string GetMicrosoftSqliteConnectionString()
    {
        return $"Data Source={GetFileTypesDatabasePath()}";
    }

    /// <summary>
    /// 获取 System.Data.SQLite 连接字符串
    /// </summary>
    public static string GetSystemSqliteConnectionString()
    {
        return $"Data Source={GetFileTypesDatabasePath()};Version=3;";
    }
}
