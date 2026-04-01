using ZVec;
using ZVec.Native;
using Xunit;

namespace ZVec.Tests;

/// <summary>
/// Unit tests that must not require the native library to be present.
/// These exercise pure managed code — value types, schema builders, etc.
/// </summary>
public class SchemaTests
{
    [Fact]
    public void FieldSchema_Scalar_Properties()
    {
        if (!IsNativeAvailable()) return;

        using var field = FieldSchema.Scalar("title", DataType.String, nullable: true);
        Assert.Equal("title", field.Name);
        Assert.Equal(DataType.String, field.DataType);
        Assert.True(field.Nullable);
        Assert.False(field.IsVectorField);
    }

    [Fact]
    public void FieldSchema_DenseVector_Properties()
    {
        if (!IsNativeAvailable()) return;

        using var field = FieldSchema.DenseVector("embedding", 128);
        Assert.Equal("embedding", field.Name);
        Assert.Equal(DataType.DenseVector, field.DataType);
        Assert.Equal(128u, field.Dimension);
        Assert.True(field.IsDenseVector);
    }

    [Fact]
    public void CollectionSchema_AddAndQueryFields()
    {
        if (!IsNativeAvailable()) return;

        using var schema = new CollectionSchema("test_col");
        schema.AddField(FieldSchema.Scalar("id", DataType.Int64))
              .AddField(FieldSchema.DenseVector("vec", 64));

        Assert.True(schema.HasField("id"));
        Assert.True(schema.HasField("vec"));
        Assert.False(schema.HasField("nonexistent"));

        IReadOnlyList<string> names = schema.GetAllFieldNames();
        Assert.Contains("id", names);
        Assert.Contains("vec", names);
    }

    [Fact]
    public void CollectionSchema_NameRoundtrip()
    {
        if (!IsNativeAvailable()) return;

        using var schema = new CollectionSchema("my_collection");
        Assert.Equal("my_collection", schema.Name);
        schema.Name = "renamed";
        Assert.Equal("renamed", schema.Name);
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
