using ZVec.Native;

namespace ZVec;

/// <summary>Result of a single-document write operation (insert/update/upsert/delete).</summary>
public sealed class WriteResult
{
    public ZVecErrorCode ErrorCode { get; }
    public ulong DocId { get; }
    public bool IsSuccess => ErrorCode == ZVecErrorCode.Ok;

    internal WriteResult(ZVecErrorCode code, ulong docId)
    {
        ErrorCode = code;
        DocId = docId;
    }
}

/// <summary>Aggregated result of a bulk write operation.</summary>
public sealed class BulkWriteResult
{
    public nuint SuccessCount { get; }
    public nuint ErrorCount { get; }

    internal BulkWriteResult(nuint successCount, nuint errorCount)
    {
        SuccessCount = successCount;
        ErrorCount = errorCount;
    }
}
