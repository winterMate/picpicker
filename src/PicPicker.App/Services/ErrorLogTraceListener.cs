using System.Diagnostics;
using System.Text;

namespace PicPicker.App.Services;

/// <summary>Sends what is written to <see cref="Trace"/>, such as the warnings of Avalonia, to the error log.</summary>
internal sealed class ErrorLogTraceListener(IErrorLog log) : TraceListener
{
    private readonly StringBuilder _line = new();

    /// <inheritdoc />
    public override void Write(string? message) => _line.Append(message);

    /// <inheritdoc />
    public override void WriteLine(string? message)
    {
        _line.Append(message);
        log.Write(_line.ToString());
        _line.Clear();
    }
}
