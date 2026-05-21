using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using CleanTools.UI.ViewModels;

namespace CleanTools.UI.Views.Windows;

/// <summary>
/// CustomScanConfigDialog.xaml 的交互逻辑
/// </summary>
public partial class CustomScanConfigDialog : Window
{
    // 使用统一的调试日志
    private static void LogDebug(string message) => DebugHelper.Log($"[DragDrop] {message}");

    public CustomScanConfigDialog()
    {
        InitializeComponent();
        
        LogDebug("=== CustomScanConfigDialog 构造函数 ===");
        
        // 设置拖放支持（和参考项目完全相同的方式）
        SetupDragDrop();
        
        // 添加键盘快捷键支持 (Ctrl+V 粘贴文件夹)
        KeyDown += CustomScanConfigDialog_KeyDown;
    }
    
    /// <summary>
    /// 设置拖放支持（参考 MhResourceTool 项目的实现方式）
    /// </summary>
    private void SetupDragDrop()
    {
        this.AllowDrop = true;
        this.Drop += Window_Drop;
        this.DragEnter += Window_DragEnter;
        LogDebug("DragDrop setup completed");
    }
    
    /// <summary>
    /// 拖拽进入事件
    /// </summary>
    private void Window_DragEnter(object sender, DragEventArgs e)
    {
        LogDebug($">>> DragEnter fired! DataPresent={e.Data.GetDataPresent(DataFormats.FileDrop)}");
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            e.Effects = DragDropEffects.Copy;
        }
        else
        {
            e.Effects = DragDropEffects.None;
        }
        e.Handled = true;
    }
    
    /// <summary>
    /// 放置事件
    /// </summary>
    private void Window_Drop(object sender, DragEventArgs e)
    {
        LogDebug(">>> Drop fired!");
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
            LogDebug($"    Files count: {files?.Length ?? 0}");
            
            if (files != null && files.Length > 0)
            {
                // 筛选出文件夹
                var folders = files.Where(f => System.IO.Directory.Exists(f)).ToArray();
                LogDebug($"    Folders count: {folders.Length}");
                
                if (folders.Length > 0 && DataContext is CustomScanConfigViewModel viewModel)
                {
                    viewModel.AddDroppedPaths(folders);
                    LogDebug($"    Added {folders.Length} folders");
                }
                else if (folders.Length == 0)
                {
                    MessageBox.Show("请拖入文件夹，不支持文件", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
        }
        e.Handled = true;
    }
    
    private void CustomScanConfigDialog_KeyDown(object sender, KeyEventArgs e)
    {
        // Ctrl+V 粘贴文件夹
        if (e.Key == Key.V && Keyboard.Modifiers == ModifierKeys.Control)
        {
            PasteFoldersFromClipboard();
            e.Handled = true;
        }
    }
    
    private void PasteFoldersFromClipboard()
    {
        try
        {
            if (Clipboard.ContainsFileDropList())
            {
                var files = Clipboard.GetFileDropList();
                var folders = new List<string>();
                
                foreach (string? path in files)
                {
                    if (!string.IsNullOrEmpty(path) && System.IO.Directory.Exists(path))
                    {
                        folders.Add(path);
                        LogDebug($"Clipboard folder: {path}");
                    }
                }
                
                if (folders.Count > 0 && DataContext is CustomScanConfigViewModel viewModel)
                {
                    viewModel.AddDroppedPaths(folders.ToArray());
                    LogDebug($"Added {folders.Count} folders from clipboard");
                }
                else if (folders.Count == 0 && files.Count > 0)
                {
                    MessageBox.Show("剪贴板中没有文件夹，请复制文件夹后再粘贴", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            else
            {
                MessageBox.Show("剪贴板中没有文件或文件夹\n\n请在资源管理器中选择文件夹，按 Ctrl+C 复制，然后回到此窗口按 Ctrl+V 粘贴", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
        catch (Exception ex)
        {
            LogDebug($"Clipboard error: {ex.Message}");
        }
    }

    public CustomScanConfigDialog(CustomScanConfigViewModel viewModel) : this()
    {
        DataContext = viewModel;
        
        // 设置事件处理
        viewModel.OnConfigured = () =>
        {
            DialogResult = true;
            Close();
        };
        
        viewModel.OnCancelled = () =>
        {
            DialogResult = false;
            Close();
        };
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            WindowState = WindowState == WindowState.Maximized 
                ? WindowState.Normal 
                : WindowState.Maximized;
        }
        else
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

    private void NavItem_Checked(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.RadioButton radioButton)
        {
            var tag = radioButton.Tag?.ToString();
            
            if (PathsPanel != null && TypesPanel != null)
            {
                PathsPanel.Visibility = tag == "Paths" ? Visibility.Visible : Visibility.Collapsed;
                TypesPanel.Visibility = tag == "Types" ? Visibility.Visible : Visibility.Collapsed;
            }
        }
    }

    #region 拖放区域双击功能

    private void DropZone_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        // 双击打开文件夹浏览对话框
        if (e.ClickCount == 2)
        {
            OpenFolderBrowserDialog();
            e.Handled = true;
        }
    }

    private void OpenFolderBrowserDialog()
    {
        var dialog = new Ookii.Dialogs.Wpf.VistaFolderBrowserDialog
        {
            Description = "选择要添加的文件夹",
            UseDescriptionForTitle = true,
            Multiselect = true
        };

        if (dialog.ShowDialog() == true && DataContext is CustomScanConfigViewModel viewModel)
        {
            viewModel.AddDroppedPaths(dialog.SelectedPaths);
        }
    }

    private void UpdateDropZoneVisual(bool isDragging)
    {
        if (DropZone == null) return;
        
        try
        {
            if (isDragging)
            {
                DropZone.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#3B82F6")!);
                DropZone.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EFF6FF")!);
                if (DropIcon != null)
                    DropIcon.Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#3B82F6")!);
                if (DropText != null)
                    DropText.Text = "松开鼠标添加文件夹";
                if (DropHint != null)
                    DropHint.Visibility = Visibility.Collapsed;
            }
            else
            {
                DropZone.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E5E7EB")!);
                DropZone.Background = (Brush)FindResource("HoverBackgroundBrush");
                if (DropIcon != null)
                    DropIcon.Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#9CA3AF")!);
                if (DropText != null)
                    DropText.Text = "拖动文件夹到此处添加（支持多选）";
                if (DropHint != null)
                    DropHint.Visibility = Visibility.Visible;
            }
        }
        catch
        {
            // 忽略视觉更新异常
        }
    }

    #endregion
}
