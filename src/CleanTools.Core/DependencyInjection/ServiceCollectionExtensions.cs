using CleanTools.Core.Cleaners;
using CleanTools.Core.Configuration;
using CleanTools.Core.Rules;
using CleanTools.Core.Services;
using CleanTools.Core.Services.Clean;
using CleanTools.Core.Services.Delete;
using CleanTools.Core.Services.Everything;
using CleanTools.Core.Services.File;
using CleanTools.Core.Services.FileIdentification;
using CleanTools.Core.Services.FileType;
using CleanTools.Core.Services.History;
using CleanTools.Core.Services.Scan;
using CleanTools.Core.Services.SmartScan;
using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CleanTools.Core.DependencyInjection;

/// <summary>
/// 服务注册扩展
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// 注册 CleanTools 核心服务
    /// </summary>
    public static IServiceCollection AddCleanToolsCore(
        this IServiceCollection services,
        IConfiguration? configuration = null)
    {
        // 注册配置
        if (configuration != null)
        {
            services.Configure<CleanToolsOptions>(
                configuration.GetSection(CleanToolsOptions.SectionName));
        }

        // 添加日志服务
        services.AddLogging();

        // Everything 服务
        services.AddEverythingServices();

        // 文件服务
        services.AddFileServices();

        // 扫描服务
        services.AddScanServices();

        // 清理服务
        services.AddCleanServices();

        // 删除服务
        services.AddDeleteServices();

        // 智能扫描服务
        services.AddSmartScanServices();

        // 规则引擎
        services.AddSingleton<RuleEngine>();

        // 数据库服务
        services.AddSingleton<IDatabaseService, DatabaseService>();

        // 白名单服务
        services.AddSingleton<IWhitelistService, WhitelistService>();

        // 历史记录服务
        services.AddHistoryServices();

        // 内置清理模块
        services.AddBuiltInCleaners();

        return services;
    }

    /// <summary>
    /// 注册 Everything 服务
    /// </summary>
    private static IServiceCollection AddEverythingServices(this IServiceCollection services)
    {
        services.AddSingleton<IEverythingService, EverythingService>();
        services.AddSingleton<EverythingChecker>();
        services.AddSingleton<EverythingGuideService>();
        services.AddSingleton<IQueryBuilder, QueryBuilder>();

        return services;
    }

    /// <summary>
    /// 注册文件服务
    /// </summary>
    private static IServiceCollection AddFileServices(this IServiceCollection services)
    {
        services.AddSingleton<IFileService, FileService>();
        services.AddSingleton<PathWhitelistService>();
        services.AddSingleton<FileTypeDatabase>();
        services.AddSingleton<IFileTypeService, FileTypeService>();
        services.AddSingleton<IFileTypeDescriptionService, FileTypeDescriptionService>();
        services.AddSingleton<DatabaseCsvService>();
        
        // 文件识别服务
        services.AddSingleton<FileIdentificationRuleEngine>();
        services.AddSingleton<IFileIdentificationService, FileIdentificationService>();

        return services;
    }

    /// <summary>
    /// 注册扫描服务
    /// </summary>
    private static IServiceCollection AddScanServices(this IServiceCollection services)
    {
        services.AddScoped<ScanService>();

        return services;
    }

    /// <summary>
    /// 注册清理服务
    /// </summary>
    private static IServiceCollection AddCleanServices(this IServiceCollection services)
    {
        services.AddScoped<CleanService>();

        return services;
    }

    /// <summary>
    /// 注册删除服务
    /// </summary>
    private static IServiceCollection AddDeleteServices(this IServiceCollection services)
    {
        services.AddSingleton<FastDeleteService>();
        services.AddSingleton<WindowsShellDeleteService>();
        services.AddSingleton<HybridDeleteService>();

        return services;
    }

    /// <summary>
    /// 注册智能扫描服务
    /// </summary>
    private static IServiceCollection AddSmartScanServices(this IServiceCollection services)
    {
        services.AddSingleton<PathDetectionService>();
        services.AddSingleton<ConfigFileDetectionService>();
        services.AddSingleton<HeuristicAnalysisService>();
        services.AddSingleton<SmartScanService>();

        return services;
    }

    /// <summary>
    /// 注册规则引擎
    /// </summary>
    private static IServiceCollection AddRuleEngine(this IServiceCollection services)
    {
        services.AddSingleton<RuleEngine>();

        return services;
    }

    /// <summary>
    /// 注册历史记录服务
    /// </summary>
    private static IServiceCollection AddHistoryServices(this IServiceCollection services)
    {
        services.AddSingleton<IHistoryService>(sp =>
        {
            var logger = sp.GetService<ILogger<HistoryService>>();
            var dbPath = Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                "data",
                "FileTypes.db");
            return new HistoryService(dbPath, logger);
        });

        return services;
    }

    /// <summary>
    /// 注册内置清理模块
    /// </summary>
    private static IServiceCollection AddBuiltInCleaners(this IServiceCollection services)
    {
        // =====================================================
        // 所有内置清理模块已迁移到新插件系统
        // =====================================================
        // 迁移完成列表：
        // RecycleBinCleaner -> com.cleantools.builtin.recyclebin
        // WindowsTempCleaner -> com.cleantools.builtin.windowstemp
        // ThumbnailCacheCleaner -> com.cleantools.builtin.thumbnailcache
        // PrefetchCleaner -> com.cleantools.builtin.prefetch
        // WindowsLogCleaner -> com.cleantools.builtin.windowslogs
        // ChromeCleaner -> com.cleantools.builtin.chrome
        // EdgeCleaner -> com.cleantools.builtin.edge
        // LargeFileCleaner -> com.cleantools.builtin.largefiles
        // CustomDirectoryCleaner -> com.cleantools.builtin.customdirectory
        
        // 所有模块现在通过 PluginManager 加载
        // 参见: src/Plugins/ 目录

        return services;
    }

}
