using ZVec;
using ZVec.Native;
using Xunit;

namespace ZVec.Integration.Tests;

/// <summary>
/// End-to-end integration tests.  These require the native library to be built
/// and accessible at runtime.  Set ZVEC_NATIVE_AVAILABLE=1 to opt-in.
/// </summary>
[Trait("Category", "Integration")]
public class CollectionIntegrationTests : IDisposable
{
    private readonly string _tempDir;

    public CollectionIntegrationTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"zvec_test_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    [Fact]
    public void CreateOpenInsertQuery_HappyPath()
    {
        if (!IsIntegrationEnabled()) return;

        ZVecClient.Initialize();
        try
        {
            using var schema = new CollectionSchema("items");

            using var idField = FieldSchema.Scalar("id", DataType.Int64, nullable: false);
            using var vecField = FieldSchema.DenseVector("embedding", 4, nullable: false);

            using var hnswParams = new HnswIndexParams(MetricType.L2, m: 8, efConstruction: 50);
            vecField.SetIndexParams(hnswParams);

            schema.AddField(idField).AddField(vecField);

            string collectionPath = Path.Combine(_tempDir, "items");
            using var collection = ZVecClient.CreateAndOpen(collectionPath, schema);

            // Insert two documents
            using var doc1 = new Document()
                .Set("id", 1L)
                .SetVector("embedding", [0.1f, 0.2f, 0.3f, 0.4f]);
            using var doc2 = new Document()
                .Set("id", 2L)
                .SetVector("embedding", [0.9f, 0.8f, 0.7f, 0.6f]);

            BulkWriteResult result = collection.Insert([doc1, doc2]);
            Assert.Equal(2u, result.SuccessCount);
            Assert.Equal(0u, result.ErrorCount);

            collection.Flush();

            // Query
            using var query = new VectorQuery();
            query.FieldName = "embedding";
            query.TopK = 2;
            query.WithVector([0.1f, 0.2f, 0.3f, 0.4f]);

            IReadOnlyList<Document> results = collection.Query(query);
            Assert.Equal(2, results.Count);

            foreach (var doc in results)
                doc.Dispose();
        }
        finally
        {
            ZVecClient.Shutdown();
        }
    }

    private static bool IsIntegrationEnabled() =>
        Environment.GetEnvironmentVariable("ZVEC_NATIVE_AVAILABLE") == "1";

    public void Dispose()
    {
        try { Directory.Delete(_tempDir, recursive: true); } catch { /* best effort */ }
    }
}
