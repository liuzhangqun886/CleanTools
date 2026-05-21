using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CleanTools.SDK.Models;
using System.Collections.ObjectModel;
using System.Linq;

namespace CleanTools.UI.ViewModels;

/// <summary>
/// 树形配置对话框ViewModel
/// </summary>
public partial class TreeConfigViewModel : ObservableObject
{
    [ObservableProperty]
    private string _pluginName = string.Empty;
    
    [ObservableProperty]
    private string _pluginDescription = string.Empty;
    
    [ObservableProperty]
    private string _searchText = string.Empty;
    
    [ObservableProperty]
    private int _totalCount;
    
    [ObservableProperty]
    private int _selectedCount;
    
    [ObservableProperty]
    private string _estimatedSize = "0 MB";
    
    [ObservableProperty]
    private CleanItemConfigViewModel? _selectedCleanItem;
    
    public ObservableCollection<CleanItemConfigViewModel> CleanItems { get; } = new();
    
    private readonly List<CleanItemDefinition> _originalItems;
    
    public TreeConfigViewModel(string pluginName, string pluginDescription, List<CleanItemDefinition> cleanItems)
    {
        _pluginName = pluginName;
        _pluginDescription = pluginDescription;
        _originalItems = cleanItems;
        
        LoadCleanItems();
    }
    
    /// <summary>
    /// 加载清理项
    /// </summary>
    private void LoadCleanItems()
    {
        CleanItems.Clear();
        
        foreach (var item in _originalItems)
        {
            var viewModel = new CleanItemConfigViewModel(item);
            viewModel.PropertyChanged += (s, e) => UpdateStatistics();
            
            foreach (var subItem in viewModel.SubItems)
            {
                subItem.PropertyChanged += (s, e) => UpdateStatistics();
            }
            
            CleanItems.Add(viewModel);
        }
        
        UpdateStatistics();
        
        // 默认选中第一项
        if (CleanItems.Any())
        {
            CleanItems.First().IsSelected = true;
            SelectedCleanItem = CleanItems.First();
        }
    }
    
    /// <summary>
    /// 更新统计数据
    /// </summary>
    private void UpdateStatistics()
    {
        TotalCount = CleanItems.Sum(item => item.SubItems.Count);
        SelectedCount = CleanItems.Sum(item => item.SubItems.Count(sub => sub.IsEnabled));
        
        // 计算预估大小
        double totalMB = 0;
        foreach (var item in CleanItems)
        {
            foreach (var subItem in item.SubItems.Where(s => s.IsEnabled))
            {
                totalMB += ParseSizeToMB(subItem.EstimatedSize);
            }
        }
        
        EstimatedSize = totalMB >= 1024 
            ? $"~{totalMB / 1024:F1} GB" 
            : $"~{totalMB:F0} MB";
        
        // 更新每个分类的启用数量
        foreach (var item in CleanItems)
        {
            item.UpdateEnabledCount();
        }
    }
    
    /// <summary>
    /// 解析大小字符串为MB
    /// </summary>
    private static double ParseSizeToMB(string sizeStr)
    {
        if (string.IsNullOrEmpty(sizeStr)) return 0;
        
        var cleanSize = sizeStr.Replace("~", "").Replace("+", "").Trim();
        var value = 0.0;
        
        if (cleanSize.Contains("GB"))
        {
            double.TryParse(cleanSize.Replace("GB", "").Trim(), out value);
            return value * 1024;
        }
        else if (cleanSize.Contains("MB"))
        {
            double.TryParse(cleanSize.Replace("MB", "").Trim(), out value);
            return value;
        }
        else if (cleanSize.Contains("KB"))
        {
            double.TryParse(cleanSize.Replace("KB", "").Trim(), out value);
            return value / 1024;
        }
        
        return 0;
    }
    
    /// <summary>
    /// 全选
    /// </summary>
    [RelayCommand]
    private void SelectAll()
    {
        foreach (var item in CleanItems)
        {
            item.IsEnabled = true;
            
            foreach (var subItem in item.SubItems)
            {
                subItem.IsEnabled = true;
            }
        }
        
        UpdateStatistics();
    }
    
    /// <summary>
    /// 全不选
    /// </summary>
    [RelayCommand]
    private void UnselectAll()
    {
        foreach (var item in CleanItems)
        {
            item.IsEnabled = false;
            
            foreach (var subItem in item.SubItems)
            {
                subItem.IsEnabled = false;
            }
        }
        
        UpdateStatistics();
    }
    
    /// <summary>
    /// 切换子项选中状态
    /// </summary>
    [RelayCommand]
    private void ToggleSubItem(CleanSubItemConfigViewModel? subItem)
    {
        if (subItem != null)
        {
            subItem.IsEnabled = !subItem.IsEnabled;
        }
    }
    
