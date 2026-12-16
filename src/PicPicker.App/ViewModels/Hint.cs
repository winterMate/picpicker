namespace PicPicker.App.ViewModels;

/// <summary>
/// The hints that accompany the first steps on the review page, in the order in which
/// they take precedence when more than one fits.
/// </summary>
internal enum Hint
{
    /// <summary>How to keep and reject, and that nothing is copied yet.</summary>
    Decide,

    /// <summary>What refining shows and how to leave it.</summary>
    Refine,

    /// <summary>How to take a decision back.</summary>
    Undo,

    /// <summary>What saving the selection does.</summary>
    Save,

    /// <summary>What finalizing does.</summary>
    Finalize,
}
