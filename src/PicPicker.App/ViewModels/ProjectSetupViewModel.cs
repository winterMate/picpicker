using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PicPicker.App.Localization;
using PicPicker.App.Services;
using PicPicker.Core.IO;
using PicPicker.Core.Projects;

namespace PicPicker.App.ViewModels;

/// <summary>
/// The page on which the user chooses the folders of a project: for a new project,
/// or to change the source folders of an existing one.
/// </summary>
internal sealed partial class ProjectSetupViewModel : ViewModelBase
{
    private readonly Localizer _texts;
    private readonly ErrorTexts _errorTexts;
    private readonly IShell _shell;
    private readonly IFolderPicker _folderPicker;
    private readonly IFileSystem _fileSystem;
    private readonly Func<string, bool> _projectExistsIn;
    private readonly TaskCompletionSource<ProjectSetupResult?> _completion = new();
    private bool _isNameEdited;

    /// <summary>Creates the page for a new project.</summary>
    /// <param name="texts">The texts of the user interface.</param>
    /// <param name="shell">The window, for questions to the user.</param>
    /// <param name="folderPicker">Lets the user choose folders.</param>
    /// <param name="fileSystem">Tells whether the chosen folders exist.</param>
    /// <param name="projectExistsIn">Tells whether a folder already holds a project.</param>
    /// <param name="sourceFolders">Source folders to start with; null for none.</param>
    /// <param name="hint">Explains why the page is shown, if that is not obvious; empty otherwise.</param>
    public ProjectSetupViewModel(
        Localizer texts,
        IShell shell,
        IFolderPicker folderPicker,
        IFileSystem fileSystem,
        Func<string, bool> projectExistsIn,
        IEnumerable<string>? sourceFolders = null,
        string hint = "")
    {
        Hint = hint;
        _fileSystem = fileSystem;
        foreach (var folder in sourceFolders ?? [])
        {
            SourceFolders.Add(new SourceFolderItem(fileSystem, folder));
        }

        _texts = texts;
        _errorTexts = new ErrorTexts(texts);
        _shell = shell;
        _folderPicker = folderPicker;
        _projectExistsIn = projectExistsIn;
        SourceFolders.CollectionChanged += (_, _) => OnInputChanged();
    }

    /// <summary>Creates the page for changing the source folders of an existing project.</summary>
    public ProjectSetupViewModel(
        Localizer texts,
        IShell shell,
        IFolderPicker folderPicker,
        IFileSystem fileSystem,
        string projectName,
        string targetFolder,
        IEnumerable<SourceFolderItem> sourceFolders)
        : this(texts, shell, folderPicker, fileSystem, _ => false)
    {
        IsExistingProject = true;
        ProjectName = projectName;
        TargetFolder = targetFolder;
        foreach (var folder in sourceFolders)
        {
            SourceFolders.Add(folder);
        }
    }

    /// <summary>Explains why the page is shown; empty if that is obvious.</summary>
    public string Hint { get; }

    /// <summary>True if there is a hint to show.</summary>
    public bool HasHint => Hint.Length > 0;

    /// <summary>True when the page edits an existing project: name and target folder are then fixed.</summary>
    public bool IsExistingProject { get; }

    /// <summary>True when the page creates a new project.</summary>
    public bool IsNewProject => !IsExistingProject;

    /// <summary>The chosen source folders in display order.</summary>
    public ObservableCollection<SourceFolderItem> SourceFolders { get; } = [];

    /// <summary>The chosen target folder; null until one is chosen.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TargetFolderText))]
    public partial string? TargetFolder { get; set; }

    /// <summary>The chosen target folder, or a note that none is chosen yet.</summary>
    public string TargetFolderText => TargetFolder ?? _texts.Text("Setup_TargetFolder_None");

    /// <summary>The project name. Follows the target folder's name until the user types one.</summary>
    [ObservableProperty]
    public partial string ProjectName { get; set; } = string.Empty;

    /// <summary>Heading of the page.</summary>
    public string Title => _texts.Text(IsExistingProject ? "Setup_Title_Edit" : "Setup_Title_New");

    /// <summary>Label of the confirming button.</summary>
    public string ConfirmLabel => _texts.Text(IsExistingProject ? "Setup_Apply" : "Setup_Create");

