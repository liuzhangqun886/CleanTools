using SdkInterfaces = CleanTools.SDK.Interfaces;

namespace CleanTools.UI.Services;

/// <summary>
/// 管理员删除服务适配器 - 将 UI 的 IAdminService 适配到 SDK 的 IAdminDeleteService
/// </summary>
public class AdminDeleteServiceAdapter : SdkInterfaces.IAdminDeleteService
{
    private readonly IAdminService _adminService;

    public AdminDeleteServiceAdapter(IAdminService adminService)
    {
        _adminService = adminService ?? throw new ArgumentNullException(nameof(adminService));
    }

    public async Task<bool> IsAvailableAsync()
    {
        return await _adminService.IsAvailableAsync();
    }

    public async Task<SdkInterfaces.AdminDeleteResult> DeleteAsync(IEnumerable<string> paths, bool moveToRecycleBin = true)
    {
        var uiResult = await _adminService.DeleteAsync(paths, moveToRecycleBin);
        
        return new SdkInterfaces.AdminDeleteResult
        {
            Success = uiResult.Success,
            DeletedCount = uiResult.DeletedCount,
            FailedCount = uiResult.FailedCount,
            FreedSpace = uiResult.FreedSpace,
            ErrorMessage = uiResult.ErrorMessage,
            Results = uiResult.Results.Select(r => new SdkInterfaces.AdminDeleteItemResult
            {
                Path = r.Path,
                Success = r.Success,
                Size = r.Size,
                ErrorMessage = r.ErrorMessage
            }).ToList()
        };
    }

    public async Task<bool> DeleteSingleAsync(string path, bool moveToRecycleBin = true)
    {
        var result = await _adminService.DeleteAsync(new[] { path }, moveToRecycleBin);
        return result.Success && result.DeletedCount > 0;
    }
}
