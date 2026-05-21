namespace CleanTools.SDK.Abstractions;

/// <summary>
/// 注册表服务接口
/// </summary>
public interface IRegistryService
{
    /// <summary>
    /// 读取注册表值
    /// </summary>
    /// <param name="keyPath">注册表键路径</param>
    /// <param name="valueName">值名称</param>
    /// <returns>注册表值</returns>
    Task<object?> ReadValueAsync(string keyPath, string valueName);

    /// <summary>
    /// 写入注册表值
    /// </summary>
    /// <param name="keyPath">注册表键路径</param>
    /// <param name="valueName">值名称</param>
    /// <param name="value">值</param>
    Task WriteValueAsync(string keyPath, string valueName, object value);

    /// <summary>
    /// 删除注册表键
    /// </summary>
    /// <param name="keyPath">注册表键路径</param>
    /// <param name="recursive">是否递归删除</param>
    Task<bool> DeleteKeyAsync(string keyPath, bool recursive = false);

    /// <summary>
    /// 删除注册表值
    /// </summary>
    /// <param name="keyPath">注册表键路径</param>
    /// <param name="valueName">值名称</param>
    Task<bool> DeleteValueAsync(string keyPath, string valueName);

    /// <summary>
    /// 检查注册表键是否存在
    /// </summary>
    /// <param name="keyPath">注册表键路径</param>
    /// <returns>是否存在</returns>
    Task<bool> KeyExistsAsync(string keyPath);

    /// <summary>
    /// 检查注册表值是否存在
    /// </summary>
    /// <param name="keyPath">注册表键路径</param>
    /// <param name="valueName">值名称</param>
    /// <returns>是否存在</returns>
    Task<bool> ValueExistsAsync(string keyPath, string valueName);

    /// <summary>
    /// 获取子键列表
    /// </summary>
    /// <param name="keyPath">注册表键路径</param>
    /// <returns>子键名称列表</returns>
    Task<IEnumerable<string>> GetSubKeyNamesAsync(string keyPath);

    /// <summary>
    /// 获取值名称列表
    /// </summary>
    /// <param name="keyPath">注册表键路径</param>
    /// <returns>值名称列表</returns>
    Task<IEnumerable<string>> GetValueNamesAsync(string keyPath);
}
