using ZVec.Native;

namespace ZVec;

/// <summary>
/// Exception thrown when a zvec native library call returns a non-<c>Ok</c> error code.
/// </summary>
public sealed class ZVecException : Exception
{
    /// <summary>The native error code returned by the library.</summary>
    public ZVecErrorCode ErrorCode { get; }

    public ZVecException(ZVecErrorCode code, string message)
        : base(message)
    {
        ErrorCode = code;
    }

    public ZVecException(ZVecErrorCode code, string message, Exception inner)
        : base(message, inner)
    {
        ErrorCode = code;
    }

    public override string ToString() =>
        $"ZVecException [{ErrorCode}]: {Message}";
}
