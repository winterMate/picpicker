using PicPicker.App.Localization;
using PicPicker.Core.Persistence;
using PicPicker.Core.Projects;
using PicPicker.Core.Recipients;

namespace PicPicker.App.ViewModels;

/// <summary>
/// Turns the error kinds reported by the core into texts in the user's language.
/// The core itself knows no user-visible texts.
/// </summary>
internal sealed class ErrorTexts(Localizer texts)
{
    /// <summary>Explains why a project file could not be opened.</summary>
    public string Describe(ProjectLoadError error)
    {
        return error.Kind switch
        {
            ProjectLoadErrorKind.FileNotFound => texts.Text("Error_ProjectFileNotFound"),
            ProjectLoadErrorKind.Unreadable => texts.Format("Error_ProjectFileUnreadable", ("detail", error.Detail)),
            ProjectLoadErrorKind.InvalidJson => texts.Text("Error_ProjectFileInvalidJson"),
            ProjectLoadErrorKind.NotAProjectFile => texts.Text("Error_NotAProjectFile"),
            ProjectLoadErrorKind.UnsupportedVersion => texts.Format("Error_UnsupportedVersion", ("version", error.Detail)),
            _ => texts.Format("Error_ProjectFileInvalid", ("location", error.Location), ("detail", error.Detail)),
        };
    }

    /// <summary>Explains why the chosen folders cannot form a project.</summary>
    public string Describe(ProjectSetupError error)
    {
        return error switch
        {
            ProjectSetupError.NoSourceFolder => texts.Text("Setup_Error_NoSourceFolder"),
            ProjectSetupError.NoTargetFolder => texts.Text("Setup_Error_NoTargetFolder"),
            ProjectSetupError.DuplicateSourceFolder => texts.Text("Setup_Error_DuplicateSourceFolder"),
            _ => texts.Text("Setup_Error_TargetIsSourceFolder"),
        };
    }

    /// <summary>Explains why a recipient name is not allowed.</summary>
    public string Describe(RecipientNameError error)
    {
        return error switch
        {
            RecipientNameError.Empty => texts.Text("Recipients_Error_Empty"),
            RecipientNameError.TooLong => texts.Format("Recipients_Error_TooLong", ("max", RecipientNameRules.MaxLength)),
            RecipientNameError.InvalidCharacter => texts.Text("Recipients_Error_InvalidCharacter"),
            RecipientNameError.InvalidStartOrEnd => texts.Text("Recipients_Error_InvalidStartOrEnd"),
            RecipientNameError.ReservedDeviceName => texts.Text("Recipients_Error_ReservedDeviceName"),
            RecipientNameError.ReservedForAll => texts.Text("Recipients_Error_ReservedForAll"),
            _ => texts.Text("Recipients_Error_Duplicate"),
        };
    }
}
