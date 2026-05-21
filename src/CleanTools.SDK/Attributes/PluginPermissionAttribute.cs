using CleanTools.SDK.Enums;

namespace CleanTools.SDK.Attributes;

/// <summary>
/// 插件权限声明特性
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = true)]
public class PluginPermissionAttribute : Attribute
{
    /// <summary>
    /// 所需权限
    /// </summary>
    public PluginPermission Permission { get; }

    /// <summary>
    /// 初始化插件权限特性
    /// </summary>
    /// <param name="permission">所需权限</param>
    public PluginPermissionAttribute(PluginPermission permission)
    {
        Permission = permission;
    }
}
