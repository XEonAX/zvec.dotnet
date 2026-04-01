using System.Runtime.InteropServices;
using System.Text;
using ZVec.Internal;
using ZVec.Native;

namespace ZVec;

/// <summary>
/// Represents a zvec document — a set of named field values plus optional metadata
/// (primary key, doc ID, score, operator).
/// </summary>
public sealed class Document : IDisposable
{
    internal readonly DocHandle Handle;
    private bool _disposed;

    // -------------------------------------------------------------------------
    // Construction
    // -------------------------------------------------------------------------

    public Document()
    {
        IntPtr raw = ZVecNative.zvec_doc_create();
        if (raw == IntPtr.Zero)
            throw new ZVecException(ZVecErrorCode.OutOfMemory, "Failed to allocate Document.");
        Handle = new DocHandle(raw);
    }

    /// <summary>Wrap an existing library-owned doc pointer without taking ownership (for query results).</summary>
    internal static Document WrapNonOwning(IntPtr ptr)
    {
        // We copy the native doc into a fresh managed-owned doc.
        // Cheaper than trying to track non-owning lifetimes.
        IntPtr newRaw = ZVecNative.zvec_doc_create();
        ZVecNative.zvec_doc_merge(newRaw, ptr);
        return new Document(new DocHandle(newRaw));
    }

    private Document(DocHandle handle) => Handle = handle;

    // -------------------------------------------------------------------------
    // Metadata
    // -------------------------------------------------------------------------

    /// <summary>Clear all fields and reset metadata on this document.</summary>
    public void Clear() => ZVecNative.zvec_doc_clear(Handle.DangerousGetHandle());

    /// <summary>Internal doc ID assigned by the engine after a successful write.</summary>
    public ulong DocId => ZVecNative.zvec_doc_get_doc_id(Handle.DangerousGetHandle());

    /// <summary>Similarity score populated by query results.</summary>
    public float Score => ZVecNative.zvec_doc_get_score(Handle.DangerousGetHandle());

    // -------------------------------------------------------------------------
    // Field writing
    // -------------------------------------------------------------------------

    /// <summary>Set a <see cref="long"/> field value.</summary>
    public unsafe Document Set(string fieldName, long value)
        => SetScalar(fieldName, DataType.Int64, &value, sizeof(long));

    /// <summary>Set an <see cref="int"/> field value.</summary>
    public unsafe Document Set(string fieldName, int value)
        => SetScalar(fieldName, DataType.Int32, &value, sizeof(int));

    /// <summary>Set a <see cref="float"/> field value.</summary>
    public unsafe Document Set(string fieldName, float value)
        => SetScalar(fieldName, DataType.Float, &value, sizeof(float));

    /// <summary>Set a <see cref="double"/> field value.</summary>
    public unsafe Document Set(string fieldName, double value)
        => SetScalar(fieldName, DataType.Double, &value, sizeof(double));

    /// <summary>Set a <see cref="bool"/> field value.</summary>
    public unsafe Document Set(string fieldName, bool value)
    {
        byte b = value ? (byte)1 : (byte)0;
        return SetScalar(fieldName, DataType.Bool, &b, sizeof(byte));
    }

