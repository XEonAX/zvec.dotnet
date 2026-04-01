using ZVec.Native;

namespace ZVec.Native.Tests;

/// <summary>
/// Verifies that the generated enum values match the documented C API constants.
/// These tests do not require the native library to be present.
/// </summary>
public class NativeApiTests
{
    // ── ZVecErrorCode ────────────────────────────────────────────────────────

    [Theory]
    [InlineData(ZVecErrorCode.Ok, 0)]
    [InlineData(ZVecErrorCode.InvalidArgument, 2)]
    [InlineData(ZVecErrorCode.NotFound, 3)]
    [InlineData(ZVecErrorCode.AlreadyExists, 4)]
    [InlineData(ZVecErrorCode.OutOfMemory, 6)]
    public void ErrorCode_ValuesMatchCApi(ZVecErrorCode code, int expected)
    {
        Assert.Equal(expected, (int)code);
    }

    // ── ZVecDataType ─────────────────────────────────────────────────────────

    [Theory]
    [InlineData(ZVecDataType.Undefined, 0u)]
    [InlineData(ZVecDataType.Bool, 1u)]
    [InlineData(ZVecDataType.Int32, 4u)]
    [InlineData(ZVecDataType.Int64, 5u)]
    [InlineData(ZVecDataType.Float, 10u)]
    [InlineData(ZVecDataType.Double, 11u)]
    [InlineData(ZVecDataType.String, 12u)]
    [InlineData(ZVecDataType.DenseVector, 14u)]
    [InlineData(ZVecDataType.SparseVector, 15u)]
    public void DataType_ValuesMatchCApi(ZVecDataType dt, uint expected)
    {
        Assert.Equal(expected, (uint)dt);
    }

    // ── ZVecIndexType ─────────────────────────────────────────────────────────

    [Theory]
    [InlineData(ZVecIndexType.Undefined, 0u)]
    [InlineData(ZVecIndexType.Hnsw, 1u)]
    [InlineData(ZVecIndexType.Ivf, 2u)]
    [InlineData(ZVecIndexType.Flat, 3u)]
    [InlineData(ZVecIndexType.Invert, 4u)]
    public void IndexType_ValuesMatchCApi(ZVecIndexType it, uint expected)
    {
        Assert.Equal(expected, (uint)it);
    }

    // ── ZVecMetricType ────────────────────────────────────────────────────────

    [Theory]
    [InlineData(ZVecMetricType.Undefined, 0u)]
    [InlineData(ZVecMetricType.L2, 1u)]
    [InlineData(ZVecMetricType.InnerProduct, 2u)]
    [InlineData(ZVecMetricType.Cosine, 3u)]
    public void MetricType_ValuesMatchCApi(ZVecMetricType mt, uint expected)
    {
        Assert.Equal(expected, (uint)mt);
    }

    // ── ZVecQuantizeType ──────────────────────────────────────────────────────

    [Theory]
    [InlineData(ZVecQuantizeType.None, 0u)]
    [InlineData(ZVecQuantizeType.Int8, 5u)]
    public void QuantizeType_ValuesMatchCApi(ZVecQuantizeType qt, uint expected)
    {
        Assert.Equal(expected, (uint)qt);
    }

    // ── ZVecLogLevel ──────────────────────────────────────────────────────────

    [Theory]
    [InlineData(ZVecLogLevel.Trace, 0)]
    [InlineData(ZVecLogLevel.Info, 2)]
    [InlineData(ZVecLogLevel.Error, 4)]
    [InlineData(ZVecLogLevel.Off, 6)]
    public void LogLevel_ValuesMatchCApi(ZVecLogLevel level, int expected)
    {
        Assert.Equal(expected, (int)level);
    }

    // ── ZVecDocOperator ───────────────────────────────────────────────────────

    [Theory]
    [InlineData(ZVecDocOperator.None, 0)]
    [InlineData(ZVecDocOperator.Insert, 1)]
    [InlineData(ZVecDocOperator.Update, 2)]
    [InlineData(ZVecDocOperator.Upsert, 3)]
    [InlineData(ZVecDocOperator.Delete, 4)]
    public void DocOperator_ValuesMatchCApi(ZVecDocOperator op, int expected)
    {
        Assert.Equal(expected, (int)op);
    }

    // ── InvertedIndex alias ───────────────────────────────────────────────────

    [Fact]
    public void IndexType_InvertAliasEqualsInvert()
    {
        Assert.Equal(ZVecIndexType.Invert, ZVecIndexType.InvertedIndex);
    }
}