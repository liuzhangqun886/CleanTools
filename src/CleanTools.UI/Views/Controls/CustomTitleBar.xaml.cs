using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using CleanTools.UI.Services;
using MaterialDesignThemes.Wpf;
using WpfWindowState = System.Windows.WindowState;

namespace CleanTools.UI.Views.Controls
{
    /// <summary>
    /// 自定义标题栏用户控件
    /// </summary>
    public partial class CustomTitleBar : UserControl
    {
        private DateTime _lastClickTime = DateTime.MinValue;
        private const int DoubleClickMilliseconds = 500;
        private readonly ThemeManager _themeManager;

        public CustomTitleBar()
        {
            InitializeComponent();
            
            // 获取主题管理器实例
            _themeManager = ThemeManager.Instance;
            _themeManager.ThemeChanged += OnThemeChanged;
            
            // 更新主题图标
            UpdateThemeIcon();
        }

        #region 依赖属性

        /// <summary>
        /// 标题文本依赖属性
        /// </summary>
        public static readonly DependencyProperty TitleProperty =
            DependencyProperty.Register(
                nameof(Title),
                typeof(string),
                typeof(CustomTitleBar),
                new PropertyMetadata("CleanTools"));

        /// <summary>
        /// 标题文本
        /// </summary>
        public string Title
        {
            get => (string)GetValue(TitleProperty);
            set => SetValue(TitleProperty, value);
        }

        #endregion

        #region 事件

        /// <summary>
        /// 标题栏鼠标左键按下事件（用于拖动窗口）
        /// </summary>
        public event EventHandler? TitleBarMouseLeftButtonDown;

        /// <summary>
        /// 标题栏鼠标双击事件（用于最大化/还原）
        /// </summary>
        public event EventHandler? TitleBarMouseDoubleClick;

        #endregion

        #region 事件处理

        /// <summary>
        /// 拖动区域鼠标左键按下
        /// </summary>
        private void DragArea_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            // 检测双击
            var now = DateTime.Now;
            var timeSinceLastClick = (now - _lastClickTime).TotalMilliseconds;
            
            if (timeSinceLastClick < DoubleClickMilliseconds)
            {
                // 双击 - 触发最大化/还原
                TitleBarMouseDoubleClick?.Invoke(this, EventArgs.Empty);
                MaximizeButton_Click(sender, e);
                _lastClickTime = DateTime.MinValue; // 重置
            }
            else
            {
                // 单击 - 触发拖动
                TitleBarMouseLeftButtonDown?.Invoke(this, EventArgs.Empty);
                
                var window = Window.GetWindow(this);
                if (window != null && window.WindowState != WpfWindowState.Maximized)
                {
                    window.DragMove();
                }
                
                _lastClickTime = now;
            }
        }

        /// <summary>
        /// 拖动区域鼠标左键释放
        /// </summary>
        private void DragArea_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            // 处理鼠标释放（如果需要）
        }

        /// <summary>
        /// 最小化按钮点击
        /// </summary>
        private void MinimizeButton_Click(object sender, RoutedEventArgs e)
        {
            var window = Window.GetWindow(this);
            if (window != null)
            {
                window.WindowState = WpfWindowState.Minimized;
            }
        }

        /// <summary>
        /// 最大化/还原按钮点击
        /// </summary>
        private void MaximizeButton_Click(object sender, RoutedEventArgs e)
        {
            var window = Window.GetWindow(this);
            if (window != null)
            {
                if (window.WindowState == WpfWindowState.Maximized)
                {
                    window.WindowState = WpfWindowState.Normal;
                    MaximizeIcon.Kind = PackIconKind.WindowMaximize;
                    MaximizeButton.ToolTip = "最大化";
                }
                else
                {
                    window.WindowState = WpfWindowState.Maximized;
                    MaximizeIcon.Kind = PackIconKind.WindowRestore;
                    MaximizeButton.ToolTip = "还原";
                }
            }
        }

        /// <summary>
        /// 关闭按钮点击
        /// </summary>
        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            var window = Window.GetWindow(this);
            window?.Close();
        }

        /// <summary>
        /// 主题切换按钮点击
        /// </summary>
        private void ThemeToggleButton_Click(object sender, RoutedEventArgs e)
        {
            _themeManager.ToggleTheme();
            _themeManager.SaveThemePreference();
        }

        /// <summary>
        /// 主题变更事件处理
        /// </summary>
        private void OnThemeChanged(object? sender, Services.ThemeChangedEventArgs e)
        {
            UpdateThemeIcon();
        }

        /// <summary>
        /// 更新主题图标
        /// </summary>
        private void UpdateThemeIcon()
        {
            if (ThemeIcon != null)
            {
                ThemeIcon.Kind = _themeManager.CurrentTheme == ThemeMode.Light 
                    ? PackIconKind.WeatherSunny 
                    : PackIconKind.WeatherNight;
                
                ThemeToggleButton.ToolTip = _themeManager.CurrentTheme == ThemeMode.Light 
                    ? "切换到暗色主题" 
                    : "切换到亮色主题";
            }
        }

        #endregion
    }
}
