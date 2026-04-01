using System.Runtime.InteropServices;
using ZVec.Native;

namespace ZVec.Internal;

// ---------------------------------------------------------------------------
// Base class
// ---------------------------------------------------------------------------

/// <summary>Base SafeHandle for all zvec opaque pointer types.</summary>
internal abstract class ZVecHandle : SafeHandle
{
    protected ZVecHandle() : base(IntPtr.Zero, ownsHandle: true) { }

    protected ZVecHandle(IntPtr ptr) : base(IntPtr.Zero, ownsHandle: true)
    {
        SetHandle(ptr);
    }

    public override bool IsInvalid => handle == IntPtr.Zero;
}

// ---------------------------------------------------------------------------
// Concrete SafeHandle subclasses — one per opaque C struct pointer type
// ---------------------------------------------------------------------------

/// <summary>SafeHandle wrapping <c>ZVecCollection*</c>.</summary>
internal sealed class CollectionHandle : ZVecHandle
{
    internal CollectionHandle() { }
    internal CollectionHandle(IntPtr ptr) : base(ptr) { }
    protected override bool ReleaseHandle()
    {
        ZVecNative.zvec_collection_close(handle);
        return true;
    }
}

/// <summary>SafeHandle wrapping <c>ZVecDoc*</c>.</summary>
internal sealed class DocHandle : ZVecHandle
{
    internal DocHandle() { }
    internal DocHandle(IntPtr ptr) : base(ptr) { }
    protected override bool ReleaseHandle()
    {
        ZVecNative.zvec_doc_destroy(handle);
        return true;
    }
}

/// <summary>SafeHandle wrapping <c>ZVecFieldSchema*</c>.</summary>
internal sealed class FieldSchemaHandle : ZVecHandle
{
    internal FieldSchemaHandle() { }
    internal FieldSchemaHandle(IntPtr ptr) : base(ptr) { }
    protected override bool ReleaseHandle()
    {
        ZVecNative.zvec_field_schema_destroy(handle);
        return true;
    }
}

/// <summary>SafeHandle wrapping <c>ZVecCollectionSchema*</c>.</summary>
internal sealed class CollectionSchemaHandle : ZVecHandle
{
    internal CollectionSchemaHandle() { }
    internal CollectionSchemaHandle(IntPtr ptr) : base(ptr) { }
    protected override bool ReleaseHandle()
    {
        ZVecNative.zvec_collection_schema_destroy(handle);
        return true;
    }
}

/// <summary>SafeHandle wrapping <c>ZVecIndexParams*</c>.</summary>
internal sealed class IndexParamsHandle : ZVecHandle
{
    internal IndexParamsHandle() { }
    internal IndexParamsHandle(IntPtr ptr) : base(ptr) { }
    protected override bool ReleaseHandle()
    {
        ZVecNative.zvec_index_params_destroy(handle);
        return true;
    }
}

/// <summary>SafeHandle wrapping <c>ZVecHnswQueryParams*</c>.</summary>
internal sealed class HnswQueryParamsHandle : ZVecHandle
{
    internal HnswQueryParamsHandle() { }
    internal HnswQueryParamsHandle(IntPtr ptr) : base(ptr) { }
    protected override bool ReleaseHandle()
    {
        ZVecNative.zvec_query_params_hnsw_destroy(handle);
        return true;
    }
}

/// <summary>SafeHandle wrapping <c>ZVecIVFQueryParams*</c>.</summary>
internal sealed class IvfQueryParamsHandle : ZVecHandle
{
    internal IvfQueryParamsHandle() { }
    internal IvfQueryParamsHandle(IntPtr ptr) : base(ptr) { }
    protected override bool ReleaseHandle()
    {
        ZVecNative.zvec_query_params_ivf_destroy(handle);
        return true;
    }
}

/// <summary>SafeHandle wrapping <c>ZVecFlatQueryParams*</c>.</summary>
internal sealed class FlatQueryParamsHandle : ZVecHandle
{
    internal FlatQueryParamsHandle() { }
    internal FlatQueryParamsHandle(IntPtr ptr) : base(ptr) { }
    protected override bool ReleaseHandle()
    {
        ZVecNative.zvec_query_params_flat_destroy(handle);
        return true;
    }
}

/// <summary>SafeHandle wrapping <c>ZVecVectorQuery*</c>.</summary>
internal sealed class VectorQueryHandle : ZVecHandle
{
    internal VectorQueryHandle() { }
    internal VectorQueryHandle(IntPtr ptr) : base(ptr) { }
    protected override bool ReleaseHandle()
    {
        ZVecNative.zvec_vector_query_destroy(handle);
        return true;
    }
}

/// <summary>SafeHandle wrapping <c>ZVecGroupByVectorQuery*</c>.</summary>
internal sealed class GroupByVectorQueryHandle : ZVecHandle
{
    internal GroupByVectorQueryHandle() { }
    internal GroupByVectorQueryHandle(IntPtr ptr) : base(ptr) { }
    protected override bool ReleaseHandle()
    {
        ZVecNative.zvec_group_by_vector_query_destroy(handle);
        return true;
    }
}

/// <summary>SafeHandle wrapping <c>ZVecCollectionOptions*</c>.</summary>
internal sealed class CollectionOptionsHandle : ZVecHandle
{
    internal CollectionOptionsHandle() { }
    internal CollectionOptionsHandle(IntPtr ptr) : base(ptr) { }
    protected override bool ReleaseHandle()
    {
        ZVecNative.zvec_collection_options_destroy(handle);
        return true;
    }
}

/// <summary>SafeHandle wrapping <c>ZVecCollectionStats*</c>.</summary>
internal sealed class CollectionStatsHandle : ZVecHandle
{
    internal CollectionStatsHandle() { }
    internal CollectionStatsHandle(IntPtr ptr) : base(ptr) { }
    protected override bool ReleaseHandle()
    {
        ZVecNative.zvec_collection_stats_destroy(handle);
        return true;
    }
}

/// <summary>SafeHandle wrapping <c>ZVecConfigData*</c>.</summary>
internal sealed class ConfigDataHandle : ZVecHandle
{
    internal ConfigDataHandle() { }
    internal ConfigDataHandle(IntPtr ptr) : base(ptr) { }
    protected override bool ReleaseHandle()
    {
        ZVecNative.zvec_config_data_destroy(handle);
        return true;
    }
}

/// <summary>SafeHandle wrapping <c>ZVecLogConfig*</c>.</summary>
internal sealed class LogConfigHandle : ZVecHandle
{
    internal LogConfigHandle() { }
    internal LogConfigHandle(IntPtr ptr) : base(ptr) { }
    protected override bool ReleaseHandle()
    {
        ZVecNative.zvec_config_log_destroy(handle);
        return true;
    }
}
