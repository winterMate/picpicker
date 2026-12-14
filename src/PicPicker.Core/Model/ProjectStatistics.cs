namespace PicPicker.Core.Model;

/// <summary>Progress of a project over the images currently found in its source folders.</summary>
/// <param name="Total">Number of images.</param>
/// <param name="Kept">Number of images marked keep.</param>
/// <param name="Rejected">Number of images marked reject.</param>
public readonly record struct ProjectStatistics(int Total, int Kept, int Rejected)
{
    /// <summary>Number of images without a decision.</summary>
    public int Open => Total - Kept - Rejected;
}
