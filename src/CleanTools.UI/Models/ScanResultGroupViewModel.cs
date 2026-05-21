using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CleanTools.SDK.Enums;
using CleanTools.SDK.Models;
using System.Collections.ObjectModel;

namespace CleanTools.UI.Models;

/// <summary>
/// 扫描结果分组的ViewModel（包装SDK模型，添加UI特定属性）
/// </summary>
public partial class ScanResultGroupViewModel : ObservableObject, IDisposable
{
    private readonly ScanResultGroup _model;
    private readonly List<CleanItemViewModel> _allItems;
    private bool _disposed;

    /// <summary>
    /// 每页显示的最大项目数
    /// </summary>
    private const int PageSize = 10;

    public ScanResultGroupViewModel(ScanResultGroup model, string categoryName, string? pluginIcon = null)
    {
        _model = model ?? throw new ArgumentNullException(nameof(model));
        CategoryName = categoryName;
        PluginIcon = pluginIcon;
        _isSelected = model.IsSelectedByDefault;
        _isVisible = true;
        
        // 默认折叠（文件数量多时）
        _isExpanded = model.Items.Count <= 20;

        // 包装CleanItem为CleanItemViewModel（保存所有项目）
        _allItems = model.Items.Select(item => new CleanItemViewModel(item)).ToList();
        
        // 初始只显示前 PageSize 个项目
        Items = new ObservableCollection<CleanItemViewModel>();
        LoadMoreItems(PageSize);

        // 订阅子项变化
        foreach (var item in _allItems)
        {
            item.PropertyChanged += Item_PropertyChanged;
        }

        RefreshStatistics();
    }
    
    /// <summary>
    /// 获取所有项目（供外部批量处理文件识别）
    /// </summary>
    public IReadOnlyList<CleanItemViewModel> AllItems => _allItems;
    
    /// <summary>
    /// 加载更多项目到显示列表
    /// </summary>
    private void LoadMoreItems(int count)
    {
        var currentCount = Items.Count;
        var itemsToAdd = _allItems.Skip(currentCount).Take(count);
        foreach (var item in itemsToAdd)
        {
            Items.Add(item);
        }
        OnPropertyChanged(nameof(HasMoreItems));
        OnPropertyChanged(nameof(RemainingItemsCount));
    }
    
    /// <summary>
    /// 是否还有更多项目未显示
    /// </summary>
    public bool HasMoreItems => Items.Count < _allItems.Count;
    
    /// <summary>
    /// 剩余未显示的项目数量
    /// </summary>
    public int RemainingItemsCount => _allItems.Count - Items.Count;
    
    /// <summary>
    /// 加载更多项目命令
    /// </summary>
    [RelayCommand]
    private void LoadMore()
    {
        LoadMoreItems(PageSize);
    }
    
    /// <summary>
    /// 加载所有项目命令
    /// </summary>
    [RelayCommand]
    private void LoadAll()
    {
        LoadMoreItems(_allItems.Count - Items.Count);
    }

    /// <summary>
    /// 插件图标（MaterialDesign 图标名称）
    /// </summary>
    public string? PluginIcon { get; }

    /// <summary>
    /// 分类名称
    /// </summary>
    public string CategoryName { get; }

    /// <summary>
    /// 分组名称
    /// </summary>
    public string Name => _model.Name;

    /// <summary>
    /// 分组描述
    /// </summary>
    public string? Description => _model.Description;

    /// <summary>
    /// 清理项集合
    /// </summary>
    public ObservableCollection<CleanItemViewModel> Items { get; }

    [ObservableProperty]
    private bool _isSelected;

    [ObservableProperty]
    private bool _isVisible;

    [ObservableProperty]
    private long _totalSize;

    [ObservableProperty]
    private int _selectedCount;

    [ObservableProperty]
    private long _selectedSize;

    [ObservableProperty]
    private bool _isExpanded;

    [ObservableProperty]
    private int _lowRiskCount;

