using ZVec.Internal;
using ZVec.Native;

namespace ZVec;

/// <summary>
/// A zvec collection — the top-level I/O unit wrapping a directory of segments.
/// Obtain instances via <see cref="ZVecClient.CreateAndOpen"/> or <see cref="ZVecClient.Open"/>.
/// Disposing a <see cref="Collection"/> closes and releases all native resources.
/// </summary>
public sealed class Collection : IDisposable
{
    private readonly CollectionHandle _handle;
    private bool _disposed;

    internal Collection(CollectionHandle handle) => _handle = handle;

    // -------------------------------------------------------------------------
    // Lifecycle
    // -------------------------------------------------------------------------

    /// <summary>Flush all pending writes to durable storage.</summary>
    public void Flush() => MarshalHelper.ThrowIfError(ZVecNative.zvec_collection_flush(_handle.DangerousGetHandle()));

    /// <summary>Trigger background optimisation (index building, segment merging).</summary>
    public void Optimize() => MarshalHelper.ThrowIfError(ZVecNative.zvec_collection_optimize(_handle.DangerousGetHandle()));

    // -------------------------------------------------------------------------
    // Metadata
    // -------------------------------------------------------------------------

    /// <summary>Retrieve a snapshot of collection statistics.</summary>
    public CollectionStats GetStats()
    {
        MarshalHelper.ThrowIfError(ZVecNative.zvec_collection_get_stats(_handle.DangerousGetHandle(), out IntPtr rawStats));
        return new CollectionStats(new CollectionStatsHandle(rawStats));
    }

    // -------------------------------------------------------------------------
    // Index management
    // -------------------------------------------------------------------------

