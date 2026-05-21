using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CleanTools.UI.Models;

/// <summary>
/// 清理器分类视图模型
/// </summary>
public partial class CleanerCategoryViewModel : ObservableObject
{
    /// <summary>
    /// 分类名称
    /// </summary>
    [ObservableProperty]
    private string _name = string.Empty;

    /// <summary>
    /// 分类图标
    /// </summary>
    [ObservableProperty]
    private string _icon = "Folder";

    /// <summary>
    /// 清理器列表
    /// </summary>
    [ObservableProperty]
    private ObservableCollection<CleanerItemViewModel> _cleaners = new();

    /// <summary>
    /// 启用的清理器数量
    /// </summary>
    public int EnabledCount => Cleaners.Count(c => c.IsEnabled);

    /// <summary>
    /// 清理器总数
    /// </summary>
    public int TotalCount => Cleaners.Count;

    /// <summary>
    /// 是否全选
    /// </summary>
    [ObservableProperty]
    private bool? _isAllSelected;

    /// <summary>
    /// 更新统计信息
    /// </summary>
    public void UpdateStatistics()
    {
        OnPropertyChanged(nameof(EnabledCount));
        OnPropertyChanged(nameof(TotalCount));
        
        // 更新全选状态
        if (Cleaners.All(c => c.IsEnabled))
        {
            IsAllSelected = true;
        }
        else if (Cleaners.All(c => !c.IsEnabled))
        {
            IsAllSelected = false;
        }
        else
        {
            IsAllSelected = null; // 部分选中
        }
    }

    /// <summary>
    /// 切换全选
    /// </summary>
    public void ToggleSelectAll()
    {
        var newState = IsAllSelected != true;
        foreach (var cleaner in Cleaners)
        {
            cleaner.IsEnabled = newState;
        }
        UpdateStatistics();
    }

    partial void OnIsAllSelectedChanged(bool? value)
    {
        if (value.HasValue)
        {
            foreach (var cleaner in Cleaners)
            {
                cleaner.IsEnabled = value.Value;
            }
        }
    }
}
