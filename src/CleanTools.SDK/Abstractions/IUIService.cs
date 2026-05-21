namespace CleanTools.SDK.Abstractions;

/// <summary>
/// UI 交互服务接口
/// </summary>
public interface IUIService
{
    /// <summary>
    /// 显示通知
    /// </summary>
    /// <param name="title">标题</param>
    /// <param name="message">消息</param>
    /// <param name="type">通知类型</param>
    void ShowNotification(string title, string message, NotificationType type = NotificationType.Info);

    /// <summary>
    /// 显示确认对话框
    /// </summary>
    /// <param name="title">标题</param>
    /// <param name="message">消息</param>
    /// <returns>用户是否确认</returns>
    Task<bool> ShowConfirmDialogAsync(string title, string message);

    /// <summary>
    /// 显示消息对话框
    /// </summary>
    /// <param name="title">标题</param>
    /// <param name="message">消息</param>
    /// <param name="type">消息类型</param>
    Task ShowMessageDialogAsync(string title, string message, MessageType type = MessageType.Information);

    /// <summary>
    /// 在 UI 线程执行操作
    /// </summary>
    /// <param name="action">要执行的操作</param>
    Task InvokeOnUIThreadAsync(Action action);

    /// <summary>
    /// 在 UI 线程执行操作并返回结果
    /// </summary>
    /// <typeparam name="T">返回值类型</typeparam>
    /// <param name="func">要执行的函数</param>
    /// <returns>函数返回值</returns>
    Task<T> InvokeOnUIThreadAsync<T>(Func<T> func);
}

/// <summary>
/// 通知类型
/// </summary>
public enum NotificationType
{
    /// <summary>
    /// 信息
    /// </summary>
    Info,

    /// <summary>
    /// 成功
    /// </summary>
    Success,

    /// <summary>
    /// 警告
    /// </summary>
    Warning,

    /// <summary>
    /// 错误
    /// </summary>
    Error
}

/// <summary>
/// 消息类型
/// </summary>
public enum MessageType
{
    /// <summary>
    /// 信息
    /// </summary>
    Information,

    /// <summary>
    /// 警告
    /// </summary>
    Warning,

    /// <summary>
    /// 错误
    /// </summary>
    Error,

    /// <summary>
    /// 问题
    /// </summary>
    Question
}
