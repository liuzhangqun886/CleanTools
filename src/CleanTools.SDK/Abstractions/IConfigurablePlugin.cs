namespace CleanTools.SDK.Abstractions;

/// <summary>
/// 可配置插件接口
/// </summary>
public interface IConfigurablePlugin
{
    /// <summary>
    /// 获取配置的JSON字符串
    /// </summary>
    string GetConfigJson();
    
    /// <summary>
    /// 设置配置的JSON字符串
    /// </summary>
    void SetConfigJson(string json);
}
