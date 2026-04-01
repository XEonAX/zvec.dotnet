# ZVec .NET Wrapper — Implementation Plan

## 1. Overview

This document describes the plan for creating **ZVec.NET**, a .NET wrapper for the [zvec](https://github.com/alibaba/zvec) embedded vector database. The wrapper follows a two-layer architecture mirroring the Python SDK:

```
┌─────────────────────────────────────────────────────┐
│  Layer 2: High-Level C# API (user-facing)           │
│  ZVec.Collection, Doc, Schema, VectorQuery          │
│  Idiomatic C#: IDisposable, LINQ-friendly, async    │
└──────────────┬──────────────────────────────────────┘
               │
┌──────────────▼──────────────────────────────────────┐
│  Layer 1: Raw P/Invoke Bindings (auto-generated)    │
│  ZVec.Native — 1:1 mapping of c_api.h via           │
│  ClangSharp auto-generation                         │
└──────────────┬──────────────────────────────────────┘
               │ LoadLibrary / P/Invoke
┌──────────────▼──────────────────────────────────────┐
│  Native shared library (libzvec.so / zvec.dll /     │
│  libzvec.dylib) built from zvec C binding           │
└─────────────────────────────────────────────────────┘
```

---

## 2. Repository Structure

```
zvec.dotnet/
├── docs/
│   └── PLAN.md                          # This file
├── native/
│   ├── build.sh                         # Script to build native lib from zvec source
│   ├── build.ps1                        # Windows build script
│   └── README.md                        # How to build the native library
├── src/
│   ├── ZVec.Native/                     # Layer 1: Auto-generated P/Invoke
│   │   ├── ZVec.Native.csproj
│   │   ├── Generated/                   # ClangSharp output (checked in)
│   │   │   └── ZVecNative.cs            # Auto-generated bindings
│   │   ├── NativeLibraryLoader.cs       # Cross-platform native lib resolution
│   │   └── README.md                    # How to regenerate bindings
│   │
│   ├── ZVec/                            # Layer 2: Idiomatic C# API
│   │   ├── ZVec.csproj
│   │   ├── ZVecClient.cs               # Init / shutdown lifecycle
│   │   ├── Collection.cs               # Main collection class
│   │   ├── Document.cs                 # Document model
│   │   ├── Schema/
│   │   │   ├── CollectionSchema.cs
│   │   │   ├── FieldSchema.cs
│   │   │   └── VectorSchema.cs
│   │   ├── Index/
│   │   │   ├── IndexParams.cs          # Base + HNSW/IVF/Flat/Invert
│   │   │   └── IndexType.cs
│   │   ├── Query/
│   │   │   ├── VectorQuery.cs
│   │   │   ├── GroupByVectorQuery.cs
│   │   │   └── QueryParams.cs          # HNSW/IVF/Flat query params
│   │   ├── Options/
│   │   │   ├── CollectionOptions.cs
│   │   │   └── ConfigData.cs
│   │   ├── Enums/
│   │   │   ├── DataType.cs
│   │   │   ├── MetricType.cs
│   │   │   ├── QuantizeType.cs
│   │   │   ├── LogLevel.cs
│   │   │   └── ErrorCode.cs
│   │   ├── Stats/
│   │   │   └── CollectionStats.cs
│   │   ├── Exceptions/
│   │   │   └── ZVecException.cs
│   │   └── Internal/
│   │       ├── SafeHandles.cs          # SafeHandle subclasses for all opaque ptrs
│   │       └── MarshalHelper.cs        # Common marshalling utilities
│   │
│   └── ZVec.Extensions/                # Optional: embedding/reranker protocols
│       ├── ZVec.Extensions.csproj
│       ├── IDenseEmbeddingFunction.cs
│       ├── ISparseEmbeddingFunction.cs
│       └── IRerankFunction.cs
│
├── tests/
│   ├── ZVec.Native.Tests/
│   │   ├── ZVec.Native.Tests.csproj
│   │   └── NativeApiTests.cs           # Raw P/Invoke smoke tests
│   ├── ZVec.Tests/
│   │   ├── ZVec.Tests.csproj
│   │   ├── CollectionTests.cs
│   │   ├── DocumentTests.cs
│   │   ├── SchemaTests.cs
│   │   └── QueryTests.cs
│   └── ZVec.Integration.Tests/
│       ├── ZVec.Integration.Tests.csproj
│       └── EndToEndTests.cs
│
├── examples/
│   ├── BasicExample/
│   │   ├── BasicExample.csproj
│   │   └── Program.cs
│   └── AdvancedExample/
│       ├── AdvancedExample.csproj
│       └── Program.cs
│
├── zvec.dotnet.sln
├── Directory.Build.props               # Shared build properties
├── .editorconfig
├── README.md
├── LICENSE
└── .gitignore
```

---

## 3. Layer 1: Raw P/Invoke Bindings via ClangSharp

### 3.1 What is ClangSharp?

[ClangSharp](https://github.com/dotnet/ClangSharp) is an official .NET Foundation tool that parses C/C++ headers using libclang and auto-generates C# P/Invoke bindings. It handles:

- All struct layouts (including unions)
- Function signatures with correct marshalling attributes
- `#define` constants → C# `const` fields
- Enum definitions
- Pointer types → `IntPtr` or typed pointers

### 3.2 Generation Command

```bash
# Install ClangSharpPInvokeGenerator
dotnet tool install --global ClangSharpPInvokeGenerator

# Generate bindings from c_api.h
ClangSharpPInvokeGenerator \
  --file /path/to/zvec/src/include/zvec/c_api.h \
  --namespace ZVec.Native \
  --libraryPath zvec \
  --methodClassName ZVecNative \
  --output ./src/ZVec.Native/Generated/ZVecNative.cs \
  --config \
    generate-file-scoped-namespaces \
    generate-helper-types \
    generate-macro-bindings \
    generate-library-import \
    compatible-codegen \
    unix-types \
  --define ZVEC_USE_SHARED \
  --traverse /path/to/zvec/src/include/zvec/c_api.h \
  --with-type ZVecDataType=uint \
  --with-type ZVecIndexType=uint \
  --with-type ZVecMetricType=uint \
  --with-type ZVecQuantizeType=uint
```

### 3.3 What ClangSharp Will Auto-Generate

From the 3,200+ line `c_api.h`, ClangSharp will produce:

| C API Element | C# Generated Output |
|---|---|
| `typedef enum { ZVEC_OK = 0, ... } ZVecErrorCode;` | `public enum ZVecErrorCode : int { ... }` |
| `#define ZVEC_DATA_TYPE_STRING 2` | `public const uint ZVEC_DATA_TYPE_STRING = 2;` |
| `typedef struct ZVecCollection ZVecCollection;` | `public partial struct ZVecCollection { }` (opaque) |
| `typedef struct { const char *data; size_t length; } ZVecStringView;` | `public partial struct ZVecStringView { public byte* data; public nuint length; }` |
| `typedef union { bool bool_value; ... } ZVecFieldValue;` | `[StructLayout(LayoutKind.Explicit)] public partial struct ZVecFieldValue { ... }` |
| `ZVEC_EXPORT ZVecErrorCode ZVEC_CALL zvec_collection_create_and_open(...)` | `[LibraryImport("zvec")] public static partial ZVecErrorCode zvec_collection_create_and_open(...)` |

### 3.4 Post-Generation Manual Fixes

ClangSharp output will need minor adjustments:

1. **Native library name resolution**: the `LibraryImport` library name needs to match the runtime's naming convention (`zvec` → resolves to `zvec.dll`, `libzvec.so`, `libzvec.dylib`)
2. **`bool` marshalling**: `LibraryImport` source generator handles `[MarshalAs(UnmanagedType.U1)]` automatically for C `bool` params, but verify the generated output
3. **String marshalling**: `const char*` return values that are library-owned should use `IntPtr` + manual `Marshal.PtrToStringUTF8()`, not auto-marshalled `string`. Use `[MarshalUsing(typeof(Utf8StringMarshaller))]` only for caller-owned strings
4. **Callback/delegate signatures**: if any are added in the future — `LibraryImport` supports `[UnmanagedCallersOnly]` delegates
5. **Conditional platform defines**: `ZVEC_CALL` is `__cdecl` — default on .NET, no annotation needed

### 3.5 Regeneration Script

Create `scripts/regenerate-bindings.sh`:

```bash
#!/bin/bash
# Regenerate P/Invoke bindings from c_api.h
# Prerequisites: dotnet tool install --global ClangSharpPInvokeGenerator

ZVEC_SOURCE="${1:-../../zvec}"
HEADER="$ZVEC_SOURCE/src/include/zvec/c_api.h"
OUTPUT="./src/ZVec.Native/Generated/ZVecNative.cs"

ClangSharpPInvokeGenerator \
  --file "$HEADER" \
  --namespace ZVec.Native \
  --libraryPath zvec \
  --methodClassName ZVecNative \
  --output "$OUTPUT" \
  --config generate-file-scoped-namespaces generate-helper-types \
           generate-macro-bindings generate-library-import compatible-codegen \
  --define ZVEC_USE_SHARED \
  --traverse "$HEADER"

echo "Generated: $OUTPUT"
```

The generated file is **checked into source control** — this ensures consumers don't need ClangSharp installed. Regeneration is only needed when `c_api.h` changes.

---

## 4. Layer 2: Idiomatic C# API

### 4.1 Design Principles

| Principle | Implementation |
|---|---|
| **IDisposable everywhere** | All opaque pointer wrappers implement `IDisposable` via `SafeHandle` |
| **Exception-based errors** | Every `ZVecErrorCode != ZVEC_OK` throws `ZVecException` |
| **Nullable reference types** | Project uses `<Nullable>enable</Nullable>` |
| **Memory safety** | `SafeHandle` prevents double-free, prevents use-after-dispose |
| **Familiar .NET patterns** | Builder-like fluent APIs, `IEnumerable<Doc>` results |
| **Span/Memory for vectors** | `ReadOnlySpan<float>`, `ReadOnlyMemory<float>` for zero-copy vector passing |
| **Target frameworks** | `net8.0` minimum (LTS), consider `net9.0` |

### 4.2 SafeHandle Subclasses

Every opaque C pointer gets a `SafeHandle` to ensure deterministic cleanup:

```csharp
// Internal/SafeHandles.cs

internal sealed class SafeCollectionHandle : SafeHandleZeroOrMinusOneIsInvalid
{
    private SafeCollectionHandle() : base(ownsHandle: true) { }

    protected override bool ReleaseHandle()
    {
        ZVecNative.zvec_collection_close(handle);
        return true;
    }
}

internal sealed class SafeDocHandle : SafeHandleZeroOrMinusOneIsInvalid
{
    private SafeDocHandle() : base(ownsHandle: true) { }

    protected override bool ReleaseHandle()
    {
        ZVecNative.zvec_doc_destroy(handle);
        return true;
    }
}

internal sealed class SafeSchemaHandle : SafeHandleZeroOrMinusOneIsInvalid { ... }
internal sealed class SafeFieldSchemaHandle : SafeHandleZeroOrMinusOneIsInvalid { ... }
internal sealed class SafeIndexParamsHandle : SafeHandleZeroOrMinusOneIsInvalid { ... }
internal sealed class SafeVectorQueryHandle : SafeHandleZeroOrMinusOneIsInvalid { ... }
internal sealed class SafeCollectionOptionsHandle : SafeHandleZeroOrMinusOneIsInvalid { ... }
internal sealed class SafeConfigDataHandle : SafeHandleZeroOrMinusOneIsInvalid { ... }
internal sealed class SafeLogConfigHandle : SafeHandleZeroOrMinusOneIsInvalid { ... }
internal sealed class SafeHnswQueryParamsHandle : SafeHandleZeroOrMinusOneIsInvalid { ... }
internal sealed class SafeIVFQueryParamsHandle : SafeHandleZeroOrMinusOneIsInvalid { ... }
internal sealed class SafeFlatQueryParamsHandle : SafeHandleZeroOrMinusOneIsInvalid { ... }
internal sealed class SafeCollectionStatsHandle : SafeHandleZeroOrMinusOneIsInvalid { ... }
internal sealed class SafeGroupByVectorQueryHandle : SafeHandleZeroOrMinusOneIsInvalid { ... }
```

### 4.3 Enum Mappings

```csharp
// Map from C #define constants to proper C# enums

public enum DataType : uint
{
    Undefined = 0,
    Binary = 1, String = 2, Bool = 3,
    Int32 = 4, Int64 = 5, Uint32 = 6, Uint64 = 7,
    Float = 8, Double = 9,
    // Dense vectors
    VectorBinary32 = 20, VectorBinary64 = 21,
    VectorFp16 = 22, VectorFp32 = 23, VectorFp64 = 24,
    VectorInt4 = 25, VectorInt8 = 26, VectorInt16 = 27,
    // Sparse vectors
    SparseVectorFp16 = 30, SparseVectorFp32 = 31,
    // Arrays
    ArrayBinary = 40, ArrayString = 41, ArrayBool = 42,
    ArrayInt32 = 43, ArrayInt64 = 44, ArrayUint32 = 45,
    ArrayUint64 = 46, ArrayFloat = 47, ArrayDouble = 48
}

public enum IndexType : uint { Undefined = 0, Hnsw = 1, Ivf = 2, Flat = 3, Invert = 10 }
public enum MetricType : uint { Undefined = 0, L2 = 1, InnerProduct = 2, Cosine = 3, MipsL2 = 4 }
public enum QuantizeType : uint { Undefined = 0, Fp16 = 1, Int8 = 2, Int4 = 3 }
public enum LogLevel { Debug = 0, Info = 1, Warn = 2, Error = 3, Fatal = 4 }
public enum ErrorCode { Ok = 0, NotFound = 1, AlreadyExists = 2, ... }
```

### 4.4 Core Classes — Public API Surface

#### 4.4.1 ZVecClient (Lifecycle)

```csharp
/// <summary>Global initialization and shutdown.</summary>
public sealed class ZVecClient : IDisposable
{
    public ZVecClient(ZVecConfig? config = null);              // calls zvec_initialize
    public void Dispose();                                      // calls zvec_shutdown

    public static string Version { get; }                       // zvec_get_version
    public static bool CheckVersion(int major, int minor, int patch);

    public Collection CreateAndOpen(string path, CollectionSchema schema,
                                    CollectionOptions? options = null);
    public Collection Open(string path, CollectionOptions? options = null);

    public static bool IsInitialized { get; }
}

public sealed class ZVecConfig
{
    public LogLevel? LogLevel { get; set; }
    public LogType? LogType { get; set; }
    public string? LogDir { get; set; }
    public string? LogBasename { get; set; }
    public uint? LogFileSizeMb { get; set; }
    public uint? LogOverdueDays { get; set; }
    public uint? QueryThreads { get; set; }
    public uint? OptimizeThreads { get; set; }
    public ulong? MemoryLimitBytes { get; set; }
    public float? InvertToForwardScanRatio { get; set; }
    public float? BruteForceByKeysRatio { get; set; }
}
```

#### 4.4.2 CollectionSchema / FieldSchema

```csharp
public sealed class FieldSchema
{
    public string Name { get; }
    public DataType DataType { get; }
    public bool Nullable { get; }
    public uint Dimension { get; }                // 0 for scalar fields
    public IndexParams? IndexParams { get; }

    public FieldSchema(string name, DataType dataType,
                       bool nullable = false, uint dimension = 0);
    public bool IsVectorField { get; }
    public bool IsDenseVector { get; }
    public bool IsSparseVector { get; }
    public bool IsArrayType { get; }
}

/// <summary>Convenience subclass for vector fields.</summary>
public sealed class VectorSchema : FieldSchema
{
    public VectorSchema(string name, DataType dataType, uint dimension,
                        IndexParams? indexParams = null);
}

public sealed class CollectionSchema
{
    public string Name { get; }
    public IReadOnlyList<FieldSchema> Fields { get; }

    public CollectionSchema(string name);
    public CollectionSchema AddField(FieldSchema field);       // fluent
    public CollectionSchema AddField(VectorSchema vector);     // fluent
    public bool HasField(string name);
    public FieldSchema? GetField(string name);
    public void Validate();   // throws ZVecException on invalid schema
}
```

#### 4.4.3 IndexParams

```csharp
public abstract class IndexParams
{
    public IndexType Type { get; }
    public MetricType Metric { get; set; }
    public QuantizeType Quantize { get; set; }
}

public sealed class HnswIndexParams : IndexParams
{
    public int M { get; set; } = 16;
    public int EfConstruction { get; set; } = 200;
}

public sealed class IvfIndexParams : IndexParams
{
    public int NList { get; set; } = 100;
    public int NIters { get; set; } = 10;
    public bool UseSoar { get; set; }
}

public sealed class FlatIndexParams : IndexParams { }

public sealed class InvertIndexParams : IndexParams
{
    public bool EnableRangeOptimization { get; set; }
    public bool EnableExtendedWildcard { get; set; }
}
```

#### 4.4.4 Document

```csharp
public sealed class Document
{
    public string? PrimaryKey { get; set; }
    public ulong DocId { get; }
    public float Score { get; }

    // Field access
    public Document SetField(string name, object value);                  // fluent
    public Document SetVector(string name, ReadOnlySpan<float> vector);   // fluent
    public Document SetVector(string name, ReadOnlySpan<byte> vector);    // for int8/binary
    public Document SetSparseVector(string name, IDictionary<uint, float> sparse);
    public Document SetNull(string name);

    public T GetField<T>(string name);
    public ReadOnlySpan<float> GetVector(string name);
    public bool HasField(string name);
    public bool IsFieldNull(string name);
    public IReadOnlyList<string> FieldNames { get; }

    // Serialization
    public byte[] Serialize();
    public static Document Deserialize(ReadOnlySpan<byte> data);
}
```

#### 4.4.5 Collection

```csharp
public sealed class Collection : IDisposable
{
    // Properties
    public CollectionSchema Schema { get; }
    public CollectionOptions Options { get; }
    public CollectionStats Stats { get; }

    // DML
    public WriteResult Insert(Document doc);
    public WriteResult Insert(IEnumerable<Document> docs);
    public WriteResult Update(Document doc);
    public WriteResult Update(IEnumerable<Document> docs);
    public WriteResult Upsert(Document doc);
    public WriteResult Upsert(IEnumerable<Document> docs);
    public WriteResult Delete(params string[] primaryKeys);
    public int DeleteByFilter(string filterExpression);

    // DQL
    public IReadOnlyList<Document> Query(VectorQuery query);
    public IReadOnlyList<Document> Fetch(params string[] primaryKeys);

    // DDL
    public void CreateIndex(string fieldName, IndexParams indexParams);
    public void DropIndex(string fieldName);
    public void AddColumn(FieldSchema field, string? defaultExpression = null);
    public void DropColumn(string columnName);
    public void AlterColumn(string columnName, string? newName = null,
                            FieldSchema? newSchema = null);

    // Maintenance
    public void Flush();
    public void Optimize();
    public void Destroy();
    public void Dispose();     // calls close
}

public sealed class WriteResult
{
    public int SuccessCount { get; }
    public int ErrorCount { get; }
    public IReadOnlyList<WriteItemResult>? DetailedResults { get; }
}
```

#### 4.4.6 Query

```csharp
public sealed class VectorQuery
{
    public string FieldName { get; set; }
    public int TopK { get; set; } = 10;
    public ReadOnlyMemory<float>? QueryVector { get; set; }
    public string? Filter { get; set; }
    public bool IncludeVector { get; set; }
    public bool IncludeDocId { get; set; }
    public IList<string>? OutputFields { get; set; }
    public QueryParams? Params { get; set; }                  // HNSW/IVF/Flat
}

public abstract class QueryParams { }

public sealed class HnswQueryParams : QueryParams
{
    public int Ef { get; set; } = 40;
    public float Radius { get; set; }
    public bool IsLinear { get; set; }
    public bool IsUsingRefiner { get; set; }
}

public sealed class IvfQueryParams : QueryParams
{
    public int NProbe { get; set; } = 10;
    public float ScaleFactor { get; set; } = 10.0f;
    public float Radius { get; set; }
    public bool IsLinear { get; set; }
    public bool IsUsingRefiner { get; set; }
}

public sealed class FlatQueryParams : QueryParams
{
    public float ScaleFactor { get; set; } = 10.0f;
    public float Radius { get; set; }
    public bool IsLinear { get; set; }
    public bool IsUsingRefiner { get; set; }
}
```

#### 4.4.7 Options

```csharp
public sealed class CollectionOptions
{
    public bool? EnableMmap { get; set; }
    public ulong? MaxBufferSize { get; set; }
    public bool? ReadOnly { get; set; }
    public ulong? MaxDocCountPerSegment { get; set; }
}
```

#### 4.4.8 Exception

```csharp
public class ZVecException : Exception
{
    public ErrorCode Code { get; }
    public string? NativeFile { get; }
    public int? NativeLine { get; }
    public string? NativeFunction { get; }

    internal static void ThrowIfError(ZVecErrorCode code);
    internal static void ThrowIfError(ZVecErrorCode code, string context);
}
```

---

## 5. Native Library Loading Strategy

### 5.1 NuGet Runtime Packages

Follow the standard .NET native library packaging pattern:

```
ZVec.Native.nupkg
├── lib/net8.0/
│   └── ZVec.Native.dll                    # Managed P/Invoke assembly
├── runtimes/
│   ├── linux-x64/native/libzvec.so
│   ├── linux-arm64/native/libzvec.so
│   ├── osx-x64/native/libzvec.dylib
│   ├── osx-arm64/native/libzvec.dylib
│   └── win-x64/native/zvec.dll
└── ZVec.Native.nuspec
```

### 5.2 NativeLibrary Resolver

Use .NET's `NativeLibrary.SetDllImportResolver` for custom resolution:

```csharp
internal static class NativeLibraryLoader
{
    static NativeLibraryLoader()
    {
        NativeLibrary.SetDllImportResolver(
            typeof(NativeLibraryLoader).Assembly,
            DllImportResolver);
    }

    private static IntPtr DllImportResolver(string libraryName,
        Assembly assembly, DllImportSearchPath? searchPath)
    {
        if (libraryName == "zvec")
        {
            // Attempts: runtimes/<rid>/native/, then system paths
            if (NativeLibrary.TryLoad("zvec", assembly, searchPath, out var handle))
                return handle;

            // Fallback: environment variable ZVEC_NATIVE_PATH
            var envPath = Environment.GetEnvironmentVariable("ZVEC_NATIVE_PATH");
            if (envPath != null)
                return NativeLibrary.Load(Path.Combine(envPath, GetPlatformLibName()));
        }
        return IntPtr.Zero;
    }

    private static string GetPlatformLibName() =>
        RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? "zvec.dll" :
        RuntimeInformation.IsOSPlatform(OSPlatform.OSX)     ? "libzvec.dylib" :
                                                               "libzvec.so";
}
```

---

## 6. Building the Native Library

### 6.1 From zvec Source

```bash
# Clone zvec
git clone https://github.com/alibaba/zvec.git
cd zvec

# Build shared library with C bindings enabled
mkdir build && cd build
cmake .. \
  -DCMAKE_BUILD_TYPE=Release \
  -DBUILD_SHARED_LIBS=ON \
  -DBUILD_C_BINDINGS=ON \
  -DBUILD_PYTHON_BINDINGS=OFF \
  -DBUILD_TOOLS=OFF

cmake --build . --config Release --parallel
```

Output: `libzvec.so` / `libzvec.dylib` / `zvec.dll`

### 6.2 CI Matrix

Build the native library for each target platform in CI:

| Platform | Runner | Output |
|---|---|---|
| linux-x64 | ubuntu-latest | `libzvec.so` |
| linux-arm64 | ubuntu-latest (QEMU/arm64) | `libzvec.so` |
| osx-x64 | macos-13 | `libzvec.dylib` |
| osx-arm64 | macos-14 | `libzvec.dylib` |
| win-x64 | windows-latest | `zvec.dll` |

---

## 7. Implementation Phases

### Phase 1: Foundation (Week 1-2)

| Task | Details |
|---|---|
| **1.1** Set up solution structure | Create `zvec.dotnet.sln`, all `.csproj` files, `Directory.Build.props` |
| **1.2** Auto-generate P/Invoke bindings | Install ClangSharp,  run generation, fix up output, commit |
| **1.3** Build native library | Write build scripts for Linux/macOS/Windows, validate shared lib loads |
| **1.4** Native library loader | Implement `NativeLibraryLoader.cs` with platform detection |
| **1.5** SafeHandle classes | Implement all `SafeHandle` subclasses per opaque pointer type |
| **1.6** Smoke test | P/Invoke `zvec_get_version()`, `zvec_initialize()`, `zvec_shutdown()` |

### Phase 2: Core Types (Week 3-4)

| Task | Details |
|---|---|
| **2.1** Enums | All C# enum types mirroring C `#define` constants |
| **2.2** ZVecException | Error propagation with `zvec_get_last_error_details` |
| **2.3** ZVecConfig + ZVecClient | Initialization lifecycle, log config, threading config |
| **2.4** FieldSchema / VectorSchema | Schema definition classes with validation |
| **2.5** CollectionSchema | Schema builder with fluent API |
| **2.6** IndexParams hierarchy | HNSW, IVF, Flat, Invert parameter classes |
| **2.7** CollectionOptions | Collection open/create options |
| **2.8** Unit tests for types | Schema validation, enum mapping, config serialization |

### Phase 3: Collection & Documents (Week 5-6)

| Task | Details |
|---|---|
| **3.1** Document class | Field get/set, vector support, Span-based API |
| **3.2** Document marshalling | Convert between C# `Document` and native `ZVecDoc*` |
| **3.3** Collection.CreateAndOpen/Open/Close | Lifecycle management |
| **3.4** Collection.Insert/Update/Upsert/Delete | DML operations with batch support |
| **3.5** Collection.Fetch | Retrieve documents by primary key |
| **3.6** WriteResult | Success/error counts + per-doc detailed results |
| **3.7** Integration tests | Full CRUD cycle tests |

### Phase 4: Query & Index (Week 7-8)

| Task | Details |
|---|---|
| **4.1** VectorQuery | Query builder with vector data, filter, output fields |
| **4.2** QueryParams (HNSW/IVF/Flat) | Query parameter classes |
| **4.3** Collection.Query | Execute vector similarity search |
| **4.4** GroupByVectorQuery | Group-by query support |
| **4.5** Collection.CreateIndex/DropIndex | Index management |
| **4.6** DDL operations | AddColumn, DropColumn, AlterColumn |
| **4.7** CollectionStats | Statistics retrieval |
| **4.8** End-to-end query tests | Insert vectors → query → verify results |

### Phase 5: Polish & Package (Week 9-10)

| Task | Details |
|---|---|
| **5.1** XML documentation | Full XML doc comments on all public APIs |
| **5.2** NuGet packaging | Build multi-platform NuGet with native runtimes |
| **5.3** CI/CD pipeline | GitHub Actions: build native → generate bindings → test → pack |
| **5.4** Examples | Basic and advanced usage examples |
| **5.5** README | Getting started, API reference links, building from source |
| **5.6** Extensions project | `IDenseEmbeddingFunction`, `ISparseEmbeddingFunction`, `IRerankFunction` interfaces |
| **5.7** Performance benchmarks | BenchmarkDotNet suite for insert/query throughput |

---

## 8. C API ↔ C# Mapping Reference

### 8.1 Complete Function Mapping (150+ functions)

#### Version & Lifecycle

| C API | C# Method |
|---|---|
| `zvec_get_version()` | `ZVecClient.Version` |
| `zvec_get_version_major/minor/patch()` | `ZVecClient.VersionMajor/Minor/Patch` |
| `zvec_check_version(M,m,p)` | `ZVecClient.CheckVersion(M,m,p)` |
| `zvec_initialize(config)` | `new ZVecClient(config)` |
| `zvec_shutdown()` | `ZVecClient.Dispose()` |
| `zvec_is_initialized()` | `ZVecClient.IsInitialized` |

#### Error Handling

| C API | C# Mechanism |
|---|---|
| `zvec_get_last_error()` | Internal — feeds `ZVecException.Message` |
| `zvec_get_last_error_details()` | Internal — feeds `ZVecException` properties |
| `zvec_clear_error()` | Internal — called after error retrieval |

#### Configuration

| C API | C# |
|---|---|
| `zvec_config_data_create/destroy()` | `ZVecConfig` class (auto-marshalled) |
| `zvec_config_log_create_console/file()` | `ZVecConfig.LogType`, `ZVecConfig.LogLevel`, etc. |
| `zvec_config_data_set_memory_limit()` | `ZVecConfig.MemoryLimitBytes` |
| `zvec_config_data_set_query_thread_count()` | `ZVecConfig.QueryThreads` |
| `zvec_config_data_set_optimize_thread_count()` | `ZVecConfig.OptimizeThreads` |
| `zvec_config_data_set_*_ratio()` | `ZVecConfig.*Ratio` properties |

#### Collection Management

| C API | C# |
|---|---|
| `zvec_collection_create_and_open()` | `ZVecClient.CreateAndOpen()` |
| `zvec_collection_open()` | `ZVecClient.Open()` |
| `zvec_collection_close()` | `Collection.Dispose()` |
| `zvec_collection_destroy()` | `Collection.Destroy()` |
| `zvec_collection_flush()` | `Collection.Flush()` |
| `zvec_collection_optimize()` | `Collection.Optimize()` |
| `zvec_collection_get_schema()` | `Collection.Schema` |
| `zvec_collection_get_options()` | `Collection.Options` |
| `zvec_collection_get_stats()` | `Collection.Stats` |

#### DML

| C API | C# |
|---|---|
| `zvec_collection_insert()` | `Collection.Insert(docs)` |
| `zvec_collection_insert_with_results()` | `Collection.Insert(docs)` (with details) |
| `zvec_collection_update()` | `Collection.Update(docs)` |
| `zvec_collection_upsert()` | `Collection.Upsert(docs)` |
| `zvec_collection_delete()` | `Collection.Delete(pks)` |
| `zvec_collection_delete_by_filter()` | `Collection.DeleteByFilter(filter)` |

#### DQL

| C API | C# |
|---|---|
| `zvec_collection_query()` | `Collection.Query(VectorQuery)` |
| `zvec_collection_fetch()` | `Collection.Fetch(pks)` |

#### Schema

| C API | C# |
|---|---|
| `zvec_field_schema_create()` | `new FieldSchema(name, type, nullable, dim)` |
| `zvec_collection_schema_create()` | `new CollectionSchema(name)` |
| `zvec_collection_schema_add_field()` | `CollectionSchema.AddField(field)` |
| `zvec_collection_schema_validate()` | `CollectionSchema.Validate()` |
| 40+ field/schema getters/setters | Corresponding C# properties |

#### Index Parameters

| C API | C# |
|---|---|
| `zvec_index_params_create(HNSW)` | `new HnswIndexParams { M = 16, Ef = 200 }` |
| `zvec_index_params_create(IVF)` | `new IvfIndexParams { NList = 100 }` |
| `zvec_index_params_create(FLAT)` | `new FlatIndexParams()` |
| `zvec_index_params_create(INVERT)` | `new InvertIndexParams()` |
| `zvec_index_params_set_metric_type()` | `IndexParams.Metric` property |
| `zvec_index_params_set_hnsw_params()` | `HnswIndexParams.M`, `.EfConstruction` |

#### Document

| C API | C# |
|---|---|
| `zvec_doc_create/destroy()` | `new Document()` / `Document.Dispose()` |
| `zvec_doc_set_pk()` | `Document.PrimaryKey` setter |
| `zvec_doc_add_field_by_value()` | `Document.SetField(name, value)` |
| `zvec_doc_get_field_value_basic/copy/pointer()` | `Document.GetField<T>(name)` |
| `zvec_doc_serialize/deserialize()` | `Document.Serialize()` / `Document.Deserialize()` |
| `zvec_doc_get_field_names()` | `Document.FieldNames` |
| `zvec_doc_has_field()` | `Document.HasField(name)` |

---

## 9. Memory Management Strategy

### 9.1 Ownership Rules

| Pattern | C API | C# Strategy |
|---|---|---|
| **Caller owns** | `zvec_doc_create()` → caller must destroy | `SafeHandle` releases on Dispose/finalize |
| **Library owns (immutable)** | `zvec_doc_get_pk_pointer()` → valid during doc lifetime | Read immediately, copy to managed `string` |
| **Caller must free** | `zvec_doc_get_pk_copy()` → caller calls `zvec_free()` | Marshal, then `zvec_free()` in `finally` block |
| **Deep copy on set** | `zvec_field_schema_set_index_params()` copies internally | Safe — managed object stays valid |
| **Ownership transfer** | `zvec_vector_query_set_hnsw_params()` takes ownership | `SafeHandle.SetHandleAsInvalid()` after transfer |

### 9.2 Vector Marshalling

```csharp
// Zero-copy vector pass via pinning
public void SetVector(string name, ReadOnlySpan<float> vector)
{
    unsafe
    {
        fixed (float* ptr = vector)
        {
            ThrowIfError(ZVecNative.zvec_doc_add_field_by_value(
                _handle, name, ZVEC_DATA_TYPE_VECTOR_FP32,
                (IntPtr)ptr, (nuint)(vector.Length * sizeof(float))));
        }
    }
}
```

### 9.3 String Marshalling

```csharp
// For library-owned strings (do not free):
internal static string? PtrToStringUTF8(IntPtr ptr)
    => ptr == IntPtr.Zero ? null : Marshal.PtrToStringUTF8(ptr);

// For caller-owned strings (must free):
internal static string? PtrToStringUTF8AndFree(IntPtr ptr)
{
    if (ptr == IntPtr.Zero) return null;
    try { return Marshal.PtrToStringUTF8(ptr); }
    finally { ZVecNative.zvec_free(ptr); }
}
```

---

## 10. Testing Strategy

### 10.1 Unit Tests (ZVec.Tests)

- Schema construction and validation
- Document field manipulation
- Enum mappings match C constants
- Config serialization
- Exception construction

### 10.2 Integration Tests (ZVec.Integration.Tests)

Mirror the C test suite (`c_api_test.c`) and Python tests:

1. **Collection lifecycle**: create → open → close → reopen → destroy
2. **CRUD cycle**: insert → fetch → verify → update → verify → delete → verify
3. **All data types**: scalars, vectors (FP16/32/64, INT8), sparse vectors, arrays
4. **Schema operations**: add/drop/alter column
5. **Index operations**: create HNSW/IVF/Flat/Invert → optimize → query
6. **Query with filters**: vector search + scalar filter expressions
7. **Group-by query**: grouped results
8. **Batch operations**: insert 1000+ docs, batch delete
9. **Error handling**: invalid arguments, duplicate PKs, schema violations
10. **Serialization**: doc serialize → deserialize roundtrip

### 10.3 Benchmarks

Using BenchmarkDotNet:
- Insert throughput (single and batch)
- Query latency (HNSW, IVF, Flat)
- Document serialization/deserialization
- Overhead vs direct C API calls

---

## 11. CI/CD Pipeline

```yaml
# .github/workflows/ci.yml
name: ZVec.NET CI

on: [push, pull_request]

jobs:
  build-native:
    strategy:
      matrix:
        include:
          - os: ubuntu-latest
            rid: linux-x64
          - os: macos-14
            rid: osx-arm64
          - os: windows-latest
            rid: win-x64
    runs-on: ${{ matrix.os }}
    steps:
      - uses: actions/checkout@v4
        with:
          submodules: true        # zvec as submodule
      - name: Build native
        run: ./native/build.sh    # or build.ps1 on Windows
      - uses: actions/upload-artifact@v4
        with:
          name: native-${{ matrix.rid }}
          path: native/out/

  build-and-test:
    needs: build-native
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-dotnet@v4
        with: { dotnet-version: '8.0.x' }
      - uses: actions/download-artifact@v4
      - name: Build
        run: dotnet build -c Release
      - name: Test
        run: dotnet test -c Release --logger trx
      - name: Pack NuGet
        run: dotnet pack -c Release -o ./artifacts

  publish:
    needs: build-and-test
    if: startsWith(github.ref, 'refs/tags/v')
    runs-on: ubuntu-latest
    steps:
      - name: Push to NuGet
        run: dotnet nuget push ./artifacts/*.nupkg --api-key ${{ secrets.NUGET_KEY }}
```

---

## 12. Target API Usage Example

```csharp
using ZVec;

// Initialize
using var client = new ZVecClient(new ZVecConfig
{
    LogLevel = LogLevel.Info,
    QueryThreads = 4
});

// Define schema
var schema = new CollectionSchema("my_collection")
    .AddField(new FieldSchema("id", DataType.Int64))
    .AddField(new FieldSchema("title", DataType.String, nullable: true))
    .AddField(new VectorSchema("embedding", DataType.VectorFp32, dimension: 128));

// Create collection
using var collection = client.CreateAndOpen("/tmp/my_collection", schema);

// Create index
collection.CreateIndex("embedding", new HnswIndexParams
{
    M = 16,
    EfConstruction = 200,
    Metric = MetricType.Cosine
});

// Insert documents
var doc = new Document { PrimaryKey = "doc_1" }
    .SetField("id", 1L)
    .SetField("title", "Hello World")
    .SetVector("embedding", new float[128]); // your embedding here

collection.Insert(doc);
collection.Flush();

// Query
var results = collection.Query(new VectorQuery
{
    FieldName = "embedding",
    TopK = 10,
    QueryVector = queryEmbedding,
    Filter = "id > 0",
    OutputFields = ["title"],
    Params = new HnswQueryParams { Ef = 50 }
});

foreach (var result in results)
{
    Console.WriteLine($"PK={result.PrimaryKey} Score={result.Score:F4} " +
                      $"Title={result.GetField<string>("title")}");
}
```

---

## 13. Key Design Decisions

| Decision | Rationale |
|---|---|
| **ClangSharp for P/Invoke generation** | 150+ C functions — manual P/Invoke is error-prone. ClangSharp handles struct layouts, calling conventions, and type mappings automatically. Regenerate when `c_api.h` changes. |
| **Two-layer architecture** | Matches Python SDK pattern. Raw `ZVec.Native` for advanced users; `ZVec` for idiomatic C# API. |
| **SafeHandle over raw IntPtr** | Prevents resource leaks, handles double-free, integrates with GC finalizers. |
| **`net8.0` minimum** | LTS release with `NativeLibrary` API, `LibraryImport` source generator, `ReadOnlySpan<T>`, file-scoped namespaces, etc. |
| **Span<T> for vectors** | Zero-copy vector passing via pinning — critical for performance. |
| **IDisposable on Collection** | Deterministic native resource cleanup. |
| **Separate NuGet packages** | `ZVec.Native` (P/Invoke + native libs) and `ZVec` (high-level API) — allows versioning independently. |
| **zvec as git submodule** | Pin to specific zvec version; build native lib in CI. |
| **`LibraryImport` over `DllImport`** | Source-generated marshalling — AOT-compatible from day one, better performance (no marshalling stubs), compile-time validation. ClangSharp supports this via `--config generate-library-import`. |

---

## 14. Dependencies

| Package | Purpose | Version |
|---|---|---|
| **ClangSharpPInvokeGenerator** | Dev-time tool to generate P/Invoke bindings | Latest |
| **System.Runtime.InteropServices** | Built-in — `DllImport`, `NativeLibrary`, `SafeHandle` | Runtime |
| **xunit** | Unit testing | 2.x |
| **BenchmarkDotNet** | Performance benchmarks | 0.14+ |
| **Microsoft.NET.Test.Sdk** | Test infrastructure | Latest |

No third-party runtime dependencies beyond the .NET runtime itself.

---

## 15. Resolved Questions & Future Work

### Resolved (v1)

| Question | Decision | Rationale |
|---|---|---|
| **AOT compatibility** | **Use `LibraryImport` from day one** | ClangSharp supports `--config generate-library-import`. `LibraryImport` is source-generated, AOT-safe, and available on `net8.0+`. No reason to start with legacy `DllImport`. |

### Deferred (post-v1)

| Question | Decision | Rationale |
|---|---|---|
| **Async API** | **Synchronous-only for v1** | `Task.Run` wrapping just offloads to thread pool — no real async benefit for an embedded DB. Revisit only if the C library adds callback-based async support. |
| **Source Generator for `GetField<T>`** | **Skip for v1** | Runtime type switching is fine — the native call dominates latency. Source generator adds build complexity for marginal gain. Revisit only if profiling shows type dispatch as a bottleneck. |
| **gRPC/REST wrapper** | **Separate project, post-v1** | Out of scope. A future `ZVec.Server` package could wrap the .NET SDK, but should not block the core wrapper. |
| **MAUI/Xamarin (Android)** | **Phase 5 stretch goal** | zvec has `scripts/build_android.sh`. Add `android-arm64` to the native CI matrix in Phase 5, but don't block the initial release. |
