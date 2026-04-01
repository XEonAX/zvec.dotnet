using ZVec;
using ZVec.Native;
using Xunit;

namespace ZVec.Tests;

/// <summary>Tests for HnswIndexParams, IvfIndexParams, FlatIndexParams.</summary>
public class IndexParamsTests
{
    [Fact]
    public void HnswIndexParams_DefaultValues()
    {
        if (!IsNativeAvailable()) return;

        using var p = new HnswIndexParams(MetricType.L2, QuantizeType.None, m: 16, efConstruction: 200);
        Assert.Equal(MetricType.L2, p.MetricType);
        Assert.Equal(QuantizeType.None, p.QuantizeType);
        Assert.Equal(16, p.M);
        Assert.Equal(200, p.EfConstruction);
    }

    [Fact]
    public void IvfIndexParams_RoundtripParams()
    {
        if (!IsNativeAvailable()) return;

        using var p = new IvfIndexParams(MetricType.Cosine, QuantizeType.Sq8, nList: 256, nIters: 30, useSoar: true);
        Assert.Equal(MetricType.Cosine, p.MetricType);
        var (n, i, s) = p.GetIvfParams();
        Assert.Equal(256, n);
        Assert.Equal(30, i);
        Assert.True(s);
    }

    [Fact]
    public void FlatIndexParams_MetricAndQuantize()
    {
        if (!IsNativeAvailable()) return;

        using var p = new FlatIndexParams(MetricType.InnerProduct, QuantizeType.Int8);
        Assert.Equal(MetricType.InnerProduct, p.MetricType);
        Assert.Equal(QuantizeType.Int8, p.QuantizeType);
    }

    private static bool IsNativeAvailable()
    {
        try { NativeLibraryLoader.EnsureLoaded(); return true; }
        catch { return false; }
    }
}
