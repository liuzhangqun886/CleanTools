using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using CleanTools.UI.Models;
using CommunityToolkit.Mvvm.Input;
using CleanTools.UI;

namespace CleanTools.UI.Views.Controls
{
    /// <summary>
    /// 可折叠侧边栏用户控件
    /// </summary>
    public partial class CollapsibleSidebar : UserControl
    {
        #region 常量

        /// <summary>
        /// 折叠时的宽度
        /// </summary>
        public const double CollapsedWidth = 60;

        /// <summary>
        /// 默认展开宽度
        /// </summary>
        public const double DefaultExpandedWidth = 200;

        /// <summary>
        /// 最小宽度
        /// </summary>
        public new const double MinWidth = 60;

        /// <summary>
        /// 最大宽度
        /// </summary>
        public new const double MaxWidth = 400;

        /// <summary>
        /// 动画时长（毫秒）
        /// </summary>
        private const int AnimationDuration = 450;

        #endregion

        #region 字段

        private double _lastExpandedWidth = DefaultExpandedWidth;

        #endregion

        public CollapsibleSidebar()
        {
            InitializeComponent();
            
            // 不再设置固定宽度，让控件自动填充父容器
            // 宽度由 MainWindow 的 Grid 列宽度控制
            
            // 初始化命令
            ToggleCollapseCommand = new RelayCommand(ToggleCollapse);
            
            // 绑定导航列表选择事件
            NavigationListBox.SelectionChanged += OnNavigationSelectionChanged;
            BottomNavigationListBox.SelectionChanged += OnBottomNavigationSelectionChanged;
            
            // 在 Loaded 事件中根据 IsCollapsed 状态设置正确的初始状态
            this.Loaded += OnLoaded;
        }

        /// <summary>
        /// 控件加载完成事件
        /// </summary>
        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            // 确保 _lastExpandedWidth 有有效值
            if (SidebarWidth > CollapsedWidth)
            {
                _lastExpandedWidth = SidebarWidth;
            }
            
            // 根据当前折叠状态设置内部元素状态（不设置宽度，宽度由父容器控制）
            if (IsCollapsed)
            {
                SidebarWidth = CollapsedWidth;
                ToggleText.Opacity = 0;
                IconRotateTransform.Angle = 90;
                
                // 设置版本显示：显示图标，隐藏文字
                VersionIcon.Visibility = Visibility.Visible;
                VersionText.Visibility = Visibility.Collapsed;
            }
            else
            {
                // 使用 _lastExpandedWidth 或 SidebarWidth
                var targetWidth = _lastExpandedWidth > CollapsedWidth ? _lastExpandedWidth : DefaultExpandedWidth;
                SidebarWidth = targetWidth;
                ToggleText.Opacity = 1;
                IconRotateTransform.Angle = 0;
                
                // 设置版本显示：隐藏图标，显示文字
                VersionIcon.Visibility = Visibility.Collapsed;
                VersionText.Visibility = Visibility.Visible;
            }
        }

        #region 依赖属性

        /// <summary>
        /// 是否折叠依赖属性
        /// </summary>
        public static readonly DependencyProperty IsCollapsedProperty =
            DependencyProperty.Register(
                nameof(IsCollapsed),
                typeof(bool),
                typeof(CollapsibleSidebar),
                new PropertyMetadata(false, OnIsCollapsedChanged));

        /// <summary>
        /// 是否折叠
        /// </summary>
        public bool IsCollapsed
        {
            get => (bool)GetValue(IsCollapsedProperty);
            set => SetValue(IsCollapsedProperty, value);
        }

        /// <summary>
        /// 侧边栏宽度依赖属性
        /// </summary>
        public static readonly DependencyProperty SidebarWidthProperty =
            DependencyProperty.Register(
                nameof(SidebarWidth),
                typeof(double),
                typeof(CollapsibleSidebar),
                new PropertyMetadata(DefaultExpandedWidth));

        /// <summary>
        /// 侧边栏宽度
        /// </summary>
        public double SidebarWidth
        {
            get => (double)GetValue(SidebarWidthProperty);
            set => SetValue(SidebarWidthProperty, value);
        }

        /// <summary>
        /// 导航项集合依赖属性
        /// </summary>
        public static readonly DependencyProperty NavigationItemsProperty =
            DependencyProperty.Register(
                nameof(NavigationItems),
                typeof(ObservableCollection<NavigationItem>),
                typeof(CollapsibleSidebar),
                new PropertyMetadata(null, OnNavigationItemsChanged));

        /// <summary>
        /// 导航项集合
        /// </summary>
        public ObservableCollection<NavigationItem> NavigationItems
        {
            get => (ObservableCollection<NavigationItem>)GetValue(NavigationItemsProperty);
            set => SetValue(NavigationItemsProperty, value);
        }

        /// <summary>
        /// 底部导航项集合依赖属性
        /// </summary>
        public static readonly DependencyProperty BottomNavigationItemsProperty =
            DependencyProperty.Register(
                nameof(BottomNavigationItems),
                typeof(ObservableCollection<NavigationItem>),
                typeof(CollapsibleSidebar),
                new PropertyMetadata(null));

