using System.Runtime.InteropServices;
using ZVec.Internal;
using ZVec.Native;

namespace ZVec;

/// <summary>
/// Entry point for zvec.
/// Call <see cref="Initialize"/> once before opening any collections, and <see cref="Shutdown"/> on exit.
/// </summary>
public static class ZVecClient
{
    // -------------------------------------------------------------------------
    // Lifecycle
    // -------------------------------------------------------------------------

    /// <summary>
    /// Initialise the zvec engine with an optional <paramref name="config"/>.
    /// Safe to call multiple times — subsequent calls are no-ops if already initialised.
    /// </summary>
    public static void Initialize(ZVecConfig? config = null)
    {
        NativeLibraryLoader.EnsureLoaded();
        if (ZVecNative.zvec_is_initialized())
            return;

        MarshalHelper.ThrowIfError(ZVecNative.zvec_initialize(config?.Handle.DangerousGetHandle() ?? IntPtr.Zero));
    }

    /// <summary>Shut down the zvec engine and free all global resources.</summary>
    public static void Shutdown()
    {
        if (ZVecNative.zvec_is_initialized())
            MarshalHelper.ThrowIfError(ZVecNative.zvec_shutdown());
    }

    public static bool IsInitialized => ZVecNative.zvec_is_initialized();

    // -------------------------------------------------------------------------
    // Version
    // -------------------------------------------------------------------------

    public static string Version =>
        MarshalHelper.PtrToStringUtf8(ZVecNative.zvec_get_version()) ?? "unknown";

    public static (int Major, int Minor, int Patch) VersionTuple =>
        (ZVecNative.zvec_get_version_major(), ZVecNative.zvec_get_version_minor(), ZVecNative.zvec_get_version_patch());

    public static bool CheckVersion(int major, int minor, int patch) =>
        ZVecNative.zvec_check_version(major, minor, patch);

    // -------------------------------------------------------------------------
    // Collection factory
    // -------------------------------------------------------------------------

    /// <summary>
    /// Create and immediately open a collection at <paramref name="path"/>.
    /// The directory will be created if it does not exist.
    /// </summary>
    /// <param name="path">Filesystem path for the collection data directory.</param>
    /// <param name="schema">Schema defining the fields and indices.</param>
    /// <param name="options">Open options; pass <c>null</c> for library defaults.</param>
    public static Collection CreateAndOpen(string path, CollectionSchema schema, CollectionOptions? options = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(schema);

        MarshalHelper.ThrowIfError(ZVecNative.zvec_collection_create_and_open(
            path,
            schema.Handle.DangerousGetHandle(),
            options?.Handle.DangerousGetHandle() ?? IntPtr.Zero,
            out IntPtr raw));

        return new Collection(new CollectionHandle(raw));
    }

    /// <summary>Open an existing collection at <paramref name="path"/>.</summary>
    public static Collection Open(string path, CollectionOptions? options = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        MarshalHelper.ThrowIfError(ZVecNative.zvec_collection_open(
            path,
            options?.Handle.DangerousGetHandle() ?? IntPtr.Zero,
            out IntPtr raw));

        return new Collection(new CollectionHandle(raw));
    }
}
