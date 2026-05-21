namespace CleanTools.SDK.Enums;

/// <summary>
/// 扫描模式
/// </summary>
public enum ScanMode
{
    /// <summary>
    /// 快速扫描（仅扫描常见位置）
    /// </summary>
    Quick,

    /// <summary>
    /// 深度扫描（全面扫描）
    /// </summary>
    Deep,

    /// <summary>
    /// 自定义扫描（用户指定路径）
    /// </summary>
    Custom
}
