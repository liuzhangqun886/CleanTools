using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;
using CleanTools.Core.Services.Everything;
using CleanTools.SDK.Abstractions;
using CleanTools.UI.Services;
using CleanTools.UI.ViewModels;

namespace CleanTools.UI;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private readonly INavigationService _navigationService;
    private readonly EverythingGuideService _everythingService;
    private readonly IDatabaseService _databaseService;
    private readonly DispatcherTimer _statusTimer;
    private readonly UIStateManager _uiStateManager;
    private DispatcherTimer? _saveStateTimer;

    public MainWindow(
        MainViewModel viewModel,
        INavigationService navigationService,
        EverythingGuideService everythingService,
        IDatabaseService databaseService)
    {
        try
        {
            DebugHelper.Log("MainWindow 构造函数开始");
            InitializeComponent();
            DebugHelper.Log("InitializeComponent 完成");

            _viewModel = viewModel;
            _navigationService = navigationService;
            _everythingService = everythingService;
            _databaseService = databaseService;
            _uiStateManager = UIStateManager.Instance;

            DataContext = _viewModel;
            DebugHelper.Log("DataContext 已设置");

            // 状态定时器已移至 ScanViewModel
            _statusTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(5)
            };
            // 不再启动定时器，状态指示器已移至 ScanPage

            // 设置导航框架
            _navigationService.SetFrame(ContentFrame);
            DebugHelper.Log("导航框架已设置");

            // 绑定侧边栏导航事件
            Sidebar.NavigationRequested += OnSidebarNavigationRequested;
            
            // 监听侧边栏折叠状态变化
            Sidebar.IsCollapsedChanged += OnSidebarIsCollapsedChanged;

            // 窗口加载后初始化导航和计算窗体大小
            Loaded += (s, e) =>
            {
                DebugHelper.Log("MainWindow Loaded 事件触发");
                try
                {
                    // 恢复窗口状态
                    RestoreWindowState();
                    
                    // 恢复侧边栏状态
                    RestoreSidebarState();
                    
                    _viewModel.InitializeNavigation();
                    DebugHelper.Log("导航初始化完成");
                }
                catch (Exception ex)
                {
                    DebugHelper.Log($"导航初始化失败: {ex.Message}");
                    MessageBox.Show($"导航初始化失败:\n{ex.Message}\n\n{ex.StackTrace}", "错误");
                }
            };

            // 监听窗口状态变化，更新样式
            StateChanged += OnWindowStateChanged;
            
            // 监听窗口位置和大小变化
            LocationChanged += OnWindowLocationOrSizeChanged;
            SizeChanged += OnWindowLocationOrSizeChanged;

            // 监听窗口关闭事件
            Closing += (s, e) =>
            {
                DebugHelper.Log("MainWindow 正在关闭");
                SaveWindowState();
                SaveSidebarState();
            };

            Closed += (s, e) =>
            {
                DebugHelper.Log("MainWindow 已关闭");
                // 由于使用 OnExplicitShutdown 模式，需要显式关闭应用程序
                Application.Current.Shutdown();
            };

            DebugHelper.Log("MainWindow 构造函数完成");
        }
        catch (Exception ex)
        {
            DebugHelper.Log($"MainWindow 构造失败: {ex.Message}");
            throw;
        }
    }

    /// <summary>
    /// 窗口状态变化事件处理
    /// </summary>
    private void OnWindowStateChanged(object? sender, EventArgs e)
    {
        if (WindowState == System.Windows.WindowState.Maximized)
        {
            // 最大化时移除圆角和阴影
            MainBorder.CornerRadius = new CornerRadius(0);
            MainBorder.Effect = null;
            MainBorder.BorderThickness = new Thickness(0);
        }
        else
        {
            // 还原时添加圆角和阴影
            MainBorder.CornerRadius = new CornerRadius(8);
            MainBorder.Effect = new System.Windows.Media.Effects.DropShadowEffect
            {
                BlurRadius = 15,
                ShadowDepth = 0,
                Opacity = 0.3,
                Color = Colors.Black
            };
            MainBorder.BorderThickness = new Thickness(1);
        }
    }

    /// <summary>
    /// 更新状态指示器（已移至 ScanPage，此处保留空实现以兼容定时器）
    /// </summary>
    private void UpdateStatusIndicators(object? sender, EventArgs? e)
    {
        // 状态指示器已移至 ScanPage，由 ScanViewModel 管理
        // 此方法保留以兼容定时器，但不再执行任何操作
    }

    /// <summary>
    /// 计算并设置窗体大小（黄金比例：宽 45% × 高 65%）
    /// </summary>
    private void CalculateAndSetWindowSize()
    {
        try
        {
            // 获取屏幕工作区大小
            var workArea = SystemParameters.WorkArea;
            
            // 黄金比例计算：宽度 45%，高度 65%
            double windowWidth = workArea.Width * 0.45;
            double windowHeight = workArea.Height * 0.65;
            
            // 应用窗体大小
            this.Width = windowWidth;
            this.Height = windowHeight;
            
            // 居中显示
            this.Left = workArea.Left + (workArea.Width - windowWidth) / 2;
            this.Top = workArea.Top + (workArea.Height - windowHeight) / 2;
            
            DebugHelper.Log($"窗体大小已设置: {windowWidth:F0}×{windowHeight:F0}, 位置: ({this.Left:F0}, {this.Top:F0})");
        }
        catch (Exception ex)
        {
            DebugHelper.Log($"计算窗体大小失败: {ex.Message}");
        }
    }

    /// <summary>
    /// 侧边栏折叠状态变化事件处理
    /// </summary>
    private void OnSidebarIsCollapsedChanged(object? sender, bool isCollapsed)
    {
        // 使用动画同步更新 SidebarColumn 的宽度
        double targetWidth;
        if (isCollapsed)
        {
            targetWidth = Views.Controls.CollapsibleSidebar.CollapsedWidth;
        }
        else
        {
            // 使用保存的宽度或默认宽度
            var state = _uiStateManager.LoadSidebarState();
            targetWidth = state.Width > Views.Controls.CollapsibleSidebar.CollapsedWidth 
                ? state.Width 
                : Views.Controls.CollapsibleSidebar.DefaultExpandedWidth;
        }
        
        // 使用动画平滑过渡列宽度
        AnimateSidebarColumnWidth(targetWidth);
        
        // 保存状态
        SaveSidebarState();
    }
    
    /// <summary>
    /// 动画改变侧边栏列宽度
    /// </summary>
    private void AnimateSidebarColumnWidth(double targetWidth)
    {
        var currentWidth = SidebarColumn.Width.Value;
        if (double.IsNaN(currentWidth) || currentWidth <= 0)
        {
            currentWidth = Sidebar.IsCollapsed 
                ? Views.Controls.CollapsibleSidebar.CollapsedWidth 
                : Views.Controls.CollapsibleSidebar.DefaultExpandedWidth;
        }
        
        var duration = TimeSpan.FromMilliseconds(450);
        
        // 动画期间隐藏 GridSplitter 避免出现竖线
        SidebarSplitter.Visibility = Visibility.Collapsed;
        
        // 使用 CompositionTarget.Rendering 来更新 GridLength（因为 GridLength 不支持直接动画）
        var startTime = DateTime.Now;
        var startWidth = currentWidth;
        var widthDelta = targetWidth - currentWidth;
        
        System.Windows.Media.CompositionTarget.Rendering += UpdateColumnWidth;
        
        void UpdateColumnWidth(object? s, EventArgs e)
        {
            var elapsed = (DateTime.Now - startTime).TotalMilliseconds;
            var progress = Math.Min(elapsed / duration.TotalMilliseconds, 1.0);
            
            // 使用 CubicEase EaseInOut 缓动函数
            var easedProgress = progress < 0.5 
                ? 4 * progress * progress * progress 
                : 1 - Math.Pow(-2 * progress + 2, 3) / 2;
            
            var newWidth = startWidth + widthDelta * easedProgress;
            SidebarColumn.Width = new GridLength(newWidth);
            
            if (progress >= 1.0)
            {
                System.Windows.Media.CompositionTarget.Rendering -= UpdateColumnWidth;
                SidebarColumn.Width = new GridLength(targetWidth);
                // 动画完成后恢复 GridSplitter
                SidebarSplitter.Visibility = Visibility.Visible;
            }
        }
    }

    /// <summary>
    /// 侧边栏导航请求事件处理
    /// </summary>
    private void OnSidebarNavigationRequested(object? sender, Models.NavigationItem item)
    {
        try
        {
            DebugHelper.Log($"[MainWindow] OnSidebarNavigationRequested: Title={item.Title}, PageType={item.PageType?.FullName ?? "null"}");
            // 根据导航项执行相应的导航命令
            if (item.PageType == typeof(Views.Pages.ScanPage))
            {
                _viewModel.NavigateToScanCommand.Execute(null);
            }
            else if (item.PageType == typeof(Views.Pages.PluginsPage))
            {
                _viewModel.NavigateToPluginsCommand.Execute(item.Parameter);
            }
            else if (item.PageType == typeof(Views.Pages.ThirdPartyPluginsPage))
            {
                _viewModel.NavigateToThirdPartyPluginsCommand.Execute(null);
            }
            else if (item.PageType == typeof(Views.Pages.DiskAnalyzerPage))
            {
                DebugHelper.Log($"[MainWindow] 匹配到 DiskAnalyzerPage，调用 NavigateToDiskAnalyzerCommand");
                _viewModel.NavigateToDiskAnalyzerCommand.Execute(null);
            }
            else if (item.PageType == typeof(Views.Pages.DatabaseManagementPage))
            {
                _viewModel.NavigateToDatabaseCommand.Execute(null);
            }
            else if (item.PageType == typeof(Views.Pages.SettingsPage))
            {
                _viewModel.NavigateToSettingsCommand.Execute(null);
            }
            else if (item.PageType == typeof(Views.Pages.HelpPage))
            {
                _viewModel.NavigateToHelpCommand.Execute(null);
            }
            else if (item.PageType == typeof(Views.Pages.AboutPage))
            {
                _viewModel.NavigateToAboutCommand.Execute(null);
            }
            else
            {
                DebugHelper.Log($"[MainWindow] 警告: 没有匹配到任何 PageType，PageType={item.PageType?.FullName ?? "null"}");
            }

            DebugHelper.Log($"导航到: {item.Title}");
        }
        catch (Exception ex)
        {
            DebugHelper.Log($"导航失败: {ex.Message}");
        }
    }

    /// <summary>
    /// GridSplitter 拖动事件处理
    /// </summary>
    private void SidebarSplitter_DragDelta(object sender, DragDeltaEventArgs e)
    {
        // 获取当前列宽度
        var currentWidth = SidebarColumn.Width.Value;
        var newWidth = currentWidth + e.HorizontalChange;

        // 计算动态最大宽度（窗口宽度的 40%，但不超过 400）
        var maxWidth = Math.Min(400, this.ActualWidth * 0.4);
        
        // 应用最小/最大宽度限制
        newWidth = Math.Max(60, Math.Min(maxWidth, newWidth));

        // 更新列宽度和侧边栏宽度
        SidebarColumn.Width = new GridLength(newWidth);
        Sidebar.Width = newWidth;
        Sidebar.SidebarWidth = newWidth;

        // 防抖动保存状态（延迟 500ms）
        _saveStateTimer?.Stop();
        _saveStateTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(500)
        };
        _saveStateTimer.Tick += (s, args) =>
        {
            _saveStateTimer.Stop();
            SaveSidebarState();
        };
        _saveStateTimer.Start();
    }

    #region 窗口状态持久化

    /// <summary>
    /// 恢复窗口状态
    /// </summary>
    private void RestoreWindowState()
    {
        try
        {
            var state = _uiStateManager.LoadWindowState();
            
            // 恢复窗口位置和大小
            this.Left = state.Left;
            this.Top = state.Top;
            this.Width = state.Width;
            this.Height = state.Height;
            
            // 恢复最大化状态
            if (state.IsMaximized)
            {
                this.WindowState = System.Windows.WindowState.Maximized;
            }
            
            DebugHelper.Log($"窗口状态已恢复: {state.Width}×{state.Height}, 位置: ({state.Left}, {state.Top}), 最大化: {state.IsMaximized}");
        }
        catch (Exception ex)
        {
            DebugHelper.Log($"恢复窗口状态失败: {ex.Message}");
            // 失败时使用默认计算
            CalculateAndSetWindowSize();
        }
    }

    /// <summary>
    /// 保存窗口状态
    /// </summary>
    private void SaveWindowState()
    {
        try
        {
            var state = new Services.WindowState
            {
                Left = this.Left,
                Top = this.Top,
                Width = this.Width,
                Height = this.Height,
                IsMaximized = this.WindowState == System.Windows.WindowState.Maximized
            };
            
            _uiStateManager.SaveWindowState(state);
            DebugHelper.Log("窗口状态已保存");
        }
        catch (Exception ex)
        {
            DebugHelper.Log($"保存窗口状态失败: {ex.Message}");
        }
    }

    /// <summary>
    /// 响应式布局阈值（窗口宽度小于此值时自动折叠侧边栏）
    /// </summary>
    private const double ResponsiveWidthThreshold = 800;
    
    /// <summary>
    /// 是否由响应式布局触发的折叠（避免保存状态）
    /// </summary>
    private bool _isResponsiveCollapse = false;

    /// <summary>
    /// 窗口位置或大小变化事件（防抖动保存）
    /// </summary>
    private void OnWindowLocationOrSizeChanged(object? sender, EventArgs e)
    {
        // 响应式布局：根据窗口宽度自动折叠/展开侧边栏
        HandleResponsiveLayout();
        
        // 防抖动保存状态（延迟 1000ms）
        _saveStateTimer?.Stop();
        _saveStateTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(1000)
        };
        _saveStateTimer.Tick += (s, args) =>
        {
            _saveStateTimer.Stop();
            SaveWindowState();
        };
        _saveStateTimer.Start();
    }
    
    /// <summary>
    /// 处理响应式布局
    /// </summary>
    private void HandleResponsiveLayout()
    {
        if (this.ActualWidth < ResponsiveWidthThreshold)
        {
            // 窗口宽度小于阈值，自动折叠侧边栏
            if (!Sidebar.IsCollapsed)
            {
                _isResponsiveCollapse = true;
                Sidebar.IsCollapsed = true;
                SidebarColumn.Width = new GridLength(Views.Controls.CollapsibleSidebar.CollapsedWidth);
            }
        }
        else
        {
            // 窗口宽度大于阈值，如果是响应式折叠的则自动展开
            if (_isResponsiveCollapse && Sidebar.IsCollapsed)
            {
                _isResponsiveCollapse = false;
                Sidebar.IsCollapsed = false;
                var state = _uiStateManager.LoadSidebarState();
                var width = state.Width > Views.Controls.CollapsibleSidebar.CollapsedWidth 
                    ? state.Width 
                    : Views.Controls.CollapsibleSidebar.DefaultExpandedWidth;
                SidebarColumn.Width = new GridLength(width);
            }
        }
    }

    /// <summary>
    /// 恢复侧边栏状态
    /// </summary>
    private void RestoreSidebarState()
    {
        try
        {
            var state = _uiStateManager.LoadSidebarState();
            
            // 确定目标宽度
            var targetWidth = state.IsCollapsed 
                ? Views.Controls.CollapsibleSidebar.CollapsedWidth 
                : (state.Width > Views.Controls.CollapsibleSidebar.CollapsedWidth 
                    ? state.Width 
                    : Views.Controls.CollapsibleSidebar.DefaultExpandedWidth);
            
            // 先设置宽度（避免动画时 NaN 错误）
            SidebarColumn.Width = new GridLength(targetWidth);
            Sidebar.Width = targetWidth;
            Sidebar.SidebarWidth = state.Width > Views.Controls.CollapsibleSidebar.CollapsedWidth 
                ? state.Width 
                : Views.Controls.CollapsibleSidebar.DefaultExpandedWidth;
            
            // 最后设置折叠状态（此时宽度已有效，动画可以正常执行）
            Sidebar.IsCollapsed = state.IsCollapsed;
            
            DebugHelper.Log($"侧边栏状态已恢复: 宽度={state.Width}, 折叠={state.IsCollapsed}");
        }
        catch (Exception ex)
        {
            DebugHelper.Log($"恢复侧边栏状态失败: {ex.Message}");
        }
    }

    /// <summary>
    /// 保存侧边栏状态
    /// </summary>
    private void SaveSidebarState()
    {
        try
        {
            var state = new Services.SidebarState
            {
                Width = SidebarColumn.Width.Value,
                IsCollapsed = Sidebar.IsCollapsed
            };
            
            _uiStateManager.SaveSidebarState(state);
            DebugHelper.Log($"侧边栏状态已保存: 宽度={state.Width}, 折叠={state.IsCollapsed}");
        }
        catch (Exception ex)
        {
            DebugHelper.Log($"保存侧边栏状态失败: {ex.Message}");
        }
    }

    #endregion
}