using System.IO;
using System.Windows;
using System.Windows.Input;
using CleanTools.UI.Models;

namespace CleanTools.UI.Views.Windows;

/// <summary>
/// 添加文件识别规则对话框
/// </summary>
public partial class AddFileTypeDialog : Window
{
    private readonly CleanItemViewModel _item;
    private readonly bool _isDirectory;
    private readonly string _itemName;
    private readonly string _itemPath;
    private readonly string _parentDir;
    private readonly string _extension;

    /// <summary>
    /// 对话框结果
    /// </summary>
    public FileTypeDialogResult? Result { get; private set; }

    public AddFileTypeDialog(CleanItemViewModel item)
    {
        InitializeComponent();
        _item = item ?? throw new ArgumentNullException(nameof(item));
        
        // 判断是文件还是目录
        _isDirectory = Directory.Exists(item.Path);
        _itemPath = item.Path;
        _itemName = Path.GetFileName(item.Path);
        _parentDir = Path.GetDirectoryName(item.Path) ?? string.Empty;
        _extension = Path.GetExtension(item.Path);
        
        InitializeFromItem();
    }

    private void InitializeFromItem()
    {
        // 设置图标和类型
        ItemTypeIcon.Text = _isDirectory ? "📁" : "📄";
        ItemTypeText.Text = _isDirectory ? "类型: 目录" : "类型: 文件";
        ItemSizeText.Text = $"  大小: {FormatSize(_item.Size)}";
        
        // 显示文件信息
        FileNameText.Text = _item.Name;
        FilePathText.Text = _item.Path;
        
        // 设置匹配方式预览
        ExactPathPreview.Text = $"匹配: {_itemPath}";
        DirNamePreview.Text = _isDirectory 
            ? $"匹配所有名为 \"{_itemName}\" 的目录" 
            : $"匹配所有名为 \"{_itemName}\" 的文件";
        ParentDirPreview.Text = $"匹配 {Path.GetFileName(_parentDir)} 目录下所有内容";
        ExtensionPreview.Text = string.IsNullOrEmpty(_extension) 
            ? "（当前项目无扩展名）" 
            : $"匹配所有 {_extension} 文件";
        
        // 如果是目录，禁用扩展名匹配
        if (_isDirectory || string.IsNullOrEmpty(_extension))
        {
            ExtensionRadio.IsEnabled = false;
            ExtensionRadio.Opacity = 0.5;
        }
        
        // 根据路径智能猜测分类和显示名称
        var (category, displayName, description, riskLevel) = GuessFileInfo();
        CategoryComboBox.Text = category;
        DisplayNameTextBox.Text = displayName;
        DescriptionTextBox.Text = description;
        RiskLevelComboBox.SelectedIndex = riskLevel switch
        {
            "High" => 2,
            "Medium" => 1,
            _ => 0
        };
        
        // 设置优先级
        PrioritySlider.Value = riskLevel == "High" ? 150 : 100;
    }

