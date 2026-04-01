# Building the Native Library

The `ZVec` and `ZVec.Native` packages require the `libzvec` shared library at
runtime. This directory contains scripts to build it from the
[zvec](https://github.com/alibaba/proximabilin) C++ source.

---

## Prerequisites

| Tool | Minimum version | Notes |
|---|---|---|
| CMake | 3.20 | `cmake --version` |
| C++ compiler | C++17 capable | Clang 14+ / GCC 11+ / MSVC 2022 |
| Ninja (optional) | any | Speeds up build |
| Git | any | To clone the zvec source |

---

## Repository Layout

```
zvec.dotnet/           ← this repository
native/
    build.sh           ← Linux / macOS build script
    build.ps1          ← Windows (PowerShell) build script
    README.md          ← this file
../zvec/               ← zvec C++ source (must be checked out here)
```

> The scripts assume the zvec source tree lives **one directory up** from this
> repository (i.e. `../zvec`). Override with `ZVEC_SOURCE` or `--zvec-source`.

---

## Linux / macOS

```bash
# 1. Check out the zvec source next to zvec.dotnet
git clone https://github.com/alibaba/proximabilin ../zvec

# 2. Build (Release by default)
./native/build.sh

# Debug build
./native/build.sh --debug

# Custom zvec source location
./native/build.sh --zvec-source /path/to/zvec
```

The shared library is installed into `native/output/lib/` and also **copied**
to the .NET [Runtime Identifier (RID)](https://learn.microsoft.com/dotnet/core/rid-catalog)
folder so `dotnet build` can find it:

| Platform | RID | Destination |
|---|---|---|
| macOS arm64 | `osx-arm64` | `src/ZVec.Native/runtimes/osx-arm64/native/libzvec.dylib` |
| macOS x64   | `osx-x64`   | `src/ZVec.Native/runtimes/osx-x64/native/libzvec.dylib`   |
| Linux x64   | `linux-x64` | `src/ZVec.Native/runtimes/linux-x64/native/libzvec.so`    |
| Linux arm64 | `linux-arm64` | `src/ZVec.Native/runtimes/linux-arm64/native/libzvec.so` |

---

## Windows

```powershell
# 1. Check out the zvec source next to zvec.dotnet
git clone https://github.com/alibaba/proximabilin ..\zvec

# 2. Build from the repository root (Release by default)
.\native\build.ps1

# Debug build
.\native\build.ps1 -BuildType Debug
```

The DLL is copied to `src/ZVec.Native/runtimes/win-x64/native/zvec.dll`.

---

## NuGet packaging

When publishing a NuGet package with native binaries, place the shared library
files inside `runtimes/{rid}/native/` inside the package. The
`ZVec.Native.csproj` contains the `<Content>` items that do this automatically
for libraries found under `src/ZVec.Native/runtimes/`.

---

## Verifying the build

```bash
# Quick smoke-test: load the library and print the version
dotnet run --project tests/ZVec.Native.Tests
```

or, if the native library loader is set up:

```csharp
ZVecClient.Initialize();
Console.WriteLine(ZVecClient.Version);
ZVecClient.Shutdown();
```
