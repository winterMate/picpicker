using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PicPicker.App.Localization;
using PicPicker.App.Services;
using PicPicker.Core.Model;
using PicPicker.Core.Recipients;

namespace PicPicker.App.ViewModels;

/// <summary>The editor in which the user creates, renames and deletes recipients.</summary>
internal sealed partial class RecipientsViewModel : ViewModelBase
{
    private const string AllLabelKey = "Recipient_All";

    private readonly Project _project;
    private readonly Localizer _texts;
    private readonly ErrorTexts _errorTexts;
    private readonly IShell _shell;
    private readonly TaskCompletionSource _closed = new();

    /// <summary>Creates the editor for a project.</summary>
    public RecipientsViewModel(Project project, Localizer texts, IShell shell)
    {
        _project = project;
        _texts = texts;
        _errorTexts = new ErrorTexts(texts);
        _shell = shell;
        IconChoices = RecipientIcons.All.Select(icon => new IconChoice(icon, RecipientIconGlyphs.GlyphOf(icon))).ToList();
        SelectedIcon = NextUnusedIcon();
    }

    /// <summary>The icons to choose from.</summary>
    public IReadOnlyList<IconChoice> IconChoices { get; }

    /// <summary>The recipients of the project.</summary>
    public IReadOnlyList<RecipientItem> Recipients => _project.Snapshot.Recipients
        .Select(recipient => new RecipientItem(recipient.Id, recipient.Name, recipient.Icon, RecipientIconGlyphs.GlyphOf(recipient.Icon)))
        .ToList();

    /// <summary>The name typed into the form.</summary>
    [ObservableProperty]
    public partial string NameInput { get; set; } = string.Empty;

    /// <summary>The icon picked in the form.</summary>
    [ObservableProperty]
    public partial IconChoice SelectedIcon { get; set; }

    /// <summary>The recipient being edited; null while the form adds a new one.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEditing), nameof(SubmitLabel))]
    public partial RecipientItem? Editing { get; set; }

    /// <summary>Why the typed name was not accepted; empty if there is nothing to complain about.</summary>
    [ObservableProperty]
    public partial string ErrorText { get; set; } = string.Empty;

    /// <summary>True while an existing recipient is being edited.</summary>
    public bool IsEditing => Editing is not null;

    /// <summary>Label of the button that submits the form.</summary>
    public string SubmitLabel => _texts.Text(IsEditing ? "Recipients_Save" : "Recipients_Add");

    /// <summary>Completes when the user closes the editor.</summary>
    public Task Closed => _closed.Task;

    partial void OnNameInputChanged(string value) => ErrorText = string.Empty;

    /// <summary>Adds the recipient in the form, or saves the one being edited.</summary>
    [RelayCommand]
    private void Submit()
    {
        var name = NameInput.Trim();
        var otherNames = _project.Snapshot.Recipients.Where(recipient => recipient.Id != Editing?.Id).Select(recipient => recipient.Name);
        var reservedNames = _texts.TextInAllLanguages(AllLabelKey).ToList();
        if (_project.Snapshot.AllFolder is { } allFolder)
        {
            reservedNames.Add(allFolder);
        }

        var error = RecipientNameRules.Validate(name, otherNames, reservedNames);
        if (error is not null)
        {
            ErrorText = _errorTexts.Describe(error.Value);
            return;
        }

        if (Editing is null)
        {
            _project.AddRecipient(name, SelectedIcon.Icon);
        }
        else
        {
            _project.UpdateRecipient(Editing.Id, name, SelectedIcon.Icon);
        }

        ResetForm();
    }

    [RelayCommand]
    private void Edit(RecipientItem recipient)
    {
        Editing = recipient;
        NameInput = recipient.Name;
        SelectedIcon = IconChoices.FirstOrDefault(choice => choice.Icon == recipient.Icon) ?? IconChoices[0];
    }

    [RelayCommand]
    private void CancelEdit() => ResetForm();

    [RelayCommand]
    private async Task DeleteAsync(RecipientItem recipient)
    {
        var isConfirmed = await _shell.ConfirmAsync(
            _texts.Text("Recipients_Delete_Title"),
            _texts.Format("Recipients_Delete_Message", ("name", recipient.Name)),
            _texts.Text("Recipients_Delete_Confirm"));

        if (isConfirmed)
        {
            _project.RemoveRecipient(recipient.Id);
            ResetForm();
        }
    }

    [RelayCommand]
    private void Close() => _closed.TrySetResult();

    private void ResetForm()
    {
        Editing = null;
        NameInput = string.Empty;
        ErrorText = string.Empty;
        SelectedIcon = NextUnusedIcon();
        OnPropertyChanged(nameof(Recipients));
    }

    /// <summary>Suggests an icon no recipient has yet, so that new recipients look different by default.</summary>
    private IconChoice NextUnusedIcon()
    {
        var usedIcons = _project.Snapshot.Recipients.Select(recipient => recipient.Icon).ToHashSet();
        return IconChoices.FirstOrDefault(choice => !usedIcons.Contains(choice.Icon)) ?? IconChoices[0];
    }
}