    private (string category, string displayName, string description, string riskLevel) GuessFileInfo()
    {
        var pathLower = _itemPath.ToLowerInvariant();
        var nameLower = _itemName.ToLowerInvariant();
        
        // Steam 游戏
        if (pathLower.Contains("steamapps\\common") || pathLower.Contains("steam\\steamapps"))
        {
            return ("游戏", $"Steam 游戏 - {_itemName}", "Steam 平台安装的游戏文件", "High");
        }
        
        // Epic 游戏
        if (pathLower.Contains("epic games"))
        {
            return ("游戏", $"Epic 游戏 - {_itemName}", "Epic Games 平台安装的游戏文件", "High");
        }
        
        // 微信
        if (pathLower.Contains("wechat") || pathLower.Contains("weixin"))
        {
            return ("应用数据", "微信数据", "微信聊天记录和缓存文件", "High");
        }
        
        // QQ
        if (pathLower.Contains("tencent files") || pathLower.Contains("qq"))
        {
            return ("应用数据", "QQ数据", "QQ聊天记录和缓存文件", "High");
        }
        
        // 浏览器缓存
        if (pathLower.Contains("\\cache") || pathLower.Contains("\\cache2"))
        {
            if (pathLower.Contains("chrome")) return ("缓存", "Chrome 缓存", "Google Chrome 浏览器缓存", "Low");
            if (pathLower.Contains("edge")) return ("缓存", "Edge 缓存", "Microsoft Edge 浏览器缓存", "Low");
            if (pathLower.Contains("firefox")) return ("缓存", "Firefox 缓存", "Mozilla Firefox 浏览器缓存", "Low");
            return ("缓存", "浏览器缓存", "浏览器网页缓存文件", "Low");
        }
        
        // npm/node
        if (pathLower.Contains("npm-cache") || pathLower.Contains("node_modules"))
        {
            return ("缓存", "npm 缓存", "Node.js 包管理器缓存", "Low");
        }
        
        // NuGet
        if (pathLower.Contains(".nuget"))
        {
            return ("缓存", "NuGet 缓存", ".NET 包管理器缓存", "Medium");
        }
        
        // Visual Studio
        if (pathLower.Contains("visualstudio"))
        {
            return ("缓存", "Visual Studio 缓存", "Visual Studio IDE 缓存文件", "Low");
        }
        
        // 临时文件
        if (pathLower.Contains("\\temp") || pathLower.Contains("\\tmp"))
        {
            return ("临时文件", "临时文件", "系统或应用程序临时文件", "Low");
        }
        
        // 日志文件
        if (pathLower.Contains("\\logs") || _extension.ToLower() == ".log")
        {
            return ("日志", "日志文件", "应用程序日志文件", "Low");
        }
        
        // 根据扩展名猜测
        return _extension.ToLowerInvariant() switch
        {
            ".log" or ".logs" => ("日志", "日志文件", "日志文件", "Low"),
            ".tmp" or ".temp" => ("临时文件", "临时文件", "临时文件", "Low"),
            ".bak" or ".backup" or ".old" => ("备份文件", "备份文件", "备份文件", "Medium"),
            ".cache" => ("缓存", "缓存文件", "缓存文件", "Low"),
            ".exe" or ".dll" => ("应用程序", _itemName, "可执行程序", "High"),
            _ => ("其他", _itemName, "", "Medium")
        };
    }

    private void MatchType_Changed(object sender, RoutedEventArgs e)
    {
        // 显示/隐藏关键字输入框
        if (KeywordTextBox != null)
        {
            KeywordTextBox.Visibility = KeywordRadio.IsChecked == true 
                ? Visibility.Visible 
                : Visibility.Collapsed;
            
            if (KeywordRadio.IsChecked == true && string.IsNullOrEmpty(KeywordTextBox.Text))
            {
                // 自动填充一个建议的关键字
                KeywordTextBox.Text = Path.GetFileName(_parentDir);
            }
        }
    }

