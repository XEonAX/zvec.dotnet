using ZVec;

// ---------------------------------------------------------------------------
// Demonstrate basic zvec.NET usage on a tiny synthetic dataset.
// Run: dotnet run --project examples/BasicExample
// ---------------------------------------------------------------------------

// 1. Initialise
ZVecClient.Initialize(new ZVecConfig
{
    QueryThreadCount = 2,
    OptimizeThreadCount = 1,
}.UseConsoleLogging(LogLevel.Info));

Console.WriteLine($"zvec version: {ZVecClient.Version}");

// 2. Define a schema
using var schema = new CollectionSchema("products");

using var idField = FieldSchema.Scalar("id", DataType.Int64, nullable: false);
using var nameField = FieldSchema.Scalar("name", DataType.String);
using var vecField = FieldSchema.DenseVector("embedding", 8, nullable: false);
using var hnswParams = new HnswIndexParams(MetricType.L2, m: 8, efConstruction: 50);
vecField.SetIndexParams(hnswParams);

schema.AddField(idField)
      .AddField(nameField)
      .AddField(vecField);

// 3. Create and open a collection in a temp directory
string collPath = Path.Combine(Path.GetTempPath(), $"zvec_basic_{Guid.NewGuid():N}");
using var collection = ZVecClient.CreateAndOpen(collPath, schema);
Console.WriteLine($"Collection opened at: {collPath}");

// 4. Insert documents
var rng = new Random(42);
float[] RandomVec() { var v = new float[8]; for (int i = 0; i < 8; i++) v[i] = (float)rng.NextDouble(); return v; }

var docs = Enumerable.Range(1, 10)
    .Select(i => new Document()
        .Set("id", (long)i)
        .Set("name", $"Product {i}")
        .SetVector("embedding", RandomVec()))
    .ToList();

BulkWriteResult insertResult = collection.Insert(docs);
Console.WriteLine($"Inserted: {insertResult.SuccessCount} docs, {insertResult.ErrorCount} errors.");

collection.Flush();
collection.Optimize();

// 5. Query
float[] queryVec = RandomVec();
using var query = new VectorQuery();
query.FieldName = "embedding";
query.TopK = 5;
query.WithVector(queryVec)
     .WithOutputFields(["id", "name"]);

IReadOnlyList<Document> results = collection.Query(query);
Console.WriteLine($"\nTop {results.Count} results:");
foreach (Document doc in results)
{
    Console.WriteLine($"  id={doc.GetInt64("id")}  name={doc.GetString("name")}  score={doc.Score:F4}");
    doc.Dispose();
}

// 6. Stats
using CollectionStats stats = collection.GetStats();
Console.WriteLine($"\nDoc count: {stats.DocCount}");

// 7. Cleanup
foreach (var d in docs) d.Dispose();
ZVecClient.Shutdown();
Console.WriteLine("Done.");
