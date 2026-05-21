using CleanTools.Core.Models;

namespace CleanTools.Core.Services.FileIdentification;

/// <summary>
/// 文件识别服务接口
/// </summary>
public interface IFileIdentificationService
{
    /// <summary>
    /// 识别文件并返回文件类型信息
    /// </summary>
    Task<FileIdentificationResult> IdentifyFileAsync(string filePath, long? fileSize = null);
    
    /// <summary>
    /// 获取文件描述（用于 UI 显示）
    /// </summary>
    Task<string> GetFileDescriptionAsync(string filePath, long? fileSize = null);
    
    /// <summary>
    /// 批量识别文件
    /// </summary>
    Task<Dictionary<string, FileIdentificationResult>> IdentifyFilesAsync(IEnumerable<string> filePaths);
    
    /// <summary>
    /// 添加文件识别规则
    /// </summary>
    Task<int> AddRuleAsync(FileIdentificationRule rule);
    
    /// <summary>
    /// 更新规则
    /// </summary>
    Task UpdateRuleAsync(FileIdentificationRule rule);
    
    /// <summary>
    /// 删除规则
    /// </summary>
    Task DeleteRuleAsync(int ruleId);
    
    /// <summary>
    /// 获取所有规则
    /// </summary>
    Task<List<FileIdentificationRule>> GetAllRulesAsync();
    
    /// <summary>
    /// 获取启用的规则
    /// </summary>
    Task<List<FileIdentificationRule>> GetEnabledRulesAsync();
    
    /// <summary>
    /// 重新加载规则缓存
    /// </summary>
    Task ReloadRulesAsync();
}
