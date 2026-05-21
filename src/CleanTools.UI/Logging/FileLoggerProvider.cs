using Microsoft.Extensions.Logging;
using System;
using System.IO;

namespace CleanTools.UI.Logging;

/// <summary>
/// 文件日志提供程序
/// </summary>
public class FileLoggerProvider : ILoggerProvider
{
    private readonly string _filePath;

    public FileLoggerProvider(string filePath)
    {
        _filePath = filePath;
    }

    public ILogger CreateLogger(string categoryName)
    {
        return new FileLogger(_filePath, categoryName);
    }

    public void Dispose()
    {
    }
}

/// <summary>
/// 文件日志记录器
/// </summary>
internal class FileLogger : ILogger
{
    private readonly string _filePath;
    private readonly string _categoryName;
    private readonly object _lockObject = new object();

    public FileLogger(string filePath, string categoryName)
    {
        _filePath = filePath;
        _categoryName = categoryName;
    }

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull
    {
        return null;
    }

    public bool IsEnabled(LogLevel logLevel)
    {
        return logLevel >= LogLevel.Information;
    }

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        if (!IsEnabled(logLevel))
        {
            return;
        }

        var message = formatter(state, exception);
        if (string.IsNullOrEmpty(message))
        {
            return;
        }

        var timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
        var logEntry = $"[{timestamp}] [{logLevel}] {message}";

        if (exception != null)
        {
            logEntry += $"\n{exception}";
        }

        try
        {
            lock (_lockObject)
            {
                File.AppendAllText(_filePath, logEntry + "\n");
            }
        }
        catch
        {
            // 忽略日志写入错误
        }
    }
}
