using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CleanTools.PluginHost;
using CleanTools.SDK.Abstractions;
using CleanTools.UI.Models;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace CleanTools.UI.ViewModels;

/// <summary>
/// 预设路径项
/// </summary>
public partial class PresetPathItem : ObservableObject
{
    [ObservableProperty]
    private string _name = string.Empty;

    [ObservableProperty]
    private string _description = string.Empty;

    [ObservableProperty]
    private string _path = string.Empty;

    [ObservableProperty]
    private bool _isSelected;
}

/// <summary>
/// 自定义路径项
/// </summary>
public partial class CustomPathItem : ObservableObject
{
    [ObservableProperty]
    private string _path = string.Empty;

    [ObservableProperty]
    private bool _isSelected = true;
}

/// <summary>
/// 文件类型项
/// </summary>
public partial class FileTypeItem : ObservableObject
{
    [ObservableProperty]
    private string _name = string.Empty;

    [ObservableProperty]
    private string _patterns = string.Empty;

    [ObservableProperty]
    private bool _isSelected;

    public List<string> PatternList => Patterns.Split(',', StringSplitOptions.RemoveEmptyEntries)
        .Select(p => p.Trim()).ToList();
}

public partial class CustomScanConfigViewModel : ObservableObject
{
    private readonly ILogger<CustomScanConfigViewModel> _logger;
    private readonly PluginManager _pluginManager;

    [ObservableProperty]
    private ObservableCollection<PresetPathItem> _presetPaths = new();

    [ObservableProperty]
    private ObservableCollection<CustomPathItem> _customPaths = new();

    [ObservableProperty]
    private ObservableCollection<FileTypeItem> _fileTypes = new();

    [ObservableProperty]
    private string _customPathInput = string.Empty;

    public int SelectedCount => SelectedPathCount + SelectedTypeCount;
    public int TotalCount => TotalPathCount + TotalTypeCount;

    public int SelectedPathCount => PresetPaths.Count(p => p.IsSelected) + CustomPaths.Count(p => p.IsSelected);
    public int TotalPathCount => PresetPaths.Count + CustomPaths.Count;

    public int SelectedTypeCount => FileTypes.Count(t => t.IsSelected);
    public int TotalTypeCount => FileTypes.Count;

    public bool HasCustomPaths => CustomPaths.Any();
    public bool HasNoCustomPaths => !CustomPaths.Any();

    public Action? OnConfigured { get; set; }
    public Action? OnCancelled { get; set; }

