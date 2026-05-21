using System.Collections.Generic;

namespace CleanTools.SDK.Models;

/// <summary>
/// 插件参数配置
/// </summary>
public class PluginParameters
{
    /// <summary>
    /// 参数定义列表
    /// </summary>
    public List<ParameterDefinition> Parameters { get; set; } = new();
}

/// <summary>
/// 参数定义
/// </summary>
public class ParameterDefinition
{
    /// <summary>
    /// 参数ID
    /// </summary>
    public string Id { get; set; } = string.Empty;
    
    /// <summary>
    /// 参数名称
    /// </summary>
    public string Name { get; set; } = string.Empty;
    
    /// <summary>
    /// 参数描述
    /// </summary>
    public string Description { get; set; } = string.Empty;
    
    /// <summary>
    /// 参数类型
    /// </summary>
    public ParameterType Type { get; set; }
    
    /// <summary>
    /// 默认值
    /// </summary>
    public object? DefaultValue { get; set; }
    
    /// <summary>
    /// 最小值（用于Slider）
    /// </summary>
    public object? MinValue { get; set; }
    
    /// <summary>
    /// 最大值（用于Slider）
    /// </summary>
    public object? MaxValue { get; set; }
    
    /// <summary>
    /// 选项列表（用于Dropdown）
    /// </summary>
    public List<string> Options { get; set; } = new();
    
    /// <summary>
    /// 当前值
    /// </summary>
    public object? Value { get; set; }
}

/// <summary>
/// 参数类型
/// </summary>
public enum ParameterType
{
    /// <summary>
    /// 滑块
    /// </summary>
    Slider,
    
    /// <summary>
    /// 复选框
    /// </summary>
    CheckBox,
    
    /// <summary>
    /// 文本框
    /// </summary>
    TextBox,
    
    /// <summary>
    /// 下拉框
    /// </summary>
    Dropdown,
    
    /// <summary>
    /// 数字输入框
    /// </summary>
    Number
}
