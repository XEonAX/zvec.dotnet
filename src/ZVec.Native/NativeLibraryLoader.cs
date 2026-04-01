using System.Reflection;
using System.Runtime.InteropServices;

namespace ZVec.Native;

/// <summary>
/// Resolves the native zvec library from the runtimes/ folder at load time.
/// Call <see cref="EnsureLoaded"/> before any P/Invoke.
/// </summary>
internal static class NativeLibraryLoader
{
    private static IntPtr _handle;
    private static readonly object _lock = new();

    internal static void EnsureLoaded()
    {
        if (_handle != IntPtr.Zero)
            return;

        lock (_lock)
        {
            if (_handle != IntPtr.Zero)
                return;

            _handle = Load();
        }
    }

    private static IntPtr Load()
    {
        // First try the system path (installed via package manager or LD_LIBRARY_PATH)
        if (NativeLibrary.TryLoad("zvec", typeof(NativeLibraryLoader).Assembly, null, out IntPtr handle))
            return handle;

        // Then try RID-specific folder next to the assembly
        string? assemblyDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        string rid = GetRuntimeIdentifier();
        string libName = GetLibraryFileName();

        if (assemblyDir is not null)
        {
            // Format used by NuGet native packaging: runtimes/{rid}/native/{libname}
            string ridPath = Path.Combine(assemblyDir, "runtimes", rid, "native", libName);
            if (TryLoad(ridPath, out handle))
                return handle;

            // Flat layout — same directory as the assembly
            string flatPath = Path.Combine(assemblyDir, libName);
            if (TryLoad(flatPath, out handle))
                return handle;
        }

        throw new DllNotFoundException(
            $"Cannot find native library '{libName}'. " +
            "Build the native library with native/build.sh (Linux/macOS) or native/build.ps1 (Windows) " +
            "and place it next to the assembly or in a runtimes/{rid}/native/ folder.");
    }

    private static bool TryLoad(string path, out IntPtr handle)
    {
        if (File.Exists(path))
            return NativeLibrary.TryLoad(path, out handle);

        handle = IntPtr.Zero;
        return false;
    }

    private static string GetRuntimeIdentifier()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            return RuntimeInformation.ProcessArchitecture == Architecture.X64 ? "win-x64" : "win-arm64";
        if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            return RuntimeInformation.ProcessArchitecture == Architecture.Arm64 ? "osx-arm64" : "osx-x64";
        // Linux (including Android checks left for future)
        return RuntimeInformation.ProcessArchitecture == Architecture.Arm64 ? "linux-arm64" : "linux-x64";
    }

    private static string GetLibraryFileName()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            return "zvec.dll";
        if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            return "libzvec.dylib";
        return "libzvec.so";
    }
}
