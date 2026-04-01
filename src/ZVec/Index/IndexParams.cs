using ZVec.Internal;
using ZVec.Native;

namespace ZVec;

// ---------------------------------------------------------------------------
// Base
// ---------------------------------------------------------------------------

/// <summary>Base class for all index parameter types.</summary>
public abstract class IndexParams : IDisposable
{
    internal readonly IndexParamsHandle Handle;
    private bool _disposed;

    internal IndexParams(IndexParamsHandle handle) => Handle = handle;

    /// <summary>The distance metric used during indexing and search.</summary>
    public MetricType MetricType
    {
        get => (MetricType)ZVecNative.zvec_index_params_get_metric_type(Handle.DangerousGetHandle());
        set => MarshalHelper.ThrowIfError(ZVecNative.zvec_index_params_set_metric_type(Handle.DangerousGetHandle(), (uint)value));
    }

    /// <summary>Quantisation scheme applied to stored vectors.</summary>
    public QuantizeType QuantizeType
    {
        get => (QuantizeType)ZVecNative.zvec_index_params_get_quantize_type(Handle.DangerousGetHandle());
        set => MarshalHelper.ThrowIfError(ZVecNative.zvec_index_params_set_quantize_type(Handle.DangerousGetHandle(), (uint)value));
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
// HNSW
// ---------------------------------------------------------------------------

/// <summary>Index parameters for an HNSW index.</summary>
public sealed class HnswIndexParams : IndexParams
{
    public HnswIndexParams(MetricType metric = MetricType.L2, QuantizeType quantize = QuantizeType.None, int m = 16, int efConstruction = 200)
        : base(CreateHandle((uint)IndexType.Hnsw))
    {
        MetricType = metric;
        QuantizeType = quantize;
        SetHnswParams(m, efConstruction);
    }

    private static IndexParamsHandle CreateHandle(uint type)
    {
        IntPtr raw = ZVecNative.zvec_index_params_create(type);
        if (raw == IntPtr.Zero)
            throw new ZVecException(ZVecErrorCode.OutOfMemory, "Failed to allocate HnswIndexParams.");
        return new IndexParamsHandle(raw);
    }

    public int M
    {
        get => ZVecNative.zvec_index_params_get_hnsw_m(Handle.DangerousGetHandle());
    }

    public int EfConstruction
    {
        get => ZVecNative.zvec_index_params_get_hnsw_ef_construction(Handle.DangerousGetHandle());
    }

    public void SetHnswParams(int m, int efConstruction) =>
        MarshalHelper.ThrowIfError(ZVecNative.zvec_index_params_set_hnsw_params(Handle.DangerousGetHandle(), m, efConstruction));
}

// ---------------------------------------------------------------------------
// IVF
// ---------------------------------------------------------------------------

/// <summary>Index parameters for an IVF index.</summary>
public sealed class IvfIndexParams : IndexParams
{
    public IvfIndexParams(MetricType metric = MetricType.L2, QuantizeType quantize = QuantizeType.None, int nList = 128, int nIters = 20, bool useSoar = false)
        : base(CreateHandle((uint)IndexType.Ivf))
    {
        MetricType = metric;
        QuantizeType = quantize;
        SetIvfParams(nList, nIters, useSoar);
    }

    private static IndexParamsHandle CreateHandle(uint type)
    {
        IntPtr raw = ZVecNative.zvec_index_params_create(type);
        if (raw == IntPtr.Zero)
            throw new ZVecException(ZVecErrorCode.OutOfMemory, "Failed to allocate IvfIndexParams.");
        return new IndexParamsHandle(raw);
    }

    public void SetIvfParams(int nList, int nIters, bool useSoar) =>
        MarshalHelper.ThrowIfError(ZVecNative.zvec_index_params_set_ivf_params(Handle.DangerousGetHandle(), nList, nIters, useSoar));

    public (int NList, int NIters, bool UseSoar) GetIvfParams()
    {
        MarshalHelper.ThrowIfError(ZVecNative.zvec_index_params_get_ivf_params(Handle.DangerousGetHandle(), out int n, out int i, out bool s));
        return (n, i, s);
    }
}

// ---------------------------------------------------------------------------
// Flat
// ---------------------------------------------------------------------------

/// <summary>Index parameters for a Flat (brute-force) index.</summary>
public sealed class FlatIndexParams : IndexParams
{
    public FlatIndexParams(MetricType metric = MetricType.L2, QuantizeType quantize = QuantizeType.None)
        : base(CreateHandle((uint)IndexType.Flat))
    {
        MetricType = metric;
        QuantizeType = quantize;
    }

    private static IndexParamsHandle CreateHandle(uint type)
    {
        IntPtr raw = ZVecNative.zvec_index_params_create(type);
        if (raw == IntPtr.Zero)
            throw new ZVecException(ZVecErrorCode.OutOfMemory, "Failed to allocate FlatIndexParams.");
        return new IndexParamsHandle(raw);
    }
}

// ---------------------------------------------------------------------------
// Invert (inverted index for scalar fields)
// ---------------------------------------------------------------------------

/// <summary>Index parameters for an inverted (scalar) index.</summary>
public sealed class InvertIndexParams : IndexParams
{
    public InvertIndexParams(bool enableRangeOpt = true, bool enableWildcard = false)
        : base(CreateHandle((uint)IndexType.Invert))
    {
        SetInvertParams(enableRangeOpt, enableWildcard);
    }

    private static IndexParamsHandle CreateHandle(uint type)
    {
        IntPtr raw = ZVecNative.zvec_index_params_create(type);
        if (raw == IntPtr.Zero)
            throw new ZVecException(ZVecErrorCode.OutOfMemory, "Failed to allocate InvertIndexParams.");
        return new IndexParamsHandle(raw);
    }

    public void SetInvertParams(bool enableRangeOpt, bool enableWildcard) =>
        MarshalHelper.ThrowIfError(ZVecNative.zvec_index_params_set_invert_params(Handle.DangerousGetHandle(), enableRangeOpt, enableWildcard));
}