    /// <summary>The first reason the input cannot be confirmed yet; empty if it can.</summary>
    public string ErrorText
    {
        get
        {
            var errors = ProjectSetupRules.Validate(SourceFolders.Select(folder => folder.Path).ToList(), TargetFolder);
            return errors.Count > 0 ? _errorTexts.Describe(errors[0]) : string.Empty;
        }
    }

    /// <summary>True if the input can be confirmed.</summary>
    public bool CanConfirm => ErrorText.Length == 0;

    /// <summary>Completes when the user confirms or cancels; null means cancelled.</summary>
    public Task<ProjectSetupResult?> Completion => _completion.Task;

    partial void OnTargetFolderChanged(string? value)
    {
        if (!_isNameEdited && IsNewProject && value is not null)
        {
            ProjectName = Path.GetFileName(PathRules.Normalize(value));

            // Setting the name above counted as an edit; it was not one made by the user.
            _isNameEdited = false;
        }

        OnInputChanged();
    }

    partial void OnProjectNameChanged(string value) => _isNameEdited = true;

    [RelayCommand]
    private async Task AddSourceFoldersAsync()
    {
        var picked = await _folderPicker.PickFoldersAsync(_texts.Text("Setup_PickSourceFolders"), allowMultiple: true);
        foreach (var path in picked.Select(PathRules.Normalize))
        {
            if (!SourceFolders.Any(folder => PathRules.AreSame(folder.Path, path)))
            {
                SourceFolders.Add(new SourceFolderItem(_fileSystem, path));
            }
        }
    }

    [RelayCommand]
    private void RemoveSourceFolder(SourceFolderItem folder) => SourceFolders.Remove(folder);

    [RelayCommand]
    private void MoveSourceFolderUp(SourceFolderItem folder) => Move(folder, offset: -1);

    [RelayCommand]
    private void MoveSourceFolderDown(SourceFolderItem folder) => Move(folder, offset: 1);

    /// <summary>Points a source folder to a new location, for example after it was moved.</summary>
    [RelayCommand]
    private async Task RelocateSourceFolderAsync(SourceFolderItem folder)
    {
        var picked = await _folderPicker.PickFoldersAsync(_texts.Text("Setup_PickNewLocation"), allowMultiple: false);
        if (picked.Count > 0)
        {
            folder.Path = PathRules.Normalize(picked[0]);
            OnInputChanged();
        }
    }

    [RelayCommand]
    private async Task ChooseTargetFolderAsync()
    {
        var picked = await _folderPicker.PickFoldersAsync(_texts.Text("Setup_PickTargetFolder"), allowMultiple: false);
        if (picked.Count > 0)
        {
            TargetFolder = PathRules.Normalize(picked[0]);
        }
    }

    [RelayCommand]
    private async Task ConfirmAsync()
    {
        if (!CanConfirm || TargetFolder is null)
        {
            return;
        }

        var openExisting = false;
        if (IsNewProject && _projectExistsIn(TargetFolder))
        {
            var isOpeningConfirmed = await _shell.ConfirmAsync(
                _texts.Text("Setup_ExistingProject_Title"),
                _texts.Text("Setup_ExistingProject_Message"),
                _texts.Text("Setup_ExistingProject_Open"));
            if (!isOpeningConfirmed)
            {
                return;
            }

            openExisting = true;
        }

        var name = string.IsNullOrWhiteSpace(ProjectName) ? Path.GetFileName(TargetFolder) : ProjectName.Trim();
        _completion.TrySetResult(new ProjectSetupResult(name, [.. SourceFolders], TargetFolder, openExisting));
    }

    [RelayCommand]
    private void Cancel() => _completion.TrySetResult(null);

    private void Move(SourceFolderItem folder, int offset)
    {
        var index = SourceFolders.IndexOf(folder);
        var newIndex = index + offset;
        if (index >= 0 && newIndex >= 0 && newIndex < SourceFolders.Count)
        {
            SourceFolders.Move(index, newIndex);
        }
    }

    private void OnInputChanged()
    {
        OnPropertyChanged(nameof(ErrorText));
        OnPropertyChanged(nameof(CanConfirm));
    }
}
