using System.Runtime.InteropServices;
using System.Text;

namespace CleanTools.Core.Services.Everything;

/// <summary>
/// Everything SDK 原生 API 封装
/// </summary>
internal static class EverythingNative
{
    private const string DllName = "Everything64.dll";

    #region 常量定义

    /// <summary>
    /// 请求标志
    /// </summary>
    [Flags]
    public enum RequestFlags : uint
    {
        FileName = 0x00000001,
        Path = 0x00000002,
        FullPathAndFileName = 0x00000004,
        Extension = 0x00000008,
        Size = 0x00000010,
        DateCreated = 0x00000020,
        DateModified = 0x00000040,
        DateAccessed = 0x00000080,
        Attributes = 0x00000100,
        FileListFileName = 0x00000200,
        RunCount = 0x00000400,
        DateRun = 0x00000800,
        DateRecentlyChanged = 0x00001000,
        HighlightedFileName = 0x00002000,
        HighlightedPath = 0x00004000,
        HighlightedFullPathAndFileName = 0x00008000
    }

    /// <summary>
    /// 排序方式
    /// </summary>
    public enum Sort : uint
    {
        NameAscending = 1,
        NameDescending = 2,
        PathAscending = 3,
        PathDescending = 4,
        SizeAscending = 5,
        SizeDescending = 6,
        ExtensionAscending = 7,
        ExtensionDescending = 8,
        TypeNameAscending = 9,
        TypeNameDescending = 10,
        DateCreatedAscending = 11,
        DateCreatedDescending = 12,
        DateModifiedAscending = 13,
        DateModifiedDescending = 14,
        AttributesAscending = 15,
        AttributesDescending = 16,
        FileListFileNameAscending = 17,
        FileListFileNameDescending = 18,
        RunCountAscending = 19,
        RunCountDescending = 20,
        DateRecentlyChangedAscending = 21,
        DateRecentlyChangedDescending = 22,
        DateAccessedAscending = 23,
        DateAccessedDescending = 24,
        DateRunAscending = 25,
        DateRunDescending = 26
    }

    /// <summary>
    /// 错误代码
    /// </summary>
    public enum ErrorCode : uint
    {
        Ok = 0,
        Memory = 1,
        Ipc = 2,
        RegisterClassEx = 3,
        CreateWindow = 4,
        CreateThread = 5,
        InvalidIndex = 6,
        InvalidCall = 7
    }

    #endregion

    #region 基础 API

    /// <summary>
    /// 设置搜索字符串
    /// </summary>
    [DllImport(DllName, CharSet = CharSet.Unicode)]
    public static extern void Everything_SetSearchW(string lpSearchString);

    /// <summary>
    /// 执行查询
    /// </summary>
    [DllImport(DllName)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool Everything_QueryW([MarshalAs(UnmanagedType.Bool)] bool bWait);

    /// <summary>
    /// 获取结果数量
    /// </summary>
    [DllImport(DllName)]
    public static extern uint Everything_GetNumResults();

    /// <summary>
    /// 获取结果文件名
    /// </summary>
    [DllImport(DllName, CharSet = CharSet.Unicode)]
    public static extern IntPtr Everything_GetResultFileNameW(uint nIndex);

    /// <summary>
    /// 获取结果路径
    /// </summary>
    [DllImport(DllName, CharSet = CharSet.Unicode)]
    public static extern IntPtr Everything_GetResultPathW(uint nIndex);

    /// <summary>
    /// 获取结果完整路径
    /// </summary>
    [DllImport(DllName, CharSet = CharSet.Unicode)]
    public static extern void Everything_GetResultFullPathNameW(
        uint nIndex,
        StringBuilder lpString,
        uint nMaxCount);

    /// <summary>
    /// 获取结果大小
    /// </summary>
    [DllImport(DllName)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool Everything_GetResultSize(
        uint nIndex,
        out long lpFileSize);

    /// <summary>
    /// 获取结果创建时间
    /// </summary>
    [DllImport(DllName)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool Everything_GetResultDateCreated(
        uint nIndex,
        out long lpFileTime);

    /// <summary>
    /// 获取结果修改时间
    /// </summary>
    [DllImport(DllName)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool Everything_GetResultDateModified(
        uint nIndex,
        out long lpFileTime);

    /// <summary>
    /// 检查结果是否为文件夹
    /// </summary>
    [DllImport(DllName)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool Everything_IsFolderResult(uint nIndex);

    #endregion

    #region 高级 API

    /// <summary>
    /// 设置请求标志
    /// </summary>
    [DllImport(DllName)]
    public static extern void Everything_SetRequestFlags(RequestFlags dwRequestFlags);

    /// <summary>
    /// 获取请求标志
    /// </summary>
    [DllImport(DllName)]
    public static extern RequestFlags Everything_GetRequestFlags();

    /// <summary>
    /// 设置排序方式
    /// </summary>
    [DllImport(DllName)]
    public static extern void Everything_SetSort(Sort dwSortType);

    /// <summary>
    /// 获取排序方式
    /// </summary>
    [DllImport(DllName)]
    public static extern Sort Everything_GetSort();

    /// <summary>
    /// 设置最大结果数
    /// </summary>
    [DllImport(DllName)]
    public static extern void Everything_SetMax(uint dwMax);

    /// <summary>
    /// 获取最大结果数
    /// </summary>
    [DllImport(DllName)]
    public static extern uint Everything_GetMax();

    /// <summary>
    /// 设置偏移量
    /// </summary>
    [DllImport(DllName)]
    public static extern void Everything_SetOffset(uint dwOffset);

    /// <summary>
    /// 获取偏移量
    /// </summary>
    [DllImport(DllName)]
    public static extern uint Everything_GetOffset();

    #endregion

    #region 状态和错误处理

    /// <summary>
    /// 获取最后错误代码
    /// </summary>
    [DllImport(DllName)]
    public static extern ErrorCode Everything_GetLastError();

    /// <summary>
    /// 检查 Everything 是否正在运行
    /// </summary>
    [DllImport(DllName)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool Everything_IsDBLoaded();

    /// <summary>
    /// 获取主版本号
    /// </summary>
    [DllImport(DllName)]
    public static extern uint Everything_GetMajorVersion();

    /// <summary>
    /// 获取次版本号
    /// </summary>
    [DllImport(DllName)]
    public static extern uint Everything_GetMinorVersion();

    /// <summary>
    /// 获取修订版本号
    /// </summary>
    [DllImport(DllName)]
    public static extern uint Everything_GetRevision();

    /// <summary>
    /// 获取构建版本号
    /// </summary>
    [DllImport(DllName)]
    public static extern uint Everything_GetBuildNumber();

    #endregion

    #region 辅助方法

    /// <summary>
    /// 将 FILETIME 转换为 DateTime
    /// </summary>
    public static DateTime FileTimeToDateTime(long fileTime)
    {
        if (fileTime == 0)
        {
            return DateTime.MinValue;
        }

        try
        {
            return DateTime.FromFileTime(fileTime);
        }
        catch
        {
            return DateTime.MinValue;
        }
    }

    /// <summary>
    /// 获取 Everything 版本字符串
    /// </summary>
    public static string GetVersionString()
    {
        try
        {
            var major = Everything_GetMajorVersion();
            var minor = Everything_GetMinorVersion();
            var revision = Everything_GetRevision();
            var build = Everything_GetBuildNumber();

            return $"{major}.{minor}.{revision}.{build}";
        }
        catch
        {
            return "Unknown";
        }
    }

    #endregion
}
