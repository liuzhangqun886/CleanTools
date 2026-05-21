using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;

namespace CleanTools.UI.Views.Windows;

public partial class InstallPluginDialog : Window
{
    private bool _isOnlineMode = true;
    private string? _selectedFilePath;

    public string? PluginUrl => _isOnlineMode ? UrlTextBox.Text : null;
    public string? PluginFilePath => !_isOnlineMode ? _selectedFilePath : null;
    public bool IsOnlineInstall => _isOnlineMode;

    public InstallPluginDialog()
    {
        InitializeComponent();
        Loaded += (s, e) => UpdateInstallMode();
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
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

    private void InstallButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isOnlineMode)
        {
            if (string.IsNullOrWhiteSpace(UrlTextBox.Text))
            {
                MessageBox.Show("请输入插件下载链接", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            DialogResult = true;
            Close();
        }
        else
        {
            // 本地模式：如果还没选择文件，打开文件选择器
            if (string.IsNullOrEmpty(_selectedFilePath))
            {
                BrowseFile();
            }
            else
            {
                DialogResult = true;
                Close();
            }
        }
    }

    private void OnlineOption_Click(object sender, MouseButtonEventArgs e)
    {
        _isOnlineMode = true;
        UpdateInstallMode();
    }

    private void LocalOption_Click(object sender, MouseButtonEventArgs e)
    {
        _isOnlineMode = false;
        UpdateInstallMode();
    }

    private void ClearFile_Click(object sender, RoutedEventArgs e)
    {
        _selectedFilePath = null;
        SelectedFilePanel.Visibility = Visibility.Collapsed;
        UpdateInstallButtonText();
    }

    private void BrowseFile()
    {
        var dialog = new OpenFileDialog
        {
            Title = "选择插件文件",
            Filter = "插件文件 (*.zip)|*.zip|所有文件 (*.*)|*.*",
            DefaultExt = ".zip"
        };

        if (dialog.ShowDialog() == true)
        {
            _selectedFilePath = dialog.FileName;
            SelectedFileName.Text = System.IO.Path.GetFileName(_selectedFilePath);
            SelectedFilePanel.Visibility = Visibility.Visible;
            UpdateInstallButtonText();
        }
    }

    private void UpdateInstallMode()
    {
        // 更新选项卡样式
        var purpleBrush = (Brush)FindResource("ThirdPartyPurpleCardBrush");
        var borderBrush = (Brush)FindResource("BorderBrush");
        var primaryBgBrush = (Brush)FindResource("PrimaryBackgroundBrush");
        var hoverBgBrush = (Brush)FindResource("HoverBackgroundBrush");
        var secondaryTextBrush = (Brush)FindResource("SecondaryTextBrush");

        if (_isOnlineMode)
        {
            // 在线模式选中
            OnlineOption.BorderBrush = purpleBrush;
            LocalOption.BorderBrush = borderBrush;
            LocalOption.Background = primaryBgBrush;

            // 更新本地选项的图标背景
            var localIconBorder = FindVisualChild<System.Windows.Controls.Border>(LocalOption, "IconBorder");
            
            OnlineForm.Visibility = Visibility.Visible;
            LocalForm.Visibility = Visibility.Collapsed;
        }
        else
        {
            // 本地模式选中
            LocalOption.BorderBrush = purpleBrush;
            OnlineOption.BorderBrush = borderBrush;
            OnlineOption.Background = primaryBgBrush;

            OnlineForm.Visibility = Visibility.Collapsed;
            LocalForm.Visibility = Visibility.Visible;
        }

        UpdateInstallButtonText();
    }

    private void UpdateInstallButtonText()
    {
        if (_isOnlineMode)
        {
            InstallButtonText.Text = "开始安装";
        }
        else
        {
            InstallButtonText.Text = string.IsNullOrEmpty(_selectedFilePath) ? "浏览文件" : "开始安装";
        }
    }

    private T? FindVisualChild<T>(DependencyObject parent, string name) where T : FrameworkElement
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T element && element.Name == name)
                return element;
            
            var result = FindVisualChild<T>(child, name);
            if (result != null)
                return result;
        }
        return null;
    }

}