    [ObservableProperty]
    private int _mediumRiskCount;

    [ObservableProperty]
    private int _highRiskCount;

    /// <summary>
    /// 风险摘要文本（如 "3个高风险，10个低风险"）
    /// </summary>
    public string RiskSummaryText
    {
        get
        {
            var parts = new List<string>();
            if (HighRiskCount > 0) parts.Add($"{HighRiskCount}个高风险");
            if (MediumRiskCount > 0) parts.Add($"{MediumRiskCount}个中风险");
            if (LowRiskCount > 0) parts.Add($"{LowRiskCount}个低风险");
            return parts.Count > 0 ? string.Join("，", parts) : "无风险项";
        }
    }

    /// <summary>
    /// 是否有高风险项
    /// </summary>
    public bool HasHighRisk => HighRiskCount > 0;

    /// <summary>
    /// 显示的项目数量
    /// </summary>
    public int ItemCount => _allItems.Count;

    /// <summary>
    /// 格式化的大小
    /// </summary>
    public string FormattedSize => FormatSize(TotalSize);

    private static string FormatSize(long bytes)
    {
        string[] sizes = { "B", "KB", "MB", "GB", "TB" };
        double len = bytes;
        int order = 0;
        while (len >= 1024 && order < sizes.Length - 1)
        {
            order++;
            len /= 1024;
        }
        return $"~{len:0.##} {sizes[order]}";
    }

    partial void OnIsSelectedChanged(bool value)
    {
        // 全选/全不选（包括未显示的项目）
        foreach (var item in _allItems)
        {
            item.IsSelected = value;
        }
    }

    private void Item_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(CleanItemViewModel.IsSelected))
        {
            RefreshStatistics();
        }
    }

    public void RefreshStatistics()
    {
        // 使用所有项目计算统计（不仅仅是显示的项目）
        TotalSize = _allItems.Sum(i => i.Size);
        SelectedCount = _allItems.Count(i => i.IsSelected);
        SelectedSize = _allItems.Where(i => i.IsSelected).Sum(i => i.Size);
        
        // 计算风险统计
        LowRiskCount = _allItems.Count(i => i.Risk == RiskLevel.Low);
        MediumRiskCount = _allItems.Count(i => i.Risk == RiskLevel.Medium);
        HighRiskCount = _allItems.Count(i => i.Risk == RiskLevel.High || i.Risk == RiskLevel.Critical);
        
        // 更新IsSelected状态（直接设置字段以避免触发OnIsSelectedChanged）
        if (SelectedCount == 0)
        {
#pragma warning disable MVVMTK0034
            _isSelected = false;
#pragma warning restore MVVMTK0034
        }
        else if (SelectedCount == _allItems.Count)
        {
#pragma warning disable MVVMTK0034
            _isSelected = true;
#pragma warning restore MVVMTK0034
        }
        
        OnPropertyChanged(nameof(IsSelected));
        OnPropertyChanged(nameof(ItemCount));
        OnPropertyChanged(nameof(FormattedSize));
        OnPropertyChanged(nameof(RiskSummaryText));
        OnPropertyChanged(nameof(HasHighRisk));
    }

    /// <summary>
    /// 获取选中的原始CleanItem列表（包括未显示的项目）
    /// </summary>
    public List<CleanItem> GetSelectedItems()
    {
        return _allItems.Where(i => i.IsSelected).Select(i => i.Model).ToList();
    }
    
    /// <summary>
    /// 总项目数量（包括未显示的）
    /// </summary>
    public int TotalItemCount => _allItems.Count;

    /// <summary>
    /// 释放资源，取消事件订阅
    /// </summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// 释放资源
    /// </summary>
    protected virtual void Dispose(bool disposing)
    {
        if (_disposed) return;

        if (disposing)
        {
            // 取消所有事件订阅
            foreach (var item in _allItems)
            {
                item.PropertyChanged -= Item_PropertyChanged;
            }
        }

        _disposed = true;
    }
}
