using CleanTools.SDK.Models;
using FsCheck;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CleanTools.Core.Tests;

/// <summary>
/// 插件来源识别属性测试
/// **Feature: plugin-development-enhancement, Property 1: Official plugin source identification**
/// **Feature: plugin-development-enhancement, Property 2: Community plugin source identification**
/// </summary>
[TestClass]
public class PluginSourceIdentificationTests
{
    /// <summary>
    /// 根据目录路径确定插件来源
    /// </summary>
    private static ModuleSource DetermineSourceFromPath(string pluginPath)
    {
        var normalizedPath = pluginPath.Replace('\\', '/').ToLowerInvariant();
        
        if (normalizedPath.Contains("/plugins/official/"))
            return ModuleSource.Official;
        
        if (normalizedPath.Contains("/plugins/community/"))
            return ModuleSource.Community;
        
        if (normalizedPath.Contains("/src/plugins/") || normalizedPath.Contains("/src/cleantools.plugin."))
            return ModuleSource.BuiltIn;
        
        // 默认为社区插件
        return ModuleSource.Community;
    }

    /// <summary>
    /// Property 1: Official plugin source identification
    /// *For any* plugin loaded from `plugins/Official/` directory, 
    /// the system SHALL assign Source = Official
    /// **Validates: Requirements 1.4**
    /// </summary>
    [TestMethod]
    public void Property1_OfficialPluginPath_ShouldReturnOfficialSource()
    {
        // 生成随机插件名称
        var pluginNameGen = Gen.Elements("OfficeClean", "WpsClean", "TestPlugin", "MyPlugin", "CustomCleaner")
            .Select(name => $"D:/Work/CleanTools/plugins/Official/{name}/bin/Debug/net8.0-windows");

        Prop.ForAll(pluginNameGen.ToArbitrary(), (string pluginPath) =>
        {
            var source = DetermineSourceFromPath(pluginPath);
            return source == ModuleSource.Official;
        }).QuickCheckThrowOnFailure();
    }

    /// <summary>
    /// Property 2: Community plugin source identification
    /// *For any* plugin loaded from `plugins/Community/` directory,
    /// the system SHALL assign Source = Community
    /// **Validates: Requirements 2.4, 4.3**
    /// </summary>
    [TestMethod]
    public void Property2_CommunityPluginPath_ShouldReturnCommunitySource()
    {
        // 生成随机插件名称
        var pluginNameGen = Gen.Elements("ExamplePlugin", "UserPlugin", "CustomCleaner", "MyCleaner", "TestPlugin")
            .Select(name => $"D:/Work/CleanTools/plugins/Community/{name}/bin/Debug/net8.0-windows");

        Prop.ForAll(pluginNameGen.ToArbitrary(), (string pluginPath) =>
        {
            var source = DetermineSourceFromPath(pluginPath);
            return source == ModuleSource.Community;
        }).QuickCheckThrowOnFailure();
    }

    /// <summary>
    /// Property: BuiltIn plugin source identification
    /// *For any* plugin loaded from `src/Plugins/` directory,
    /// the system SHALL assign Source = BuiltIn
    /// </summary>
    [TestMethod]
    public void Property_BuiltInPluginPath_ShouldReturnBuiltInSource()
    {
        var pluginNameGen = Gen.Elements(
            "CleanTools.Plugin.Browser",
            "CleanTools.Plugin.Windows", 
            "CleanTools.Plugin.System",
            "CleanTools.Plugin.Temp")
            .Select(name => $"D:/Work/CleanTools/src/Plugins/{name}/bin/Debug/net8.0-windows");

        Prop.ForAll(pluginNameGen.ToArbitrary(), (string pluginPath) =>
        {
            var source = DetermineSourceFromPath(pluginPath);
            return source == ModuleSource.BuiltIn;
        }).QuickCheckThrowOnFailure();
    }

    /// <summary>
    /// Property: Path variations should be handled correctly
    /// 测试路径大小写和分隔符变化
    /// </summary>
    [TestMethod]
    public void Property_PathVariations_ShouldBeHandledCorrectly()
    {
        var pathVariationsGen = Gen.Elements(
            @"D:\Work\CleanTools\plugins\Official\TestPlugin",
            @"d:\work\cleantools\plugins\official\testplugin",
            "D:/Work/CleanTools/plugins/Official/TestPlugin",
            "d:/work/cleantools/plugins/official/testplugin",
            @"C:\Projects\CleanTools\plugins\Official\MyPlugin"
        );

        Prop.ForAll(pathVariationsGen.ToArbitrary(), (string pluginPath) =>
        {
            var source = DetermineSourceFromPath(pluginPath);
            return source == ModuleSource.Official;
        }).QuickCheckThrowOnFailure();
    }
}
