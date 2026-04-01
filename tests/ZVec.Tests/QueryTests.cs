using ZVec;
using ZVec.Native;
using Xunit;

namespace ZVec.Tests;

/// <summary>
/// Tests for <see cref="VectorQuery"/>, <see cref="GroupByVectorQuery"/>,
/// and query parameter types.
/// </summary>
public class QueryTests
{
    // ── VectorQuery ──────────────────────────────────────────────────────────

    [Fact]
    public void VectorQuery_DefaultProperties()
    {
        if (!IsNativeAvailable()) return;

        using var q = new VectorQuery();
        Assert.Equal(string.Empty, q.FieldName);
        Assert.Equal(0, q.TopK);
        Assert.False(q.IncludeVector);
        Assert.False(q.IncludeDocId);
    }

    [Fact]
    public void VectorQuery_SetFieldName()
    {
        if (!IsNativeAvailable()) return;

        using var q = new VectorQuery();
        q.FieldName = "embedding";
        Assert.Equal("embedding", q.FieldName);
    }

    [Fact]
    public void VectorQuery_SetTopK()
    {
        if (!IsNativeAvailable()) return;

        using var q = new VectorQuery();
        q.TopK = 20;
        Assert.Equal(20, q.TopK);
    }

    [Fact]
    public void VectorQuery_SetFilter()
    {
        if (!IsNativeAvailable()) return;

        using var q = new VectorQuery();
        q.Filter = "category = 'tech'";
        Assert.Equal("category = 'tech'", q.Filter);
    }

    [Fact]
    public void VectorQuery_SetIncludeVector()
    {
        if (!IsNativeAvailable()) return;

        using var q = new VectorQuery();
        q.IncludeVector = true;
        Assert.True(q.IncludeVector);
    }

    [Fact]
    public void VectorQuery_WithVector_Fluent()
    {
        if (!IsNativeAvailable()) return;

        using var q = new VectorQuery();
        float[] vec = [0.1f, 0.2f, 0.3f];
        var returned = q.WithVector(vec);
        Assert.Same(q, returned);
    }

    // ── HnswQueryParams ───────────────────────────────────────────────────────

    [Fact]
    public void HnswQueryParams_DefaultValues()
    {
        if (!IsNativeAvailable()) return;

        using var p = new HnswQueryParams();
        Assert.Equal(100, p.Ef);
        Assert.False(p.IsLinear);
        Assert.False(p.UseRefiner);
    }

    [Fact]
    public void HnswQueryParams_CustomValues()
    {
        if (!IsNativeAvailable()) return;

        using var p = new HnswQueryParams(ef: 256, isLinear: true, useRefiner: true);
        Assert.Equal(256, p.Ef);
        Assert.True(p.IsLinear);
        Assert.True(p.UseRefiner);
    }

    // ── IvfQueryParams ────────────────────────────────────────────────────────

    [Fact]
    public void IvfQueryParams_DefaultValues()
    {
        if (!IsNativeAvailable()) return;

        using var p = new IvfQueryParams();
        Assert.Equal(10, p.Nprobe);
        Assert.Equal(1.0f, p.ScaleFactor, precision: 5);
    }

    // ── FlatQueryParams ───────────────────────────────────────────────────────

    [Fact]
    public void FlatQueryParams_DefaultValues()
    {
        if (!IsNativeAvailable()) return;

        using var p = new FlatQueryParams();
        Assert.Equal(1.0f, p.ScaleFactor, precision: 5);
    }

    // ── GroupByVectorQuery ────────────────────────────────────────────────────

    [Fact]
    public void GroupByVectorQuery_SetProperties()
    {
        if (!IsNativeAvailable()) return;

        using var q = new GroupByVectorQuery();
        q.FieldName        = "embedding";
        q.GroupByFieldName = "category";
        q.GroupCount       = 4;
        q.GroupTopK        = 2;

        Assert.Equal("embedding", q.FieldName);
        Assert.Equal("category", q.GroupByFieldName);
        Assert.Equal(4u, q.GroupCount);
        Assert.Equal(2u, q.GroupTopK);
    }

    [Fact]
    public void GroupByVectorQuery_WithVector_Fluent()
    {
        if (!IsNativeAvailable()) return;

        using var q = new GroupByVectorQuery();
        float[] vec = [1.0f, 2.0f, 3.0f];
        var returned = q.WithVector(vec);
        Assert.Same(q, returned);
    }

    [Fact]
    public void GroupByVectorQuery_SetFilter()
    {
        if (!IsNativeAvailable()) return;

        using var q = new GroupByVectorQuery();
        q.Filter = "score > 0.5";
        Assert.Equal("score > 0.5", q.Filter);
    }

    private static bool IsNativeAvailable()
    {
        try
        {
            NativeLibraryLoader.EnsureLoaded();
            return true;
        }
        catch
        {
            return false;
        }
    }
}
