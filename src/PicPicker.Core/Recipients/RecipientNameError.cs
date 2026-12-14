namespace PicPicker.Core.Recipients;

/// <summary>Why a recipient name is not allowed.</summary>
public enum RecipientNameError
{
    /// <summary>The name is empty.</summary>
    Empty,

    /// <summary>The name is longer than allowed.</summary>
    TooLong,

    /// <summary>The name contains a character that is not allowed in folder names.</summary>
    InvalidCharacter,

    /// <summary>The name starts or ends with a dot or a space.</summary>
    InvalidStartOrEnd,

    /// <summary>The name is a device name reserved by Windows, such as CON.</summary>
    ReservedDeviceName,

    /// <summary>The name is reserved for the built-in recipient "All".</summary>
    ReservedForAll,

    /// <summary>Another recipient already has this name.</summary>
    Duplicate,
}
