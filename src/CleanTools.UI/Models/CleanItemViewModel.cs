using CommunityToolkit.Mvvm.ComponentModel;
using CleanTools.SDK.Enums;
using CleanTools.SDK.Models;

namespace CleanTools.UI.Models;

/// <summary>
/// 清理项 ViewModel
/// </summary>
public partial class CleanItemViewModel : ObservableObject
{
    public CleanItem Model { get; }

    [ObservableProperty]
    private bool _isSelected = true;

    [ObservableProperty]
    private bool _isVisible = true;

    public string Name
    {
        get => Model.Name;
        set
        {
            if (Model.Name != value)
            {
                Model.Name = value;
                OnPropertyChanged();
            }
        }
    }

    public string Path
    {
        get => Model.Path;
        set
        {
            if (Model.Path != value)
            {
                Model.Path = value;
                OnPropertyChanged();
            }
        }
    }

    public long Size
    {
        get => Model.Size;
        set
        {
            if (Model.Size != value)
            {
                Model.Size = value;
                OnPropertyChanged();
            }
        }
    }

    public CleanItemType Type
    {
        get => Model.Type;
        set
        {
            if (Model.Type != value)
            {
                Model.Type = value;
                OnPropertyChanged();
            }
        }
    }

    public string Category
    {
        get => Model.Category;
        set
        {
            if (Model.Category != value)
            {
                Model.Category = value;
                OnPropertyChanged();
            }
        }
    }

    public string Description
    {
        get => Model.Description;
        set
        {
            if (Model.Description != value)
            {
                Model.Description = value;
                OnPropertyChanged();
            }
        }
    }

    public RiskLevel Risk
    {
        get => Model.Risk;
        set
        {
            if (Model.Risk != value)
            {
                Model.Risk = value;
                OnPropertyChanged();
            }
        }
    }

    public DateTime? ModifiedTime
    {
        get => Model.ModifiedTime;
        set
        {
            if (Model.ModifiedTime != value)
            {
                Model.ModifiedTime = value;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>
    /// 文件扩展名（优先使用文件类型数据库中的扩展名）
    /// </summary>
    public string FileExtension
    {
        get
        {
            var ext = GetExtendedValue<string>("FileTypeExtension");
            if (!string.IsNullOrWhiteSpace(ext))
            {
                return ext!;
            }

            return System.IO.Path.GetExtension(Model.Path);
        }
    }

    /// <summary>
    /// 所在目录路径
    /// </summary>
    public string DirectoryPath
    {
        get => System.IO.Path.GetDirectoryName(Model.Path) ?? string.Empty;
        set { /* 只读，不允许设置 */ }
    }

    /// <summary>
    /// 所在磁盘（盘符）
    /// </summary>
    public string DriveRoot
    {
        get => System.IO.Path.GetPathRoot(Model.Path) ?? string.Empty;
        set { /* 只读，不允许设置 */ }
    }

    /// <summary>
    /// 盘符标签文本（例如 "C:"），用于紧凑显示
    /// </summary>
    public string DriveLabel
    {
        get
        {
            if (string.IsNullOrWhiteSpace(DriveRoot))
            {
                return string.Empty;
            }

            // 去掉路径末尾的反斜杠，将 "E:\\" 变为 "E:"
            var trimmed = DriveRoot.TrimEnd('\\');
            return trimmed;
        }
    }

    /// <summary>
    /// 文件类型分类（来自文件类型数据库）
    /// </summary>
    public string FileTypeCategory
    {
        get
        {
            // 优先从数据库获取分类（文件和文件夹都可以有数据库规则）
            var category = GetExtendedValue<string>("FileTypeCategory");
            if (!string.IsNullOrWhiteSpace(category))
            {
                return category;
            }
            
            // 如果是文件夹且没有数据库规则，返回"文件夹"
            if (Model.Type == SDK.Enums.CleanItemType.Folder || 
                Model.Type == SDK.Enums.CleanItemType.Directory)
            {
                return "文件夹";
            }
            
            // 文件没有数据库规则，返回"NoDB"
            return "NoDB";
        }
        set { /* 只读，来自数据库 */ }
    }

    /// <summary>
    /// 文件类型显示名称（来自文件类型数据库）
    /// </summary>
    public string? FileTypeDisplayName
    {
        get => GetExtendedValue<string>("FileTypeDisplayName");
        set { /* 只读，来自数据库 */ }
    }

    /// <summary>
    /// 文件类型风险等级（Low/Medium/High 等，来自文件类型数据库）
    /// </summary>
    public string? FileTypeRiskLevel
    {
        get => GetExtendedValue<string>("FileTypeRiskLevel");
        set { /* 只读，来自数据库 */ }
    }

    /// <summary>
    /// 文件类型删除优先级（0-100，来自文件类型数据库）
    /// </summary>
    public int? FileTypeDeletionPriority
    {
        get => GetExtendedValue<int>("FileTypeDeletionPriority");
        set { /* 只读，来自数据库 */ }
    }

    /// <summary>
    /// 格式化的大小
    /// </summary>
    public string FormattedSize
    {
        get => FormatSize(Size);
        set { /* 只读，计算属性 */ }
    }

    /// <summary>
    /// 风险级别文本
    /// </summary>
    public string RiskText
    {
        get => Risk switch
        {
            RiskLevel.Low => "低风险",
            RiskLevel.Medium => "中风险",
            RiskLevel.High => "高风险",
            RiskLevel.Critical => "危险",
            _ => "未知"
        };
        set { /* 只读，计算属性 */ }
    }

    /// <summary>
    /// 类型图标（使用彩色表情）
    /// </summary>
    public string TypeIcon
    {
        get => Type switch
        {
            CleanItemType.File => "📄",        // 文件
            CleanItemType.Directory => "📁",   // 文件夹
            CleanItemType.RegistryKey => "🔑",  // 注册表键
            CleanItemType.RegistryValue => "⚙️", // 注册表值
            _ => "❓"                           // 未知
        };
        set { /* 只读，计算属性 */ }
    }

    /// <summary>
    /// 悬停提示文本
    /// </summary>
    public string TooltipText
    {
        get
        {
            // 优先使用Model中已有的描述
            if (!string.IsNullOrWhiteSpace(Model.Description))
            {
                return Model.Description;
            }

            // 从服务获取描述
            var descriptionService = App.GetService<Core.Services.FileType.IFileTypeDescriptionService>();
            if (descriptionService == null)
            {
                return Type == CleanItemType.Folder ? "文件夹" : "文件";
            }

            // 文件夹：从数据库查询
            if (Model.Type == SDK.Enums.CleanItemType.Folder)
            {
                return descriptionService.GetFolderTooltip(Model.Name);
            }

            // 文件：从数据库查询
            return descriptionService.GetFileTooltip(FileExtension);
        }
        set { /* 只读，计算属性 */ }
    }

    public CleanItemViewModel(CleanItem model)
    {
        Model = model;
        IsSelected = model.IsSelected;
    }

    /// <summary>
    /// 通知属性变化（供外部调用）
    /// </summary>
    public new void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);
    }

    private T? GetExtendedValue<T>(string key)
    {
        if (Model.ExtendedData.TryGetValue(key, out var value) && value is T typed)
        {
            return typed;
        }

        return default;
    }

    /// <summary>
    /// 格式化文件大小
    /// </summary>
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
        return $"{len:0.##} {sizes[order]}";
    }
}
