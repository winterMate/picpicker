using PicPicker.App.Input;

namespace PicPicker.App.ViewModels;

/// <summary>Carries out keyboard shortcuts on what they are meant for: an open dialog, or the review page.</summary>
internal static class ShortcutRouting
{
    /// <summary>Answers the dialog by key. Returns true if the key meant something to it.</summary>
    public static bool HandleInDialog(DialogViewModel dialog, ShortcutAction action)
    {
        switch (action)
        {
            case ShortcutAction.Confirm:
                dialog.Confirm();
                return true;
            case ShortcutAction.Escape:
                dialog.Cancel();
                return true;
            default:
                return false;
        }
    }

    /// <summary>Carries out a shortcut of the review page. Returns true if it is one.</summary>
    public static bool HandleInReview(ReviewViewModel review, Shortcut shortcut)
    {
        switch (shortcut.Action)
        {
            case ShortcutAction.Keep:
                review.KeepCommand.Execute(null);
                return true;
            case ShortcutAction.Reject:
                review.RejectCommand.Execute(null);
                return true;
            case ShortcutAction.Next:
                review.NextCommand.Execute(null);
                return true;
            case ShortcutAction.Previous:
                review.PreviousCommand.Execute(null);
                return true;
            case ShortcutAction.ToggleRefine:
                review.ToggleRefineCommand.Execute(null);
                return true;
            case ShortcutAction.SaveSelection:
                review.SaveSelectionCommand.Execute(null);
                return true;
            case ShortcutAction.AssignByNumber:
                review.AssignByNumber(shortcut.Number);
                return true;
            case ShortcutAction.AssignToAll:
                review.AssignToAllCommand.Execute(null);
                return true;
            case ShortcutAction.ClearAssignment:
                review.ClearAssignmentCommand.Execute(null);
                return true;
            case ShortcutAction.Undo:
                review.UndoCommand.Execute(null);
                return true;
            default:
                return false;
        }
    }
}
