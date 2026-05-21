using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace CleanTools.UI.Views.Windows;

/// <summary>
/// TableEditorWindow.xaml 的交互逻辑
/// </summary>
public partial class TableEditorWindow : Window
{
    private static readonly Dictionary<string, string> ColumnNameMapping = new()
    {
        // 通用字段
        { "Id", "ID" },
        { "Extension", "扩展名" },
        { "Category", "分类" },
        { "SubCategory", "子分类" },
        { "DisplayName", "显示名称" },
        { "Description", "描述" },
        { "Icon", "图标" },
        { "IconType", "图标类型" },
        { "RiskLevel", "风险等级" },
        { "DeletionPriority", "删除优先级" },
        { "IsCommon", "是否常见" },
        { "CommonUse", "常见用途" },
        { "FileSize", "文件大小" },
        { "LastModified", "最后修改" },
        { "CreatedDate", "创建日期" },
        { "CreatedAt", "创建时间" },
        { "UpdatedAt", "更新时间" },
        { "Version", "版本" },
        
        // 标志位字段
        { "IsSystemFile", "系统文件" },
        { "IsTempFile", "临时文件" },
        { "IsBackupFile", "备份文件" },
        
        // FileTypes 表字段
        { "MimeType", "MIME类型" },
        { "DefaultApp", "默认应用" },
        { "CanExecute", "可执行" },
        
        // Categories 表字段
        { "Name", "名称" },
        { "ParentCategory", "父分类" },
        { "SortOrder", "排序" },
        { "Color", "颜色" },
        
        // FileTypeDescriptions 表字段
        { "FileType", "文件类型" },
        { "Title", "标题" },
        { "DetailedDescription", "详细描述" },
        { "DeleteSafety", "删除安全性" },
        
        // FolderDescriptions 表字段
        { "FolderName", "文件夹名" },
        { "FolderPath", "文件夹路径" },
        { "Purpose", "用途" },
        { "CanDelete", "可删除" },
        
        // FileTypeRules 表字段
        { "RuleName", "规则名称" },
        { "Pattern", "匹配模式" },
        { "Priority", "优先级" },
        { "IsEnabled", "是否启用" },
        
        // WhitelistRules 表字段
        { "RuleType", "规则类型" },
        { "RulePattern", "规则模式" },
        { "MinSizeBytes", "最小文件大小" },
        { "MaxSizeBytes", "最大文件大小" },
        { "MinAgeDays", "最小文件年龄" },
        { "MaxAgeDays", "最大文件年龄" },
        { "Reason", "保护原因" },
        { "IsCaseSensitive", "大小写敏感" },
        { "MatchSubdirectories", "匹配子目录" },
        { "CreatedBy", "创建者" },
        { "Source", "来源" },
        { "MatchCount", "匹配次数" },
        { "LastMatchedAt", "最后匹配时间" }
    };

    public TableEditorWindow()
    {
        InitializeComponent();
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            // 双击切换最大化/还原
            WindowState = WindowState == WindowState.Maximized 
                ? WindowState.Normal 
                : WindowState.Maximized;
        }
        else
        {
            DragMove();
        }
    }

    private void DataGrid_AutoGeneratingColumn(object sender, DataGridAutoGeneratingColumnEventArgs e)
    {
        // 将英文列名映射为中文
        if (ColumnNameMapping.TryGetValue(e.PropertyName, out var chineseName))
        {
            e.Column.Header = chineseName;
        }
        
        // Id 列设置为只读
        if (e.PropertyName == "Id")
        {
            e.Column.IsReadOnly = true;
        }
        
        // 所有列都自动根据内容和标题调整宽度
        e.Column.Width = DataGridLength.Auto;
        
        // 设置最小宽度，防止列太窄
        if (e.PropertyName == "Id")
        {
            e.Column.MinWidth = 50;
        }
        else if (e.PropertyName == "Icon" || e.PropertyName == "IconType")
        {
            e.Column.MinWidth = 70;
        }
        else if (e.PropertyName == "Extension" || e.PropertyName == "Category" || 
                 e.PropertyName == "SubCategory" || e.PropertyName == "RiskLevel")
        {
            e.Column.MinWidth = 80;
        }
        else if (e.PropertyName == "DisplayName" || e.PropertyName == "Description" || 
                 e.PropertyName == "DetailedDescription" || e.PropertyName == "Purpose")
        {
            e.Column.MinWidth = 100;
            e.Column.MaxWidth = 400;
        }
        else
        {
            e.Column.MinWidth = 80;
        }
    }
}