        /// <summary>
        /// 底部导航项集合
        /// </summary>
        public ObservableCollection<NavigationItem> BottomNavigationItems
        {
            get => (ObservableCollection<NavigationItem>)GetValue(BottomNavigationItemsProperty);
            set => SetValue(BottomNavigationItemsProperty, value);
        }

        /// <summary>
        /// NavigationItems 变化时分离底部导航项
        /// </summary>
        private static void OnNavigationItemsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is CollapsibleSidebar sidebar && e.NewValue is ObservableCollection<NavigationItem> items)
            {
                sidebar.SeparateNavigationItems(items);
            }
        }

        /// <summary>
        /// 分离主导航和底部导航
        /// </summary>
        private void SeparateNavigationItems(ObservableCollection<NavigationItem> allItems)
        {
            var mainItems = new ObservableCollection<NavigationItem>(allItems.Where(i => !i.IsBottomItem));
            var bottomItems = new ObservableCollection<NavigationItem>(allItems.Where(i => i.IsBottomItem));
            
            // 更新 ListBox 的 ItemsSource
            NavigationListBox.ItemsSource = mainItems;
            BottomNavigationItems = bottomItems;
        }

        #endregion

        #region 命令

        /// <summary>
        /// 切换折叠/展开命令
        /// </summary>
        public ICommand ToggleCollapseCommand { get; }

        #endregion

        #region 事件处理

        /// <summary>
        /// IsCollapsed 属性变化回调
        /// </summary>
        private static void OnIsCollapsedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is CollapsibleSidebar sidebar)
            {
                var isCollapsed = (bool)e.NewValue;
                
                // 只有在控件已加载后才执行动画
                if (sidebar.IsLoaded)
                {
                    sidebar.AnimateCollapse(isCollapsed);
                }
                // 如果控件未加载，OnLoaded 会处理初始状态
                
                sidebar.IsCollapsedChanged?.Invoke(sidebar, isCollapsed);
            }
        }

        /// <summary>
        /// 切换折叠/展开
        /// </summary>
        private void ToggleCollapse()
        {
            IsCollapsed = !IsCollapsed;
        }

        /// <summary>
        /// 导航选择变化事件
        /// </summary>
        private void OnNavigationSelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            DebugHelper.Log($"[Sidebar] SelectionChanged 触发, SelectedItem={NavigationListBox.SelectedItem?.GetType().Name ?? "null"}");
            if (NavigationListBox.SelectedItem is NavigationItem selectedItem)
            {
                DebugHelper.Log($"[Sidebar] 选中导航项: Title={selectedItem.Title}, PageType={selectedItem.PageType?.Name ?? "null"}");
                // 清除底部导航的选择
                BottomNavigationListBox.SelectedItem = null;
                // 触发 NavigationRequested 事件
                NavigationRequested?.Invoke(this, selectedItem);
                DebugHelper.Log($"[Sidebar] NavigationRequested 事件已触发");
            }
            else
            {
                DebugHelper.Log($"[Sidebar] SelectedItem 不是 NavigationItem，跳过");
            }
        }

        /// <summary>
        /// 底部导航选择变化事件
        /// </summary>
        private void OnBottomNavigationSelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            if (BottomNavigationListBox.SelectedItem is NavigationItem selectedItem)
            {
                // 清除主导航的选择
                NavigationListBox.SelectedItem = null;
                // 触发 NavigationRequested 事件
                NavigationRequested?.Invoke(this, selectedItem);
            }
        }

        #endregion

        #region 事件

        /// <summary>
        /// 导航请求事件
        /// </summary>
        public event EventHandler<NavigationItem>? NavigationRequested;

        /// <summary>
        /// 折叠状态变化事件
        /// </summary>
        public event EventHandler<bool>? IsCollapsedChanged;

        #endregion

        #region 动画方法

        /// <summary>
        /// 执行折叠/展开动画
        /// </summary>
        private void AnimateCollapse(bool collapse)
        {
            var duration = TimeSpan.FromMilliseconds(AnimationDuration);
            var easing = new CubicEase { EasingMode = EasingMode.EaseInOut };

            if (collapse)
            {
                // 保存当前展开宽度
                if (SidebarWidth > CollapsedWidth)
                {
                    _lastExpandedWidth = SidebarWidth;
                }

                // 折叠动画 - 不再做宽度动画，由 MainWindow 控制列宽度
                // 只做内部元素的动画
                AnimateTextOpacity(0, duration, easing);
                AnimateIconRotation(90, duration, easing);
                
                // 版本显示动画：淡出文字，淡入图标
                AnimateVersionDisplay(true, duration, easing);
            }
            else
            {
                // 展开动画 - 不再做宽度动画，由 MainWindow 控制列宽度
                // 只做内部元素的动画
                AnimateTextOpacity(1, duration, easing);
                AnimateIconRotation(0, duration, easing);
                
                // 版本显示动画：淡出图标，淡入文字
                AnimateVersionDisplay(false, duration, easing);
            }
        }

        /// <summary>
        /// 版本显示切换动画
        /// </summary>
        private void AnimateVersionDisplay(bool showIcon, TimeSpan duration, IEasingFunction easing)
        {
            var fadeOutAnimation = new DoubleAnimation
            {
                To = 0,
                Duration = TimeSpan.FromMilliseconds(duration.TotalMilliseconds / 2),
                EasingFunction = easing
            };

            var fadeInAnimation = new DoubleAnimation
            {
                From = 0,
                To = 1,
                Duration = TimeSpan.FromMilliseconds(duration.TotalMilliseconds / 2),
                EasingFunction = easing
            };

            if (showIcon)
            {
                // 先淡出文字
                fadeOutAnimation.Completed += (s, e) =>
                {
                    VersionText.Visibility = Visibility.Collapsed;
                    VersionIcon.Visibility = Visibility.Visible;
                    VersionIcon.Opacity = 0;
                    VersionIcon.BeginAnimation(OpacityProperty, fadeInAnimation);
                };
                VersionText.BeginAnimation(OpacityProperty, fadeOutAnimation);
            }
            else
            {
                // 先淡出图标
                fadeOutAnimation.Completed += (s, e) =>
                {
                    VersionIcon.Visibility = Visibility.Collapsed;
                    VersionText.Visibility = Visibility.Visible;
                    VersionText.Opacity = 0;
                    VersionText.BeginAnimation(OpacityProperty, fadeInAnimation);
                };
                VersionIcon.BeginAnimation(OpacityProperty, fadeOutAnimation);
            }
        }

        /// <summary>
        /// 宽度动画
        /// </summary>
        private void AnimateWidth(double targetWidth, TimeSpan duration, IEasingFunction easing)
        {
            // 获取当前宽度，如果是 NaN 则使用默认值
            var currentWidth = this.ActualWidth;
            if (double.IsNaN(currentWidth) || currentWidth <= 0)
            {
                currentWidth = IsCollapsed ? CollapsedWidth : _lastExpandedWidth;
            }

            var animation = new DoubleAnimation
            {
                From = currentWidth,
                To = targetWidth,
                Duration = duration,
                EasingFunction = easing
            };

            this.BeginAnimation(WidthProperty, animation);
            
            // 同时更新 SidebarWidth 属性
            var sidebarCurrentWidth = SidebarWidth;
            if (double.IsNaN(sidebarCurrentWidth) || sidebarCurrentWidth <= 0)
            {
                sidebarCurrentWidth = currentWidth;
            }

            var widthAnimation = new DoubleAnimation
            {
                From = sidebarCurrentWidth,
                To = targetWidth,
                Duration = duration,
                EasingFunction = easing
            };
            this.BeginAnimation(SidebarWidthProperty, widthAnimation);
        }

        /// <summary>
        /// 文字透明度动画
        /// </summary>
        private void AnimateTextOpacity(double targetOpacity, TimeSpan duration, IEasingFunction easing)
        {
            var animation = new DoubleAnimation
            {
                To = targetOpacity,
                Duration = duration,
                EasingFunction = easing
            };

            ToggleText.BeginAnimation(OpacityProperty, animation);
            
            // 同时动画所有导航项的文字
            foreach (var item in NavigationListBox.Items)
            {
                var container = NavigationListBox.ItemContainerGenerator.ContainerFromItem(item) as ListBoxItem;
                if (container != null)
                {
                    var textBlock = FindVisualChild<TextBlock>(container, "ItemText");
                    textBlock?.BeginAnimation(OpacityProperty, animation);
                }
            }
        }

        /// <summary>
        /// 图标旋转动画
        /// </summary>
        private void AnimateIconRotation(double targetAngle, TimeSpan duration, IEasingFunction easing)
        {
            var animation = new DoubleAnimation
            {
                To = targetAngle,
                Duration = duration,
                EasingFunction = easing
            };

            IconRotateTransform.BeginAnimation(RotateTransform.AngleProperty, animation);
        }

        #endregion

        #region 辅助方法

        /// <summary>
        /// 查找可视树中的子元素
        /// </summary>
        private T? FindVisualChild<T>(DependencyObject parent, string name) where T : FrameworkElement
        {
            if (parent == null)
                return null;

            int childCount = System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent);
            for (int i = 0; i < childCount; i++)
            {
                var child = System.Windows.Media.VisualTreeHelper.GetChild(parent, i);
                
                if (child is T typedChild && (string.IsNullOrEmpty(name) || typedChild.Name == name))
                {
                    return typedChild;
                }

                var result = FindVisualChild<T>(child, name);
                if (result != null)
                    return result;
            }

            return null;
        }

        #endregion

        #region Logo点击事件

        private DateTime _lastLogoClick = DateTime.MinValue;

        /// <summary>
        /// Logo区域鼠标点击事件（双击切换折叠状态）
        /// </summary>
        private void Logo_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            var now = DateTime.Now;
            if ((now - _lastLogoClick).TotalMilliseconds < 300)
            {
                // 双击，切换折叠状态
                ToggleCollapse();
            }
            _lastLogoClick = now;
        }

        #endregion
    }
}
