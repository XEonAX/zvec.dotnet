using ZVec.Native;

namespace ZVec;

/// <summary>Field data type (mirrors <see cref="ZVecDataType"/>).</summary>
public enum DataType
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

/// <summary>Vector index type.</summary>
public enum IndexType
{
    Undefined = 0,
    Hnsw = 1,
    Ivf = 2,
    Flat = 3,
    Invert = 4,
}

/// <summary>Distance / similarity metric for vector search.</summary>
public enum MetricType
{
    Undefined = 0,
    L2 = 1,
    InnerProduct = 2,
    Cosine = 3,
}

/// <summary>Quantisation scheme for vector compression.</summary>
public enum QuantizeType
{
    None = 0,
    Sq4 = 1,
    Sq8 = 2,
    Sq16 = 3,
    Pq = 4,
    Int8 = 5,
    RaBitQ = 6,
}

/// <summary>Log verbosity level.</summary>
public enum LogLevel
{
    Trace = 0,
    Debug = 1,
    Info = 2,
    Warn = 3,
    Error = 4,
    Critical = 5,
    Off = 6,
}
