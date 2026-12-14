namespace PicPicker.App.ViewModels;

/// <summary>Which images the review page walks through and what can be done with them.</summary>
internal enum ReviewMode
{
    /// <summary>All images; each can be kept or rejected.</summary>
    All,

    /// <summary>Only the kept images, to thin out the selection.</summary>
    Refine,

    /// <summary>Only the kept images, to assign each to a recipient.</summary>
    Assign,
}