    public CustomScanConfigViewModel(
        PluginManager pluginManager,
        ILogger<CustomScanConfigViewModel> logger)
    {
        _pluginManager = pluginManager ?? throw new ArgumentNullException(nameof(pluginManager));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        InitializeDefaults();
        LoadExistingConfig();
        
        // 订阅属性变化以更新统计
        foreach (var path in PresetPaths)
        {
            path.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(PresetPathItem.IsSelected))
                    NotifyCountsChanged();
            };
        }
    }

    private void InitializeDefaults()
    {
        // 预设路径 - 只保留自定义路径选项（移除 C盘 和 用户目录）
        PresetPaths = new ObservableCollection<PresetPathItem>();

        // 文件类型
        FileTypes = new ObservableCollection<FileTypeItem>
        {
            new() { Name = "临时文件", Patterns = "*.tmp, *.temp等", IsSelected = true },
            new() { Name = "日志文件", Patterns = "*.log等", IsSelected = true },
            new() { Name = "缓存文件", Patterns = "*.cache等", IsSelected = true }
        };

        // 订阅变化
        foreach (var item in PresetPaths)
        {
            item.PropertyChanged += (s, e) => NotifyCountsChanged();
        }
        foreach (var item in FileTypes)
        {
            item.PropertyChanged += (s, e) => NotifyCountsChanged();
        }
    }

    private void NotifyCountsChanged()
    {
        OnPropertyChanged(nameof(SelectedCount));
        OnPropertyChanged(nameof(TotalCount));
        OnPropertyChanged(nameof(SelectedPathCount));
        OnPropertyChanged(nameof(TotalPathCount));
        OnPropertyChanged(nameof(SelectedTypeCount));
        OnPropertyChanged(nameof(TotalTypeCount));
        OnPropertyChanged(nameof(HasCustomPaths));
        OnPropertyChanged(nameof(HasNoCustomPaths));
    }

    private void LoadExistingConfig()
    {
        try
        {
            var plugin = _pluginManager.GetPlugin("com.cleantools.builtin.customdirectory");
            if (plugin is IConfigurablePlugin configurablePlugin)
            {
                var json = configurablePlugin.GetConfigJson();
                var config = JsonSerializer.Deserialize<CustomScanConfigData>(json);
                if (config != null && config.IsConfigured)
                {
                    // 加载自定义路径
                    foreach (var path in config.ScanPaths)
                    {
                        if (!PresetPaths.Any(p => p.Path == path))
                        {
                            var customPath = new CustomPathItem { Path = path, IsSelected = true };
                            customPath.PropertyChanged += (s, e) => NotifyCountsChanged();
                            CustomPaths.Add(customPath);
                        }
                    }
                    
                    _logger.LogInformation("已加载现有配置");
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "加载配置失败");
        }
    }

    [RelayCommand]
    private void SelectAllPaths()
    {
        foreach (var path in PresetPaths)
            path.IsSelected = true;
        foreach (var path in CustomPaths)
            path.IsSelected = true;
    }

    [RelayCommand]
    private void DeselectAllPaths()
    {
        foreach (var path in PresetPaths)
            path.IsSelected = false;
        foreach (var path in CustomPaths)
            path.IsSelected = false;
    }

    [RelayCommand]
    private void SelectAllTypes()
    {
        foreach (var type in FileTypes)
            type.IsSelected = true;
    }

    [RelayCommand]
    private void DeselectAllTypes()
    {
        foreach (var type in FileTypes)
            type.IsSelected = false;
    }

    [RelayCommand]
    private void AddCustomPath()
    {
        if (string.IsNullOrWhiteSpace(CustomPathInput))
            return;

        var path = CustomPathInput.Trim();
        AddPathToList(path);
        CustomPathInput = string.Empty;
    }

    [RelayCommand]
    private void BrowseFolder()
    {
        var dialog = new Ookii.Dialogs.Wpf.VistaFolderBrowserDialog
        {
            Description = "选择要添加的文件夹",
            UseDescriptionForTitle = true,
            Multiselect = true
        };

        if (dialog.ShowDialog() == true)
        {
            // 支持多选
            foreach (var path in dialog.SelectedPaths)
            {
                AddPathToList(path, showExistsMessage: false);
            }
        }
    }

    /// <summary>
    /// 添加拖拽的路径（支持多个）
    /// </summary>
    public void AddDroppedPaths(string[] paths)
    {
        foreach (var path in paths)
        {
            if (System.IO.Directory.Exists(path))
            {
                AddPathToList(path, showExistsMessage: false);
            }
        }
    }

    /// <summary>
    /// 添加路径到列表
    /// </summary>
    private void AddPathToList(string path, bool showExistsMessage = true)
    {
        if (string.IsNullOrWhiteSpace(path))
            return;

        path = path.Trim();
        
        if (CustomPaths.Any(p => p.Path.Equals(path, StringComparison.OrdinalIgnoreCase)))
        {
            if (showExistsMessage)
                MessageBox.Show("该路径已存在", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (!System.IO.Directory.Exists(path))
        {
            var result = MessageBox.Show($"路径 \"{path}\" 不存在，是否仍要添加？", "确认", 
                MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result != MessageBoxResult.Yes)
                return;
        }

        var customPath = new CustomPathItem { Path = path, IsSelected = true };
        customPath.PropertyChanged += (s, e) => NotifyCountsChanged();
        CustomPaths.Add(customPath);
        
        NotifyCountsChanged();
        _logger.LogInformation("添加自定义路径: {Path}", path);
    }

    [RelayCommand]
    private void RemoveCustomPath(CustomPathItem? item)
    {
        if (item != null)
        {
            CustomPaths.Remove(item);
            NotifyCountsChanged();
            _logger.LogInformation("移除自定义路径: {Path}", item.Path);
        }
    }

    [RelayCommand]
    private void AddQuickPath(string pathType)
    {
        string path = pathType switch
        {
            "Desktop" => Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
            "Documents" => Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "Downloads" => System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"),
            "D" => "D:\\",
            "ProgramFiles" => Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            _ => string.Empty
        };

        if (!string.IsNullOrEmpty(path) && !CustomPaths.Any(p => p.Path.Equals(path, StringComparison.OrdinalIgnoreCase)))
        {
            var customPath = new CustomPathItem { Path = path, IsSelected = true };
            customPath.PropertyChanged += (s, e) => NotifyCountsChanged();
            CustomPaths.Add(customPath);
            NotifyCountsChanged();
            _logger.LogInformation("添加快捷路径: {Path}", path);
        }
    }

    [RelayCommand]
    private void SaveConfig()
    {
        if (!ValidateConfig())
            return;

        try
        {
            var config = BuildConfig();
            
            var plugin = _pluginManager.GetPlugin("com.cleantools.builtin.customdirectory");
            if (plugin == null)
            {
                _logger.LogError("未找到自定义扫描插件");
                MessageBox.Show("未找到自定义扫描插件", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            
            if (plugin is IConfigurablePlugin configurablePlugin)
            {
                var json = JsonSerializer.Serialize(config);
                configurablePlugin.SetConfigJson(json);
                MessageBox.Show("配置已保存", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                _logger.LogInformation("保存配置成功");
                OnConfigured?.Invoke();
            }
            else
            {
                _logger.LogError("插件不支持配置: {Type}", plugin.GetType().FullName);
                MessageBox.Show($"插件不支持配置: {plugin.GetType().Name}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "保存配置失败");
            MessageBox.Show($"保存配置失败: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    [RelayCommand]
    private void Cancel()
    {
        _logger.LogInformation("取消配置");
        OnCancelled?.Invoke();
    }

    private bool ValidateConfig()
    {
        var selectedPaths = PresetPaths.Where(p => p.IsSelected && !string.IsNullOrEmpty(p.Path))
            .Select(p => p.Path)
            .Concat(CustomPaths.Where(p => p.IsSelected).Select(p => p.Path))
            .ToList();

        if (selectedPaths.Count == 0)
        {
            MessageBox.Show("请至少选择一个扫描路径", "验证失败", 
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        if (!FileTypes.Any(t => t.IsSelected))
        {
            MessageBox.Show("请至少选择一种文件类型", "验证失败", 
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        return true;
    }

    private CustomScanConfigData BuildConfig()
    {
        var paths = PresetPaths.Where(p => p.IsSelected && !string.IsNullOrEmpty(p.Path))
            .Select(p => p.Path)
            .Concat(CustomPaths.Where(p => p.IsSelected).Select(p => p.Path))
            .ToList();

        var patterns = new List<string>();
        foreach (var type in FileTypes.Where(t => t.IsSelected))
        {
            if (type.Name == "临时文件")
                patterns.AddRange(new[] { "*.tmp", "*.temp", "*.bak" });
            else if (type.Name == "日志文件")
                patterns.Add("*.log");
            else if (type.Name == "缓存文件")
                patterns.Add("*.cache");
        }

        return new CustomScanConfigData
        {
            ConfigName = "自定义扫描",
            ScanPaths = paths,
            FilePatterns = patterns,
            IncludeSubdirectories = true
        };
    }
}
