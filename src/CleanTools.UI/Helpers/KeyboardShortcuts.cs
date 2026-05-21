using System.Windows;
using System.Windows.Input;

namespace CleanTools.UI.Helpers;

/// <summary>
/// 键盘快捷键管理器
/// </summary>
public static class KeyboardShortcuts
{
    /// <summary>
    /// 注册全局快捷键
    /// </summary>
    public static void RegisterGlobalShortcuts(Window window)
    {
        // Ctrl+S: 开始扫描
        window.InputBindings.Add(new KeyBinding(
            ApplicationCommands.Save,
            Key.S,
            ModifierKeys.Control));

        // Ctrl+C: 开始清理
        window.InputBindings.Add(new KeyBinding(
            ApplicationCommands.Delete,
            Key.C,
            ModifierKeys.Control));

        // Ctrl+A: 全选
        window.InputBindings.Add(new KeyBinding(
            ApplicationCommands.SelectAll,
            Key.A,
            ModifierKeys.Control));

        // F5: 刷新
        window.InputBindings.Add(new KeyBinding(
            NavigationCommands.Refresh,
            Key.F5,
            ModifierKeys.None));

        // Ctrl+Q: 退出
        window.InputBindings.Add(new KeyBinding(
            ApplicationCommands.Close,
            Key.Q,
            ModifierKeys.Control));

        // Ctrl+,: 打开设置
        window.InputBindings.Add(new KeyBinding(
            ApplicationCommands.Properties,
            Key.OemComma,
            ModifierKeys.Control));
    }

    /// <summary>
    /// 获取快捷键提示文本
    /// </summary>
    public static string GetShortcutHint(string action)
    {
        return action switch
        {
            "Scan" => "Ctrl+S",
            "Clean" => "Ctrl+C",
            "SelectAll" => "Ctrl+A",
            "Refresh" => "F5",
            "Exit" => "Ctrl+Q",
            "Settings" => "Ctrl+,",
            _ => string.Empty
        };
    }
}
