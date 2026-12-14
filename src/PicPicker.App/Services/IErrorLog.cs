namespace PicPicker.App.Services;

/// <summary>
/// Where the application notes what went wrong without anyone expecting it, so that a failure
/// on a user's machine can be understood afterwards.
/// </summary>
internal interface IErrorLog
{
    /// <summary>The file the entries go to, to tell the user where to look.</summary>
    string FilePath { get; }

    /// <summary>Notes a message.</summary>
    void Write(string message);

    /// <summary>Notes a failure together with what was going on when it happened.</summary>
    void Write(string context, Exception exception);
}
