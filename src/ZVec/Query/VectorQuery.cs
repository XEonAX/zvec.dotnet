using System.Runtime.InteropServices;
using ZVec.Internal;
using ZVec.Native;

namespace ZVec;

/// <summary>
/// Query parameters for a KNN/ANN vector search.
/// </summary>
public sealed class VectorQuery : IDisposable
{
    internal readonly VectorQueryHandle Handle;
    private bool _disposed;

    public VectorQuery()
    {
        IntPtr raw = ZVecNative.zvec_vector_query_create();
        if (raw == IntPtr.Zero)
            throw new ZVecException(ZVecErrorCode.OutOfMemory, "Failed to allocate VectorQuery.");
        Handle = new VectorQueryHandle(raw);
    }

    // -------------------------------------------------------------------------
    // Basic parameters
    // -------------------------------------------------------------------------

    /// <summary>Name of the vector field to search.</summary>
    public string FieldName
    {
        get => MarshalHelper.PtrToStringUtf8(ZVecNative.zvec_vector_query_get_field_name(Handle.DangerousGetHandle())) ?? string.Empty;
        set
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(value);
            MarshalHelper.ThrowIfError(ZVecNative.zvec_vector_query_set_field_name(Handle.DangerousGetHandle(), value));
        }
    }

    /// <summary>Maximum number of nearest neighbours to return.</summary>
    public int TopK
    {
        get => ZVecNative.zvec_vector_query_get_topk(Handle.DangerousGetHandle());
        set => MarshalHelper.ThrowIfError(ZVecNative.zvec_vector_query_set_topk(Handle.DangerousGetHandle(), value));
    }

    /// <summary>Optional SQL-like filter expression applied before ANN search.</summary>
    public string? Filter
    {
        get => MarshalHelper.PtrToStringUtf8(ZVecNative.zvec_vector_query_get_filter(Handle.DangerousGetHandle()));
        set
        {
            if (value is null) return;
            MarshalHelper.ThrowIfError(ZVecNative.zvec_vector_query_set_filter(Handle.DangerousGetHandle(), value));
        }
    }

    /// <summary>Whether to include the original vector values in result documents.</summary>
    public bool IncludeVector
    {
        get => ZVecNative.zvec_vector_query_get_include_vector(Handle.DangerousGetHandle());
        set => MarshalHelper.ThrowIfError(ZVecNative.zvec_vector_query_set_include_vector(Handle.DangerousGetHandle(), value));
    }

    /// <summary>Whether to include the internal doc ID in result documents.</summary>
    public bool IncludeDocId
    {
        get => ZVecNative.zvec_vector_query_get_include_doc_id(Handle.DangerousGetHandle());
        set => MarshalHelper.ThrowIfError(ZVecNative.zvec_vector_query_set_include_doc_id(Handle.DangerousGetHandle(), value));
    }

    // -------------------------------------------------------------------------
    // Query vector
    // -------------------------------------------------------------------------

    /// <summary>Set the query vector. The data is copied into the native layer.</summary>
    public unsafe VectorQuery WithVector(ReadOnlySpan<float> vector)
    {
        fixed (float* p = vector)
        {
            MarshalHelper.ThrowIfError(ZVecNative.zvec_vector_query_set_query_vector(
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
    public VectorQuery WithOutputFields(IReadOnlyList<string> fieldNames)
    {
        MarshalHelper.WithStringArray(fieldNames, (array, count) =>
        {
            MarshalHelper.ThrowIfError(ZVecNative.zvec_vector_query_set_output_fields(Handle.DangerousGetHandle(), array, count));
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
    public VectorQuery WithHnswParams(HnswQueryParams hnswParams)
    {
        ArgumentNullException.ThrowIfNull(hnswParams);
        MarshalHelper.ThrowIfError(ZVecNative.zvec_vector_query_set_hnsw_params(
            Handle.DangerousGetHandle(), hnswParams.Handle.DangerousGetHandle()));
        hnswParams.Handle.SetHandleAsInvalid();
        return this;
    }

    /// <summary>Use IVF search parameters, transferring ownership.</summary>
    public VectorQuery WithIvfParams(IvfQueryParams ivfParams)
    {
        ArgumentNullException.ThrowIfNull(ivfParams);
        MarshalHelper.ThrowIfError(ZVecNative.zvec_vector_query_set_ivf_params(
            Handle.DangerousGetHandle(), ivfParams.Handle.DangerousGetHandle()));
        ivfParams.Handle.SetHandleAsInvalid();
        return this;
    }

    /// <summary>Use Flat search parameters, transferring ownership.</summary>
    public VectorQuery WithFlatParams(FlatQueryParams flatParams)
    {
        ArgumentNullException.ThrowIfNull(flatParams);
        MarshalHelper.ThrowIfError(ZVecNative.zvec_vector_query_set_flat_params(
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

// ---------------------------------------------------------------------------
// Query parameter types
// ---------------------------------------------------------------------------

/// <summary>Run-time query parameters for an HNSW index.</summary>
public sealed class HnswQueryParams : IDisposable
{
    internal readonly HnswQueryParamsHandle Handle;
    private bool _disposed;

    public HnswQueryParams(int ef = 100, float radius = float.MaxValue, bool isLinear = false, bool useRefiner = false)
    {
        IntPtr raw = ZVecNative.zvec_query_params_hnsw_create(ef, radius, isLinear, useRefiner);
        if (raw == IntPtr.Zero)
            throw new ZVecException(ZVecErrorCode.OutOfMemory, "Failed to allocate HnswQueryParams.");
        Handle = new HnswQueryParamsHandle(raw);
    }

    public int Ef
    {
        get => ZVecNative.zvec_query_params_hnsw_get_ef(Handle.DangerousGetHandle());
        set => MarshalHelper.ThrowIfError(ZVecNative.zvec_query_params_hnsw_set_ef(Handle.DangerousGetHandle(), value));
    }

    public float Radius
    {
        get => ZVecNative.zvec_query_params_hnsw_get_radius(Handle.DangerousGetHandle());
        set => MarshalHelper.ThrowIfError(ZVecNative.zvec_query_params_hnsw_set_radius(Handle.DangerousGetHandle(), value));
    }

    public bool IsLinear
    {
        get => ZVecNative.zvec_query_params_hnsw_get_is_linear(Handle.DangerousGetHandle());
        set => MarshalHelper.ThrowIfError(ZVecNative.zvec_query_params_hnsw_set_is_linear(Handle.DangerousGetHandle(), value));
    }

    public bool UseRefiner
    {
        get => ZVecNative.zvec_query_params_hnsw_get_is_using_refiner(Handle.DangerousGetHandle());
        set => MarshalHelper.ThrowIfError(ZVecNative.zvec_query_params_hnsw_set_is_using_refiner(Handle.DangerousGetHandle(), value));
    }

    public void Dispose()
    {
        if (!_disposed) { Handle.Dispose(); _disposed = true; }
        GC.SuppressFinalize(this);
    }
}

/// <summary>Run-time query parameters for an IVF index.</summary>
public sealed class IvfQueryParams : IDisposable
{
    internal readonly IvfQueryParamsHandle Handle;
    private bool _disposed;

    public IvfQueryParams(int nprobe = 10, bool useRefiner = false, float scaleFactor = 1.0f)
    {
        IntPtr raw = ZVecNative.zvec_query_params_ivf_create(nprobe, useRefiner, scaleFactor);
        if (raw == IntPtr.Zero)
            throw new ZVecException(ZVecErrorCode.OutOfMemory, "Failed to allocate IvfQueryParams.");
        Handle = new IvfQueryParamsHandle(raw);
    }

    public int Nprobe
    {
        get => ZVecNative.zvec_query_params_ivf_get_nprobe(Handle.DangerousGetHandle());
        set => MarshalHelper.ThrowIfError(ZVecNative.zvec_query_params_ivf_set_nprobe(Handle.DangerousGetHandle(), value));
    }

    public float ScaleFactor
    {
        get => ZVecNative.zvec_query_params_ivf_get_scale_factor(Handle.DangerousGetHandle());
        set => MarshalHelper.ThrowIfError(ZVecNative.zvec_query_params_ivf_set_scale_factor(Handle.DangerousGetHandle(), value));
    }

    public void Dispose()
    {
        if (!_disposed) { Handle.Dispose(); _disposed = true; }
        GC.SuppressFinalize(this);
    }
}

/// <summary>Run-time query parameters for a Flat (brute-force) index.</summary>
public sealed class FlatQueryParams : IDisposable
{
    internal readonly FlatQueryParamsHandle Handle;
    private bool _disposed;

    public FlatQueryParams(bool useRefiner = false, float scaleFactor = 1.0f)
    {
        IntPtr raw = ZVecNative.zvec_query_params_flat_create(useRefiner, scaleFactor);
        if (raw == IntPtr.Zero)
            throw new ZVecException(ZVecErrorCode.OutOfMemory, "Failed to allocate FlatQueryParams.");
        Handle = new FlatQueryParamsHandle(raw);
    }

    public float ScaleFactor
    {
        get => ZVecNative.zvec_query_params_flat_get_scale_factor(Handle.DangerousGetHandle());
        set => MarshalHelper.ThrowIfError(ZVecNative.zvec_query_params_flat_set_scale_factor(Handle.DangerousGetHandle(), value));
    }

    public void Dispose()
    {
        if (!_disposed) { Handle.Dispose(); _disposed = true; }
        GC.SuppressFinalize(this);
    }
}
