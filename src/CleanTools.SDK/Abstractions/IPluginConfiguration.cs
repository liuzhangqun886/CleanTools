namespace CleanTools.SDK.Abstractions;

/// <summary>
/// 插件配置服务
/// </summary>
public interface IPluginConfiguration
{
    /// <summary>
    /// 获取配置值
    /// </summary>
    /// <typeparam name="T">值类型</typeparam>
    /// <param name="key">配置键</param>
    /// <param name="defaultValue">默认值</param>
    /// <returns>配置值</returns>
    T Get<T>(string key, T defaultValue = default!);

    /// <summary>
    /// 设置配置值
    /// </summary>
    /// <typeparam name="T">值类型</typeparam>
    /// <param name="key">配置键</param>
    /// <param name="value">配置值</param>
    void Set<T>(string key, T value);

    /// <summary>
    /// 检查配置键是否存在
    /// </summary>
    /// <param name="key">配置键</param>
    /// <returns>是否存在</returns>
    bool Contains(string key);

    /// <summary>
    /// 删除配置键
    /// </summary>
    /// <param name="key">配置键</param>
    void Remove(string key);

    /// <summary>
    /// 保存配置到磁盘
    /// </summary>
    Task SaveAsync();

    /// <summary>
    /// 从磁盘加载配置
    /// </summary>
    Task LoadAsync();

    /// <summary>
    /// 重置配置为默认值
    /// </summary>
    Task ResetAsync();

    /// <summary>
    /// 获取配置分组
    /// </summary>
    /// <param name="sectionName">分组名称</param>
    /// <returns>分组配置</returns>
    IPluginConfiguration GetSection(string sectionName);
}
