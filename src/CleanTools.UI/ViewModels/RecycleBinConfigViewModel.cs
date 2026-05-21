using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CleanTools.PluginHost;
using CleanTools.SDK.Abstractions;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace CleanTools.UI.ViewModels;

/// <summary>
/// 文件类型筛选项
/// </summary>
public partial class FileTypeFilterItem : ObservableObject
{
    [ObservableProperty]
    private string _name = string.Empty;

    [ObservableProperty]
    private string _icon = string.Empty;

    [ObservableProperty]
    private string _extensions = string.Empty;

    [ObservableProperty]
    private bool _isSelected;
}

/// <summary>
/// 自定义后缀名项
/// </summary>
public partial class ExtensionFilterItem : ObservableObject
{
    [ObservableProperty]
    private string _extension = string.Empty;

    [ObservableProperty]
    private bool _isSelected = true;
}

/// <summary>
/// 回收站配置数据
/// </summary>
public class RecycleBinConfigData
{
    public bool IsConfigured { get; set; }
    public List<string> SelectedFileTypes { get; set; } = new();
    public List<string> CustomExtensions { get; set; } = new();
    public List<string> ContainsPatterns { get; set; } = new();
    public long MinFileSize { get; set; } // 字节
    public long MaxFileSize { get; set; } // 字节，0表示不限制
    public int DeletedDaysAgo { get; set; } // 删除天数，0表示不限制
    public bool CleanAllByDefault { get; set; } = true;
}

/// <summary>
/// 回收站配置 ViewModel
/// </summary>
public partial class RecycleBinConfigViewModel : ObservableObject
{
    private readonly ILogger<RecycleBinConfigViewModel> _logger;
    private readonly PluginManager _pluginManager;

    [ObservableProperty]
    private ObservableCollection<FileTypeFilterItem> _fileTypes = new();

    [ObservableProperty]
    private ObservableCollection<ExtensionFilterItem> _customExtensions = new();

    [ObservableProperty]
    private string _extensionInput = string.Empty;

    [ObservableProperty]
    private string _containsPatternInput = string.Empty;

    [ObservableProperty]
    private ObservableCollection<string> _containsPatterns = new();

    [ObservableProperty]
    private bool _enableSizeFilter;

    [ObservableProperty]
    private string _minFileSizeText = "0";

    [ObservableProperty]
    private string _maxFileSizeText = "0";

    [ObservableProperty]
    private int _selectedSizeUnit; // 0=KB, 1=MB, 2=GB

    [ObservableProperty]
    private bool _enableTimeFilter;

    [ObservableProperty]
    private int _deletedDaysAgo = 30;

    [ObservableProperty]
    private bool _cleanAllByDefault = true;

    public int SelectedFileTypeCount => FileTypes.Count(f => f.IsSelected);
    public int TotalFileTypeCount => FileTypes.Count;
    public int CustomExtensionCount => CustomExtensions.Count;
    public int ContainsPatternCount => ContainsPatterns.Count;

    public Action? OnConfigured { get; set; }
    public Action? OnCancelled { get; set; }

    public RecycleBinConfigViewModel(
        PluginManager pluginManager,
        ILogger<RecycleBinConfigViewModel> logger)
    {
        _pluginManager = pluginManager ?? throw new ArgumentNullException(nameof(pluginManager));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        InitializeDefaults();
        LoadExistingConfig();
    }

