using CleanTools.Core.DependencyInjection;
using CleanTools.Core.Services.Everything;
using CleanTools.Core.Services.FileType;
using CleanTools.SDK.Abstractions;
using CleanTools.SDK.Models;
using CleanTools.UI.Helpers;
using CleanTools.UI.Logging;
using CleanTools.UI.Services;
using CleanTools.UI.ViewModels;
using CleanTools.UI.Views;
using CleanTools.UI.Views.Windows;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;

namespace CleanTools.UI;

/// <summary>
/// App.xaml 的交互逻辑
/// </summary>
public partial class App : Application
{
    private IHost? _host;

    /// <summary>
    /// 获取依赖注入容器
    /// </summary>
    public IHost? ServiceHost => _host;

    /// <summary>
    /// 获取服务实例
    /// </summary>
    public static T? GetService<T>() where T : class
    {
        return (Current as App)?._host?.Services.GetService<T>();
    }

    // P/Invoke 声明用于 DPI 感知
    [DllImport("shcore.dll", SetLastError = true)]
    private static extern bool SetProcessDpiAwareness(ProcessDpiAwareness awareness);

    private enum ProcessDpiAwareness
    {
        Unaware = 0,
        SystemAware = 1,
        PerMonitorAware = 2
    }

    // 拖放消息过滤器
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool ChangeWindowMessageFilter(uint message, uint dwFlag);
    
    private const uint WM_DROPFILES = 0x0233;
    private const uint WM_COPYDATA = 0x004A;
    private const uint WM_COPYGLOBALDATA = 0x0049;
    private const uint MSGFLT_ADD = 1;

    public App()
    {
        // 在应用启动最早期设置拖放消息过滤器（解决管理员权限下的拖放问题）
        try
        {
            ChangeWindowMessageFilter(WM_DROPFILES, MSGFLT_ADD);
            ChangeWindowMessageFilter(WM_COPYDATA, MSGFLT_ADD);
            ChangeWindowMessageFilter(WM_COPYGLOBALDATA, MSGFLT_ADD);
        }
        catch (Exception ex)
        {
            // 某些系统可能不支持消息过滤器，记录后继续
            System.Diagnostics.Debug.WriteLine($"设置拖放消息过滤器失败: {ex.Message}");
        }

        // 启用 DPI 感知，使应用能正确适应 Windows 缩放设置
        try
        {
            SetProcessDpiAwareness(ProcessDpiAwareness.PerMonitorAware);
        }
        catch (Exception ex)
        {
            // 某些系统可能不支持 DPI 感知设置，记录后继续
            System.Diagnostics.Debug.WriteLine($"设置 DPI 感知失败: {ex.Message}");
        }

        // 全局异常处理，避免应用直接闪退
        this.DispatcherUnhandledException += App_DispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
        TaskScheduler.UnobservedTaskException += TaskScheduler_UnobservedTaskException;
    }

    /// <summary>
    /// 应用程序启动
    /// </summary>
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DebugHelper.ClearLog();
        DebugHelper.Log("=== 应用启动 ===");

        // 主题将在 ISettingsService 初始化后从 SQLite 加载（见下方）

        // 检查管理员权限（现在使用管理员服务进行提权操作，不再强制要求管理员权限）
        if (AdminHelper.IsRunningAsAdministrator())
        {
            DebugHelper.Log("以管理员权限运行");
        }
        else
        {
            DebugHelper.Log("以普通用户权限运行（清理系统文件时将启动管理员服务）");
        }

        // 1. 构建配置
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
            .Build();