    public void CreateIndex(string fieldName, IndexParams indexParams)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fieldName);
        ArgumentNullException.ThrowIfNull(indexParams);
        MarshalHelper.ThrowIfError(ZVecNative.zvec_collection_create_index(
            _handle.DangerousGetHandle(), fieldName, indexParams.Handle.DangerousGetHandle()));
    }

    public void DropIndex(string fieldName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fieldName);
        MarshalHelper.ThrowIfError(ZVecNative.zvec_collection_drop_index(_handle.DangerousGetHandle(), fieldName));
    }

    // -------------------------------------------------------------------------
    // Column management (DDL)
    // -------------------------------------------------------------------------

    public void AddColumn(FieldSchema field, string? expression = null)
    {
        ArgumentNullException.ThrowIfNull(field);
        MarshalHelper.ThrowIfError(ZVecNative.zvec_collection_add_column(
            _handle.DangerousGetHandle(), field.Handle.DangerousGetHandle(), expression));
    }

    public void DropColumn(string columnName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(columnName);
        MarshalHelper.ThrowIfError(ZVecNative.zvec_collection_drop_column(_handle.DangerousGetHandle(), columnName));
    }

    public void AlterColumn(string columnName, string? newName = null, FieldSchema? newSchema = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(columnName);
        MarshalHelper.ThrowIfError(ZVecNative.zvec_collection_alter_column(
            _handle.DangerousGetHandle(),
            columnName,
            newName,
            newSchema?.Handle.DangerousGetHandle() ?? IntPtr.Zero));
    }

    // -------------------------------------------------------------------------
    // DML — bulk without per-doc results
    // -------------------------------------------------------------------------

    public BulkWriteResult Insert(IReadOnlyList<Document> documents) => BulkWrite(documents, WriteOperation.Insert);
    public BulkWriteResult Update(IReadOnlyList<Document> documents) => BulkWrite(documents, WriteOperation.Update);
    public BulkWriteResult Upsert(IReadOnlyList<Document> documents) => BulkWrite(documents, WriteOperation.Upsert);

    private BulkWriteResult BulkWrite(IReadOnlyList<Document> documents, WriteOperation op)
    {
        ArgumentNullException.ThrowIfNull(documents);
        IntPtr[] ptrs = new IntPtr[documents.Count];
        for (int i = 0; i < documents.Count; i++)
            ptrs[i] = documents[i].Handle.DangerousGetHandle();

        ZVecErrorCode code;
        nuint success, error;
        unsafe
        {
            fixed (IntPtr* p = ptrs)
            {
                code = op switch
                {
                    WriteOperation.Insert => ZVecNative.zvec_collection_insert(_handle.DangerousGetHandle(), (IntPtr)p, (nuint)ptrs.Length, out success, out error),
                    WriteOperation.Update => ZVecNative.zvec_collection_update(_handle.DangerousGetHandle(), (IntPtr)p, (nuint)ptrs.Length, out success, out error),
                    _ => ZVecNative.zvec_collection_upsert(_handle.DangerousGetHandle(), (IntPtr)p, (nuint)ptrs.Length, out success, out error),
                };
            }
        }
        MarshalHelper.ThrowIfError(code);
        return new BulkWriteResult(success, error);
    }

    // -------------------------------------------------------------------------
    // DML — single-document helpers
    // -------------------------------------------------------------------------

    public BulkWriteResult Insert(Document document) => Insert([document]);
    public BulkWriteResult Update(Document document) => Update([document]);
    public BulkWriteResult Upsert(Document document) => Upsert([document]);

    // -------------------------------------------------------------------------
    // Delete
    // -------------------------------------------------------------------------

    public void DeleteByFilter(string filter)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filter);
        MarshalHelper.ThrowIfError(ZVecNative.zvec_collection_delete_by_filter(_handle.DangerousGetHandle(), filter));
    }

    // -------------------------------------------------------------------------
    // DQL — vector search
    // -------------------------------------------------------------------------

    /// <summary>
    /// Execute a KNN/ANN vector search and return matching documents.
    /// </summary>
    public IReadOnlyList<Document> Query(VectorQuery query)
    {
        ArgumentNullException.ThrowIfNull(query);

        MarshalHelper.ThrowIfError(ZVecNative.zvec_collection_query(
            _handle.DangerousGetHandle(),
            query.Handle.DangerousGetHandle(),
            out IntPtr resultsPtr,
            out nuint resultCount));

        return UnpackAndFreeDocArray(resultsPtr, resultCount);
    }

    // -------------------------------------------------------------------------
    // DQL — fetch by primary key
    // -------------------------------------------------------------------------

    public IReadOnlyList<Document> Fetch(IReadOnlyList<Document> primaryKeyDocs)
    {
        ArgumentNullException.ThrowIfNull(primaryKeyDocs);
        IntPtr[] ptrs = new IntPtr[primaryKeyDocs.Count];
        for (int i = 0; i < primaryKeyDocs.Count; i++)
            ptrs[i] = primaryKeyDocs[i].Handle.DangerousGetHandle();

        unsafe
        {
            fixed (IntPtr* p = ptrs)
            {
                MarshalHelper.ThrowIfError(ZVecNative.zvec_collection_fetch(
                    _handle.DangerousGetHandle(),
                    (IntPtr)p,
                    (nuint)ptrs.Length,
                    out IntPtr docsPtr,
                    out nuint foundCount));
                return UnpackAndFreeDocArray(docsPtr, foundCount);
            }
        }
    }

    // -------------------------------------------------------------------------
    // Private helpers
    // -------------------------------------------------------------------------

    private static IReadOnlyList<Document> UnpackAndFreeDocArray(IntPtr arrayPtr, nuint count)
    {
        if (arrayPtr == IntPtr.Zero || count == 0)
            return [];

        var results = new Document[(int)count];
        IntPtr[] ptrs = MarshalHelper.ReadIntPtrArray(arrayPtr, count);
        for (int i = 0; i < (int)count; i++)
            results[i] = Document.WrapNonOwning(ptrs[i]);

        // Free the library-owned doc array (not the docs themselves — WrapNonOwning copied the data)
        ZVecNative.zvec_docs_free(arrayPtr, count);
        return results;
    }

    // -------------------------------------------------------------------------
    // Dispose
    // -------------------------------------------------------------------------

    public void Dispose()
    {
        if (!_disposed)
        {
            _handle.Dispose(); // calls zvec_collection_close via SafeHandle.ReleaseHandle
            _disposed = true;
        }
        GC.SuppressFinalize(this);
    }

    private enum WriteOperation { Insert, Update, Upsert }
}
