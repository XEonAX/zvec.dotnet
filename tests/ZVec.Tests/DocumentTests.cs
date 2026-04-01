using ZVec;
using ZVec.Native;
using Xunit;

namespace ZVec.Tests;

/// <summary>
/// Tests for <see cref="Document"/> field read/write operations.
/// All tests require the native library; they are skipped if it is unavailable.
/// </summary>
public class DocumentTests
{
    [Fact]
    public void Document_SetAndGetInt64()
    {
        if (!IsNativeAvailable()) return;

        using var doc = new Document();
        doc.Set("count", 42L);
        Assert.True(doc.HasField("count"));
        Assert.Equal(42L, doc.GetInt64("count"));
    }

    [Fact]
    public void Document_SetAndGetInt32()
    {
        if (!IsNativeAvailable()) return;

        using var doc = new Document();
        doc.Set("rank", 7);
        Assert.Equal(7, doc.GetInt32("rank"));
    }

    [Fact]
    public void Document_SetAndGetFloat()
    {
        if (!IsNativeAvailable()) return;

        using var doc = new Document();
        doc.Set("price", 3.14f);
        Assert.Equal(3.14f, doc.GetFloat("price"), precision: 5);
    }

    [Fact]
    public void Document_SetAndGetDouble()
    {
        if (!IsNativeAvailable()) return;

        using var doc = new Document();
        doc.Set("ratio", 1.23456789);
        Assert.Equal(1.23456789, doc.GetDouble("ratio"), precision: 7);
    }

    [Fact]
    public void Document_SetAndGetString()
    {
        if (!IsNativeAvailable()) return;

        using var doc = new Document();
        doc.Set("name", "hello world");
        Assert.Equal("hello world", doc.GetString("name"));
    }

    [Fact]
    public void Document_SetAndGetString_Unicode()
    {
        if (!IsNativeAvailable()) return;

        using var doc = new Document();
        const string emoji = "こんにちは 🎉";
        doc.Set("text", emoji);
        Assert.Equal(emoji, doc.GetString("text"));
    }

    [Fact]
    public void Document_SetAndGetVector()
    {
        if (!IsNativeAvailable()) return;

        using var doc = new Document();
        float[] vec = [1.0f, 2.0f, 3.0f, 4.0f];
        doc.SetVector("emb", vec);
        float[] got = doc.GetVector("emb");
        Assert.Equal(vec, got);
    }

    [Fact]
    public void Document_FluentSetChaining_ReturnsThis()
    {
        if (!IsNativeAvailable()) return;

        using var doc = new Document();
        var returned = doc
            .Set("a", 1L)
            .Set("b", "hello")
            .Set("c", 0.5f);

        Assert.Same(doc, returned);
    }

    [Fact]
    public void Document_HasField_FalseForMissingField()
    {
        if (!IsNativeAvailable()) return;

        using var doc = new Document();
        Assert.False(doc.HasField("nonexistent"));
    }

    [Fact]
    public void Document_SetNull_IsFieldNull()
    {
        if (!IsNativeAvailable()) return;

        using var doc = new Document();
        doc.Set("val", 99L);
        doc.SetNull("val");
        Assert.True(doc.IsFieldNull("val"));
    }

    [Fact]
    public void Document_Clear_RemovesFields()
    {
        if (!IsNativeAvailable()) return;

        using var doc = new Document();
        doc.Set("x", 1L).Set("y", 2L);
        doc.Clear();
        Assert.False(doc.HasField("x"));
        Assert.False(doc.HasField("y"));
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