        // 2. 构建主机和依赖注入容器
        _host = Host.CreateDefaultBuilder()
            .ConfigureServices((context, services) =>
            {
                // 注册配置
                services.AddSingleton<IConfiguration>(configuration);

                // 注册 CleanTools 核心服务
                services.AddCleanToolsCore(configuration);
                
                // 注册新插件系统
                // 先注册 PluginHost（不依赖 PluginManager）
                services.AddSingleton<CleanTools.PluginHost.PluginHost>(sp =>
                {
                    var logger = sp.GetRequiredService<ILogger<CleanTools.PluginHost.PluginHost>>();
                    var dialogService = sp.GetRequiredService<IDialogService>();
                    var navigationService = sp.GetRequiredService<INavigationService>();
                    
                    return new CleanTools.PluginHost.PluginHost(
                        logger,
                        () => Enumerable.Empty<PluginInfo>(), // 延迟获取
                        async (title, message) => await dialogService.ShowMessageAsync(title, message),
                        async (title, message) => await dialogService.ShowConfirmAsync(title, message),
                        async (message, type) => await Task.CompletedTask,
                        async (page) => await Task.CompletedTask
                    );
                });
                
                services.AddSingleton<CleanTools.SDK.Abstractions.IPluginHost>(sp => 
                    sp.GetRequiredService<CleanTools.PluginHost.PluginHost>());
                
                // 然后注册依赖 IPluginHost 的组件
                services.AddSingleton<CleanTools.PluginHost.Loaders.PluginManifestReader>();
                services.AddSingleton<CleanTools.PluginHost.Loaders.PluginLoader>();
                
                // 注册插件系统新组件
                services.AddSingleton<CleanTools.PluginHost.Discovery.IPluginManifestValidator, 
                    CleanTools.PluginHost.Discovery.PluginManifestValidator>();
                services.AddSingleton<CleanTools.PluginHost.Discovery.IPluginDiscoveryService, 
                    CleanTools.PluginHost.Discovery.PluginDiscoveryService>();
                services.AddSingleton<CleanTools.PluginHost.Discovery.IPluginDependencyResolver, 
                    CleanTools.PluginHost.Discovery.PluginDependencyResolver>();
                services.AddSingleton<CleanTools.PluginHost.Lifecycle.IPluginLifecycleManager, 
                    CleanTools.PluginHost.Lifecycle.PluginLifecycleManager>();
                services.AddSingleton<CleanTools.PluginHost.Services.IPluginStateRepository>(sp =>
                {
                    var logger = sp.GetRequiredService<ILogger<CleanTools.PluginHost.Services.PluginStateRepository>>();
                    var dbPath = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                        "CleanTools",
                        "cleantools.db");
                    return new CleanTools.PluginHost.Services.PluginStateRepository(logger, dbPath);
                });
                
                // 注册 PluginManager（注入所有依赖）
                services.AddSingleton<CleanTools.PluginHost.PluginManager>(sp =>
                {
                    var logger = sp.GetRequiredService<ILogger<CleanTools.PluginHost.PluginManager>>();
                    var host = sp.GetRequiredService<CleanTools.PluginHost.PluginHost>();
                    var manifestReader = sp.GetRequiredService<CleanTools.PluginHost.Loaders.PluginManifestReader>();
                    var pluginLoader = sp.GetRequiredService<CleanTools.PluginHost.Loaders.PluginLoader>();
                    var discoveryService = sp.GetService<CleanTools.PluginHost.Discovery.IPluginDiscoveryService>();
                    var lifecycleManager = sp.GetService<CleanTools.PluginHost.Lifecycle.IPluginLifecycleManager>();
                    var stateRepository = sp.GetService<CleanTools.PluginHost.Services.IPluginStateRepository>();
                    
                    return new CleanTools.PluginHost.PluginManager(
                        logger,
                        host,
                        sp,
                        manifestReader,
                        pluginLoader,
                        discoveryService,
                        lifecycleManager,
                        stateRepository);
                });

                // 注册配置服务
                services.AddSingleton<CleanTools.Core.Services.Config.IPluginConfigService, CleanTools.Core.Services.Config.PluginConfigService>();
                services.AddSingleton<CleanTools.Core.Services.Config.ISettingsService, CleanTools.Core.Services.Config.SqliteSettingsService>();

                // 注册报告导出服务
                services.AddSingleton<CleanTools.Core.Services.Report.IReportExportService, CleanTools.Core.Services.Report.ReportExportService>();

                // 注册 UI 服务
                services.AddSingleton<INavigationService, NavigationService>();
                services.AddSingleton<IDialogService, DialogService>();
                services.AddSingleton<IThemeService, ThemeService>();
                services.AddSingleton<ILanguageService, LanguageService>();
                services.AddSingleton<IWindowService, WindowService>();
                services.AddHttpClient<IPluginInstallService, PluginInstallService>();
                services.AddSingleton<IPluginTrashService, PluginTrashService>();
                
                // 注册管理员服务（用于需要提权的清理操作）
                services.AddSingleton<IAdminService, AdminService>();
                services.AddSingleton<CleanTools.SDK.Interfaces.IAdminDeleteService>(sp => 
                    new AdminDeleteServiceAdapter(sp.GetRequiredService<IAdminService>()));

                // 注册统一文件服务（高性能文件扫描和删除）
                services.AddSingleton<CleanTools.SDK.Services.FileService.IUnifiedFileService>(sp =>
                {
                    var adminService = sp.GetService<CleanTools.SDK.Interfaces.IAdminDeleteService>();
                    var whitelistService = sp.GetService<CleanTools.SDK.Interfaces.IWhitelistService>();
                    var logger = sp.GetService<ILogger<CleanTools.SDK.Services.FileService.UnifiedFileService>>();
                    return new CleanTools.SDK.Services.FileService.UnifiedFileService(adminService, whitelistService, logger);
                });

                // 注册统一文件服务辅助类
                services.AddSingleton<UnifiedFileServiceHelper>();

                // 注册 Everything 安装服务
                services.AddSingleton<EverythingInstaller>();

                // 注册 ViewModels
                services.AddTransient<MainViewModel>();
                services.AddTransient<ScanViewModel>();
                services.AddTransient<CleanViewModel>();
                services.AddTransient<PluginsViewModel>();
                services.AddTransient<ThirdPartyPluginsViewModel>();
                services.AddTransient<SettingsViewModel>();
                services.AddTransient<DatabaseManagementViewModel>();
                services.AddTransient<DiskAnalyzerViewModel>();
                services.AddTransient<EverythingGuideViewModel>();
                services.AddTransient<TableEditorViewModel>();
                services.AddTransient<CustomScanConfigViewModel>();
                services.AddTransient<RecycleBinConfigViewModel>();

                // 注册 Views
                services.AddTransient<MainWindow>();
                services.AddTransient<Views.Pages.ScanPage>();
                services.AddTransient<Views.Pages.CleanPage>();
                services.AddTransient<Views.Pages.PluginsPage>();
                services.AddTransient<Views.Pages.ThirdPartyPluginsPage>();
                services.AddTransient<Views.Pages.SettingsPage>();
                services.AddTransient<Views.Pages.DatabaseManagementPage>();
                services.AddTransient<Views.Pages.DiskAnalyzerPage>();
                services.AddTransient<Views.Pages.HelpPage>();
                services.AddTransient<Views.Pages.AboutPage>();
                services.AddTransient<Views.Dialogs.EverythingGuideDialog>();
                services.AddTransient<Views.Windows.TableEditorWindow>();
                services.AddTransient<Views.Windows.CustomScanConfigDialog>();
            })
            .ConfigureLogging(logging =>
            {
                logging.ClearProviders();
                logging.AddConsole();
                logging.AddDebug();
                logging.AddProvider(new FileLoggerProvider(Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory, 
                    "startup_debug.log")));
                logging.SetMinimumLevel(LogLevel.Information);
            })
            .Build();

        // 初始化文件类型服务
        try
        {
            var fileTypeService = _host.Services.GetRequiredService<IFileTypeService>();
            await fileTypeService.InitializeAsync();
            
            var descriptionService = _host.Services.GetRequiredService<IFileTypeDescriptionService>();
            await descriptionService.InitializeAsync();
        }
        catch (Exception ex)
        {
            DebugHelper.Log($"文件类型服务初始化失败: {ex.Message}");
        }

        await _host.StartAsync();
        DebugHelper.Log("主机已启动");

        // 从 SQLite 读取并应用主题
        try
        {
            var settingsService = _host.Services.GetRequiredService<CleanTools.Core.Services.Config.ISettingsService>();
            await settingsService.InitializeAsync();
            var isDark = await settingsService.GetAsync("theme.dark", true);
            var themeService = _host.Services.GetRequiredService<IThemeService>();
            themeService.SetTheme(isDark);
            DebugHelper.Log($"主题已从设置加载: {(isDark ? "暗色" : "亮色")}");
        }
        catch (Exception ex)
        {
            DebugHelper.Log($"从设置加载主题失败: {ex.Message}");
        }

        // 初始化语言服务
        try
        {
            var languageService = _host.Services.GetRequiredService<ILanguageService>();
            await languageService.InitializeAsync();
            DebugHelper.Log($"语言服务初始化完成，当前语言: {languageService.CurrentLanguage}");
        }
        catch (Exception ex)
        {
            DebugHelper.Log($"语言服务初始化失败: {ex.Message}");
        }

        // 2.5 加载插件
        try
        {
            DebugHelper.Log("开始加载插件");
            var pluginManager = _host.Services.GetRequiredService<CleanTools.PluginHost.PluginManager>();
            await pluginManager.LoadAllPluginsAsync();
            var loadedCount = pluginManager.GetAllPluginInfos().Count();
            DebugHelper.Log($"插件加载完成，共加载 {loadedCount} 个插件");
        }
        catch (Exception ex)
        {
            DebugHelper.Log($"插件加载失败: {ex.Message}");
        }

        // 3. 后台启动 Everything（不阻塞，扫描时再检查状态）
        try
        {
            DebugHelper.Log("初始化 Everything");
            var installer = _host.Services.GetRequiredService<EverythingInstaller>();

            // 检查是否有可用的 Everything（便携版或系统版）
            var portablePath = installer.GetPortableExePath();
            var isInstalled = installer.IsEverythingInstalled();

            if (portablePath != null)
            {
                DebugHelper.Log($"使用内置便携版 Everything: {portablePath}");
            }
            else if (isInstalled)
            {
                DebugHelper.Log("使用系统安装版 Everything");
            }
            else
            {
                DebugHelper.Log("警告: Everything 不可用，文件搜索功能将受限");
            }

            // 后台启动 Everything（不阻塞主界面，扫描时会检查并等待）
            if (isInstalled && !installer.IsEverythingRunning())
            {
                DebugHelper.Log("后台启动 Everything...");
                _ = Task.Run(() =>
                {
                    try
                    {
                        installer.TryStartEverything();
                        DebugHelper.Log("Everything 后台启动完成");
                    }
                    catch (Exception ex)
                    {
                        DebugHelper.Log($"后台启动 Everything 失败: {ex.Message}");
                    }
                });
            }
        }
        catch (Exception ex)
        {
            DebugHelper.Log($"Everything 初始化失败: {ex.Message}");
        }

        // 4. 显示主窗口
        try
        {
            DebugHelper.Log("准备显示主窗口");
            var mainWindow = _host.Services.GetRequiredService<MainWindow>();
            DebugHelper.Log("主窗口已创建");
            
            // 设置为应用的主窗口
            MainWindow = mainWindow;
            DebugHelper.Log("主窗口已设置为 Application.MainWindow");
            
            mainWindow.Show();
            DebugHelper.Log("主窗口已显示");
        }
        catch (Exception ex)
        {
            DebugHelper.Log($"主窗口错误: {ex.Message}");
            MessageBox.Show(
                $"显示主窗口失败:\n{ex.Message}\n\n{ex.StackTrace}",
                "主窗口错误",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown();
            return;
        }

        DebugHelper.Log("=== 启动完成 ===");
    }

    /// <summary>
    /// 应用程序退出
    /// </summary>
    protected override async void OnExit(ExitEventArgs e)
    {
        // 关闭 Everything 进程
        try
        {
            var processes = System.Diagnostics.Process.GetProcessesByName("Everything");
            foreach (var p in processes)
            {
                try
                {
                    p.Kill();
                    p.WaitForExit(3000);
                    DebugHelper.Log($"已关闭 Everything 进程 PID={p.Id}");
                }
                catch { }
            }
        }
        catch { }

        if (_host != null)
        {
            await _host.StopAsync();
            _host.Dispose();
        }

        base.OnExit(e);
    }

    private void App_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        DebugHelper.Log($"DispatcherUnhandledException: {e.Exception}");
        MessageBox.Show(
            $"发生未处理的异常:\n{e.Exception.Message}\n\n{e.Exception.StackTrace}",
            "应用错误",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        e.Handled = true;
    }

    private void CurrentDomain_UnhandledException(object? sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception ex)
        {
            DebugHelper.Log($"CurrentDomain UnhandledException: {ex}");
        }
        else
        {
            DebugHelper.Log($"CurrentDomain UnhandledException: {e.ExceptionObject}");
        }
    }

    private void TaskScheduler_UnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        DebugHelper.Log($"UnobservedTaskException: {e.Exception}");
        e.SetObserved();
    }
}

