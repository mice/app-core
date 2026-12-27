using Sherlog;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using LogType = XLogger.LogType;

/// <summary>
/// 集中式日志管理类
/// 1. 支持全局日志级别设置
/// 2. 支持按模块启用/禁用日志
/// 3. 支持按模块设置日志级别
/// 4. 仅在日志级别启用时构建插值消息
/// 5. 使用条件编译指令控制日志输出，避免发布版本的性能损失
/// 6. 只适合主线程调用.
/// </summary>
public static class CLog
{
    // 全局日志级别
    private static LogType _globalLevel = LogType.Info;

    // 模块特定的日志级别（可选，用于更细粒度的控制）
    private static readonly Dictionary<string, LogType> _moduleLevels = new Dictionary<string, LogType>();
    private static Action<LogType, string, string> _output;

    /// <summary>安装接收日志级别、模块名和消息的回调。传入 null 停止输出。</summary>
    public static void Init(Action<LogType, string, string> output)
    {
        _output = output;
    }

    public static void SetGlobalLevel(LogType level)
    {
        _globalLevel = level;
    }

    public static void SetModuleLevel(string module, bool overrideLevel, LogType level = LogType.Info)
    {
        if (string.IsNullOrEmpty(module)) return;
        if (overrideLevel)
        {
            _moduleLevels[module] = level;
        }
        else
        {
            _moduleLevels.Remove(module);
        }
    }

    public static bool TryGetModuleLevel(string module,out LogType level)
    {
        if (!string.IsNullOrEmpty(module) && _moduleLevels.TryGetValue(module, out var moduleLevel))
        {
            level = moduleLevel;
            return true;
        }

        level = default;
        return false;
    }

    public static bool IsEnabled(string module, LogType logType)
    {
        if (string.IsNullOrEmpty(module)) return false;

        // 约束：如果存在模块级配置，则优先使用模块级别。
        if (_moduleLevels.TryGetValue(module, out var moduleLevel))
        {
            return logType >= moduleLevel;
        }

        // 否则回退到全局级别。
        return logType >= _globalLevel;
    }

    [Conditional("LOG_ENABLED")]
    public static void Log(string module, string message)
    {
        if (!IsEnabled(module, LogType.Info))
        {
            return;
        }

       WriteEntry(module, message, LogType.Info);
    }

    [Conditional("LOG_ENABLED")]
    public static void Log(string module, [InterpolatedStringHandlerArgument("module")] ref InfoInterpolatedStringHandler handler)
    {
        if (!handler.IsEnabled)
        {
            return;
        }

        WriteEntry(module, handler.GetFormattedText(), LogType.Info);
    }

    [Conditional("LOG_ENABLED")]
    public static void LogWarning(string module, string message)
    {
        if (!IsEnabled(module, LogType.Warning))
        {
            return;
        }

        WriteEntry(module, message, LogType.Warning);
    }

    [Conditional("LOG_ENABLED")]
    public static void LogWarning(string module, [InterpolatedStringHandlerArgument("module")] ref WarningInterpolatedStringHandler message)
    {
        if (!message.IsEnabled)
        {
            return;
        }

        WriteEntry(module, message.GetFormattedText(), LogType.Warning);
    }

    [Conditional("LOG_ENABLED")]
    public static void LogError(string module, string message)
    {
        if (!IsEnabled(module, LogType.Error))
        {
            return;
        }

        WriteEntry(module, message, LogType.Error);
    }

    [Conditional("LOG_ENABLED")]
    public static void LogError(string module, [InterpolatedStringHandlerArgument("module")] ref ErrorInterpolatedStringHandler message)
    {
        if (!message.IsEnabled)
        {
            return;
        }

        WriteEntry(module, message.GetFormattedText(), LogType.Error);
    }

    // LogFatal 没有 Conditional 特性，总是会被编译
    public static void LogFatal(string module, string message)
    {
        if (!IsEnabled(module, LogType.Fatal))
        {
            return;
        }
        
        WriteEntry(module, message, LogType.Fatal);
    }

    public static void LogFatal(string module, [InterpolatedStringHandlerArgument("module")] ref FatalInterpolatedStringHandler message)
    {
        if (!message.IsEnabled)
        {
            return;
        }

        WriteEntry(module, message.GetFormattedText(), LogType.Fatal);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void WriteEntry(string module, string message, LogType logType)
    {
        _output?.Invoke(logType, module, message);
    }
}
