namespace PicPicker.App.Input;

/// <summary>What a keyboard shortcut does.</summary>
internal enum ShortcutAction
{
    /// <summary>Thumbs up.</summary>
    Keep,

    /// <summary>Thumbs down.</summary>
    Reject,

    /// <summary>Next image without deciding.</summary>
    Next,

    /// <summary>Previous image.</summary>
    Previous,

    /// <summary>Switch refining the selection on or off.</summary>
    ToggleRefine,

    /// <summary>Save the selection.</summary>
    SaveSelection,

    /// <summary>Add to or take away from the recipient with the shortcut's number; zero means "All".</summary>
    AssignByNumber,

    /// <summary>Add to or take away from "All".</summary>
    AssignToAll,

    /// <summary>Remove the assignment.</summary>
    ClearAssignment,

    /// <summary>Undo the last decision or assignment.</summary>
    Undo,

    /// <summary>Create a new project.</summary>
    NewProject,

    /// <summary>Open a project.</summary>
    OpenProject,

    /// <summary>Close the project and return to the start page.</summary>
    CloseProject,

    /// <summary>Switch full screen on or off.</summary>
    ToggleFullScreen,

    /// <summary>Show the overview of shortcuts.</summary>
    ShowShortcuts,

    /// <summary>Leave full screen, close what is open on top, or quit.</summary>
    Escape,

    /// <summary>Confirm the dialog that is open.</summary>
    Confirm,

    /// <summary>Quit the application.</summary>
    Quit,
}
