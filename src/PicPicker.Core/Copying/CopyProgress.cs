namespace PicPicker.Core.Copying;

/// <summary>How far reconciling the target folder has come.</summary>
/// <param name="Completed">Number of images handled.</param>
/// <param name="Total">Number of images to handle.</param>
public readonly record struct CopyProgress(int Completed, int Total);
