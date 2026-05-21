using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CleanTools.Core.Helpers;
using CleanTools.Core.Services.FileType;
using CleanTools.UI.Views.Windows;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;
using System.IO;
using System.Threading.Tasks;
using System.Linq;

namespace CleanTools.UI.ViewModels;

public partial class TableEditorViewModel : ObservableObject
{
    private readonly DatabaseCsvService _csvService;
    private readonly ILogger<TableEditorViewModel> _logger;

    [ObservableProperty]
    private string _tableName = string.Empty;

    [ObservableProperty]
    private string _tableDisplayName = string.Empty;

    [ObservableProperty]
    private DataTable? _records;

    [ObservableProperty]
    private int _currentPage = 1;

    [ObservableProperty]
    private int _totalPages = 1;

    [ObservableProperty]
    private int _pageSize = 50;

    [ObservableProperty]
    private int _totalCount = 0;

    [ObservableProperty]
    private string _searchText = string.Empty;

    public TableEditorViewModel(
        DatabaseCsvService csvService,
        ILogger<TableEditorViewModel> logger)
    {
        _csvService = csvService;
        _logger = logger;
    }

    public async Task LoadTableAsync(string tableName)
    {
        try
        {
            TableName = tableName;
            TableDisplayName = GetDisplayName(tableName);
            
            _logger.LogInformation("Start loading table: {TableName}", tableName);
            
            await LoadDataAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load table: {TableName}", tableName);
            ModernDialog.ShowError("加载失败", ex.Message);
        }
    }