    private void KeywordTextBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        // 可以在这里更新预览
    }

    private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        // 验证必填字段
        if (string.IsNullOrWhiteSpace(CategoryComboBox.Text))
        {
            ModernDialog.ShowWarning("验证失败", "请选择或输入分类");
            CategoryComboBox.Focus();
            return;
        }

        if (string.IsNullOrWhiteSpace(DisplayNameTextBox.Text))
        {
            ModernDialog.ShowWarning("验证失败", "请输入显示名称");
            DisplayNameTextBox.Focus();
            return;
        }

        if (KeywordRadio.IsChecked == true && string.IsNullOrWhiteSpace(KeywordTextBox.Text))
        {
            ModernDialog.ShowWarning("验证失败", "请输入匹配关键字");
            KeywordTextBox.Focus();
            return;
        }

        // 获取风险等级
        var riskLevel = RiskLevelComboBox.SelectedIndex switch
        {
            0 => "Low",
            1 => "Medium",
            2 => "High",
            _ => "Low"
        };

        // 确定匹配类型和模式
        var (ruleType, pathPattern, fileNamePattern) = GetMatchPattern();

        Result = new FileTypeDialogResult
        {
            FilePath = _item.Path,
            DirectoryPath = _parentDir,
            FileName = _itemName,
            Extension = _extension.ToLowerInvariant(),
            Category = CategoryComboBox.Text.Trim(),
            DisplayName = DisplayNameTextBox.Text.Trim(),
            Description = DescriptionTextBox.Text?.Trim(),
            RiskLevel = riskLevel,
            DeletionPriority = (int)PrioritySlider.Value,
            RuleType = ruleType,
            PathPattern = pathPattern,
            FileNamePattern = fileNamePattern,
            IncludeSubdirectories = IncludeSubdirCheckBox.IsChecked == true,
            IsDirectory = _isDirectory
        };

        DialogResult = true;
        Close();
    }

    private (string ruleType, string? pathPattern, string? fileNamePattern) GetMatchPattern()
    {
        if (ExactPathRadio.IsChecked == true)
        {
            return ("PathPattern", _itemPath, null);
        }
        
        if (DirNameRadio.IsChecked == true)
        {
            return ("FileNamePattern", null, _itemName);
        }
        
        if (ParentDirRadio.IsChecked == true)
        {
            return ("PathPattern", _parentDir + "\\*", null);
        }
        
        if (KeywordRadio.IsChecked == true)
        {
            return ("PathPattern", "*" + KeywordTextBox.Text.Trim() + "*", null);
        }
        
        if (ExtensionRadio.IsChecked == true)
        {
            return ("Extension", null, null);
        }
        
        // 默认精确路径
        return ("PathPattern", _itemPath, null);
    }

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

/// <summary>
/// 文件类型对话框结果
/// </summary>
public class FileTypeDialogResult
{
    /// <summary>
    /// 完整文件路径
    /// </summary>
    public string FilePath { get; set; } = string.Empty;
    
    /// <summary>
    /// 目录路径
    /// </summary>
    public string DirectoryPath { get; set; } = string.Empty;
    
    /// <summary>
    /// 文件名
    /// </summary>
    public string FileName { get; set; } = string.Empty;
    
    /// <summary>
    /// 扩展名
    /// </summary>
    public string Extension { get; set; } = string.Empty;
    
    /// <summary>
    /// 分类
    /// </summary>
    public string Category { get; set; } = string.Empty;
    
    /// <summary>
    /// 显示名称
    /// </summary>
    public string DisplayName { get; set; } = string.Empty;
    
    /// <summary>
    /// 描述
    /// </summary>
    public string? Description { get; set; }
    
    /// <summary>
    /// 风险等级
    /// </summary>
    public string RiskLevel { get; set; } = "Low";
    
    /// <summary>
    /// 删除优先级
    /// </summary>
    public int DeletionPriority { get; set; } = 100;
    
    /// <summary>
    /// 规则类型: PathPattern, FileNamePattern, Extension, Combined
    /// </summary>
    public string RuleType { get; set; } = "PathPattern";
    
    /// <summary>
    /// 路径模式
    /// </summary>
    public string? PathPattern { get; set; }
    
    /// <summary>
    /// 文件名模式
    /// </summary>
    public string? FileNamePattern { get; set; }
    
    /// <summary>
    /// 是否包含子目录
    /// </summary>
    public bool IncludeSubdirectories { get; set; } = true;
    
    /// <summary>
    /// 是否为目录
    /// </summary>
    public bool IsDirectory { get; set; }
    
    // 保留旧属性以兼容
    public bool IsTempFile { get; set; }
    public bool IsBackupFile { get; set; }
    public bool IsSystemFile { get; set; }
}