    /// <summary>
    /// 选择分类
    /// </summary>
    [RelayCommand]
    private void SelectCategory(CleanItemConfigViewModel? item)
    {
        if (item == null) return;
        
        foreach (var cleanItem in CleanItems)
        {
            cleanItem.IsSelected = cleanItem == item;
        }
        
        SelectedCleanItem = item;
    }
    
    /// <summary>
    /// 当前分类全选
    /// </summary>
    [RelayCommand]
    private void SelectAllInCategory()
    {
        if (SelectedCleanItem == null) return;
        
        foreach (var subItem in SelectedCleanItem.SubItems)
        {
            subItem.IsEnabled = true;
        }
        
        UpdateStatistics();
    }
    
    /// <summary>
    /// 当前分类全不选
    /// </summary>
    [RelayCommand]
    private void UnselectAllInCategory()
    {
        if (SelectedCleanItem == null) return;
        
        foreach (var subItem in SelectedCleanItem.SubItems)
        {
            subItem.IsEnabled = false;
        }
        
        UpdateStatistics();
    }
    
    /// <summary>
    /// 恢复默认
    /// </summary>
    [RelayCommand]
    private void ResetDefault()
    {
        foreach (var item in CleanItems)
        {
            var originalItem = _originalItems.FirstOrDefault(i => i.Id == item.Id);
            if (originalItem != null)
            {
                item.IsEnabled = originalItem.Enabled;
                
                foreach (var subItem in item.SubItems)
                {
                    var originalSubItem = originalItem.SubItems.FirstOrDefault(s => s.Id == subItem.Id);
                    if (originalSubItem != null)
                    {
                        subItem.IsEnabled = originalSubItem.Enabled;
                    }
                }
            }
        }
        
        UpdateStatistics();
    }
    
    /// <summary>
    /// 获取修改后的清理项
    /// </summary>
    public List<CleanItemDefinition> GetModifiedItems()
    {
        var result = new List<CleanItemDefinition>();
        
        foreach (var item in CleanItems)
        {
            var def = new CleanItemDefinition
            {
                Id = item.Id,
                Name = item.Name,
                Description = item.Description,
                Icon = item.Icon,
                Enabled = item.IsEnabled,
                RequiresDetection = item.RequiresDetection,
                SubItems = new List<CleanSubItem>()
            };
            
            foreach (var subItem in item.SubItems)
            {
                def.SubItems.Add(new CleanSubItem
                {
                    Id = subItem.Id,
                    Name = subItem.Name,
                    Description = subItem.Description,
                    Enabled = subItem.IsEnabled,
                    Paths = subItem.Paths.ToList(),
                    EstimatedSize = subItem.EstimatedSize,
                    Patterns = subItem.Patterns.ToList()
                });
            }
            
            result.Add(def);
        }
        
        return result;
    }
}

/// <summary>
/// 清理项配置ViewModel
/// </summary>
public partial class CleanItemConfigViewModel : ObservableObject
{
    public string Id { get; }
    public string Name { get; }
    public string Description { get; }
    public string Icon { get; }
    public bool RequiresDetection { get; }
    
    [ObservableProperty]
    private bool _isEnabled;
    
    [ObservableProperty]
    private bool _isSelected;
    
    [ObservableProperty]
    private int _enabledCount;
    
    public ObservableCollection<CleanSubItemConfigViewModel> SubItems { get; } = new();
    
    public CleanItemConfigViewModel(CleanItemDefinition item)
    {
        Id = item.Id;
        Name = item.Name;
        Description = item.Description;
        Icon = item.Icon;
        RequiresDetection = item.RequiresDetection;
        IsEnabled = item.Enabled;
        
        foreach (var subItem in item.SubItems)
        {
            SubItems.Add(new CleanSubItemConfigViewModel(subItem));
        }
        
        UpdateEnabledCount();
    }
    
    public void UpdateEnabledCount()
    {
        EnabledCount = SubItems.Count(s => s.IsEnabled);
    }
}

/// <summary>
/// 清理子项配置ViewModel
/// </summary>
public partial class CleanSubItemConfigViewModel : ObservableObject
{
    public string Id { get; }
    public string Name { get; }
    public string Description { get; }
    public string EstimatedSize { get; }
    public string? Risk { get; }
    public List<string> Paths { get; }
    public List<string> Patterns { get; }
    
    [ObservableProperty]
    private bool _isEnabled;
    
    public CleanSubItemConfigViewModel(CleanSubItem subItem)
    {
        Id = subItem.Id;
        Name = subItem.Name;
        Description = subItem.Description;
        EstimatedSize = subItem.EstimatedSize;
        Risk = subItem.Risk;
        Paths = subItem.Paths.ToList();
        Patterns = subItem.Patterns.ToList();
        IsEnabled = subItem.Enabled;
    }
}
