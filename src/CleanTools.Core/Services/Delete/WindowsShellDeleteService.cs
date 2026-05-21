using CleanTools.SDK.Models;
using Microsoft.Extensions.Logging;
using System.Runtime.InteropServices;

namespace CleanTools.Core.Services.Delete;

/// <summary>
/// Windows Shell 批量删除服务
/// </summary>
public class WindowsShellDeleteService
{
    private readonly ILogger<WindowsShellDeleteService> _logger;

    public WindowsShellDeleteService(ILogger<WindowsShellDeleteService> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// 批量删除文件（使用 Windows Shell API）
    /// </summary>
    public async Task<bool> BatchDeleteAsync(
        IEnumerable<string> filePaths,
        bool moveToRecycleBin = true,
        CancellationToken cancellationToken = default)
    {
        var paths = filePaths.ToList();
        
        if (paths.Count == 0)
            return true;

        _logger.LogInformation("使用 Windows Shell API 批量删除 {Count} 个文件", paths.Count);

        return await Task.Run(() =>
        {
            try
            {
                // 将文件路径列表转换为双 null 结尾的字符串
                var pathsString = string.Join("\0", paths) + "\0\0";

                var fileOp = new SHFILEOPSTRUCT
                {
                    hwnd = IntPtr.Zero,
                    wFunc = FO_DELETE,
                    pFrom = pathsString,
                    pTo = null,
                    fFlags = FOF_NOCONFIRMATION | FOF_SILENT | FOF_NOERRORUI,
                    fAnyOperationsAborted = false,
                    hNameMappings = IntPtr.Zero,
                    lpszProgressTitle = null
                };

                if (moveToRecycleBin)
                {
                    fileOp.fFlags |= FOF_ALLOWUNDO;
                }

                int result = SHFileOperation(ref fileOp);
                
                if (result == 0 && !fileOp.fAnyOperationsAborted)
                {
                    _logger.LogInformation("批量删除成功");
                    return true;
                }
                else
                {
                    _logger.LogWarning("批量删除部分失败或被中止: Result={Result}, Aborted={Aborted}",
                        result, fileOp.fAnyOperationsAborted);
                    return false;
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "批量删除失败");
                return false;
            }
        }, cancellationToken);
    }

    #region Windows Shell API

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHFileOperation(ref SHFILEOPSTRUCT lpFileOp);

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

    private const uint FO_DELETE = 0x0003;
    private const ushort FOF_ALLOWUNDO = 0x0040;      // 移到回收站
    private const ushort FOF_NOCONFIRMATION = 0x0010; // 不显示确认对话框
    private const ushort FOF_SILENT = 0x0004;         // 不显示进度对话框
    private const ushort FOF_NOERRORUI = 0x0400;      // 不显示错误对话框

    #endregion
}
