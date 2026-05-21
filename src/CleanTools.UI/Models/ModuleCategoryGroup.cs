using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CleanTools.UI.Models;

/// <summary>
/// 模块分类分组
/// </summary>
public partial class ModuleCategoryGroup : ObservableObject
{
    /// <summary>
    /// 分类名称
    /// </summary>
    public string CategoryName { get; set; } = string.Empty;

    /// <summary>
    /// 分类图标
    /// </summary>
    public string Icon { get; set; } = string.Empty;

    /// <summary>
    /// 该分类下的模块列表
    /// </summary>
    public ObservableCollection<CleanerModuleViewModel> Modules { get; set; } = new();

    /// <summary>
    /// 是否展开（默认展开）
    /// </summary>
    [ObservableProperty]
    private bool _isExpanded = true;

    /// <summary>
    /// 获取选中的模块数量
    /// </summary>
    public int SelectedCount => Modules.Count(m => m.IsSelected);

    /// <summary>
    /// 获取总模块数量
    /// </summary>
    public int TotalCount => Modules.Count;

    /// <summary>
    /// 全选该分类下的所有模块
    /// </summary>
    public void SelectAll()
    {
        foreach (var module in Modules)
        {
            module.IsSelected = true;
        }
    }

    /// <summary>
    /// 取消选中该分类下的所有模块
    /// </summary>
    public void DeselectAll()
    {
        foreach (var module in Modules)
        {
            module.IsSelected = false;
        }
    }
}
