using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace CleanTools.UI.Views.Windows;

/// <summary>
/// 现代化对话框类型
/// </summary>
public enum ModernDialogType
{
    Information,
    Success,
    Warning,
    Error,
    Confirm
}

/// <summary>
/// 现代化对话框结果
/// </summary>
public enum ModernDialogResult
{
    None,
    OK,
    Yes,
    No,
    Cancel
}

/// <summary>
/// 现代化对话框
/// </summary>
public partial class ModernDialog : Window
{
    public ModernDialogResult Result { get; private set; } = ModernDialogResult.None;

    // 图标路径数据
    private const string InfoIcon = "M13,9H11V7H13M13,17H11V11H13M12,2A10,10 0 0,0 2,12A10,10 0 0,0 12,22A10,10 0 0,0 22,12A10,10 0 0,0 12,2Z";
    private const string SuccessIcon = "M12,2A10,10 0 0,1 22,12A10,10 0 0,1 12,22A10,10 0 0,1 2,12A10,10 0 0,1 12,2M12,4A8,8 0 0,0 4,12A8,8 0 0,0 12,20A8,8 0 0,0 20,12A8,8 0 0,0 12,4M11,16.5L6.5,12L7.91,10.59L11,13.67L16.59,8.09L18,9.5L11,16.5Z";
    private const string WarningIcon = "M13,14H11V10H13M13,18H11V16H13M1,21H23L12,2L1,21Z";
    private const string ErrorIcon = "M12,2C17.53,2 22,6.47 22,12C22,17.53 17.53,22 12,22C6.47,22 2,17.53 2,12C2,6.47 6.47,2 12,2M15.59,7L12,10.59L8.41,7L7,8.41L10.59,12L7,15.59L8.41,17L12,13.41L15.59,17L17,15.59L13.41,12L17,8.41L15.59,7Z";
    private const string ConfirmIcon = "M10,19H13V22H10V19M12,2C17.35,2.22 19.68,7.62 16.5,11.67C15.67,12.67 14.33,13.33 13.67,14.17C13,15 13,16 13,17H10C10,15.33 10,13.92 10.67,12.92C11.33,11.92 12.67,11.33 13.5,10.67C15.92,8.43 15.32,5.26 12,5A3,3 0 0,0 9,8H6A6,6 0 0,1 12,2Z";

    public ModernDialog()
    {
        InitializeComponent();
    }

