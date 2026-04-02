using System.Diagnostics;
using ZVec;
using ZVec.Extensions;
// ---------------------------------------------------------------------------
// Advanced zvec.NET example.
//
// Demonstrates:
//   • Multi-category dataset with a text "category" field
//   • GroupByVectorQuery construction (group-by field, group count, group topk)
//   • Index management: DropIndex and CreateIndex with different params
//   • CollectionStats inspection
//   • IRerankFunction interface usage (stub implementation)
//   • Upsert and filter-based delete
//
// Run: dotnet run --project examples/AdvancedExample
// ---------------------------------------------------------------------------

// ─── Configuration ───────────────────────────────────────────────────────────
ZVecClient.Initialize(new ZVecConfig
{
    QueryThreadCount = 2,
    OptimizeThreadCount = 1,
}.UseConsoleLogging(LogLevel.Info));

Console.WriteLine($"zvec {ZVecClient.Version}");

// ─── Schema ──────────────────────────────────────────────────────────────────
const int Dim = 16;

using var schema = new CollectionSchema("articles");

using var idField       = FieldSchema.Scalar("id", DataType.Int64, nullable: false);
using var titleField    = FieldSchema.Scalar("title", DataType.String);
using var categoryField = FieldSchema.Scalar("category", DataType.String);
using var vecField      = FieldSchema.DenseVector("embedding", Dim, nullable: false);
using var hnswParams    = new HnswIndexParams(MetricType.InnerProduct, m: 16, efConstruction: 100);
vecField.SetIndexParams(hnswParams);

schema.AddField(idField)
      .AddField(titleField)
      .AddField(categoryField)
      .AddField(vecField);

// ─── Open collection ─────────────────────────────────────────────────────────
string collPath = Path.Combine(Path.GetTempPath(), $"zvec_adv_{Guid.NewGuid():N}");
using var collection = ZVecClient.CreateAndOpen(collPath, schema);
Console.WriteLine($"Collection: {collPath}\n");

// ─── Insert multi-category data ───────────────────────────────────────────────
var rng = new Random(123);
float[] RandVec() { var v = new float[Dim]; for (int i = 0; i < Dim; i++) v[i] = (float)rng.NextDouble(); return v; }

string[] categories = ["science", "sports", "politics", "technology"];
var docs = Enumerable.Range(1, 40).Select(i =>
    new Document()
        .Set("id", (long)i)
        .Set("title", $"Article {i}")
        .Set("category", categories[i % categories.Length])
        .SetVector("embedding", RandVec()))
    .ToList();

BulkWriteResult insertResult = collection.Insert(docs);
Console.WriteLine($"[INSERT] {insertResult.SuccessCount} docs, {insertResult.ErrorCount} errors");

collection.Flush();
collection.Optimize();

// ─── Standard vector query ────────────────────────────────────────────────────
float[] queryVec = RandVec();

using var stdQuery = new VectorQuery
{
    FieldName = "embedding",
    TopK      = 5,
    Filter    = "category = 'technology'",
};
stdQuery.WithVector(queryVec)
        .WithOutputFields(["id", "title", "category"]);

IReadOnlyList<Document> stdResults = collection.Query(stdQuery);
Console.WriteLine($"\n[QUERY] Top {stdResults.Count} technology articles:");
foreach (var d in stdResults)
    Console.WriteLine($"  id={d.GetInt64("id"):D2}  cat={d.GetString("category"),-12}  score={d.Score:F4}");

// ─── GroupByVectorQuery demo ──────────────────────────────────────────────────
// Build a group-by query: 4 groups (one per category), 2 results per group.
// Note: execution requires native library support for group-by queries.
using var groupByQuery = new GroupByVectorQuery
{
    FieldName        = "embedding",
    GroupByFieldName = "category",
    GroupCount       = (uint)categories.Length,
    GroupTopK        = 2,
};
groupByQuery
    .WithVector(queryVec)
    .WithOutputFields(["id", "title", "category"]);

Console.WriteLine("\n[GROUP-BY] Query built successfully:");
Console.WriteLine($"  Field={groupByQuery.FieldName}  GroupBy={groupByQuery.GroupByFieldName}  GroupCount={groupByQuery.GroupCount}  GroupTopK={groupByQuery.GroupTopK}");

// ─── Upsert ───────────────────────────────────────────────────────────────────
var updated = new Document()
    .Set("id", 1L)
    .Set("title", "Article 1 — Revised")
    .Set("category", "science")
    .SetVector("embedding", RandVec());

BulkWriteResult upsertResult = collection.Upsert(updated);
Console.WriteLine($"\n[UPSERT] {upsertResult.SuccessCount} upserted, {upsertResult.ErrorCount} errors");
updated.Dispose();

// ─── Filter-based delete ──────────────────────────────────────────────────────
collection.DeleteByFilter("id >= 35");
collection.Flush();
Console.WriteLine("[DELETE] removed docs with id >= 35");

// ─── Index management ─────────────────────────────────────────────────────────
// Recreate the vector index with different HNSW parameters.
Console.WriteLine("\n[DDL] Recreating index with tighter ef_construction...");
collection.DropIndex("embedding");
using var newHnsw = new HnswIndexParams(MetricType.InnerProduct, m: 8, efConstruction: 50);
collection.CreateIndex("embedding", newHnsw);
Console.WriteLine("[DDL] Index recreated.");

// ─── Stats ────────────────────────────────────────────────────────────────────
using CollectionStats stats = collection.GetStats();
Console.WriteLine($"\n[STATS] DocCount={stats.DocCount}  IndexCount={stats.IndexCount}");
for (nuint i = 0; i < stats.IndexCount; i++)
    Console.WriteLine($"        index[{i}]: {stats.GetIndexName(i)}  completeness={stats.GetIndexCompleteness(i):P0}");

// ─── IRerankFunction demo (stub) ──────────────────────────────────────────────
IRerankFunction reranker = new ByScoreReranker();
IReadOnlyList<RankedDocument> reranked = await reranker.RerankAsync("latest technology", stdResults);
Console.WriteLine($"\n[RERANK] Top result: '{reranked[0].Document.GetString("title")}'  score={reranked[0].Score:F4}");
foreach (var rd in reranked) rd.Document.Dispose();

// ─── Cleanup ──────────────────────────────────────────────────────────────────
foreach (var d in docs) d.Dispose();
ZVecClient.Shutdown();
Console.WriteLine("\nDone.");

// ─── Stub reranker (passes ANN scores through unchanged) ─────────────────────
internal sealed class ByScoreReranker : IRerankFunction
{
    public ValueTask<IReadOnlyList<RankedDocument>> RerankAsync(
        string query,
        IReadOnlyList<Document> candidates,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<RankedDocument> result = candidates
            .Select(d => new RankedDocument(d, d.Score))
            .OrderByDescending(r => r.Score)
            .ToList();
        return ValueTask.FromResult(result);
    }
}

