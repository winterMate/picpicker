using PicPicker.App.Services;

namespace PicPicker.Tests.Support;

/// <summary>An error log that keeps its entries in memory for the test to look at.</summary>
internal sealed class FakeErrorLog : IErrorLog
{
    /// <summary>Every entry written, in order.</summary>
    public List<string> Entries { get; } = [];

    public string FilePath => "picpicker.log";

    public void Write(string message) => Entries.Add(message);

    public void Write(string context, Exception exception) => Entries.Add($"{context} {exception.Message}");
}
