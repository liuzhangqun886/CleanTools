namespace CleanTools.Core.Services.Config;

/// <summary>
/// 设置变更事件参数
/// </summary>
public class SettingChangedEventArgs : EventArgs
{
    public string Key { get; }
    public object? OldValue { get; }
    public object? NewValue { get; }

    public SettingChangedEventArgs(string key, object? oldValue, object? newValue)
    {
        Key = key;
        OldValue = oldValue;
        NewValue = newValue;
    }
}

/// <summary>
/// 应用程序设置服务接口
/// </summary>
public interface ISettingsService
{
    /// <summary>
    /// 获取设置值
    /// </summary>
    Task<T> GetAsync<T>(string key, T defaultValue);

    /// <summary>
    /// 设置值
    /// </summary>
    Task SetAsync<T>(string key, T value);

    /// <summary>
    /// 获取所有设置
    /// </summary>
    Task<Dictionary<string, object>> GetAllAsync();

    /// <summary>
    /// 删除设置
    /// </summary>
    Task DeleteAsync(string key);

    /// <summary>
    /// 重置所有设置为默认值
    /// </summary>
    Task ResetAllAsync();

    /// <summary>
    /// 初始化服务
    /// </summary>
    Task InitializeAsync();

    /// <summary>
    /// 设置变更事件
    /// </summary>
    event EventHandler<SettingChangedEventArgs>? SettingChanged;
}
