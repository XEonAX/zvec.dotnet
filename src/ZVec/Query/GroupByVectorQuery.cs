using ZVec.Internal;
using ZVec.Native;

namespace ZVec;

/// <summary>
/// Query parameters for a group-by KNN/ANN vector search.
/// Results are grouped by a scalar field value, returning <see cref="GroupCount"/>
/// groups each containing at most <see cref="GroupTopK"/> documents.
/// </summary>
/// <remarks>
/// Configure this object then pass it to <c>Collection.GroupByQuery</c>.
/// </remarks>
public sealed class GroupByVectorQuery : IDisposable
{
    internal readonly GroupByVectorQueryHandle Handle;
    private bool _disposed;

    public GroupByVectorQuery()
    {
        IntPtr raw = ZVecNative.zvec_group_by_vector_query_create();
        if (raw == IntPtr.Zero)
            throw new ZVecException(ZVecErrorCode.OutOfMemory, "Failed to allocate GroupByVectorQuery.");
        Handle = new GroupByVectorQueryHandle(raw);
    }

    // -------------------------------------------------------------------------
    // Basic parameters
    // -------------------------------------------------------------------------

    /// <summary>Name of the vector field to search.</summary>
    public string FieldName
    {
        get => MarshalHelper.PtrToStringUtf8(ZVecNative.zvec_group_by_vector_query_get_field_name(Handle.DangerousGetHandle())) ?? string.Empty;
        set
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(value);
            MarshalHelper.ThrowIfError(ZVecNative.zvec_group_by_vector_query_set_field_name(Handle.DangerousGetHandle(), value));
        }
    }

    /// <summary>Name of the scalar field to group results by.</summary>
    public string GroupByFieldName
    {
        get => MarshalHelper.PtrToStringUtf8(ZVecNative.zvec_group_by_vector_query_get_group_by_field_name(Handle.DangerousGetHandle())) ?? string.Empty;
        set
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(value);
            MarshalHelper.ThrowIfError(ZVecNative.zvec_group_by_vector_query_set_group_by_field_name(Handle.DangerousGetHandle(), value));
        }
    }

    /// <summary>Number of distinct groups to return.</summary>
    public uint GroupCount
    {
        get => ZVecNative.zvec_group_by_vector_query_get_group_count(Handle.DangerousGetHandle());
        set => MarshalHelper.ThrowIfError(ZVecNative.zvec_group_by_vector_query_set_group_count(Handle.DangerousGetHandle(), value));
    }

    /// <summary>Maximum number of nearest-neighbour results per group.</summary>
    public uint GroupTopK
    {
        get => ZVecNative.zvec_group_by_vector_query_get_group_topk(Handle.DangerousGetHandle());
        set => MarshalHelper.ThrowIfError(ZVecNative.zvec_group_by_vector_query_set_group_topk(Handle.DangerousGetHandle(), value));
    }

    /// <summary>Optional SQL-like filter expression applied before the search.</summary>
    public string? Filter
    {
        get => MarshalHelper.PtrToStringUtf8(ZVecNative.zvec_group_by_vector_query_get_filter(Handle.DangerousGetHandle()));
        set
        {
            if (value is null) return;
            MarshalHelper.ThrowIfError(ZVecNative.zvec_group_by_vector_query_set_filter(Handle.DangerousGetHandle(), value));
        }
    }

    /// <summary>Whether to include the original vector values in result documents.</summary>
    public bool IncludeVector
    {
        set => MarshalHelper.ThrowIfError(ZVecNative.zvec_group_by_vector_query_set_include_vector(Handle.DangerousGetHandle(), value));
    }

    // -------------------------------------------------------------------------
    // Query vector
    // -------------------------------------------------------------------------

    /// <summary>Set the query vector. The data is copied into the native layer.</summary>
    public unsafe GroupByVectorQuery WithVector(ReadOnlySpan<float> vector)
    {
        fixed (float* p = vector)
        {
            MarshalHelper.ThrowIfError(ZVecNative.zvec_group_by_vector_query_set_query_vector(
                Handle.DangerousGetHandle(),
                (IntPtr)p,
                (nuint)(vector.Length * sizeof(float))));
        }
        return this;
    }

    // -------------------------------------------------------------------------
    // Output fields
    // -------------------------------------------------------------------------

    /// <summary>Restrict the returned fields to <paramref name="fieldNames"/>.</summary>
    public GroupByVectorQuery WithOutputFields(IReadOnlyList<string> fieldNames)
    {
        MarshalHelper.WithStringArray(fieldNames, (array, count) =>
        {
            MarshalHelper.ThrowIfError(ZVecNative.zvec_group_by_vector_query_set_output_fields(Handle.DangerousGetHandle(), array, count));
            return 0;
        });
        return this;
    }

    // -------------------------------------------------------------------------
    // Search-algorithm parameters (HNSW / IVF / Flat)
    // -------------------------------------------------------------------------

    /// <summary>
    /// Use HNSW search parameters. The query takes ownership — do not dispose
    /// <paramref name="hnswParams"/> after calling this.
    /// </summary>
    public GroupByVectorQuery WithHnswParams(HnswQueryParams hnswParams)
    {
        ArgumentNullException.ThrowIfNull(hnswParams);
        MarshalHelper.ThrowIfError(ZVecNative.zvec_group_by_vector_query_set_hnsw_params(
            Handle.DangerousGetHandle(), hnswParams.Handle.DangerousGetHandle()));
        hnswParams.Handle.SetHandleAsInvalid();
        return this;
    }

    /// <summary>Use IVF search parameters, transferring ownership.</summary>
    public GroupByVectorQuery WithIvfParams(IvfQueryParams ivfParams)
    {
        ArgumentNullException.ThrowIfNull(ivfParams);
        MarshalHelper.ThrowIfError(ZVecNative.zvec_group_by_vector_query_set_ivf_params(
            Handle.DangerousGetHandle(), ivfParams.Handle.DangerousGetHandle()));
        ivfParams.Handle.SetHandleAsInvalid();
        return this;
    }

    /// <summary>Use Flat search parameters, transferring ownership.</summary>
    public GroupByVectorQuery WithFlatParams(FlatQueryParams flatParams)
    {
        ArgumentNullException.ThrowIfNull(flatParams);
        MarshalHelper.ThrowIfError(ZVecNative.zvec_group_by_vector_query_set_flat_params(
            Handle.DangerousGetHandle(), flatParams.Handle.DangerousGetHandle()));
        flatParams.Handle.SetHandleAsInvalid();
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