    private async Task LoadDataAsync()
    {
        try
        {
            var dbPath = DatabasePathHelper.GetFileTypesDatabasePath();
            if (!File.Exists(dbPath))
            {
                _logger.LogWarning("Database file does not exist: {Path}", dbPath);
                return;
            }

            await using var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={dbPath}");
            await connection.OpenAsync();

            await using var countCmd = connection.CreateCommand();
            countCmd.CommandText = $"SELECT COUNT(*) FROM {TableName}";
            TotalCount = Convert.ToInt32(await countCmd.ExecuteScalarAsync());
            TotalPages = (int)Math.Ceiling((double)TotalCount / PageSize);

            await using var dataCmd = connection.CreateCommand();
            var offset = (CurrentPage - 1) * PageSize;
            dataCmd.CommandText = $"SELECT * FROM {TableName} LIMIT {PageSize} OFFSET {offset}";

            await using var reader = await dataCmd.ExecuteReaderAsync();
            
            // 手动创建 DataTable 并填充数据，避免约束检查问题
            var dataTable = new DataTable();
            
            // 先创建列结构
            var schemaTable = reader.GetSchemaTable();
            if (schemaTable != null)
            {
                foreach (DataRow schemaRow in schemaTable.Rows)
                {
                    var columnName = schemaRow["ColumnName"]?.ToString() ?? "Unknown";
                    var dataType = schemaRow["DataType"] as Type ?? typeof(string);
                    
                    var column = new DataColumn(columnName, dataType)
                    {
                        AllowDBNull = true, // 强制允许空值，避免约束问题
                        Unique = false,     // 禁用唯一约束
                        Caption = GetColumnDisplayName(TableName, columnName) // 设置列的中文显示名
                    };
                    dataTable.Columns.Add(column);
                }
            }
            
            // 填充数据行
            while (await reader.ReadAsync())
            {
                var row = dataTable.NewRow();
                for (int i = 0; i < reader.FieldCount; i++)
                {
                    row[i] = reader.GetValue(i);
                }
                dataTable.Rows.Add(row);
            }
            
            Records = dataTable;

            _logger.LogInformation("Loaded table data: {TableName}, Count: {Count}", TableName, dataTable.Rows.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load data");
            throw;
        }
    }

    private string GetDisplayName(string tableName)
    {
        return tableName switch
        {
            "FileTypes" => "文件类型",
            "Categories" => "分类定义",
            "FileTypeDescriptions" => "文件类型描述",
            "FolderDescriptions" => "文件夹描述",
            "FileTypeRules" => "类型规则",
            "WhitelistRules" => "白名单规则",
            "FileIdentificationRules" => "文件识别规则",
            "RogueFolderPatterns" => "流氓软件目录特征",
            "RogueSignatures" => "流氓软件签名黑名单",
            "RogueWhitelist" => "流氓软件白名单",
            "RogueExcludePaths" => "流氓软件排除路径",
            "RogueMetadata" => "流氓软件元数据",
            _ => tableName
        };
    }

    private string GetColumnDisplayName(string tableName, string columnName)
    {
        // WhitelistRules 表列名映射
        if (tableName == "WhitelistRules")
        {
            return columnName switch
            {
                "Id" => "ID",
                "RuleName" => "规则名称",
                "RuleType" => "规则类型",
                "RulePattern" => "规则模式",
                "MinSizeBytes" => "最小文件大小",
                "MaxSizeBytes" => "最大文件大小",
                "MinAgeDays" => "最小文件年龄",
                "MaxAgeDays" => "最大文件年龄",
                "Category" => "分类",
                "Priority" => "优先级",
                "IsEnabled" => "启用",
                "Description" => "描述",
                "Reason" => "保护原因",
                "IsCaseSensitive" => "大小写敏感",
                "MatchSubdirectories" => "匹配子目录",
                "CreatedAt" => "创建时间",
                "UpdatedAt" => "更新时间",
                "CreatedBy" => "创建者",
                "Source" => "来源",
                "MatchCount" => "匹配次数",
                "LastMatchedAt" => "最后匹配时间",
                _ => columnName
            };
        }
        
        // 流氓软件目录特征表
        if (tableName == "RogueFolderPatterns")
        {
            return columnName switch
            {
                "Id" => "ID",
                "FolderName" => "目录名称",
                "DisplayName" => "显示名称",
                "Description" => "描述",
                "RiskLevel" => "风险等级",
                "Category" => "分类",
                "Source" => "来源",
                "IsEnabled" => "启用",
                "CreatedAt" => "创建时间",
                "UpdatedAt" => "更新时间",
                _ => columnName
            };
        }
        
        // 流氓软件签名表
        if (tableName == "RogueSignatures")
        {
            return columnName switch
            {
                "Id" => "ID",
                "SignatureName" => "签名名称",
                "DisplayName" => "显示名称",
                "Description" => "描述",
                "RiskLevel" => "风险等级",
                "Source" => "来源",
                "IsEnabled" => "启用",
                "CreatedAt" => "创建时间",
                "UpdatedAt" => "更新时间",
                _ => columnName
            };
        }
        
        // 流氓软件白名单表
        if (tableName == "RogueWhitelist")
        {
            return columnName switch
            {
                "Id" => "ID",
                "PathPattern" => "路径模式",
                "Description" => "描述",
                "Source" => "来源",
                "IsEnabled" => "启用",
                "CreatedAt" => "创建时间",
                _ => columnName
            };
        }
        
        // 其他表可以保持原样，后续可以逐步添加
        return columnName;
    }

    [RelayCommand]
    private async Task RefreshAsync()
    {
        _logger.LogInformation("Refresh table data");
        await LoadDataAsync();
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        try
        {
            if (Records == null || Records.GetChanges() == null)
            {
                ModernDialog.ShowMessage("提示", "没有需要保存的更改");
                return;
            }

            var result = ModernDialog.ShowConfirm("确认保存", $"确定要保存对 {TableDisplayName} 的修改吗？");
            if (result != ModernDialogResult.Yes)
                return;

            var dbPath = DatabasePathHelper.GetFileTypesDatabasePath();
            await using var connection = new Microsoft.Data.Sqlite.SqliteConnection($"Data Source={dbPath}");
            await connection.OpenAsync();

            var changes = Records.GetChanges();
            if (changes != null)
            {
                int addedCount = 0;
                int modifiedCount = 0;
                
                foreach (DataRow row in changes.Rows)
                {
                    if (row.RowState == DataRowState.Modified)
                    {
                        await UpdateRowAsync(connection, row);
                        modifiedCount++;
                    }
                    else if (row.RowState == DataRowState.Added)
                    {
                        await InsertRowAsync(connection, row);
                        addedCount++;
                    }
                }
                Records.AcceptChanges();
                
                ModernDialog.ShowSuccess("保存成功", $"新增: {addedCount} 条\n修改: {modifiedCount} 条");
                
                _logger.LogInformation("保存表格数据成功: {TableName}, 新增: {Added}, 修改: {Modified}", 
                    TableName, addedCount, modifiedCount);
                
                // 刷新数据以获取新的ID
                await LoadDataAsync();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "保存数据失败");
            ModernDialog.ShowError("保存失败", ex.Message);
        }
    }

    private async Task InsertRowAsync(Microsoft.Data.Sqlite.SqliteConnection connection, DataRow row)
    {
        var columnNames = new List<string>();
        var valueNames = new List<string>();
        var parameters = new List<Microsoft.Data.Sqlite.SqliteParameter>();

        foreach (DataColumn column in row.Table.Columns)
        {
            // 跳过 Id 列，让数据库自动生成
            if (column.ColumnName.Equals("Id", StringComparison.OrdinalIgnoreCase))
                continue;

            // 跳过空值
            if (row[column] == DBNull.Value)
                continue;

            columnNames.Add(column.ColumnName);
            valueNames.Add($"@{column.ColumnName}");
            parameters.Add(new Microsoft.Data.Sqlite.SqliteParameter($"@{column.ColumnName}", row[column]));
        }

        if (columnNames.Count == 0)
            return;

        var sql = $"INSERT INTO {TableName} ({string.Join(", ", columnNames)}) VALUES ({string.Join(", ", valueNames)})";
        
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddRange(parameters.ToArray());
        await cmd.ExecuteNonQueryAsync();
    }

    private async Task UpdateRowAsync(Microsoft.Data.Sqlite.SqliteConnection connection, DataRow row)
    {
        var setClause = new List<string>();
        var parameters = new List<Microsoft.Data.Sqlite.SqliteParameter>();

        foreach (DataColumn column in row.Table.Columns)
        {
            if (column.ColumnName.Equals("Id", StringComparison.OrdinalIgnoreCase))
                continue;

            setClause.Add($"{column.ColumnName} = @{column.ColumnName}");
            parameters.Add(new Microsoft.Data.Sqlite.SqliteParameter($"@{column.ColumnName}", row[column]));
        }

        parameters.Add(new Microsoft.Data.Sqlite.SqliteParameter("@Id", row["Id"]));

        var sql = $"UPDATE {TableName} SET {string.Join(", ", setClause)} WHERE Id = @Id";
        
        await using var cmd = connection.CreateCommand();
        cmd.CommandText = sql;
        cmd.Parameters.AddRange(parameters.ToArray());
        await cmd.ExecuteNonQueryAsync();
    }

    [RelayCommand(CanExecute = nameof(CanGoPreviousPage))]
    private async Task FirstPageAsync()
    {
        CurrentPage = 1;
        await LoadDataAsync();
    }

    [RelayCommand(CanExecute = nameof(CanGoPreviousPage))]
    private async Task PreviousPageAsync()
    {
        if (CurrentPage > 1)
        {
            CurrentPage--;
            await LoadDataAsync();
        }
    }

    [RelayCommand(CanExecute = nameof(CanGoNextPage))]
    private async Task NextPageAsync()
    {
        if (CurrentPage < TotalPages)
        {
            CurrentPage++;
            await LoadDataAsync();
        }
    }

    [RelayCommand(CanExecute = nameof(CanGoNextPage))]
    private async Task LastPageAsync()
    {
        CurrentPage = TotalPages;
        await LoadDataAsync();
    }

    private bool CanGoPreviousPage() => CurrentPage > 1;
    private bool CanGoNextPage() => CurrentPage < TotalPages;

    [RelayCommand]
    private async Task ImportAsync()
    {
        try
        {
            var dialog = new OpenFileDialog
            {
                Filter = "CSV Files|*.csv",
                DefaultExt = ".csv"
            };

            if (dialog.ShowDialog() != true)
                return;

            var result = ModernDialog.ShowConfirm("选择导入模式", "是 = 替换现有数据\n否 = 仅添加新数据");

            if (result == ModernDialogResult.No)
                return;

            bool replaceExisting = result == ModernDialogResult.Yes;

            bool success = false;
            int count = 0;
            string message = "";
            
            if (TableName == "FileTypeDescriptions")
            {
                (success, count, message) = await _csvService.ImportFileTypeDescriptionsAsync(dialog.FileName, replaceExisting);
            }
            else if (TableName == "FolderDescriptions")
            {
                (success, count, message) = await _csvService.ImportFolderDescriptionsAsync(dialog.FileName, replaceExisting);
            }
            else
            {
                message = "此表不支持导入";
            }

            if (success)
            {
                ModernDialog.ShowSuccess("导入成功", $"{message}\n文件: {dialog.FileName}");
                await RefreshAsync();
            }
            else
            {
                ModernDialog.ShowError("导入失败", $"{message}\n文件: {dialog.FileName}");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Import data failed");
            ModernDialog.ShowError("导入失败", ex.Message);
        }
    }

    [RelayCommand]
    private async Task ExportAsync()
    {
        try
        {
            var dialog = new SaveFileDialog
            {
                Filter = "CSV Files|*.csv",
                DefaultExt = ".csv",
                FileName = $"{TableName}_{DateTime.Now:yyyyMMdd}.csv"
            };

            if (dialog.ShowDialog() != true)
                return;

            bool success = false;
            string message = "";
            
            if (TableName == "FileTypeDescriptions")
            {
                success = await _csvService.ExportFileTypeDescriptionsAsync(dialog.FileName);
                message = success ? "导出成功" : "导出失败";
            }
            else if (TableName == "FolderDescriptions")
            {
                success = await _csvService.ExportFolderDescriptionsAsync(dialog.FileName);
                message = success ? "导出成功" : "导出失败";
            }
            else
            {
                message = "此表不支持导出";
            }

            if (success)
            {
                ModernDialog.ShowSuccess("导出成功", $"{message}\n文件: {dialog.FileName}");
            }
            else
            {
                ModernDialog.ShowError("导出失败", $"{message}\n文件: {dialog.FileName}");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Export data failed");
            ModernDialog.ShowError("导出失败", ex.Message);
        }
    }

    [RelayCommand]
    private void Close()
    {
        Application.Current.Windows.OfType<Window>()
            .FirstOrDefault(w => w.DataContext == this)?.Close();
    }

    [RelayCommand]
    private void Delete()
    {
        try
        {
            if (Records == null)
                return;

            // 获取选中的行
            var selectedRows = Records.Select().Where(r => r.RowState != DataRowState.Deleted).ToList();

            if (selectedRows.Count == 0)
            {
                ModernDialog.ShowMessage("提示", "请先选择要删除的记录");
                return;
            }

            var result = ModernDialog.ShowConfirm("确认删除", "确定要删除选中的记录吗？此操作不可撤销。");
            if (result != ModernDialogResult.Yes)
                return;

            // 这里只是从 DataTable 中删除，实际删除需要在保存时执行
            // 由于 DataGrid 的选择机制，这里简化处理
            ModernDialog.ShowMessage("提示", "请在表格中选择行后按 Delete 键删除，然后点击保存按钮提交更改。");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "删除数据失败");
            ModernDialog.ShowError("删除失败", ex.Message);
        }
    }

    [RelayCommand]
    private void Add()
    {
        try
        {
            if (Records == null)
                return;

            // 在 DataTable 中添加新行
            var newRow = Records.NewRow();
            
            // 需要为 Source 字段设置 'user' 默认值的表
            var tablesWithUserSource = new[] { "RogueFolderPatterns", "RogueSignatures", "RogueExcludePaths", "RogueWhitelist" };
            var needsUserSource = tablesWithUserSource.Contains(TableName, StringComparer.OrdinalIgnoreCase);
            
            // 设置默认值
            foreach (DataColumn column in Records.Columns)
            {
                if (column.ColumnName.Equals("Id", StringComparison.OrdinalIgnoreCase))
                    continue; // Id 由数据库自动生成
                
                // 为流氓软件相关表的 Source 字段设置默认值为 'user'
                if (needsUserSource && column.ColumnName.Equals("Source", StringComparison.OrdinalIgnoreCase))
                {
                    newRow[column] = "user";
                    continue;
                }
                
                // IsEnabled 默认为 1 (启用)
                if (column.ColumnName.Equals("IsEnabled", StringComparison.OrdinalIgnoreCase))
                {
                    newRow[column] = 1;
                    continue;
                }
                    
                if (column.DataType == typeof(string))
                    newRow[column] = string.Empty;
                else if (column.DataType == typeof(int) || column.DataType == typeof(long))
                    newRow[column] = 0;
                else if (column.DataType == typeof(bool))
                    newRow[column] = false;
                else if (column.DataType == typeof(DateTime))
                    newRow[column] = DateTime.Now;
            }
            
            Records.Rows.Add(newRow);
            
            _logger.LogInformation("添加新行到表格: {TableName}", TableName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "添加新行失败");
            ModernDialog.ShowError("添加失败", ex.Message);
        }
    }
}
