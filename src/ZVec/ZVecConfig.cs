using ZVec.Internal;
using ZVec.Native;

namespace ZVec;

/// <summary>
/// Global configuration applied once when calling <see cref="ZVecClient.Initialize"/>.
/// </summary>
public sealed class ZVecConfig : IDisposable
{
    internal readonly ConfigDataHandle Handle;
    private bool _disposed;

    public ZVecConfig()
    {
        IntPtr raw = ZVecNative.zvec_config_data_create();
        if (raw == IntPtr.Zero)
            throw new ZVecException(ZVecErrorCode.OutOfMemory, "Failed to allocate ZVecConfig.");
        Handle = new ConfigDataHandle(raw);
    }

    // -------------------------------------------------------------------------
    // Properties
    // -------------------------------------------------------------------------

    /// <summary>Global memory limit in bytes (0 = no limit).</summary>
    public ulong MemoryLimit
    {
        get => ZVecNative.zvec_config_data_get_memory_limit(Handle.DangerousGetHandle());
        set => MarshalHelper.ThrowIfError(ZVecNative.zvec_config_data_set_memory_limit(Handle.DangerousGetHandle(), value));
    }

    /// <summary>Number of threads used for query execution.</summary>
    public uint QueryThreadCount
    {
        get => ZVecNative.zvec_config_data_get_query_thread_count(Handle.DangerousGetHandle());
        set => MarshalHelper.ThrowIfError(ZVecNative.zvec_config_data_set_query_thread_count(Handle.DangerousGetHandle(), value));
    }

    /// <summary>Number of threads used for async index building.</summary>
    public uint OptimizeThreadCount
    {
        get => ZVecNative.zvec_config_data_get_optimize_thread_count(Handle.DangerousGetHandle());
        set => MarshalHelper.ThrowIfError(ZVecNative.zvec_config_data_set_optimize_thread_count(Handle.DangerousGetHandle(), value));
    }

    /// <summary>
    /// Threshold ratio controlling when a forward-scan is used instead of an inverted-index lookup.
    /// </summary>
    public float InvertToForwardScanRatio
    {
        get => ZVecNative.zvec_config_data_get_invert_to_forward_scan_ratio(Handle.DangerousGetHandle());
        set => MarshalHelper.ThrowIfError(ZVecNative.zvec_config_data_set_invert_to_forward_scan_ratio(Handle.DangerousGetHandle(), value));
    }

    /// <summary>Ratio parameter controlling brute-force optimisation for filtered key lookups.</summary>
    public float BruteForceByKeysRatio
    {
        get => ZVecNative.zvec_config_data_get_brute_force_by_keys_ratio(Handle.DangerousGetHandle());
        set => MarshalHelper.ThrowIfError(ZVecNative.zvec_config_data_set_brute_force_by_keys_ratio(Handle.DangerousGetHandle(), value));
    }

    // -------------------------------------------------------------------------
    // Logging
    // -------------------------------------------------------------------------

    /// <summary>Configure console logging at <paramref name="level"/>.</summary>
    public ZVecConfig UseConsoleLogging(LogLevel level = LogLevel.Info)
    {
        IntPtr logRaw = ZVecNative.zvec_config_log_create_console((ZVecLogLevel)level);
        if (logRaw == IntPtr.Zero)
            throw new ZVecException(ZVecErrorCode.OutOfMemory, "Failed to allocate console log config.");
        MarshalHelper.ThrowIfError(ZVecNative.zvec_config_data_set_log_config(Handle.DangerousGetHandle(), logRaw));
        // Ownership of logRaw is transferred to the config on set_log_config — do not free it here.
        return this;
    }

    /// <summary>Configure file-based logging.</summary>
    public ZVecConfig UseFileLogging(
        string directory,
        string basename = "zvec",
        LogLevel level = LogLevel.Info,
        uint fileSizeMb = 100,
        uint overdueDays = 7)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        IntPtr logRaw = ZVecNative.zvec_config_log_create_file((ZVecLogLevel)level, directory, basename, fileSizeMb, overdueDays);
        if (logRaw == IntPtr.Zero)
            throw new ZVecException(ZVecErrorCode.OutOfMemory, "Failed to allocate file log config.");
        MarshalHelper.ThrowIfError(ZVecNative.zvec_config_data_set_log_config(Handle.DangerousGetHandle(), logRaw));
        // Ownership of logRaw is transferred to the config on set_log_config — do not free it here.
        return this;
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            Handle.Dispose();
            _disposed = true;
        }
        GC.SuppressFinalize(this);
    }
}
