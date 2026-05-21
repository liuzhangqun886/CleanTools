using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Runtime.Versioning;
using System.Text;
using Microsoft.Extensions.Logging;

namespace CleanTools.Plugins.RogueSoftware.Detection;

/// <summary>
/// 快捷方式信息
/// </summary>
public class ShortcutInfo
{
    /// <summary>目标路径</summary>
    public string? TargetPath { get; set; }

    /// <summary>参数</summary>
    public string? Arguments { get; set; }

    /// <summary>工作目录</summary>
    public string? WorkingDirectory { get; set; }

    /// <summary>图标路径</summary>
    public string? IconPath { get; set; }

    /// <summary>描述</summary>
    public string? Description { get; set; }

    /// <summary>是否解析成功</summary>
    public bool IsValid { get; set; }

    /// <summary>错误信息</summary>
    public string? ErrorMessage { get; set; }

    /// <summary>静态无效实例</summary>
    public static ShortcutInfo Invalid(string? error = null) => new()
    {
        IsValid = false,
        ErrorMessage = error
    };
}

/// <summary>
/// 快捷方式解析器
/// 使用 COM 接口 IShellLink 解析 .lnk 文件
/// </summary>
[SupportedOSPlatform("windows")]
public class ShortcutResolver
{
    private readonly ILogger? _logger;

    public ShortcutResolver(ILogger? logger = null)
    {
        _logger = logger;
    }

    /// <summary>
    /// 解析快捷方式文件
    /// </summary>
    public ShortcutInfo Resolve(string shortcutPath)
    {
        if (string.IsNullOrEmpty(shortcutPath) || !File.Exists(shortcutPath))
        {
            return ShortcutInfo.Invalid("文件不存在");
        }

        if (!shortcutPath.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
        {
            return ShortcutInfo.Invalid("不是快捷方式文件");
        }

        try
        {
            return ResolveInternal(shortcutPath);
        }
        catch (Exception ex)
        {
            _logger?.LogDebug(ex, "解析快捷方式失败: {Path}", shortcutPath);
            return ShortcutInfo.Invalid(ex.Message);
        }
    }

    private ShortcutInfo ResolveInternal(string shortcutPath)
    {
        IShellLink? link = null;
        try
        {
            // 创建 ShellLink 对象
            link = (IShellLink)new ShellLink();
            var file = (IPersistFile)link;

            // 加载快捷方式文件
            file.Load(shortcutPath, STGM_READ);

            // 读取目标路径
            var targetBuilder = new StringBuilder(260);
            var findData = new WIN32_FIND_DATA();
            link.GetPath(targetBuilder, targetBuilder.Capacity, out findData, SLGP_FLAGS.SLGP_RAWPATH);
            var targetPath = targetBuilder.ToString();

            // 读取参数
            var argsBuilder = new StringBuilder(1024);
            link.GetArguments(argsBuilder, argsBuilder.Capacity);
            var arguments = argsBuilder.ToString();

            // 读取工作目录
            var workDirBuilder = new StringBuilder(260);
            link.GetWorkingDirectory(workDirBuilder, workDirBuilder.Capacity);
            var workingDirectory = workDirBuilder.ToString();

            // 读取描述
            var descBuilder = new StringBuilder(1024);
            link.GetDescription(descBuilder, descBuilder.Capacity);
            var description = descBuilder.ToString();

            // 读取图标
            var iconBuilder = new StringBuilder(260);
            link.GetIconLocation(iconBuilder, iconBuilder.Capacity, out int iconIndex);
            var iconPath = iconBuilder.ToString();

            var result = new ShortcutInfo
            {
                IsValid = true,
                TargetPath = string.IsNullOrEmpty(targetPath) ? null : targetPath,
                Arguments = string.IsNullOrEmpty(arguments) ? null : arguments,
                WorkingDirectory = string.IsNullOrEmpty(workingDirectory) ? null : workingDirectory,
                Description = string.IsNullOrEmpty(description) ? null : description,
                IconPath = string.IsNullOrEmpty(iconPath) ? null : iconPath
            };

            _logger?.LogDebug("解析快捷方式: {Shortcut} -> {Target}",
                Path.GetFileName(shortcutPath), result.TargetPath);

            return result;
        }
        finally
        {
            if (link != null)
            {
                Marshal.ReleaseComObject(link);
            }
        }
    }

    #region COM Interfaces and Classes

    private const int STGM_READ = 0;

    [Flags]
    private enum SLGP_FLAGS
    {
        SLGP_SHORTPATH = 0x1,
        SLGP_UNCPRIORITY = 0x2,
        SLGP_RAWPATH = 0x4
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WIN32_FIND_DATA
    {
        public uint dwFileAttributes;
        public FILETIME ftCreationTime;
        public FILETIME ftLastAccessTime;
        public FILETIME ftLastWriteTime;
        public uint nFileSizeHigh;
        public uint nFileSizeLow;
        public uint dwReserved0;
        public uint dwReserved1;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string cFileName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 14)]
        public string cAlternateFileName;
    }

    [ComImport]
    [Guid("00021401-0000-0000-C000-000000000046")]
    private class ShellLink
    {
    }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("000214F9-0000-0000-C000-000000000046")]
    private interface IShellLink
    {
        void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszFile,
            int cchMaxPath, out WIN32_FIND_DATA pfd, SLGP_FLAGS fFlags);

        void GetIDList(out IntPtr ppidl);
        void SetIDList(IntPtr pidl);

        void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszName,
            int cchMaxName);

        void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string pszName);

        void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszDir,
            int cchMaxPath);

        void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string pszDir);

        void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszArgs,
            int cchMaxPath);

        void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string pszArgs);

        void GetHotkey(out short pwHotkey);
        void SetHotkey(short wHotkey);
        void GetShowCmd(out int piShowCmd);
        void SetShowCmd(int iShowCmd);

        void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszIconPath,
            int cchIconPath, out int piIcon);

        void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string pszIconPath, int iIcon);
        void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string pszPathRel, uint dwReserved);
        void Resolve(IntPtr hwnd, uint fFlags);
        void SetPath([MarshalAs(UnmanagedType.LPWStr)] string pszFile);
    }

    #endregion
}
