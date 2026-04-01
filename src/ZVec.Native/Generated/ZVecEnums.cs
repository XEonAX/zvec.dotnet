namespace ZVec.Native;

/// <summary>Return codes from all zvec C API functions.</summary>
public enum ZVecErrorCode : int
{
    Ok = 0,
    Unknown = 1,
    InvalidArgument = 2,
    NotFound = 3,
    AlreadyExists = 4,
    PermissionDenied = 5,
    OutOfMemory = 6,
    Unimplemented = 7,
    Internal = 8,
    Unavailable = 9,
    DataLoss = 10,
    Unauthenticated = 11,
    ResourceExhausted = 12,
    FailedPrecondition = 13,
    Aborted = 14,
    OutOfRange = 15,
    Cancelled = 16,
    DeadlineExceeded = 17,
    IoError = 18,
    SchemaError = 19,
    IndexError = 20,
    QueryError = 21,
    DocumentError = 22,
    VersionMismatch = 23,
}

/// <summary>Field data types supported by zvec.</summary>
public enum ZVecDataType : uint
{
    Undefined = 0,
    Bool = 1,
    Int8 = 2,
    Int16 = 3,
    Int32 = 4,
    Int64 = 5,
    UInt8 = 6,
    UInt16 = 7,
    UInt32 = 8,
    UInt64 = 9,
    Float = 10,
    Double = 11,
    String = 12,
    Binary = 13,
    DenseVector = 14,
    SparseVector = 15,
    HalfFloat = 16,
    StringArray = 17,
    Int32Array = 18,
    Int64Array = 19,
    FloatArray = 20,
    DoubleArray = 21,
}

/// <summary>Index types supported by zvec.</summary>
public enum ZVecIndexType : uint
{
    Undefined = 0,
    Hnsw = 1,
    Ivf = 2,
    Flat = 3,
    Invert = 4,
    InvertedIndex = 4, // alias for Invert
}

/// <summary>Metric (distance) types for vector similarity.</summary>
public enum ZVecMetricType : uint
{
    Undefined = 0,
    L2 = 1,
    InnerProduct = 2,
    Cosine = 3,
}

/// <summary>Quantisation types for vector compression.</summary>
public enum ZVecQuantizeType : uint
{
    None = 0,
    Sq4 = 1,
    Sq8 = 2,
    Sq16 = 3,
    Pq = 4,
    Int8 = 5,
    RaBitQ = 6,
}

/// <summary>Log verbosity levels.</summary>
public enum ZVecLogLevel : int
{
    Trace = 0,
    Debug = 1,
    Info = 2,
    Warn = 3,
    Error = 4,
    Critical = 5,
    Off = 6,
}

/// <summary>Log output types (console vs file).</summary>
public enum ZVecLogType : int
{
    Console = 0,
    File = 1,
}

/// <summary>DML operator tag stored on a document.</summary>
public enum ZVecDocOperator : int
{
    None = 0,
    Insert = 1,
    Update = 2,
    Upsert = 3,
    Delete = 4,
}

/// <summary>Unmanaged struct mirroring <c>ZVecErrorDetails</c> in c_api.h.</summary>
[System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
public struct ZVecErrorDetails
{
    public ZVecErrorCode Code;
    public IntPtr Message; // const char* — library-owned, valid until next API call
}
