namespace PicPicker.Core.Projects;

/// <summary>Why the chosen folders cannot form a project.</summary>
public enum ProjectSetupError
{
    /// <summary>No source folder was chosen.</summary>
    NoSourceFolder,

    /// <summary>No target folder was chosen.</summary>
    NoTargetFolder,

    /// <summary>The same source folder was chosen twice.</summary>
    DuplicateSourceFolder,

    /// <summary>The target folder is also a source folder.</summary>
    TargetIsSourceFolder,
}
