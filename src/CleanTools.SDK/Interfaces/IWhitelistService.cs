using CleanTools.SDK.Models;

namespace CleanTools.SDK.Interfaces;

/// <summary>
/// 白名单服务接口
/// </summary>
public interface IWhitelistService
{
    /// <summary>
    /// 检查文件是否在白名单中
    /// </summary>
    Task<bool> IsWhitelistedAsync(string filePath);

    /// <summary>
    /// 批量检查文件（性能优化）
    /// </summary>
    Task<Dictionary<string, bool>> CheckFilesAsync(IEnumerable<string> filePaths);

    /// <summary>
    /// 过滤掉白名单文件
    /// </summary>
    Task<List<CleanItem>> FilterWhitelistedItemsAsync(List<CleanItem> items);

    /// <summary>
    /// 获取所有启用的规则
    /// </summary>
    Task<List<WhitelistRule>> GetEnabledRulesAsync();

    /// <summary>
    /// 获取所有规则
    /// </summary>
    Task<List<WhitelistRule>> GetAllRulesAsync();

    /// <summary>
    /// 添加规则
    /// </summary>
    Task<int> AddRuleAsync(WhitelistRule rule);

    /// <summary>
    /// 更新规则
    /// </summary>
    Task UpdateRuleAsync(WhitelistRule rule);

    /// <summary>
    /// 删除规则
    /// </summary>
    Task DeleteRuleAsync(int ruleId);

    /// <summary>
    /// 启用/禁用规则
    /// </summary>
    Task ToggleRuleAsync(int ruleId, bool isEnabled);

    /// <summary>
    /// 重新加载规则（刷新缓存）
    /// </summary>
    Task ReloadRulesAsync();

    /// <summary>
    /// 获取规则统计信息
    /// </summary>
    Task<Dictionary<string, int>> GetStatisticsAsync();
}
