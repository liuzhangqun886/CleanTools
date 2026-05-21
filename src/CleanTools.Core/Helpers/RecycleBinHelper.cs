using System.Runtime.InteropServices;
using System.Text;

namespace CleanTools.Core.Helpers;

/// <summary>
/// 回收站操作辅助类
/// </summary>
public static class RecycleBinHelper
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct SHFILEOPSTRUCT
    {
        public IntPtr hwnd;
        public uint wFunc;
        public string pFrom;
        public string? pTo;
        public ushort fFlags;
        public bool fAnyOperationsAborted;
        public IntPtr hNameMappings;
        public string? lpszProgressTitle;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHFileOperation(ref SHFILEOPSTRUCT FileOp);

    private const uint FO_DELETE = 0x0003;
    private const ushort FOF_ALLOWUNDO = 0x0040;           // 移到回收站
    private const ushort FOF_NOCONFIRMATION = 0x0010;      // 不显示确认对话框
    private const ushort FOF_NOERRORUI = 0x0400;           // 不显示错误对话框
    private const ushort FOF_SILENT = 0x0004;              // 静默模式
    private const ushort FOF_MULTIDESTFILES = 0x0001;      // 多文件操作

    /// <summary>
    /// 将文件移动到回收站（不显示任何对话框）
    /// </summary>
    /// <param name="filePath">文件路径</param>
    /// <returns>是否成功</returns>
    public static bool MoveToRecycleBin(string filePath)
    {
        try
        {
            var fileOp = new SHFILEOPSTRUCT
            {
                hwnd = IntPtr.Zero,
                wFunc = FO_DELETE,
                pFrom = filePath + '\0' + '\0',  // 双null结尾
                pTo = null,
                fFlags = FOF_ALLOWUNDO | FOF_NOCONFIRMATION | FOF_NOERRORUI | FOF_SILENT,
                fAnyOperationsAborted = false,
                hNameMappings = IntPtr.Zero,
                lpszProgressTitle = null
            };

            int result = SHFileOperation(ref fileOp);
            
            // 0 表示成功
            return result == 0 && !fileOp.fAnyOperationsAborted;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// 批量将文件移动到回收站（性能优化）
    /// </summary>
    /// <param name="filePaths">文件路径列表</param>
    /// <returns>成功删除的文件数量</returns>
    public static int MoveBatchToRecycleBin(IEnumerable<string> filePaths)
    {
        var pathList = filePaths.ToList();
        if (pathList.Count == 0)
            return 0;

        try
        {
            // 构建多文件路径字符串（每个路径用 \0 分隔，最后用 \0\0 结尾）
            var sb = new StringBuilder();
            foreach (var path in pathList)
            {
                sb.Append(path);
                sb.Append('\0');
            }
            sb.Append('\0'); // 双null结尾

            var fileOp = new SHFILEOPSTRUCT
            {
                hwnd = IntPtr.Zero,
                wFunc = FO_DELETE,
                pFrom = sb.ToString(),
                pTo = null,
                fFlags = FOF_ALLOWUNDO | FOF_NOCONFIRMATION | FOF_NOERRORUI | FOF_SILENT,
                fAnyOperationsAborted = false,
                hNameMappings = IntPtr.Zero,
                lpszProgressTitle = null
            };

            int result = SHFileOperation(ref fileOp);
            
            // 如果成功且未被中止，返回所有文件数量
            if (result == 0 && !fileOp.fAnyOperationsAborted)
            {
                return pathList.Count;
            }
            
            // 部分失败，返回0（调用者会回退到逐个删除）
            return 0;
        }
        catch
        {
            return 0;
        }
    }

    /// <summary>
    /// 将目录移动到回收站（不显示任何对话框）
    /// </summary>
    /// <param name="directoryPath">目录路径</param>
    /// <returns>是否成功</returns>
    public static bool MoveDirectoryToRecycleBin(string directoryPath)
    {
        return MoveToRecycleBin(directoryPath);
    }
}
