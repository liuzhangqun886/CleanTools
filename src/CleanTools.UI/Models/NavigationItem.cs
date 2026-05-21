using System;
using CommunityToolkit.Mvvm.ComponentModel;
using MaterialDesignThemes.Wpf;

namespace CleanTools.UI.Models
{
    /// <summary>
    /// 导航项数据模型 - 用于侧边栏导航菜单
    /// </summary>
    public partial class NavigationItem : ObservableObject
    {
        /// <summary>
        /// 导航项唯一标识符
        /// </summary>
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// 导航项显示标题
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// 导航项图标（MaterialDesign 图标）
        /// </summary>
        public PackIconKind Icon { get; set; }

        /// <summary>
        /// 图标名称（用于 XAML 绑定）
        /// </summary>
        public string IconName => Icon.ToString();

        /// <summary>
        /// 导航目标页面类型
        /// </summary>
        public Type? PageType { get; set; }

        /// <summary>
        /// 导航参数（可选）
        /// </summary>
        public object? Parameter { get; set; }

        /// <summary>
        /// 是否为当前选中项
        /// </summary>
        [ObservableProperty]
        private bool _isSelected;

        /// <summary>
        /// 是否为底部导航项（如帮助、关于）
        /// </summary>
        public bool IsBottomItem { get; set; }
    }
}
