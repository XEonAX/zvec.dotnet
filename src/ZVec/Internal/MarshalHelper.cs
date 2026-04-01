using System.Runtime.InteropServices;
using System.Text;
using ZVec.Native;

namespace ZVec.Internal;

/// <summary>Low-level helpers for marshalling strings and pointer arrays across the P/Invoke boundary.</summary>
internal static class MarshalHelper
{
    // -------------------------------------------------------------------------
    // String helpers
    // -------------------------------------------------------------------------

    /// <summary>Marshal a library-owned <c>const char*</c> (UTF-8) to a C# string without freeing it.</summary>
    internal static string? PtrToStringUtf8(IntPtr ptr)
    {
        if (ptr == IntPtr.Zero)
            return null;
        return Marshal.PtrToStringUTF8(ptr);
    }

    /// <summary>Marshal a caller-owned <c>char*</c> (UTF-8) to a C# string, then free the pointer with <c>zvec_free</c>.</summary>
    internal static string? PtrToStringUtf8AndFree(IntPtr ptr)
    {
        if (ptr == IntPtr.Zero)
            return null;
        try
        {
            return Marshal.PtrToStringUTF8(ptr);
        }
        finally
        {
            ZVecNative.zvec_free(ptr);
        }
    }

    // -------------------------------------------------------------------------
    // Array helpers
    // -------------------------------------------------------------------------

    /// <summary>
    /// Allocates a native <c>const char**</c> string array via <c>zvec_string_array_create</c>,
    /// fills it, runs <paramref name="action"/>, then destroys it.
    /// </summary>
    internal static TResult WithStringArray<TResult>(IReadOnlyList<string> strings, Func<IntPtr, nuint, TResult> action)
    {
        nuint count = (nuint)strings.Count;
        IntPtr array = ZVecNative.zvec_string_array_create(count);
        try
        {
            for (nuint i = 0; i < count; i++)
                ZVecNative.zvec_string_array_add(array, i, strings[(int)i]);
            return action(array, count);
        }
        finally
        {
            ZVecNative.zvec_string_array_destroy(array);
        }
    }

    /// <summary>Copy a managed <c>float[]</c> into a pinned buffer, call <paramref name="action"/>, then release the pin.</summary>
    internal static unsafe TResult WithFloatVector<TResult>(ReadOnlySpan<float> vector, Func<IntPtr, nuint, TResult> action)
    {
        fixed (float* p = vector)
        {
            return action((IntPtr)p, (nuint)(vector.Length * sizeof(float)));
        }
    }

    /// <summary>Read an array of <c>char*</c> pointers out of a native <c>char**</c> and marshal each to a string.</summary>
    internal static string[] ReadStringArray(IntPtr arrayPtr, nuint count)
    {
        if (arrayPtr == IntPtr.Zero || count == 0)
            return [];

        var result = new string[(int)count];
        unsafe
        {
            IntPtr* ptr = (IntPtr*)arrayPtr;
            for (int i = 0; i < (int)count; i++)
            {
                result[i] = Marshal.PtrToStringUTF8(ptr[i]) ?? string.Empty;
            }
        }
        return result;
    }

    /// <summary>Read an array of opaque <c>void*</c> pointers out of a native pointer-to-pointer.</summary>
    internal static IntPtr[] ReadIntPtrArray(IntPtr arrayPtr, nuint count)
    {
        if (arrayPtr == IntPtr.Zero || count == 0)
            return [];

        var result = new IntPtr[(int)count];
        Marshal.Copy(arrayPtr, result, 0, (int)count);
        return result;
    }

    // -------------------------------------------------------------------------
    // Error helpers
    // -------------------------------------------------------------------------

    /// <summary>
    /// Throws <see cref="ZVecException"/> if <paramref name="code"/> is not <c>Ok</c>,
    /// pulling the last error message from the library.
    /// </summary>
    internal static void ThrowIfError(ZVecErrorCode code)
    {
        if (code == ZVecErrorCode.Ok)
            return;

        ZVecNative.zvec_get_last_error(out IntPtr msgPtr);
        string message = PtrToStringUtf8AndFree(msgPtr) ?? MarshalHelper.PtrToStringUtf8(ZVecNative.zvec_error_code_to_string(code)) ?? code.ToString();
        ZVecNative.zvec_clear_error();
        throw new ZVecException(code, message);
    }
}
