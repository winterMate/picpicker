using System.Diagnostics.CodeAnalysis;

namespace PicPicker.Core.Common;

/// <summary>
/// Outcome of an operation that can fail in an expected way.
/// Holds either a value or an error, never both.
/// </summary>
/// <typeparam name="TValue">Type of the value on success.</typeparam>
/// <typeparam name="TError">Type of the error on failure.</typeparam>
public sealed class Result<TValue, TError>
    where TValue : class
    where TError : class
{
    private Result(TValue? value, TError? error)
    {
        Value = value;
        Error = error;
    }

    /// <summary>The value, present exactly when the operation succeeded.</summary>
    public TValue? Value { get; }

    /// <summary>The error, present exactly when the operation failed.</summary>
    public TError? Error { get; }

    /// <summary>True if the operation succeeded.</summary>
    [MemberNotNullWhen(true, nameof(Value))]
    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess => Error is null;

    /// <summary>Creates a successful result.</summary>
    public static Result<TValue, TError> Success(TValue value) => new(value, null);

    /// <summary>Creates a failed result.</summary>
    public static Result<TValue, TError> Failure(TError error) => new(null, error);
}
