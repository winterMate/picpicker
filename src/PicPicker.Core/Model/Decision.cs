namespace PicPicker.Core.Model;

/// <summary>What the user decided about an image.</summary>
public enum Decision
{
    /// <summary>No decision yet.</summary>
    Open,

    /// <summary>Thumbs up: the image belongs to the selection.</summary>
    Keep,

    /// <summary>Thumbs down: the image does not belong to the selection.</summary>
    Reject,
}