    /// <summary>Set a <see cref="string"/> field value (UTF-8 encoded).</summary>
    public unsafe Document Set(string fieldName, string value)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(value);
        fixed (byte* p = bytes)
            return SetScalar(fieldName, DataType.String, p, (nuint)bytes.Length);
    }

    /// <summary>Set a dense float vector field value.</summary>
    public unsafe Document SetVector(string fieldName, ReadOnlySpan<float> vector)
    {
        fixed (float* p = vector)
            return SetScalar(fieldName, DataType.DenseVector, p, (nuint)(vector.Length * sizeof(float)));
    }

    private unsafe Document SetScalar(string fieldName, DataType type, void* valuePtr, nuint valueSize)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fieldName);
        // Pass field name as a zvec_string (UTF-8)
        IntPtr nameHandle = ZVecNative.zvec_string_create(fieldName);
        try
        {
            MarshalHelper.ThrowIfError(ZVecNative.zvec_doc_add_field_by_value(
                Handle.DangerousGetHandle(),
                nameHandle,
                (uint)type,
                (IntPtr)valuePtr,
                valueSize));
        }
        finally
        {
            ZVecNative.zvec_free_string(nameHandle);
        }
        return this;
    }

    /// <summary>Mark a field's value as null.</summary>
    public Document SetNull(string fieldName)
    {
        IntPtr nameHandle = ZVecNative.zvec_string_create(fieldName);
        try
        {
            MarshalHelper.ThrowIfError(ZVecNative.zvec_doc_set_field_null(Handle.DangerousGetHandle(), nameHandle));
        }
        finally
        {
            ZVecNative.zvec_free_string(nameHandle);
        }
        return this;
    }

    // -------------------------------------------------------------------------
    // Field reading
    // -------------------------------------------------------------------------

    public bool HasField(string fieldName)
    {
        IntPtr nameHandle = ZVecNative.zvec_string_create(fieldName);
        try { return ZVecNative.zvec_doc_has_field(Handle.DangerousGetHandle(), nameHandle); }
        finally { ZVecNative.zvec_free_string(nameHandle); }
    }

    public bool IsFieldNull(string fieldName)
    {
        IntPtr nameHandle = ZVecNative.zvec_string_create(fieldName);
        try { return ZVecNative.zvec_doc_is_field_null(Handle.DangerousGetHandle(), nameHandle); }
        finally { ZVecNative.zvec_free_string(nameHandle); }
    }

    /// <summary>Read a <see cref="long"/> (Int64) field value.</summary>
    public unsafe long GetInt64(string fieldName)
    {
        long value = 0;
        ReadScalar(fieldName, DataType.Int64, &value, sizeof(long));
        return value;
    }

    /// <summary>Read an <see cref="int"/> (Int32) field value.</summary>
    public unsafe int GetInt32(string fieldName)
    {
        int value = 0;
        ReadScalar(fieldName, DataType.Int32, &value, sizeof(int));
        return value;
    }

    /// <summary>Read a <see cref="float"/> field value.</summary>
    public unsafe float GetFloat(string fieldName)
    {
        float value = 0;
        ReadScalar(fieldName, DataType.Float, &value, sizeof(float));
        return value;
    }

    /// <summary>Read a <see cref="double"/> field value.</summary>
    public unsafe double GetDouble(string fieldName)
    {
        double value = 0;
        ReadScalar(fieldName, DataType.Double, &value, sizeof(double));
        return value;
    }

    /// <summary>Read a <see cref="string"/> (UTF-8) field value.</summary>
    public string GetString(string fieldName)
    {
        IntPtr nameHandle = ZVecNative.zvec_string_create(fieldName);
        try
        {
            MarshalHelper.ThrowIfError(ZVecNative.zvec_doc_get_field_value_copy(
                Handle.DangerousGetHandle(),
                nameHandle,
                (uint)DataType.String,
                out IntPtr valPtr,
                out nuint valSize));
            try
            {
                return Marshal.PtrToStringUTF8(valPtr, (int)valSize) ?? string.Empty;
            }
            finally
            {
                ZVecNative.zvec_free(valPtr);
            }
        }
        finally
        {
            ZVecNative.zvec_free_string(nameHandle);
        }
    }

    /// <summary>Read a dense float vector field into a new <c>float[]</c>.</summary>
    public unsafe float[] GetVector(string fieldName)
    {
        IntPtr nameHandle = ZVecNative.zvec_string_create(fieldName);
        try
        {
            MarshalHelper.ThrowIfError(ZVecNative.zvec_doc_get_field_value_pointer(
                Handle.DangerousGetHandle(),
                nameHandle,
                (uint)DataType.DenseVector,
                out IntPtr valPtr,
                out nuint valSize));

            int floatCount = (int)(valSize / sizeof(float));
            float[] result = new float[floatCount];
            Marshal.Copy(valPtr, result, 0, floatCount);
            return result;
        }
        finally
        {
            ZVecNative.zvec_free_string(nameHandle);
        }
    }

    private unsafe void ReadScalar(string fieldName, DataType type, void* buffer, int bufferSize)
    {
        IntPtr nameHandle = ZVecNative.zvec_string_create(fieldName);
        try
        {
            MarshalHelper.ThrowIfError(ZVecNative.zvec_doc_get_field_value_basic(
                Handle.DangerousGetHandle(),
                nameHandle,
                (uint)type,
                (IntPtr)buffer,
                (nuint)bufferSize));
        }
        finally
        {
            ZVecNative.zvec_free_string(nameHandle);
        }
    }

    // -------------------------------------------------------------------------
    // Miscellaneous
    // -------------------------------------------------------------------------

    public nuint FieldCount => ZVecNative.zvec_doc_get_field_count(Handle.DangerousGetHandle());
    public bool IsEmpty => ZVecNative.zvec_doc_is_empty(Handle.DangerousGetHandle());

    public IReadOnlyList<string> GetFieldNames()
    {
        MarshalHelper.ThrowIfError(ZVecNative.zvec_doc_get_field_names(
            Handle.DangerousGetHandle(), out IntPtr names, out nuint count));
        return MarshalHelper.ReadStringArray(names, count);
    }

    public string ToDetailString()
    {
        MarshalHelper.ThrowIfError(ZVecNative.zvec_doc_to_detail_string(Handle.DangerousGetHandle(), out IntPtr s));
        return MarshalHelper.PtrToStringUtf8AndFree(s) ?? string.Empty;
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
