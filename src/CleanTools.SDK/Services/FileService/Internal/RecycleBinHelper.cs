using System.Runtime.InteropServices;

namespace CleanTools.SDK.Services.FileService.Internal;

/// <summary>
/// 回收站操作辅助类 - 使用 Shell API
/// </summary>
internal static class RecycleBinHelper
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct SHFILEOPSTRUCT
    {
        public IntPtr hwnd;
        public uint wFunc;
        [MarshalAs(UnmanagedType.LPWStr)]
        public string pFrom;
        [MarshalAs(UnmanagedType.LPWStr)]
        public string? pTo;
        public ushort fFlags;
        public bool fAnyOperationsAborted;
        public IntPtr hNameMappings;
        [MarshalAs(UnmanagedType.LPWStr)]
        public string? lpszProgressTitle;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHFileOperation(ref SHFILEOPSTRUCT lpFileOp);

    private const uint FO_DELETE = 0x0003;
    private const ushort FOF_ALLOWUNDO = 0x0040;
    private const ushort FOF_NOCONFIRMATION = 0x0010;
    private const ushort FOF_NOERRORUI = 0x0400;
    private const ushort FOF_SILENT = 0x0004;

    /// <summary>
    /// 将文件或目录移动到回收站
    /// </summary>
    /// <param name="path">文件或目录路径</param>
    /// <returns>是否成功</returns>
    public static bool MoveToRecycleBin(string path)
    {
        if (string.IsNullOrEmpty(path))
            return false;

        // 路径必须以双空字符结尾
        var fileOp = new SHFILEOPSTRUCT
        {
            wFunc = FO_DELETE,
            pFrom = path + '\0' + '\0',
            fFlags = FOF_ALLOWUNDO | FOF_NOCONFIRMATION | FOF_NOERRORUI | FOF_SILENT
        };

        var result = SHFileOperation(ref fileOp);
        return result == 0 && !fileOp.fAnyOperationsAborted;
    }

    /// <summary>
    /// 批量将文件移动到回收站
    /// </summary>
    /// <param name="paths">文件路径列表</param>
    /// <returns>成功移动的数量</returns>
    public static int MoveToRecycleBin(IEnumerable<string> paths)
    {
        var successCount = 0;
        foreach (var path in paths)
        {
            if (MoveToRecycleBin(path))
                successCount++;
        }
        return successCount;
    }
}
