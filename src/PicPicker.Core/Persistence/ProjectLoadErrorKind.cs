namespace PicPicker.Core.Persistence;

/// <summary>Why a project file could not be opened.</summary>
public enum ProjectLoadErrorKind
{
    /// <summary>The file does not exist.</summary>
    FileNotFound,

    /// <summary>The file exists but could not be read.</summary>
    Unreadable,

    /// <summary>The content is not valid JSON.</summary>
    InvalidJson,

    /// <summary>The content is JSON but not a PicPicker project file.</summary>
    NotAProjectFile,

    /// <summary>The file was written in a format version this application does not know.</summary>
    UnsupportedVersion,

    /// <summary>The content violates the JSON schema.</summary>
    SchemaViolation,

    /// <summary>The content fits the schema but contradicts itself, for example duplicate IDs.</summary>
    InconsistentData,
}
