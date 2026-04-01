using ZVec.Internal;
using ZVec.Native;

namespace ZVec;

/// <summary>Snapshot of collection statistics.</summary>
public sealed class CollectionStats : IDisposable
{
    private readonly CollectionStatsHandle _handle;
    private bool _disposed;

    internal CollectionStats(CollectionStatsHandle handle) => _handle = handle;

    /// <summary>Total number of documents stored in the collection.</summary>
    public ulong DocCount => ZVecNative.zvec_collection_stats_get_doc_count(_handle.DangerousGetHandle());

    /// <summary>Number of vector indices built on this collection.</summary>
    public nuint IndexCount => ZVecNative.zvec_collection_stats_get_index_count(_handle.DangerousGetHandle());

    /// <summary>Returns the name of the index at the given position.</summary>
    public string GetIndexName(nuint index)
        => MarshalHelper.PtrToStringUtf8(ZVecNative.zvec_collection_stats_get_index_name(_handle.DangerousGetHandle(), index)) ?? string.Empty;

    /// <summary>
    /// Returns the build-completeness ratio (0.0–1.0) of the index at the given position.
    /// 1.0 means the index is fully built.
    /// </summary>
    public float GetIndexCompleteness(nuint index)
        => ZVecNative.zvec_collection_stats_get_index_completeness(_handle.DangerousGetHandle(), index);

    public void Dispose()
    {
        if (!_disposed)
        {
            _handle.Dispose();
            _disposed = true;
        }
        GC.SuppressFinalize(this);
    }
}
