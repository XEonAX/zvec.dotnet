using ZVec.Internal;
using ZVec.Native;

namespace ZVec;

/// <summary>Schema definition for a collection — a named set of field schemas.</summary>
public sealed class CollectionSchema : IDisposable
{
    internal readonly CollectionSchemaHandle Handle;
    private bool _disposed;

    // -------------------------------------------------------------------------
    // Construction
    // -------------------------------------------------------------------------

    public CollectionSchema(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        IntPtr raw = ZVecNative.zvec_collection_schema_create(name);
        if (raw == IntPtr.Zero)
            throw new ZVecException(ZVecErrorCode.OutOfMemory, $"Failed to allocate CollectionSchema '{name}'.");
        Handle = new CollectionSchemaHandle(raw);
    }

    // -------------------------------------------------------------------------
    // Properties
    // -------------------------------------------------------------------------

    public string Name
    {
        get => MarshalHelper.PtrToStringUtf8(ZVecNative.zvec_collection_schema_get_name(Handle.DangerousGetHandle())) ?? string.Empty;
        set
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(value);
            MarshalHelper.ThrowIfError(ZVecNative.zvec_collection_schema_set_name(Handle.DangerousGetHandle(), value));
        }
    }

    // -------------------------------------------------------------------------
    // Field management
    // -------------------------------------------------------------------------

    /// <summary>Add a field to the schema (the schema takes ownership).</summary>
    public CollectionSchema AddField(FieldSchema field)
    {
        ArgumentNullException.ThrowIfNull(field);
        MarshalHelper.ThrowIfError(ZVecNative.zvec_collection_schema_add_field(
            Handle.DangerousGetHandle(),
            field.Handle.DangerousGetHandle()));
        // Taking ownership — mark field handle as invalid to prevent double-free
        field.Handle.SetHandleAsInvalid();
        return this;
    }

    public CollectionSchema AlterField(string fieldName, FieldSchema newField)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fieldName);
        ArgumentNullException.ThrowIfNull(newField);
        MarshalHelper.ThrowIfError(ZVecNative.zvec_collection_schema_alter_field(
            Handle.DangerousGetHandle(), fieldName, newField.Handle.DangerousGetHandle()));
        newField.Handle.SetHandleAsInvalid();
        return this;
    }

    public CollectionSchema DropField(string fieldName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fieldName);
        MarshalHelper.ThrowIfError(ZVecNative.zvec_collection_schema_drop_field(Handle.DangerousGetHandle(), fieldName));
        return this;
    }

    public bool HasField(string fieldName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fieldName);
        return ZVecNative.zvec_collection_schema_has_field(Handle.DangerousGetHandle(), fieldName);
    }

    public bool HasIndex(string fieldName)
        => ZVecNative.zvec_collection_schema_has_index(Handle.DangerousGetHandle(), fieldName);

    public CollectionSchema AddIndex(string fieldName, IndexParams indexParams)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fieldName);
        ArgumentNullException.ThrowIfNull(indexParams);
        MarshalHelper.ThrowIfError(ZVecNative.zvec_collection_schema_add_index(
            Handle.DangerousGetHandle(), fieldName, indexParams.Handle.DangerousGetHandle()));
        return this;
    }

    public CollectionSchema DropIndex(string fieldName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fieldName);
        MarshalHelper.ThrowIfError(ZVecNative.zvec_collection_schema_drop_index(Handle.DangerousGetHandle(), fieldName));
        return this;
    }

    // -------------------------------------------------------------------------
    // Field enumeration
    // -------------------------------------------------------------------------

    public IReadOnlyList<string> GetAllFieldNames()
    {
        MarshalHelper.ThrowIfError(ZVecNative.zvec_collection_schema_get_all_field_names(
            Handle.DangerousGetHandle(), out IntPtr names, out nuint count));
        return MarshalHelper.ReadStringArray(names, count);
    }

    public IReadOnlyList<string> GetForwardFieldNames()
    {
        MarshalHelper.ThrowIfError(ZVecNative.zvec_collection_schema_get_forward_field_names(
            Handle.DangerousGetHandle(), out IntPtr names, out nuint count));
        return MarshalHelper.ReadStringArray(names, count);
    }

    // -------------------------------------------------------------------------
    // Segment capacity
    // -------------------------------------------------------------------------

    public ulong MaxDocCountPerSegment
    {
        get => ZVecNative.zvec_collection_schema_get_max_doc_count_per_segment(Handle.DangerousGetHandle());
        set => MarshalHelper.ThrowIfError(ZVecNative.zvec_collection_schema_set_max_doc_count_per_segment(Handle.DangerousGetHandle(), value));
    }

    // -------------------------------------------------------------------------
    // Validation
    // -------------------------------------------------------------------------

    public void Validate()
    {
        ZVecErrorCode code = ZVecNative.zvec_collection_schema_validate(Handle.DangerousGetHandle(), out IntPtr msgPtr);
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