    private void InitializeDefaults()
    {
        // 预设文件类型
        FileTypes = new ObservableCollection<FileTypeFilterItem>
        {
            new() { Name = "图片文件", Icon = "Image", Extensions = ".jpg,.jpeg,.png,.gif,.bmp,.webp,.ico,.svg", IsSelected = true },
            new() { Name = "文档文件", Icon = "FileDocument", Extensions = ".doc,.docx,.xls,.xlsx,.ppt,.pptx,.pdf,.txt,.rtf", IsSelected = true },
            new() { Name = "视频文件", Icon = "Video", Extensions = ".mp4,.avi,.mkv,.mov,.wmv,.flv,.webm", IsSelected = true },
            new() { Name = "音频文件", Icon = "Music", Extensions = ".mp3,.wav,.flac,.aac,.ogg,.wma", IsSelected = true },
            new() { Name = "压缩文件", Icon = "FolderZip", Extensions = ".zip,.rar,.7z,.tar,.gz,.bz2", IsSelected = true },
            new() { Name = "临时文件", Icon = "FileAlert", Extensions = ".tmp,.temp,.bak,.old,.cache", IsSelected = true },
            new() { Name = "日志文件", Icon = "FileDocument", Extensions = ".log,.logs", IsSelected = true },
            new() { Name = "可执行文件", Icon = "Application", Extensions = ".exe,.msi,.dll,.bat,.cmd,.ps1", IsSelected = false },
            new() { Name = "其他文件", Icon = "File", Extensions = "*", IsSelected = true }
        };

        // 订阅变化
        foreach (var item in FileTypes)
        {
            item.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(FileTypeFilterItem.IsSelected))
                    NotifyCountsChanged();
            };
        }
    }

    private void NotifyCountsChanged()
    {
        OnPropertyChanged(nameof(SelectedFileTypeCount));
        OnPropertyChanged(nameof(TotalFileTypeCount));
        OnPropertyChanged(nameof(CustomExtensionCount));
        OnPropertyChanged(nameof(ContainsPatternCount));
    }

    private void LoadExistingConfig()
    {
        try
        {
            var plugin = _pluginManager.GetPlugin("com.cleantools.builtin.recyclebin");
            if (plugin is IConfigurablePlugin configurablePlugin)
            {
                var json = configurablePlugin.GetConfigJson();
                if (!string.IsNullOrEmpty(json))
                {
                    var config = JsonSerializer.Deserialize<RecycleBinConfigData>(json);
                    if (config != null && config.IsConfigured)
                    {
                        ApplyConfig(config);
                        _logger.LogInformation("已加载回收站配置");
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "加载回收站配置失败");
        }
    }

    private void ApplyConfig(RecycleBinConfigData config)
    {
        // 应用文件类型选择
        foreach (var fileType in FileTypes)
        {
            fileType.IsSelected = config.SelectedFileTypes.Contains(fileType.Name);
        }

        // 应用自定义后缀
        foreach (var ext in config.CustomExtensions)
        {
            var item = new ExtensionFilterItem { Extension = ext, IsSelected = true };
            item.PropertyChanged += (s, e) => NotifyCountsChanged();
            CustomExtensions.Add(item);
        }

        // 应用包含字符
        foreach (var pattern in config.ContainsPatterns)
        {
            ContainsPatterns.Add(pattern);
        }

        // 应用大小筛选
        if (config.MinFileSize > 0 || config.MaxFileSize > 0)
        {
            EnableSizeFilter = true;
            MinFileSizeText = (config.MinFileSize / 1024).ToString(); // 转为KB
            MaxFileSizeText = config.MaxFileSize > 0 ? (config.MaxFileSize / 1024).ToString() : "0";
        }

        // 应用时间筛选
        if (config.DeletedDaysAgo > 0)
        {
            EnableTimeFilter = true;
            DeletedDaysAgo = config.DeletedDaysAgo;
        }

        CleanAllByDefault = config.CleanAllByDefault;
        NotifyCountsChanged();
    }


    [RelayCommand]
    private void SelectAllFileTypes()
    {
        foreach (var item in FileTypes)
        {
            item.IsSelected = true;
        }
    }

    [RelayCommand]
    private void DeselectAllFileTypes()
    {
        foreach (var item in FileTypes)
        {
            item.IsSelected = false;
        }
    }

    [RelayCommand]
    private void AddExtension()
    {
        if (string.IsNullOrWhiteSpace(ExtensionInput))
            return;

        var ext = ExtensionInput.Trim();
        if (!ext.StartsWith("."))
            ext = "." + ext;

        if (CustomExtensions.Any(e => e.Extension.Equals(ext, StringComparison.OrdinalIgnoreCase)))
            return;

        var item = new ExtensionFilterItem { Extension = ext.ToLower(), IsSelected = true };
        item.PropertyChanged += (s, e) => NotifyCountsChanged();
        CustomExtensions.Add(item);
        ExtensionInput = string.Empty;
        NotifyCountsChanged();
    }

    [RelayCommand]
    private void RemoveExtension(ExtensionFilterItem item)
    {
        CustomExtensions.Remove(item);
        NotifyCountsChanged();
    }

    [RelayCommand]
    private void AddContainsPattern()
    {
        if (string.IsNullOrWhiteSpace(ContainsPatternInput))
            return;

        var pattern = ContainsPatternInput.Trim();
        if (ContainsPatterns.Contains(pattern))
            return;

        ContainsPatterns.Add(pattern);
        ContainsPatternInput = string.Empty;
        NotifyCountsChanged();
    }

    [RelayCommand]
    private void RemoveContainsPattern(string pattern)
    {
        ContainsPatterns.Remove(pattern);
        NotifyCountsChanged();
    }

    [RelayCommand]
    private void Save()
    {
        try
        {
            var config = new RecycleBinConfigData
            {
                IsConfigured = true,
                SelectedFileTypes = FileTypes.Where(f => f.IsSelected).Select(f => f.Name).ToList(),
                CustomExtensions = CustomExtensions.Select(e => e.Extension).ToList(),
                ContainsPatterns = ContainsPatterns.ToList(),
                CleanAllByDefault = CleanAllByDefault
            };

            // 处理大小筛选
            if (EnableSizeFilter)
            {
                if (long.TryParse(MinFileSizeText, out var minSize))
                {
                    config.MinFileSize = minSize * 1024; // KB转字节
                }
                if (long.TryParse(MaxFileSizeText, out var maxSize) && maxSize > 0)
                {
                    config.MaxFileSize = maxSize * 1024;
                }
            }

            // 处理时间筛选
            if (EnableTimeFilter)
            {
                config.DeletedDaysAgo = DeletedDaysAgo;
            }

            // 保存到插件
            var plugin = _pluginManager.GetPlugin("com.cleantools.builtin.recyclebin");
            if (plugin is IConfigurablePlugin configurablePlugin)
            {
                var json = JsonSerializer.Serialize(config);
                configurablePlugin.SetConfigJson(json);
                _logger.LogInformation("回收站配置已保存");
            }

            OnConfigured?.Invoke();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "保存回收站配置失败");
        }
    }

    [RelayCommand]
    private void Cancel()
    {
        OnCancelled?.Invoke();
    }
}
