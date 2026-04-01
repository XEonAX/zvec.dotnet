# zvec.NET

Idiomatic .NET bindings for [zvec](https://github.com/alibaba/proximabilin) — Alibaba's embedded vector database library.

[![NuGet](https://img.shields.io/nuget/v/ZVec.svg)](https://www.nuget.org/packages/ZVec)
[![Build](https://github.com/YOUR_ORG/zvec.dotnet/actions/workflows/ci.yml/badge.svg)](https://github.com/YOUR_ORG/zvec.dotnet/actions)
[![License](https://img.shields.io/badge/license-Apache--2.0-blue.svg)](LICENSE)

---

## Features

- Full coverage of the zvec C API via safe, idiomatic C# wrappers
- `IDisposable`/`SafeHandle`-based resource management — no manual pointer cleanup
- `ReadOnlySpan<float>` API for zero-copy vector insertion and querying
- Schema builder with dense vector, sparse vector, and scalar fields
- HNSW, IVF, Flat, and Inverted index support
- Fluent configuration with structured logging options
- AOT-compatible `[LibraryImport]` P/Invoke (no DllImport legacy)
- Extension interfaces for embedding functions and rerankers

---

## Quick Start

### 1. Install NuGet packages

```shell
dotnet add package ZVec
# Optional: embedding/reranking interfaces
dotnet add package ZVec.Extensions
```

> **Native library required.** See [Building the native library](#building-the-native-library) below.

### 2. Initialize

```csharp
using ZVec;

ZVecClient.Initialize(new ZVecConfig
{
    QueryThreadCount    = 4,
    OptimizeThreadCount = 2,
}.UseConsoleLogging(LogLevel.Info));

Console.WriteLine($"zvec {ZVecClient.Version}");
```

### 3. Define a schema

```csharp
using var schema = new CollectionSchema("products");

using var idField  = FieldSchema.Scalar("id", DataType.Int64, nullable: false);
using var tagField = FieldSchema.Scalar("tag", DataType.String);
using var vecField = FieldSchema.DenseVector("embedding", dimension: 128, nullable: false);
using var hnsw     = new HnswIndexParams(MetricType.InnerProduct, m: 16, efConstruction: 200);
vecField.SetIndexParams(hnsw);

schema.AddField(idField).AddField(tagField).AddField(vecField);
```

### 4. Create a collection and insert documents

```csharp
using var collection = ZVecClient.CreateAndOpen("/data/my-collection", schema);

var doc = new Document()
    .Set("id", 1L)
    .Set("tag", "example")
    .SetVector("embedding", new float[128]); // replace with real vector

collection.Insert(doc);
collection.Flush();
collection.Optimize();
doc.Dispose();
```

### 5. Query

```csharp
float[] queryVector = ...; // your query embedding

using var query = new VectorQuery
{
    FieldName = "embedding",
    TopK      = 10,
};
query.WithVector(queryVector).WithOutputFields(["id", "tag"]);

IReadOnlyList<Document> results = collection.Query(query);
foreach (var result in results)
{
    Console.WriteLine($"id={result.GetInt64("id")}  score={result.Score:F4}");
    result.Dispose();
}
```

### 6. Shut down

```csharp
ZVecClient.Shutdown();
```

---

## Project Structure

```
zvec.dotnet/
├── src/
│   ├── ZVec.Native/          # Low-level LibraryImport P/Invoke declarations
│   ├── ZVec/                 # Idiomatic C# API (SafeHandle, IDisposable, Span<T>)
│   └── ZVec.Extensions/      # IDenseEmbeddingFunction, ISparseEmbeddingFunction, IRerankFunction
├── tests/
│   ├── ZVec.Native.Tests/    # Raw P/Invoke smoke tests
│   ├── ZVec.Tests/           # Unit tests (no native lib required)
│   └── ZVec.Integration.Tests/ # End-to-end tests (requires native lib)
├── examples/
│   ├── BasicExample/         # Insert + query walkthrough
│   └── AdvancedExample/      # Group-by query, index management, reranker interface
├── native/                   # Native build scripts
│   ├── build.sh              # Linux / macOS build
│   └── build.ps1             # Windows build
└── scripts/
    └── regenerate-bindings.sh # Regenerate ZVecNative.cs via ClangSharp
```

---

## Building the Native Library

The NuGet package includes prebuilt native binaries for all supported platforms.
If you need to build from source:

```shell
# Clone the zvec source alongside this repository
git clone https://github.com/alibaba/proximabilin.git ../zvec

# Build the native shared library (Linux / macOS)
./native/build.sh ../zvec
```

See [native/README.md](native/README.md) for full details, including Windows and cross-compilation instructions.

---

## Supported Platforms

| Platform | Architecture | Status |
|---|---|---|
| Linux | x64 | ✅ |
| Linux | arm64 | ✅ |
| macOS | x64 (Intel) | ✅ |
| macOS | arm64 (Apple Silicon) | ✅ |
| Windows | x64 | ✅ |

---

## Examples

See the [`examples/`](examples/) directory:

- [BasicExample/Program.cs](examples/BasicExample/Program.cs) — schema definition, document insert, vector query, stats
- [AdvancedExample/Program.cs](examples/AdvancedExample/Program.cs) — group-by query, index management, upsert, reranker interface

---

## API Reference

| Class | Description |
|---|---|
| `ZVecClient` | Static initialisation, version, factory for `Collection` |
| `ZVecConfig` | Thread counts, memory limits, logging settings |
| `Collection` | Insert/Update/Upsert/Delete/Query/Fetch + DDL |
| `Document` | Fluent field getter/setter with typed accessors |
| `CollectionSchema` / `FieldSchema` | Schema definition |
| `HnswIndexParams` / `IvfIndexParams` / `FlatIndexParams` | Index configuration |
| `VectorQuery` / `HnswQueryParams` / `IvfQueryParams` / `FlatQueryParams` | Query configuration |
| `GroupByVectorQuery` | Group-by ANN query (group count + per-group topk) |
| `CollectionOptions` | mmap, buffer size, read-only mode |
| `CollectionStats` | Doc count, index completeness |
| `ZVecException` | Typed exception carrying `ZVecErrorCode` |

---

## License

Apache 2.0 — see [LICENSE](LICENSE).
