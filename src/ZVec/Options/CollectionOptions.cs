using ZVec.Internal;
using ZVec.Native;

namespace ZVec;

/// <summary>Options controlling how a collection is opened and stored.</summary>
public sealed class CollectionOptions : IDisposable
{
    internal readonly CollectionOptionsHandle Handle;
    private bool _disposed;

    public CollectionOptions()
    {
        IntPtr raw = ZVecNative.zvec_collection_options_create();
        if (raw == IntPtr.Zero)
            throw new ZVecException(ZVecErrorCode.OutOfMemory, "Failed to allocate CollectionOptions.");
        Handle = new CollectionOptionsHandle(raw);
    }

    /// <summary>Whether memory-mapped I/O is used for segments.</summary>
    public bool EnableMmap
    {
        get => ZVecNative.zvec_collection_options_get_enable_mmap(Handle.DangerousGetHandle());
        set => MarshalHelper.ThrowIfError(ZVecNative.zvec_collection_options_set_enable_mmap(Handle.DangerousGetHandle(), value));
    }

    /// <summary>Maximum write-buffer size in bytes before a flush is triggered.</summary>
    public nuint MaxBufferSize
    {
        get => ZVecNative.zvec_collection_options_get_max_buffer_size(Handle.DangerousGetHandle());
        set => MarshalHelper.ThrowIfError(ZVecNative.zvec_collection_options_set_max_buffer_size(Handle.DangerousGetHandle(), value));
    }

    /// <summary>Open the collection in read-only mode.</summary>
    public bool ReadOnly
    {
        get => ZVecNative.zvec_collection_options_get_read_only(Handle.DangerousGetHandle());
        set => MarshalHelper.ThrowIfError(ZVecNative.zvec_collection_options_set_read_only(Handle.DangerousGetHandle(), value));
    }

    /// <summary>Maximum number of documents per segment (0 = library default).</summary>
    public ulong MaxDocCountPerSegment
    {
        get => ZVecNative.zvec_collection_options_get_max_doc_count_per_segment(Handle.DangerousGetHandle());
        set => MarshalHelper.ThrowIfError(ZVecNative.zvec_collection_options_set_max_doc_count_per_segment(Handle.DangerousGetHandle(), value));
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