    private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 1)
        {
            DragMove();
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Result = ModernDialogResult.None;
        Close();
    }

    /// <summary>
    /// 配置对话框
    /// </summary>
    public void Configure(string title, string message, ModernDialogType type, string? subtitle = null)
    {
        TitleText.Text = title;
        MessageText.Text = message;
        SubtitleText.Text = subtitle ?? GetDefaultSubtitle(type);
        
        // 设置图标和颜色
        var (iconData, bgColor) = GetIconAndColor(type);
        IconPath.Data = Geometry.Parse(iconData);
        IconBorder.Background = new SolidColorBrush(bgColor);
    }

    /// <summary>
    /// 添加确定按钮
    /// </summary>
    public void AddOkButton(string text = "确定")
    {
        ButtonsGrid.Children.Clear();
        ButtonsGrid.ColumnDefinitions.Clear();
        ButtonsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        
        var button = CreatePrimaryButton(text);
        button.Click += (s, e) => { Result = ModernDialogResult.OK; Close(); };
        ButtonsGrid.Children.Add(button);
    }

    /// <summary>
    /// 添加是/否按钮
    /// </summary>
    public void AddYesNoButtons(string yesText = "是", string noText = "否")
    {
        ButtonsGrid.Children.Clear();
        ButtonsGrid.ColumnDefinitions.Clear();
        ButtonsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        ButtonsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
        ButtonsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        
        var noButton = CreateSecondaryButton(noText);
        noButton.Click += (s, e) => { Result = ModernDialogResult.No; Close(); };
        Grid.SetColumn(noButton, 0);
        ButtonsGrid.Children.Add(noButton);
        
        var yesButton = CreatePrimaryButton(yesText);
        yesButton.Click += (s, e) => { Result = ModernDialogResult.Yes; Close(); };
        Grid.SetColumn(yesButton, 2);
        ButtonsGrid.Children.Add(yesButton);
    }

    private Button CreatePrimaryButton(string text)
    {
        var button = new Button
        {
            Content = text,
            Padding = new Thickness(0, 12, 0, 12),
            Cursor = Cursors.Hand,
            FontSize = 13
        };
        
        var style = new Style(typeof(Button));
        style.Setters.Add(new Setter(BorderThicknessProperty, new Thickness(0)));
        
        var template = new ControlTemplate(typeof(Button));
        var borderFactory = new FrameworkElementFactory(typeof(Border));
        borderFactory.Name = "PrimaryBorder";
        borderFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(10));
        borderFactory.SetValue(Border.PaddingProperty, new TemplateBindingExtension(PaddingProperty));
        
        // 渐变背景
        var gradientBrush = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 0)
        };
        gradientBrush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#8B5CF6"), 0));
        gradientBrush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#6366F1"), 1));
        borderFactory.SetValue(Border.BackgroundProperty, gradientBrush);
        
        var contentPresenter = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter.SetValue(HorizontalAlignmentProperty, HorizontalAlignment.Center);
        contentPresenter.SetValue(VerticalAlignmentProperty, VerticalAlignment.Center);
        contentPresenter.SetValue(System.Windows.Documents.TextElement.ForegroundProperty, Brushes.White);
        borderFactory.AppendChild(contentPresenter);
        
        template.VisualTree = borderFactory;
        
        // 悬停触发器
        var hoverTrigger = new Trigger { Property = IsMouseOverProperty, Value = true };
        var hoverGradient = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 0)
        };
        hoverGradient.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#7C3AED"), 0));
        hoverGradient.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#4F46E5"), 1));
        hoverTrigger.Setters.Add(new Setter(Border.BackgroundProperty, hoverGradient, "PrimaryBorder"));
        template.Triggers.Add(hoverTrigger);
        
        style.Setters.Add(new Setter(TemplateProperty, template));
        button.Style = style;
        
        return button;
    }

    private Button CreateSecondaryButton(string text)
    {
        var button = new Button
        {
            Content = text,
            Padding = new Thickness(0, 12, 0, 12),
            Cursor = Cursors.Hand,
            FontSize = 13
        };
        
        var style = new Style(typeof(Button));
        style.Setters.Add(new Setter(BackgroundProperty, FindResource("CardBackgroundBrush")));
        style.Setters.Add(new Setter(ForegroundProperty, FindResource("PrimaryTextBrush")));
        style.Setters.Add(new Setter(BorderThicknessProperty, new Thickness(1)));
        style.Setters.Add(new Setter(BorderBrushProperty, FindResource("BorderBrush")));
        
        var template = new ControlTemplate(typeof(Button));
        var borderFactory = new FrameworkElementFactory(typeof(Border));
        borderFactory.Name = "SecondaryBorder";
        borderFactory.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(BackgroundProperty));
        borderFactory.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(BorderBrushProperty));
        borderFactory.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(BorderThicknessProperty));
        borderFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(10));
        borderFactory.SetValue(Border.PaddingProperty, new TemplateBindingExtension(PaddingProperty));
        
        var contentPresenter = new FrameworkElementFactory(typeof(ContentPresenter));
        contentPresenter.SetValue(HorizontalAlignmentProperty, HorizontalAlignment.Center);
        contentPresenter.SetValue(VerticalAlignmentProperty, VerticalAlignment.Center);
        borderFactory.AppendChild(contentPresenter);
        
        template.VisualTree = borderFactory;
        
        // 悬停触发器
        var hoverTrigger = new Trigger { Property = IsMouseOverProperty, Value = true };
        hoverTrigger.Setters.Add(new Setter(Border.BackgroundProperty, FindResource("HoverBackgroundBrush"), "SecondaryBorder"));
        template.Triggers.Add(hoverTrigger);
        
        style.Setters.Add(new Setter(TemplateProperty, template));
        button.Style = style;
        
        return button;
    }

    private static string GetDefaultSubtitle(ModernDialogType type) => type switch
    {
        ModernDialogType.Information => "提示信息",
        ModernDialogType.Success => "操作成功",
        ModernDialogType.Warning => "警告提示",
        ModernDialogType.Error => "错误信息",
        ModernDialogType.Confirm => "确认操作",
        _ => ""
    };

    private static (string iconData, Color bgColor) GetIconAndColor(ModernDialogType type) => type switch
    {
        ModernDialogType.Information => (InfoIcon, (Color)ColorConverter.ConvertFromString("#3B82F6")),
        ModernDialogType.Success => (SuccessIcon, (Color)ColorConverter.ConvertFromString("#10B981")),
        ModernDialogType.Warning => (WarningIcon, (Color)ColorConverter.ConvertFromString("#F59E0B")),
        ModernDialogType.Error => (ErrorIcon, (Color)ColorConverter.ConvertFromString("#EF4444")),
        ModernDialogType.Confirm => (ConfirmIcon, (Color)ColorConverter.ConvertFromString("#8B5CF6")),
        _ => (InfoIcon, (Color)ColorConverter.ConvertFromString("#3B82F6"))
    };

    /// <summary>
    /// 获取安全的 Owner 窗口（避免设置为自身）
    /// </summary>
    private static Window? GetSafeOwner(Window dialog, Window? owner)
    {
        var targetOwner = owner ?? Application.Current.MainWindow;
        // 避免设置为自身或为 null
        if (targetOwner == null || targetOwner == dialog || targetOwner is ModernDialog)
        {
            return null;
        }
        return targetOwner;
    }

    /// <summary>
    /// 显示消息对话框
    /// </summary>
    public static ModernDialogResult ShowMessage(string title, string message, Window? owner = null)
    {
        var dialog = new ModernDialog();
        dialog.Owner = GetSafeOwner(dialog, owner);
        dialog.WindowStartupLocation = dialog.Owner == null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner;
        dialog.Configure(title, message, ModernDialogType.Information);
        dialog.AddOkButton();
        dialog.ShowDialog();
        return dialog.Result;
    }

    /// <summary>
    /// 显示成功对话框
    /// </summary>
    public static ModernDialogResult ShowSuccess(string title, string message, Window? owner = null)
    {
        var dialog = new ModernDialog();
        dialog.Owner = GetSafeOwner(dialog, owner);
        dialog.WindowStartupLocation = dialog.Owner == null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner;
        dialog.Configure(title, message, ModernDialogType.Success);
        dialog.AddOkButton();
        dialog.ShowDialog();
        return dialog.Result;
    }

    /// <summary>
    /// 显示警告对话框
    /// </summary>
    public static ModernDialogResult ShowWarning(string title, string message, Window? owner = null)
    {
        var dialog = new ModernDialog();
        dialog.Owner = GetSafeOwner(dialog, owner);
        dialog.WindowStartupLocation = dialog.Owner == null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner;
        dialog.Configure(title, message, ModernDialogType.Warning);
        dialog.AddOkButton();
        dialog.ShowDialog();
        return dialog.Result;
    }

    /// <summary>
    /// 显示错误对话框
    /// </summary>
    public static ModernDialogResult ShowError(string title, string message, Window? owner = null)
    {
        var dialog = new ModernDialog();
        dialog.Owner = GetSafeOwner(dialog, owner);
        dialog.WindowStartupLocation = dialog.Owner == null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner;
        dialog.Configure(title, message, ModernDialogType.Error);
        dialog.AddOkButton();
        dialog.ShowDialog();
        return dialog.Result;
    }

    /// <summary>
    /// 显示确认对话框
    /// </summary>
    public static ModernDialogResult ShowConfirm(string title, string message, Window? owner = null)
    {
        var dialog = new ModernDialog();
        dialog.Owner = GetSafeOwner(dialog, owner);
        dialog.WindowStartupLocation = dialog.Owner == null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner;
        dialog.Configure(title, message, ModernDialogType.Confirm);
        dialog.AddYesNoButtons();
        dialog.ShowDialog();
        return dialog.Result;
    }
}
