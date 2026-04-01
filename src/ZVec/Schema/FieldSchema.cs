using System.Runtime.InteropServices;
using ZVec.Internal;
using ZVec.Native;

namespace ZVec;

/// <summary>Schema definition for a single field in a collection.</summary>
public sealed class FieldSchema : IDisposable
{
    internal readonly FieldSchemaHandle Handle;
    private bool _disposed;

    private FieldSchema(FieldSchemaHandle handle) => Handle = handle;

    // -------------------------------------------------------------------------
    // Factory constructors
    // -------------------------------------------------------------------------

    /// <summary>Create a scalar (non-vector) field.</summary>
    public static FieldSchema Scalar(string name, DataType dataType, bool nullable = true)
        => CreateInternal(name, dataType, nullable, 0);

    /// <summary>Create a dense vector field with the given dimension.</summary>
    public static FieldSchema DenseVector(string name, uint dimension, bool nullable = false)
        => CreateInternal(name, DataType.DenseVector, nullable, dimension);

    /// <summary>Create a sparse vector field.</summary>
    public static FieldSchema SparseVector(string name, bool nullable = false)
        => CreateInternal(name, DataType.SparseVector, nullable, 0);

    private static FieldSchema CreateInternal(string name, DataType dataType, bool nullable, uint dimension)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        IntPtr raw = ZVecNative.zvec_field_schema_create(name, (uint)dataType, nullable, dimension);
        if (raw == IntPtr.Zero)
            throw new ZVecException(ZVecErrorCode.OutOfMemory, $"Failed to allocate FieldSchema '{name}'.");
        return new FieldSchema(new FieldSchemaHandle(raw));
    }

    // -------------------------------------------------------------------------
    // Properties
    // -------------------------------------------------------------------------

    public string Name
    {
        get => MarshalHelper.PtrToStringUtf8(ZVecNative.zvec_field_schema_get_name(Handle.DangerousGetHandle())) ?? string.Empty;
        set
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(value);
            MarshalHelper.ThrowIfError(ZVecNative.zvec_field_schema_set_name(Handle.DangerousGetHandle(), value));
        }
    }

    public DataType DataType
    {
        get => (DataType)ZVecNative.zvec_field_schema_get_data_type(Handle.DangerousGetHandle());
        set => MarshalHelper.ThrowIfError(ZVecNative.zvec_field_schema_set_data_type(Handle.DangerousGetHandle(), (uint)value));
    }

    public uint Dimension
    {
        get => ZVecNative.zvec_field_schema_get_dimension(Handle.DangerousGetHandle());
        set => MarshalHelper.ThrowIfError(ZVecNative.zvec_field_schema_set_dimension(Handle.DangerousGetHandle(), value));
    }

    public bool Nullable
    {
        get => ZVecNative.zvec_field_schema_is_nullable(Handle.DangerousGetHandle());
        set => MarshalHelper.ThrowIfError(ZVecNative.zvec_field_schema_set_nullable(Handle.DangerousGetHandle(), value));
    }

    public bool IsVectorField => ZVecNative.zvec_field_schema_is_vector_field(Handle.DangerousGetHandle());
    public bool IsDenseVector => ZVecNative.zvec_field_schema_is_dense_vector(Handle.DangerousGetHandle());
    public bool IsSparseVector => ZVecNative.zvec_field_schema_is_sparse_vector(Handle.DangerousGetHandle());
    public bool HasIndex => ZVecNative.zvec_field_schema_has_index(Handle.DangerousGetHandle());

    public IndexType IndexType => (IndexType)ZVecNative.zvec_field_schema_get_index_type(Handle.DangerousGetHandle());

    /// <summary>Attach index parameters to this field (takes ownership of <paramref name="indexParams"/>).</summary>
    public void SetIndexParams(IndexParams indexParams)
    {
        ArgumentNullException.ThrowIfNull(indexParams);
        MarshalHelper.ThrowIfError(ZVecNative.zvec_field_schema_set_index_params(
            Handle.DangerousGetHandle(),
            indexParams.Handle.DangerousGetHandle()));
        // Transfer ownership — prevent double-free
        indexParams.Handle.SetHandleAsInvalid();
    }

    /// <summary>Validate this field schema, throwing <see cref="ZVecException"/> on failure.</summary>
    public void Validate()
    {
        ZVecErrorCode code = ZVecNative.zvec_field_schema_validate(Handle.DangerousGetHandle(), out IntPtr msgPtr);
        if (code != ZVecErrorCode.Ok)
        {
            string msg = MarshalHelper.PtrToStringUtf8AndFree(msgPtr) ?? code.ToString();
            throw new ZVecException(code, msg);
        }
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
